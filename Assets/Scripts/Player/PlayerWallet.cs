using System;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using GamblersParadise.Game;
using UnityEngine;

namespace GamblersParadise.Player
{
    /// <summary>The player's chips (currency). Server-authoritative.</summary>
    public class PlayerWallet : NetworkBehaviour
    {
        [Tooltip("Used when there is no RunManager (e.g. test scenes); otherwise the run decides.")]
        [SerializeField] private int startingChips;

        private readonly SyncVar<int> _chips = new SyncVar<int>();

        /// <summary>Server and clients: new chip total.</summary>
        public event Action<int> ChipsChanged;

        public int Chips => _chips.Value;

        private void Awake() => _chips.OnChange += (_, next, _) => ChipsChanged?.Invoke(next);

        public override void OnStartServer()
        {
            base.OnStartServer();
            _chips.Value = RunManager.Instance != null ? RunManager.Instance.StartingChips : startingChips;
        }

        public void AddChips(int amount)
        {
            if (!IsServerInitialized || amount <= 0) return;
            _chips.Value += amount;
        }

        public bool TrySpend(int amount)
        {
            if (!IsServerInitialized || amount < 0 || _chips.Value < amount) return false;
            _chips.Value -= amount;
            return true;
        }

        public void SetChips(int amount)
        {
            if (IsServerInitialized) _chips.Value = Mathf.Max(0, amount);
        }
    }
}
