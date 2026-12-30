using System;
using System.Collections;
using System.Collections.Generic;
using Project333.Runtime.Application.Commands;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Application.Tutorial;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Presentation.Localization;
using Project333.Runtime.Presentation.Tutorial;
using UnityEngine;

namespace Project333.Runtime.Presentation.Battle
{
    public sealed partial class BattleBootstrapper
    {
        private IntroTutorialSession _introSession;
        private Func<bool> _introCanInteract;
        private Action _introChanged;
        private bool _introTutorialActive;
        private bool _introResolving;
        private Coroutine _introMulliganRoutine;
        private float _introPresentationTimeScale = 1f;

        public bool IsIntroTutorialActive => _introTutorialActive;
        public bool IsIntroResolving => _introResolving;

        public float IntroPresentationTimeScale
        {
            get => _introPresentationTimeScale;
            set => _introPresentationTimeScale = Mathf.Clamp(value, 0.05f, 20f);
        }

        public void SetAttackAnimationsEnabledForTests(bool enabled)
        {
            _animateAttackSequences = enabled;
        }

        public void RefreshIntroPresenter()
        {
            if (_introTutorialActive) RefreshPresenter();
        }

        private bool IntroCanInteractNow =>
            _introTutorialActive &&
            !_introResolving &&
            _introSession != null &&
            _introSession.IsActive &&
            _introCanInteract?.Invoke() == true;

        private bool IntroAllowsEndTurn =>
            IntroCanInteractNow &&
            (_introSession.Cue == IntroCue.EndFirst || _introSession.Cue == IntroCue.EndSecond);

        public void ConfigureIntroTutorial(
            IntroTutorialSession session,
            Func<bool> canInteract,
            Action onChanged)
        {
            if (!TutorialRuntimeIsolation.IsActive || session == null || session.Battle == null)
            {
                throw new InvalidOperationException("Intro tutorial requires an active isolated session with a battle.");
            }

            _introCanInteract = canInteract;
            _introChanged = onChanged;

            if (_introTutorialActive && ReferenceEquals(_introSession, session))
            {
                return;
            }

            CancelPresentationSequence();
            ResetTutorialCombatPractice();
            if (_tutorialMulliganRoutine != null) { StopCoroutine(_tutorialMulliganRoutine); _tutorialMulliganRoutine = null; }
            if (_introMulliganRoutine != null) { StopCoroutine(_introMulliganRoutine); _introMulliganRoutine = null; }

            _tutorialSession = null;
            _tutorialChapterFour = false;
            _tutorialChapterFive = false;
            _tutorialResolving = false;

            _introSession = session;
            _introTutorialActive = true;
            _introResolving = false;
            _tutorialBattleEntry = true;
            _autoRunAiTurns = false;
            _returnToDraftSceneWhenRunSessionActive = false;
            _endTurnSubmittedBattle = null;
            _endTurnSubmittedNumber = -1;

            ConfigureLocalInput();
            _cardDefinitionProvider = _cardCatalogAsset.CreateProvider();
            // Share the exact gateway owned by IntroTutorialSession; never create a second gateway.
            _battleGateway = session.Battle.Gateway;

            _battleScreenPresenter?.ResetTutorialPractice();
            _battleScreenPresenter?.Bind(this);
            _battleScreenPresenter?.SetBattleUiVisible(true);
            _battleScreenPresenter?.TutorialHand?.SetExpanded(false);
            _battleScreenPresenter?.TutorialHand?.ConfigureTutorialExpansion(TutorialAllowsHandToggle);

            ClearCombatLog();
            InitializeTutorialCombatLog();
            RefreshPresenter();
        }

        private bool IntroAllowsMulliganToggle(string cardId)
        {
            return IntroCanInteractNow &&
                   (_introSession.Cue == IntroCue.Mulligan || _introSession.Cue == IntroCue.ConfirmMulligan) &&
                   string.Equals(cardId, "Goblin", StringComparison.Ordinal);
        }

        private void IntroMulliganSelectionChanged(bool selected)
        {
            if (!IntroCanInteractNow) return;
            if (_introSession.TrySetMulligan("Goblin", selected))
            {
                _introChanged?.Invoke();
            }
        }

        private bool SubmitIntroMulligan(IReadOnlyList<string> selectedCardIds)
        {
            if (!IntroCanInteractNow ||
                _introSession.Cue != IntroCue.ConfirmMulligan ||
                CurrentBattleState?.Phase != PhaseType.Mulligan ||
                CurrentBattleState.Player.HasUsedMulligan)
            {
                return false;
            }

            if (!_introSession.TryConfirmMulligan(selectedCardIds))
            {
                return false;
            }

            _introResolving = true;
            RecordTutorialCombatLog();
            RefreshPresenter();
            _introChanged?.Invoke();
            _introMulliganRoutine = StartCoroutine(CompleteIntroMulliganRoutine());
            return true;
        }

        private IEnumerator CompleteIntroMulliganRoutine()
        {
            // Wait for the real replacement card flight & result presentation.
            // Note: IntroTutorialSession.TryConfirmMulligan already resolved Turn 1 Start.
            while (IsMulliganPresentationActive) yield return null;

            RefreshPresenter();
            _introResolving = false;
            _introMulliganRoutine = null;
            _introChanged?.Invoke();
        }

        private bool IntroAllowsHandExpansion()
        {
            if (!_introTutorialActive || _introSession == null || !_introSession.IsActive) return false;
            var cue = _introSession.Cue;
            return cue == IntroCue.SelectWeaver ||
                   cue == IntroCue.SummonWeaver ||
                   cue == IntroCue.SummonArcher ||
                   ((cue == IntroCue.FinishFight || cue == IntroCue.LastHit) && !_introSession.Battle.FireballUsed);
        }

        private bool IntroHandInputAllowed(string cardId, string runtimeId)
        {
            if (!IntroCanInteractNow) return false;
            var cue = _introSession.Cue;
            switch (cue)
            {
                case IntroCue.SelectWeaver:
                case IntroCue.SummonWeaver:
                    return (cardId == null || string.Equals(cardId, "ManaWeaver", StringComparison.Ordinal)) &&
                           (string.IsNullOrWhiteSpace(runtimeId) || HasHandCard("ManaWeaver", runtimeId));

                case IntroCue.SummonArcher:
                    return (cardId == null || string.Equals(cardId, "SkeletonArcher", StringComparison.Ordinal)) &&
                           (string.IsNullOrWhiteSpace(runtimeId) || HasHandCard("SkeletonArcher", runtimeId));

                case IntroCue.FinishFight:
                case IntroCue.LastHit:
                    return !_introSession.Battle.FireballUsed &&
                           (cardId == null || string.Equals(cardId, "firebolt", StringComparison.Ordinal)) &&
                           (string.IsNullOrWhiteSpace(runtimeId) || HasHandCard("firebolt", runtimeId));

                default:
                    return false;
            }
        }

        private void IntroHandInputCompleted(bool expanded, string selectedCardId, string selectedRuntimeId)
        {
            if (!IntroCanInteractNow) return;
            if (_introSession.Cue == IntroCue.SelectWeaver &&
                string.Equals(selectedCardId, "ManaWeaver", StringComparison.Ordinal))
            {
                var resolvedId = ResolveIntroHandRuntimeId("ManaWeaver", selectedRuntimeId);
                if (!string.IsNullOrWhiteSpace(resolvedId) && _introSession.TrySelectWeaver(resolvedId))
                {
                    _introChanged?.Invoke();
                }
            }
        }

        public void NotifyIntroUnitSelected(TileCoord coord)
        {
            if (!IntroCanInteractNow) return;
            if (_introSession.Cue == IntroCue.SelectMaster && _introSession.TrySelectMaster(coord))
            {
                _introChanged?.Invoke();
            }
        }

        public void NotifyIntroSelectionCancelled()
        {
            if (!_introTutorialActive || _introResolving || _introSession == null || !_introSession.IsActive)
                return;

            var cue = _introSession.Cue;
            if ((cue == IntroCue.SummonWeaver || cue == IntroCue.BlockedAttack) &&
                _introSession.TryCancelSelection())
            {
                _introChanged?.Invoke();
            }
        }

        private bool TryIntroUseCardOnTile(
            string cardId,
            string handCardRuntimeId,
            PlayerId targetOwnerId,
            TileCoord targetCoord,
            out string message)
        {
            if (!IntroCanInteractNow || IsBusy)
            {
                return FailPlayerCardUseSilently(After333Localization.T("battle.tutorial_green_target"), out message);
            }

            var resolvedRuntimeId = ResolveIntroHandRuntimeId(cardId, handCardRuntimeId);
            if (string.IsNullOrWhiteSpace(resolvedRuntimeId))
            {
                return FailPlayerCardUseSilently(After333Localization.T("battle.tutorial_green_target"), out message);
            }

            IBattleCommand command;
            if (string.Equals(cardId, "firebolt", StringComparison.Ordinal))
            {
                if (targetOwnerId != PlayerId.AI)
                    return FailPlayerCardUseSilently(After333Localization.T("battle.tutorial_green_target"), out message);
                command = new CastDamageSpellCommand(cardId, targetOwnerId, targetCoord, resolvedRuntimeId);
            }
            else
            {
                if (targetOwnerId != PlayerId.Player)
                    return FailPlayerCardUseSilently(After333Localization.T("battle.tutorial_green_target"), out message);
                command = new PlayUnitCardCommand(cardId, targetCoord, resolvedRuntimeId);
            }

            if (!_introSession.Allows(command))
            {
                return FailPlayerCardUseSilently(After333Localization.T("battle.tutorial_green_target"), out message);
            }

            if (command is PlayUnitCardCommand)
            {
                if (!_introSession.TryExecute(command))
                {
                    return FailPlayerCardUseSilently(After333Localization.T("battle.tutorial_green_target"), out message);
                }

                _battleScreenPresenter?.PlaySummonFromHandSound();
                RecordTutorialCombatLog();
                RefreshPresenter();
                message = $"Played '{cardId}' to {targetCoord}.";
                _lastInteractionStatus = message;
                _introChanged?.Invoke();
                return true;
            }

            // Damage spell (firebolt)
            var beforeSnapshot = CaptureBattleSnapshot(CurrentBattleState);
            if (!_introSession.TryExecute(command))
            {
                return FailPlayerCardUseSilently(After333Localization.T("battle.tutorial_green_target"), out message);
            }

            var afterSnapshot = CaptureBattleSnapshot(CurrentBattleState);
            var popups = CloneValuePopupEvents(CurrentBattleState);
            RecordTutorialCombatLog();
            message = $"Cast '{cardId}' on {targetOwnerId} {targetCoord}.";
            _lastInteractionStatus = message;

            if (ShouldAnimateAttackSequences())
            {
                var impactRequest = BuildImpactAnimationRequest(beforeSnapshot, afterSnapshot, popups, cardId, PlayerId.Player);
                if (impactRequest != null && impactRequest.SpellEffectTargets.Count == 0)
                {
                    impactRequest.SpellEffectTargets.Add(new SpellEffectTarget(targetOwnerId, targetCoord));
                }

                _introResolving = true;
                _introChanged?.Invoke();
                StartPresentationSequence(IntroSpellImpactSequence(impactRequest));
            }
            else
            {
                RefreshPresenter();
                _introChanged?.Invoke();
            }

            return true;
        }

        private bool TryIntroAttack(TileCoord attackerCoord, TileCoord targetCoord, out string message)
        {
            if (!IntroCanInteractNow || IsBusy)
            {
                message = After333Localization.T("battle.tutorial_green_target");
                return false;
            }

            var cmd = new AttackCommand(attackerCoord, targetCoord);
            if (!_introSession.Allows(cmd))
            {
                message = After333Localization.T("battle.tutorial_green_target");
                return false;
            }

            // Script 15: Attempting to attack enemy Master while Goblin blocks the frontline.
            // TargetingService rejects it; attack right stays preserved; NO attack animation plays.
            if (_introSession.Cue == IntroCue.BlockedAttack)
            {
                if (!_introSession.TryExecute(cmd))
                {
                    message = string.Empty;
                    return false;
                }

                message = After333Localization.T("battle.rule_frontline_blocked");
                if (string.IsNullOrWhiteSpace(message) || string.Equals(message, "battle.rule_frontline_blocked", StringComparison.Ordinal))
                {
                    message = "전열의 적이 가로막고 있습니다.";
                }
                _lastInteractionStatus = message;
                RefreshPresenter();
                _introChanged?.Invoke();
                // Return false so BattlePlayerInputController preserves Player Master selection
                // (player can tap Goblin directly or drag Master -> Goblin on step 16).
                return false;
            }

            // Script 16 (Master -> Goblin) or Script 22 (SkeletonArcher -> Enemy Master)
            var beforeSnapshot = CaptureBattleSnapshot(CurrentBattleState);
            var attackerIsRanged = IsRangedAttacker(CurrentBattleState, PlayerId.Player, attackerCoord);
            var attacker = CurrentBattleState.GetBoard(PlayerId.Player).GetOccupant(attackerCoord);
            var shielderInfo = ShielderService.ResolveForNormalAttack(
                CurrentBattleState.GetOpponentBoard(PlayerId.Player),
                targetCoord,
                attacker);
            var defenderCounterattacks = CanDefenderCounterattack(
                CurrentBattleState,
                PlayerId.Player,
                attackerCoord,
                PlayerId.AI,
                shielderInfo);

            if (!_introSession.TryExecute(cmd))
            {
                message = string.Empty;
                return false;
            }

            var needsWaitForCounter = _introSession.Cue == IntroCue.WaitForCounter;
            RecordTutorialCombatLog();
            message = $"Attacked from {attackerCoord} to {targetCoord}.";
            _lastInteractionStatus = message;

            if (!ShouldAnimateAttackSequences())
            {
                RefreshPresenter();
                if (needsWaitForCounter) _introSession.TryProceed(IntroCue.WaitForCounter);
                _introChanged?.Invoke();
                return true;
            }

            var afterSnapshot = CaptureBattleSnapshot(CurrentBattleState);
            var popups = CloneValuePopupEvents(CurrentBattleState);
            var resolution = CurrentBattleState.LastAttackResolution;
            var animRequest = BuildResolvedLocalAttackAnimationRequest(
                beforeSnapshot,
                afterSnapshot,
                PlayerId.Player,
                attackerCoord,
                PlayerId.AI,
                targetCoord,
                shielderInfo,
                attackerIsRanged,
                defenderCounterattacks,
                popups,
                resolution,
                CurrentBattleState.ValuePopupEvents);

            _introResolving = true;
            _introChanged?.Invoke();
            StartPresentationSequence(IntroAttackSequence(animRequest, needsWaitForCounter));
            return true;
        }

        private void SubmitIntroEndTurn()
        {
            if (!IntroAllowsEndTurn || IsBusy) return;
            var capturedCue = _introSession.Cue;
            if (!_introSession.TryProceed(capturedCue)) return;

            ClearActivePlayerInputSelection(dismissPreviews: false);
            _introResolving = true;
            RecordTutorialCombatLog();
            RefreshPresenter();
            _introChanged?.Invoke();

            StartPresentationSequence(IntroOpponentTurnSequence(isSecondTurn: capturedCue == IntroCue.EndSecond));
        }

        private IEnumerator IntroAttackSequence(AttackAnimationRequest animRequest, bool proceedWaitForCounter)
        {
            try
            {
                yield return PlayAttackAnimationSequence(animRequest);
                RefreshPresenter();
            }
            finally
            {
                if (proceedWaitForCounter && _introSession != null && _introSession.IsActive &&
                    _introSession.Cue == IntroCue.WaitForCounter)
                {
                    _introSession.TryProceed(IntroCue.WaitForCounter);
                }

                _introResolving = false;
            }

            _introChanged?.Invoke();
        }

        private IEnumerator IntroSpellImpactSequence(ImpactAnimationRequest impactRequest)
        {
            try
            {
                if (impactRequest != null && HasPresentationImpact(impactRequest))
                {
                    yield return PlayImpactAnimationSequence(impactRequest);
                }
                RefreshPresenter();
            }
            finally
            {
                _introResolving = false;
            }

            _introChanged?.Invoke();
        }

        private IEnumerator IntroOpponentTurnSequence(bool isSecondTurn)
        {
            var scale = Mathf.Max(0.1f, _introPresentationTimeScale);
            try
            {
                yield return new WaitForSecondsRealtime(0.45f / scale);
                if (!_introTutorialActive || _introSession == null || !_introSession.IsActive) yield break;

                if (!isSecondTurn)
                {
                    // Script 13: Enemy summons Goblin in front of Enemy Master (no dialogue).
                    if (!_introSession.TryProceed(IntroCue.EnemyGoblin)) yield break;
                    _opponentPlayedCardRevealQueue.Enqueue(new OpponentPlayedCardRevealRequest("Goblin", 20, 20, null, isHiddenTrap: false));
                    StartOpponentPlayedCardRevealQueue();
                    _battleScreenPresenter?.PlaySummonFromHandSound();
                    RecordTutorialCombatLog();
                    RefreshPresenter();

                    yield return new WaitForSecondsRealtime(0.85f / scale);
                    ClearOpponentPlayedCardReveals();

                    if (!_introTutorialActive || _introSession == null || !_introSession.IsActive) yield break;
                    var beforeTurn2 = CaptureBattleSnapshot(CurrentBattleState);
                    if (!_introSession.TryProceed(IntroCue.AfterGoblin)) yield break;
                    RecordTutorialCombatLog();
                    var turn2Impact = BuildImpactAnimationRequest(
                        beforeTurn2,
                        CaptureBattleSnapshot(CurrentBattleState),
                        CloneValuePopupEvents(CurrentBattleState));
                    if (ShouldAnimateAttackSequences() && HasPresentationImpact(turn2Impact))
                    {
                        yield return PlayImpactAnimationSequence(turn2Impact);
                    }
                    RefreshPresenter();
                }
                else
                {
                    // Script 20: Enemy casts Allah's Wand (RPG) dealing 40 physical damage to ManaWeaver.
                    var beforeSpell = CaptureBattleSnapshot(CurrentBattleState);
                    if (!_introSession.TryProceed(IntroCue.EnemySpell)) yield break;

                    _opponentPlayedCardRevealQueue.Enqueue(new OpponentPlayedCardRevealRequest(RpgLauncherVfx.CardId, 0, 0, 40, isHiddenTrap: false));
                    StartOpponentPlayedCardRevealQueue();
                    yield return new WaitForSecondsRealtime(0.60f / scale);

                    var afterSpell = CaptureBattleSnapshot(CurrentBattleState);
                    var popups = CloneValuePopupEvents(CurrentBattleState);
                    RecordTutorialCombatLog();

                    var rpgImpact = BuildImpactAnimationRequest(beforeSpell, afterSpell, popups, RpgLauncherVfx.CardId, PlayerId.AI);
                    if (rpgImpact != null)
                    {
                        rpgImpact.SpellEffectId = RpgLauncherVfx.EffectId;
                        if (rpgImpact.SpellEffectTargets.Count == 0)
                        {
                            rpgImpact.SpellEffectTargets.Add(new SpellEffectTarget(PlayerId.Player, IntroTutorialBattle.WeaverTile));
                        }

                        if (ShouldAnimateAttackSequences())
                        {
                            yield return PlayImpactAnimationSequence(rpgImpact);
                        }
                    }

                    RefreshPresenter();
                    yield return new WaitForSecondsRealtime(0.45f / scale);
                    ClearOpponentPlayedCardReveals();

                    if (!_introTutorialActive || _introSession == null || !_introSession.IsActive) yield break;
                    var beforeTurn3 = CaptureBattleSnapshot(CurrentBattleState);
                    if (!_introSession.TryProceed(IntroCue.AfterSpell)) yield break;
                    RecordTutorialCombatLog();
                    var turn3Impact = BuildImpactAnimationRequest(
                        beforeTurn3,
                        CaptureBattleSnapshot(CurrentBattleState),
                        CloneValuePopupEvents(CurrentBattleState));
                    if (ShouldAnimateAttackSequences() && HasPresentationImpact(turn3Impact))
                    {
                        yield return PlayImpactAnimationSequence(turn3Impact);
                    }
                    RefreshPresenter();
                }
            }
            finally
            {
                _introResolving = false;
            }

            if (_introTutorialActive && _introSession != null && _introSession.IsActive)
            {
                _introChanged?.Invoke();
            }
        }

        private bool HasHandCard(string cardId, string runtimeId)
        {
            return CurrentBattleState?.Player?.Hand?.Contains(cardId, runtimeId) == true;
        }

        private string ResolveIntroHandRuntimeId(string cardId, string preferredRuntimeId)
        {
            var hand = CurrentBattleState?.Player?.Hand;
            if (hand == null || string.IsNullOrWhiteSpace(cardId)) return null;
            if (!string.IsNullOrWhiteSpace(preferredRuntimeId) && hand.Contains(cardId, preferredRuntimeId))
                return preferredRuntimeId;

            var cards = hand.Cards;
            for (var i = 0; i < cards.Count; i++)
            {
                if (cards[i] != null && string.Equals(cards[i].CardId, cardId, StringComparison.Ordinal))
                    return cards[i].RuntimeId;
            }

            return null;
        }
    }
}
