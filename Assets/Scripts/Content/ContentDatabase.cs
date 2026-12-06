using System.Collections.Generic;
using UnityEngine;

namespace GamblersParadise.Content
{
    /// <summary>
    /// Maps definition ids to assets so peers can exchange ids instead of asset references.
    /// One asset lives at Resources/ContentDatabase. Add every new definition to its list.
    /// </summary>
    [CreateAssetMenu(menuName = "Gambler's Paradise/Content Database", fileName = "ContentDatabase")]
    public class ContentDatabase : ScriptableObject
    {
        public const string ResourcePath = "ContentDatabase";

        [SerializeField] private List<GameDefinition> definitions = new List<GameDefinition>();

        private Dictionary<string, GameDefinition> _byId;
        private static ContentDatabase _instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _instance = null;

        public static ContentDatabase Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = Resources.Load<ContentDatabase>(ResourcePath);
                    if (_instance == null)
                        Debug.LogError($"No ContentDatabase found at Resources/{ResourcePath}.");
                }
                return _instance;
            }
        }

        public IReadOnlyList<GameDefinition> Definitions => definitions;

        public static T Get<T>(string id) where T : GameDefinition
        {
            if (string.IsNullOrEmpty(id) || Instance == null) return null;
            Instance.BuildIndex();
            if (Instance._byId.TryGetValue(id, out GameDefinition def) && def is T typed) return typed;
            Debug.LogWarning($"ContentDatabase: no {typeof(T).Name} with id '{id}'.");
            return null;
        }

        public void SetDefinitions(IEnumerable<GameDefinition> defs)
        {
            definitions = new List<GameDefinition>(defs);
            _byId = null;
        }

        private void BuildIndex()
        {
            if (_byId != null) return;
            _byId = new Dictionary<string, GameDefinition>();
            foreach (GameDefinition def in definitions)
            {
                if (def == null) continue;
                if (_byId.ContainsKey(def.Id))
                    Debug.LogError($"ContentDatabase: duplicate id '{def.Id}' ({def.name}).");
                else
                    _byId.Add(def.Id, def);
            }
        }

        private void OnValidate() => _byId = null;
    }
}
