using System;
using System.Collections.Generic;

namespace GamblersParadise.Core
{
    /// <summary>
    /// Decides what each generated room is for. The boss room is the reachable room farthest from
    /// the start (by number of connections), so players have to cross the casino to reach it.
    /// An optional filter limits which rooms can host the boss (e.g. big enough for an arena).
    /// Deterministic for a given seed, so every peer computes the same result.
    /// </summary>
    public static class RoomTypeAssigner
    {
        public static RoomType[] Assign(int roomCount, IReadOnlyList<(int a, int b)> connections, int startIndex,
            int shopCount, int lootCount, Random rng, Func<int, bool> bossEligible = null)
        {
            if (roomCount <= 0) return Array.Empty<RoomType>();
            if (startIndex < 0 || startIndex >= roomCount) throw new ArgumentOutOfRangeException(nameof(startIndex));

            var types = new RoomType[roomCount];
            for (int i = 0; i < roomCount; i++) types[i] = RoomType.Combat;
            types[startIndex] = RoomType.Start;
            if (roomCount == 1) return types;

            int[] distance = GraphDistances(roomCount, connections, startIndex);
            int boss = FarthestRoom(roomCount, startIndex, distance, bossEligible);
            // No eligible room: ignore the filter rather than having no boss.
            if (boss < 0 && bossEligible != null) boss = FarthestRoom(roomCount, startIndex, distance, null);
            // Disconnected layout: fall back to any room that isn't the start.
            if (boss < 0) boss = startIndex == 0 ? 1 : 0;
            types[boss] = RoomType.Boss;

            var others = new List<int>();
            for (int i = 0; i < roomCount; i++)
                if (i != startIndex && i != boss) others.Add(i);
            Shuffle(others, rng);

            int next = 0;
            for (int s = 0; s < shopCount && next < others.Count; s++) types[others[next++]] = RoomType.Shop;
            for (int l = 0; l < lootCount && next < others.Count; l++) types[others[next++]] = RoomType.Loot;
            return types;
        }

        private static int FarthestRoom(int roomCount, int startIndex, int[] distance, Func<int, bool> eligible)
        {
            int best = -1;
            for (int i = 0; i < roomCount; i++)
            {
                if (i == startIndex || distance[i] < 0) continue;
                if (eligible != null && !eligible(i)) continue;
                if (best < 0 || distance[i] > distance[best]) best = i;
            }
            return best;
        }

        /// <summary>Breadth-first hop counts from <paramref name="from"/>; -1 for unreachable rooms.</summary>
        public static int[] GraphDistances(int roomCount, IReadOnlyList<(int a, int b)> connections, int from)
        {
            var neighbours = new List<int>[roomCount];
            for (int i = 0; i < roomCount; i++) neighbours[i] = new List<int>();
            foreach ((int a, int b) in connections)
            {
                if (a < 0 || b < 0 || a >= roomCount || b >= roomCount || a == b) continue;
                neighbours[a].Add(b);
                neighbours[b].Add(a);
            }

            var distance = new int[roomCount];
            for (int i = 0; i < roomCount; i++) distance[i] = -1;
            distance[from] = 0;
            var queue = new Queue<int>();
            queue.Enqueue(from);
            while (queue.Count > 0)
            {
                int current = queue.Dequeue();
                foreach (int n in neighbours[current])
                {
                    if (distance[n] >= 0) continue;
                    distance[n] = distance[current] + 1;
                    queue.Enqueue(n);
                }
            }
            return distance;
        }

        private static void Shuffle<T>(IList<T> list, Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
