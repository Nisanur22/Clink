// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Berk.
// AI-assisted: Claude (Anthropic), 2026-12-19 (Hunch state: after an empty search the robot checks the spot the
// hunch model suggests, then returns). Reviewed by: Bünyamin.
// Pure C# finite state machine for the Listener robot (GDD section 5).
// No Unity components here, so every transition can be unit-tested.
using System;
using Clink.Sound;
using UnityEngine;

namespace Clink.Robot
{
    // Hunch added 19 Dec 2026 at the end so saved values keep their meaning.
    public enum RobotState { Patrol, Investigate, Capture, ReturnToPatrol, Hunch }

    public class RobotStateMachine
    {
        public float reactionDelay = 0.5f;
        public float searchWait = 3.5f;
        public float stuckTimeout = 3f;
        /// <summary>How long the robot looks around at its hunch spot.</summary>
        public float hunchWait = 2f;

        public RobotState State { get; private set; } = RobotState.Patrol;
        /// <summary>Where the robot investigates (valid in Investigate).</summary>
        public Vector3 InvestigateTarget { get; private set; }
        /// <summary>True once it reached the sound and is looking around.</summary>
        public bool IsSearching { get; private set; }
        public bool HasPendingSound => hasPending;
        public SoundEvent LastHeard { get; private set; }

        public event Action<RobotState, RobotState> StateChanged;
        /// <summary>The robot reached a noise and starts looking around (the moment it asks for a hunch).</summary>
        public event Action SearchStarted;

        /// <summary>A hunch is waiting to be used when the current search ends.</summary>
        public bool HasHunch => hasHunch;
        public Vector3 HunchPoint => hunchPoint;
        bool hasHunch;
        Vector3 hunchPoint;

        bool hasPending;
        SoundEvent pending;
        float pendingReadyTime;
        float searchEndTime;
        float stuckTime;

        public void Reset()
        {
            hasPending = false;
            hasHunch = false;
            IsSearching = false;
            stuckTime = 0f;
            SetState(RobotState.Patrol);
        }

        /// <summary>Call when a sound reaches this robot (already range-checked).</summary>
        public void HearSound(SoundEvent e, float now)
        {
            if (State == RobotState.Capture) return;
            if (!hasPending)
            {
                pending = e;
                hasPending = true;
                pendingReadyTime = now + reactionDelay;
            }
            else if (SoundMath.IsBetter(e, pending))
            {
                pending = e; // keep the original reaction time: several sounds at once -> loudest, then latest
            }
        }

        /// <summary>The robot physically touched the player.</summary>
        public void TouchPlayer()
        {
            if (State == RobotState.Capture) return;
            hasPending = false;
            hasHunch = false;
            SetState(RobotState.Capture);
        }

        /// <summary>
        /// Offer the spot to check after the current search (only while searching a noise, and only once per noise).
        /// The caller has already checked the point (HunchFeatures.Check + NavMesh).
        /// </summary>
        public bool OfferHunch(Vector3 point)
        {
            if (State != RobotState.Investigate) return false;
            hasHunch = true;
            hunchPoint = point;
            return true;
        }

        /// <param name="arrived">The agent reached its current destination.</param>
        /// <param name="madeProgress">The agent moved meaningfully this frame (or has arrived).</param>
        public void Tick(float now, float dt, bool arrived, bool madeProgress)
        {
            if (State == RobotState.Capture) return;

            if (hasPending && now >= pendingReadyTime)
            {
                hasPending = false;
                hasHunch = false; // a new noise replaces any hunch about the old one
                LastHeard = pending;
                InvestigateTarget = pending.position;
                IsSearching = false;
                stuckTime = 0f;
                SetState(RobotState.Investigate, force: true);
                return;
            }

            switch (State)
            {
                case RobotState.Investigate:
                case RobotState.Hunch:
                    if (!IsSearching)
                    {
                        if (arrived)
                        {
                            IsSearching = true;
                            searchEndTime = now + (State == RobotState.Hunch ? hunchWait : searchWait);
                            if (State == RobotState.Investigate) SearchStarted?.Invoke();
                        }
                        else if (!madeProgress)
                        {
                            stuckTime += dt;
                            if (stuckTime >= stuckTimeout) GoReturn();
                        }
                        else
                        {
                            stuckTime = 0f;
                        }
                    }
                    else if (now >= searchEndTime)
                    {
                        if (State == RobotState.Investigate && hasHunch)
                        {
                            hasHunch = false;
                            InvestigateTarget = hunchPoint;
                            IsSearching = false;
                            stuckTime = 0f;
                            SetState(RobotState.Hunch);
                        }
                        else GoReturn();
                    }
                    break;

                case RobotState.ReturnToPatrol:
                    if (arrived) SetState(RobotState.Patrol);
                    break;
            }
        }

        void GoReturn()
        {
            IsSearching = false;
            hasHunch = false;
            stuckTime = 0f;
            SetState(RobotState.ReturnToPatrol);
        }

        void SetState(RobotState next, bool force = false)
        {
            if (State == next && !force) return;
            var prev = State;
            State = next;
            StateChanged?.Invoke(prev, next);
        }
    }
}
