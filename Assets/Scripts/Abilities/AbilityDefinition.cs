using GamblersParadise.Content;
using GamblersParadise.Core;
using GamblersParadise.Stats;
using UnityEngine;

namespace GamblersParadise.Abilities
{
    /// <summary>Which button an ability is bound to. Add Utility/Ultimate here later.</summary>
    public enum AbilitySlot
    {
        Primary = 0,
        Special = 1,
    }

    public enum CooldownScaling
    {
        /// <summary>Cooldown is divided by Attack Speed (typical for primaries).</summary>
        AttackSpeed,
        /// <summary>Cooldown is reduced by Cooldown Reduction (typical for specials).</summary>
        CooldownReduction,
        None,
    }

    /// <summary>
    /// Data and server logic for one ability. Assets hold no runtime state, so one asset can be
    /// shared by every player or enemy that uses it. New ability types subclass this and
    /// implement <see cref="Execute"/>.
    /// </summary>
    public abstract class AbilityDefinition : GameDefinition
    {
        [Header("Timing")]
        [Min(0f)] public float cooldown = 0.25f;
        public CooldownScaling cooldownScaling = CooldownScaling.AttackSpeed;
        [Tooltip("Keep firing while the button is held.")]
        public bool automatic = true;

        [Header("Damage")]
        [Tooltip("Damage dealt = owner's Damage stat x this.")]
        [Min(0f)] public float damageCoefficient = 1f;

        [Header("Feedback (clients)")]
        public AudioClip sound;
        [Range(0f, 1f)] public float soundVolume = 0.6f;
        [Tooltip("Optional non-networked effect spawned at the origin when the ability is used.")]
        public GameObject castEffect;

        public float EffectiveCooldown(EntityStats stats)
        {
            if (stats == null) return cooldown;
            switch (cooldownScaling)
            {
                case CooldownScaling.AttackSpeed:
                    return cooldown / Mathf.Max(0.1f, stats.Get(StatType.AttackSpeed));
                case CooldownScaling.CooldownReduction:
                    return cooldown * (1f - stats.Get(StatType.CooldownReduction));
                default:
                    return cooldown;
            }
        }

        /// <summary>Server: perform the ability (raycasts, spawns, damage).</summary>
        public abstract void Execute(AbilityContext context);

        /// <summary>Clients: cosmetic feedback. Override to add tracers, swings, etc.</summary>
        public virtual void PlayEffects(Transform caster, Vector3 origin, Vector3 direction)
        {
            if (sound != null) AudioSource.PlayClipAtPoint(sound, origin, soundVolume);
            if (castEffect != null)
            {
                GameObject fx = Instantiate(castEffect, origin, Quaternion.LookRotation(direction));
                Destroy(fx, 3f);
            }
        }
    }
}
