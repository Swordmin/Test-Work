using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace BallBlastClone
{
    public class WaveProgressBar : MonoBehaviour
    {
        [SerializeField, FormerlySerializedAs("spawner")] private BoulderSpawner _spawner;

        [Header("Положение (в координатах канваса 1080x1920)")]
        [Tooltip("(0.5, 1) — верх по центру")]
        [SerializeField, FormerlySerializedAs("anchor")] private Vector2 _anchor = new Vector2(0.5f, 1f);
        [SerializeField, FormerlySerializedAs("offset")] private Vector2 _offset = new Vector2(-20f, -30f);
        [Tooltip("На сколько опустить полоску вниз, освободив верх экрана под полоску HP")]
        [SerializeField, FormerlySerializedAs("lowerBy")] private float _lowerBy = 110f;
        [SerializeField, FormerlySerializedAs("size")] private Vector2 _size = new Vector2(500f, 84f);
        [SerializeField, FormerlySerializedAs("sortingOrder")] private int _sortingOrder = 50;

        [Header("Поведение")]
        [Tooltip("Выкл — полоска заполняется по мере прохождения волны. Вкл — полоска убывает вместе с оставшимися шарами")]
        [SerializeField, FormerlySerializedAs("drainBar")] private bool _drainBar = false;
        [Tooltip("Скорость плавного изменения (доли полоски в секунду)")]
        [SerializeField, FormerlySerializedAs("smoothSpeed")] private float _smoothSpeed = 1.5f;
        [SerializeField, FormerlySerializedAs("labelFormat")] private string _labelFormat = "Волна {0}  ·  осталось шаров: {1}";

        [Header("Оформление")]
        [SerializeField, FormerlySerializedAs("backgroundColor")] private Color _backgroundColor = new Color(0f, 0f, 0f, 0.55f);
        [SerializeField, FormerlySerializedAs("startColor")] private Color _startColor = new Color(0.95f, 0.6f, 0.2f);
        [SerializeField, FormerlySerializedAs("endColor")] private Color _endColor = new Color(0.3f, 0.85f, 0.35f);

        private RectTransform _fillRT;
        private Image _fillImage;
        private TMP_Text _label;
        private float _shown;

        public BoulderSpawner Spawner { get => _spawner; set => _spawner = value; }

        void Awake() { Build(); }

        void Update()
        {
            if (_spawner == null)
            {
                _spawner = FindObjectOfType<BoulderSpawner>();
                if (_spawner == null) return;
            }

            float remaining01 = _spawner.BallsRemaining01;
            float target = _drainBar ? remaining01 : 1f - remaining01;

            bool towardsStart = _drainBar ? target > _shown : target < _shown;
            float speed = towardsStart ? _smoothSpeed * 5f : _smoothSpeed;
            _shown = Mathf.MoveTowards(_shown, target, speed * Time.unscaledDeltaTime);

            _fillRT.anchorMax = new Vector2(Mathf.Clamp01(_shown), 1f);
            float progress = _drainBar ? 1f - _shown : _shown;
            _fillImage.color = Color.Lerp(_startColor, _endColor, progress);
            _label.text = string.Format(_labelFormat, _spawner.CurrentWave, _spawner.WaveBallsRemaining);
        }

        void Build()
        {
            RectTransform canvasRT = UiKit.NewOverlayCanvas("WaveBarCanvas", transform, _sortingOrder, false);

            RectTransform bar = UiKit.NewRect("WaveBar", canvasRT);
            bar.anchorMin = bar.anchorMax = bar.pivot = _anchor;
            float down = _anchor.y > 0.5f ? _lowerBy + UiKit.TopSafeInset() : 0f;
            bar.anchoredPosition = _offset + Vector2.down * down;
            bar.sizeDelta = _size;
            var bg = bar.gameObject.AddComponent<Image>();
            bg.color = _backgroundColor;
            bg.raycastTarget = false;

            RectTransform track = UiKit.NewRect("Track", bar);
            UiKit.Stretch(track);
            track.offsetMin = new Vector2(6f, 6f);
            track.offsetMax = new Vector2(-6f, -6f);

            _fillRT = UiKit.NewRect("Fill", track);
            _fillRT.anchorMin = Vector2.zero;
            _fillRT.anchorMax = new Vector2(0f, 1f);
            _fillRT.offsetMin = _fillRT.offsetMax = Vector2.zero;
            _fillImage = _fillRT.gameObject.AddComponent<Image>();
            _fillImage.color = _startColor;
            _fillImage.raycastTarget = false;

            _label = UiKit.NewText(bar, "Label", "", _size.y * 0.4f, Color.white);
            _label.fontStyle = FontStyles.Bold;
            _label.enableAutoSizing = true;
            _label.fontSizeMin = 14f;
            _label.fontSizeMax = _size.y * 0.4f;
            UiKit.Stretch(_label.rectTransform);
            _label.rectTransform.offsetMin = new Vector2(12f, 0f);
            _label.rectTransform.offsetMax = new Vector2(-12f, 0f);
        }
    }
}
