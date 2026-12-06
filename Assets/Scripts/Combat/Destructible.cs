using FishNet.Object;
using UnityEngine;

namespace GamblersParadise.Combat
{
    /// <summary>Despawns an object with an effect when its <see cref="Health"/> runs out (props, puzzle targets).</summary>
    [RequireComponent(typeof(Health))]
    public class Destructible : NetworkBehaviour
    {
        [SerializeField] private GameObject destroyEffect;
        [SerializeField] private AudioClip destroySound;

        private Health _health;

        private void Awake() => _health = GetComponent<Health>();

        public override void OnStartServer()
        {
            base.OnStartServer();
            _health.Died += OnDied;
        }

        public override void OnStopServer()
        {
            base.OnStopServer();
            _health.Died -= OnDied;
        }

        private void OnDied(DamageInfo info)
        {
            DestroyedRpc(transform.position);
            Despawn(gameObject);
        }

        [ObserversRpc]
        private void DestroyedRpc(Vector3 position)
        {
            if (destroyEffect != null) Destroy(Instantiate(destroyEffect, position + Vector3.up, Quaternion.identity), 4f);
            if (destroySound != null) AudioSource.PlayClipAtPoint(destroySound, position, 0.8f);
        }
    }
}
