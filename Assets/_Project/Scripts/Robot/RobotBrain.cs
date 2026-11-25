// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Berk.
// Drives a NavMeshAgent from RobotStateMachine. The robot is blind: it only reacts to SoundEventBus.
using System;
using System.Collections.Generic;
using Clink.Core;
using Clink.Sound;
using UnityEngine;
using UnityEngine.AI;

namespace Clink.Robot
{
    [RequireComponent(typeof(NavMeshAgent))]
    public class RobotBrain : MonoBehaviour
    {
        public static readonly List<RobotBrain> All = new List<RobotBrain>();

        [Tooltip("Waypoints this robot patrols in a loop.")]
        public PatrolRoute route;
        [Tooltip("Room this robot belongs to (1-3). Used by checkpoints to reset the right robot.")]
        public int roomIndex = 1;

        public RobotStateMachine Machine { get; private set; }
        public RobotState State => Machine.State;
        public event Action<RobotState, RobotState> OnStateChanged;

        NavMeshAgent agent;
        GameTuning tuning;
        int waypointIndex;
        Vector3 startPosition;
        Quaternion startRotation;
        Vector3 lastPosition;
        Transform player;

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            tuning = GameTuning.Get();
            Machine = new RobotStateMachine
            {
                reactionDelay = tuning.reactionDelay,
                searchWait = tuning.searchWait,
                stuckTimeout = tuning.stuckTimeout
            };
            Machine.StateChanged += HandleStateChanged;
            startPosition = transform.position;
            startRotation = transform.rotation;
        }

        void OnEnable()
        {
            All.Add(this);
            SoundEventBus.OnSound += OnSound;
        }

        void OnDisable()
        {
            All.Remove(this);
            SoundEventBus.OnSound -= OnSound;
        }

        void Start()
        {
            var p = GameObject.FindWithTag("Player");
            if (p != null) player = p.transform;
            agent.speed = tuning.patrolSpeed;
            waypointIndex = 0;
            GoToWaypoint(waypointIndex);
            lastPosition = transform.position;
        }

        void OnSound(SoundEvent e)
        {
            if (!isActiveAndEnabled) return;
            if (SoundMath.CanHear(transform.position, e)) Machine.HearSound(e, Time.time);
        }

        void Update()
        {
            if (!agent.isOnNavMesh) return;

            bool arrived = !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.25f;
            float moved = (transform.position - lastPosition).magnitude;
            bool progress = arrived || moved > 0.15f * Time.deltaTime || agent.pathPending;
            lastPosition = transform.position;

            Machine.Tick(Time.time, Time.deltaTime, arrived, progress);

            if (Machine.State == RobotState.Patrol && arrived && route != null && route.Count > 0)
            {
                waypointIndex = (waypointIndex + 1) % route.Count;
                GoToWaypoint(waypointIndex);
            }

            CheckContact();
        }

        void CheckContact()
        {
            if (player == null || Machine.State == RobotState.Capture) return;
            Vector3 d = player.position - transform.position;
            float dy = Mathf.Abs(d.y);
            d.y = 0f;
            if (d.magnitude <= tuning.captureRadius && dy < 2f)
            {
                Machine.TouchPlayer();
            }
        }

        void HandleStateChanged(RobotState prev, RobotState next)
        {
            switch (next)
            {
                case RobotState.Patrol:
                    agent.isStopped = false;
                    agent.speed = tuning.patrolSpeed;
                    GoToWaypoint(waypointIndex);
                    break;
                case RobotState.Investigate:
                    agent.isStopped = false;
                    agent.speed = tuning.investigateSpeed;
                    SetDestinationSafe(Machine.InvestigateTarget);
                    break;
                case RobotState.ReturnToPatrol:
                    agent.isStopped = false;
                    agent.speed = tuning.patrolSpeed;
                    waypointIndex = route != null ? route.NearestIndex(transform.position) : 0;
                    GoToWaypoint(waypointIndex);
                    break;
                case RobotState.Capture:
                    if (agent.isOnNavMesh) agent.isStopped = true;
                    GameManager.Instance?.PlayerCaught(this);
                    break;
            }
            OnStateChanged?.Invoke(prev, next);
        }

        void GoToWaypoint(int i)
        {
            if (route == null || route.Count == 0) return;
            SetDestinationSafe(route.Get(i));
        }

        /// <summary>Goes to the nearest reachable point if the exact target is not on the NavMesh (GDD fallback).</summary>
        public void SetDestinationSafe(Vector3 target)
        {
            if (!agent.isOnNavMesh) return;
            Vector3 dest = target;
            if (NavMesh.SamplePosition(target, out var hit, 4f, NavMesh.AllAreas)) dest = hit.position;
            var path = new NavMeshPath();
            if (agent.CalculatePath(dest, path) && path.status != NavMeshPathStatus.PathInvalid)
            {
                if (path.status == NavMeshPathStatus.PathPartial && path.corners.Length > 0)
                    dest = path.corners[path.corners.Length - 1];
                agent.SetDestination(dest);
            }
            else
            {
                agent.SetDestination(transform.position); // nowhere to go: stand still, stuck timer will return it
            }
        }

        /// <summary>Back to the start of its route in Patrol (room reset after a capture).</summary>
        public void ResetRobot()
        {
            agent.Warp(startPosition);
            transform.rotation = startRotation;
            waypointIndex = 0;
            lastPosition = startPosition;
            Machine.Reset();
            agent.isStopped = false;
            agent.speed = tuning.patrolSpeed;
            GoToWaypoint(0);
        }
    }
}
