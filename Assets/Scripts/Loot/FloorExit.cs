using FishNet.Object;
using GamblersParadise.Game;
using GamblersParadise.Player;

namespace GamblersParadise.Loot
{
    /// <summary>Appears after the boss dies. Using it takes everyone to the next floor.</summary>
    public class FloorExit : NetworkBehaviour, IInteractable
    {
        private bool _used;

        public string GetPrompt(PlayerCharacter player) => _used ? null : "Cash out: descend to the next floor";

        public bool CanInteract(PlayerCharacter player) => !_used;

        public void Interact(PlayerCharacter player)
        {
            if (!IsServerInitialized || _used || RunManager.Instance == null) return;
            _used = true;
            RunManager.Instance.AdvanceFloor();
        }
    }
}
