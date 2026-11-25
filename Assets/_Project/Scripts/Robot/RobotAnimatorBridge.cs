// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Berk.
// Feeds the Robot Sphere animator (parameters Open_Anim, Walk_Anim, Roll_Anim) from the NavMeshAgent,
// and puts the opened robot's feet on the floor (the model's rest pose is the closed ball).
using System.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace Clink.Robot
{
    public class RobotAnimatorBridge : MonoBehaviour
    {
        public Animator animator;
        [Tooltip("The visual model under this object; it is moved up/down so the lowest part touches the floor.")]
        public Transform model;
        public bool snapToGround = true;

        NavMeshAgent agent;
        static readonly int Walk = Animator.StringToHash("Walk_Anim");
        static readonly int Open = Animator.StringToHash("Open_Anim");
        static readonly int Roll = Animator.StringToHash("Roll_Anim");

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (model == null && animator != null) model = animator.transform;
        }

        void Start()
        {
            if (animator == null) return;
            animator.applyRootMotion = false; // the NavMeshAgent moves the robot, not the animation
            animator.SetBool(Open, true);
            animator.SetBool(Roll, false);
            if (snapToGround) StartCoroutine(SnapWhenOpen());
        }

        IEnumerator SnapWhenOpen()
        {
            animator.Update(2.0f); // fast-forward the closed -> open transition
            yield return null;
            GroundNow();
        }

        /// <summary>Moves the model so its lowest renderer point sits on this object's pivot (the floor).</summary>
        public void GroundNow()
        {
            if (model == null) return;
            var rs = model.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return;
            float minY = float.MaxValue;
            foreach (var r in rs) minY = Mathf.Min(minY, r.bounds.min.y);
            float delta = minY - transform.position.y;
            if (Mathf.Abs(delta) < 1.5f) model.position -= Vector3.up * delta;
        }

        void Update()
        {
            if (animator == null || agent == null) return;
            animator.SetBool(Walk, agent.velocity.sqrMagnitude > 0.04f);
        }
    }
}
