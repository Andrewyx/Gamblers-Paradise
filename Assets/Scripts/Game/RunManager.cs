using System.Collections;
using System.Collections.Generic;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using GamblersParadise.Cards;
using GamblersParadise.Characters;
using GamblersParadise.Events;
using GamblersParadise.Player;
using GamblersParadise.UI;
using UnityEngine;

namespace GamblersParadise.Game
{
    /// <summary>
    /// One run through the casino: which floor you're on, the run timer, difficulty, moving to the
    /// next floor, and restarting when everyone goes down. Lives in the gameplay scene.
    /// </summary>
    public class RunManager : NetworkBehaviour
    {
        public static RunManager Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        [SerializeField] private FloorManager floorManager;
        [Tooltip("Floors in order. After the last one, the last floor repeats with rising difficulty.")]
        [SerializeField] private List<FloorDefinition> floors = new List<FloorDefinition>();
        [SerializeField] private CharacterDefinition defaultCharacter;

        [Header("Difficulty")]
        [SerializeField] private float difficultyPerFloor = 0.5f;
        [SerializeField] private float difficultyPerMinute = 0.1f;

        [Header("Run")]
        [SerializeField] private int startingChips = 15;
        [SerializeField] private float restartDelay = 5f;

        private readonly SyncVar<int> _floorNumber = new SyncVar<int>();
        private readonly SyncVar<float> _runSeconds = new SyncVar<float>();
        private readonly SyncVar<bool> _runOver = new SyncVar<bool>();

        private float _localSeconds;
        private float _syncTimer;

        public int FloorNumber => _floorNumber.Value;
        public float RunSeconds => _runSeconds.Value;
        public bool RunOver => _runOver.Value;
        public float Difficulty => 1f + _floorNumber.Value * difficultyPerFloor + _runSeconds.Value / 60f * difficultyPerMinute;
        public CharacterDefinition DefaultCharacter => defaultCharacter;
        public int StartingChips => startingChips;
        public FloorDefinition CurrentFloor => GetFloorDefinition(FloorIndexFor(_floorNumber.Value));
        public CardPool CurrentCardPool => CurrentFloor != null ? CurrentFloor.cardPool : null;

        private void Awake()
        {
            Instance = this;
            if (floorManager == null) floorManager = FindFirstObjectByType<FloorManager>();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public FloorDefinition GetFloorDefinition(int index)
        {
            if (floors.Count == 0) return null;
            return floors[Mathf.Clamp(index, 0, floors.Count - 1)];
        }

        private int FloorIndexFor(int floorNumber) => Mathf.Min(floorNumber, floors.Count - 1);

        public override void OnStartServer()
        {
            base.OnStartServer();
            GameEvents.PlayerDowned += OnPlayerDowned;
            StartRun();
        }

        public override void OnStopServer()
        {
            base.OnStopServer();
            GameEvents.PlayerDowned -= OnPlayerDowned;
        }

        /// <summary>Server: start over from floor 1 with fresh players.</summary>
        public void StartRun()
        {
            if (!IsServerInitialized) return;
            _floorNumber.Value = 0;
            _runSeconds.Value = 0f;
            _localSeconds = 0f;
            _runOver.Value = false;
            foreach (PlayerCharacter player in PlayerCharacter.All) player.ResetForNewRun(startingChips);
            BuildCurrentFloor();
        }

        /// <summary>Server: go down to the next floor, reviving anyone who was down.</summary>
        public void AdvanceFloor()
        {
            if (!IsServerInitialized || _runOver.Value) return;
            _floorNumber.Value++;
            foreach (PlayerCharacter player in PlayerCharacter.All)
                if (player.IsDowned) player.Revive(0.5f);
            BuildCurrentFloor();
        }

        private void BuildCurrentFloor()
        {
            if (floorManager == null) return;
            floorManager.BuildFloor(FloorIndexFor(_floorNumber.Value), Random.Range(int.MinValue, int.MaxValue));
        }

        private void Update()
        {
            if (!IsServerInitialized || _runOver.Value) return;
            _localSeconds += Time.deltaTime;
            _syncTimer -= Time.deltaTime;
            if (_syncTimer > 0f) return;
            _syncTimer = 1f;
            _runSeconds.Value = _localSeconds;
        }

        private void OnPlayerDowned(PlayerCharacter player)
        {
            if (PlayerCharacter.Alive.GetEnumerator().MoveNext() || _runOver.Value) return; // Someone is still standing.
            _runOver.Value = true;
            AnnounceRpc($"The house always wins. Restarting in {restartDelay:0} seconds...");
            StartCoroutine(RestartAfterDelay());
        }

        private IEnumerator RestartAfterDelay()
        {
            yield return new WaitForSeconds(restartDelay);
            StartRun();
        }

        [ObserversRpc]
        private void AnnounceRpc(string message) => Toasts.Show(message, restartDelay);
    }
}
