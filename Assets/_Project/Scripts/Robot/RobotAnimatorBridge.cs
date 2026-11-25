// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Berk.
// Feeds the Robot Sphere animator (parameters Open_Anim, Walk_Anim, Roll_Anim) from the NavMeshAgent.
using UnityEngine;
using UnityEngine.AI;

namespace Clink.Robot
{
    public class RobotAnimatorBridge : MonoBehaviour
    {
        public Animator animator;
        NavMeshAgent agent;
        static readonly int Walk = Animator.StringToHash("Walk_Anim");
        static readonly int Open = Animator.StringToHash("Open_Anim");
        static readonly int Roll = Animator.StringToHash("Roll_Anim");

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
        }

        void Start()
        {
            if (animator == null) return;
            animator.applyRootMotion = false; // the NavMeshAgent moves the robot, not the animation
            animator.SetBool(Open, true);
            animator.SetBool(Roll, false);
        }

        void Update()
        {
            if (animator == null || agent == null) return;
            animator.SetBool(Walk, agent.velocity.sqrMagnitude > 0.04f);
        }
    }
}
