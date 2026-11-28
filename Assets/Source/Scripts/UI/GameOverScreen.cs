using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace BallBlastClone
{
    public class GameOverScreen : MonoBehaviour
    {
        [Header("Тексты")]
        [SerializeField, FormerlySerializedAs("title")] private string _title = "Забег окончен";
        [SerializeField, FormerlySerializedAs("waveLabel")] private string _waveLabel = "Волна";
        [SerializeField, FormerlySerializedAs("recordLabel")] private string _recordLabel = "Рекорд: ";
        [SerializeField, FormerlySerializedAs("coinsLabel")] private string _coinsLabel = "Монет добыто";
        [SerializeField, FormerlySerializedAs("statsTitle")] private string _statsTitle = "Характеристики";
        [SerializeField, FormerlySerializedAs("restartLabel")] private string _restartLabel = "Начать заново";

        [Header("Перезапуск")]
        [Tooltip("Обнулять монеты при перезапуске. Рекорд и открытые снаряды сохраняются в любом случае")]
        [SerializeField, FormerlySerializedAs("resetCoinsOnRestart")] private bool _resetCoinsOnRestart = true;

        [Header("Оформление")]
        [Tooltip("Если пусто — берётся шрифт из HudUI (чтобы работала кириллица)")]
        [SerializeField, FormerlySerializedAs("font")] private TMP_FontAsset _font;
        [SerializeField, FormerlySerializedAs("backgroundColor")] private Color _backgroundColor = new Color(0.05f, 0.07f, 0.12f, 0.96f);
        [SerializeField, FormerlySerializedAs("cardColor")] private Color _cardColor = new Color(0.15f, 0.18f, 0.27f);
        [SerializeField, FormerlySerializedAs("accentColor")] private Color _accentColor = new Color(1f, 0.85f, 0.25f);

        private const float RowHeight = 78f;

        private bool _built;
        private GameObject _panel;
        private RectTransform _canvasRT, _cardRT;

        public void Show()
        {
            Build();
            Populate();
            _panel.SetActive(true);
            StartCoroutine(PopIn(_cardRT));
        }

        void Populate()
        {
            for (int i = _cardRT.childCount - 1; i >= 0; i--)
                Destroy(_cardRT.GetChild(i).gameObject);

            float y = 0f;

            y = BigLine(y, _waveLabel, PlayerProfile.Level.ToString(), 150f, 120f, _accentColor);
            y = TextLine(y, _recordLabel + PlayerProfile.BestWave, 44f, 64f, new Color(1f, 1f, 1f, 0.7f));
            y = Row(y, _coinsLabel, PlayerProfile.RunCoinsEarned.ToString(), _accentColor, true);

            y += 20f;
            y = TextLine(y, _statsTitle, 48f, 80f, Color.white, true);

            var cannon = FindObjectOfType<CannonController>();
            var health = FindObjectOfType<CannonHealth>();

            bool alt = false;
            if (cannon != null)
            {
                y = Row(y, "Урон", Num(cannon.CurrentDamage) + BonusFlat(cannon.BonusDamageFlat), Color.white, alt = !alt);
                y = Row(y, "Скорострельность", Num(cannon.CurrentFireRate) + " /с" + Bonus(cannon.BonusFireRateMult), Color.white, alt = !alt);
                y = Row(y, "Скорость пушки", Num(cannon.CurrentMoveSpeed) + Bonus(cannon.BonusMoveSpeedMult), Color.white, alt = !alt);
                y = Row(y, "Размер снарядов", "x" + Num(cannon.BonusProjectileSizeMult), Color.white, alt = !alt);
                y = Row(y, "Стволы", cannon.Barrels.ToString(), Color.white, alt = !alt);
            }
            if (health != null)
            {
                y = Row(y, "Здоровье", Mathf.CeilToInt(health.MaxHp).ToString(), Color.white, alt = !alt);
                y = Row(y, "Неуязвимость", Num(health.TotalInvulnerableTime) + " с", Color.white, alt = !alt);
            }

            _cardRT.sizeDelta = new Vector2(_cardRT.sizeDelta.x, y + 30f);
        }

        static string Num(float v) => v.ToString("0.##");

        static string BonusFlat(float v)
            => v > 0.001f ? "  <color=#6BE38A>(+" + Num(v) + ")</color>" : "";

        static string Bonus(float mult)
        {
            int pct = Mathf.RoundToInt((mult - 1f) * 100f);
            return pct > 0 ? "  <color=#6BE38A>(+" + pct + "%)</color>" : "";
        }

        float BigLine(float y, string caption, string value, float valueSize, float height, Color color)
        {
            TMP_Text cap = UiKit.NewText(_cardRT, "Caption", caption, 44f, new Color(1f, 1f, 1f, 0.7f));
            Place(cap.rectTransform, y + 14f, 56f);

            TMP_Text val = UiKit.NewText(_cardRT, "BigValue", value, valueSize, color);
            val.fontStyle = FontStyles.Bold;
            val.enableAutoSizing = true; val.fontSizeMin = 40f; val.fontSizeMax = valueSize;
            Place(val.rectTransform, y + 70f, height);
            return y + 70f + height;
        }

        float TextLine(float y, string text, float size, float height, Color color, bool bold = false)
        {
            TMP_Text t = UiKit.NewText(_cardRT, "Line", text, size, color);
            if (bold) t.fontStyle = FontStyles.Bold;
            Place(t.rectTransform, y, height);
            return y + height;
        }

        float Row(float y, string label, string value, Color valueColor, bool shaded)
        {
            RectTransform row = UiKit.NewRect("Row", _cardRT);
            Place(row, y, RowHeight);
            var bg = row.gameObject.AddComponent<Image>();
            bg.color = shaded ? new Color(1f, 1f, 1f, 0.06f) : new Color(1f, 1f, 1f, 0f);
            bg.raycastTarget = false;

            TMP_Text l = UiKit.NewText(row, "Label", label, 38f, new Color(1f, 1f, 1f, 0.85f), TextAlignmentOptions.MidlineLeft);
            UiKit.Band(l.rectTransform, 0.04f, 0f, 0.55f, 1f);
            l.enableAutoSizing = true; l.fontSizeMin = 18f; l.fontSizeMax = 38f;

            TMP_Text v = UiKit.NewText(row, "Value", value, 40f, valueColor, TextAlignmentOptions.MidlineRight);
            v.fontStyle = FontStyles.Bold;
            UiKit.Band(v.rectTransform, 0.45f, 0f, 0.96f, 1f);
            v.enableAutoSizing = true; v.fontSizeMin = 18f; v.fontSizeMax = 40f;
            return y + RowHeight;
        }

        static void Place(RectTransform rt, float y, float height)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -y);
            rt.sizeDelta = new Vector2(0f, height);
        }

        void Build()
        {
            if (_built) return;
            _built = true;

            UiKit.EnsureEventSystem();
            if (_font != null) UiKit.DefaultFont = _font;

            _canvasRT = UiKit.NewOverlayCanvas("GameOverCanvas", transform, 600, true);

            RectTransform panelRT = UiKit.NewRect("Panel", _canvasRT);
            UiKit.Stretch(panelRT);
            panelRT.gameObject.AddComponent<Image>().color = _backgroundColor;
            _panel = panelRT.gameObject;

            TMP_Text titleLabel = UiKit.NewText(panelRT, "Title", _title, 72f, new Color(0.95f, 0.35f, 0.35f));
            titleLabel.fontStyle = FontStyles.Bold;
            titleLabel.rectTransform.anchorMin = new Vector2(0f, 1f);
            titleLabel.rectTransform.anchorMax = new Vector2(1f, 1f);
            titleLabel.rectTransform.pivot = new Vector2(0.5f, 1f);
            titleLabel.rectTransform.anchoredPosition = new Vector2(0f, -70f);
            titleLabel.rectTransform.sizeDelta = new Vector2(-60f, 120f);

            _cardRT = UiKit.NewRect("Card", panelRT);
            _cardRT.anchorMin = _cardRT.anchorMax = _cardRT.pivot = new Vector2(0.5f, 0.5f);
            _cardRT.sizeDelta = new Vector2(900f, 1000f);
            _cardRT.anchoredPosition = new Vector2(0f, 40f);
            _cardRT.gameObject.AddComponent<Image>().color = _cardColor;

            Button restart = UiKit.NewBottomButton(panelRT, "RestartButton", _restartLabel, new Color(0.2f, 0.7f, 0.35f),
                new Vector2(0f, 110f), new Vector2(580f, 150f), out TMP_Text _);
            restart.onClick.AddListener(OnRestart);

            _panel.SetActive(false);
        }

        void OnRestart()
        {
            PlayerProfile.StartNewRun(_resetCoinsOnRestart);
            if (GameManager.Instance != null) GameManager.Instance.Restart();
        }

        IEnumerator PopIn(RectTransform rt)
        {
            rt.localScale = Vector3.zero;
            float t = 0f;
            while (t < 1f && rt != null)
            {
                t += Time.unscaledDeltaTime / 0.3f;
                float k = Mathf.Clamp01(t);
                float ease = 1f - (1f - k) * (1f - k) * (1f - k);
                rt.localScale = Vector3.one * (ease + 0.08f * Mathf.Sin(k * Mathf.PI));
                yield return null;
            }
            if (rt != null) rt.localScale = Vector3.one;
        }
    }
}
