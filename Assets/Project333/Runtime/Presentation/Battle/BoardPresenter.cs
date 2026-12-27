using System;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using TMPro;
using UnityEngine;

namespace Project333.Runtime.Presentation.Battle
{
    public sealed class BoardPresenter : MonoBehaviour
    {
        [SerializeField] private Transform _playerBoardRoot;
        [SerializeField] private Transform _aiBoardRoot;
        [SerializeField] private TileView[] _playerTileViews = Array.Empty<TileView>();
        [SerializeField] private TileView[] _aiTileViews = Array.Empty<TileView>();

        [Header("Responsive Board Layout")]
        [SerializeField] private bool _useResponsiveLayout = true;
        [SerializeField] private bool _respectSafeArea = true;
        [Range(0.1f, 1f)]
        [SerializeField] private float _safeAreaHeightUsage = 0.9f;
        [Min(0f)]
        [SerializeField] private float _outerHorizontalPadding = 24f;
        [Min(0f)]
        [SerializeField] private float _centerGap = 48f;
        [Min(0f)]
        [SerializeField] private float _boardOutwardOffset = 170f;
        [SerializeField] private Vector2 _tileGap = new Vector2(8f, 8f);
        [Min(0.1f)]
        [SerializeField] private float _tileAspectRatio = 1f;

        [Header("Occupant Stat Bar")]
        [Tooltip("All summoned occupant ATK/HP labels use this TMP font. Leave empty to use each tile's existing font.")]
        [SerializeField] private TMP_FontAsset _occupantStatFont;

        private BiochemicalGasVfx _biochemicalGasVfx;
        private WhitePhosphorusTileFlameVfx _whitePhosphorusTileFlameVfx;
        private FirewallRowEmberVfx _firewallRowEmberVfx;
        private TileTextView[] _playerTileTextViews = Array.Empty<TileTextView>();
        private TileTextView[] _aiTileTextViews = Array.Empty<TileTextView>();
        private int _lastScreenWidth = -1;
        private int _lastScreenHeight = -1;
        private Rect _lastSafeArea;
        private bool _hasAppliedResponsiveLayout;
        private readonly Vector3[] _tileEdgeCorners = new Vector3[4];
        private bool _playerRightEdgeCacheValid;
        private bool _playerRightEdgeCacheResult;
        private Vector3 _playerRightEdgeCacheWorld;
        private int _playerRightEdgeCacheFrame = -1;
        private Vector3 _playerRightEdgeCacheRootScale;
        private Vector3 _playerRightEdgeCacheRootPos;
        private bool _opponentLeftEdgeCacheValid;
        private bool _opponentLeftEdgeCacheResult;
        private Vector3 _opponentLeftEdgeCacheWorld;
        private int _opponentLeftEdgeCacheFrame = -1;
        private Vector3 _opponentLeftEdgeCacheRootScale;
        private Vector3 _opponentLeftEdgeCacheRootPos;

        internal int TileEdgeScanCount { get; private set; }

        public TileView[] PlayerTileViews => _playerTileViews;

        public TileView[] AITileViews => _aiTileViews;

        private void InvalidateTileEdgeCaches()
        {
            _playerRightEdgeCacheValid = false;
            _opponentLeftEdgeCacheValid = false;
        }

        private bool CanReuseEdgeCache(
            bool cacheValid,
            int cacheFrame,
            Transform boardRoot,
            Vector3 cachedScale,
            Vector3 cachedPos)
        {
            if (!cacheValid || !UnityEngine.Application.isPlaying)
            {
                return false;
            }

            if (boardRoot != null)
            {
                if (boardRoot.lossyScale != cachedScale || boardRoot.position != cachedPos)
                {
                    return false;
                }
            }

            if (_useResponsiveLayout && _hasAppliedResponsiveLayout)
            {
                return _lastScreenWidth == Screen.width && _lastScreenHeight == Screen.height;
            }

            return cacheFrame == Time.frameCount;
        }

        public bool TryGetPlayerTilesRightEdgeWorldPosition(out Vector3 rightEdgeWorldPosition)
        {
            EnsureTileRegistry();
            if (CanReuseEdgeCache(
                    _playerRightEdgeCacheValid,
                    _playerRightEdgeCacheFrame,
                    _playerBoardRoot,
                    _playerRightEdgeCacheRootScale,
                    _playerRightEdgeCacheRootPos))
            {
                rightEdgeWorldPosition = _playerRightEdgeCacheWorld;
                return _playerRightEdgeCacheResult;
            }

            TileEdgeScanCount++;
            rightEdgeWorldPosition = default;
            if (_playerTileViews == null || _playerTileViews.Length == 0)
            {
                return false;
            }

            var found = false;
            var maxRightX = float.NegativeInfinity;
            for (var i = 0; i < _playerTileViews.Length; i++)
            {
                var tileTextView = GetCachedTileTextView(_playerTileViews, ref _playerTileTextViews, i);
                var tileImageRect = tileTextView != null ? tileTextView.GetTileImageRectTransform() : null;
                if (tileImageRect == null)
                {
                    continue;
                }

                tileImageRect.GetWorldCorners(_tileEdgeCorners);
                for (var c = 0; c < 4; c++)
                {
                    if (!found || _tileEdgeCorners[c].x > maxRightX)
                    {
                        maxRightX = _tileEdgeCorners[c].x;
                        rightEdgeWorldPosition = _tileEdgeCorners[c];
                        found = true;
                    }
                }
            }

            if (UnityEngine.Application.isPlaying)
            {
                _playerRightEdgeCacheValid = true;
                _playerRightEdgeCacheResult = found;
                _playerRightEdgeCacheWorld = rightEdgeWorldPosition;
                _playerRightEdgeCacheFrame = Time.frameCount;
                if (_playerBoardRoot != null)
                {
                    _playerRightEdgeCacheRootScale = _playerBoardRoot.lossyScale;
                    _playerRightEdgeCacheRootPos = _playerBoardRoot.position;
                }
            }

            return found;
        }

        public bool TryGetOpponentTilesLeftEdgeWorldPosition(out Vector3 leftEdgeWorldPosition)
        {
            EnsureTileRegistry();
            if (CanReuseEdgeCache(
                    _opponentLeftEdgeCacheValid,
                    _opponentLeftEdgeCacheFrame,
                    _aiBoardRoot,
                    _opponentLeftEdgeCacheRootScale,
                    _opponentLeftEdgeCacheRootPos))
            {
                leftEdgeWorldPosition = _opponentLeftEdgeCacheWorld;
                return _opponentLeftEdgeCacheResult;
            }

            TileEdgeScanCount++;
            leftEdgeWorldPosition = default;
            if (_aiTileViews == null || _aiTileViews.Length == 0)
            {
                return false;
            }

            var found = false;
            var minLeftX = float.PositiveInfinity;
            for (var i = 0; i < _aiTileViews.Length; i++)
            {
                var tileTextView = GetCachedTileTextView(_aiTileViews, ref _aiTileTextViews, i);
                var tileImageRect = tileTextView != null ? tileTextView.GetTileImageRectTransform() : null;
                if (tileImageRect == null)
                {
                    continue;
                }

                tileImageRect.GetWorldCorners(_tileEdgeCorners);
                for (var c = 0; c < 4; c++)
                {
                    if (!found || _tileEdgeCorners[c].x < minLeftX)
                    {
                        minLeftX = _tileEdgeCorners[c].x;
                        leftEdgeWorldPosition = _tileEdgeCorners[c];
                        found = true;
                    }
                }
            }

            if (UnityEngine.Application.isPlaying)
            {
                _opponentLeftEdgeCacheValid = true;
                _opponentLeftEdgeCacheResult = found;
                _opponentLeftEdgeCacheWorld = leftEdgeWorldPosition;
                _opponentLeftEdgeCacheFrame = Time.frameCount;
                if (_aiBoardRoot != null)
                {
                    _opponentLeftEdgeCacheRootScale = _aiBoardRoot.lossyScale;
                    _opponentLeftEdgeCacheRootPos = _aiBoardRoot.position;
                }
            }

            return found;
        }

        public bool TryGetCenterGapHorizontalScreenBounds(out Vector2 screenBoundsX)
        {
            screenBoundsX = default;
            if (!TryGetPlayerTilesRightEdgeWorldPosition(out var playerRightWorld) ||
                !TryGetOpponentTilesLeftEdgeWorldPosition(out var opponentLeftWorld))
            {
                return false;
            }

            var camera = ResolveBoardScreenCamera();
            var leftX = RectTransformUtility.WorldToScreenPoint(camera, playerRightWorld).x;
            var rightX = RectTransformUtility.WorldToScreenPoint(camera, opponentLeftWorld).x;
            if (leftX >= rightX)
            {
                return false;
            }

            screenBoundsX = new Vector2(leftX, rightX);
            return true;
        }

        private Camera ResolveBoardScreenCamera()
        {
            var canvas = FindBoardTileCanvas(_playerTileViews) ?? FindBoardTileCanvas(_aiTileViews);
            var rootCanvas = canvas != null && canvas.rootCanvas != null ? canvas.rootCanvas : canvas;
            return rootCanvas != null && rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? rootCanvas.worldCamera
                : null;
        }

        private static Canvas FindBoardTileCanvas(TileView[] tileViews)
        {
            if (tileViews == null) return null;
            for (var i = 0; i < tileViews.Length; i++)
            {
                var tileView = tileViews[i];
                if (tileView == null) continue;
                var tileTextView = tileView.GetComponent<TileTextView>();
                var tileImageRect = tileTextView != null ? tileTextView.GetTileImageRectTransform() : null;
                var canvas = tileImageRect != null
                    ? tileImageRect.GetComponentInParent<Canvas>()
                    : tileView.GetComponentInParent<Canvas>();
                if (canvas != null) return canvas;
            }

            return null;
        }

        private void Awake()
        {
            RebuildTileRegistry();
            ApplyResponsiveLayout(true);
        }

        private void LateUpdate()
        {
            ApplyResponsiveLayout(false);
        }

        private void OnValidate()
        {
            _safeAreaHeightUsage = Mathf.Clamp(_safeAreaHeightUsage, 0.1f, 1f);
            _outerHorizontalPadding = Mathf.Max(0f, _outerHorizontalPadding);
            _centerGap = Mathf.Max(0f, _centerGap);
            _boardOutwardOffset = Mathf.Max(0f, _boardOutwardOffset);
            _tileGap = new Vector2(Mathf.Max(0f, _tileGap.x), Mathf.Max(0f, _tileGap.y));
            _tileAspectRatio = Mathf.Max(0.1f, _tileAspectRatio);

            if (!UnityEngine.Application.isPlaying)
            {
                RebuildTileRegistry();
                ApplyResponsiveLayout(true);
            }
        }

        public void RebuildTileRegistry()
        {
            _playerTileViews = CollectDirectChildTileViews(_playerBoardRoot);
            _aiTileViews = CollectDirectChildTileViews(_aiBoardRoot);
            _playerTileTextViews = CollectTileTextViews(_playerTileViews);
            _aiTileTextViews = CollectTileTextViews(_aiTileViews);
            InvalidateTileEdgeCaches();

            ConfigureTileViews(_playerTileViews, _playerTileTextViews, PlayerId.Player, _occupantStatFont);
            ConfigureTileViews(_aiTileViews, _aiTileTextViews, PlayerId.AI, _occupantStatFont);
        }

        [ContextMenu("Apply Responsive Board Layout")]
        public void ApplyResponsiveLayoutNow()
        {
            RebuildTileRegistry();
            ApplyResponsiveLayout(true);
        }

        public void Present(BattleState battleState)
        {
            EnsureTileRegistry();

            TileTextView.BeginBoardPresentSpellPowerScope(battleState);
            try
            {
                PresentBoard(
                    battleState == null ? null : battleState.PlayerBoard,
                    _playerTileViews,
                    ref _playerTileTextViews,
                    battleState);

                PresentBoard(
                    battleState == null ? null : battleState.AIBoard,
                    _aiTileViews,
                    ref _aiTileTextViews,
                    battleState);
            }
            finally
            {
                TileTextView.EndBoardPresentSpellPowerScope();
            }

            if (_biochemicalGasVfx == null && battleState != null && battleState.PersistentEffects.Count > 0)
                _biochemicalGasVfx = gameObject.GetComponent<BiochemicalGasVfx>() ?? gameObject.AddComponent<BiochemicalGasVfx>();
            _biochemicalGasVfx?.Present(battleState, _playerTileViews, _aiTileViews);

            if (_whitePhosphorusTileFlameVfx == null && battleState != null && battleState.PersistentEffects.Count > 0)
                _whitePhosphorusTileFlameVfx = gameObject.GetComponent<WhitePhosphorusTileFlameVfx>() ?? gameObject.AddComponent<WhitePhosphorusTileFlameVfx>();
            _whitePhosphorusTileFlameVfx?.Present(battleState, _playerTileViews, _aiTileViews);

            // CC-20261218-16: faint embers on a Firewall row between its turn-start triggers.
            if (_firewallRowEmberVfx == null && battleState != null && battleState.PersistentEffects.Count > 0)
            {
                _firewallRowEmberVfx = gameObject.GetComponent<FirewallRowEmberVfx>();
                if (_firewallRowEmberVfx == null) _firewallRowEmberVfx = gameObject.AddComponent<FirewallRowEmberVfx>();
            }
            if (_firewallRowEmberVfx != null) _firewallRowEmberVfx.Present(battleState, _playerTileViews, _aiTileViews);
        }

        private void EnsureTileRegistry()
        {
            if (_playerTileViews.Length == 0 && _playerBoardRoot != null)
            {
                RebuildTileRegistry();
            }

            if (_aiTileViews.Length == 0 && _aiBoardRoot != null)
            {
                RebuildTileRegistry();
            }
        }

        private void ApplyResponsiveLayout(bool force)
        {
            if (!_useResponsiveLayout || Screen.width <= 0 || Screen.height <= 0)
            {
                return;
            }

            var safeArea = _respectSafeArea
                ? Screen.safeArea
                : new Rect(0f, 0f, Screen.width, Screen.height);
            if (!force &&
                _hasAppliedResponsiveLayout &&
                _lastScreenWidth == Screen.width &&
                _lastScreenHeight == Screen.height &&
                _lastSafeArea == safeArea)
            {
                return;
            }

            EnsureTileRegistry();
            var layout = BoardResponsiveLayoutCalculator.CalculateForBattle(
                Screen.width,
                Screen.height,
                safeArea,
                _safeAreaHeightUsage,
                _outerHorizontalPadding,
                _centerGap,
                _tileGap,
                _tileAspectRatio,
                _boardOutwardOffset);

            ApplyResponsiveLayout(_playerTileViews, ref _playerTileTextViews, PlayerId.Player, layout);
            ApplyResponsiveLayout(_aiTileViews, ref _aiTileTextViews, PlayerId.AI, layout);

            _lastScreenWidth = Screen.width;
            _lastScreenHeight = Screen.height;
            _lastSafeArea = safeArea;
            _hasAppliedResponsiveLayout = true;
            InvalidateTileEdgeCaches();
        }

        private static void ApplyResponsiveLayout(
            TileView[] tileViews,
            ref TileTextView[] tileTextViews,
            PlayerId ownerId,
            BoardResponsiveLayout layout)
        {
            if (tileViews == null)
            {
                return;
            }

            for (var i = 0; i < tileViews.Length; i++)
            {
                var tileView = tileViews[i];
                if (tileView == null)
                {
                    continue;
                }

                var coord = tileView.Coord;
                var tileCenter = layout.GetTileCenter(ownerId, coord);
                var tileTextView = GetCachedTileTextView(tileViews, ref tileTextViews, i);
                tileTextView?.ApplyResponsiveTileLayout(tileCenter, layout.TileSize);
            }
        }

        private static TileView[] CollectDirectChildTileViews(Transform root)
        {
            if (root == null)
            {
                return Array.Empty<TileView>();
            }

            var tileViews = new TileView[root.childCount];
            for (var i = 0; i < root.childCount; i++)
            {
                tileViews[i] = root.GetChild(i).GetComponent<TileView>();
            }

            return tileViews;
        }

        private static TileTextView[] CollectTileTextViews(TileView[] tileViews)
        {
            if (tileViews == null || tileViews.Length == 0)
            {
                return Array.Empty<TileTextView>();
            }

            var textViews = new TileTextView[tileViews.Length];
            for (var i = 0; i < tileViews.Length; i++)
            {
                textViews[i] = tileViews[i] != null ? tileViews[i].GetComponent<TileTextView>() : null;
            }

            return textViews;
        }

        private static TileTextView GetCachedTileTextView(
            TileView[] tileViews,
            ref TileTextView[] tileTextViews,
            int index)
        {
            if (tileViews == null || index < 0 || index >= tileViews.Length)
            {
                return null;
            }

            var tileView = tileViews[index];
            if (tileView == null)
            {
                return null;
            }

            if (tileTextViews == null || tileTextViews.Length != tileViews.Length)
            {
                tileTextViews = CollectTileTextViews(tileViews);
            }

            var cached = tileTextViews[index];
            if (cached == null)
            {
                cached = tileView.GetComponent<TileTextView>();
                tileTextViews[index] = cached;
            }

            return cached;
        }

        private static void ConfigureTileViews(
            TileView[] tileViews,
            TileTextView[] tileTextViews,
            PlayerId ownerId,
            TMP_FontAsset occupantStatFont)
        {
            var maxCount = Math.Min(tileViews.Length, BoardPresenterLayout.TilesPerSide);

            for (var i = 0; i < maxCount; i++)
            {
                var tileView = tileViews[i];
                if (tileView == null)
                {
                    continue;
                }

                var coord = BoardPresenterLayout.GetCoordForIndex(i);
                tileView.Configure(ownerId, coord.Column, coord.Row);
                var textView = tileTextViews != null && i < tileTextViews.Length
                    ? tileTextViews[i]
                    : tileView.GetComponent<TileTextView>();
                textView?.ConfigureOccupantStatFont(occupantStatFont);
            }
        }

        private static void PresentBoard(
            BoardState boardState,
            TileView[] tileViews,
            ref TileTextView[] tileTextViews,
            BattleState battleState)
        {
            for (var i = 0; i < tileViews.Length; i++)
            {
                var tileView = tileViews[i];
                if (tileView == null)
                {
                    continue;
                }

                var occupant = boardState == null
                    ? null
                    : boardState.GetOccupant(tileView.Coord);

                GetCachedTileTextView(tileViews, ref tileTextViews, i)?.SetAttackIndicatorBattle(battleState);
                tileView.Present(occupant);
            }
        }
    }
}
