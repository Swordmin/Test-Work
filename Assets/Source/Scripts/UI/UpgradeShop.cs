using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace BallBlastClone
{
    public class UpgradeShop : MonoBehaviour
    {
        [Header("Улучшения")]
        [SerializeField, FormerlySerializedAs("upgrades")] private List<RunUpgradeEntry> _upgrades = RunUpgradeEntry.CreateDefaults();
        [Min(1)]
        [SerializeField, FormerlySerializedAs("cardsCount")] private int _cardsCount = 3;
        [Tooltip("Если включено — после покупки одной карточки остальные блокируются («на выбор»)")]
        [SerializeField, FormerlySerializedAs("buyOnlyOne")] private bool _buyOnlyOne = false;

        [Header("Реролл")]
        [Min(0)]
        [SerializeField, FormerlySerializedAs("rerollBaseCost")] private int _rerollBaseCost = 10;
        [Tooltip("Во сколько раз растёт цена реролла после каждого обновления (в рамках одного экрана)")]
        [Min(1f)]
        [SerializeField, FormerlySerializedAs("rerollCostGrowth")] private float _rerollCostGrowth = 1.5f;

        [Header("Лечение")]
        [Tooltip("Цена первого лечения (до конца забега)")]
        [Min(0)]
        [SerializeField, FormerlySerializedAs("healBaseCost")] private int _healBaseCost = 15;
        [Tooltip("Во сколько раз растёт цена после каждой покупки лечения. Цена не сбрасывается между волнами")]
        [Min(1f)]
        [SerializeField, FormerlySerializedAs("healCostGrowth")] private float _healCostGrowth = 1.25f;
        [Tooltip("Доля максимального HP, восстанавливаемая за одну покупку (1 — полное лечение)")]
        [Range(0.05f, 1f)]
        [SerializeField, FormerlySerializedAs("healFraction")] private float _healFraction = 1f;

        [Header("Тексты")]
        [SerializeField, FormerlySerializedAs("title")] private string _title = "Улучшения";
        [SerializeField, FormerlySerializedAs("coinsPrefix")] private string _coinsPrefix = "Монеты: ";
        [SerializeField, FormerlySerializedAs("buyLabel")] private string _buyLabel = "Купить";
        [SerializeField, FormerlySerializedAs("soldLabel")] private string _soldLabel = "Куплено";
        [SerializeField, FormerlySerializedAs("rerollLabel")] private string _rerollLabel = "Обновить";
        [SerializeField, FormerlySerializedAs("healLabel")] private string _healLabel = "Лечение";
        [SerializeField, FormerlySerializedAs("resetLabel")] private string _resetLabel = "Сброс прогресса";
        [SerializeField, FormerlySerializedAs("resetConfirmLabel")] private string _resetConfirmLabel = "Точно сбросить?";
        [SerializeField, FormerlySerializedAs("continueLabel")] private string _continueLabel = "Продолжить";

        [Header("Оформление")]
        [Tooltip("Если пусто — берётся шрифт из HudUI (чтобы работала кириллица)")]
        [SerializeField, FormerlySerializedAs("font")] private TMP_FontAsset _font;
        [SerializeField, FormerlySerializedAs("backgroundColor")] private Color _backgroundColor = new Color(0.05f, 0.07f, 0.12f, 0.96f);
        [SerializeField, FormerlySerializedAs("cardColor")] private Color _cardColor = new Color(0.15f, 0.18f, 0.27f);

        private class CardView
        {
            public int Index { get; set; }
            public bool Sold { get; set; }
            public RectTransform Root { get; set; }
            public Button Buy { get; set; }
            public TMP_Text BuyText { get; set; }
            public TMP_Text Level { get; set; }
            public TMP_Text Total { get; set; }
        }

        private const float TopReserve = 330f;
        private const float BottomReserve = 540f;

        private readonly Dictionary<RunUpgradeType, int> _levels = new Dictionary<RunUpgradeType, int>();
        private readonly List<CardView> _cards = new List<CardView>();

        private bool _built, _done, _bought;
        private int _rerollCount;
        private int _healCount;
        private float _resetConfirmUntil;
        private CannonHealth _cannonHealth;
        private GameObject _panel;
        private RectTransform _canvasRT, _cardsRT;
        private TMP_Text _coinsLabel, _rerollText, _healText, _resetText;
        private Button _rerollButton, _healButton, _resetButton;

        public int GetLevel(RunUpgradeType type)
        {
            _levels.TryGetValue(type, out int l);
            return l;
        }

        public bool HasAvailable()
        {
            foreach (var u in _upgrades)
                if (GetLevel(u.Type) < u.MaxLevel) return true;
            return false;
        }

        public IEnumerator Run()
        {
            CannonHealth hp = FindObjectOfType<CannonHealth>();
            bool canHeal = hp != null && hp.CurrentHp < hp.MaxHp - 0.01f;
            if (!HasAvailable() && !canHeal) yield break;

            Build();
            _done = false;
            _bought = false;
            _rerollCount = 0;
            _resetConfirmUntil = 0f;
            _cannonHealth = null;

            float prevScale = Time.timeScale;
            Time.timeScale = 0f;

            _panel.SetActive(true);
            yield return null;

            PlayerProfile.Changed += RefreshAll;
            Deal();

            yield return new WaitUntil(() => _done);

            PlayerProfile.Changed -= RefreshAll;
            _panel.SetActive(false);
            ClearCards();
            PlayerProfile.Save();
            ApplyToPlayer();
            Time.timeScale = prevScale > 0f ? prevScale : 1f;
        }

        void Deal()
        {
            ClearCards();

            var available = new List<int>();
            for (int i = 0; i < _upgrades.Count; i++)
                if (GetLevel(_upgrades[i].Type) < _upgrades[i].MaxLevel) available.Add(i);

            for (int i = available.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (available[i], available[j]) = (available[j], available[i]);
            }

            int n = Mathf.Min(_cardsCount, available.Count);
            if (n == 0) { RefreshAll(); return; }

            Rect cv = _canvasRT.rect;
            float cw = cv.width > 1f ? cv.width : 1080f;
            float ch = cv.height > 1f ? cv.height : 1920f;

            const float gap = 24f;
            float cardW = Mathf.Min(420f, (cw * 0.94f - gap * (n - 1)) / n);
            float availH = Mathf.Max(300f, ch - TopReserve - BottomReserve);
            float cardH = Mathf.Min(cardW * 1.9f, availH);

            _cardsRT.sizeDelta = new Vector2(cardW * n + gap * (n - 1), cardH);
            _cardsRT.anchoredPosition = new Vector2(0f, (BottomReserve - TopReserve) * 0.5f);

            for (int k = 0; k < n; k++)
            {
                float x = (k - (n - 1) * 0.5f) * (cardW + gap);
                CardView c = CreateCard(available[k], new Vector2(cardW, cardH), x);
                _cards.Add(c);
                StartCoroutine(PopIn(c.Root, k * 0.08f));
            }
            RefreshAll();
        }

        CardView CreateCard(int index, Vector2 size, float x)
        {
            RunUpgradeEntry e = _upgrades[index];
            var c = new CardView { Index = index };

            RectTransform root = UiKit.NewRect("Card", _cardsRT);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = size;
            root.anchoredPosition = new Vector2(x, 0f);
            root.gameObject.AddComponent<Image>().color = _cardColor;
            c.Root = root;

            RectTransform bar = UiKit.NewRect("Accent", root);
            bar.anchorMin = new Vector2(0f, 1f);
            bar.anchorMax = new Vector2(1f, 1f);
            bar.pivot = new Vector2(0.5f, 1f);
            bar.sizeDelta = new Vector2(0f, 16f);
            bar.anchoredPosition = Vector2.zero;
            var barImg = bar.gameObject.AddComponent<Image>();
            barImg.color = e.Color;
            barImg.raycastTarget = false;

            TMP_Text name = BandText(root, "Name", 0.84f, 0.96f, e.DisplayName, 40f, Color.white, true);
            name.enableAutoSizing = true; name.fontSizeMin = 20f; name.fontSizeMax = 40f;

            c.Level = BandText(root, "Level", 0.77f, 0.84f, "", 30f, new Color(1f, 1f, 1f, 0.7f), false);

            TMP_Text delta = BandText(root, "Delta", 0.58f, 0.76f,
                e.FormatBonus(1),
                72f, e.Color, true);
            delta.enableAutoSizing = true; delta.fontSizeMin = 30f; delta.fontSizeMax = 72f;

            TMP_Text desc = BandText(root, "Desc", 0.38f, 0.58f, e.Description, 30f, new Color(1f, 1f, 1f, 0.85f), false);
            desc.enableAutoSizing = true; desc.fontSizeMin = 18f; desc.fontSizeMax = 30f;

            c.Total = BandText(root, "Total", 0.24f, 0.36f, "", 28f, new Color(1f, 1f, 1f, 0.6f), false);

            RectTransform btnRT = UiKit.NewRect("BuyButton", root);
            UiKit.Band(btnRT, 0.08f, 0.04f, 0.92f, 0.22f);
            c.Buy = UiKit.SetupButton(btnRT, _buyLabel, new Color(0.2f, 0.7f, 0.35f), 40f, out TMP_Text buyText);
            c.BuyText = buyText;
            CardView captured = c;
            c.Buy.onClick.AddListener(() => Buy(captured));
            return c;
        }

        static TMP_Text BandText(Transform parent, string name, float yMin, float yMax, string text, float size, Color color, bool bold)
        {
            TextMeshProUGUI t = UiKit.NewText(parent, name, text, size, color);
            UiKit.Band(t.rectTransform, 0.06f, yMin, 0.94f, yMax);
            if (bold) t.fontStyle = FontStyles.Bold;
            return t;
        }

        void ClearCards()
        {
            foreach (var c in _cards)
                if (c.Root != null) Destroy(c.Root.gameObject);
            _cards.Clear();
        }

        void Buy(CardView c)
        {
            if (_done || c.Sold) return;
            if (_buyOnlyOne && _bought) return;

            RunUpgradeEntry e = _upgrades[c.Index];
            int level = GetLevel(e.Type);
            if (level >= e.MaxLevel) return;
            if (!PlayerProfile.TrySpend(e.GetCost(level))) return;

            _levels[e.Type] = level + 1;
            c.Sold = true;
            _bought = true;
            ApplyToPlayer();
            RefreshAll();
            StartCoroutine(Punch(c.Root, 0.3f));
        }

        void Reroll()
        {
            if (_done) return;
            if (!PlayerProfile.TrySpend(RerollCost())) return;
            _rerollCount++;
            Deal();
        }

        int HealCost() => Mathf.RoundToInt(_healBaseCost * Mathf.Pow(_healCostGrowth, _healCount));

        CannonHealth GetHealth()
        {
            if (_cannonHealth == null) _cannonHealth = FindObjectOfType<CannonHealth>();
            return _cannonHealth;
        }

        void Heal()
        {
            if (_done) return;
            CannonHealth h = GetHealth();
            if (h == null || h.CurrentHp >= h.MaxHp) return;
            if (!PlayerProfile.TrySpend(HealCost())) return;

            _healCount++;
            h.Heal(h.MaxHp * _healFraction);
            RefreshAll();
            StartCoroutine(Punch((RectTransform)_healButton.transform, 0.3f));
        }

        void RefreshHeal(int coins)
        {
            if (_healButton == null) return;
            CannonHealth h = GetHealth();
            int cost = HealCost();
            if (h == null)
            {
                _healText.text = _healLabel;
                _healButton.interactable = false;
                return;
            }
            bool full = h.CurrentHp >= h.MaxHp - 0.01f;
            _healText.text = _healLabel + "  " + Mathf.CeilToInt(h.CurrentHp) + "/" + Mathf.CeilToInt(h.MaxHp)
                            + (full ? "" : "  " + cost + " $");
            _healButton.interactable = !full && coins >= cost;
        }

        void OnResetClicked()
        {
            if (_done) return;
            if (Time.unscaledTime > _resetConfirmUntil)
            {
                _resetConfirmUntil = Time.unscaledTime + 3f;
                RefreshReset();
                StartCoroutine(ResetConfirmTimeout());
                return;
            }

            _done = true;
            PlayerProfile.Changed -= RefreshAll;
            PlayerProfile.ResetAll();
            if (GameManager.Instance != null) GameManager.Instance.Restart();
        }

        IEnumerator ResetConfirmTimeout()
        {
            while (Time.unscaledTime <= _resetConfirmUntil) yield return null;
            RefreshReset();
        }

        void RefreshReset()
        {
            if (_resetText == null) return;
            bool confirming = Time.unscaledTime <= _resetConfirmUntil;
            _resetText.text = confirming ? _resetConfirmLabel : _resetLabel;
            _resetButton.image.color = confirming ? new Color(0.85f, 0.2f, 0.2f) : new Color(0.35f, 0.15f, 0.15f);
        }

        int RerollCost() => Mathf.RoundToInt(_rerollBaseCost * Mathf.Pow(_rerollCostGrowth, _rerollCount));

        void RefreshAll()
        {
            if (!_built || _coinsLabel == null) return;
            int coins = PlayerProfile.Coins;
            _coinsLabel.text = _coinsPrefix + coins;

            foreach (var c in _cards)
            {
                RunUpgradeEntry e = _upgrades[c.Index];
                int level = GetLevel(e.Type);
                int cost = e.GetCost(level);

                c.Level.text = c.Sold ? "Ур. " + level : "Ур. " + level + " → " + (level + 1);
                c.Total.text = "Итого: " + e.FormatBonus(c.Sold ? level : level + 1);
                c.BuyText.text = c.Sold ? _soldLabel : _buyLabel + "  " + cost + " $";
                c.Buy.interactable = !c.Sold && coins >= cost && !(_buyOnlyOne && _bought);
            }

            RefreshHeal(coins);
            RefreshReset();

            int rc = RerollCost();
            _rerollText.text = _rerollLabel + "  " + rc + " $";
            _rerollButton.interactable = coins >= rc && HasAvailable() && !(_buyOnlyOne && _bought);
        }

        float Bonus(RunUpgradeType type)
        {
            foreach (var u in _upgrades)
                if (u.Type == type) return u.GetBonus(GetLevel(type));
            return 0f;
        }

        void ApplyToPlayer()
        {
            var cannon = FindObjectOfType<CannonController>();
            if (cannon == null) return;

            cannon.BonusFireRateMult = 1f + Bonus(RunUpgradeType.FireRate);
            cannon.BonusDamageFlat = Bonus(RunUpgradeType.Damage);
            cannon.BonusMoveSpeedMult = 1f + Bonus(RunUpgradeType.MoveSpeed);
            cannon.BonusProjectileSizeMult = 1f + Bonus(RunUpgradeType.ProjectileSize);

            var health = cannon.GetComponent<CannonHealth>();
            if (health != null) health.ExtraInvulnerableTime = Bonus(RunUpgradeType.InvulnerabilityTime);
        }

        IEnumerator PopIn(RectTransform rt, float delay)
        {
            rt.localScale = Vector3.zero;
            float wait = 0f;
            while (wait < delay) { wait += Time.unscaledDeltaTime; yield return null; }

            float t = 0f;
            while (t < 1f && rt != null)
            {
                t += Time.unscaledDeltaTime / 0.25f;
                float k = Mathf.Clamp01(t);
                float ease = 1f - (1f - k) * (1f - k) * (1f - k);
                rt.localScale = Vector3.one * (ease + 0.1f * Mathf.Sin(k * Mathf.PI));
                yield return null;
            }
            if (rt != null) rt.localScale = Vector3.one;
        }

        IEnumerator Punch(RectTransform rt, float duration)
        {
            float t = 0f;
            while (t < 1f && rt != null)
            {
                t += Time.unscaledDeltaTime / duration;
                rt.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI));
                yield return null;
            }
            if (rt != null) rt.localScale = Vector3.one;
        }

        void Build()
        {
            if (_built) return;
            _built = true;

            UiKit.EnsureEventSystem();
            if (_font != null) UiKit.DefaultFont = _font;

            _canvasRT = UiKit.NewOverlayCanvas("UpgradeCanvas", transform, 500, true);

            RectTransform panelRT = UiKit.NewRect("Panel", _canvasRT);
            UiKit.Stretch(panelRT);
            panelRT.gameObject.AddComponent<Image>().color = _backgroundColor;
            _panel = panelRT.gameObject;

            TMP_Text titleLabel = UiKit.NewText(panelRT, "Title", _title, 72f, Color.white);
            titleLabel.fontStyle = FontStyles.Bold;
            Top(titleLabel.rectTransform, -70f, 120f);

            _coinsLabel = UiKit.NewText(panelRT, "Coins", "", 52f, new Color(1f, 0.85f, 0.25f));
            _coinsLabel.fontStyle = FontStyles.Bold;
            Top(_coinsLabel.rectTransform, -200f, 90f);

            _cardsRT = UiKit.NewRect("Cards", panelRT);
            _cardsRT.anchorMin = _cardsRT.anchorMax = _cardsRT.pivot = new Vector2(0.5f, 0.5f);

            _rerollButton = UiKit.NewBottomButton(panelRT, "RerollButton", _rerollLabel, new Color(0.25f, 0.45f, 0.85f),
                new Vector2(0f, 290f), new Vector2(560f, 110f), out _rerollText);
            _rerollButton.onClick.AddListener(Reroll);

            _healButton = UiKit.NewBottomButton(panelRT, "HealButton", _healLabel, new Color(0.85f, 0.25f, 0.35f),
                new Vector2(0f, 415f), new Vector2(560f, 110f), out _healText);
            _healButton.onClick.AddListener(Heal);

            RectTransform resetRT = UiKit.NewRect("ResetButton", panelRT);
            resetRT.anchorMin = resetRT.anchorMax = resetRT.pivot = new Vector2(0f, 1f);
            resetRT.anchoredPosition = new Vector2(30f, -30f);
            resetRT.sizeDelta = new Vector2(300f, 90f);
            _resetButton = UiKit.SetupButton(resetRT, _resetLabel, new Color(0.35f, 0.15f, 0.15f), 30f, out _resetText);
            _resetButton.onClick.AddListener(OnResetClicked);

            Button continueBtn = UiKit.NewBottomButton(panelRT, "ContinueButton", _continueLabel, new Color(0.2f, 0.7f, 0.35f),
                new Vector2(0f, 110f), new Vector2(580f, 150f), out TMP_Text _);
            continueBtn.onClick.AddListener(() => { if (!_done) _done = true; });

            _panel.SetActive(false);
        }

        static void Top(RectTransform rt, float y, float height)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, y);
            rt.sizeDelta = new Vector2(-60f, height);
        }
    }
}
