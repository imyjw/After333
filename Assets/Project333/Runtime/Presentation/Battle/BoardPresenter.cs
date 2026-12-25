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
        private int _lastScreenWidth = -1;
        private int _lastScreenHeight = -1;
        private Rect _lastSafeArea;
        private bool _hasAppliedResponsiveLayout;
        private readonly Vector3[] _tileEdgeCorners = new Vector3[4];

        public TileView[] PlayerTileViews => _playerTileViews;

        public TileView[] AITileViews => _aiTileViews;

        public bool TryGetPlayerTilesRightEdgeWorldPosition(out Vector3 rightEdgeWorldPosition)
        {
            EnsureTileRegistry();
            rightEdgeWorldPosition = default;
            if (_playerTileViews == null || _playerTileViews.Length == 0)
            {
                return false;
            }

            var found = false;
            var maxRightX = float.NegativeInfinity;
            for (var i = 0; i < _playerTileViews.Length; i++)
            {
                var tileView = _playerTileViews[i];
                if (tileView == null)
                {
                    continue;
                }

                var tileTextView = tileView.GetComponent<TileTextView>();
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

            return found;
        }

        public bool TryGetOpponentTilesLeftEdgeWorldPosition(out Vector3 leftEdgeWorldPosition)
        {
            EnsureTileRegistry();
            leftEdgeWorldPosition = default;
            if (_aiTileViews == null || _aiTileViews.Length == 0)
            {
                return false;
            }

            var found = false;
            var minLeftX = float.PositiveInfinity;
            for (var i = 0; i < _aiTileViews.Length; i++)
            {
                var tileView = _aiTileViews[i];
                if (tileView == null)
                {
                    continue;
                }

                var tileTextView = tileView.GetComponent<TileTextView>();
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

            ConfigureTileViews(_playerTileViews, PlayerId.Player, _occupantStatFont);
            ConfigureTileViews(_aiTileViews, PlayerId.AI, _occupantStatFont);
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

            PresentBoard(
                battleState == null ? null : battleState.PlayerBoard,
                _playerTileViews, battleState);

            PresentBoard(
                battleState == null ? null : battleState.AIBoard,
                _aiTileViews, battleState);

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

            ApplyResponsiveLayout(_playerTileViews, PlayerId.Player, layout);
            ApplyResponsiveLayout(_aiTileViews, PlayerId.AI, layout);

            _lastScreenWidth = Screen.width;
            _lastScreenHeight = Screen.height;
            _lastSafeArea = safeArea;
            _hasAppliedResponsiveLayout = true;
        }

        private static void ApplyResponsiveLayout(
            TileView[] tileViews,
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
                var tileTextView = tileView.GetComponent<TileTextView>();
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

        private static void ConfigureTileViews(
            TileView[] tileViews,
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
                tileView.GetComponent<TileTextView>()?.ConfigureOccupantStatFont(occupantStatFont);
            }
        }

        private static void PresentBoard(BoardState boardState, TileView[] tileViews, BattleState battleState)
        {
            foreach (var tileView in tileViews)
            {
                if (tileView == null)
                {
                    continue;
                }

                var occupant = boardState == null
                    ? null
                    : boardState.GetOccupant(tileView.Coord);

                tileView.GetComponent<TileTextView>()?.SetAttackIndicatorBattle(battleState);
                tileView.Present(occupant);
            }
        }
    }
}
