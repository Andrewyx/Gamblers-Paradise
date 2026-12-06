using FishNet.Object;
using GamblersParadise.Abilities;
using GamblersParadise.Core;
using GamblersParadise.Player;
using UnityEngine;
using UnityEngine.AI;

namespace GamblersParadise.Enemies
{
    /// <summary>
    /// Server-only AI: a small state machine (<see cref="EnemyState"/>) driving a NavMeshAgent.
    /// New behaviours are new EnemyState subclasses; override <see cref="CreateInitialState"/> in a
    /// subclass to start in a different state.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent), typeof(EnemyController))]
    public class EnemyBrain : NetworkBehaviour
    {
        [Tooltip("Where the enemy looks and attacks from.")]
        [SerializeField] private Transform eye;
        [SerializeField] private float turnSpeed = 540f;
        [SerializeField] private LayerMask sightMask = ~0;

        private EnemyState _state;

        public NavMeshAgent Agent { get; private set; }
        public EnemyController Enemy { get; private set; }
        public EnemyDefinition Definition => Enemy.Definition;
        public PlayerCharacter Target { get; set; }
        public Vector3 EyePosition => eye != null ? eye.position : transform.position + Vector3.up * 1.5f;
        public EnemyState State => _state;

        private void Awake()
        {
            Agent = GetComponent<NavMeshAgent>();
            Enemy = GetComponent<EnemyController>();
            // Enabled only on the server once it is placed on the NavMesh.
            Agent.enabled = false;
        }

        public override void OnStartServer()
        {
            base.OnStartServer();
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 4f, NavMesh.AllAreas))
            {
                transform.position = hit.position;
                Agent.enabled = true;
                Agent.Warp(hit.position);
            }
            else
            {
                Debug.LogWarning($"{name}: spawned off the NavMesh; it will stand still.", this);
            }

            Agent.updateRotation = false;
            Agent.speed = Enemy.Stats.Get(StatType.MoveSpeed);
            Enemy.Stats.StatChanged += OnStatChanged;
            ChangeState(CreateInitialState());
        }

        public override void OnStopServer()
        {
            base.OnStopServer();
            Enemy.Stats.StatChanged -= OnStatChanged;
        }

        protected virtual EnemyState CreateInitialState() => new IdleState();

        public void ChangeState(EnemyState next)
        {
            _state?.Exit(this);
            _state = next;
            _state?.Enter(this);
        }

        private void Update()
        {
            if (!IsServerInitialized || _state == null) return;
            if (!Enemy.Health.IsAlive)
            {
                if (Agent.enabled && Agent.isOnNavMesh) Agent.isStopped = true;
                return;
            }
            _state.Tick(this, Time.deltaTime);
        }

        // ---- Helpers for states ----

        public PlayerCharacter FindNearestTarget(float maxRange)
        {
            PlayerCharacter best = null;
            float bestSqr = maxRange * maxRange;
            foreach (PlayerCharacter p in PlayerCharacter.Alive)
            {
                float sqr = (p.transform.position - transform.position).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = p;
                }
            }
            return best;
        }

        public bool TargetValid => Target != null && !Target.IsDowned && Target.Health.IsAlive;

        public Vector3 AimPoint(PlayerCharacter target)
        {
            // Aim at the chest: a bit below the camera.
            return target.AimOrigin.position + Vector3.down * 0.4f;
        }

        public float DistanceTo(PlayerCharacter target) => Vector3.Distance(transform.position, target.transform.position);

        public bool CanSee(PlayerCharacter target)
        {
            Vector3 from = EyePosition;
            Vector3 to = AimPoint(target);
            Vector3 dir = to - from;
            float distance = dir.magnitude;
            if (distance < 0.01f) return true;
            foreach (RaycastHit hit in Physics.RaycastAll(from, dir / distance, distance, sightMask, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.transform.IsChildOf(transform)) continue;
                if (hit.collider.transform.IsChildOf(target.transform)) continue;
                // Other enemies don't block sight.
                if (hit.collider.GetComponentInParent<EnemyController>() != null) continue;
                return false;
            }
            return true;
        }

        public void MoveTo(Vector3 destination)
        {
            if (!Agent.enabled || !Agent.isOnNavMesh) return;
            Agent.isStopped = false;
            Agent.SetDestination(destination);
        }

        public void Stop()
        {
            if (Agent.enabled && Agent.isOnNavMesh) Agent.isStopped = true;
        }

        public void FaceTowards(Vector3 point, float deltaTime)
        {
            Vector3 dir = point - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;
            Quaternion target = Quaternion.LookRotation(dir);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeed * deltaTime);
        }

        public void FaceMovement(float deltaTime)
        {
            if (Agent.enabled && Agent.velocity.sqrMagnitude > 0.05f)
                FaceTowards(transform.position + Agent.velocity, deltaTime);
        }

        public bool TryUse(AbilitySlot slot, PlayerCharacter target)
        {
            Vector3 origin = EyePosition;
            return Enemy.Abilities.TryUse(slot, origin, AimPoint(target) - origin);
        }

        private void OnStatChanged(StatType stat, float value)
        {
            if (stat == StatType.MoveSpeed) Agent.speed = value;
        }
    }
}
