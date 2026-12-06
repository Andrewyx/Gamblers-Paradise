using FishNet.Object;
using GamblersParadise.Abilities;
using UnityEngine;

namespace GamblersParadise.Player
{
    /// <summary>Owner-only: turns input into ability requests.</summary>
    [RequireComponent(typeof(PlayerCharacter))]
    public class PlayerAbilityInput : NetworkBehaviour
    {
        private PlayerCharacter _player;

        private void Awake() => _player = GetComponent<PlayerCharacter>();

        private void Update()
        {
            if (!IsOwner || _player.IsDowned || _player.InputReader == null) return;
            TryFire(AbilitySlot.Primary);
            TryFire(AbilitySlot.Special);
        }

        private void TryFire(AbilitySlot slot)
        {
            AbilityDefinition def = _player.Abilities.Get(slot);
            if (def == null) return;
            bool wants = def.automatic ? _player.InputReader.AbilityHeld(slot) : _player.InputReader.AbilityPressed(slot);
            if (wants) _player.Abilities.RequestUse(slot);
        }
    }
}
