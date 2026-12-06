using System.Collections.Generic;
using FishNet.Object;
using UnityEngine;

namespace GamblersParadise.Bosses
{
    /// <summary>
    /// A boss puzzle or behaviour that runs during certain phases. Add a subclass as a component on
    /// the boss prefab and list the phases it is active in. Runs on the server.
    /// </summary>
    public abstract class BossMechanic : NetworkBehaviour
    {
        [Tooltip("Phase indices (0-based) this mechanic runs in.")]
        [SerializeField] private List<int> activeInPhases = new List<int> { 0 };

        public BossController Boss { get; internal set; }

        public bool IsActiveIn(int phase) => activeInPhases.Contains(phase);

        public virtual void OnPhaseEnter(int phase) { }
        public virtual void Tick(float deltaTime) { }
        public virtual void OnPhaseExit(int phase) { }
        /// <summary>Clean up anything spawned. Called when the boss dies or the floor is torn down.</summary>
        public virtual void Cleanup() { }
    }
}
