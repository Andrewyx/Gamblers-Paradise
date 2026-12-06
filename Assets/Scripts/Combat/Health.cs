using System;
using System.Collections.Generic;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using GamblersParadise.Core;
using GamblersParadise.Stats;
using UnityEngine;

namespace GamblersParadise.Combat
{
    /// <summary>
    /// Server-authoritative hit points. Max health comes from <see cref="EntityStats"/>, damage is
    /// reduced by Armor, and <see cref="IDamageFilter"/>s can block hits. Death is reported through
    /// <see cref="Died"/>; other components decide what dying means (drop loot, go down, etc.).
    /// </summary>
    [RequireComponent(typeof(EntityStats))]
    public class Health : NetworkBehaviour, IDamageable
    {
        [SerializeField] private Team team = Team.Enemies;

        private readonly SyncVar<float> _current = new SyncVar<float>();
        private readonly SyncVar<float> _max = new SyncVar<float>(1f);
        private readonly SyncVar<bool> _dead = new SyncVar<bool>();

        private readonly List<IDamageFilter> _filters = new List<IDamageFilter>();
        private EntityStats _stats;

        /// <summary>Server: raised after damage is applied.</summary>
        public event Action<DamageInfo> Damaged;
        /// <summary>Server: raised once when health reaches zero.</summary>
        public event Action<DamageInfo> Died;
        /// <summary>Server and clients: (current, max) whenever either changes.</summary>
        public event Action<float, float> HealthChanged;
        /// <summary>Clients: a hit landed (amount, point, crit). For hit markers and effects.</summary>
        public event Action<float, Vector3, bool> HitFeedback;

        public Team Team => team;
        public bool IsAlive => !_dead.Value;
        public float Current => _current.Value;
        public float Max => _max.Value;
        public float Fraction => _max.Value > 0f ? _current.Value / _max.Value : 0f;

        private void Awake()
        {
            _stats = GetComponent<EntityStats>();
            _current.OnChange += (_, _, _) => HealthChanged?.Invoke(_current.Value, _max.Value);
            _max.OnChange += (_, _, _) => HealthChanged?.Invoke(_current.Value, _max.Value);
        }

        public override void OnStartServer()
        {
            base.OnStartServer();
            _stats.StatChanged += OnStatChanged;
            ResetToFull();
        }

        public override void OnStopServer()
        {
            base.OnStopServer();
            _stats.StatChanged -= OnStatChanged;
        }

        public void SetTeam(Team newTeam) => team = newTeam;

        public void AddFilter(IDamageFilter filter)
        {
            if (!_filters.Contains(filter)) _filters.Add(filter);
        }

        public void RemoveFilter(IDamageFilter filter) => _filters.Remove(filter);

        /// <summary>Server: refill health to the current max and clear the dead flag.</summary>
        public void ResetToFull()
        {
            if (!IsServerInitialized) return;
            _max.Value = _stats.Get(StatType.MaxHealth);
            _current.Value = _max.Value;
            _dead.Value = false;
        }

        public void ApplyDamage(DamageInfo info)
        {
            if (!IsServerInitialized || _dead.Value) return;
            if (!TeamRules.CanDamage(info.AttackerTeam, team)) return;

            foreach (IDamageFilter filter in _filters.ToArray())
            {
                if (filter.Filter(ref info)) continue;
                BlockedRpc(info.Point);
                return;
            }

            float armor = _stats.Get(StatType.Armor);
            float multiplier = armor >= 0f ? 100f / (100f + armor) : 2f - 100f / (100f - armor);
            info.Amount = Mathf.Max(0f, info.Amount * multiplier);

            _current.Value = Mathf.Max(0f, _current.Value - info.Amount);
            Damaged?.Invoke(info);
            HitRpc(info.Amount, info.Point, info.IsCrit);

            if (_current.Value <= 0f)
            {
                _dead.Value = true;
                Died?.Invoke(info);
            }
        }

        /// <summary>Server: restore hit points (capped at max). Does nothing while dead.</summary>
        public void Heal(float amount)
        {
            if (!IsServerInitialized || _dead.Value || amount <= 0f) return;
            _current.Value = Mathf.Min(_max.Value, _current.Value + amount);
        }

        /// <summary>Server: bring a dead entity back at a fraction of max health.</summary>
        public void Revive(float fraction = 1f)
        {
            if (!IsServerInitialized) return;
            _max.Value = _stats.Get(StatType.MaxHealth);
            _current.Value = Mathf.Max(1f, _max.Value * Mathf.Clamp01(fraction));
            _dead.Value = false;
        }

        private void OnStatChanged(StatType stat, float value)
        {
            if (stat != StatType.MaxHealth || !IsServerInitialized) return;
            float gained = value - _max.Value;
            _max.Value = value;
            // Gaining max health also heals by that amount; losing it only caps current.
            _current.Value = _dead.Value ? 0f : Mathf.Clamp(_current.Value + Mathf.Max(0f, gained), 0f, value);
        }

        [ObserversRpc]
        private void HitRpc(float amount, Vector3 point, bool crit) => HitFeedback?.Invoke(amount, point, crit);

        [ObserversRpc]
        private void BlockedRpc(Vector3 point) => HitFeedback?.Invoke(0f, point, false);
    }
}
