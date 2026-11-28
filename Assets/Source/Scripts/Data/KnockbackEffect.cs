using UnityEngine;
using UnityEngine.Serialization;

namespace BallBlastClone
{
    [CreateAssetMenu(menuName = "BallBlast/Effects/Knockback")]
    public class KnockbackEffect : ProjectileEffect
    {
        [SerializeField, FormerlySerializedAs("force")] private float _force = 2f;

        public override void OnHit(Projectile projectile, Boulder target)
        {
            if (target != null && target.Body != null)
                target.Body.AddForce(projectile.Direction * _force, ForceMode2D.Impulse);
        }
    }
}
