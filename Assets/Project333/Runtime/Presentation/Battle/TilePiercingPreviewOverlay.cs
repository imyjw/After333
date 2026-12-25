using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Battle
{
    /// <summary>
    /// Renders a distinct pixel-art amber-orange corner bracket frame and directional piercing chevron (» / «)
    /// on the secondary tile that will receive Piercing damage during an attack drag hover.
    /// Purely local visual feedback (raycastTarget = false, pooled sprites, zero per-frame allocations).
    /// </summary>
    public sealed class TilePiercingPreviewOverlay : MonoBehaviour
    {
        public const string FrameObjectName = "PiercingPreviewFrame";
        public const string ChevronObjectName = "PiercingPreviewChevron";

        private static readonly Color32 OutlineDark = new Color32(34, 12, 4, 240);
        private static readonly Color32 AmberOuter = new Color32(255, 148, 36, 255);
        private static readonly Color32 AmberHighlight = new Color32(255, 228, 118, 255);
        private static readonly Color32 AmberWash = new Color32(255, 138, 32, 44);

        private static Sprite s_bracketFrameSprite;
        private static Sprite s_chevronSprite;

        private Image _frameImage;
        private RectTransform _chevronRect;
        private Image _chevronImage;
        private bool _isVisible;
        private bool _lastPointsRight = true;

        public bool IsVisible => _isVisible;
        public bool PointsRight => _lastPointsRight;
        public Image FrameImage => _frameImage;
        public Image ChevronImage => _chevronImage;

        public static TilePiercingPreviewOverlay Create(RectTransform tileBackgroundHost)
        {
            var frameGo = new GameObject(FrameObjectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(TilePiercingPreviewOverlay));
            frameGo.layer = tileBackgroundHost.gameObject.layer;
            frameGo.transform.SetParent(tileBackgroundHost, false);
            frameGo.transform.SetAsLastSibling();

            var frameRect = (RectTransform)frameGo.transform;
            frameRect.anchorMin = Vector2.zero;
            frameRect.anchorMax = Vector2.one;
            frameRect.offsetMin = Vector2.zero;
            frameRect.offsetMax = Vector2.zero;
            frameRect.localRotation = Quaternion.identity;
            frameRect.localScale = Vector3.one;

            var overlay = frameGo.GetComponent<TilePiercingPreviewOverlay>();
            overlay._frameImage = frameGo.GetComponent<Image>();
            overlay._frameImage.sprite = GetBracketFrameSprite();
            overlay._frameImage.type = Image.Type.Sliced;
            overlay._frameImage.pixelsPerUnitMultiplier = 0.5f;
            overlay._frameImage.color = Color.white;
            overlay._frameImage.raycastTarget = false;

            var chevronGo = new GameObject(ChevronObjectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            chevronGo.layer = frameGo.layer;
            chevronGo.transform.SetParent(frameRect, false);
            chevronGo.transform.SetAsLastSibling();

            overlay._chevronRect = (RectTransform)chevronGo.transform;
            overlay._chevronRect.pivot = new Vector2(0.5f, 0.5f);
            overlay._chevronRect.sizeDelta = new Vector2(45f, 33f);

            overlay._chevronImage = chevronGo.GetComponent<Image>();
            overlay._chevronImage.sprite = GetChevronSprite();
            overlay._chevronImage.preserveAspect = true;
            overlay._chevronImage.color = Color.white;
            overlay._chevronImage.raycastTarget = false;

            overlay.Hide();
            return overlay;
        }

        public void Refresh(
            RectTransform tileBackgroundHost,
            bool visible,
            bool pointsRight,
            float unscaledTime)
        {
            if (!visible)
            {
                Hide();
                return;
            }

            _isVisible = true;
            _lastPointsRight = pointsRight;

            if (_frameImage != null)
            {
                if (tileBackgroundHost != null && _frameImage.rectTransform.parent != tileBackgroundHost)
                {
                    _frameImage.rectTransform.SetParent(tileBackgroundHost, false);
                }

                _frameImage.enabled = true;
                _frameImage.transform.SetAsLastSibling();
                var pulse = 0.5f + 0.5f * Mathf.Sin(unscaledTime * 6.0f);
                var alpha = Mathf.Lerp(0.78f, 1.0f, pulse);
                _frameImage.color = new Color(1f, 1f, 1f, alpha);
            }

            if (_chevronRect != null && _chevronImage != null)
            {
                _chevronImage.enabled = true;
                _chevronRect.SetAsLastSibling();

                // Scale chevron neatly with tile width (45x33 on 188px tile, ~32x23 on 132px tablet tile).
                var tileWidth = tileBackgroundHost != null && tileBackgroundHost.rect.width > 1f ? tileBackgroundHost.rect.width : 188f;
                var scaleFactor = Mathf.Clamp(tileWidth / 188f, 0.62f, 1.15f);
                _chevronRect.sizeDelta = new Vector2(45f * scaleFactor, 33f * scaleFactor);

                // Place chevron cleanly inside the entry edge of the secondary tile so adjacent tiles
                // never clip it regardless of sibling draw order.
                var nudge = Mathf.Sin(unscaledTime * 7.5f) * (3.0f * scaleFactor);
                var dirSign = pointsRight ? 1f : -1f;
                var edgeAnchorX = pointsRight ? 0f : 1f;
                _chevronRect.anchorMin = new Vector2(edgeAnchorX, 0.5f);
                _chevronRect.anchorMax = new Vector2(edgeAnchorX, 0.5f);
                _chevronRect.anchoredPosition = new Vector2(dirSign * (24f * scaleFactor + nudge), 0f);
                _chevronRect.localScale = new Vector3(dirSign, 1f, 1f);

                var chevronPulse = 0.5f + 0.5f * Mathf.Sin(unscaledTime * 6.0f + 0.6f);
                _chevronImage.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.86f, 1.0f, chevronPulse));
            }
        }

        public void Hide()
        {
            _isVisible = false;
            if (_frameImage != null)
            {
                _frameImage.enabled = false;
            }

            if (_chevronImage != null)
            {
                _chevronImage.enabled = false;
            }
        }

        private void OnDestroy()
        {
            if (_chevronRect != null)
            {
                if (UnityEngine.Application.isPlaying)
                {
                    Destroy(_chevronRect.gameObject);
                }
                else
                {
                    DestroyImmediate(_chevronRect.gameObject);
                }

                _chevronRect = null;
                _chevronImage = null;
            }
        }

        private static Sprite GetBracketFrameSprite()
        {
            if (s_bracketFrameSprite != null)
            {
                return s_bracketFrameSprite;
            }

            const int size = 25;
            const int bracketLen = 7;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "TilePiercingBracketFrame_Tex",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };

            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var dx = Mathf.Min(x, size - 1 - x);
                    var dy = Mathf.Min(y, size - 1 - y);
                    var inCornerBand = (dx < bracketLen && dy <= 3) || (dy < bracketLen && dx <= 3);

                    Color32 px;
                    if (inCornerBand)
                    {
                        var onOuterOutline = dx == 0 || dy == 0 ||
                                             (dx == bracketLen - 1 && dy <= 3) ||
                                             (dy == bracketLen - 1 && dx <= 3) ||
                                             (dx == 3 && dy >= 3) ||
                                             (dy == 3 && dx >= 3);
                        var onInnerHighlight = (dx == 2 && dy >= 2 && dy < bracketLen - 1) ||
                                               (dy == 2 && dx >= 2 && dx < bracketLen - 1);
                        if (onOuterOutline)
                        {
                            px = OutlineDark;
                        }
                        else if (onInnerHighlight)
                        {
                            px = AmberHighlight;
                        }
                        else
                        {
                            px = AmberOuter;
                        }
                    }
                    else if (dx == 1 || dy == 1)
                    {
                        // Subtle dashed amber line connecting the 4 corner brackets.
                        var dashPos = dx == 1 ? y : x;
                        px = ((dashPos / 2) % 2 == 0)
                            ? new Color32(255, 166, 56, 195)
                            : AmberWash;
                    }
                    else if (dx == 0 || dy == 0)
                    {
                        px = new Color32(0, 0, 0, 0);
                    }
                    else
                    {
                        px = AmberWash;
                    }

                    texture.SetPixel(x, y, px);
                }
            }

            texture.Apply(false, true);
            s_bracketFrameSprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(8f, 8f, 8f, 8f));
            s_bracketFrameSprite.name = "TilePiercingBracketFrame";
            s_bracketFrameSprite.hideFlags = HideFlags.HideAndDontSave;
            return s_bracketFrameSprite;
        }

        private static Sprite GetChevronSprite()
        {
            if (s_chevronSprite != null)
            {
                return s_chevronSprite;
            }

            // Crisp 15x11 right-pointing pixel double-chevron ("»") with dark silhouette outline & warm gold highlight.
            string[] art =
            {
                "..OO....OO.....",
                ".OHAO..OHAO....",
                ".OAAAO.OAAAO...",
                "..OAAAO.OAAAO..",
                "...OAAAO.OAAAO.",
                "....OAAAO.OAAAO",
                "...OAAAO.OAAAO.",
                "..OAAAO.OAAAO..",
                ".OAAAO.OAAAO...",
                ".OAAO..OAAO....",
                "..OO....OO.....",
            };

            var h = art.Length;
            var w = art[0].Length;
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "TilePiercingChevron_Tex",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };

            var clear = new Color32(0, 0, 0, 0);
            for (var y = 0; y < h; y++)
            {
                var row = art[h - 1 - y];
                for (var x = 0; x < w; x++)
                {
                    Color32 px;
                    switch (row[x])
                    {
                        case 'O':
                            px = OutlineDark;
                            break;
                        case 'H':
                            px = AmberHighlight;
                            break;
                        case 'A':
                            px = (y >= h / 2) ? AmberHighlight : AmberOuter;
                            break;
                        default:
                            px = clear;
                            break;
                    }

                    texture.SetPixel(x, y, px);
                }
            }

            texture.Apply(false, true);
            s_chevronSprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, w, h),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect);
            s_chevronSprite.name = "TilePiercingChevron";
            s_chevronSprite.hideFlags = HideFlags.HideAndDontSave;
            return s_chevronSprite;
        }
    }
}
