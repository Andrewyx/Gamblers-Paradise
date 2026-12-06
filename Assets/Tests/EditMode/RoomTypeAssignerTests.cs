using System;
using System.Collections.Generic;
using System.Linq;
using GamblersParadise.Core;
using NUnit.Framework;

namespace GamblersParadise.Tests
{
    public class RoomTypeAssignerTests
    {
        // 0 - 1 - 2 - 3 - 4, plus a branch 1 - 5 - 6
        private static readonly List<(int, int)> Chain = new List<(int, int)>
        {
            (0, 1), (1, 2), (2, 3), (3, 4), (1, 5), (5, 6),
        };

        [Test]
        public void ExactlyOneStartAndOneBoss()
        {
            RoomType[] types = RoomTypeAssigner.Assign(7, Chain, 0, 1, 1, new Random(1));

            Assert.AreEqual(1, types.Count(t => t == RoomType.Start));
            Assert.AreEqual(1, types.Count(t => t == RoomType.Boss));
            Assert.AreEqual(RoomType.Start, types[0]);
        }

        [Test]
        public void BossIsFarthestRoomFromStart()
        {
            RoomType[] types = RoomTypeAssigner.Assign(7, Chain, 0, 0, 0, new Random(1));
            Assert.AreEqual(RoomType.Boss, types[4]);
        }

        [Test]
        public void BossFilter_PicksFarthestEligibleRoom()
        {
            // Rooms 3 and 4 are too small: the farthest remaining room is 6 (three hops, via the branch).
            RoomType[] types = RoomTypeAssigner.Assign(7, Chain, 0, 0, 0, new Random(1), i => i != 3 && i != 4);
            Assert.AreEqual(RoomType.Boss, types[6]);
        }

        [Test]
        public void BossFilter_NoEligibleRoom_FallsBackToFarthest()
        {
            RoomType[] types = RoomTypeAssigner.Assign(7, Chain, 0, 0, 0, new Random(1), i => false);
            Assert.AreEqual(RoomType.Boss, types[4]);
        }

        [Test]
        public void ShopAndLootCountsAreRespected()
        {
            RoomType[] types = RoomTypeAssigner.Assign(7, Chain, 0, 2, 1, new Random(5));

            Assert.AreEqual(2, types.Count(t => t == RoomType.Shop));
            Assert.AreEqual(1, types.Count(t => t == RoomType.Loot));
            Assert.AreEqual(2, types.Count(t => t == RoomType.Combat));
        }

        [Test]
        public void SameSeed_SameResult()
        {
            RoomType[] a = RoomTypeAssigner.Assign(7, Chain, 0, 1, 2, new Random(99));
            RoomType[] b = RoomTypeAssigner.Assign(7, Chain, 0, 1, 2, new Random(99));
            CollectionAssert.AreEqual(a, b);
        }

        [Test]
        public void TooFewRooms_DoesNotThrow()
        {
            CollectionAssert.AreEqual(new[] { RoomType.Start }, RoomTypeAssigner.Assign(1, Chain, 0, 3, 3, new Random(1)));
            RoomType[] two = RoomTypeAssigner.Assign(2, new List<(int, int)> { (0, 1) }, 0, 3, 3, new Random(1));
            CollectionAssert.AreEqual(new[] { RoomType.Start, RoomType.Boss }, two);
        }

        [Test]
        public void DisconnectedRooms_StillGetABoss()
        {
            RoomType[] types = RoomTypeAssigner.Assign(3, new List<(int, int)>(), 0, 0, 0, new Random(1));
            Assert.AreEqual(1, types.Count(t => t == RoomType.Boss));
        }
    }
}
