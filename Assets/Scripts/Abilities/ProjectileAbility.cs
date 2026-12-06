using UnityEngine;

namespace GamblersParadise.Abilities
{
    /// <summary>Spawns a networked projectile (grenades, thrown cards, bullets you can see).</summary>
    [CreateAssetMenu(menuName = "Gambler's Paradise/Abilities/Projectile", fileName = "Ability_Projectile")]
    public class ProjectileAbility : AbilityDefinition
    {
        [Header("Projectile")]
        public NetworkProjectile projectilePrefab;
        [Min(1)] public int count = 1;
        [Min(0f)] public float spreadDegrees;
        [Min(0.1f)] public float speed = 25f;
        [Tooltip("Downward acceleration in m/s². 0 = flies straight.")]
        [Min(0f)] public float gravity;
        [Min(0.1f)] public float lifetime = 3f;
        [Tooltip("0 = damages only what it hits. Above 0 = explodes and damages everything in range.")]
        [Min(0f)] public float explosionRadius;
        [Tooltip("Spawn this far in front of the origin so it doesn't hit the caster.")]
        [Min(0f)] public float spawnOffset = 0.6f;

        public override void Execute(AbilityContext context)
        {
            if (projectilePrefab == null)
            {
                Debug.LogError($"{name}: no projectile prefab assigned.", this);
                return;
            }

            int total = count + Mathf.Max(0, context.ExtraProjectiles);
            for (int i = 0; i < total; i++)
            {
                Vector3 dir = AbilityContext.ApplySpread(context.Direction, spreadDegrees);
                Vector3 position = context.Origin + dir * spawnOffset;
                NetworkProjectile projectile = Instantiate(projectilePrefab, position, Quaternion.LookRotation(dir));
                projectile.Configure(context.Caster, context.Team, context.CreateDamage(damageCoefficient, position),
                    dir * speed, gravity, lifetime, explosionRadius);
                context.Caster.ServerManager.Spawn(projectile.gameObject);
            }
        }
    }
}
