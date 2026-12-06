using System;
using System.Collections.Generic;
using Entity.Player;
using FishNet.Connection;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using GamblersParadise.Abilities;
using GamblersParadise.Characters;
using GamblersParadise.Combat;
using GamblersParadise.Content;
using GamblersParadise.Core;
using GamblersParadise.Events;
using GamblersParadise.Game;
using GamblersParadise.Stats;
using UnityEngine;

namespace GamblersParadise.Player
{
    /// <summary>
    /// Ties a networked player body to a <see cref="CharacterDefinition"/> and owns the player-wide
    /// state: downed/alive, teleporting, and the registry other systems use to find players.
    /// </summary>
    [RequireComponent(typeof(EntityStats), typeof(Health), typeof(AbilityController))]
    public class PlayerCharacter : NetworkBehaviour
    {
        /// <summary>Every spawned player on this peer.</summary>
        public static readonly List<PlayerCharacter> All = new List<PlayerCharacter>();
        /// <summary>The player this client controls (null on a dedicated server).</summary>
        public static PlayerCharacter Local { get; private set; }

        /// <summary>Raised on every peer when a player spawns / despawns.</summary>
        public static event Action<PlayerCharacter> Spawned;
        public static event Action<PlayerCharacter> Despawned;
        /// <summary>Raised on the owning client once <see cref="Local"/> is set.</summary>
        public static event Action<PlayerCharacter> LocalSpawned;

        // Domain reload may be disabled: clear the registry and subscribers from the previous play session.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            All.Clear();
            Local = null;
            Spawned = null;
            Despawned = null;
            LocalSpawned = null;
        }

        [SerializeField] private CharacterDefinition defaultCharacter;
        [SerializeField] private FirstPersonController controller;
        [Tooltip("The camera. Abilities and interaction aim from here.")]
        [SerializeField] private Transform aimOrigin;
        [Tooltip("Layer for the local player's own colliders so its camera ignores them.")]
        [SerializeField] private string ownerLayerName = "PlayerSelf";
        [Tooltip("Body visuals hidden while downed.")]
        [SerializeField] private GameObject[] hideWhenDowned = new GameObject[0];
        [SerializeField] private float sprintMultiplier = 1.4f;

        private readonly SyncVar<string> _characterId = new SyncVar<string>();
        private readonly SyncVar<bool> _downed = new SyncVar<bool>();

        public EntityStats Stats { get; private set; }
        public Health Health { get; private set; }
        public AbilityController Abilities { get; private set; }
        public PlayerProgression Progression { get; private set; }
        public PlayerDeck Deck { get; private set; }
        public PlayerWallet Wallet { get; private set; }
        public PlayerInputReader InputReader { get; private set; }
        public Transform AimOrigin => aimOrigin != null ? aimOrigin : transform;
        public FirstPersonController Controller => controller;

        public CharacterDefinition Character => ContentDatabase.Get<CharacterDefinition>(_characterId.Value) ?? defaultCharacter;
        public bool IsDowned => _downed.Value;
        public string DisplayName => $"Player {OwnerId}";

        /// <summary>Server: players that are spawned and not downed.</summary>
        public static IEnumerable<PlayerCharacter> Alive
        {
            get
            {
                foreach (PlayerCharacter p in All)
                    if (p != null && !p.IsDowned && p.Health.IsAlive) yield return p;
            }
        }

        private void Awake()
        {
            Stats = GetComponent<EntityStats>();
            Health = GetComponent<Health>();
            Abilities = GetComponent<AbilityController>();
            Progression = GetComponent<PlayerProgression>();
            Deck = GetComponent<PlayerDeck>();
            Wallet = GetComponent<PlayerWallet>();
            InputReader = GetComponent<PlayerInputReader>();
            if (controller == null) controller = GetComponent<FirstPersonController>();
            Health.SetTeam(Team.Players);
            Abilities.SetAimOrigin(AimOrigin);
            _downed.OnChange += OnDownedChanged;
        }

        public override void OnStartNetwork()
        {
            base.OnStartNetwork();
            if (!All.Contains(this)) All.Add(this);
            Spawned?.Invoke(this);
        }

        public override void OnStopNetwork()
        {
            base.OnStopNetwork();
            All.Remove(this);
            if (Local == this) Local = null;
            Despawned?.Invoke(this);
        }

        public override void OnStartServer()
        {
            base.OnStartServer();
            CharacterDefinition character = RunManager.Instance != null && RunManager.Instance.DefaultCharacter != null
                ? RunManager.Instance.DefaultCharacter
                : defaultCharacter;
            ApplyCharacter(character);
            Health.Died += OnDied;
        }

        public override void OnStopServer()
        {
            base.OnStopServer();
            Health.Died -= OnDied;
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            Stats.StatChanged += OnStatChanged;
            if (!IsOwner) return;

            Local = this;
            int layer = LayerMask.NameToLayer(ownerLayerName);
            if (layer >= 0) SetLayerRecursively(transform, layer);
            ApplyMoveSpeed(Stats.Get(StatType.MoveSpeed));
            LocalSpawned?.Invoke(this);
        }

        /// <summary>Server: (re)apply a character's stats and abilities and refill health.</summary>
        public void ApplyCharacter(CharacterDefinition character)
        {
            if (!IsServerInitialized || character == null) return;
            _characterId.Value = character.Id;
            Stats.Initialize(character.baseStats);
            Abilities.SetAbilities(character.Abilities);
            Deck?.ReapplyAll();
            Health.ResetToFull();
        }

        /// <summary>Server: bring a downed player back.</summary>
        public void Revive(float healthFraction = 1f)
        {
            if (!IsServerInitialized) return;
            Health.Revive(healthFraction);
            _downed.Value = false;
        }

        /// <summary>Server: wipe run progress (cards, XP, chips) for a fresh run.</summary>
        public void ResetForNewRun(int startingChips)
        {
            if (!IsServerInitialized) return;
            Deck?.ClearAll();
            Progression?.ResetProgress();
            Wallet?.SetChips(startingChips);
            ApplyCharacter(Character);
            Revive();
        }

        /// <summary>Server: move this player. Movement is owner-authoritative, so the owner applies it.</summary>
        public void Teleport(Vector3 position, float yaw)
        {
            if (!IsServerInitialized) return;
            if (IsOwner) ApplyTeleport(position, yaw);
            else TeleportRpc(Owner, position, yaw);
        }

        [TargetRpc]
        private void TeleportRpc(NetworkConnection target, Vector3 position, float yaw) => ApplyTeleport(position, yaw);

        private void ApplyTeleport(Vector3 position, float yaw)
        {
            var rb = GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.position = position;
            }
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        }

        private void OnDied(DamageInfo info)
        {
            _downed.Value = true;
            GameEvents.RaisePlayerDowned(this);
        }

        private void OnDownedChanged(bool previous, bool downed, bool asServer)
        {
            if (asServer && !IsClientInitialized) return;
            foreach (GameObject go in hideWhenDowned)
                if (go != null) go.SetActive(!downed);
            if (IsOwner && controller != null)
                controller.playerCanMove = !downed;
        }

        private void OnStatChanged(StatType stat, float value)
        {
            if (stat == StatType.MoveSpeed && IsOwner) ApplyMoveSpeed(value);
        }

        private void ApplyMoveSpeed(float speed)
        {
            if (controller == null) return;
            controller.walkSpeed = speed;
            controller.sprintSpeed = speed * sprintMultiplier;
        }

        private static void SetLayerRecursively(Transform t, int layer)
        {
            t.gameObject.layer = layer;
            foreach (Transform child in t) SetLayerRecursively(child, layer);
        }
    }
}
