using GamblersParadise.Combat;
using UnityEngine;

namespace GamblersParadise.Abilities
{
    /// <summary>Instant raycast shots. One pellet for a pistol/rifle, several with spread for a shotgun.</summary>
    [CreateAssetMenu(menuName = "Gambler's Paradise/Abilities/Hitscan", fileName = "Ability_Hitscan")]
    public class HitscanAbility : AbilityDefinition
    {
        [Header("Hitscan")]
        [Min(1)] public int pellets = 1;
        [Tooltip("Cone half-angle in degrees.")]
        [Min(0f)] public float spreadDegrees = 0.5f;
        [Min(0.1f)] public float range = 120f;
        public LayerMask hitMask = ~0;

        [Header("Tracer (clients)")]
        public Color tracerColor = new Color(1f, 0.85f, 0.3f, 1f);
        public float tracerWidth = 0.03f;
        public float tracerDuration = 0.06f;
        public GameObject impactEffect;

        public override void Execute(AbilityContext context)
        {
            int count = pellets + Mathf.Max(0, context.ExtraProjectiles);
            for (int i = 0; i < count; i++)
            {
                Vector3 dir = AbilityContext.ApplySpread(context.Direction, spreadDegrees);
                if (!context.Raycast(context.Origin, dir, range, hitMask, out RaycastHit hit)) continue;

                IDamageable target = hit.collider.GetComponentInParent<IDamageable>();
                if (target != null && target.IsAlive)
                    target.ApplyDamage(context.CreateDamage(damageCoefficient, hit.point));
            }
        }

        public override void PlayEffects(Transform caster, Vector3 origin, Vector3 direction)
        {
            base.PlayEffects(caster, origin, direction);
            for (int i = 0; i < pellets; i++)
            {
                Vector3 dir = AbilityContext.ApplySpread(direction, spreadDegrees);
                Vector3 end = origin + dir * range;
                RaycastHit[] hits = Physics.RaycastAll(origin, dir, range, hitMask, QueryTriggerInteraction.Ignore);
                float best = range;
                foreach (RaycastHit h in hits)
                {
                    if (caster != null && h.collider.transform.IsChildOf(caster)) continue;
                    if (h.distance < best) { best = h.distance; end = h.point; }
                }

                // Start the tracer slightly in front of the camera so it is visible in first person.
                Tracers.Draw(origin + dir * 0.4f, end, tracerColor, tracerWidth, tracerDuration);
                if (impactEffect != null && best < range)
                    Destroy(Instantiate(impactEffect, end, Quaternion.LookRotation(-dir)), 2f);
            }
        }
    }
}
