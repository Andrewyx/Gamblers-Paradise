using System.Collections.Generic;
using GamblersParadise.Core;
using UnityEngine;

namespace GamblersParadise.Rooms
{
    /// <summary>One generated room in world space.</summary>
    public class RoomData
    {
        public int Index;
        public RoomType Type;
        /// <summary>World-space bounds; min.y is the floor.</summary>
        public Bounds Bounds;
        public readonly List<int> Neighbours = new List<int>();

        public Vector3 FloorCenter => new Vector3(Bounds.center.x, Bounds.min.y, Bounds.center.z);

        /// <summary>A random point on the room's floor area, ignoring height (callers snap it to the floor).</summary>
        public Vector3 RandomPoint(System.Random rng, float margin)
        {
            float x = Mathf.Lerp(Bounds.min.x + margin, Bounds.max.x - margin, (float)rng.NextDouble());
            float z = Mathf.Lerp(Bounds.min.z + margin, Bounds.max.z - margin, (float)rng.NextDouble());
            if (Bounds.size.x <= margin * 2f) x = Bounds.center.x;
            if (Bounds.size.z <= margin * 2f) z = Bounds.center.z;
            return new Vector3(x, Bounds.min.y, z);
        }

        public bool Contains(Vector3 worldPoint, float inset = 0f)
        {
            Vector3 min = Bounds.min, max = Bounds.max;
            return worldPoint.x > min.x + inset && worldPoint.x < max.x - inset
                && worldPoint.z > min.z + inset && worldPoint.z < max.z - inset
                && worldPoint.y > min.y - 1f && worldPoint.y < max.y + 1f;
        }
    }

    /// <summary>The result of generating a floor: rooms, how they connect, and where to start.</summary>
    public class FloorLayout
    {
        public readonly List<RoomData> Rooms = new List<RoomData>();
        public readonly List<(int a, int b)> Connections = new List<(int a, int b)>();
        public int StartIndex;
        public Transform Root;
        public float CellSize = 1f;

        public RoomData Start => Rooms.Count > 0 ? Rooms[StartIndex] : null;
    }
}
