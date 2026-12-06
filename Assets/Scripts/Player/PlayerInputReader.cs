using GamblersParadise.Abilities;
using UnityEngine;

namespace GamblersParadise.Player
{
    /// <summary>
    /// The only place gameplay reads player input. Switching to the Input System later means
    /// changing this class only. While <see cref="Blocked"/> is set (menus, card picker) gameplay
    /// input reads as released.
    /// </summary>
    public class PlayerInputReader : MonoBehaviour
    {
        [SerializeField] private KeyCode primaryKey = KeyCode.Mouse0;
        [SerializeField] private KeyCode specialKey = KeyCode.Mouse1;
        [SerializeField] private KeyCode interactKey = KeyCode.E;
        [Tooltip("Opens and closes the tarot reading menu.")]
        [SerializeField] private KeyCode tarotKey = KeyCode.Tab;

        private int _blockers;

        public bool Blocked => _blockers > 0;

        /// <summary>Push/pop a reason to block input (e.g. a menu opened).</summary>
        public void PushBlock() => _blockers++;
        public void PopBlock() => _blockers = Mathf.Max(0, _blockers - 1);

        public bool AbilityHeld(AbilitySlot slot) => !Blocked && Input.GetKey(KeyFor(slot));
        public bool AbilityPressed(AbilitySlot slot) => !Blocked && Input.GetKeyDown(KeyFor(slot));
        public bool InteractPressed => !Blocked && Input.GetKeyDown(interactKey);

        /// <summary>Toggle the tarot menu. Works while blocked, since the open menu is what blocks input.</summary>
        public bool TarotMenuPressed => Input.GetKeyDown(tarotKey);

        /// <summary>Close any open menu. Works while blocked.</summary>
        public static bool CancelPressed => Input.GetKeyDown(KeyCode.Escape);

        /// <summary>Card picker shortcuts: 1-3 choose a card. Works while blocked.</summary>
        public static int CardChoicePressed()
        {
            if (Input.GetKeyDown(KeyCode.Alpha1)) return 0;
            if (Input.GetKeyDown(KeyCode.Alpha2)) return 1;
            if (Input.GetKeyDown(KeyCode.Alpha3)) return 2;
            return -1;
        }

        public string InteractKeyName => interactKey.ToString();
        public string TarotKeyName => tarotKey.ToString();

        private KeyCode KeyFor(AbilitySlot slot) => slot == AbilitySlot.Primary ? primaryKey : specialKey;
    }
}
