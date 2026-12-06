using System.Collections.Generic;
using FishNet.Object;
using UnityEngine;
using UnityEngine.AI;

namespace GamblersParadise.Rooms
{
    /// <summary>
    /// Finds spots for machines, safes and terminals that keep a room walkable: props stand against
    /// the room's actual walls (found by raycast), stay clear of doorways, use only one side of narrow
    /// rooms, and are spread as far apart as possible. Server-side; needs the floor's NavMesh.
    /// </summary>
    public static class PropPlacement
    {
        public struct Settings
        {
            /// <summary>Distance from the wall surface to the prop's pivot.</summary>
            public float WallOffset;
            /// <summary>Minimum distance between two props.</summary>
            public float MinSpacing;
            /// <summary>Keep this far (along the wall) from any doorway.</summary>
            public float DoorClearance;
            /// <summary>Rooms narrower than this only get props along one of two facing walls.</summary>
            public float NarrowRoomWidth;

            public static Settings Default => new Settings
            {
                WallOffset = 0.75f,
                MinSpacing = 2.6f,
                DoorClearance = 2.6f,
                NarrowRoomWidth = 9f,
            };
        }

        private struct Candidate
        {
            public Vector3 Position;
            public Quaternion Rotation;
        }

        private const float SampleStep = 1f;
        private const float CornerMargin = 1.2f;
        private const float ProbeHeight = 1f;
        private const float ProbeInset = 2f;

        /// <summary>Up to <paramref name="count"/> spots (position + rotation facing into the room). May return fewer if the room is too small.</summary>
        public static List<Pose> FindWallSpots(RoomData room, int count, System.Random rng, Settings settings)
        {
            var result = new List<Pose>();
            if (count <= 0) return result;

            List<Candidate> candidates = CollectCandidates(room, settings, rng);
            if (candidates.Count == 0) return result;

            // Farthest-point selection: start somewhere random, then keep taking the candidate that is
            // farthest from everything chosen so far. Spreads props evenly around the room.
            var chosen = new List<Candidate> { candidates[rng.Next(candidates.Count)] };
            while (chosen.Count < count)
            {
                int best = -1;
                float bestDistance = 0f;
                for (int i = 0; i < candidates.Count; i++)
                {
                    float nearest = float.MaxValue;
                    foreach (Candidate c in chosen)
                        nearest = Mathf.Min(nearest, Vector3.Distance(c.Position, candidates[i].Position));
                    if (nearest >= settings.MinSpacing && nearest > bestDistance)
                    {
                        bestDistance = nearest;
                        best = i;
                    }
                }
                if (best < 0) break; // Room is full.
                chosen.Add(candidates[best]);
            }

            foreach (Candidate c in chosen) result.Add(new Pose(c.Position, c.Rotation));
            return result;
        }

        private static List<Candidate> CollectCandidates(RoomData room, Settings settings, System.Random rng)
        {
            Bounds b = room.Bounds;
            float floorY = b.min.y;
            var sides = new List<(Vector3 normal, float halfLength, float depth)>
            {
                (Vector3.right, b.extents.z, b.size.x),
                (Vector3.left, b.extents.z, b.size.x),
                (Vector3.forward, b.extents.x, b.size.z),
                (Vector3.back, b.extents.x, b.size.z),
            };

            // In a narrow room, props on both facing walls would pinch the path: drop one of each such pair.
            bool narrowAcrossX = b.size.x < settings.NarrowRoomWidth;
            bool narrowAcrossZ = b.size.z < settings.NarrowRoomWidth;
            if (narrowAcrossX) sides.RemoveAt(rng.Next(2) == 0 ? 0 : 1);
            if (narrowAcrossZ) sides.RemoveAt(sides.Count - 1 - rng.Next(2));

            var candidates = new List<Candidate>();
            foreach ((Vector3 normal, float halfLength, float depth) in sides)
            {
                Vector3 along = Vector3.Cross(Vector3.up, normal);
                float edgeDistance = Mathf.Abs(Vector3.Dot(b.extents, normal));
                Vector3 sideCentre = new Vector3(b.center.x, floorY + ProbeHeight, b.center.z)
                                     + normal * Mathf.Max(0f, edgeDistance - ProbeInset);

                // Probe the wall at regular steps; misses are doorways.
                var hits = new List<(float t, Vector3 point)>();
                var doors = new List<float>();
                for (float t = -halfLength + SampleStep * 0.5f; t <= halfLength; t += SampleStep)
                {
                    Vector3 origin = sideCentre + along * t;
                    if (TryHitWall(origin, normal, ProbeInset + 1.5f, out Vector3 point)) hits.Add((t, point));
                    else doors.Add(t);
                }

                foreach ((float t, Vector3 wallPoint) in hits)
                {
                    if (Mathf.Abs(t) > halfLength - CornerMargin) continue;
                    bool nearDoor = false;
                    foreach (float door in doors)
                        if (Mathf.Abs(door - t) < settings.DoorClearance) nearDoor = true;
                    if (nearDoor) continue;

                    Vector3 guess = new Vector3(wallPoint.x, floorY, wallPoint.z) - normal * settings.WallOffset;
                    if (!NavMesh.SamplePosition(guess, out NavMeshHit hit, 0.6f, NavMesh.AllAreas)) continue;
                    if (Mathf.Abs(hit.position.y - floorY) > 1f || !room.Contains(hit.position)) continue;
                    candidates.Add(new Candidate { Position = hit.position, Rotation = Quaternion.LookRotation(-normal) });
                }
            }
            return candidates;
        }

        /// <summary>Raycast for level geometry, ignoring networked objects (players, enemies, other props).</summary>
        private static bool TryHitWall(Vector3 origin, Vector3 direction, float distance, out Vector3 point)
        {
            RaycastHit[] hits = Physics.RaycastAll(origin, direction, distance, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            point = default;
            foreach (RaycastHit h in hits)
            {
                if (h.collider.GetComponentInParent<NetworkObject>() != null) continue;
                if (h.distance < best)
                {
                    best = h.distance;
                    point = h.point;
                }
            }
            return best < float.MaxValue;
        }
    }
}
