using FishNet.Object;
using UnityEngine;

namespace GamblersParadise.Combat
{
    public enum Team
    {
        Players = 0,
        Enemies = 1,
        /// <summary>Objects players can hit but enemies ignore, e.g. boss puzzle targets.</summary>
        Neutral = 2,
    }

    public static class TeamRules
    {
        public static bool CanDamage(Team attacker, Team victim)
        {
            if (attacker == victim) return false;
            if (attacker == Team.Enemies && victim == Team.Neutral) return false;
            return true;
        }
    }

    /// <summary>Everything about one hit. Created on the server.</summary>
    public struct DamageInfo
    {
        public float Amount;
        public bool IsCrit;
        public Team AttackerTeam;
        public NetworkObject Attacker;
        public Vector3 Point;

        public DamageInfo(float amount, Team attackerTeam, NetworkObject attacker, Vector3 point, bool isCrit = false)
        {
            Amount = amount;
            AttackerTeam = attackerTeam;
            Attacker = attacker;
            Point = point;
            IsCrit = isCrit;
        }
    }

    public interface IDamageable
    {
        Team Team { get; }
        bool IsAlive { get; }
        /// <summary>Server only.</summary>
        void ApplyDamage(DamageInfo info);
    }

    /// <summary>
    /// Lets other components block or change incoming damage, e.g. a boss shield that holds until
    /// a puzzle is solved. Return false to block the hit entirely.
    /// </summary>
    public interface IDamageFilter
    {
        bool Filter(ref DamageInfo info);
    }
}
