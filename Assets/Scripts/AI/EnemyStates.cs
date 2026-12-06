using GamblersParadise.Abilities;
using UnityEngine;

namespace GamblersParadise.Enemies
{
    /// <summary>One AI behaviour. States switch with <see cref="EnemyBrain.ChangeState"/>.</summary>
    public abstract class EnemyState
    {
        public virtual void Enter(EnemyBrain brain) { }
        public abstract void Tick(EnemyBrain brain, float deltaTime);
        public virtual void Exit(EnemyBrain brain) { }
    }

    /// <summary>Waits until a player is within aggro range.</summary>
    public class IdleState : EnemyState
    {
        private float _scanTimer;

        public override void Enter(EnemyBrain brain) => brain.Stop();

        public override void Tick(EnemyBrain brain, float deltaTime)
        {
            _scanTimer -= deltaTime;
            if (_scanTimer > 0f) return;
            _scanTimer = 0.4f;

            brain.Target = brain.FindNearestTarget(brain.Definition.aggroRange);
            if (brain.Target != null) brain.ChangeState(new ChaseState());
        }
    }

    /// <summary>Moves toward the target (melee) or to a firing distance (ranged).</summary>
    public class ChaseState : EnemyState
    {
        private const float RepathInterval = 0.25f;
        private float _repathTimer;

        public override void Tick(EnemyBrain brain, float deltaTime)
        {
            if (!brain.TargetValid)
            {
                brain.ChangeState(new IdleState());
                return;
            }

            // Switch to a closer player if one shows up.
            var nearest = brain.FindNearestTarget(brain.Definition.aggroRange);
            if (nearest != null) brain.Target = nearest;

            float distance = brain.DistanceTo(brain.Target);
            if (distance <= brain.Definition.attackRange && brain.CanSee(brain.Target))
            {
                brain.ChangeState(new AttackState());
                return;
            }

            brain.FaceMovement(deltaTime);
            _repathTimer -= deltaTime;
            if (_repathTimer > 0f) return;
            _repathTimer = RepathInterval;
            brain.MoveTo(brain.Target.transform.position);
        }
    }

    /// <summary>Faces the target and uses abilities. Ranged enemies hold position; melee keep closing in.</summary>
    public class AttackState : EnemyState
    {
        private const float LeaveRangeFactor = 1.25f;
        private float _sightTimer;
        private bool _canSee = true;

        public override void Enter(EnemyBrain brain)
        {
            if (brain.Definition.archetype == EnemyArchetype.Ranged) brain.Stop();
        }

        public override void Tick(EnemyBrain brain, float deltaTime)
        {
            if (!brain.TargetValid)
            {
                brain.ChangeState(new IdleState());
                return;
            }

            EnemyDefinition def = brain.Definition;
            float distance = brain.DistanceTo(brain.Target);

            _sightTimer -= deltaTime;
            if (_sightTimer <= 0f)
            {
                _sightTimer = 0.2f;
                _canSee = brain.CanSee(brain.Target);
            }

            if (distance > def.attackRange * LeaveRangeFactor || !_canSee)
            {
                brain.ChangeState(new ChaseState());
                return;
            }

            if (def.archetype == EnemyArchetype.Melee)
                brain.MoveTo(brain.Target.transform.position);
            else if (def.preferredDistance > 0f && distance > def.preferredDistance)
                brain.MoveTo(brain.Target.transform.position);
            else
                brain.Stop();

            brain.FaceTowards(brain.Target.transform.position, deltaTime);
            if (def.special != null && distance <= def.specialRange) brain.TryUse(AbilitySlot.Special, brain.Target);
            brain.TryUse(AbilitySlot.Primary, brain.Target);
        }
    }
}
