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
    /// Non-blocking golden-cyan light-beam VFX played when RelicCollector steals an equipped weapon
    /// from the opponent Master and equips it to the friendly Master. Works identically for local
    /// and online projected states without altering combat rules.
    /// </summary>
    public sealed class WeaponStealVfx : MonoBehaviour
    {
        public const float DurationSeconds = 0.78f;
        public const int OverlaySortingOrder = 4912;

        private readonly Track _track = new Track();
        private Dictionary<(PlayerId, string), WeaponSample> _previousWeapons =
            new Dictionary<(PlayerId, string), WeaponSample>();
        private Dictionary<(PlayerId, string), WeaponSample> _currentWeapons =
            new Dictionary<(PlayerId, string), WeaponSample>();
        private HashSet<string> _previousCollectorsPlayer = new HashSet<string>(StringComparer.Ordinal);
        private HashSet<string> _previousCollectorsAi = new HashSet<string>(StringComparer.Ordinal);
        private HashSet<string> _currentCollectorsPlayer = new HashSet<string>(StringComparer.Ordinal);
        private HashSet<string> _currentCollectorsAi = new HashSet<string>(StringComparer.Ordinal);
        private bool _hasBaseline;
        private bool _suppressNextObserve;
        private BattleWeaponEvent _lastConsumedStolenEvent;

        private struct WeaponSample
        {
            public string RuntimeId;
            public string CardId;
            public int Durability;
            public int AttackBonus;
        }

        private sealed class Track
        {
            public PlayerId DonorOwner;
            public PlayerId ReceiverOwner;
            public string DonorRuntimeId;
            public string ReceiverRuntimeId;
            public TileView DonorTile;
            public TileTextView DonorView;
            public TileView ReceiverTile;
            public TileTextView ReceiverView;
            public BoardPresenter Board;
            public RectTransform Root;
            public Canvas OverlayCanvas;
            public WeaponStealBeamGraphic Graphic;
            public float StartedAt;
            public float ElapsedSeconds;
            public bool Playing;
            public Vector2 LastStartLocal;
            public Vector2 LastEndLocal;
            public float LastCellSide;
        }

        public bool IsPlaying => _track.Playing;
        public PlayerId ActiveDonorOwner => _track.DonorOwner;
        public PlayerId ActiveReceiverOwner => _track.ReceiverOwner;
        public float ElapsedSeconds => _track.Playing ? _track.ElapsedSeconds : 0f;
        public Canvas OverlayCanvas => _track.Playing ? _track.OverlayCanvas : null;
        public Graphic OverlayGraphic => _track.Playing ? _track.Graphic : null;

        public void SuppressNextState() => _suppressNextObserve = true;

        public void ResetObserver()
        {
            CancelTrack();
            _previousWeapons.Clear();
            _currentWeapons.Clear();
            _previousCollectorsPlayer.Clear();
            _previousCollectorsAi.Clear();
            _currentCollectorsPlayer.Clear();
            _currentCollectorsAi.Clear();
            _hasBaseline = false;
            _suppressNextObserve = false;
            _lastConsumedStolenEvent = null;
        }

        public void Cancel() => ResetObserver();

        /// <summary>
        /// Called AFTER the board has applied a confirmed local or projected state.
        /// Returns true when a weapon-steal light beam started.
        /// </summary>
        public bool Observe(BattleState state, BoardPresenter board)
        {
            if (state == null || board == null)
            {
                Cancel();
                return false;
            }

            _currentWeapons.Clear();
            _currentCollectorsPlayer.Clear();
            _currentCollectorsAi.Clear();

            CollectBoard(state.PlayerBoard, PlayerId.Player, _currentWeapons, _currentCollectorsPlayer);
            CollectBoard(state.AIBoard, PlayerId.AI, _currentWeapons, _currentCollectorsAi);

            var silent = !_hasBaseline || _suppressNextObserve;
            var hasSteal = false;
            var stealDonor = PlayerId.AI;
            var stealReceiver = PlayerId.Player;
            string donorRuntimeId = null;
            string receiverRuntimeId = null;

            if (silent)
            {
                ConsumeLatestStolenEvent(state);
            }
            else
            {
                var newPlayerCollector = HasAnyNewId(_currentCollectorsPlayer, _previousCollectorsPlayer);
                var newAiCollector = HasAnyNewId(_currentCollectorsAi, _previousCollectorsAi);
                var stolenEvent = ConsumeLatestStolenEvent(state);

                if (DetectStealDirection(
                        PlayerId.AI, PlayerId.Player, newPlayerCollector, stolenEvent,
                        out donorRuntimeId, out receiverRuntimeId))
                {
                    hasSteal = true;
                    stealDonor = PlayerId.AI;
                    stealReceiver = PlayerId.Player;
                }
                else if (DetectStealDirection(
                        PlayerId.Player, PlayerId.AI, newAiCollector, stolenEvent,
                        out donorRuntimeId, out receiverRuntimeId))
                {
                    hasSteal = true;
                    stealDonor = PlayerId.Player;
                    stealReceiver = PlayerId.AI;
                }
            }

            var swapWeapons = _previousWeapons;
            _previousWeapons = _currentWeapons;
            _currentWeapons = swapWeapons;

            var swapP = _previousCollectorsPlayer;
            _previousCollectorsPlayer = _currentCollectorsPlayer;
            _currentCollectorsPlayer = swapP;

            var swapA = _previousCollectorsAi;
            _previousCollectorsAi = _currentCollectorsAi;
            _currentCollectorsAi = swapA;

            _hasBaseline = true;
            _suppressNextObserve = false;

            if (!hasSteal)
            {
                return false;
            }

            var donorTile = FindTile(board, stealDonor, donorRuntimeId);
            var receiverTile = FindTile(board, stealReceiver, receiverRuntimeId);
            if (donorTile == null || receiverTile == null)
            {
                return false;
            }

            return Play(
                donorTile.GetComponent<TileTextView>(),
                donorRuntimeId,
                stealDonor,
                receiverTile.GetComponent<TileTextView>(),
                receiverRuntimeId,
                stealReceiver,
                board) > 0f;
        }

        public float Play(
            TileTextView donorView,
            string donorRuntimeId,
            PlayerId donorOwner,
            TileTextView receiverView,
            string receiverRuntimeId,
            PlayerId receiverOwner,
            BoardPresenter board = null)
        {
            CancelTrack();
            if (!isActiveAndEnabled ||
                donorView == null || !donorView.isActiveAndEnabled || string.IsNullOrEmpty(donorRuntimeId) ||
                receiverView == null || !receiverView.isActiveAndEnabled || string.IsNullOrEmpty(receiverRuntimeId))
            {
                return 0f;
            }

            if (string.IsNullOrEmpty(donorView.VisualRuntimeId)) donorView.Refresh();
            if (string.IsNullOrEmpty(receiverView.VisualRuntimeId)) receiverView.Refresh();

            var donorTile = donorView.GetComponent<TileView>();
            var receiverTile = receiverView.GetComponent<TileView>();
            if (donorTile == null || receiverTile == null)
            {
                return 0f;
            }

            var canvas = receiverView.GetVisualRootCanvas() ?? donorView.GetVisualRootCanvas();
            if (canvas == null || !canvas.isActiveAndEnabled)
            {
                return 0f;
            }

            var rootCanvas = canvas.rootCanvas != null ? canvas.rootCanvas : canvas;
            _track.DonorOwner = donorOwner;
            _track.ReceiverOwner = receiverOwner;
            _track.DonorRuntimeId = donorRuntimeId;
            _track.ReceiverRuntimeId = receiverRuntimeId;
            _track.DonorTile = donorTile;
            _track.DonorView = donorView;
            _track.ReceiverTile = receiverTile;
            _track.ReceiverView = receiverView;
            _track.Board = board;

            EnsureOverlay(rootCanvas);
            if (!UpdateTrackLayout())
            {
                CancelTrack();
                return 0f;
            }

            _track.StartedAt = Time.unscaledTime;
            _track.ElapsedSeconds = 0f;
            _track.Playing = true;
            _track.Root.gameObject.SetActive(true);
            _track.OverlayCanvas.overrideSorting = true;
            _track.OverlayCanvas.sortingLayerID = rootCanvas.sortingLayerID;
            _track.OverlayCanvas.sortingOrder = OverlaySortingOrder;
            _track.Graphic.Present(_track.LastStartLocal, _track.LastEndLocal, _track.LastCellSide, 0f);
            return DurationSeconds;
        }

        public void Sample(float elapsedSeconds)
        {
            if (!_track.Playing)
            {
                return;
            }

            var clamped = Mathf.Max(0f, elapsedSeconds);
            _track.StartedAt = Time.unscaledTime - clamped;
            UpdateTrack(Time.unscaledTime);
            Canvas.ForceUpdateCanvases();
        }

        private bool DetectStealDirection(
            PlayerId donorOwner,
            PlayerId receiverOwner,
            bool newCollectorOnReceiverBoard,
            BattleWeaponEvent stolenEvent,
            out string donorRuntimeId,
            out string receiverRuntimeId)
        {
            donorRuntimeId = null;
            receiverRuntimeId = null;

            if (!TryGetMasterSample(_previousWeapons, donorOwner, out var prevDonor) ||
                !TryGetMasterSample(_currentWeapons, donorOwner, out var currDonor) ||
                !TryGetMasterSample(_previousWeapons, receiverOwner, out var prevReceiver) ||
                !TryGetMasterSample(_currentWeapons, receiverOwner, out var currReceiver))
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

            donorRuntimeId = currDonor.RuntimeId;
            receiverRuntimeId = currReceiver.RuntimeId;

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

            var receiverChanged =
                !string.Equals(prevReceiver.CardId, currReceiver.CardId, StringComparison.Ordinal) ||
                prevReceiver.Durability != currReceiver.Durability ||
                prevReceiver.AttackBonus != currReceiver.AttackBonus;
            return receiverChanged;
        }

        private BattleWeaponEvent ConsumeLatestStolenEvent(BattleState state)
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

        private static void CollectBoard(
            BoardState board,
            PlayerId ownerId,
            Dictionary<(PlayerId, string), WeaponSample> weapons,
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
                    weapons[(ownerId, occupant.RuntimeId)] = new WeaponSample
                    {
                        RuntimeId = occupant.RuntimeId,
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

        private static TileView FindTile(BoardPresenter board, PlayerId owner, string runtimeId)
        {
            var tiles = owner == PlayerId.Player ? board.PlayerTileViews : board.AITileViews;
            if (tiles == null || string.IsNullOrEmpty(runtimeId))
            {
                return null;
            }

            for (var i = 0; i < tiles.Length; i++)
            {
                var tile = tiles[i];
                if (tile != null && tile.CurrentOccupantRuntimeId == runtimeId)
                {
                    return tile;
                }
            }

            return null;
        }

        private void EnsureOverlay(Canvas rootCanvas)
        {
            if (_track.Root == null)
            {
                var host = new GameObject(
                    "WeaponStealOverlay",
                    typeof(RectTransform),
                    typeof(Canvas),
                    typeof(CanvasGroup));
                host.hideFlags = HideFlags.DontSave;
                host.SetActive(false);
                _track.Root = host.GetComponent<RectTransform>();
                _track.OverlayCanvas = host.GetComponent<Canvas>();
                var group = host.GetComponent<CanvasGroup>();
                group.blocksRaycasts = false;
                group.interactable = false;

                var graphicNode = new GameObject(
                    "WeaponStealBeamGraphic",
                    typeof(RectTransform),
                    typeof(CanvasRenderer));
                graphicNode.hideFlags = HideFlags.DontSave;
                var rect = graphicNode.GetComponent<RectTransform>();
                rect.SetParent(_track.Root, false);
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
                _track.Graphic = graphicNode.AddComponent<WeaponStealBeamGraphic>();
                _track.Graphic.raycastTarget = false;
            }

            _track.Root.SetParent(rootCanvas.transform, false);
            _track.Root.anchorMin = Vector2.zero;
            _track.Root.anchorMax = Vector2.one;
            _track.Root.offsetMin = Vector2.zero;
            _track.Root.offsetMax = Vector2.zero;
            _track.Root.localScale = Vector3.one;
            _track.Root.localRotation = Quaternion.identity;
            _track.OverlayCanvas.overrideSorting = true;
            _track.OverlayCanvas.sortingLayerID = rootCanvas.sortingLayerID;
            _track.OverlayCanvas.sortingOrder = OverlaySortingOrder;
        }

        private bool UpdateTrackLayout()
        {
            if (_track.Root == null ||
                _track.Root.parent == null ||
                !_track.Root.parent.gameObject.activeInHierarchy ||
                _track.Root.rect.width <= 0f ||
                _track.Root.rect.height <= 0f)
            {
                return false;
            }

            RebindTileIfMoved(_track.Board, _track.DonorOwner, _track.DonorRuntimeId, ref _track.DonorTile, ref _track.DonorView);
            RebindTileIfMoved(_track.Board, _track.ReceiverOwner, _track.ReceiverRuntimeId, ref _track.ReceiverTile, ref _track.ReceiverView);

            if (!IsValidMasterView(_track.DonorTile, _track.DonorView, _track.DonorRuntimeId) ||
                !IsValidMasterView(_track.ReceiverTile, _track.ReceiverView, _track.ReceiverRuntimeId))
            {
                return false;
            }

            var donorNorm = _track.DonorOwner == PlayerId.AI
                ? new Vector2(0.46f, 0.48f)
                : new Vector2(0.54f, 0.48f);
            var receiverNorm = _track.ReceiverOwner == PlayerId.AI
                ? new Vector2(0.46f, 0.48f)
                : new Vector2(0.54f, 0.48f);

            var start = (Vector2)_track.Root.InverseTransformPoint(
                _track.DonorView.GetVisualNormalizedWorldPosition(donorNorm));
            var end = (Vector2)_track.Root.InverseTransformPoint(
                _track.ReceiverView.GetVisualNormalizedWorldPosition(receiverNorm));

            var bl = (Vector2)_track.Root.InverseTransformPoint(
                _track.ReceiverView.GetVisualNormalizedWorldPosition(Vector2.zero));
            var br = (Vector2)_track.Root.InverseTransformPoint(
                _track.ReceiverView.GetVisualNormalizedWorldPosition(Vector2.right));
            var cellSide = Vector2.Distance(bl, br);
            if (cellSide < 1f)
            {
                return false;
            }

            _track.LastStartLocal = start;
            _track.LastEndLocal = end;
            _track.LastCellSide = cellSide;
            return true;
        }

        private static void RebindTileIfMoved(
            BoardPresenter board,
            PlayerId owner,
            string runtimeId,
            ref TileView tile,
            ref TileTextView view)
        {
            if (tile != null && tile.CurrentOccupantRuntimeId == runtimeId)
            {
                return;
            }

            if (board == null)
            {
                return;
            }

            var found = FindTile(board, owner, runtimeId);
            if (found != null)
            {
                tile = found;
                view = found.GetComponent<TileTextView>();
            }
        }

        private static bool IsValidMasterView(TileView tile, TileTextView view, string runtimeId)
        {
            var occupant = tile == null ? null : tile.CurrentOccupant;
            if (view != null && string.IsNullOrEmpty(view.VisualRuntimeId) &&
                tile != null && tile.CurrentOccupantRuntimeId == runtimeId)
            {
                view.Refresh();
            }

            return view != null &&
                   view.isActiveAndEnabled &&
                   !view.IsDeathPresentation &&
                   tile != null &&
                   tile.CurrentOccupantRuntimeId == runtimeId &&
                   view.VisualRuntimeId == runtimeId &&
                   occupant != null &&
                   occupant.IsAlive &&
                   occupant.Kind == OccupantKind.Master;
        }

        private void LateUpdate()
        {
            if (!_track.Playing)
            {
                return;
            }

            UpdateTrack(Time.unscaledTime);
        }

        private void UpdateTrack(float now)
        {
            var age = Mathf.Max(0f, now - _track.StartedAt);
            _track.ElapsedSeconds = age;
            if (age >= DurationSeconds)
            {
                CancelTrack();
                return;
            }

            if (!UpdateTrackLayout())
            {
                CancelTrack();
                return;
            }

            var norm = Mathf.Clamp01(age / DurationSeconds);
            _track.Graphic.Present(_track.LastStartLocal, _track.LastEndLocal, _track.LastCellSide, norm);
        }

        private void CancelTrack()
        {
            _track.Playing = false;
            _track.ElapsedSeconds = 0f;
            _track.DonorTile = null;
            _track.DonorView = null;
            _track.ReceiverTile = null;
            _track.ReceiverView = null;
            _track.Board = null;
            _track.DonorRuntimeId = null;
            _track.ReceiverRuntimeId = null;
            if (_track.Root != null)
            {
                _track.Root.gameObject.SetActive(false);
            }
        }

        private void OnDisable() => Cancel();

        private void OnDestroy()
        {
            CancelTrack();
            if (_track.Root != null)
            {
                var go = _track.Root.gameObject;
                _track.Root = null;
                _track.OverlayCanvas = null;
                _track.Graphic = null;
                if (UnityEngine.Application.isPlaying) Destroy(go);
                else DestroyImmediate(go);
            }
            ResetObserver();
        }
    }

    /// <summary>
    /// Procedural pixel-styled arcing golden-cyan relic light beam + extraction/arrival starbursts + spark motes.
    /// Zero allocations per frame; draws directly into the UI VertexHelper.
    /// </summary>
    public sealed class WeaponStealBeamGraphic : MaskableGraphic
    {
        private static readonly Color GoldOuter = new Color(0.996f, 0.682f, 0.204f, 1f);   // #FEAE34
        private static readonly Color GoldBright = new Color(0.996f, 0.906f, 0.380f, 1f);  // #FEE761
        private static readonly Color CyanOuter = new Color(0.000f, 0.584f, 0.914f, 1f);   // #0095E9
        private static readonly Color CyanBright = new Color(0.173f, 0.910f, 0.961f, 1f);  // #2CE8F5
        private static readonly Color CoreWhite = new Color(1f, 1f, 1f, 1f);

        private Vector2 _start;
        private Vector2 _end;
        private float _cellSide;
        private float _norm;
        private bool _hasSample;

        public void Present(Vector2 start, Vector2 end, float cellSide, float normalizedTime)
        {
            _start = start;
            _end = end;
            _cellSide = Mathf.Max(16f, cellSide);
            _norm = Mathf.Clamp01(normalizedTime);
            _hasSample = true;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (!_hasSample)
            {
                return;
            }

            var dist = Vector2.Distance(_start, _end);
            var arcHeight = Mathf.Clamp(dist * 0.24f, _cellSide * 0.38f, _cellSide * 1.15f);
            var control = (_start + _end) * 0.5f + new Vector2(0f, arcHeight);
            var px = Mathf.Max(2f, Mathf.Round(_cellSide / 36f));

            // Phase 1: Extraction starburst at opponent Master (0.00..0.34)
            if (_norm < 0.36f)
            {
                var p = Mathf.Clamp01(_norm / 0.34f);
                var alpha = Mathf.Sin(p * Mathf.PI);
                var radius = Mathf.Lerp(_cellSide * 0.10f, _cellSide * 0.34f, EaseOutQuad(p));
                DrawDiamondRing(vh, _start, radius, px * 2.2f, WithAlpha(GoldBright, alpha * 0.85f));
                DrawDiamondRing(vh, _start, radius * 0.72f, px * 1.4f, WithAlpha(CyanBright, alpha * 0.78f));
                DrawCrossFlash(vh, _start, radius * 1.25f, px * 1.8f, WithAlpha(CoreWhite, alpha * 0.92f));
                DrawBurstSparks(vh, _start, radius * 1.15f, p, 6, px * 1.6f, alpha);
            }

            // Phase 2: Curved light beam + braided arcane wisp + leading relic orb (0.04..0.84)
            if (_norm >= 0.03f && _norm <= 0.88f)
            {
                var headU = EaseInOutCubic(Mathf.Clamp01((_norm - 0.04f) / 0.56f));
                var tailU = EaseInOutCubic(Mathf.Clamp01((_norm - 0.22f) / 0.58f));
                var beamFade = _norm > 0.72f ? Mathf.Clamp01((0.88f - _norm) / 0.16f) : 1f;

                if (headU > tailU + 0.005f)
                {
                    const int segments = 24;
                    var outerW = Mathf.Max(px * 7.0f, _cellSide * 0.20f);
                    var midW = Mathf.Max(px * 3.6f, _cellSide * 0.105f);
                    var coreW = Mathf.Max(px * 1.7f, _cellSide * 0.048f);

                    // Outer amber-gold aura ribbon
                    DrawBezierRibbon(vh, _start, control, _end, tailU, headU, segments, outerW, 0f, 0f,
                        WithAlpha(GoldOuter, 0.42f * beamFade), WithAlpha(CyanOuter, 0.34f * beamFade));
                    // Mid bright golden-cyan ribbon
                    DrawBezierRibbon(vh, _start, control, _end, tailU, headU, segments, midW, 0f, 0f,
                        WithAlpha(GoldBright, 0.92f * beamFade), WithAlpha(CyanBright, 0.94f * beamFade));
                    // Secondary braided cyan-gold energy strand spiraling around the beam
                    DrawBezierRibbon(vh, _start, control, _end, tailU, headU, segments, Mathf.Max(px * 1.5f, _cellSide * 0.038f),
                        _cellSide * 0.095f, 14f,
                        WithAlpha(CyanBright, 0.88f * beamFade), WithAlpha(GoldBright, 0.84f * beamFade));
                    // Pure white hot core
                    DrawBezierRibbon(vh, _start, control, _end, tailU, headU, segments, coreW, 0f, 0f,
                        WithAlpha(CoreWhite, 0.98f * beamFade), WithAlpha(CoreWhite, 0.98f * beamFade));

                    // Leading relic orb while traveling
                    if (headU < 0.995f)
                    {
                        var headPos = EvalQuad(_start, control, _end, headU);
                        var orbR = Mathf.Max(px * 4.6f, _cellSide * 0.135f);
                        DrawFilledDiamond(vh, headPos, orbR * 1.45f, WithAlpha(GoldOuter, 0.48f * beamFade));
                        DrawFilledDiamond(vh, headPos, orbR, WithAlpha(CyanBright, 0.92f * beamFade));
                        DrawFilledDiamond(vh, headPos, orbR * 0.54f, WithAlpha(CoreWhite, 1f * beamFade));
                        DrawCrossFlash(vh, headPos, orbR * 1.9f, px * 1.5f, WithAlpha(GoldBright, 0.90f * beamFade));
                    }

                    // 12 trailing pixel spark motes along the active span
                    for (var i = 0; i < 12; i++)
                    {
                        var frac = (i + 0.5f) / 12f;
                        var u = Mathf.Lerp(tailU, headU, frac);
                        var pos = EvalQuad(_start, control, _end, u);
                        var phase = i * 2.17f + _norm * 9f;
                        var spread = _cellSide * (0.06f + 0.08f * ((i % 3) * 0.5f));
                        var offset = new Vector2(
                            Mathf.Cos(phase) * spread,
                            Mathf.Sin(phase * 1.3f) * spread + (1f - frac) * _cellSide * 0.08f);
                        var moteSize = px * ((i % 2 == 0) ? 1.8f : 1.3f);
                        var moteAlpha = beamFade * (0.35f + 0.65f * frac);
                        var moteColor = (i % 3 == 0) ? CyanBright : ((i % 3 == 1) ? GoldBright : CoreWhite);
                        DrawPixelSquare(vh, pos + offset, moteSize, WithAlpha(moteColor, moteAlpha));
                    }
                }
            }

            // Phase 3: Arrival equip burst at friendly Master (0.56..1.00)
            if (_norm >= 0.54f)
            {
                var p = Mathf.Clamp01((_norm - 0.54f) / 0.46f);
                var alpha = p < 0.25f ? (p / 0.25f) : Mathf.Clamp01((1f - p) / 0.75f);
                var radius = Mathf.Lerp(_cellSide * 0.12f, _cellSide * 0.44f, EaseOutQuad(p));
                DrawDiamondRing(vh, _end, radius, px * 2.6f, WithAlpha(GoldBright, alpha * 0.92f));
                DrawDiamondRing(vh, _end, radius * 0.68f, px * 1.7f, WithAlpha(CyanBright, alpha * 0.88f));
                if (p < 0.65f)
                {
                    var flashA = Mathf.Clamp01(1f - p / 0.65f);
                    DrawFilledDiamond(vh, _end, _cellSide * 0.12f * (1f - p * 0.5f), WithAlpha(CoreWhite, flashA * 0.95f));
                    DrawCrossFlash(vh, _end, radius * 1.35f, px * 2.0f, WithAlpha(CoreWhite, flashA * 0.92f));
                }
                DrawBurstSparks(vh, _end, radius * 1.25f, p, 8, px * 1.8f, alpha);
            }
        }

        private static void DrawBezierRibbon(
            VertexHelper vh,
            Vector2 p0,
            Vector2 p1,
            Vector2 p2,
            float tailU,
            float headU,
            int segments,
            float maxWidth,
            float waveAmplitude,
            float waveFrequency,
            Color tailColor,
            Color headColor)
        {
            var prevL = Vector2.zero;
            var prevR = Vector2.zero;
            var prevCol = tailColor;

            for (var i = 0; i <= segments; i++)
            {
                var segT = i / (float)segments;
                var u = Mathf.Lerp(tailU, headU, segT);
                var pos = EvalQuad(p0, p1, p2, u);
                var tan = EvalQuadTangent(p0, p1, p2, u);
                if (tan.sqrMagnitude < 1e-4f) tan = Vector2.right;
                else tan.Normalize();
                var perp = new Vector2(-tan.y, tan.x);

                if (waveAmplitude > 0f)
                {
                    var envelope = Mathf.Sin(segT * Mathf.PI);
                    pos += perp * (Mathf.Sin(u * waveFrequency) * waveAmplitude * envelope);
                }

                // Taper cleanly at tail and brighten toward head
                var taper = Mathf.Pow(Mathf.Sin(segT * Mathf.PI * 0.85f + 0.15f), 0.7f);
                var halfW = maxWidth * 0.5f * Mathf.Clamp01(taper);
                var curL = pos + perp * halfW;
                var curR = pos - perp * halfW;
                var curCol = Color.Lerp(tailColor, headColor, segT);
                curCol.a *= Mathf.Lerp(0.18f, 1f, segT);

                if (i > 0)
                {
                    AddQuad(vh, prevL, prevR, curR, curL, prevCol, prevCol, curCol, curCol);
                }

                prevL = curL;
                prevR = curR;
                prevCol = curCol;
            }
        }

        private static void DrawDiamondRing(VertexHelper vh, Vector2 center, float radius, float thickness, Color color)
        {
            var outerR = radius;
            var innerR = Mathf.Max(0f, radius - thickness);
            Vector2[] dirs = { Vector2.up, Vector2.right, Vector2.down, Vector2.left };
            for (var i = 0; i < 4; i++)
            {
                var d0 = dirs[i];
                var d1 = dirs[(i + 1) & 3];
                AddQuad(
                    vh,
                    center + d0 * outerR,
                    center + d0 * innerR,
                    center + d1 * innerR,
                    center + d1 * outerR,
                    color, color, color, color);
            }
        }

        private static void DrawFilledDiamond(VertexHelper vh, Vector2 center, float radius, Color color)
        {
            AddQuad(
                vh,
                center + new Vector2(0f, radius),
                center + new Vector2(radius, 0f),
                center + new Vector2(0f, -radius),
                center + new Vector2(-radius, 0f),
                color, color, color, color);
        }

        private static void DrawCrossFlash(VertexHelper vh, Vector2 center, float armLength, float thickness, Color color)
        {
            var h = thickness * 0.5f;
            var tipColor = WithAlpha(color, 0f);
            // Horizontal arms
            AddQuad(vh, center + new Vector2(-armLength, h), center + new Vector2(0f, h), center + new Vector2(0f, -h), center + new Vector2(-armLength, -h), tipColor, color, color, tipColor);
            AddQuad(vh, center + new Vector2(0f, h), center + new Vector2(armLength, h), center + new Vector2(armLength, -h), center + new Vector2(0f, -h), color, tipColor, tipColor, color);
            // Vertical arms
            AddQuad(vh, center + new Vector2(-h, armLength), center + new Vector2(h, armLength), center + new Vector2(h, 0f), center + new Vector2(-h, 0f), tipColor, tipColor, color, color);
            AddQuad(vh, center + new Vector2(-h, 0f), center + new Vector2(h, 0f), center + new Vector2(h, -armLength), center + new Vector2(-h, -armLength), color, color, tipColor, tipColor);
        }

        private static void DrawBurstSparks(VertexHelper vh, Vector2 center, float radius, float progress, int count, float size, float alpha)
        {
            for (var i = 0; i < count; i++)
            {
                var angle = (i / (float)count) * Mathf.PI * 2f + 0.39f;
                var r = radius * (0.65f + 0.45f * progress);
                var pos = center + new Vector2(Mathf.Cos(angle) * r, Mathf.Sin(angle) * r);
                var col = (i % 2 == 0) ? GoldBright : CyanBright;
                DrawPixelSquare(vh, pos, size * (1.1f - 0.5f * progress), WithAlpha(col, alpha));
            }
        }

        private static void DrawPixelSquare(VertexHelper vh, Vector2 center, float size, Color color)
        {
            var h = size * 0.5f;
            AddQuad(
                vh,
                center + new Vector2(-h, h),
                center + new Vector2(h, h),
                center + new Vector2(h, -h),
                center + new Vector2(-h, -h),
                color, color, color, color);
        }

        private static void AddQuad(
            VertexHelper vh,
            Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3,
            Color c0, Color c1, Color c2, Color c3)
        {
            var idx = vh.currentVertCount;
            vh.AddVert(p0, c0, Vector2.zero);
            vh.AddVert(p1, c1, Vector2.zero);
            vh.AddVert(p2, c2, Vector2.zero);
            vh.AddVert(p3, c3, Vector2.zero);
            vh.AddTriangle(idx, idx + 1, idx + 2);
            vh.AddTriangle(idx, idx + 2, idx + 3);
        }

        private static Vector2 EvalQuad(Vector2 p0, Vector2 p1, Vector2 p2, float u)
        {
            var inv = 1f - u;
            return inv * inv * p0 + 2f * inv * u * p1 + u * u * p2;
        }

        private static Vector2 EvalQuadTangent(Vector2 p0, Vector2 p1, Vector2 p2, float u)
        {
            return 2f * (1f - u) * (p1 - p0) + 2f * u * (p2 - p1);
        }

        private static float EaseOutQuad(float t) => 1f - (1f - t) * (1f - t);

        private static float EaseInOutCubic(float t) =>
            t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) * 0.5f;

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a = Mathf.Clamp01(alpha);
            return color;
        }
    }
}
