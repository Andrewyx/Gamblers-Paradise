using System.Collections.Generic;
using FishNet.Object;
using GamblersParadise.Combat;
using GamblersParadise.Core;
using GamblersParadise.Stats;
using UnityEngine;

namespace GamblersParadise.Abilities
{
    /// <summary>
    /// One use of an ability on the server. <see cref="IAbilityModifier"/>s can change the tunable
    /// fields before the ability runs. This is how future cards will alter abilities.
    /// </summary>
    public sealed class AbilityContext
    {
        public NetworkObject Caster;
        public EntityStats Stats;
        public Team Team;
        public Vector3 Origin;
        public Vector3 Direction;
        public AbilitySlot Slot;

        /// <summary>Multiplies all damage from this use.</summary>
        public float DamageMultiplier = 1f;
        /// <summary>Extra pellets/projectiles for abilities that fire several.</summary>
        public int ExtraProjectiles;

        public Transform CasterTransform => Caster != null ? Caster.transform : null;

        /// <summary>Builds the hit: Damage stat x coefficient x multiplier, with a crit roll.</summary>
        public DamageInfo CreateDamage(float coefficient, Vector3 point)
        {
            float amount = (Stats != null ? Stats.Get(StatType.Damage) : 10f) * coefficient * DamageMultiplier;
            bool crit = Stats != null && Random.value < Stats.Get(StatType.CritChance);
            if (crit) amount *= 2f;
            return new DamageInfo(amount, Team, Caster, point, crit);
        }

        public bool IsCasterCollider(Collider collider)
        {
            return Caster != null && collider.GetComponentInParent<NetworkObject>() == Caster;
        }

        /// <summary>Closest non-trigger hit along a ray that isn't part of the caster.</summary>
        public bool Raycast(Vector3 origin, Vector3 direction, float range, LayerMask mask, out RaycastHit hit)
        {
            RaycastHit[] hits = Physics.RaycastAll(origin, direction, range, mask, QueryTriggerInteraction.Ignore);
            hit = default;
            float best = float.MaxValue;
            foreach (RaycastHit h in hits)
            {
                if (h.distance >= best || IsCasterCollider(h.collider)) continue;
                best = h.distance;
                hit = h;
            }
            return best < float.MaxValue;
        }

        /// <summary>Damageable targets (one entry per entity) inside a sphere that this caster may hit.</summary>
        public List<IDamageable> OverlapTargets(Vector3 center, float radius, LayerMask mask)
        {
            var result = new List<IDamageable>();
            foreach (Collider c in Physics.OverlapSphere(center, radius, mask, QueryTriggerInteraction.Ignore))
            {
                if (IsCasterCollider(c)) continue;
                IDamageable target = c.GetComponentInParent<IDamageable>();
                if (target == null || !target.IsAlive || result.Contains(target)) continue;
                if (!TeamRules.CanDamage(Team, target.Team)) continue;
                result.Add(target);
            }
            return result;
        }

        public static Vector3 ApplySpread(Vector3 direction, float spreadDegrees)
        {
            if (spreadDegrees <= 0f) return direction;
            Vector2 offset = Random.insideUnitCircle * Mathf.Tan(spreadDegrees * Mathf.Deg2Rad);
            Quaternion look = Quaternion.LookRotation(direction);
            return (look * new Vector3(offset.x, offset.y, 1f)).normalized;
        }
    }

    /// <summary>Hook for anything that changes how an ability behaves (future cards, buffs).</summary>
    public interface IAbilityModifier
    {
        void BeforeExecute(AbilityContext context);
    }
}
