using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BallBlastClone
{
    public class MergeScreen : MonoBehaviour
    {
        [Header("Сетка")]
        [Min(2)]
        [SerializeField, FormerlySerializedAs("columns")] private int _columns = 5;
        [Min(1)]
        [SerializeField, FormerlySerializedAs("minRows")] private int _minRows = 3;
        [Min(1)]
        [SerializeField, FormerlySerializedAs("maxRows")] private int _maxRows = 6;
        [Tooltip("Считать соседями и клетки по диагонали (иначе только вверх/вниз/влево/вправо)")]
        [SerializeField, FormerlySerializedAs("allowDiagonal")] private bool _allowDiagonal = false;
        [Tooltip("Шанс, что очередной шар при раскладке будет с таким же числом, как у уже стоящего рядом. 0 — чистый рандом, 1 — пары везде, где возможно")]
        [Range(0f, 1f)]
        [SerializeField, FormerlySerializedAs("neighborPairChance")] private float _neighborPairChance = 0.5f;

        [Header("Бонус за объединение")]
        [Tooltip("Множитель награды за каждое слияние. 1.5 → слитый из двух обычных шар даёт x1.5, из четырёх — x2.25, из восьми — x3.4 и т.д.")]
        [SerializeField, FormerlySerializedAs("rewardPerMerge")] private float _rewardPerMerge = 1.5f;

        [Header("Бомбы")]
        [Tooltip("Сколько бомб лежит на поле объединения в каждой волне. Бомба + любой шар = шар-бомба (взрывается при уничтожении). Неиспользованные бомбы пропадают")]
        [Min(0)]
        [SerializeField, FormerlySerializedAs("bombsPerWave")] private int _bombsPerWave = 1;
        [TextArea]
        [SerializeField, FormerlySerializedAs("bombHint")] private string _bombHint = "Бомбу можно слить с любым шаром — он станет бомбой.\nШар-бомба, слитый с обычным шаром, перестаёт быть бомбой.";

        [Header("Тексты")]
        [SerializeField, FormerlySerializedAs("title")] private string _title = "Объедини шары";
        [TextArea]
        [SerializeField, FormerlySerializedAs("hint")] private string _hint = "Шары с одинаковым числом сливаются, если стоят рядом.\nЧем больше шар — тем выше бонус к награде!";
        [SerializeField, FormerlySerializedAs("continueLabel")] private string _continueLabel = "Продолжить";
        [SerializeField, FormerlySerializedAs("autoMergeLabel")] private string _autoMergeLabel = "Объединить всё";
        [SerializeField, FormerlySerializedAs("showAutoMergeButton")] private bool _showAutoMergeButton = true;

        [Header("Оформление")]
        [Tooltip("Если пусто — берётся шрифт из HudUI (чтобы работала кириллица)")]
        [SerializeField, FormerlySerializedAs("font")] private TMP_FontAsset _font;
        [SerializeField, FormerlySerializedAs("backgroundColor")] private Color _backgroundColor = new Color(0.05f, 0.07f, 0.12f, 0.95f);

        public List<SphereSpec> Result { get; private set; } = new List<SphereSpec>();

        private static readonly Color _slotColor = new Color(1f, 1f, 1f, 0.07f);
        private static readonly Color _slotTargetColor = new Color(0.4f, 1f, 0.5f, 0.35f);

        private const float TopReserve = 490f;
        private const float BottomReserve = 440f;
        private static readonly Color _darkText = new Color(0.1f, 0.12f, 0.2f);
        public static Color TextColor => _darkText;
        public static Color BombItemColor => new Color(0.16f, 0.16f, 0.2f);

        private bool _built;
        private float _topInset;
        private RectTransform _canvasRT, _boardRT, _dragLayer;
        private GameObject _panel;
        private TMP_Text _hintLabel;
        private Button _autoButton;

        private MergeSphereView[] _grid = new MergeSphereView[0];
        private Image[] _slots = new Image[0];
        private readonly List<SphereSpec> _overflow = new List<SphereSpec>();
        private int _rows;
        private float _cellSize;
        private bool _done;
        private int _busy;
        private MergeSphereView _selected, _dragging;

        private static Sprite _circleSprite;

        public IEnumerator Run(List<SphereSpec> specs, int level)
        {
            Build();
            _done = false;
            _busy = 0;
            _selected = null;
            _dragging = null;

            float prevScale = Time.timeScale;
            Time.timeScale = 0f;

            _overflow.Clear();
            int capacity = _columns * _maxRows;
            int bombs = specs.Count > 0 ? Mathf.Clamp(_bombsPerWave, 0, capacity - 1) : 0;
            int ballCapacity = capacity - bombs;
            for (int i = ballCapacity; i < specs.Count; i++) _overflow.Add(specs[i]);
            int visible = Mathf.Min(specs.Count, ballCapacity);
            _rows = Mathf.Clamp(Mathf.CeilToInt((visible + bombs) / (float)_columns) + 1, _minRows, _maxRows);

            _panel.SetActive(true);
            yield return null;

            BuildBoard(specs, visible, bombs);
            RefreshHint();

            yield return new WaitUntil(() => _done);

            _panel.SetActive(false);
            foreach (Transform child in _boardRT) Destroy(child.gameObject);
            _grid = new MergeSphereView[0];
            Time.timeScale = prevScale > 0f ? prevScale : 1f;
        }

        public static Color TierColor(int tier)
            => Color.HSVToRGB(Mathf.Repeat(0.55f + tier * 0.11f, 1f), 0.55f, 1f);

        SphereSpec MergeSpecs(SphereSpec a, SphereSpec b)
        {
            if (a.IsBombItem || b.IsBombItem)
            {
                SphereSpec ball = a.IsBombItem ? b : a;
                return new SphereSpec(ball.Tier, ball.Hp, ball.RewardMultiplier, true);
            }

            return new SphereSpec(a.Tier + 1, a.Hp + b.Hp,
                (a.RewardMultiplier + b.RewardMultiplier) * 0.5f * _rewardPerMerge,
                a.IsBomb && b.IsBomb);
        }

        void Merge(MergeSphereView src, MergeSphereView dst)
        {
            SphereSpec merged = MergeSpecs(src.Spec, dst.Spec);
            _grid[src.Cell] = null;
            StartCoroutine(MergeRoutine(src, dst, merged));
        }

        IEnumerator MergeRoutine(MergeSphereView src, MergeSphereView dst, SphereSpec merged)
        {
            _busy++;
            Vector2 from = src.Rect.anchoredPosition;
            Vector2 to = dst.Rect.anchoredPosition;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.unscaledDeltaTime / 0.12f;
                src.Rect.anchoredPosition = Vector2.Lerp(from, to, Ease(t));
                yield return null;
            }
            Destroy(src.gameObject);
            dst.SetSpec(merged);
            _busy--;
            StartCoroutine(Punch(dst.Rect, 0.35f));
            RefreshHint();
        }

        void AutoMerge()
        {
            if (_done || _busy > 0 || _dragging != null) return;
            Select(null);

            while (FindAdjacentPair(out MergeSphereView a, out MergeSphereView b))
            {
                a.SetSpec(MergeSpecs(a.Spec, b.Spec));
                _grid[b.Cell] = null;
                Destroy(b.gameObject);
                StartCoroutine(Punch(a.Rect, 0.35f));
            }
            RefreshHint();
        }

        bool FindAdjacentPair(out MergeSphereView first, out MergeSphereView second)
        {
            first = second = null;
            int bestTier = int.MaxValue;
            for (int i = 0; i < _grid.Length; i++)
            {
                MergeSphereView v = _grid[i];
                if (v == null || v.Spec.IsBombItem || v.Spec.Tier >= bestTier) continue;
                for (int j = i + 1; j < _grid.Length; j++)
                {
                    MergeSphereView w = _grid[j];
                    if (w == null || w.Spec.IsBombItem || w.Spec.Tier != v.Spec.Tier || !IsAdjacent(i, j)) continue;
                    first = v; second = w; bestTier = v.Spec.Tier;
                    break;
                }
            }
            return first != null;
        }

        bool IsAdjacent(int a, int b)
        {
            int dr = Mathf.Abs(a / _columns - b / _columns);
            int dc = Mathf.Abs(a % _columns - b % _columns);
            if (dr == 0 && dc == 0) return false;
            return _allowDiagonal ? (dr <= 1 && dc <= 1) : (dr + dc == 1);
        }

        bool CanMerge(MergeSphereView a, MergeSphereView b)
        {
            if (a == null || b == null || a == b || !IsAdjacent(a.Cell, b.Cell)) return false;
            SphereSpec x = a.Spec, y = b.Spec;
            if (x.IsBombItem && y.IsBombItem) return false;
            if (x.IsBombItem) return !y.IsBomb;
            if (y.IsBombItem) return !x.IsBomb;
            return x.Tier == y.Tier;
        }

        void HighlightTargets(MergeSphereView v)
        {
            for (int i = 0; i < _slots.Length; i++)
                _slots[i].color = (v != null && CanMerge(v, _grid[i])) ? _slotTargetColor : _slotColor;
        }

        void OnContinue()
        {
            if (_done || _busy > 0 || _dragging != null) return;
            Result = new List<SphereSpec>();
            foreach (var v in _grid)
                if (v != null && !v.Spec.IsBombItem) Result.Add(v.Spec);
            Result.AddRange(_overflow);
            _done = true;
        }

        public void BeginDrag(MergeSphereView v, PointerEventData e)
        {
            if (_done || _busy > 0 || _dragging != null) return;
            Select(null);
            _dragging = v;
            HighlightTargets(v);
            v.Rect.SetParent(_dragLayer, true);
            v.Rect.SetAsLastSibling();
            v.Rect.localScale = Vector3.one * 1.1f;
            MoveToPointer(v, e);
        }

        public void Drag(MergeSphereView v, PointerEventData e)
        {
            if (_dragging != v) return;
            MoveToPointer(v, e);
        }

        public void EndDrag(MergeSphereView v, PointerEventData e)
        {
            if (_dragging != v) return;
            _dragging = null;
            HighlightTargets(null);
            v.Rect.localScale = Vector3.one;
            v.Rect.SetParent(_boardRT, true);

            int target = -1;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_boardRT, e.position, e.pressEventCamera, out Vector2 lp))
                target = CellAt(lp);

            if (target >= 0 && IsAdjacent(v.Cell, target))
            {
                MergeSphereView other = _grid[target];
                if (other == null)
                {
                    _grid[v.Cell] = null;
                    _grid[target] = v;
                    v.Cell = target;
                }
                else if (CanMerge(v, other))
                {
                    Merge(v, other);
                    return;
                }
            }
            StartCoroutine(MoveTo(v.Rect, CellPos(v.Cell), 0.12f));
        }

        public void Click(MergeSphereView v, PointerEventData e)
        {
            if (_done || _busy > 0 || e.dragging) return;

            if (_selected == null) { Select(v); return; }
            if (_selected == v) { Select(null); return; }

            if (CanMerge(_selected, v))
            {
                MergeSphereView src = _selected;
                Select(null);
                Merge(src, v);
            }
            else Select(v);
        }

        void Select(MergeSphereView v)
        {
            if (_selected != null) _selected.SetSelected(false);
            _selected = v;
            if (v != null) v.SetSelected(true);
            HighlightTargets(v);
        }

        void MoveToPointer(MergeSphereView v, PointerEventData e)
        {
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_dragLayer, e.position, e.pressEventCamera, out Vector2 lp))
                v.Rect.anchoredPosition = lp;
        }

        void BuildBoard(List<SphereSpec> specs, int visible, int bombs)
        {
            Rect cv = _canvasRT.rect;
            float cw = cv.width > 1f ? cv.width : 1080f;
            float ch = cv.height > 1f ? cv.height : 1920f;

            float availW = cw * 0.92f;
            float availH = Mathf.Max(300f, ch - TopReserve - _topInset - BottomReserve);
            _cellSize = Mathf.Floor(Mathf.Min(availW / _columns, availH / _rows));

            _boardRT.sizeDelta = new Vector2(_cellSize * _columns, _cellSize * _rows);
            _boardRT.anchoredPosition = new Vector2(0f, (BottomReserve - TopReserve - _topInset) * 0.5f);

            _grid = new MergeSphereView[_columns * _rows];

            _slots = new Image[_grid.Length];
            for (int i = 0; i < _grid.Length; i++)
            {
                RectTransform slot = NewRect("Slot", _boardRT);
                CenterAnchors(slot);
                float d = _cellSize * 0.9f;
                slot.sizeDelta = new Vector2(d, d);
                slot.anchoredPosition = CellPos(i);
                var img = slot.gameObject.AddComponent<Image>();
                img.sprite = CircleSprite();
                img.color = _slotColor;
                img.raycastTarget = false;
                _slots[i] = img;
            }

            List<SphereSpec> layout = ArrangeSpecs(specs, visible);
            for (int i = 0; i < bombs; i++)
                layout.Insert(Random.Range(0, layout.Count + 1), SphereSpec.BombItem());

            int total = visible + bombs;
            for (int i = 0; i < total; i++)
            {
                MergeSphereView v = CreateSphere(layout[i], i);
                _grid[i] = v;
                StartCoroutine(PopIn(v.Rect, i * 0.03f));
            }
        }

        List<SphereSpec> ArrangeSpecs(List<SphereSpec> specs, int visible)
        {
            var pool = new List<SphereSpec>(visible);
            for (int i = 0; i < visible; i++) pool.Add(specs[i]);

            var layout = new List<SphereSpec>(visible);
            var neighborTiers = new List<int>(4);
            for (int cell = 0; cell < visible; cell++)
            {
                neighborTiers.Clear();
                for (int j = 0; j < cell; j++)
                    if (IsAdjacent(cell, j)) neighborTiers.Add(layout[j].Tier);

                SphereSpec pick = null;
                if (neighborTiers.Count > 0 && Random.value < _neighborPairChance)
                {
                    var matches = new List<SphereSpec>();
                    foreach (var sp in pool)
                        if (neighborTiers.Contains(sp.Tier)) matches.Add(sp);
                    if (matches.Count > 0) pick = matches[Random.Range(0, matches.Count)];
                }
                if (pick == null) pick = pool[Random.Range(0, pool.Count)];

                pool.Remove(pick);
                layout.Add(pick);
            }
            return layout;
        }

        MergeSphereView CreateSphere(SphereSpec spec, int cell)
        {
            RectTransform rt = NewRect("Sphere", _boardRT);
            CenterAnchors(rt);
            float d = _cellSize * 0.86f;
            rt.sizeDelta = new Vector2(d, d);
            rt.anchoredPosition = CellPos(cell);

            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = CircleSprite();

            TMP_Text label = NewText("Value", rt, "", d * 0.3f, _darkText);
            label.fontStyle = FontStyles.Bold;
            label.enableAutoSizing = true;
            label.fontSizeMin = 12f;
            label.fontSizeMax = d * 0.34f;
            Stretch(label.rectTransform);
            label.rectTransform.offsetMin = new Vector2(d * 0.1f, d * 0.1f);
            label.rectTransform.offsetMax = new Vector2(-d * 0.1f, -d * 0.1f);

            var view = rt.gameObject.AddComponent<MergeSphereView>();
            view.Setup(this, img, label, rt);
            view.Cell = cell;
            view.SetSpec(spec);
            return view;
        }

        Vector2 CellPos(int cell)
        {
            int c = cell % _columns;
            int r = cell / _columns;
            return new Vector2((c - (_columns - 1) * 0.5f) * _cellSize, ((_rows - 1) * 0.5f - r) * _cellSize);
        }

        int CellAt(Vector2 local)
        {
            float w = _columns * _cellSize, h = _rows * _cellSize;
            float fx = local.x + w * 0.5f;
            float fy = h * 0.5f - local.y;
            if (fx < 0f || fy < 0f || fx >= w || fy >= h) return -1;
            return (int)(fy / _cellSize) * _columns + (int)(fx / _cellSize);
        }

        void RefreshHint()
        {
            int balls = 0, pairs = 0, bombItems = 0;
            for (int i = 0; i < _grid.Length; i++)
            {
                if (_grid[i] == null) continue;
                if (_grid[i].Spec.IsBombItem) bombItems++; else balls++;
                for (int j = i + 1; j < _grid.Length; j++)
                    if (CanMerge(_grid[i], _grid[j])) pairs++;
            }

            _hintLabel.text = _hint + (bombItems > 0 && !string.IsNullOrEmpty(_bombHint) ? "\n" + _bombHint : "")
                           + "\nШаров: " + (balls + _overflow.Count) + "   ·   Можно слить сейчас: " + pairs;

            if (_autoButton) _autoButton.interactable = FindAdjacentPair(out _, out _);
        }

        static float Ease(float t)
        {
            t = Mathf.Clamp01(t);
            return 1f - (1f - t) * (1f - t) * (1f - t);
        }

        IEnumerator MoveTo(RectTransform rt, Vector2 target, float duration)
        {
            _busy++;
            Vector2 from = rt.anchoredPosition;
            float t = 0f;
            while (t < 1f && rt != null)
            {
                t += Time.unscaledDeltaTime / duration;
                rt.anchoredPosition = Vector2.Lerp(from, target, Ease(t));
                yield return null;
            }
            if (rt != null) rt.anchoredPosition = target;
            _busy--;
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

                rt.localScale = Vector3.one * (Ease(k) + 0.15f * Mathf.Sin(k * Mathf.PI));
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
                rt.localScale = Vector3.one * (1f + 0.3f * Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI));
                yield return null;
            }
            if (rt != null) rt.localScale = Vector3.one;
        }

        void Build()
        {
            if (_built) return;
            _built = true;
            _topInset = UiKit.TopSafeInset();

            if (FindObjectOfType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            if (_font == null)
            {
                var hud = FindObjectOfType<HudUI>();
                if (hud != null)
                {
                    if (hud.LevelText) _font = hud.LevelText.font;
                    else if (hud.CoinsText) _font = hud.CoinsText.font;
                }
            }

            var canvasGO = new GameObject("MergeCanvas", typeof(RectTransform), typeof(Canvas),
                                          typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGO.transform.SetParent(transform, false);
            var canvas = canvasGO.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            var scaler = canvasGO.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;
            _canvasRT = (RectTransform)canvasGO.transform;

            RectTransform panelRT = NewRect("Panel", _canvasRT);
            Stretch(panelRT);
            panelRT.gameObject.AddComponent<Image>().color = _backgroundColor;
            _panel = panelRT.gameObject;

            TMP_Text titleLabel = NewText("Title", panelRT, _title, 72f, Color.white);
            titleLabel.fontStyle = FontStyles.Bold;
            TopAnchor(titleLabel.rectTransform, -70f - _topInset, 120f);

            _hintLabel = NewText("Hint", panelRT, "", 34f, new Color(1f, 1f, 1f, 0.85f));
            TopAnchor(_hintLabel.rectTransform, -250f - _topInset, 220f);

            _boardRT = NewRect("Board", panelRT);
            CenterAnchors(_boardRT);

            Button continueBtn = NewButton("ContinueButton", panelRT, _continueLabel,
                new Color(0.2f, 0.7f, 0.35f), new Vector2(0f, 110f), new Vector2(580f, 150f));
            continueBtn.onClick.AddListener(OnContinue);

            if (_showAutoMergeButton)
            {
                _autoButton = NewButton("AutoMergeButton", panelRT, _autoMergeLabel,
                    new Color(0.25f, 0.45f, 0.85f), new Vector2(0f, 290f), new Vector2(500f, 110f));
                _autoButton.onClick.AddListener(AutoMerge);
            }

            _dragLayer = NewRect("DragLayer", panelRT);
            Stretch(_dragLayer);

            _panel.SetActive(false);
        }

        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        static void CenterAnchors(RectTransform rt)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        }

        static void TopAnchor(RectTransform rt, float y, float height)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, y);
            rt.sizeDelta = new Vector2(-60f, height);
        }

        TMP_Text NewText(string name, Transform parent, string text, float size, Color color)
        {
            RectTransform rt = NewRect(name, parent);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (_font) t.font = _font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = TextAlignmentOptions.Center;
            t.raycastTarget = false;
            return t;
        }

        Button NewButton(string name, Transform parent, string label, Color color, Vector2 pos, Vector2 size)
        {
            RectTransform rt = NewRect(name, parent);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;

            TMP_Text txt = NewText("Label", rt, label, size.y * 0.38f, Color.white);
            txt.fontStyle = FontStyles.Bold;
            Stretch(txt.rectTransform);
            return btn;
        }

        static Sprite CircleSprite()
        {
            if (_circleSprite != null) return _circleSprite;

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
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(r - dist);
                    float k = ((dx / r) - (dy / r)) * 0.5f + 0.5f;
                    float shade = Mathf.Lerp(1f, 0.78f, Mathf.Clamp01(k));
                    byte s = (byte)Mathf.RoundToInt(shade * 255f);
                    px[y * n + x] = new Color32(s, s, s, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            _circleSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
            return _circleSprite;
        }
    }
}
