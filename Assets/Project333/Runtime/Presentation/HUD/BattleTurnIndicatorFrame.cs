using Project333.Runtime.Presentation.Battle;
using Project333.Runtime.Presentation.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.HUD
{
    public enum BattleTurnIndicatorTone
    {
        Neutral = 0,
        Player = 1,
        Opponent = 2,
    }

    /// <summary>
    /// Renders the Battle Scene top-right turn indicator inside a crisp 9-slice pixel-art frame:
    /// - Keeps "TURN n" in every language and localizes only the owner label ("내 턴" / "상대 턴" / "MY TURN" / "OPPONENT").
    /// - Cyan/teal theme on player's turn, crimson/red theme on opponent's turn.
    /// - Sits strictly in the top-right strip above opponent tiles, clear of Opponent Hand and the Settings gear button.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BattleTurnIndicatorFrame : MonoBehaviour
    {
        public const string FrameObjectName = "TurnIndicatorFrame";
        public const string PipObjectName = "TurnIndicatorPip";

        public const float RightClearanceFromSafeEdge = 124f;
        public const float TopClearanceFromSafeEdge = 5f;
        public const float FrameHeight = 44f;
        public const float PreferredFrameWidth = 320f;
        public const float MinimumFrameWidth = 200f;
        public const float OpponentHandExtraClearance = 4f;
        private const float FallbackLeftAnchorRatio = 0.69f;

        private static readonly Color32 PlayerOutline = new Color32(4, 11, 16, 255);
        private static readonly Color32 PlayerRimMain = new Color32(54, 214, 214, 255);
        private static readonly Color32 PlayerRimHighlight = new Color32(141, 247, 244, 255);
        private static readonly Color32 PlayerRimShadow = new Color32(26, 123, 134, 255);
        private static readonly Color32 PlayerInnerTrench = new Color32(10, 44, 52, 245);
        private static readonly Color32 PlayerRivet = new Color32(92, 242, 236, 255);
        private static readonly Color32 PlayerFillTop = new Color32(13, 52, 61, 236);
        private static readonly Color32 PlayerFillBottom = new Color32(6, 28, 36, 240);

        private static readonly Color32 OpponentOutline = new Color32(12, 4, 7, 255);
        private static readonly Color32 OpponentRimMain = new Color32(232, 72, 85, 255);
        private static readonly Color32 OpponentRimHighlight = new Color32(255, 142, 145, 255);
        private static readonly Color32 OpponentRimShadow = new Color32(138, 30, 44, 255);
        private static readonly Color32 OpponentInnerTrench = new Color32(56, 13, 20, 245);
        private static readonly Color32 OpponentRivet = new Color32(255, 118, 124, 255);
        private static readonly Color32 OpponentFillTop = new Color32(58, 17, 24, 236);
        private static readonly Color32 OpponentFillBottom = new Color32(31, 8, 13, 240);

        private static readonly Color32 NeutralOutline = new Color32(6, 9, 14, 255);
        private static readonly Color32 NeutralRimMain = new Color32(110, 125, 145, 255);
        private static readonly Color32 NeutralRimHighlight = new Color32(166, 180, 198, 255);
        private static readonly Color32 NeutralRimShadow = new Color32(62, 72, 88, 255);
        private static readonly Color32 NeutralInnerTrench = new Color32(18, 24, 34, 245);
        private static readonly Color32 NeutralRivet = new Color32(146, 160, 180, 255);
        private static readonly Color32 NeutralFillTop = new Color32(26, 34, 46, 232);
        private static readonly Color32 NeutralFillBottom = new Color32(15, 21, 30, 236);

        private static Sprite s_playerFrameSprite;
        private static Sprite s_opponentFrameSprite;
        private static Sprite s_neutralFrameSprite;
        private static Sprite s_playerPipSprite;
        private static Sprite s_opponentPipSprite;

        private RectTransform _safeAreaParent;
        private RectTransform _frameRect;
        private Image _frameImage;
        private Image _pipImage;
        private TMP_Text _turnText;
        private BoardPresenter _boardPresenter;

        private BattleTurnIndicatorTone _currentTone = (BattleTurnIndicatorTone)(-1);
        private Vector2 _lastSafeSize = new Vector2(-1f, -1f);
        private float _lastOpponentLeftLocalX = float.NaN;
        private bool _hasCachedOpponentLeft;

        public BattleTurnIndicatorTone CurrentTone => _currentTone;
        public RectTransform FrameRect => _frameRect;
        public Image FrameImage => _frameImage;
        public Image PipImage => _pipImage;
        public TMP_Text TurnText => _turnText;

        public static BattleTurnIndicatorFrame Attach(TMP_Text turnText, RectTransform safeAreaParent)
        {
            if (turnText == null || safeAreaParent == null)
            {
                return null;
            }

            var existingTransform = safeAreaParent.Find(FrameObjectName);
            GameObject frameObject;
            if (existingTransform != null)
            {
                frameObject = existingTransform.gameObject;
            }
            else
            {
                frameObject = new GameObject(
                    FrameObjectName,
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(Image),
                    typeof(BattleTurnIndicatorFrame));
                frameObject.layer = turnText.gameObject.layer;
                frameObject.transform.SetParent(safeAreaParent, false);
            }

            var frame = frameObject.GetComponent<BattleTurnIndicatorFrame>();
            if (frame == null)
            {
                frame = frameObject.AddComponent<BattleTurnIndicatorFrame>();
            }

            frame.Initialize(turnText, safeAreaParent);
            return frame;
        }

        public static float CalculateFrameHeight(float safeAreaHeight)
        {
            if (safeAreaHeight <= 1f)
            {
                return FrameHeight;
            }

            return Mathf.Min(FrameHeight, Mathf.Max(28f, safeAreaHeight * 0.044f));
        }

        public static float CalculateTopClearance(float safeAreaHeight, float frameHeight)
        {
            if (safeAreaHeight <= 1f)
            {
                return TopClearanceFromSafeEdge;
            }

            var topStripHeight = safeAreaHeight * 0.05f;
            var centeredMargin = (topStripHeight - frameHeight) * 0.5f;
            return Mathf.Clamp(centeredMargin, 2f, TopClearanceFromSafeEdge);
        }

        public static float CalculateFrameWidth(float safeAreaWidth, float? opponentTilesLeftFromSafeRight)
        {
            var maxFromSafeRatio = Mathf.Max(
                MinimumFrameWidth,
                safeAreaWidth * (1f - FallbackLeftAnchorRatio) - RightClearanceFromSafeEdge);

            var limit = maxFromSafeRatio;
            if (opponentTilesLeftFromSafeRight.HasValue)
            {
                var maxFromOpponentBoard = opponentTilesLeftFromSafeRight.Value -
                                           RightClearanceFromSafeEdge -
                                           OpponentHandExtraClearance;
                if (maxFromOpponentBoard > 1f)
                {
                    limit = Mathf.Min(limit, maxFromOpponentBoard);
                }
            }

            return Mathf.Clamp(limit, Mathf.Min(MinimumFrameWidth, limit), PreferredFrameWidth);
        }

        private void Initialize(TMP_Text turnText, RectTransform safeAreaParent)
        {
            _turnText = turnText;
            _safeAreaParent = safeAreaParent;
            _frameRect = transform as RectTransform;
            _frameImage = GetComponent<Image>();

            if (_frameImage != null)
            {
                _frameImage.type = Image.Type.Sliced;
                _frameImage.pixelsPerUnitMultiplier = 0.5f;
                _frameImage.color = Color.white;
                _frameImage.raycastTarget = false;
            }

            if (_frameRect != null)
            {
                _frameRect.anchorMin = Vector2.one;
                _frameRect.anchorMax = Vector2.one;
                _frameRect.pivot = Vector2.one;
                _frameRect.localRotation = Quaternion.identity;
                _frameRect.localScale = Vector3.one;
                _frameRect.anchoredPosition = new Vector2(-RightClearanceFromSafeEdge, -TopClearanceFromSafeEdge);
                _frameRect.sizeDelta = new Vector2(PreferredFrameWidth, FrameHeight);
            }

            EnsurePip();
            ConfigureTurnText();
            ApplyTone(BattleTurnIndicatorTone.Neutral);
            SyncLayout(force: true);
        }

        private void LateUpdate()
        {
            if (_safeAreaParent == null || _frameRect == null)
            {
                return;
            }

            SyncLayout(force: false);
        }

        public void Present(string turnSummary)
        {
            if (_turnText == null)
            {
                return;
            }

            ConfigureTurnText();

            var tone = BattleTurnIndicatorTone.Neutral;
            if (BattleRichTextStyler.TryParseTurnSummary(turnSummary, out _, out var isPlayerTurn))
            {
                tone = isPlayerTurn ? BattleTurnIndicatorTone.Player : BattleTurnIndicatorTone.Opponent;
            }

            ApplyTone(tone);
            var styledText = BattleRichTextStyler.StyleTurnSummary(turnSummary);
            if (_turnText.text != styledText)
            {
                _turnText.text = styledText;
            }

            SyncLayout(force: false);
        }

        public void SyncLayout(bool force = false)
        {
            if (_safeAreaParent == null || _frameRect == null)
            {
                return;
            }

            var safeRect = _safeAreaParent.rect;
            var safeSize = safeRect.size;

            var hasOpponentLeft = TryGetOpponentTilesLeftLocalX(out var opponentLeftLocalX);
            if (!force &&
                Mathf.Abs(safeSize.x - _lastSafeSize.x) < 0.5f &&
                Mathf.Abs(safeSize.y - _lastSafeSize.y) < 0.5f &&
                hasOpponentLeft == _hasCachedOpponentLeft &&
                (!hasOpponentLeft || Mathf.Abs(opponentLeftLocalX - _lastOpponentLeftLocalX) < 0.5f))
            {
                return;
            }

            _lastSafeSize = safeSize;
            _hasCachedOpponentLeft = hasOpponentLeft;
            _lastOpponentLeftLocalX = opponentLeftLocalX;

            var safeWidth = safeSize.x > 1f ? safeSize.x : 1920f;
            float? opponentFromRight = hasOpponentLeft
                ? safeRect.xMax - opponentLeftLocalX
                : (float?)null;

            var width = CalculateFrameWidth(safeWidth, opponentFromRight);
            var height = CalculateFrameHeight(safeSize.y);
            var topClearance = CalculateTopClearance(safeSize.y, height);

            _frameRect.anchorMin = Vector2.one;
            _frameRect.anchorMax = Vector2.one;
            _frameRect.pivot = Vector2.one;
            _frameRect.anchoredPosition = new Vector2(-RightClearanceFromSafeEdge, -topClearance);
            _frameRect.sizeDelta = new Vector2(width, height);
        }

        private bool TryGetOpponentTilesLeftLocalX(out float localX)
        {
            localX = 0f;
            if (_safeAreaParent == null)
            {
                return false;
            }

            if (_boardPresenter == null)
            {
                _boardPresenter = FindFirstObjectByType<BoardPresenter>();
            }

            if (_boardPresenter == null ||
                !_boardPresenter.TryGetOpponentTilesLeftEdgeWorldPosition(out var worldPos))
            {
                return false;
            }

            localX = _safeAreaParent.InverseTransformPoint(worldPos).x;
            return true;
        }

        private void EnsurePip()
        {
            if (_frameRect == null)
            {
                return;
            }

            var existing = _frameRect.Find(PipObjectName);
            GameObject pipGo;
            if (existing != null)
            {
                pipGo = existing.gameObject;
            }
            else
            {
                pipGo = new GameObject(PipObjectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                pipGo.layer = gameObject.layer;
                pipGo.transform.SetParent(_frameRect, false);
            }

            var pipRect = pipGo.GetComponent<RectTransform>();
            pipRect.anchorMin = new Vector2(0f, 0.5f);
            pipRect.anchorMax = new Vector2(0f, 0.5f);
            pipRect.pivot = new Vector2(0.5f, 0.5f);
            pipRect.anchoredPosition = new Vector2(21f, 0f);
            pipRect.sizeDelta = new Vector2(16f, 16f);

            _pipImage = pipGo.GetComponent<Image>();
            _pipImage.preserveAspect = true;
            _pipImage.raycastTarget = false;
            _pipImage.color = Color.white;
        }

        private void ConfigureTurnText()
        {
            if (_turnText == null || _frameRect == null)
            {
                return;
            }

            var textRect = _turnText.rectTransform;
            if (textRect.parent != _frameRect)
            {
                textRect.SetParent(_frameRect, false);
            }

            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.pivot = new Vector2(0.5f, 0.5f);
            textRect.offsetMin = new Vector2(34f, 4f);
            textRect.offsetMax = new Vector2(-14f, -4f);
            textRect.localRotation = Quaternion.identity;
            textRect.localScale = Vector3.one;

            var pixelFont = CardFaceTmpResources.CardFontAsset;
            if (pixelFont != null && _turnText.font != pixelFont)
            {
                _turnText.font = pixelFont;
            }

            _turnText.richText = true;
            _turnText.color = Color.white;
            _turnText.fontStyle = FontStyles.Normal;
            _turnText.alignment = TextAlignmentOptions.Midline;
            _turnText.textWrappingMode = TextWrappingModes.NoWrap;
            _turnText.overflowMode = TextOverflowModes.Overflow;
            _turnText.enableAutoSizing = true;
            _turnText.fontSizeMin = 14f;
            _turnText.fontSizeMax = 24f;
            _turnText.raycastTarget = false;
        }

        private void ApplyTone(BattleTurnIndicatorTone tone)
        {
            if (_currentTone == tone && _frameImage != null && _frameImage.sprite != null)
            {
                return;
            }

            _currentTone = tone;
            if (_frameImage != null)
            {
                _frameImage.sprite = GetFrameSprite(tone);
            }

            if (_pipImage != null)
            {
                var showPip = tone != BattleTurnIndicatorTone.Neutral;
                _pipImage.gameObject.SetActive(showPip);
                if (showPip)
                {
                    _pipImage.sprite = GetPipSprite(tone);
                }
            }

            if (_turnText != null)
            {
                var leftPad = tone == BattleTurnIndicatorTone.Neutral ? 14f : 34f;
                var textRect = _turnText.rectTransform;
                textRect.offsetMin = new Vector2(leftPad, 4f);
                textRect.offsetMax = new Vector2(-14f, -4f);
            }
        }

        private static Sprite GetFrameSprite(BattleTurnIndicatorTone tone)
        {
            switch (tone)
            {
                case BattleTurnIndicatorTone.Player:
                    if (s_playerFrameSprite == null)
                    {
                        s_playerFrameSprite = BuildPixelFrameSprite(
                            "BattleTurnFrame_Player",
                            PlayerOutline,
                            PlayerRimMain,
                            PlayerRimHighlight,
                            PlayerRimShadow,
                            PlayerInnerTrench,
                            PlayerRivet,
                            PlayerFillTop,
                            PlayerFillBottom);
                    }

                    return s_playerFrameSprite;

                case BattleTurnIndicatorTone.Opponent:
                    if (s_opponentFrameSprite == null)
                    {
                        s_opponentFrameSprite = BuildPixelFrameSprite(
                            "BattleTurnFrame_Opponent",
                            OpponentOutline,
                            OpponentRimMain,
                            OpponentRimHighlight,
                            OpponentRimShadow,
                            OpponentInnerTrench,
                            OpponentRivet,
                            OpponentFillTop,
                            OpponentFillBottom);
                    }

                    return s_opponentFrameSprite;

                default:
                    if (s_neutralFrameSprite == null)
                    {
                        s_neutralFrameSprite = BuildPixelFrameSprite(
                            "BattleTurnFrame_Neutral",
                            NeutralOutline,
                            NeutralRimMain,
                            NeutralRimHighlight,
                            NeutralRimShadow,
                            NeutralInnerTrench,
                            NeutralRivet,
                            NeutralFillTop,
                            NeutralFillBottom);
                    }

                    return s_neutralFrameSprite;
            }
        }

        private static Sprite GetPipSprite(BattleTurnIndicatorTone tone)
        {
            if (tone == BattleTurnIndicatorTone.Player)
            {
                if (s_playerPipSprite == null)
                {
                    s_playerPipSprite = BuildPixelDiamondSprite(
                        "BattleTurnPip_Player",
                        PlayerOutline,
                        PlayerRimMain,
                        PlayerRimHighlight);
                }

                return s_playerPipSprite;
            }

            if (s_opponentPipSprite == null)
            {
                s_opponentPipSprite = BuildPixelDiamondSprite(
                    "BattleTurnPip_Opponent",
                    OpponentOutline,
                    OpponentRimMain,
                    OpponentRimHighlight);
            }

            return s_opponentPipSprite;
        }

        private static Sprite BuildPixelFrameSprite(
            string spriteName,
            Color32 outline,
            Color32 rimMain,
            Color32 rimHighlight,
            Color32 rimShadow,
            Color32 innerTrench,
            Color32 rivet,
            Color32 fillTop,
            Color32 fillBottom)
        {
            const int size = 17;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = spriteName + "_Tex",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };

            var clear = new Color32(0, 0, 0, 0);
            for (var y = 0; y < size; y++)
            {
                var verticalT = (float)y / (size - 1);
                var fillRow = Color32.Lerp(fillBottom, fillTop, verticalT);
                for (var x = 0; x < size; x++)
                {
                    var dx = Mathf.Min(x, size - 1 - x);
                    var dy = Mathf.Min(y, size - 1 - y);
                    var corner = dx + dy;

                    Color32 px;
                    if (corner < 2)
                    {
                        px = clear;
                    }
                    else if (corner == 2 || dx == 0 || dy == 0)
                    {
                        px = outline;
                    }
                    else if (corner == 3 || dx == 1 || dy == 1)
                    {
                        if (y == size - 2)
                        {
                            px = rimHighlight;
                        }
                        else if (y == 1)
                        {
                            px = rimShadow;
                        }
                        else
                        {
                            px = rimMain;
                        }
                    }
                    else if (corner == 4 || dx == 2 || dy == 2)
                    {
                        px = innerTrench;
                    }
                    else if (dx == 3 && dy == 3)
                    {
                        px = rivet;
                    }
                    else
                    {
                        px = fillRow;
                    }

                    texture.SetPixel(x, y, px);
                }
            }

            texture.Apply(false, true);
            var sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(5f, 5f, 5f, 5f));
            sprite.name = spriteName;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        private static Sprite BuildPixelDiamondSprite(
            string spriteName,
            Color32 outline,
            Color32 mid,
            Color32 core)
        {
            const int size = 9;
            const int center = 4;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = spriteName + "_Tex",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };

            var clear = new Color32(0, 0, 0, 0);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var manhattan = Mathf.Abs(x - center) + Mathf.Abs(y - center);
                    Color32 px;
                    if (manhattan > 4)
                    {
                        px = clear;
                    }
                    else if (manhattan == 4)
                    {
                        px = outline;
                    }
                    else if (manhattan <= 1 || (x == center && y == center + 2))
                    {
                        px = core;
                    }
                    else
                    {
                        px = mid;
                    }

                    texture.SetPixel(x, y, px);
                }
            }

            texture.Apply(false, true);
            var sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect);
            sprite.name = spriteName;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }
    }
}
