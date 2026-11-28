using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace BallBlastClone
{
    public class CoinsDisplay : MonoBehaviour
    {
        [Header("Положение (в координатах канваса 1080x1920)")]
        [Tooltip("Угол экрана: (1,1) — правый верхний, (0,1) — левый верхний")]
        [SerializeField, FormerlySerializedAs("anchor")] private Vector2 _anchor = new Vector2(1f, 1f);
        [SerializeField, FormerlySerializedAs("offset")] private Vector2 _offset = new Vector2(-30f, -30f);
        [Tooltip("На сколько опустить панель вниз, освободив верх экрана под полоску HP")]
        [SerializeField, FormerlySerializedAs("lowerBy")] private float _lowerBy = 110f;
        [SerializeField, FormerlySerializedAs("size")] private Vector2 _size = new Vector2(260f, 84f);
        [SerializeField, FormerlySerializedAs("sortingOrder")] private int _sortingOrder = 50;

        [Header("Оформление")]
        [SerializeField, FormerlySerializedAs("panelColor")] private Color _panelColor = new Color(0f, 0f, 0f, 0.55f);
        [SerializeField, FormerlySerializedAs("coinColor")] private Color _coinColor = new Color(1f, 0.82f, 0.2f);
        [SerializeField, FormerlySerializedAs("textColor")] private Color _textColor = Color.white;

        private RectTransform _panelRT;
        private TMP_Text _label;
        private float _shown;
        private int _target;
        private float _pop;

        void Awake() { Build(); }

        void OnEnable()
        {
            PlayerProfile.Changed += OnChanged;
            _target = PlayerProfile.Coins;
            _shown = _target;
            UpdateText();
        }

        void OnDisable() { PlayerProfile.Changed -= OnChanged; }

        void OnChanged()
        {
            int c = PlayerProfile.Coins;
            if (c > _target) _pop = 1f;
            _target = c;
        }

        void Update()
        {
            if (!Mathf.Approximately(_shown, _target))
            {
                float speed = Mathf.Max(20f, Mathf.Abs(_target - _shown) * 4f);
                _shown = Mathf.MoveTowards(_shown, _target, speed * Time.unscaledDeltaTime);
                UpdateText();
            }
            if (_pop > 0f)
            {
                _pop = Mathf.MoveTowards(_pop, 0f, Time.unscaledDeltaTime * 4f);
                _panelRT.localScale = Vector3.one * (1f + 0.15f * _pop);
            }
        }

        void UpdateText() { if (_label) _label.text = Mathf.RoundToInt(_shown).ToString(); }

        void Build()
        {
            RectTransform canvasRT = UiKit.NewOverlayCanvas("CoinsCanvas", transform, _sortingOrder, false);

            _panelRT = UiKit.NewRect("CoinsPanel", canvasRT);
            _panelRT.anchorMin = _panelRT.anchorMax = _panelRT.pivot = _anchor;

            float down = _anchor.y > 0.5f ? _lowerBy + UiKit.TopSafeInset() : 0f;
            _panelRT.anchoredPosition = _offset + Vector2.down * down;
            _panelRT.sizeDelta = _size;
            var bg = _panelRT.gameObject.AddComponent<Image>();
            bg.color = _panelColor;
            bg.raycastTarget = false;

            RectTransform icon = UiKit.NewRect("Icon", _panelRT);
            icon.anchorMin = icon.anchorMax = new Vector2(0f, 0.5f);
            icon.pivot = new Vector2(0f, 0.5f);
            float d = _size.y * 0.62f;
            icon.sizeDelta = new Vector2(d, d);
            icon.anchoredPosition = new Vector2(_size.y * 0.2f, 0f);
            var iconImg = icon.gameObject.AddComponent<Image>();
            iconImg.sprite = UiKit.CircleSprite();
            iconImg.color = _coinColor;
            iconImg.raycastTarget = false;

            _label = UiKit.NewText(_panelRT, "Value", "0", _size.y * 0.55f, _textColor, TextAlignmentOptions.MidlineRight);
            _label.fontStyle = FontStyles.Bold;
            _label.enableAutoSizing = true;
            _label.fontSizeMin = 18f;
            _label.fontSizeMax = _size.y * 0.55f;
            UiKit.Stretch(_label.rectTransform);
            _label.rectTransform.offsetMin = new Vector2(_size.y * 0.2f + d + 10f, 4f);
            _label.rectTransform.offsetMax = new Vector2(-20f, -4f);
        }
    }
}
