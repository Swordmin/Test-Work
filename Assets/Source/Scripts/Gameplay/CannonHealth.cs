using UnityEngine;
using UnityEngine.Serialization;

namespace BallBlastClone
{
    public class CannonHealth : MonoBehaviour
    {
        [Header("Здоровье")]
        [SerializeField, FormerlySerializedAs("maxHealth")] private float _maxHealth = 100f;

        [Header("Полоса здоровья")]
        [Tooltip("Создавать красивую полоску HP над пушкой (CannonHealthBar)")]
        [SerializeField, FormerlySerializedAs("createHealthBar")] private bool _createHealthBar = true;

        [Header("Неуязвимость после попадания")]
        [SerializeField, FormerlySerializedAs("invulnerableTime")] private float _invulnerableTime = 1.5f;
        [SerializeField, FormerlySerializedAs("blinkFrequency")] private float _blinkFrequency = 12f;

        public float MaxHp => _maxHealth;
        public float CurrentHp { get; private set; }
        public bool IsInvulnerable => _invulnTimer > 0f;

        public float TotalInvulnerableTime => _invulnerableTime + ExtraInvulnerableTime;

        public float ExtraInvulnerableTime { get; set; }

        private float _invulnTimer;
        private SpriteRenderer[] _renderers;

        void Awake()
        {
            _renderers = GetComponentsInChildren<SpriteRenderer>();
            CurrentHp = _maxHealth;
        }

        void Start()
        {
            if (_createHealthBar && GetComponent<CannonHealthBar>() == null)
                gameObject.AddComponent<CannonHealthBar>();
        }

        void Update()
        {
            if (_invulnTimer <= 0f) return;
            _invulnTimer -= Time.deltaTime;
            bool visible = _invulnTimer <= 0f || ((int)(Time.time * _blinkFrequency) % 2 == 0);
            SetVisible(visible);
        }

        public void TakeDamage(float amount)
        {
            if (IsInvulnerable || CurrentHp <= 0f) return;
            if (GameManager.Instance == null || !GameManager.Instance.IsPlaying) return;

            CurrentHp = Mathf.Max(0f, CurrentHp - amount);
            if (CurrentHp <= 0f)
            {
                GameManager.Instance.GameOver();
                return;
            }
            _invulnTimer = _invulnerableTime + ExtraInvulnerableTime;
        }

        public void Heal(float amount)
        {
            CurrentHp = Mathf.Min(MaxHp, CurrentHp + amount);
        }

        void SetVisible(bool visible)
        {
            foreach (var r in _renderers)
                if (r != null) r.enabled = visible;
        }
    }
}
