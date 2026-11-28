using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BallBlastClone
{
    public static class UiKit
    {
        private static TMP_FontAsset _cachedFont;
        private static Sprite _circle;

        public static TMP_FontAsset DefaultFont { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { _cachedFont = null; _circle = null; }

        public static TMP_FontAsset FindFont()
        {
            if (DefaultFont != null) return DefaultFont;
            if (_cachedFont != null) return _cachedFont;
            var hud = Object.FindObjectOfType<HudUI>();
            if (hud != null)
            {
                if (hud.LevelText) _cachedFont = hud.LevelText.font;
                else if (hud.CoinsText) _cachedFont = hud.CoinsText.font;
            }
            return _cachedFont;
        }

        public static float TopSafeInset()
        {
            if (Screen.width <= 0 || Screen.height <= 0) return 0f;
            float scale = Mathf.Exp(Mathf.Lerp(Mathf.Log(Screen.width / 1080f), Mathf.Log(Screen.height / 1920f), 0.5f));
            float inset = Screen.height - Screen.safeArea.yMax;
            return scale > 0f ? Mathf.Max(0f, inset / scale) : 0f;
        }

        public static void EnsureEventSystem()
        {
            if (Object.FindObjectOfType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        public static RectTransform NewOverlayCanvas(string name, Transform parent, int sortingOrder, bool interactive)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(parent, false);
            if (interactive) go.AddComponent<GraphicRaycaster>();

            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;
            return (RectTransform)go.transform;
        }

        public static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        public static void Band(RectTransform rt, float xMin, float yMin, float xMax, float yMax)
        {
            rt.anchorMin = new Vector2(xMin, yMin);
            rt.anchorMax = new Vector2(xMax, yMax);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        public static TextMeshProUGUI NewText(Transform parent, string name, string text, float size, Color color,
                                              TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            RectTransform rt = NewRect(name, parent);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            var font = FindFont();
            if (font) t.font = font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            return t;
        }

        public static Button NewBottomButton(Transform parent, string name, string label, Color color,
                                             Vector2 pos, Vector2 size, out TMP_Text text)
        {
            RectTransform rt = NewRect(name, parent);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return SetupButton(rt, label, color, size.y * 0.38f, out text);
        }

        public static Button SetupButton(RectTransform rt, string label, Color color, float fontSize, out TMP_Text text)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;

            text = NewText(rt, "Label", label, fontSize, Color.white);
            text.fontStyle = FontStyles.Bold;
            text.enableAutoSizing = true;
            text.fontSizeMin = 14f;
            text.fontSizeMax = fontSize;
            Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(12f, 6f);
            text.rectTransform.offsetMax = new Vector2(-12f, -6f);
            return btn;
        }

        public static Sprite CircleSprite()
        {
            if (_circle != null) return _circle;

            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var px = new Color32[n * n];
            float r = n * 0.5f;
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float dx = x + 0.5f - r, dy = y + 0.5f - r;
                    float a = Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy));
                    px[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            _circle = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
            return _circle;
        }
    }
}
