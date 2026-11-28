using UnityEngine;
using UnityEngine.Serialization;

namespace BallBlastClone
{
    [CreateAssetMenu(menuName = "BallBlast/Effects/Crit")]
    public class CritEffect : ProjectileEffect
    {
        [Range(0f, 1f)]
        [SerializeField, FormerlySerializedAs("chance")] private float _chance = 0.15f;
        [SerializeField, FormerlySerializedAs("multiplier")] private float _multiplier = 3f;

        public override float ModifyDamage(float damage, Boulder target)
            => Random.value < _chance ? damage * _multiplier : damage;
    }
}
