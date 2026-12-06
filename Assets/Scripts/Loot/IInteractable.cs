using GamblersParadise.Player;

namespace GamblersParadise.Loot
{
    /// <summary>
    /// Something a player can use with the interact key: chests, slot machines, shop terminals,
    /// the floor exit. Put it on a NetworkBehaviour; the server validates range and calls
    /// <see cref="Interact"/>.
    /// </summary>
    public interface IInteractable
    {
        /// <summary>Text shown when looking at it, e.g. "Open Safe (25 chips)". Runs on clients.</summary>
        string GetPrompt(PlayerCharacter player);

        /// <summary>Whether the player can use it right now. Checked on the client (for the prompt) and server.</summary>
        bool CanInteract(PlayerCharacter player);

        /// <summary>Server only.</summary>
        void Interact(PlayerCharacter player);
    }
}
