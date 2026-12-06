using System;
using System.Collections;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using GamblersParadise.Core;
using GamblersParadise.Game;
using GamblersParadise.Player;
using GamblersParadise.UI;
using UnityEngine;

namespace GamblersParadise.Loot
{
    /// <summary>
    /// A paid or free container that rolls a <see cref="LootTable"/>. One-shot (safes, room-clear
    /// rewards) or reusable with a rising price (slot machines).
    /// </summary>
    public class LootChest : NetworkBehaviour, IInteractable
    {
        [SerializeField] private string displayName = "Safe";
        [SerializeField] private string verb = "Open";
        [SerializeField] private LootTable lootTable;
        [Tooltip("Price before difficulty scaling. 0 = free.")]
        [SerializeField] private int baseCost;
        [Tooltip("Can be used again after paying out (slot machines).")]
        [SerializeField] private bool reusable;
        [Tooltip("Reusable only: price grows by this fraction each use.")]
        [SerializeField] private float costGrowthPerUse = 0.5f;
        [Tooltip("Reusable only: stops after this many uses (0 = never).")]
        [SerializeField] private int maxUses;

        [Header("Feedback")]
        [SerializeField] private Transform lid;
        [SerializeField] private Vector3 lidOpenEuler = new Vector3(0f, -110f, 0f);
        [SerializeField] private GameObject winEffect;
        [SerializeField] private AudioClip winSound;
        [SerializeField] private AudioClip loseSound;

        private readonly SyncVar<int> _cost = new SyncVar<int>();
        private readonly SyncVar<bool> _spent = new SyncVar<bool>();
        private readonly SyncVar<int> _uses = new SyncVar<int>();

        private readonly System.Random _rng = GamblersParadise.Core.SeedSource.Create();
        private bool _costOverridden;

        public int Cost => _cost.Value;
        public bool Spent => _spent.Value;

        public override void OnStartServer()
        {
            base.OnStartServer();
            if (!_costOverridden)
            {
                float difficulty = RunManager.Instance != null ? RunManager.Instance.Difficulty : 1f;
                _cost.Value = Mathf.RoundToInt(baseCost * difficulty);
            }
        }

        /// <summary>Server: fix the price (call before or after spawning).</summary>
        public void SetCost(int cost)
        {
            _costOverridden = true;
            _cost.Value = Mathf.Max(0, cost);
        }

        public string GetPrompt(PlayerCharacter player)
        {
            if (_spent.Value) return null;
            string price = _cost.Value > 0 ? $" ({_cost.Value} chips)" : "";
            string afford = player != null && player.Wallet != null && player.Wallet.Chips < _cost.Value ? "  - not enough chips" : "";
            return $"{verb} {displayName}{price}{afford}";
        }

        public bool CanInteract(PlayerCharacter player)
        {
            return !_spent.Value && player != null && player.Wallet != null && player.Wallet.Chips >= _cost.Value;
        }

        public void Interact(PlayerCharacter player)
        {
            if (!IsServerInitialized || !CanInteract(player) || !player.Wallet.TrySpend(_cost.Value)) return;

            float luck = player.Stats.Get(StatType.Luck);
            float scale = RunManager.Instance != null ? RunManager.Instance.Difficulty : 1f;
            LootEntry entry = lootTable != null ? lootTable.Roll(luck, _rng) : null;
            string result = LootRewards.Grant(entry, player, scale, displayName);
            bool won = entry != null && entry.type != LootRewardType.Nothing;

            _uses.Value++;
            if (reusable && (maxUses <= 0 || _uses.Value < maxUses))
                _cost.Value = Mathf.CeilToInt(Mathf.Max(1, _cost.Value) * (1f + costGrowthPerUse));
            else
                _spent.Value = true;

            ResultRpc(player.OwnerId, result, won, _spent.Value);
        }

        [ObserversRpc]
        private void ResultRpc(int playerClientId, string result, bool won, bool spent)
        {
            if (spent && lid != null) StartCoroutine(OpenLid());
            if (won && winEffect != null) Destroy(Instantiate(winEffect, transform.position + Vector3.up, Quaternion.identity), 4f);
            AudioClip clip = won ? winSound : loseSound;
            if (clip != null) AudioSource.PlayClipAtPoint(clip, transform.position, 0.8f);
            if (PlayerCharacter.Local != null && PlayerCharacter.Local.OwnerId == playerClientId)
                Toasts.Show($"{displayName}: {result}");
        }

        private IEnumerator OpenLid()
        {
            Quaternion from = lid.localRotation;
            Quaternion to = from * Quaternion.Euler(lidOpenEuler);
            for (float t = 0f; t < 1f; t += Time.deltaTime * 3f)
            {
                lid.localRotation = Quaternion.Slerp(from, to, t);
                yield return null;
            }
            lid.localRotation = to;
        }
    }
}
