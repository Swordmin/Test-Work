using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace BallBlastClone
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class Projectile : MonoBehaviour
    {
        [SerializeField, FormerlySerializedAs("spriteRenderer")] private SpriteRenderer _spriteRenderer;

        private Rigidbody2D _body;
        private ProjectileData _data;
        private float _damage;
        private int _pierceLeft;
        private readonly HashSet<Boulder> _alreadyHit = new HashSet<Boulder>();

        public ProjectileData Data => _data;
        public float Damage => _damage;
        public Vector2 Direction => transform.up;

        void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _body.bodyType = RigidbodyType2D.Kinematic;
            _body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            foreach (var c in GetComponents<Collider2D>()) c.isTrigger = true;
            if (!_spriteRenderer) _spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        public void Init(ProjectileData projectileData, float dmg, float sizeMultiplier = 1f)
        {
            _data = projectileData;
            _damage = dmg;
            _pierceLeft = _data.Pierce;
            transform.localScale = Vector3.one * _data.Scale * Mathf.Max(0.1f, sizeMultiplier);
            if (_spriteRenderer)
            {
                if (_data.Sprite) _spriteRenderer.sprite = _data.Sprite;
                _spriteRenderer.color = _data.Color;
            }
            Destroy(gameObject, _data.Lifetime);
        }

        void FixedUpdate()
        {
            if (_data == null) return;
            _body.MovePosition(_body.position + (Vector2)transform.up * _data.Speed * Time.fixedDeltaTime);
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (_data == null) return;
            if (!other.TryGetComponent(out Boulder boulder)) return;
            if (!_alreadyHit.Add(boulder)) return;

            float dmg = _damage;
            if (_data.Effects != null)
                foreach (var e in _data.Effects)
                    if (e != null) dmg = e.ModifyDamage(dmg, boulder);

            boulder.TakeDamage(dmg);

            if (_data.Effects != null)
                foreach (var e in _data.Effects)
                    if (e != null) e.OnHit(this, boulder);

            if (_data.HitEffectPrefab)
                Destroy(Instantiate(_data.HitEffectPrefab, transform.position, Quaternion.identity), 1.5f);

            if (_data.ExplosionRadius > 0f) Explode(boulder);

            if (_pierceLeft-- <= 0) Destroy(gameObject);
        }

        void Explode(Boulder directHit)
        {
            var hits = Physics2D.OverlapCircleAll(transform.position, _data.ExplosionRadius);
            foreach (var h in hits)
            {
                if (h.TryGetComponent(out Boulder b) && b != directHit)
                    b.TakeDamage(_damage * _data.ExplosionDamageFactor);
            }
        }
    }
}
