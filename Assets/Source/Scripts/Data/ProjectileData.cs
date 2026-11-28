using UnityEngine;
using UnityEngine.Serialization;

namespace BallBlastClone
{
    [CreateAssetMenu(menuName = "BallBlast/Projectile", fileName = "Projectile_New")]
    public class ProjectileData : ScriptableObject
    {
        [SerializeField, FormerlySerializedAs("id")] private string _id = "cannonball";
        [SerializeField, FormerlySerializedAs("displayName")] private string _displayName = "Ядро";
        [SerializeField, FormerlySerializedAs("sprite")] private Sprite _sprite;
        [SerializeField, FormerlySerializedAs("color")] private Color _color = Color.white;
        [SerializeField, FormerlySerializedAs("scale")] private float _scale = 0.3f;

        [Header("Характеристики")]
        [SerializeField, FormerlySerializedAs("damageMultiplier")] private float _damageMultiplier = 1f;
        [SerializeField, FormerlySerializedAs("fireRateMultiplier")] private float _fireRateMultiplier = 1f;
        [SerializeField, FormerlySerializedAs("speed")] private float _speed = 14f;
        [SerializeField, FormerlySerializedAs("lifetime")] private float _lifetime = 3f;

        [Header("Поведение")]
        [Tooltip("Сколько ДОПОЛНИТЕЛЬНЫХ шаров снаряд может пробить")]
        [SerializeField, FormerlySerializedAs("pierce")] private int _pierce = 0;
        [SerializeField, FormerlySerializedAs("explosionRadius")] private float _explosionRadius = 0f;
        [Range(0f, 1f)]
        [SerializeField, FormerlySerializedAs("explosionDamageFactor")] private float _explosionDamageFactor = 0.5f;
        [Tooltip("Угол между стволами при мультивыстреле")]
        [SerializeField, FormerlySerializedAs("spreadAngle")] private float _spreadAngle = 6f;
        [SerializeField, FormerlySerializedAs("hitEffectPrefab")] private GameObject _hitEffectPrefab;

        [Header("Магазин")]
        [SerializeField, FormerlySerializedAs("unlockCost")] private int _unlockCost = 0;

        [Header("Модификаторы (расширяемые эффекты)")]
        [SerializeField, FormerlySerializedAs("effects")] private ProjectileEffect[] _effects;

        public string Id => _id;
        public string DisplayName => _displayName;
        public Sprite Sprite => _sprite;
        public Color Color => _color;
        public float Scale => _scale;
        public float DamageMultiplier => _damageMultiplier;
        public float FireRateMultiplier => _fireRateMultiplier;
        public float Speed => _speed;
        public float Lifetime => _lifetime;
        public int Pierce => _pierce;
        public float ExplosionRadius => _explosionRadius;
        public float ExplosionDamageFactor => _explosionDamageFactor;
        public float SpreadAngle => _spreadAngle;
        public GameObject HitEffectPrefab => _hitEffectPrefab;
        public int UnlockCost => _unlockCost;
        public ProjectileEffect[] Effects => _effects;
    }
}
