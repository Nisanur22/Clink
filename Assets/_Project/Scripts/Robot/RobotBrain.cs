// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Berk.
// Drives a NavMeshAgent from RobotStateMachine. The robot is blind: it only reacts to SoundEventBus.
// AI-assisted: Claude (Anthropic), 2026-12-19 (robot hunch: when a search finds nothing, the hunch neural network
// suggests where the player went; the code checks the answer before the robot walks there). Reviewed by: Bünyamin.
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

        // ---- robot hunch (AI feature) ----
        /// <summary>True from asking the model until its answer arrives (the robot shows "?..").</summary>
        public bool IsThinking { get; private set; }
        /// <summary>Where the last accepted hunch came from (model, fallback rule) and where it points.</summary>
        public HunchSource LastHunchSource { get; private set; }
        public Vector3 LastHunchPoint { get; private set; }
        public string LastHunchNote { get; private set; } = "";
        public static int HunchesFromModel, HunchesFromFallback, HunchesRefused, HunchesNone;
        int hunchToken;
        Vector3 cameFrom;
        readonly float[] features = new float[HunchFeatures.InputSize];
        // data recording (HunchRecorder): label = where the player is when the search would end
        bool labelPending;
        float labelTime;
        Vector3 labelNoise;
        readonly float[] labelFeatures = new float[HunchFeatures.InputSize];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetHunchCounters() { HunchesFromModel = HunchesFromFallback = HunchesRefused = HunchesNone = 0; }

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
                stuckTimeout = tuning.stuckTimeout,
                hunchWait = tuning.hunchWait
            };
            Machine.StateChanged += HandleStateChanged;
            Machine.SearchStarted += OnSearchStarted;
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
            if (labelPending && Time.time >= labelTime) RecordLabel();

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
                    cameFrom = transform.position;
                    hunchToken++; // an answer about an older noise is ignored
                    IsThinking = false;
                    SetDestinationSafe(Machine.InvestigateTarget);
                    break;
                case RobotState.Hunch:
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

        // ---------- robot hunch ----------

        void OnSearchStarted()
        {
            Vector3 noise = Machine.InvestigateTarget;
            bool lureWasPlayer = PlayerNoiseMemory.IsPlayerSound(Machine.LastHeard.type);
            HunchFeatures.Build(noise, cameFrom, lureWasPlayer, PlayerNoiseMemory.Recent, Time.time, features);

            if (HunchRecorder.Enabled)
            {
                Array.Copy(features, labelFeatures, features.Length);
                labelNoise = noise;
                labelTime = Time.time + tuning.searchWait;
                labelPending = true;
            }
            if (!tuning.useHunches || !HunchModel.HunchesEnabled) return;

            int token = ++hunchToken;
            IsThinking = true;
            HunchModel.Predict((float[])features.Clone(), answer => OnHunchAnswer(token, noise, answer));
        }

        void OnHunchAnswer(int token, Vector3 noise, float[] answer)
        {
            if (this == null || token != hunchToken) return; // robot gone, reset, or already after another noise
            IsThinking = false;
            if (Machine.State != RobotState.Investigate) return;

            // 1) the model's answer, if the code accepts it
            if (answer != null)
            {
                if (HunchFeatures.Check(noise, answer[0], answer[1], out var p, out var why) && Reachable(p, out var onMesh))
                {
                    Accept(onMesh, HunchSource.Model, "model");
                    return;
                }
                HunchesRefused++;
                LastHunchNote = "model answer refused: " + (why.Length > 0 ? why : "no path there");
            }
            // 2) the simple rule (also used when there is no model at all)
            if (HunchFeatures.Fallback(noise, PlayerNoiseMemory.Recent, Time.time, out var f) && Reachable(f, out var fOnMesh))
            {
                Accept(fOnMesh, HunchSource.Fallback, "rule");
                return;
            }
            HunchesNone++;
            LastHunchSource = HunchSource.None;
        }

        void Accept(Vector3 point, HunchSource source, string note)
        {
            if (!Machine.OfferHunch(point)) return;
            LastHunchSource = source;
            LastHunchPoint = point;
            LastHunchNote = note;
            if (source == HunchSource.Model) HunchesFromModel++; else HunchesFromFallback++;
        }

        /// <summary>The code decides: the hunch must be on the NavMesh, reachable, and a short walk away.</summary>
        bool Reachable(Vector3 p, out Vector3 onMesh)
        {
            onMesh = p;
            if (!agent.isOnNavMesh) return false;
            if (!NavMesh.SamplePosition(p, out var hit, 2f, NavMesh.AllAreas)) return false;
            var path = new NavMeshPath();
            if (!agent.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete) return false;
            float len = 0f;
            for (int i = 1; i < path.corners.Length; i++) len += Vector3.Distance(path.corners[i - 1], path.corners[i]);
            if (len > 20f) return false;
            onMesh = hit.position;
            return true;
        }

        void RecordLabel()
        {
            labelPending = false;
            if (player == null) return;
            HunchRecorder.Add(labelFeatures, labelNoise, player.position, roomIndex, HunchRecorder.CurrentSeed);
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
            hunchToken++;
            IsThinking = false;
            labelPending = false;
            waypointIndex = 0;
            lastPosition = startPosition;
            Machine.Reset();
            agent.isStopped = false;
            agent.speed = tuning.patrolSpeed;
            GoToWaypoint(0);
        }
    }
}
