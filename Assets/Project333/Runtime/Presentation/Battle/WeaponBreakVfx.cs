using System;
using System.Collections.Generic;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Battle
{
    /// <summary>
    /// Non-blocking pixel-art shatter cue played over a Master when its equipped weapon breaks
    /// (durability depleted, unpaid science upkeep, Disarm, AcidSlime deploy, or weapon replacement).
    /// Works identically for local and online projected states without altering combat rules.
    /// </summary>
    public sealed class WeaponBreakVfx : MonoBehaviour
    {
        public const string FramesResourcePath = "Project333/Vfx/WeaponBreak/WeaponBreak";
        public const int FrameCount = 8;
        public const float FramesPerSecond = 12f;
        public const float AnimationDurationSeconds = FrameCount / FramesPerSecond;
        public const float FadeDurationSeconds = 0.10f;
        public const float DurationSeconds = AnimationDurationSeconds + FadeDurationSeconds;
        public const int OverlaySortingOrder = 4910;
        private const float CellSizeScale = 1.28f;

        private static Sprite[] s_frames;

        private readonly Track _playerTrack = new Track(PlayerId.Player);
        private readonly Track _aiTrack = new Track(PlayerId.AI);
        private Dictionary<(PlayerId, string), WeaponSample> _previous =
            new Dictionary<(PlayerId, string), WeaponSample>();
        private Dictionary<(PlayerId, string), WeaponSample> _current =
            new Dictionary<(PlayerId, string), WeaponSample>();
        private readonly List<BreakCue> _cues = new List<BreakCue>(2);
        private HashSet<string> _previousCollectorsPlayer = new HashSet<string>(StringComparer.Ordinal);
        private HashSet<string> _previousCollectorsAi = new HashSet<string>(StringComparer.Ordinal);
        private HashSet<string> _currentCollectorsPlayer = new HashSet<string>(StringComparer.Ordinal);
        private HashSet<string> _currentCollectorsAi = new HashSet<string>(StringComparer.Ordinal);
        private bool _hasBaseline;
        private bool _suppressNextObserve;
        private BattleWeaponEvent _lastConsumedBrokenPlayerEvent;
        private BattleWeaponEvent _lastConsumedBrokenAiEvent;
        private BattleWeaponEvent _lastConsumedStolenEvent;

        private struct WeaponSample
        {
            public string CardId;
            public int Durability;
            public int AttackBonus;
        }

        private struct BreakCue
        {
            public PlayerId Owner;
            public string RuntimeId;
        }

        private sealed class Track
        {
            public Track(PlayerId ownerId)
            {
                OwnerId = ownerId;
            }

            public readonly PlayerId OwnerId;
            public TileTextView View;
            public TileView Tile;
            public BoardPresenter Board;
            public Image BodyImage;
            public RectTransform Root;
            public Canvas OverlayCanvas;
            public Image GraphicImage;
            public string RuntimeId;
            public float StartedAt;
            public float ElapsedSeconds;
            public bool Playing;
        }

        public bool IsPlaying => _playerTrack.Playing || _aiTrack.Playing;

        public bool IsPlayingFor(PlayerId owner) => GetTrack(owner).Playing;

        public float GetElapsedSeconds(PlayerId owner) => GetTrack(owner).Playing ? GetTrack(owner).ElapsedSeconds : 0f;

        public Canvas GetOverlayCanvas(PlayerId owner)
        {
            var track = GetTrack(owner);
            return track.Playing ? track.OverlayCanvas : null;
        }

        public Image GetOverlayImage(PlayerId owner)
        {
            var track = GetTrack(owner);
            return track.Playing ? track.GraphicImage : null;
        }

        public static Sprite[] LoadFramesForTests() => LoadFrames() ? s_frames : Array.Empty<Sprite>();

        public void SuppressNextState() => _suppressNextObserve = true;

        public void ResetObserver()
        {
            CancelTrack(_playerTrack);
            CancelTrack(_aiTrack);
            _previous.Clear();
            _current.Clear();
            _cues.Clear();
            _previousCollectorsPlayer.Clear();
            _previousCollectorsAi.Clear();
            _currentCollectorsPlayer.Clear();
            _currentCollectorsAi.Clear();
            _hasBaseline = false;
            _suppressNextObserve = false;
            _lastConsumedBrokenPlayerEvent = null;
            _lastConsumedBrokenAiEvent = null;
            _lastConsumedStolenEvent = null;
        }

        public void Cancel()
        {
            ResetObserver();
        }

        public void Cancel(PlayerId owner)
        {
            CancelTrack(GetTrack(owner));
        }

        /// <summary>
        /// Called AFTER the board has applied a confirmed local or projected state.
        /// Keeps value copies because local gateways mutate OccupantState instances in place.
        /// Returns true when at least one Master's weapon break cue started.
        /// </summary>
        public bool Observe(BattleState state, BoardPresenter board)
        {
            if (state == null || board == null)
            {
                Cancel();
                return false;
            }

            _current.Clear();
            _cues.Clear();
            _currentCollectorsPlayer.Clear();
            _currentCollectorsAi.Clear();

            CollectBoardSamples(state.PlayerBoard, PlayerId.Player, _current, _currentCollectorsPlayer);
            CollectBoardSamples(state.AIBoard, PlayerId.AI, _current, _currentCollectorsAi);

            var silent = !_hasBaseline || _suppressNextObserve;
            if (silent)
            {
                MarkCurrentBrokenEventsConsumed(state);
                TryConsumeLatestStolenEvent(state);
            }
            else
            {
                EvaluateMasterBreaks(state);
            }

            var swap = _previous;
            _previous = _current;
            _current = swap;

            var swapP = _previousCollectorsPlayer;
            _previousCollectorsPlayer = _currentCollectorsPlayer;
            _currentCollectorsPlayer = swapP;

            var swapA = _previousCollectorsAi;
            _previousCollectorsAi = _currentCollectorsAi;
            _currentCollectorsAi = swapA;

            _hasBaseline = true;
            _suppressNextObserve = false;

            if (silent || _cues.Count == 0)
            {
                return false;
            }

            var triggered = false;
            for (var i = 0; i < _cues.Count; i++)
            {
                var cue = _cues[i];
                var tiles = cue.Owner == PlayerId.Player ? board.PlayerTileViews : board.AITileViews;
                if (tiles == null) continue;
                for (var t = 0; t < tiles.Length; t++)
                {
                    var tile = tiles[t];
                    if (tile == null || tile.CurrentOccupantRuntimeId != cue.RuntimeId) continue;
                    if (Play(tile.GetComponent<TileTextView>(), cue.RuntimeId, cue.Owner, board) > 0f)
                    {
                        triggered = true;
                    }
                    break;
                }
            }

            return triggered;
        }

        public float Play(TileTextView view, string runtimeId, PlayerId ownerId, BoardPresenter board = null)
        {
            var track = GetTrack(ownerId);
            CancelTrack(track);

            if (!isActiveAndEnabled || view == null || !view.isActiveAndEnabled || string.IsNullOrEmpty(runtimeId))
            {
                return 0f;
            }

            if (string.IsNullOrEmpty(view.VisualRuntimeId))
            {
                view.Refresh();
            }

            var tile = view.GetComponent<TileView>();
            if (tile == null)
            {
                return 0f;
            }

            track.View = view;
            track.Tile = tile;
            track.Board = board;
            track.RuntimeId = runtimeId;
            track.BodyImage = view.OccupantVisualImage;

            if (!HasCurrentVisibleTarget(track))
            {
                CancelTrack(track);
                return 0f;
            }

            var canvas = view.GetVisualRootCanvas();
            if (canvas == null || !canvas.isActiveAndEnabled || !LoadFrames())
            {
                CancelTrack(track);
                return 0f;
            }

            var rootCanvas = canvas.rootCanvas != null ? canvas.rootCanvas : canvas;
            EnsureOverlay(track, rootCanvas);
            if (!UpdateTrackLayout(track))
            {
                CancelTrack(track);
                return 0f;
            }

            track.StartedAt = Time.unscaledTime;
            track.ElapsedSeconds = 0f;
            track.Playing = true;
            track.GraphicImage.sprite = s_frames[0];
            track.GraphicImage.color = Color.white;
            track.Root.gameObject.SetActive(true);
            // Unity resets nested Canvas sorting overrides on activation/reparenting.
            track.OverlayCanvas.overrideSorting = true;
            track.OverlayCanvas.sortingLayerID = rootCanvas.sortingLayerID;
            track.OverlayCanvas.sortingOrder = OverlaySortingOrder;
            return DurationSeconds;
        }

        public void Sample(PlayerId owner, float elapsedSeconds)
        {
            var track = GetTrack(owner);
            if (!track.Playing)
            {
                return;
            }

            var clamped = Mathf.Max(0f, elapsedSeconds);
            track.StartedAt = Time.unscaledTime - clamped;
            UpdateTrack(track, Time.unscaledTime);
            Canvas.ForceUpdateCanvases();
        }

        private static void CollectBoardSamples(
            BoardState board,
            PlayerId ownerId,
            Dictionary<(PlayerId, string), WeaponSample> target,
            HashSet<string> collectorIds)
        {
            if (board == null)
            {
                return;
            }

            foreach (var occupant in board.EnumerateOccupants())
            {
                if (occupant == null || !occupant.IsAlive || string.IsNullOrEmpty(occupant.RuntimeId))
                {
                    continue;
                }

                if (occupant.Kind == OccupantKind.Master)
                {
                    target[(ownerId, occupant.RuntimeId)] = new WeaponSample
                    {
                        CardId = occupant.HasEquippedWeapon ? occupant.EquippedWeaponCardId : string.Empty,
                        Durability = occupant.HasEquippedWeapon ? occupant.EquippedWeaponDurability : 0,
                        AttackBonus = occupant.HasEquippedWeapon ? occupant.EquippedWeaponAttackBonus : 0
                    };
                }
                else if (RelicCollectorRules.IsRelicCollector(occupant))
                {
                    collectorIds.Add(occupant.RuntimeId);
                }
            }
        }

        private void EvaluateMasterBreaks(BattleState state)
        {
            var stolenEvent = TryConsumeLatestStolenEvent(state);
            var newPlayerCollector = HasAnyNewId(_currentCollectorsPlayer, _previousCollectorsPlayer);
            var newAiCollector = HasAnyNewId(_currentCollectorsAi, _previousCollectorsAi);

            // Detect RelicCollector weapon steal so the stolen-from Master does NOT play WeaponBreakVfx,
            // while the receiving Master DOES still play WeaponBreakVfx if its previous weapon was replaced.
            PlayerId? stolenDonorOwner = null;
            PlayerId? stolenReceiverOwner = null;
            if (IsStealTransition(PlayerId.AI, PlayerId.Player, newPlayerCollector, stolenEvent))
            {
                stolenDonorOwner = PlayerId.AI;
                stolenReceiverOwner = PlayerId.Player;
            }
            else if (IsStealTransition(PlayerId.Player, PlayerId.AI, newAiCollector, stolenEvent))
            {
                stolenDonorOwner = PlayerId.Player;
                stolenReceiverOwner = PlayerId.AI;
            }

            foreach (var kv in _current)
            {
                var owner = kv.Key.Item1;
                var runtimeId = kv.Key.Item2;
                var current = kv.Value;

                if (!_previous.TryGetValue(kv.Key, out var before) || string.IsNullOrEmpty(before.CardId))
                {
                    continue;
                }

                // Weapon was stolen from this Master (not broken): suppress break VFX on donor.
                if (stolenDonorOwner.HasValue && stolenDonorOwner.Value == owner)
                {
                    continue;
                }

                var broken = false;
                if (string.IsNullOrEmpty(current.CardId))
                {
                    // Durability reached 0, unpaid science upkeep, Disarm, or AcidSlime deploy.
                    broken = true;
                }
                else if (!string.Equals(before.CardId, current.CardId, StringComparison.Ordinal))
                {
                    // Replaced equipped weapon with a different weapon card.
                    broken = true;
                }
                else if (current.Durability > before.Durability || current.AttackBonus != before.AttackBonus)
                {
                    // Replaced equipped weapon with another copy of the same weapon card (durability/level changed).
                    broken = true;
                }
                else if (stolenReceiverOwner.HasValue && stolenReceiverOwner.Value == owner)
                {
                    // Receiver already had an identical weapon and stole another identical weapon -> old one broke.
                    broken = true;
                }
                else if (TryConsumeBrokenWeaponEvent(state, owner))
                {
                    // Local replacement of identical weapon card at identical durability (e.g. DemonicSword 1 -> 1).
                    broken = true;
                }

                if (broken)
                {
                    // Consume matching local event reference so repeated Present calls on the same state stay idempotent.
                    TryConsumeBrokenWeaponEvent(state, owner);
                    _cues.Add(new BreakCue { Owner = owner, RuntimeId = runtimeId });
                }
            }
        }

        private bool IsStealTransition(
            PlayerId donorOwner,
            PlayerId receiverOwner,
            bool newCollectorOnReceiverBoard,
            BattleWeaponEvent stolenEvent)
        {
            if (!TryGetMasterSample(_previous, donorOwner, out var prevDonor) ||
                !TryGetMasterSample(_current, donorOwner, out var currDonor) ||
                !TryGetMasterSample(_previous, receiverOwner, out var prevReceiver) ||
                !TryGetMasterSample(_current, receiverOwner, out var currReceiver))
            {
                return false;
            }

            if (string.IsNullOrEmpty(prevDonor.CardId) || !string.IsNullOrEmpty(currDonor.CardId))
            {
                return false;
            }

            if (string.IsNullOrEmpty(currReceiver.CardId))
            {
                return false;
            }

            if (stolenEvent != null && stolenEvent.OwnerId == donorOwner)
            {
                return true;
            }

            var transferredExactWeapon =
                string.Equals(currReceiver.CardId, prevDonor.CardId, StringComparison.Ordinal) &&
                currReceiver.Durability == prevDonor.Durability &&
                currReceiver.AttackBonus == prevDonor.AttackBonus;

            if (!transferredExactWeapon)
            {
                return false;
            }

            if (newCollectorOnReceiverBoard)
            {
                return true;
            }

            return !string.Equals(prevReceiver.CardId, currReceiver.CardId, StringComparison.Ordinal) ||
                   prevReceiver.Durability != currReceiver.Durability ||
                   prevReceiver.AttackBonus != currReceiver.AttackBonus;
        }

        private BattleWeaponEvent TryConsumeLatestStolenEvent(BattleState state)
        {
            var events = state?.WeaponEvents;
            if (events == null || events.Count == 0)
            {
                return null;
            }

            for (var i = events.Count - 1; i >= 0; i--)
            {
                var ev = events[i];
                if (ev != null && ev.Kind == BattleWeaponEventKind.Stolen)
                {
                    if (ReferenceEquals(_lastConsumedStolenEvent, ev))
                    {
                        return null;
                    }

                    _lastConsumedStolenEvent = ev;
                    return ev;
                }
            }

            return null;
        }

        private static bool TryGetMasterSample(
            Dictionary<(PlayerId, string), WeaponSample> map,
            PlayerId ownerId,
            out WeaponSample sample)
        {
            foreach (var kv in map)
            {
                if (kv.Key.Item1 == ownerId)
                {
                    sample = kv.Value;
                    return true;
                }
            }

            sample = default;
            return false;
        }

        private static bool HasAnyNewId(HashSet<string> current, HashSet<string> previous)
        {
            foreach (var id in current)
            {
                if (!previous.Contains(id))
                {
                    return true;
                }
            }

            return false;
        }

        private void MarkCurrentBrokenEventsConsumed(BattleState state)
        {
            TryConsumeBrokenWeaponEvent(state, PlayerId.Player);
            TryConsumeBrokenWeaponEvent(state, PlayerId.AI);
        }

        private bool TryConsumeBrokenWeaponEvent(BattleState state, PlayerId owner)
        {
            var events = state?.WeaponEvents;
            if (events == null || events.Count == 0)
            {
                return false;
            }

            BattleWeaponEvent latestBroken = null;
            for (var i = events.Count - 1; i >= 0; i--)
            {
                var ev = events[i];
                if (ev != null && ev.Kind == BattleWeaponEventKind.Broken && ev.OwnerId == owner)
                {
                    latestBroken = ev;
                    break;
                }
            }

            if (latestBroken == null)
            {
                return false;
            }

            if (owner == PlayerId.Player)
            {
                if (ReferenceEquals(_lastConsumedBrokenPlayerEvent, latestBroken)) return false;
                _lastConsumedBrokenPlayerEvent = latestBroken;
                return true;
            }

            if (ReferenceEquals(_lastConsumedBrokenAiEvent, latestBroken)) return false;
            _lastConsumedBrokenAiEvent = latestBroken;
            return true;
        }

        private Track GetTrack(PlayerId owner) => owner == PlayerId.Player ? _playerTrack : _aiTrack;

        private static bool LoadFrames()
        {
            if (s_frames != null && s_frames.Length == FrameCount && s_frames[0] != null)
            {
                return true;
            }

            s_frames = Resources.LoadAll<Sprite>(FramesResourcePath);
            if (s_frames == null || s_frames.Length == 0)
            {
                return false;
            }

            Array.Sort(s_frames, (a, b) => FrameIndex(a).CompareTo(FrameIndex(b)));
            return s_frames.Length == FrameCount;
        }

        private static int FrameIndex(Sprite sprite)
        {
            if (sprite == null || string.IsNullOrEmpty(sprite.name)) return 0;
            var underscore = sprite.name.LastIndexOf('_');
            return underscore >= 0 && int.TryParse(sprite.name.Substring(underscore + 1), out var index) ? index : 0;
        }

        private static void EnsureOverlay(Track track, Canvas rootCanvas)
        {
            if (track.Root == null)
            {
                var host = new GameObject(
                    "WeaponBreakOverlay_" + track.OwnerId,
                    typeof(RectTransform),
                    typeof(Canvas),
                    typeof(CanvasGroup));
                host.hideFlags = HideFlags.DontSave;
                host.SetActive(false);
                track.Root = host.GetComponent<RectTransform>();
                track.OverlayCanvas = host.GetComponent<Canvas>();
                var group = host.GetComponent<CanvasGroup>();
                group.blocksRaycasts = false;
                group.interactable = false;

                var graphicNode = new GameObject("WeaponBreakCue", typeof(RectTransform), typeof(Image));
                graphicNode.hideFlags = HideFlags.DontSave;
                track.GraphicImage = graphicNode.GetComponent<Image>();
                track.GraphicImage.rectTransform.SetParent(track.Root, false);
                track.GraphicImage.raycastTarget = false;
                track.GraphicImage.preserveAspect = true;
                track.GraphicImage.rectTransform.anchorMin = Vector2.one * 0.5f;
                track.GraphicImage.rectTransform.anchorMax = Vector2.one * 0.5f;
                track.GraphicImage.rectTransform.pivot = Vector2.one * 0.5f;
            }

            track.Root.SetParent(rootCanvas.transform, false);
            track.Root.anchorMin = Vector2.zero;
            track.Root.anchorMax = Vector2.one;
            track.Root.offsetMin = Vector2.zero;
            track.Root.offsetMax = Vector2.zero;
            track.Root.localScale = Vector3.one;
            track.Root.localRotation = Quaternion.identity;
            track.OverlayCanvas.overrideSorting = true;
            track.OverlayCanvas.sortingLayerID = rootCanvas.sortingLayerID;
            track.OverlayCanvas.sortingOrder = OverlaySortingOrder;
        }

        private static bool HasCurrentVisibleTarget(Track track)
        {
            if (track.Tile == null || track.Tile.CurrentOccupantRuntimeId != track.RuntimeId)
            {
                TryRebindMovedMasterTile(track);
            }

            var occupant = track.Tile == null ? null : track.Tile.CurrentOccupant;
            if (track.View != null &&
                string.IsNullOrEmpty(track.View.VisualRuntimeId) &&
                track.Tile != null &&
                track.Tile.CurrentOccupantRuntimeId == track.RuntimeId)
            {
                track.View.Refresh();
            }

            track.BodyImage = track.View == null ? null : track.View.OccupantVisualImage;
            return track.View != null &&
                   track.View.isActiveAndEnabled &&
                   !track.View.IsDeathPresentation &&
                   track.Tile != null &&
                   track.Tile.CurrentOccupantRuntimeId == track.RuntimeId &&
                   track.View.VisualRuntimeId == track.RuntimeId &&
                   occupant != null &&
                   occupant.IsAlive &&
                   occupant.Kind == OccupantKind.Master &&
                   !occupant.IsSealbound &&
                   track.BodyImage != null &&
                   track.BodyImage.isActiveAndEnabled &&
                   track.BodyImage.sprite != null;
        }

        private static void TryRebindMovedMasterTile(Track track)
        {
            if (track.Board == null || string.IsNullOrEmpty(track.RuntimeId))
            {
                return;
            }

            var tiles = track.OwnerId == PlayerId.Player
                ? track.Board.PlayerTileViews
                : track.Board.AITileViews;
            if (tiles == null)
            {
                return;
            }

            for (var i = 0; i < tiles.Length; i++)
            {
                var candidate = tiles[i];
                if (candidate == null || candidate.CurrentOccupantRuntimeId != track.RuntimeId)
                {
                    continue;
                }

                var occupant = candidate.CurrentOccupant;
                var candidateView = candidate.GetComponent<TileTextView>();
                if (occupant != null && occupant.IsAlive && candidateView != null)
                {
                    track.Tile = candidate;
                    track.View = candidateView;
                    track.BodyImage = candidateView.OccupantVisualImage;
                    return;
                }
            }
        }

        private static bool UpdateTrackLayout(Track track)
        {
            if (!HasCurrentVisibleTarget(track) ||
                track.Root == null ||
                track.Root.parent == null ||
                !track.Root.parent.gameObject.activeInHierarchy ||
                track.Root.rect.width <= 0f ||
                track.Root.rect.height <= 0f)
            {
                return false;
            }

            var bottomLeft = (Vector2)track.Root.InverseTransformPoint(
                track.View.GetVisualNormalizedWorldPosition(Vector2.zero));
            var bottomRight = (Vector2)track.Root.InverseTransformPoint(
                track.View.GetVisualNormalizedWorldPosition(Vector2.right));
            var side = Vector2.Distance(bottomLeft, bottomRight);
            if (side < 1f)
            {
                return false;
            }

            // Center right over the Master's weapon-hand / upper-torso zone.
            var anchorNorm = track.OwnerId == PlayerId.AI
                ? new Vector2(0.45f, 0.48f)
                : new Vector2(0.55f, 0.48f);
            var center = (Vector2)track.Root.InverseTransformPoint(
                track.View.GetVisualNormalizedWorldPosition(anchorNorm));
            var rect = track.GraphicImage.rectTransform;
            rect.anchoredPosition = center;
            rect.sizeDelta = Vector2.one * (side * CellSizeScale);
            rect.localScale = new Vector3(track.OwnerId == PlayerId.AI ? -1f : 1f, 1f, 1f);
            rect.localRotation = Quaternion.identity;
            return true;
        }

        private void LateUpdate()
        {
            if (!_playerTrack.Playing && !_aiTrack.Playing)
            {
                return;
            }

            var now = Time.unscaledTime;
            if (_playerTrack.Playing) UpdateTrack(_playerTrack, now);
            if (_aiTrack.Playing) UpdateTrack(_aiTrack, now);
        }

        private static void UpdateTrack(Track track, float now)
        {
            var age = Mathf.Max(0f, now - track.StartedAt);
            track.ElapsedSeconds = age;
            if (age >= DurationSeconds)
            {
                CancelTrack(track);
                return;
            }

            if (!UpdateTrackLayout(track))
            {
                CancelTrack(track);
                return;
            }

            var frameIndex = Mathf.Min(FrameCount - 1, Mathf.FloorToInt(age * FramesPerSecond));
            track.GraphicImage.sprite = s_frames[frameIndex];
            var alpha = age < AnimationDurationSeconds
                ? 1f
                : Mathf.Clamp01((DurationSeconds - age) / FadeDurationSeconds);
            track.GraphicImage.color = new Color(1f, 1f, 1f, alpha);
        }

        private static void CancelTrack(Track track)
        {
            track.Playing = false;
            track.ElapsedSeconds = 0f;
            track.View = null;
            track.Tile = null;
            track.Board = null;
            track.BodyImage = null;
            track.RuntimeId = null;
            if (track.Root != null)
            {
                track.Root.gameObject.SetActive(false);
            }
        }

        private static void DestroyOverlay(Track track)
        {
            CancelTrack(track);
            if (track.Root == null)
            {
                return;
            }

            var go = track.Root.gameObject;
            track.Root = null;
            track.OverlayCanvas = null;
            track.GraphicImage = null;
            if (UnityEngine.Application.isPlaying) Destroy(go);
            else DestroyImmediate(go);
        }

        private void OnDisable()
        {
            Cancel();
        }

        private void OnDestroy()
        {
            DestroyOverlay(_playerTrack);
            DestroyOverlay(_aiTrack);
            ResetObserver();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache()
        {
            s_frames = null;
        }
    }
}
