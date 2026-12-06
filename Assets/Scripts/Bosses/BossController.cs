using System;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using GamblersParadise.Combat;
using GamblersParadise.Enemies;
using GamblersParadise.Events;
using GamblersParadise.Game;
using GamblersParadise.Rooms;
using GamblersParadise.UI;
using UnityEngine;

namespace GamblersParadise.Bosses
{
    /// <summary>
    /// Tracks the boss's phase from its health and runs the <see cref="BossMechanic"/>s for that
    /// phase. Sits next to <see cref="EnemyController"/> on the boss prefab.
    /// </summary>
    [RequireComponent(typeof(EnemyController))]
    public class BossController : NetworkBehaviour
    {
        /// <summary>The boss currently alive, on every peer (for the boss health bar).</summary>
        public static BossController Active { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Active = null;

        private readonly SyncVar<int> _phase = new SyncVar<int>(-1);
        private readonly SyncVar<string> _title = new SyncVar<string>();

        private EnemyController _enemy;
        private BossMechanic[] _mechanics = new BossMechanic[0];

        public BossDefinition Definition => _enemy.Definition as BossDefinition;
        public Health Health => _enemy.Health;
        public int Phase => _phase.Value;
        public string Title => _title.Value;
        public string PhaseName => Definition != null && _phase.Value >= 0 && _phase.Value < Definition.phases.Count
            ? Definition.phases[_phase.Value].name
            : string.Empty;

        /// <summary>Server: the room the fight happens in. Set before spawning.</summary>
        public RoomData Arena { get; set; }
        public FloorManager Floor => FloorManager.Instance;

        /// <summary>Server: the boss died.</summary>
        public event Action<BossController> Defeated;

        private void Awake()
        {
            _enemy = GetComponent<EnemyController>();
            _mechanics = GetComponentsInChildren<BossMechanic>(true);
            foreach (BossMechanic m in _mechanics) m.Boss = this;
            _phase.OnChange += OnPhaseChanged;
        }

        public override void OnStartNetwork()
        {
            base.OnStartNetwork();
            Active = this;
        }

        public override void OnStopNetwork()
        {
            base.OnStopNetwork();
            if (Active == this) Active = null;
        }

        public override void OnStartServer()
        {
            base.OnStartServer();
            _title.Value = Definition != null ? Definition.title : name;
            Health.HealthChanged += OnHealthChanged;
            Health.Died += OnDied;
            EvaluatePhase();
        }

        public override void OnStopServer()
        {
            base.OnStopServer();
            Health.HealthChanged -= OnHealthChanged;
            Health.Died -= OnDied;
            foreach (BossMechanic m in _mechanics) m.Cleanup();
        }

        private void Update()
        {
            if (!IsServerInitialized || !Health.IsAlive || _phase.Value < 0) return;
            foreach (BossMechanic m in _mechanics)
                if (m.IsActiveIn(_phase.Value)) m.Tick(Time.deltaTime);
        }

        private void OnHealthChanged(float current, float max)
        {
            if (IsServerInitialized && Health.IsAlive) EvaluatePhase();
        }

        private void EvaluatePhase()
        {
            BossDefinition def = Definition;
            if (def == null || def.phases.Count == 0) return;
            int next = def.PhaseFor(Health.Fraction);
            if (next <= _phase.Value) return; // Phases only move forward.

            int previous = _phase.Value;
            foreach (BossMechanic m in _mechanics)
                if (previous >= 0 && m.IsActiveIn(previous) && !m.IsActiveIn(next)) m.OnPhaseExit(previous);
            _phase.Value = next;
            foreach (BossMechanic m in _mechanics)
                if (m.IsActiveIn(next) && (previous < 0 || !m.IsActiveIn(previous))) m.OnPhaseEnter(next);

            GameEvents.RaiseBossPhaseChanged(this, next);
        }

        private void OnDied(DamageInfo info)
        {
            foreach (BossMechanic m in _mechanics) m.Cleanup();
            GameEvents.RaiseBossDefeated(this);
            Defeated?.Invoke(this);
        }

        private void OnPhaseChanged(int previous, int next, bool asServer)
        {
            if (asServer || next < 0 || Definition == null || next >= Definition.phases.Count) return;
            BossPhase phase = Definition.phases[next];
            Toasts.Show(string.IsNullOrEmpty(phase.announcement) ? $"{Title}: {phase.name}" : phase.announcement, 4f);
        }
    }
}
