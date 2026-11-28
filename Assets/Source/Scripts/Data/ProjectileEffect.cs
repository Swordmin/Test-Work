using UnityEngine;

namespace BallBlastClone
{
    public abstract class ProjectileEffect : ScriptableObject
    {
        public virtual float ModifyDamage(float damage, Boulder target) => damage;

        public virtual void OnHit(Projectile projectile, Boulder target) { }
    }
}
