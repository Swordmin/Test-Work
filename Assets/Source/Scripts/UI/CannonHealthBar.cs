using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace BallBlastClone
{
    [RequireComponent(typeof(CannonHealth))]
    public class CannonHealthBar : MonoBehaviour
    {
        [Header("Размер и положение (канвас 1080x1920)")]
        [SerializeField, FormerlySerializedAs("size")] private Vector2 _size = new Vector2(640f, 66f);
        [Tooltip("Отступ от верха экрана по центру. Вырезы экрана (чёлка) учитываются автоматически")]
        [SerializeField, FormerlySerializedAs("offset")] private Vector2 _offset = new Vector2(0f, -30f);
        [SerializeField, FormerlySerializedAs("sortingOrder")] private int _sortingOrder = 50;

        [Header("Цвета")]
        [SerializeField, FormerlySerializedAs("frameColor")] private Color _frameColor = new Color(0.95f, 0.97f, 1f, 0.95f);
        [SerializeField, FormerlySerializedAs("backColor")] private Color _backColor = new Color(0.08f, 0.09f, 0.14f, 0.95f);
        [SerializeField, FormerlySerializedAs("highColor")] private Color _highColor = new Color(0.3f, 0.85f, 0.4f);
        [SerializeField, FormerlySerializedAs("midColor")] private Color _midColor = new Color(1f, 0.8f, 0.2f);
        [SerializeField, FormerlySerializedAs("lowColor")] private Color _lowColor = new Color(0.95f, 0.25f, 0.25f);
        [SerializeField, FormerlySerializedAs("trailColor")] private Color _trailColor = new Color(1f, 0.55f, 0.2f, 0.9f);

        [Header("Анимация")]
        [Tooltip("Через сколько секунд после удара «хвост» начинает догонять полосу")]
        [SerializeField, FormerlySerializedAs("trailDelay")] private float _trailDelay = 0.45f;
        [Tooltip("Скорость «хвоста» (доля полосы в секунду)")]
        [SerializeField, FormerlySerializedAs("trailSpeed")] private float _trailSpeed = 0.9f;
        [Tooltip("Ниже какой доли HP полоска пульсирует")]
        [Range(0f, 1f)]
        [SerializeField, FormerlySerializedAs("lowThreshold")] private float _lowThreshold = 0.3f;

        private CannonHealth _health;
        private RectTransform _root, _inner, _trail, _fill;
        private Image _fillImage, _frameImage;
        private TMP_Text _label;

        private float _shown = 1f;
        private float _trailShown = 1f;
        private float _lastHp;
        private float _trailHold;
        private float _hitT, _healT;

        private static Sprite _roundedSprite;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { _roundedSprite = null; }

        void Start()
        {
            _health = GetComponent<CannonHealth>();
            _lastHp = _health.CurrentHp;
            _shown = _trailShown = Ratio();

            Build();
            Refresh();
        }

        float Ratio() => _health.MaxHp > 0f ? Mathf.Clamp01(_health.CurrentHp / _health.MaxHp) : 0f;

        void Update()
        {
            if (_root == null) return;
            float dt = Time.unscaledDeltaTime;

            float hp = _health.CurrentHp;
            if (hp < _lastHp - 0.01f) { _hitT = 1f; _trailHold = _trailDelay; }
            else if (hp > _lastHp + 0.01f) _healT = 1f;
            _lastHp = hp;

            float target = Ratio();
            _shown = Mathf.Lerp(_shown, target, 1f - Mathf.Exp(-14f * dt));
            if (Mathf.Abs(_shown - target) < 0.0005f) _shown = target;

            if (_trailShown < target) _trailShown = target;
            else
            {
                _trailHold -= dt;
                if (_trailHold <= 0f) _trailShown = Mathf.MoveTowards(_trailShown, target, _trailSpeed * dt);
            }

            _hitT = Mathf.Max(0f, _hitT - dt * 3.5f);
            _healT = Mathf.Max(0f, _healT - dt * 2.5f);

            Refresh();
        }

        void Refresh()
        {
            SetRatio(_fill, _shown);
            SetRatio(_trail, Mathf.Max(_trailShown, _shown));

            Color c = FillColor(_shown);
            float low = _shown <= _lowThreshold && _health.CurrentHp > 0f
                ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f) : 0f;
            c = Color.Lerp(c, Color.white, _hitT * 0.8f + _healT * 0.4f + low * 0.2f);
            _fillImage.color = c;
            _frameImage.color = Color.Lerp(_frameColor, _lowColor, low * 0.8f);

            _label.text = Mathf.CeilToInt(_health.CurrentHp) + " / " + Mathf.CeilToInt(_health.MaxHp);

            Vector2 shake = _hitT > 0f ? Random.insideUnitCircle * (_hitT * 7f) : Vector2.zero;
            _inner.anchoredPosition = shake;
            float scale = 1f + 0.12f * Mathf.Sin(_healT * Mathf.PI) + 0.04f * low;
            _root.localScale = Vector3.one * scale;
        }

        Color FillColor(float r)
        {
            return r > 0.5f ? Color.Lerp(_midColor, _highColor, (r - 0.5f) * 2f)
                            : Color.Lerp(_lowColor, _midColor, r * 2f);
        }

        static void SetRatio(RectTransform rt, float ratio)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = new Vector2(Mathf.Clamp01(ratio), 1f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        void Build()
        {
            RectTransform canvasRT = UiKit.NewOverlayCanvas("HealthBarCanvas", transform, _sortingOrder, false);

            _root = UiKit.NewRect("HealthBar", canvasRT);
            _root.anchorMin = _root.anchorMax = _root.pivot = new Vector2(0.5f, 1f);
            _root.anchoredPosition = _offset + Vector2.down * UiKit.TopSafeInset();
            _root.sizeDelta = _size;

            Image shadow = NewImage("Shadow", _root, new Color(0f, 0f, 0f, 0.35f));
            shadow.rectTransform.anchorMin = Vector2.zero;
            shadow.rectTransform.anchorMax = Vector2.one;
            shadow.rectTransform.offsetMin = new Vector2(-2f, -10f);
            shadow.rectTransform.offsetMax = new Vector2(2f, -4f);

            _frameImage = NewImage("Frame", _root, _frameColor);
            UiKit.Stretch(_frameImage.rectTransform);

            Image back = NewImage("Back", _root, _backColor);
            UiKit.Stretch(back.rectTransform);
            back.rectTransform.offsetMin = new Vector2(5f, 5f);
            back.rectTransform.offsetMax = new Vector2(-5f, -5f);

            _inner = UiKit.NewRect("Inner", _root);
            UiKit.Stretch(_inner);
            _inner.offsetMin = new Vector2(9f, 9f);
            _inner.offsetMax = new Vector2(-9f, -9f);

            Image trailImg = NewImage("Trail", _inner, _trailColor);
            _trail = trailImg.rectTransform;

            _fillImage = NewImage("Fill", _inner, _highColor);
            _fill = _fillImage.rectTransform;

            Image gloss = NewImage("Gloss", _fill, new Color(1f, 1f, 1f, 0.22f));
            gloss.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            gloss.rectTransform.anchorMax = new Vector2(1f, 0.92f);
            gloss.rectTransform.offsetMin = new Vector2(4f, 0f);
            gloss.rectTransform.offsetMax = new Vector2(-4f, 0f);

            _label = UiKit.NewText(_root, "Text", "", _size.y * 0.6f, Color.white);
            _label.fontStyle = FontStyles.Bold;
            UiKit.Stretch(_label.rectTransform);
        }

        static Image NewImage(string name, Transform parent, Color color)
        {
            RectTransform rt = UiKit.NewRect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = RoundedSprite();
            img.type = Image.Type.Sliced;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        static Sprite RoundedSprite()
        {
            if (_roundedSprite != null) return _roundedSprite;

            const int n = 32;
            const float r = 14f;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            var px = new Color32[n * n];
            float half = n * 0.5f;
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float dx = Mathf.Max(Mathf.Abs(x + 0.5f - half) - (half - r), 0f);
                    float dy = Mathf.Max(Mathf.Abs(y + 0.5f - half) - (half - r), 0f);
                    float a = Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                    px[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();

            _roundedSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0,
                                          SpriteMeshType.FullRect, new Vector4(r, r, r, r));
            _roundedSprite.hideFlags = HideFlags.HideAndDontSave;
            return _roundedSprite;
        }
    }
}
