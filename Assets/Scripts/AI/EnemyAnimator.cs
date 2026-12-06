using GamblersParadise.Abilities;
using UnityEngine;

namespace GamblersParadise.Enemies
{
    /// <summary>
    /// Drives a locomotion Animator from how fast the body actually moves, so it works the same on
    /// the server and on clients (where position comes from NetworkTransform).
    /// </summary>
    public class EnemyAnimator : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [Tooltip("Float parameter set to forward speed in m/s divided by Run Speed (0 = idle, 1 = run).")]
        [SerializeField] private string forwardParameter = "Vert";
        [SerializeField] private string speedParameter = "Speed";
        [SerializeField] private float runSpeed = 6f;
        [SerializeField] private float damping = 0.1f;
        [Tooltip("Optional trigger fired when the enemy uses an ability.")]
        [SerializeField] private string attackTrigger = "";
        [Tooltip("Lunge forward this far when attacking, as cheap feedback when there is no attack animation.")]
        [SerializeField] private float attackLunge = 0.25f;
        [SerializeField] private Transform lungeTarget;

        private Vector3 _lastPosition;
        private int _forwardHash, _speedHash, _attackHash;
        private float _lungeTime;
        private Vector3 _lungeRest;

        private void Awake()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>();
            _forwardHash = Animator.StringToHash(forwardParameter);
            _speedHash = Animator.StringToHash(speedParameter);
            _attackHash = string.IsNullOrEmpty(attackTrigger) ? 0 : Animator.StringToHash(attackTrigger);
            if (lungeTarget == null && animator != null) lungeTarget = animator.transform;
            if (lungeTarget != null) _lungeRest = lungeTarget.localPosition;
            _lastPosition = transform.position;

            var abilities = GetComponent<AbilityController>();
            if (abilities != null) abilities.AbilityUsed += _ => OnAttack();
        }

        private void Update()
        {
            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            Vector3 velocity = (transform.position - _lastPosition) / dt;
            _lastPosition = transform.position;

            if (animator != null && animator.runtimeAnimatorController != null)
            {
                float forward = Vector3.Dot(velocity, transform.forward) / runSpeed;
                if (HasParameter(_forwardHash)) animator.SetFloat(_forwardHash, Mathf.Clamp(forward, -1f, 1f), damping, dt);
                if (HasParameter(_speedHash)) animator.SetFloat(_speedHash, velocity.magnitude / runSpeed, damping, dt);
            }

            if (lungeTarget != null && _lungeTime > 0f)
            {
                _lungeTime -= dt;
                float t = Mathf.Sin(Mathf.Clamp01(1f - _lungeTime / 0.2f) * Mathf.PI);
                lungeTarget.localPosition = _lungeRest + Vector3.forward * (attackLunge * t);
            }
        }

        private void OnAttack()
        {
            if (_attackHash != 0 && animator != null && HasParameter(_attackHash)) animator.SetTrigger(_attackHash);
            if (attackLunge > 0f) _lungeTime = 0.2f;
        }

        private bool HasParameter(int hash)
        {
            if (animator == null) return false;
            foreach (AnimatorControllerParameter p in animator.parameters)
                if (p.nameHash == hash) return true;
            return false;
        }
    }
}
