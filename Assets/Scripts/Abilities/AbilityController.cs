using System;
using System.Collections.Generic;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using GamblersParadise.Combat;
using GamblersParadise.Content;
using GamblersParadise.Stats;
using UnityEngine;

namespace GamblersParadise.Abilities
{
    /// <summary>
    /// Runs an entity's abilities. Players ask the server with <see cref="RequestUse"/>; enemy AI
    /// calls <see cref="TryUse"/> directly on the server. Cooldowns are enforced on the server.
    /// </summary>
    [RequireComponent(typeof(EntityStats), typeof(Health))]
    public class AbilityController : NetworkBehaviour
    {
        private const float CooldownTolerance = 0.06f;

        [Tooltip("Where abilities fire from. Players: the camera. Enemies: the eyes/hand.")]
        [SerializeField] private Transform aimOrigin;
        [Tooltip("The server rejects aim origins farther than this from the entity (anti-cheat).")]
        [SerializeField] private float maxOriginOffset = 4f;

        private readonly SyncList<string> _abilityIds = new SyncList<string>();

        private AbilityDefinition[] _definitions = new AbilityDefinition[0];
        private float[] _serverCooldowns = new float[0];
        private float[] _localReadyTime = new float[0];
        private float[] _localDuration = new float[0];
        private readonly List<IAbilityModifier> _modifiers = new List<IAbilityModifier>();

        private EntityStats _stats;
        private Health _health;

        /// <summary>Clients: an ability was used (for HUD, animation).</summary>
        public event Action<AbilitySlot> AbilityUsed;

        public Transform AimOrigin => aimOrigin != null ? aimOrigin : transform;

        private void Awake()
        {
            _stats = GetComponent<EntityStats>();
            _health = GetComponent<Health>();
            _abilityIds.OnChange += (_, _, _, _, _) => RebuildDefinitions();
        }

        public void SetAimOrigin(Transform origin) => aimOrigin = origin;

        /// <summary>Server: set the abilities, in slot order (Primary, Special, ...). Null entries leave a slot empty.</summary>
        public void SetAbilities(params AbilityDefinition[] abilities)
        {
            if (!IsServerInitialized) return;
            _abilityIds.Clear();
            foreach (AbilityDefinition a in abilities) _abilityIds.Add(a != null ? a.Id : string.Empty);
            RebuildDefinitions();
        }

        public void AddModifier(IAbilityModifier modifier) => _modifiers.Add(modifier);
        public void RemoveModifier(IAbilityModifier modifier) => _modifiers.Remove(modifier);

        public AbilityDefinition Get(AbilitySlot slot)
        {
            int i = (int)slot;
            return i < _definitions.Length ? _definitions[i] : null;
        }

        /// <summary>Seconds until the slot is ready (server: authoritative; owner: predicted).</summary>
        public float CooldownRemaining(AbilitySlot slot)
        {
            int i = (int)slot;
            if (IsServerInitialized && i < _serverCooldowns.Length) return Mathf.Max(0f, _serverCooldowns[i]);
            if (i < _localReadyTime.Length) return Mathf.Max(0f, _localReadyTime[i] - Time.time);
            return 0f;
        }

        /// <summary>Length of the slot's most recent cooldown, for HUD fill.</summary>
        public float LastCooldownDuration(AbilitySlot slot)
        {
            int i = (int)slot;
            return i < _localDuration.Length ? _localDuration[i] : 0f;
        }

        /// <summary>Owner: aim from <see cref="AimOrigin"/> and ask the server to use the ability.</summary>
        public void RequestUse(AbilitySlot slot)
        {
            if (!IsOwner || _health == null || !_health.IsAlive) return;
            int i = (int)slot;
            AbilityDefinition def = Get(slot);
            if (def == null || CooldownRemaining(slot) > 0f) return;

            // Predict the cooldown locally so held buttons don't flood the server.
            _localReadyTime[i] = Time.time + def.EffectiveCooldown(_stats);
            UseServerRpc(slot, AimOrigin.position, AimOrigin.forward);
        }

        [ServerRpc]
        private void UseServerRpc(AbilitySlot slot, Vector3 origin, Vector3 direction) => TryUse(slot, origin, direction);

        /// <summary>Server: use the ability if it is off cooldown. Returns true if it fired.</summary>
        public bool TryUse(AbilitySlot slot, Vector3 origin, Vector3 direction)
        {
            if (!IsServerInitialized || _health == null || !_health.IsAlive) return false;
            int i = (int)slot;
            AbilityDefinition def = Get(slot);
            if (def == null || _serverCooldowns[i] > CooldownTolerance) return false;

            float maxOffset = maxOriginOffset * Mathf.Max(1f, transform.lossyScale.y);
            if ((origin - transform.position).sqrMagnitude > maxOffset * maxOffset) origin = AimOrigin.position;
            direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : AimOrigin.forward;

            var context = new AbilityContext
            {
                Caster = NetworkObject,
                Stats = _stats,
                Team = _health.Team,
                Origin = origin,
                Direction = direction,
                Slot = slot,
            };
            foreach (IAbilityModifier m in _modifiers) m.BeforeExecute(context);
            def.Execute(context);

            float cooldown = def.EffectiveCooldown(_stats);
            _serverCooldowns[i] = cooldown;
            UsedRpc(slot, origin, direction, cooldown);
            return true;
        }

        [ObserversRpc]
        private void UsedRpc(AbilitySlot slot, Vector3 origin, Vector3 direction, float cooldown)
        {
            int i = (int)slot;
            if (i < _localReadyTime.Length)
            {
                _localReadyTime[i] = Time.time + cooldown;
                _localDuration[i] = cooldown;
            }
            Get(slot)?.PlayEffects(transform, origin, direction);
            AbilityUsed?.Invoke(slot);
        }

        private void Update()
        {
            if (!IsServerInitialized) return;
            for (int i = 0; i < _serverCooldowns.Length; i++)
                if (_serverCooldowns[i] > 0f) _serverCooldowns[i] -= Time.deltaTime;
        }

        private void RebuildDefinitions()
        {
            int count = _abilityIds.Count;
            var defs = new AbilityDefinition[count];
            for (int i = 0; i < count; i++)
                defs[i] = string.IsNullOrEmpty(_abilityIds[i]) ? null : ContentDatabase.Get<AbilityDefinition>(_abilityIds[i]);
            _definitions = defs;
            Array.Resize(ref _serverCooldowns, count);
            Array.Resize(ref _localReadyTime, count);
            Array.Resize(ref _localDuration, count);
        }
    }
}
