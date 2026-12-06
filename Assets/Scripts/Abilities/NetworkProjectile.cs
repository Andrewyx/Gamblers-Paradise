using System.Collections.Generic;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using GamblersParadise.Combat;
using UnityEngine;

namespace GamblersParadise.Abilities
{
    /// <summary>
    /// A projectile every peer simulates from the same start velocity. Only the server checks for
    /// hits and deals damage, so it needs no NetworkTransform.
    /// </summary>
    public class NetworkProjectile : NetworkBehaviour
    {
        [SerializeField] private float radius = 0.15f;
        [SerializeField] private LayerMask hitMask = ~0;
        [Tooltip("Non-networked effect spawned on every client where the projectile lands.")]
        [SerializeField] private GameObject impactEffect;
        [SerializeField] private AudioClip impactSound;
        [Tooltip("Spin the visual for thrown objects.")]
        [SerializeField] private Vector3 spinDegreesPerSecond = new Vector3(360f, 0f, 0f);
        [SerializeField] private Transform visual;

        private readonly SyncVar<Vector3> _startVelocity = new SyncVar<Vector3>();
        private readonly SyncVar<float> _gravity = new SyncVar<float>();

        private Vector3 _velocity;
        private NetworkObject _owner;
        private DamageInfo _damage;
        private float _lifetime;
        private float _explosionRadius;
        private bool _done;

        /// <summary>Server: set up before spawning.</summary>
        public void Configure(NetworkObject owner, Team team, DamageInfo damage, Vector3 velocity, float gravity,
            float lifetime, float explosionRadius)
        {
            _owner = owner;
            _damage = damage;
            _damage.AttackerTeam = team;
            _lifetime = lifetime;
            _explosionRadius = explosionRadius;
            _startVelocity.Value = velocity;
            _gravity.Value = gravity;
            _velocity = velocity;
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            if (!IsServerInitialized) _velocity = _startVelocity.Value;
        }

        private void Update()
        {
            if (_done) return;
            float dt = Time.deltaTime;
            _velocity += Vector3.down * (_gravity.Value * dt);
            Vector3 step = _velocity * dt;

            if (IsServerInitialized)
            {
                _lifetime -= dt;
                if (TryHit(step, out RaycastHit hit))
                {
                    Impact(hit.point, hit.collider);
                    return;
                }
                if (_lifetime <= 0f)
                {
                    Impact(transform.position, null);
                    return;
                }
            }

            transform.position += step;
            if (step.sqrMagnitude > 0f) transform.rotation = Quaternion.LookRotation(step);
            if (visual != null) visual.Rotate(spinDegreesPerSecond * dt, Space.Self);
        }

        private bool TryHit(Vector3 step, out RaycastHit best)
        {
            best = default;
            float distance = step.magnitude;
            if (distance <= 0f) return false;

            RaycastHit[] hits = Physics.SphereCastAll(transform.position, radius, step / distance, distance, hitMask,
                QueryTriggerInteraction.Ignore);
            float bestDistance = float.MaxValue;
            foreach (RaycastHit h in hits)
            {
                if (_owner != null && h.collider.GetComponentInParent<NetworkObject>() == _owner) continue;
                if (h.distance >= bestDistance) continue;
                bestDistance = h.distance;
                best = h;
                if (best.point == Vector3.zero) best.point = transform.position;
            }
            return bestDistance < float.MaxValue;
        }

        private void Impact(Vector3 point, Collider hitCollider)
        {
            _done = true;
            _damage.Point = point;

            if (_explosionRadius > 0f)
            {
                var seen = new HashSet<IDamageable>();
                foreach (Collider c in Physics.OverlapSphere(point, _explosionRadius, hitMask, QueryTriggerInteraction.Ignore))
                {
                    IDamageable target = c.GetComponentInParent<IDamageable>();
                    if (target == null || !target.IsAlive || !seen.Add(target)) continue;
                    if (_owner != null && c.GetComponentInParent<NetworkObject>() == _owner) continue;
                    target.ApplyDamage(_damage);
                }
            }
            else if (hitCollider != null)
            {
                IDamageable target = hitCollider.GetComponentInParent<IDamageable>();
                if (target != null && target.IsAlive) target.ApplyDamage(_damage);
            }

            ImpactRpc(point);
            Despawn(gameObject);
        }

        [ObserversRpc]
        private void ImpactRpc(Vector3 point)
        {
            _done = true;
            if (impactEffect != null) Destroy(Instantiate(impactEffect, point, Quaternion.identity), 3f);
            if (impactSound != null) AudioSource.PlayClipAtPoint(impactSound, point);
        }
    }
}
