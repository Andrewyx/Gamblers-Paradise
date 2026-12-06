using UnityEngine;

namespace GamblersParadise.Content
{
    /// <summary>
    /// Base for every data asset that can be referenced over the network (characters, abilities,
    /// enemies, cards, floors...). RPCs send <see cref="Id"/>; peers resolve it through
    /// <see cref="ContentDatabase"/>.
    /// </summary>
    public abstract class GameDefinition : ScriptableObject
    {
        [Tooltip("Stable network id. Leave empty to use the asset name. Must be unique across all definitions.")]
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [TextArea(2, 5)]
        [SerializeField] private string description;
        [SerializeField] private Sprite icon;

        public string Id => string.IsNullOrEmpty(id) ? name : id;
        public string DisplayName => string.IsNullOrEmpty(displayName) ? name : displayName;
        public virtual string Description => description;
        public Sprite Icon => icon;
    }
}
