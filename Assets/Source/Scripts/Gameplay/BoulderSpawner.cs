using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace BallBlastClone
{
    public class BoulderSpawner : MonoBehaviour
    {
        [SerializeField, FormerlySerializedAs("prefab")] private Boulder _prefab;
        [SerializeField, FormerlySerializedAs("interval")] private float _interval = 2.5f;

        [Header("Экран объединения")]
        [Tooltip("Показывать мини-игру с объединением шаров перед каждой волной")]
        [SerializeField, FormerlySerializedAs("useMergeScreen")] private bool _useMergeScreen = true;
        [Tooltip("Если не задан — ищется на сцене, а если нет — создаётся автоматически")]
        [SerializeField, FormerlySerializedAs("mergeScreen")] private MergeScreen _mergeScreen;

        [Header("Улучшения между волнами")]
        [Tooltip("После каждой волны показывать экран улучшений")]
        [SerializeField, FormerlySerializedAs("useUpgradeShop")] private bool _useUpgradeShop = true;
        [Tooltip("Если не задан — ищется на сцене, а если нет — создаётся автоматически")]
        [SerializeField, FormerlySerializedAs("upgradeShop")] private UpgradeShop _upgradeShop;
        [Tooltip("Через сколько секунд после последнего шара все оставшиеся монеты сами полетят к пушке (0 — сразу)")]
        [Min(0f)]
        [SerializeField, FormerlySerializedAs("coinCollectTimeout")] private float _coinCollectTimeout = 3f;
        [Tooltip("Максимум секунд на полёт монет к пушке, после этого экран улучшений откроется в любом случае")]
        [Min(0.5f)]
        [SerializeField, FormerlySerializedAs("coinFlyTimeout")] private float _coinFlyTimeout = 3f;

        [Header("HUD (создаётся автоматически)")]
        [SerializeField, FormerlySerializedAs("showCoinsDisplay")] private bool _showCoinsDisplay = true;
        [SerializeField, FormerlySerializedAs("showWaveProgressBar")] private bool _showWaveProgressBar = true;

        [Header("Количество шаров для мерджа (прогрессия)")]
        [Tooltip("Сколько шаров лежит на экране объединения на 1-м уровне")]
        [Min(1)]
        [SerializeField, FormerlySerializedAs("mergeStartCount")] private int _mergeStartCount = 4;
        [Tooltip("Сколько шаров добавляется за каждый следующий уровень. Дробное значение работает как накопление: 0.5 — +1 шар каждые 2 уровня, 1.5 — +3 шара каждые 2 уровня")]
        [Min(0f)]
        [SerializeField, FormerlySerializedAs("mergeAddPerLevel")] private float _mergeAddPerLevel = 2f;
        [Tooltip("Максимум шаров на экране объединения (0 — без ограничения)")]
        [Min(0)]
        [SerializeField, FormerlySerializedAs("mergeMaxCount")] private int _mergeMaxCount = 0;

        [Header("Числа на шарах для мерджа (рандом)")]
        [Tooltip("Потолок номинала на 1-м уровне. Номинал шара = HP уровня × 2^тир: тир 0 — самое маленькое число, 1 — вдвое больше, 2 — вчетверо и т.д. Случайный тир выбирается от 0 до потолка")]
        [Min(0)]
        [SerializeField, FormerlySerializedAs("startMaxTier")] private int _startMaxTier = 1;
        [Tooltip("На сколько тиров растёт потолок за каждый уровень. Потолок = startMaxTier + floor(уровень × это значение). 0.25 — +1 тир каждые 4 уровня, 0 — потолок не растёт")]
        [Min(0f)]
        [SerializeField, FormerlySerializedAs("maxTierPerLevel")] private float _maxTierPerLevel = 0.25f;
        [Tooltip("Абсолютный максимум потолка. Тиры выше 3 дают всё более крупные числа, но размер шара на поле остаётся максимальным")]
        [Range(0, 20)]
        [SerializeField, FormerlySerializedAs("maxTierCap")] private int _maxTierCap = 3;
        [Tooltip("Вес каждого следующего тира относительно предыдущего. 1 — все числа равновероятны, меньше 1 — чаще выпадают маленькие, больше 1 — чаще большие")]
        [Min(0.01f)]
        [SerializeField, FormerlySerializedAs("higherTierWeight")] private float _higherTierWeight = 1f;

        [Header("Появление")]
        [Tooltip("Нижняя граница высоты появления (0 — низ экрана, 1 — верх)")]
        [Range(0f, 1f)]
        [SerializeField, FormerlySerializedAs("spawnHeightMin")] private float _spawnHeightMin = 0.6f;
        [Tooltip("Верхняя граница высоты появления")]
        [Range(0f, 1f)]
        [SerializeField, FormerlySerializedAs("spawnHeightMax")] private float _spawnHeightMax = 0.85f;
        [Tooltip("Дополнительный отступ за краем экрана, чтобы шар не был виден в момент создания")]
        [SerializeField, FormerlySerializedAs("offscreenMargin")] private float _offscreenMargin = 0.3f;
        [Tooltip("Сколько секунд шар выезжает из-за края до включения физики")]
        [SerializeField, FormerlySerializedAs("entryDuration")] private float _entryDuration = 1.2f;

        [Header("Баланс")]
        [Tooltip("Используются только если экран объединения выключен; иначе количество задаётся блоком «Количество шаров для мерджа»")]
        [SerializeField, FormerlySerializedAs("baseCount")] private int _baseCount = 4;
        [SerializeField, FormerlySerializedAs("extraPerLevel")] private int _extraPerLevel = 2;
        [SerializeField, FormerlySerializedAs("baseHp")] private float _baseHp = 10f;
        [SerializeField, FormerlySerializedAs("hpGrowthPerLevel")] private float _hpGrowthPerLevel = 1.25f;

        private Camera _cam;
        private float _pendingHp;
        private int _pendingBalls;

        public float LevelTotalHp { get; private set; }

        public float RemainingHp
        {
            get
            {
                float sum = _pendingHp;
                foreach (var b in Boulder.All) sum += b.RemainingTotalHp;
                return sum;
            }
        }

        public int CurrentWave { get; private set; } = 1;

        public int WaveBallsTotal { get; private set; }

        public int WaveBallsRemaining
        {
            get
            {
                int sum = _pendingBalls;
                foreach (var b in Boulder.All) sum += b.RemainingBalls;
                return sum;
            }
        }

        public float BallsRemaining01 => WaveBallsTotal <= 0 ? 1f : Mathf.Clamp01(WaveBallsRemaining / (float)WaveBallsTotal);

        public float Remaining01 => LevelTotalHp <= 0f ? 1f : Mathf.Clamp01(RemainingHp / LevelTotalHp);

        IEnumerator Start()
        {
            _cam = Camera.main;
            CreateHud();
            yield return null;
            while (true)
            {
                Coin.SetAttractAll(false);
                int level = PlayerProfile.Level;
                CurrentWave = level;
                int count = GetBallCount(level);
                float hp = _baseHp * Mathf.Pow(_hpGrowthPerLevel, level - 1);
                int maxTier = GetMaxTier(level);

                var specs = new List<SphereSpec>(count);
                for (int i = 0; i < count; i++)
                {
                    int tier = RollTier(maxTier);
                    specs.Add(new SphereSpec(tier, hp * (1 << tier)));
                }
                SetLevelPlan(specs);

                if (_useMergeScreen)
                {
                    MergeScreen screen = GetMergeScreen();
                    yield return StartCoroutine(screen.Run(specs, level));
                    specs = screen.Result;
                    SetLevelPlan(specs);
                }

                Shuffle(specs);

                for (int i = 0; i < specs.Count; i++)
                {
                    while (!GameManager.Instance.IsPlaying) yield return null;
                    SphereSpec s = specs[i];
                    SpawnOne(s);
                    _pendingHp -= ChainHpOf(s);
                    _pendingBalls -= Boulder.ChainCount(Boulder.SizeForTier(s.Tier));
                    yield return new WaitForSeconds(_interval);
                }
                _pendingHp = 0f;
                _pendingBalls = 0;

                while (Boulder.Alive > 0)
                {
                    if (!GameManager.Instance.IsPlaying) yield break;
                    yield return null;
                }

                PlayerProfile.Level++;
                PlayerProfile.Save();

                yield return StartCoroutine(WaitForCoins());
                if (!GameManager.Instance.IsPlaying) yield break;

                if (_useUpgradeShop)
                    yield return StartCoroutine(GetUpgradeShop().Run());
            }
        }

        IEnumerator WaitForCoins()
        {
            yield return new WaitForSeconds(0.5f);

            float waited = 0f;
            while (Coin.Alive > 0 && waited < _coinCollectTimeout)
            {
                if (!GameManager.Instance.IsPlaying) yield break;
                waited += Time.deltaTime;
                yield return null;
            }

            if (Coin.Alive > 0)
            {
                Coin.SetAttractAll(true);
                float flown = 0f;
                while (Coin.Alive > 0 && flown < _coinFlyTimeout)
                {
                    if (!GameManager.Instance.IsPlaying) yield break;
                    flown += Time.deltaTime;
                    yield return null;
                }
            }
            Coin.SetAttractAll(false);
        }

        void CreateHud()
        {
            if (_showCoinsDisplay && FindObjectOfType<CoinsDisplay>() == null)
                new GameObject("CoinsDisplay").AddComponent<CoinsDisplay>();
            if (_showWaveProgressBar && FindObjectOfType<WaveProgressBar>() == null)
                new GameObject("WaveProgressBar").AddComponent<WaveProgressBar>().Spawner = this;
        }

        UpgradeShop GetUpgradeShop()
        {
            if (_upgradeShop == null) _upgradeShop = FindObjectOfType<UpgradeShop>();
            if (_upgradeShop == null) _upgradeShop = new GameObject("UpgradeShop").AddComponent<UpgradeShop>();
            return _upgradeShop;
        }

        public int GetBallCount(int level)
        {
            if (!_useMergeScreen) return _baseCount + (level - 1) * _extraPerLevel;

            int count = _mergeStartCount + Mathf.FloorToInt((level - 1) * _mergeAddPerLevel);
            if (_mergeMaxCount > 0) count = Mathf.Min(count, _mergeMaxCount);
            return Mathf.Max(1, count);
        }

        public int GetMaxTier(int level)
        {
            int tier = _startMaxTier + Mathf.FloorToInt(level * _maxTierPerLevel);
            return Mathf.Clamp(tier, 0, Mathf.Max(0, _maxTierCap));
        }

        int RollTier(int maxTier)
        {
            if (maxTier <= 0) return 0;
            if (Mathf.Approximately(_higherTierWeight, 1f)) return Random.Range(0, maxTier + 1);

            float total = 0f;
            for (int t = 0; t <= maxTier; t++) total += Mathf.Pow(_higherTierWeight, t);

            float roll = Random.value * total;
            for (int t = 0; t <= maxTier; t++)
            {
                roll -= Mathf.Pow(_higherTierWeight, t);
                if (roll <= 0f) return t;
            }
            return maxTier;
        }

        MergeScreen GetMergeScreen()
        {
            if (_mergeScreen == null) _mergeScreen = FindObjectOfType<MergeScreen>();
            if (_mergeScreen == null) _mergeScreen = new GameObject("MergeScreen").AddComponent<MergeScreen>();
            return _mergeScreen;
        }

        static float ChainHpOf(SphereSpec s) => Boulder.ChainHp(Boulder.SizeForTier(s.Tier), s.Hp);

        void SetLevelPlan(List<SphereSpec> specs)
        {
            float total = 0f;
            foreach (var s in specs) total += ChainHpOf(s);
            LevelTotalHp = total;
            _pendingHp = total;

            int balls = 0;
            foreach (var s in specs) balls += Boulder.ChainCount(Boulder.SizeForTier(s.Tier));
            WaveBallsTotal = balls;
            _pendingBalls = balls;
        }

        static void Shuffle(List<SphereSpec> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        void SpawnOne(SphereSpec spec)
        {
            bool fromLeft = Random.value < 0.5f;
            float dir = fromLeft ? 1f : -1f;

            Boulder b = Instantiate(_prefab);
            b.Init(Boulder.SizeForTier(spec.Tier), spec.Hp, dir, 0f, spec.RewardMultiplier, spec.IsBomb);

            float r = b.WorldRadius;
            float leftEdge = ViewportToWorld(0f, 0f).x;
            float rightEdge = ViewportToWorld(1f, 0f).x;
            float y = ViewportToWorld(0f, Random.Range(_spawnHeightMin, _spawnHeightMax)).y;

            Vector2 from, to;
            if (fromLeft)
            {
                from = new Vector2(leftEdge - r - _offscreenMargin, y);
                to = new Vector2(leftEdge + r, y);
            }
            else
            {
                from = new Vector2(rightEdge + r + _offscreenMargin, y);
                to = new Vector2(rightEdge - r, y);
            }

            b.StartEntry(from, to, _entryDuration);
        }

        Vector2 ViewportToWorld(float vx, float vy)
        {
            return _cam.ViewportToWorldPoint(new Vector3(vx, vy, Mathf.Abs(_cam.transform.position.z)));
        }
    }
}
