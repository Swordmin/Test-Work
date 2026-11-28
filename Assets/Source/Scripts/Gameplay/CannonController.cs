using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.EventSystems;

namespace BallBlastClone
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class CannonController : MonoBehaviour
    {
        [Header("Движение")]
        [SerializeField, FormerlySerializedAs("moveSpeed")] private float _moveSpeed = 12f;
        [SerializeField, FormerlySerializedAs("xLimit")] private float _xLimit = 3.5f;
        [Tooltip("Отступ пушки от края видимой области. Нужен на узких экранах телефонов, где xLimit может выйти за экран")]
        [SerializeField, FormerlySerializedAs("screenMargin")] private float _screenMargin = 0.5f;

        [Header("Стрельба")]
        [SerializeField, FormerlySerializedAs("muzzle")] private Transform _muzzle;
        [SerializeField, FormerlySerializedAs("projectilePrefab")] private Projectile _projectilePrefab;
        [Tooltip("Если задан — используется всегда. Иначе берётся снаряд, выбранный в профиле.")]
        [SerializeField, FormerlySerializedAs("projectileOverride")] private ProjectileData _projectileOverride;
        [Tooltip("Базовый урон одного снаряда (умножается на множитель из ProjectileData)")]
        [SerializeField, FormerlySerializedAs("damage")] private float _damage = 2f;
        [Tooltip("Выстрелов в секунду (умножается на множитель из ProjectileData)")]
        [SerializeField, FormerlySerializedAs("fireRate")] private float _fireRate = 4f;
        [Range(1, 7)]
        [SerializeField, FormerlySerializedAs("barrels")] private int _barrels = 1;
        [SerializeField, FormerlySerializedAs("barrelSpacing")] private float _barrelSpacing = 0.25f;

        [Header("Множители улучшений (ставит UpgradeShop)")]
        [SerializeField, FormerlySerializedAs("bonusMoveSpeedMult")] private float _bonusMoveSpeedMult = 1f;
        [SerializeField, FormerlySerializedAs("bonusDamageMult")] private float _bonusDamageMult = 1f;
        [Tooltip("Плоская прибавка к урону от улучшений (+0.5 за уровень)")]
        [SerializeField, FormerlySerializedAs("bonusDamageFlat")] private float _bonusDamageFlat = 0f;
        [SerializeField, FormerlySerializedAs("bonusFireRateMult")] private float _bonusFireRateMult = 1f;
        [SerializeField, FormerlySerializedAs("bonusProjectileSizeMult")] private float _bonusProjectileSizeMult = 1f;

        [Header("Монеты")]
        [Tooltip("0 — магнит выключен")]
        [SerializeField, FormerlySerializedAs("magnetRadius")] private float _magnetRadius = 0f;

        public float MagnetRadius => _magnetRadius;

        public float CurrentDamage => _damage * (_current != null ? _current.DamageMultiplier : 1f) * _bonusDamageMult + _bonusDamageFlat;
        public float CurrentFireRate => Mathf.Max(0.1f, _fireRate * (_current != null ? _current.FireRateMultiplier : 1f) * _bonusFireRateMult);
        public float CurrentMoveSpeed => _moveSpeed * _bonusMoveSpeedMult;

        private Camera _cam;
        private CannonHealth _health;
        private ProjectileData _current;
        private float _fireTimer;

        public int Barrels => _barrels;
        public float BonusMoveSpeedMult { get => _bonusMoveSpeedMult; set => _bonusMoveSpeedMult = value; }
        public float BonusDamageMult { get => _bonusDamageMult; set => _bonusDamageMult = value; }
        public float BonusDamageFlat { get => _bonusDamageFlat; set => _bonusDamageFlat = value; }
        public float BonusFireRateMult { get => _bonusFireRateMult; set => _bonusFireRateMult = value; }
        public float BonusProjectileSizeMult { get => _bonusProjectileSizeMult; set => _bonusProjectileSizeMult = value; }

        void Awake()
        {
            var rb = GetComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.interpolation = RigidbodyInterpolation2D.None;
            foreach (var c in GetComponents<Collider2D>()) c.isTrigger = true;
            _health = GetComponent<CannonHealth>();
        }

        void Start()
        {
            _cam = Camera.main;
            RefreshProjectile();
            PlayerProfile.Changed += RefreshProjectile;
        }

        void OnDestroy() { PlayerProfile.Changed -= RefreshProjectile; }

        void RefreshProjectile()
        {
            if (_projectileOverride != null) { _current = _projectileOverride; return; }
            if (GameManager.Instance != null)
                _current = GameManager.Instance.GetProjectile(PlayerProfile.SelectedProjectileId);
        }

        void Update()
        {
            if (GameManager.Instance == null || !GameManager.Instance.IsPlaying || _current == null) return;
            Move();
            Shoot();
        }

        void Move()
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;

            float x = transform.position.x;
            float target = x;

            if (TryGetPointer(out Vector2 screenPos))
            {
                target = _cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, Mathf.Abs(_cam.transform.position.z))).x;
            }
            else
            {
                float h = Input.GetAxisRaw("Horizontal");
                if (Mathf.Abs(h) > 0.01f) target = x + h * 10f;
            }

            float limit = _xLimit;
            if (_cam.orthographic) limit = Mathf.Min(limit, Mathf.Max(0f, _cam.orthographicSize * _cam.aspect - _screenMargin));
            target = Mathf.Clamp(target, -limit, limit);
            Vector3 p = transform.position;
            p.x = Mathf.MoveTowards(p.x, target, _moveSpeed * _bonusMoveSpeedMult * Time.deltaTime);
            transform.position = p;
        }

        static bool TryGetPointer(out Vector2 screenPos)
        {
            screenPos = default;
            EventSystem es = EventSystem.current;

            if (Input.touchCount > 0)
            {
                Touch t = Input.GetTouch(0);
                if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) return false;

                if (es != null && es.IsPointerOverGameObject(t.fingerId)) return false;
                screenPos = t.position;
                return true;
            }

            if (Input.GetMouseButton(0))
            {
                if (es != null && es.IsPointerOverGameObject()) return false;
                screenPos = Input.mousePosition;
                return true;
            }
            return false;
        }

        void Shoot()
        {
            float rate = Mathf.Max(0.1f, _fireRate * _current.FireRateMultiplier * _bonusFireRateMult);
            float interval = 1f / rate;
            _fireTimer += Time.deltaTime;
            while (_fireTimer >= interval)
            {
                _fireTimer -= interval;
                Fire();
            }
        }

        void Fire()
        {
            float dmg = _damage * _current.DamageMultiplier * _bonusDamageMult + _bonusDamageFlat;
            Vector3 origin = _muzzle ? _muzzle.position : transform.position;

            for (int i = 0; i < _barrels; i++)
            {
                float offset = i - (_barrels - 1) / 2f;
                Vector3 pos = origin + Vector3.right * offset * _barrelSpacing;
                Quaternion rot = Quaternion.Euler(0f, 0f, -offset * _current.SpreadAngle);
                Projectile p = Instantiate(_projectilePrefab, pos, rot);
                p.Init(_current, dmg, _bonusProjectileSizeMult);
            }
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (other.TryGetComponent(out Coin coin)) coin.Collect();
            else HandleBoulder(other);
        }

        void OnTriggerStay2D(Collider2D other) { HandleBoulder(other); }

        void HandleBoulder(Collider2D other)
        {
            if (!other.TryGetComponent(out Boulder boulder)) return;
            if (_health != null) _health.TakeDamage(boulder.ContactDamage);
            else GameManager.Instance.GameOver();
        }
    }
}
