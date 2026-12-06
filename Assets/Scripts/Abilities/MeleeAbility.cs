using GamblersParadise.Combat;
using UnityEngine;

namespace GamblersParadise.Abilities
{
    /// <summary>A swing or slam that hits everything in a sphere in front of the caster.</summary>
    [CreateAssetMenu(menuName = "Gambler's Paradise/Abilities/Melee", fileName = "Ability_Melee")]
    public class MeleeAbility : AbilityDefinition
    {
        [Header("Melee")]
        [Tooltip("How far in front of the origin the hit sphere is centred.")]
        [Min(0f)] public float reach = 1.5f;
        [Min(0.1f)] public float radius = 1.2f;
        public LayerMask hitMask = ~0;
        [Tooltip("Ignore the vertical part of the aim so swings stay level.")]
        public bool flattenAim = true;

        public override void Execute(AbilityContext context)
        {
            Vector3 dir = context.Direction;
            if (flattenAim)
            {
                dir.y = 0f;
                if (dir.sqrMagnitude < 0.0001f) dir = context.CasterTransform != null ? context.CasterTransform.forward : Vector3.forward;
                dir.Normalize();
            }

            Vector3 center = context.Origin + dir * reach;
            foreach (IDamageable target in context.OverlapTargets(center, radius, hitMask))
                target.ApplyDamage(context.CreateDamage(damageCoefficient, center));
        }
    }
}
