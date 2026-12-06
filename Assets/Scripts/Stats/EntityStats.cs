using System;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using GamblersParadise.Core;
using UnityEngine;

namespace GamblersParadise.Stats
{
    /// <summary>
    /// Networked stats for any entity. The server owns the <see cref="StatBlock"/> (base values and
    /// modifiers); clients receive the final values only.
    /// </summary>
    public class EntityStats : NetworkBehaviour
    {
        [Tooltip("Optional sheet applied when the server starts this object, unless something calls Initialize first.")]
        [SerializeField] private StatSheet defaultSheet;

        private readonly SyncDictionary<StatType, float> _final = new SyncDictionary<StatType, float>();
        private readonly StatBlock _block = new StatBlock();
        private bool _initialized;

        /// <summary>Raised on the server and on clients with the stat's new final value.</summary>
        public event Action<StatType, float> StatChanged;

        /// <summary>Server-only access to the underlying block.</summary>
        public StatBlock Block => _block;

        private void Awake()
        {
            _block.Changed += OnBlockChanged;
            _final.OnChange += OnFinalChanged;
        }

        public override void OnStartServer()
        {
            base.OnStartServer();
            if (!_initialized && defaultSheet != null) Initialize(defaultSheet);
            PushAll();
        }

        /// <summary>Server: replace base values with <paramref name="sheet"/> and drop all modifiers.</summary>
        public void Initialize(StatSheet sheet)
        {
            _initialized = true;
            _block.Reset();
            if (sheet != null) sheet.ApplyTo(_block);
            PushAll();
        }

        public float Get(StatType stat)
        {
            if (IsServerInitialized || !IsClientInitialized) return _block.Get(stat);
            return _final.TryGetValue(stat, out float v) ? v : StatDefaults.Get(stat);
        }

        public void AddModifier(StatModifier modifier)
        {
            if (!ServerGuard()) return;
            _block.AddModifier(modifier);
        }

        public void RemoveModifiersFromSource(object source)
        {
            if (!ServerGuard()) return;
            _block.RemoveAllFromSource(source);
        }

        private bool ServerGuard()
        {
            if (IsServerInitialized || !IsClientInitialized) return true;
            Debug.LogWarning($"{name}: stats can only be changed on the server.", this);
            return false;
        }

        private void OnBlockChanged(StatType stat)
        {
            float value = _block.Get(stat);
            if (IsServerInitialized) _final[stat] = value;
            StatChanged?.Invoke(stat, value);
        }

        private void PushAll()
        {
            if (!IsServerInitialized) return;
            foreach (StatType stat in StatBlock.AllStats)
                _final[stat] = _block.Get(stat);
        }

        private void OnFinalChanged(SyncDictionaryOperation op, StatType key, float value, bool asServer)
        {
            // The server already raised StatChanged from the block; clients raise it from sync.
            if (asServer || IsServerInitialized) return;
            if (op == SyncDictionaryOperation.Add || op == SyncDictionaryOperation.Set)
                StatChanged?.Invoke(key, value);
        }
    }
}
