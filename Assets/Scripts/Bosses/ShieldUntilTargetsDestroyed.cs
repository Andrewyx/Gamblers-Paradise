using System.Collections.Generic;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using GamblersParadise.Combat;
using GamblersParadise.UI;
using UnityEngine;

namespace GamblersParadise.Bosses
{
    /// <summary>
    /// Puzzle mechanic: when the phase starts, targets spawn around the arena and the boss takes no
    /// damage until every target is destroyed. Example: The House is shielded by rigged slot machines.
    /// </summary>
    public class ShieldUntilTargetsDestroyed : BossMechanic, IDamageFilter
    {
        [SerializeField] private Health targetPrefab;
        [SerializeField] private int targetCount = 4;
        [Tooltip("Targets spawn on a ring this fraction of the way from the arena centre to its edge.")]
        [Range(0.1f, 0.95f)] [SerializeField] private float ringFraction = 0.7f;
        [Tooltip("Shown on every client while the shield is up.")]
        [SerializeField] private GameObject shieldVisual;
        [SerializeField] private string shieldMessage = "The House is shielded! Destroy the rigged slot machines!";
        [SerializeField] private string brokenMessage = "Shield broken!";
        [Tooltip("Seconds after breaking before the shield returns with new targets. 0 = once per phase.")]
        [SerializeField] private float rearmAfter;

        private readonly SyncVar<bool> _shieldUp = new SyncVar<bool>();
        private readonly List<Health> _targets = new List<Health>();
        private float _rearmTimer;
        private int _activePhase = -1;

        public bool ShieldUp => _shieldUp.Value;
        public int TargetsRemaining => _targets.Count;

        private void Awake()
        {
            _shieldUp.OnChange += OnShieldChanged;
            if (shieldVisual != null) shieldVisual.SetActive(false);
        }

        public override void OnPhaseEnter(int phase)
        {
            _activePhase = phase;
            RaiseShield();
        }

        public override void Tick(float deltaTime)
        {
            if (_shieldUp.Value || rearmAfter <= 0f || _activePhase < 0) return;
            _rearmTimer -= deltaTime;
            if (_rearmTimer <= 0f) RaiseShield();
        }

        public override void OnPhaseExit(int phase)
        {
            _activePhase = -1;
            Cleanup();
        }

        public override void Cleanup()
        {
            foreach (Health t in _targets)
                if (t != null && t.IsSpawned) t.Despawn(t.gameObject);
            _targets.Clear();
            LowerShield(false);
        }

        public bool Filter(ref DamageInfo info) => !_shieldUp.Value;

        private void RaiseShield()
        {
            if (!IsServerInitialized || targetPrefab == null || Boss.Floor == null || Boss.Arena == null) return;

            Vector3 center = Boss.Arena.Bounds.center;
            float radius = Mathf.Min(Boss.Arena.Bounds.extents.x, Boss.Arena.Bounds.extents.z) * ringFraction;
            for (int i = 0; i < targetCount; i++)
            {
                float angle = (360f / targetCount) * i + 45f;
                Vector3 guess = center + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * radius;
                if (!Boss.Floor.TryFindFloorNear(guess, out Vector3 point)) continue;

                Quaternion facing = Quaternion.LookRotation(new Vector3(center.x - point.x, 0f, center.z - point.z));
                Health target = Boss.Floor.SpawnTracked(targetPrefab, point, facing);
                target.SetTeam(Team.Neutral);
                target.Died += _ => OnTargetDestroyed(target);
                _targets.Add(target);
            }

            if (_targets.Count == 0) return;
            Boss.Health.AddFilter(this);
            _shieldUp.Value = true;
            MessageRpc(shieldMessage);
        }

        private void OnTargetDestroyed(Health target)
        {
            _targets.Remove(target);
            if (target != null && target.IsSpawned) target.Despawn(target.gameObject);
            if (_targets.Count == 0 && _shieldUp.Value) LowerShield(true);
        }

        private void LowerShield(bool announce)
        {
            if (!IsServerInitialized) return;
            if (Boss != null) Boss.Health.RemoveFilter(this);
            if (!_shieldUp.Value) return;
            _shieldUp.Value = false;
            _rearmTimer = rearmAfter;
            if (announce) MessageRpc(brokenMessage);
        }

        private void OnShieldChanged(bool previous, bool up, bool asServer)
        {
            if (shieldVisual != null) shieldVisual.SetActive(up);
        }

        [ObserversRpc]
        private void MessageRpc(string message) => Toasts.Show(message, 4f);
    }
}
