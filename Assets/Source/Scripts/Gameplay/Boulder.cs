using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;

namespace BallBlastClone
{
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public class Boulder : MonoBehaviour
    {
        public const int MaxSizeLevel = 3;

        public static int SizeForTier(int tier) => Mathf.Clamp(tier, 0, MaxSizeLevel);

        public static int Alive { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Alive = 0; _all.Clear(); }

        private static readonly List<Boulder> _all = new List<Boulder>();

        public static IReadOnlyList<Boulder> All => _all;

        [Header("Ссылки")]
        [SerializeField, FormerlySerializedAs("hpText")] private TMP_Text _hpText;
        [SerializeField, FormerlySerializedAs("coinPrefab")] private Coin _coinPrefab;

        [Header("Размеры (индекс = уровень размера)")]
        [SerializeField, FormerlySerializedAs("sizeScales")] private float[] _sizeScales = { 0.6f, 1f, 1.5f, 2.1f };

        [Header("Физика")]
        [SerializeField, FormerlySerializedAs("horizontalSpeed")] private float _horizontalSpeed = 2f;
        [SerializeField, FormerlySerializedAs("baseBounceSpeed")] private float _baseBounceSpeed = 9f;
        [SerializeField, FormerlySerializedAs("bounceSizeBonus")] private float _bounceSizeBonus = 0.15f;
        [SerializeField, FormerlySerializedAs("gravityScale")] private float _gravityScale = 2f;

        [Header("Разделение")]
        [Tooltip("Начальная скорость вверх у осколков в долях от скорости отскока ОСКОЛКА (не родителя). 0 — осколки просто падают, 1 — подлетают как после отскока от пола")]
        [Range(0f, 1f)]
        [SerializeField, FormerlySerializedAs("splitLaunchFactor")] private float _splitLaunchFactor = 0.35f;
        [Tooltip("Боковой разлёт осколков в долях от смещения (0 — спавн в одной точке)")]
        [SerializeField, FormerlySerializedAs("splitOffset")] private float _splitOffset = 0.2f;

        [Header("Награда")]
        [SerializeField, FormerlySerializedAs("coinsPerHp")] private float _coinsPerHp = 0.2f;
        [SerializeField, FormerlySerializedAs("coinsPerSizeLevel")] private int _coinsPerSizeLevel = 2;

        [Header("Бомба")]
        [Tooltip("Радиус взрыва в мировых единицах (от края взрывающегося шара до края цели)")]
        [SerializeField, FormerlySerializedAs("bombRadius")] private float _bombRadius = 3f;
        [Tooltip("Урон взрыва = HP бомбы × это значение")]
        [SerializeField, FormerlySerializedAs("bombDamageMultiplier")] private float _bombDamageMultiplier = 1f;
        [Tooltip("Спрайт, который красится в цвет бомбы. Если пусто — берётся SpriteRenderer на шаре или его потомках")]
        [SerializeField, FormerlySerializedAs("bombTint")] private SpriteRenderer _bombTint;

        [Header("Урон пушке при касании")]
        [SerializeField, FormerlySerializedAs("baseContactDamage")] private float _baseContactDamage = 15f;
        [SerializeField, FormerlySerializedAs("contactDamagePerSize")] private float _contactDamagePerSize = 10f;

        private Rigidbody2D _body;
        private CircleCollider2D _col;
        private bool _entering;
        private float _hp, _maxHp, _dirX = 1f;
        private int _sizeLevel;
        private bool _dead;
        private float _rewardMultiplier = 1f;
        private bool _isBomb;
        private Color _baseColor = Color.white;
        private float _flashTimer;
        private const float FlashDuration = 0.25f;

        public Rigidbody2D Body => _body;
        public bool IsBomb => _isBomb;
        public int SizeLevel => _sizeLevel;

        public float RewardMultiplier => _rewardMultiplier;
        public bool IsEntering => _entering;

        public float WorldRadius =>
            _col.radius * Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.y));
        public float ContactDamage => _baseContactDamage + _contactDamagePerSize * _sizeLevel;

        public float RemainingTotalHp =>
            _dead ? 0f : _hp + (_sizeLevel > 0 ? 2f * ChainHp(_sizeLevel - 1, Mathf.Ceil(_maxHp / 2f)) : 0f);

        public static int ChainCount(int size) => (1 << (Mathf.Max(0, size) + 1)) - 1;

        public int RemainingBalls => _dead ? 0 : ChainCount(_sizeLevel);

        public static float ChainHp(int size, float hp)
            => hp + (size > 0 ? 2f * ChainHp(size - 1, Mathf.Ceil(hp / 2f)) : 0f);

        float BounceSpeed => BounceSpeedFor(_sizeLevel);

        float BounceSpeedFor(int size) => _baseBounceSpeed * (1f + size * _bounceSizeBonus);

        void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _col = GetComponent<CircleCollider2D>();
            if (_bombTint == null) _bombTint = GetComponent<SpriteRenderer>();
            if (_bombTint == null) _bombTint = GetComponentInChildren<SpriteRenderer>();
            if (_bombTint != null) _baseColor = _bombTint.color;
            Alive++;
            _all.Add(this);
        }

        void OnDestroy() { Alive--; _all.Remove(this); }

        public static Color BombColor(float hp)
        {
            if (hp < 3f) return new Color(0.3f, 0.85f, 0.35f);
            if (hp <= 8f) return new Color(1f, 0.9f, 0.25f);
            if (hp < 16f) return new Color(1f, 0.6f, 0.15f);
            return new Color(0.95f, 0.2f, 0.2f);
        }

        public void Init(int size, float health, float direction, float launchSpeedY = 0f, float rewardMult = 1f, bool bomb = false)
        {
            _isBomb = bomb;
            _rewardMultiplier = Mathf.Max(1f, rewardMult);
            _sizeLevel = Mathf.Clamp(size, 0, _sizeScales.Length - 1);
            _maxHp = _hp = Mathf.Max(1f, health);
            _dirX = direction >= 0f ? 1f : -1f;
            transform.localScale = Vector3.one * _sizeScales[_sizeLevel];
            _body.gravityScale = _gravityScale;
            if (launchSpeedY != 0f) SetVelocity(new Vector2(_dirX * _horizontalSpeed, launchSpeedY));
            ApplyTint();
            UpdateText();
        }

        void ApplyTint()
        {
            if (_bombTint == null) return;
            Color c = _isBomb ? BombColor(_maxHp) : _baseColor;
            if (_flashTimer > 0f) c = Color.Lerp(c, Color.white, _flashTimer / FlashDuration);
            _bombTint.color = c;
        }

        void Update()
        {
            if (_flashTimer <= 0f) return;
            _flashTimer -= Time.deltaTime;
            ApplyTint();
        }

        void FixedUpdate()
        {
            if (_entering) return;
            Vector2 v = GetVelocity();
            v.x = _dirX * _horizontalSpeed;
            SetVelocity(v);
        }

        void OnCollisionEnter2D(Collision2D c)
        {
            ContactPoint2D cp = c.GetContact(0);
            Vector2 pos = transform.position;

            if (Mathf.Abs(cp.normal.y) > 0.6f && cp.point.y < pos.y)
            {
                Vector2 v = GetVelocity();
                v.y = BounceSpeed;
                SetVelocity(v);
            }
            else if (Mathf.Abs(cp.normal.x) > 0.6f)
            {
                _dirX = cp.point.x > pos.x ? -1f : 1f;
            }
        }

        public void StartEntry(Vector2 from, Vector2 to, float duration)
        {
            StopAllCoroutines();
            StartCoroutine(EntryRoutine(from, to, duration));
        }

        IEnumerator EntryRoutine(Vector2 from, Vector2 to, float duration)
        {
            _entering = true;
            _col.enabled = false;
            _body.bodyType = RigidbodyType2D.Kinematic;
            _body.gravityScale = 0f;
            SetVelocity(Vector2.zero);
            transform.position = from;

            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / Mathf.Max(0.01f, duration);
                float k = Mathf.Clamp01(t);
                float eased = 1f - Mathf.Pow(1f - k, 3f);
                transform.position = Vector2.Lerp(from, to, eased);
                yield return null;
            }

            transform.position = to;
            _body.bodyType = RigidbodyType2D.Dynamic;
            _body.gravityScale = _gravityScale;
            _col.enabled = true;
            _entering = false;
            SetVelocity(new Vector2(_dirX * _horizontalSpeed, 0f));
        }

        public void TakeDamage(float amount)
        {
            if (_dead) return;
            _hp -= amount;
            if (_hp <= 0f) Die();
            else UpdateText();
        }

        void Die()
        {
            _dead = true;
            SpawnCoins();
            if (_isBomb) Explode();

            if (_sizeLevel > 0)
            {
                float childHp = Mathf.Ceil(_maxHp / 2f);
                for (int i = 0; i < 2; i++)
                {
                    float side = i == 0 ? -1f : 1f;
                    Vector3 pos = transform.position + Vector3.right * side * _splitOffset * transform.localScale.x;
                    Boulder child = Instantiate(this, pos, Quaternion.identity);
                    child._baseColor = _baseColor;

                    float launch = child.BounceSpeedFor(_sizeLevel - 1) * _splitLaunchFactor;
                    child.Init(_sizeLevel - 1, childHp, side, launch, _rewardMultiplier);
                }
            }
            Destroy(gameObject);
        }

        void Explode()
        {
            float damage = _maxHp * _bombDamageMultiplier;
            Vector2 center = transform.position;

            var targets = new List<Boulder>(_all);
            foreach (Boulder b in targets)
            {
                if (b == null || b == this || b._dead || b._entering) continue;
                float gap = Vector2.Distance(center, b.transform.position) - b.WorldRadius;
                if (gap > _bombRadius) continue;
                b._flashTimer = FlashDuration;
                b.TakeDamage(damage);
            }

            BombBlast.Spawn(center, _bombRadius, BombColor(_maxHp));
        }

        void SpawnCoins()
        {
            if (_coinPrefab == null) return;
            int count = 1 + _sizeLevel * _coinsPerSizeLevel;

            int baseTotal = Mathf.Max(count, Mathf.RoundToInt(_maxHp * _coinsPerHp));
            int total = Mathf.Max(count, Mathf.RoundToInt(baseTotal * _rewardMultiplier));
            int each = total / count;
            int extra = total % count;

            for (int i = 0; i < count; i++)
            {
                Coin c = Instantiate(_coinPrefab, transform.position, Quaternion.identity);
                c.Init(each + (i < extra ? 1 : 0), new Vector2(Random.Range(-1.5f, 1.5f), Random.Range(2f, 4f)));
            }
        }

        void UpdateText()
        {
            if (!_hpText) return;
            string s = Format(_hp);
            if (_rewardMultiplier > 1.001f)
                s += "\n<size=55%><color=#FFD84A>x" +
                     _rewardMultiplier.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "</color></size>";
            _hpText.text = s;
        }

        public static string Format(float v)
        {
            long n = (long)Mathf.Ceil(v);
            if (n >= 1000000) return (n / 1000000f).ToString("0.#") + "M";
            if (n >= 1000) return (n / 1000f).ToString("0.#") + "K";
            return n.ToString();
        }

        Vector2 GetVelocity()
        {
#if UNITY_6000_0_OR_NEWER
            return _body.linearVelocity;
#else
            return _body.velocity;
#endif
        }

        void SetVelocity(Vector2 v)
        {
#if UNITY_6000_0_OR_NEWER
            _body.linearVelocity = v;
#else
            _body.velocity = v;
#endif
        }
    }
}
