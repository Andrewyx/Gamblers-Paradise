using FishNet.Object;
using GamblersParadise.Player;
using UnityEngine;

namespace GamblersParadise.Loot
{
    /// <summary>Cash, XP or health lying on the floor. Collected by walking near it (server-checked).</summary>
    public class Pickup : NetworkBehaviour
    {
        [SerializeField] private LootRewardType type = LootRewardType.Chips;
        [SerializeField] private float amount = 5f;
        [SerializeField] private float collectRadius = 1.6f;
        [SerializeField] private float lifetime = 60f;
        [SerializeField] private Transform visual;
        [SerializeField] private float spinSpeed = 90f;
        [SerializeField] private AudioClip collectSound;

        private float _checkTimer;
        private float _age;

        /// <summary>Server: set before spawning.</summary>
        public void Configure(LootRewardType rewardType, float rewardAmount)
        {
            type = rewardType;
            amount = rewardAmount;
        }

        private void Update()
        {
            if (visual != null) visual.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
            if (!IsServerInitialized) return;

            _age += Time.deltaTime;
            if (_age > lifetime)
            {
                Despawn(gameObject);
                return;
            }

            _checkTimer -= Time.deltaTime;
            if (_checkTimer > 0f) return;
            _checkTimer = 0.1f;

            foreach (PlayerCharacter player in PlayerCharacter.Alive)
            {
                if ((player.transform.position - transform.position).sqrMagnitude > collectRadius * collectRadius) continue;
                var entry = new LootEntry { type = type, amount = amount };
                LootRewards.Grant(entry, player, 1f, "Pickup");
                CollectedRpc();
                Despawn(gameObject);
                return;
            }
        }

        [ObserversRpc]
        private void CollectedRpc()
        {
            if (collectSound != null) AudioSource.PlayClipAtPoint(collectSound, transform.position, 0.6f);
        }
    }
}
