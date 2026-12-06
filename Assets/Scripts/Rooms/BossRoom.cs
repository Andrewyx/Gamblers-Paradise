using FishNet.Object;
using GamblersParadise.Bosses;
using GamblersParadise.Enemies;
using GamblersParadise.Player;
using GamblersParadise.UI;
using UnityEngine;

namespace GamblersParadise.Rooms
{
    /// <summary>
    /// The boss chamber. Starts the fight once enough combat rooms are cleared; when the boss dies
    /// the floor is complete and the exit appears.
    /// </summary>
    public class BossRoom : RoomController
    {
        private float _gateMessageCooldown;

        public override string Objective
        {
            get
            {
                if (State == RoomState.Active) return "Defeat the boss";
                if (State == RoomState.Cleared) return "Use the exit to descend";
                return "The boss waits here";
            }
        }

        private void LateUpdate()
        {
            if (_gateMessageCooldown > 0f) _gateMessageCooldown -= Time.deltaTime;
        }

        protected override void OnPlayerEntered(PlayerCharacter player)
        {
            int remaining = Floor.CombatRoomsNeededForBoss - Floor.ClearedCombatRooms;
            if (remaining > 0)
            {
                if (_gateMessageCooldown <= 0f)
                {
                    _gateMessageCooldown = 5f;
                    AnnounceRpc($"The House isn't ready for you. Clear {remaining} more room{(remaining == 1 ? "" : "s")}.");
                }
                return;
            }
            Activate();
        }

        protected override void OnActivated()
        {
            BossDefinition boss = Floor.PickBoss();
            if (boss == null || boss.prefab == null)
            {
                Debug.LogWarning("Boss room has no boss to spawn; completing the floor.", this);
                MarkCleared();
                return;
            }

            if (!Floor.TryFindFloorNear(Data.FloorCenter, out Vector3 point)) point = Data.FloorCenter;
            EnemyController spawned = Floor.SpawnEnemy(boss, point, beforeSpawn: e =>
            {
                var controller = e.GetComponent<BossController>();
                if (controller != null) controller.Arena = Data;
            });
            if (spawned == null)
            {
                MarkCleared();
                return;
            }
            spawned.Killed += _ => MarkCleared();
            AnnounceRpc($"{boss.title} takes a seat at the table!");
        }

        protected override void OnCleared() => Floor.CompleteFloor(this);

        [ObserversRpc]
        private void AnnounceRpc(string message) => Toasts.Show(message, 4f);
    }
}
