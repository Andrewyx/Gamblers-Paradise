using System.Collections.Generic;
using UnityEngine;

namespace GamblersParadise.Abilities
{
    /// <summary>Pooled, short-lived line renderers for hitscan shots (client-side cosmetics).</summary>
    public static class Tracers
    {
        private static readonly Queue<LineRenderer> Pool = new Queue<LineRenderer>();
        private static Material _material;
        private static TracerRunner _runner;

        // Domain reload may be disabled: clear pooled renderers from the previous play session.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Pool.Clear();
            _runner = null;
        }

        public static void Draw(Vector3 start, Vector3 end, Color color, float width, float duration)
        {
            EnsureRunner();
            LineRenderer line = Pool.Count > 0 ? Pool.Dequeue() : Create();
            if (line == null) line = Create();
            line.gameObject.SetActive(true);
            line.startColor = color;
            line.endColor = new Color(color.r, color.g, color.b, 0f);
            line.startWidth = width;
            line.endWidth = width * 0.5f;
            line.SetPosition(0, start);
            line.SetPosition(1, end);
            _runner.Release(line, duration);
        }

        private static LineRenderer Create()
        {
            if (_material == null) _material = new Material(Shader.Find("Sprites/Default"));
            var go = new GameObject("Tracer");
            Object.DontDestroyOnLoad(go);
            var line = go.AddComponent<LineRenderer>();
            line.positionCount = 2;
            line.material = _material;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }

        private static void EnsureRunner()
        {
            if (_runner != null) return;
            var go = new GameObject("TracerRunner");
            Object.DontDestroyOnLoad(go);
            _runner = go.AddComponent<TracerRunner>();
        }

        private class TracerRunner : MonoBehaviour
        {
            private readonly List<(LineRenderer line, float until)> _active = new List<(LineRenderer, float)>();

            public void Release(LineRenderer line, float duration) => _active.Add((line, Time.time + duration));

            private void Update()
            {
                for (int i = _active.Count - 1; i >= 0; i--)
                {
                    if (Time.time < _active[i].until) continue;
                    LineRenderer line = _active[i].line;
                    _active.RemoveAt(i);
                    if (line == null) continue;
                    line.gameObject.SetActive(false);
                    Pool.Enqueue(line);
                }
            }
        }
    }
}
