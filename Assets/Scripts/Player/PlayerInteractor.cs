using FishNet.Object;
using GamblersParadise.Loot;
using UnityEngine;

namespace GamblersParadise.Player
{
    /// <summary>Owner looks at interactables (for the HUD prompt) and asks the server to use them.</summary>
    [RequireComponent(typeof(PlayerCharacter))]
    public class PlayerInteractor : NetworkBehaviour
    {
        [SerializeField] private float range = 4f;
        [Tooltip("The server allows a little extra range to absorb latency.")]
        [SerializeField] private float serverRangeSlack = 2f;
        [SerializeField] private LayerMask mask = ~0;

        private PlayerCharacter _player;

        /// <summary>Owner: what the player is looking at, or null.</summary>
        public IInteractable Current { get; private set; }
        public string CurrentPrompt { get; private set; }

        private void Awake() => _player = GetComponent<PlayerCharacter>();

        private void Update()
        {
            if (!IsOwner) return;

            Current = null;
            CurrentPrompt = null;
            if (_player.IsDowned) return;

            Transform aim = _player.AimOrigin;
            RaycastHit[] hits = Physics.RaycastAll(aim.position, aim.forward, range, mask, QueryTriggerInteraction.Collide);
            float best = float.MaxValue;
            NetworkBehaviour bestBehaviour = null;
            foreach (RaycastHit hit in hits)
            {
                if (hit.distance >= best || hit.collider.transform.IsChildOf(transform)) continue;
                var interactable = hit.collider.GetComponentInParent<IInteractable>();
                if (interactable is NetworkBehaviour nb)
                {
                    best = hit.distance;
                    bestBehaviour = nb;
                    Current = interactable;
                }
                else if (!hit.collider.isTrigger)
                {
                    // A wall in front of anything farther away.
                    best = hit.distance;
                    bestBehaviour = null;
                    Current = null;
                }
            }

            if (Current == null) return;
            CurrentPrompt = Current.GetPrompt(_player);
            if (_player.InputReader != null && _player.InputReader.InteractPressed && Current.CanInteract(_player))
                InteractServerRpc(bestBehaviour.NetworkObject);
        }

        [ServerRpc]
        private void InteractServerRpc(NetworkObject target)
        {
            if (target == null || _player.IsDowned) return;
            var interactable = target.GetComponentInChildren<IInteractable>();
            if (interactable == null) return;

            float maxRange = range + serverRangeSlack + target.transform.lossyScale.magnitude;
            if (Vector3.Distance(target.transform.position, transform.position) > maxRange) return;
            if (interactable.CanInteract(_player)) interactable.Interact(_player);
        }
    }
}
