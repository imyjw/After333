using System;
using System.Collections.Generic;
using Project333.Runtime.Application.Online;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Infrastructure.Data;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Battle
{
    // CC-20261219-11 (user 2026-12-19), opponent intent phase 2: in a battle between two people each player sees,
    // live, what the other is doing. The server relays it (never the card, only the hand slot) and decides what may
    // show. Selecting or dragging a hand card lifts that card back; dragging a targeted spell over a tile adds a red
    // arrow from the card back; dragging a summon over a tile draws a red arrow from it; long-pressing a summon to
    // read it puts a brief shadow under that summon. Summons and traps only lift (no placement tile). Every arrow is
    // red; there is no setting to turn it off. Presentation only.
    public sealed partial class BattleBootstrapper
    {
        private const float LocalIntentMinSendInterval = 0.15f;
        private const float InspectShadowMaxSeconds = 3f;
        private const float InspectShadowFadeSeconds = 0.15f;
        private const int InspectShadowSortingOrder = 243; // Above tiles and lingering hazards, below occupants (250).
        private static readonly Color InspectShadowColor = new Color(0.05f, 0.02f, 0.09f, 0.62f);

        private LocalIntent _lastSentLocalIntent;
        private float _lastLocalIntentSentAt = -10f;

        private OpponentIntentDto _liveOpponentIntent;
        private long _liveOpponentIntentRevision;
        private int _liveOpponentIntentTurn;
        private float _liveOpponentIntentReceivedAt;
        private bool _liveIntentLiftShown;
        private int _liveIntentLiftRequestedSlot = -1;
        private bool _liveIntentArrowShown;
        private RectTransform _inspectShadow;
        private Image _inspectShadowImage;
        private float _inspectShadowShownAt;

        public int LiveOpponentIntentCount { get; private set; }
        // What this player is doing right now as an intent (before throttling and sending), for checks.
        public OpponentIntentKind DesiredLocalIntentKind { get; private set; }
        public TileCoord? DesiredLocalIntentTarget { get; private set; }
        public bool IsLiveOpponentIntentLiftShown => _liveIntentLiftShown;
        public bool IsLiveOpponentIntentArrowShown => _liveIntentArrowShown;
        public bool IsOpponentInspectShadowShown => _inspectShadow != null && _inspectShadow.gameObject.activeSelf;

        private bool IsLiveIntentBattle =>
            UnityEngine.Application.isPlaying && !_tutorialBattleEntry && _sendPlayerActionsToOnlineGateway &&
            _onlineConnectionTester != null && !_onlineConnectionTester.IsServerAiOpponent;

        public bool ShouldRelayLocalIntent => IsLiveIntentBattle && CurrentBattleState != null && !CurrentBattleState.IsEnded;

        // A spell that picks a tile. Untargeted spells (Power Bank, EMP, Earthquake...) only lift, even when dropping
        // them on the enemy field also casts them (CC-20261219-15).
        public bool IsAimableSpellCard(string cardId) =>
            TryGetCardDefinition(cardId, out var definition) && definition is SpellCardDefinition spell && !spell.HasTrap &&
            !SpellCardUseRules.IsUntargeted(spell);

        public void PublishLocalIntent(
            OpponentIntentKind kind,
            string handCardRuntimeId,
            TileCoord? sourceCoord,
            PlayerId targetOwnerId,
            TileCoord? targetCoord)
        {
            var state = CurrentBattleState;
            if (state == null) return;
            var myMainTurn = state.Phase == PhaseType.Main && state.ActivePlayerId == PlayerId.Player;
            // Reading a summon and lifting a hand card show on both turns (user 2026-12-19, CC-20261219-14);
            // arrows only on this player's own Main-phase turn, when the action can really happen.
            if (state.Phase != PhaseType.Main) kind = OpponentIntentKind.None;
            else if (!myMainTurn && kind == OpponentIntentKind.HandAim) { kind = OpponentIntentKind.HandSelect; targetCoord = null; }
            else if (!myMainTurn && kind == OpponentIntentKind.UnitAim) kind = OpponentIntentKind.None;
            var next = kind == OpponentIntentKind.None
                ? default
                : new LocalIntent(kind, handCardRuntimeId, sourceCoord, targetOwnerId, targetCoord, state.TurnNumber);
            DesiredLocalIntentKind = next.Kind;
            DesiredLocalIntentTarget = next.TargetCoord;
            if (next.Equals(_lastSentLocalIntent)) return;
            // Called every frame, so the latest change always goes out once the interval has passed.
            if (Time.unscaledTime - _lastLocalIntentSentAt < LocalIntentMinSendInterval) return;
            if (_onlineConnectionTester.TrySendOpponentIntent(next.Kind, next.HandCardRuntimeId, next.SourceCoord,
                    next.TargetOwnerId, next.TargetCoord))
            {
                _lastSentLocalIntent = next;
                _lastLocalIntentSentAt = Time.unscaledTime;
            }
        }

        public void ReceiveOpponentIntent(OpponentIntentDto intent)
        {
            if (intent == null) return;
            var turn = intent.ExpectedTurnNumber ?? 0;
            // The relay counter restarts only if the server restarted; a later turn is always newer.
            if (intent.Revision <= _liveOpponentIntentRevision && turn <= _liveOpponentIntentTurn) return;
            _liveOpponentIntentRevision = intent.Revision;
            _liveOpponentIntentTurn = turn;
            _liveOpponentIntent = intent.Kind == OpponentIntentKind.None ? null : intent;
            _liveOpponentIntentReceivedAt = Time.unscaledTime;
            if (_liveOpponentIntent != null) LiveOpponentIntentCount++;
            ApplyLiveOpponentIntent();
        }

        private void Update()
        {
            if (_liveOpponentIntent != null || _liveIntentLiftShown || _liveIntentArrowShown || IsOpponentInspectShadowShown)
                ApplyLiveOpponentIntent();
        }

        // Opponent actions, turn changes and the end of the battle clear what was showing.
        private void ClearLiveOpponentIntentForEvents(IReadOnlyList<BattleEventDto> battleEvents)
        {
            if (_liveOpponentIntent == null && !_liveIntentLiftShown && !_liveIntentArrowShown && !IsOpponentInspectShadowShown)
                return;
            for (var i = 0; i < battleEvents.Count; i++)
            {
                var battleEvent = battleEvents[i];
                if (battleEvent == null) continue;
                switch (battleEvent.EventType)
                {
                    case BattleEventType.TurnStarted:
                    case BattleEventType.TurnEnded:
                    case BattleEventType.BattleEnded:
                        ClearLiveOpponentIntent();
                        return;
                    case BattleEventType.CardPlayed:
                    case BattleEventType.SpellCast:
                    case BattleEventType.TrapInstalled:
                    case BattleEventType.AttackStarted:
                    case BattleEventType.OccupantMoved:
                        if (battleEvent.SourceOwnerId == PlayerId.AI)
                        {
                            ClearLiveOpponentIntent();
                            return;
                        }

                        break;
                }
            }
        }

        private void ClearLiveOpponentIntent()
        {
            _liveOpponentIntent = null;
            HideLiveOpponentIntentVisuals();
        }

        private void ApplyLiveOpponentIntent()
        {
            var intent = _liveOpponentIntent;
            var state = CurrentBattleState;
            if (intent != null && (!IsLiveIntentBattle || state == null || state.IsEnded ||
                                   (intent.ExpectedTurnNumber.HasValue && state.TurnNumber > intent.ExpectedTurnNumber.Value) ||
                                   (intent.Kind == OpponentIntentKind.Inspect &&
                                    Time.unscaledTime - _liveOpponentIntentReceivedAt > InspectShadowMaxSeconds)))
            {
                _liveOpponentIntent = intent = null; // Stale: a later turn, the end, or a long read.
            }

            // Wait while a result is still playing or this screen has not reached that turn yet.
            var canShow = intent != null && !_isBusy && !IsOpponentPlayedCardRevealPending && !IsOpponentTelegraphShowing &&
                          (!intent.ExpectedTurnNumber.HasValue || state.TurnNumber == intent.ExpectedTurnNumber.Value);
            var wantsLift = false;
            var wantsArrow = false;
            var wantsShadow = false;
            if (canShow)
            {
                var hand = OpponentHandForIntent;
                switch (intent.Kind)
                {
                    case OpponentIntentKind.HandSelect:
                    case OpponentIntentKind.HandAim:
                        if (hand != null && intent.HandSlotIndex >= 0)
                        {
                            var slot = hand.LiftedSlot;
                            if (!_liveIntentLiftShown || slot < 0 || _liveIntentLiftRequestedSlot != intent.HandSlotIndex)
                            {
                                slot = hand.BeginIntentLift(intent.HandSlotIndex);
                                _liveIntentLiftRequestedSlot = intent.HandSlotIndex;
                            }
                            wantsLift = slot >= 0;
                            if (wantsLift && intent.Kind == OpponentIntentKind.HandAim &&
                                TryGetIntentTile(intent.TargetOwnerId, intent.TargetCoord, out var aimTile) &&
                                hand.TryGetCardBackScreenPosition(slot, out var fromScreen))
                            {
                                EnsureOpponentIntentArrow()?.ShowOrUpdateFromScreen(
                                    fromScreen, DragAttackArrowView.TileCenterScreenPosition(aimTile), true);
                                wantsArrow = true;
                            }
                        }

                        break;
                    case OpponentIntentKind.UnitAim:
                        if (TryGetIntentTile(PlayerId.AI, intent.SourceCoord, out var sourceTile) &&
                            TryGetIntentTile(intent.TargetOwnerId, intent.TargetCoord, out var targetTile))
                        {
                            EnsureOpponentIntentArrow()?.ShowOrUpdate(
                                sourceTile, DragAttackArrowView.TileCenterScreenPosition(targetTile), true);
                            wantsArrow = true;
                        }

                        break;
                    case OpponentIntentKind.Inspect:
                        if (intent.TargetCoord != null)
                            wantsShadow = ShowOpponentInspectShadow(FindTileTextView(intent.TargetOwnerId, intent.TargetCoord.ToDomain()));
                        break;
                }
            }

            if (_liveIntentLiftShown && !wantsLift) OpponentHandForIntent?.EndIntentLift();
            if (_liveIntentArrowShown && !wantsArrow && _opponentIntentArrow != null) _opponentIntentArrow.Hide();
            if (!wantsShadow) HideOpponentInspectShadow();
            else AnimateOpponentInspectShadow();
            _liveIntentLiftShown = wantsLift;
            if (!wantsLift) _liveIntentLiftRequestedSlot = -1;
            _liveIntentArrowShown = wantsArrow;
        }

        private void HideLiveOpponentIntentVisuals()
        {
            if (_liveIntentLiftShown) OpponentHandForIntent?.EndIntentLift();
            if (_liveIntentArrowShown && _opponentIntentArrow != null) _opponentIntentArrow.Hide();
            HideOpponentInspectShadow();
            _liveIntentLiftShown = false;
            _liveIntentLiftRequestedSlot = -1;
            _liveIntentArrowShown = false;
        }

        private bool TryGetIntentTile(PlayerId ownerId, TileCoordDto coord, out TileView tileView)
        {
            tileView = null;
            if (coord == null) return false;
            var tile = FindTileTextView(ownerId, coord.ToDomain());
            tileView = tile != null ? tile.GetComponent<TileView>() : null;
            return tileView != null;
        }

        // A soft dark ellipse at the summon's feet, under the summon itself: "someone is reading this".
        private bool ShowOpponentInspectShadow(TileTextView tile)
        {
            var anchor = tile != null ? tile.ActiveEffectButtonAnchor : null;
            if (anchor == null && tile != null) anchor = tile.transform as RectTransform;
            var tileView = tile != null ? tile.GetComponent<TileView>() : null;
            if (anchor == null || tileView == null || string.IsNullOrEmpty(tileView.CurrentOccupantRuntimeId)) return false;
            if (_inspectShadow == null)
            {
                var shadow = new GameObject("OpponentInspectShadow", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup), typeof(Image));
                _inspectShadow = (RectTransform)shadow.transform;
                _inspectShadowImage = shadow.GetComponent<Image>();
                _inspectShadowImage.raycastTarget = false;
                _inspectShadowImage.sprite = Project333.Runtime.Presentation.OwnedCards.OwnedCardRoundedSprites.SoftEllipse();
                var group = shadow.GetComponent<CanvasGroup>();
                group.interactable = false;
                group.blocksRaycasts = false;
                shadow.SetActive(false);
            }

            if (_inspectShadow.parent != anchor || !_inspectShadow.gameObject.activeSelf)
            {
                _inspectShadow.SetParent(anchor, false);
                _inspectShadow.anchorMin = new Vector2(0.08f, 0.02f);
                _inspectShadow.anchorMax = new Vector2(0.92f, 0.36f);
                _inspectShadow.offsetMin = _inspectShadow.offsetMax = Vector2.zero;
                _inspectShadow.localScale = Vector3.one;
                _inspectShadow.gameObject.SetActive(true);
                _inspectShadowShownAt = Time.unscaledTime;
                // Activation resets the parent order; set the sorting afterwards so it stays under the occupant.
                var canvas = _inspectShadow.GetComponent<Canvas>();
                canvas.overrideSorting = true;
                canvas.sortingOrder = InspectShadowSortingOrder;
            }

            return true;
        }

        private void AnimateOpponentInspectShadow()
        {
            if (_inspectShadow == null || !_inspectShadow.gameObject.activeSelf) return;
            var elapsed = Time.unscaledTime - _inspectShadowShownAt;
            var fadeIn = Mathf.Clamp01(elapsed / InspectShadowFadeSeconds);
            var breathe = 0.5f + 0.5f * Mathf.Sin(elapsed * 5f);
            _inspectShadow.localScale = new Vector3(Mathf.Lerp(0.92f, 1.04f, breathe) * Mathf.Lerp(0.7f, 1f, fadeIn), 1f, 1f);
            var color = InspectShadowColor;
            color.a *= fadeIn * Mathf.Lerp(0.8f, 1f, breathe);
            _inspectShadowImage.color = color;
        }

        private void HideOpponentInspectShadow()
        {
            if (_inspectShadow != null && _inspectShadow.gameObject.activeSelf) _inspectShadow.gameObject.SetActive(false);
        }

        private readonly struct LocalIntent : IEquatable<LocalIntent>
        {
            // The turn is part of it: a selection held across a turn change is sent again (the viewer clears at turn changes).
            public LocalIntent(OpponentIntentKind kind, string handCardRuntimeId, TileCoord? sourceCoord, PlayerId targetOwnerId, TileCoord? targetCoord, int turnNumber)
            {
                Kind = kind;
                HandCardRuntimeId = handCardRuntimeId ?? string.Empty;
                SourceCoord = sourceCoord;
                TargetOwnerId = targetOwnerId;
                TargetCoord = targetCoord;
                TurnNumber = turnNumber;
            }

            public OpponentIntentKind Kind { get; }
            public string HandCardRuntimeId { get; }
            public TileCoord? SourceCoord { get; }
            public PlayerId TargetOwnerId { get; }
            public TileCoord? TargetCoord { get; }
            public int TurnNumber { get; }

            public bool Equals(LocalIntent other) =>
                Kind == other.Kind && string.Equals(HandCardRuntimeId ?? string.Empty, other.HandCardRuntimeId ?? string.Empty) &&
                Nullable.Equals(SourceCoord, other.SourceCoord) && TargetOwnerId == other.TargetOwnerId &&
                Nullable.Equals(TargetCoord, other.TargetCoord) && TurnNumber == other.TurnNumber;

            public override bool Equals(object obj) => obj is LocalIntent other && Equals(other);

            public override int GetHashCode() => (int)Kind ^ (HandCardRuntimeId?.GetHashCode() ?? 0);
        }
    }
}
