using System;
using GamblersParadise.Bosses;
using GamblersParadise.Cards;
using GamblersParadise.Combat;
using GamblersParadise.Enemies;
using GamblersParadise.Player;
using GamblersParadise.Rooms;
using UnityEngine;

namespace GamblersParadise.Events
{
    /// <summary>
    /// Server-side game event bus. Systems raise events here; anything else (future "on kill" or
    /// "on room clear" cards, achievements, analytics) can subscribe without the raiser knowing.
    /// </summary>
    public static class GameEvents
    {
        public static event Action<EnemyController, DamageInfo> EnemyKilled;
        public static event Action<RoomController> RoomActivated;
        public static event Action<RoomController> RoomCleared;
        public static event Action<PlayerCharacter, TarotCardDefinition> CardTaken;
        public static event Action<PlayerCharacter, int> PlayerLeveledUp;
        public static event Action<PlayerCharacter> PlayerDowned;
        public static event Action<BossController, int> BossPhaseChanged;
        public static event Action<BossController> BossDefeated;
        public static event Action<int> FloorStarted;
        public static event Action<int> FloorCompleted;

        // Domain reload may be disabled: drop subscribers left over from the previous play session.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            EnemyKilled = null;
            RoomActivated = null;
            RoomCleared = null;
            CardTaken = null;
            PlayerLeveledUp = null;
            PlayerDowned = null;
            BossPhaseChanged = null;
            BossDefeated = null;
            FloorStarted = null;
            FloorCompleted = null;
        }

        public static void RaiseEnemyKilled(EnemyController enemy, DamageInfo info) => EnemyKilled?.Invoke(enemy, info);
        public static void RaiseRoomActivated(RoomController room) => RoomActivated?.Invoke(room);
        public static void RaiseRoomCleared(RoomController room) => RoomCleared?.Invoke(room);
        public static void RaiseCardTaken(PlayerCharacter player, TarotCardDefinition card) => CardTaken?.Invoke(player, card);
        public static void RaisePlayerLeveledUp(PlayerCharacter player, int level) => PlayerLeveledUp?.Invoke(player, level);
        public static void RaisePlayerDowned(PlayerCharacter player) => PlayerDowned?.Invoke(player);
        public static void RaiseBossPhaseChanged(BossController boss, int phase) => BossPhaseChanged?.Invoke(boss, phase);
        public static void RaiseBossDefeated(BossController boss) => BossDefeated?.Invoke(boss);
        public static void RaiseFloorStarted(int floor) => FloorStarted?.Invoke(floor);
        public static void RaiseFloorCompleted(int floor) => FloorCompleted?.Invoke(floor);
    }
}
