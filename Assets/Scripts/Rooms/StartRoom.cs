using System;
using System.Collections.Generic;
using FishNet.Object;
using GamblersParadise.Cards;
using GamblersParadise.Core;
using GamblersParadise.Enemies;
using GamblersParadise.Game;
using GamblersParadise.Loot;
using GamblersParadise.Player;
using GamblersParadise.UI;
using UnityEngine;

namespace GamblersParadise.Rooms
{
    /// <summary>Where players arrive. Nothing to do.</summary>
    public class StartRoom : RoomController
    {
        public override void OnSpawnedInFloor() => MarkCleared(false);
    }
}
