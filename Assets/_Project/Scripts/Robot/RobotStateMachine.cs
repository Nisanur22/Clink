// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Berk.
// Pure C# finite state machine for the Listener robot (GDD section 5).
// No Unity components here, so every transition can be unit-tested.
using System;
using Clink.Sound;
using UnityEngine;

namespace Clink.Robot
{
    public enum RobotState { Patrol, Investigate, Capture, ReturnToPatrol }

    public class RobotStateMachine
    {
        public float reactionDelay = 0.5f;
        public float searchWait = 3.5f;
        public float stuckTimeout = 3f;

        public RobotState State { get; private set; } = RobotState.Patrol;
        /// <summary>Where the robot investigates (valid in Investigate).</summary>
        public Vector3 InvestigateTarget { get; private set; }
        /// <summary>True once it reached the sound and is looking around.</summary>
        public bool IsSearching { get; private set; }
        public bool HasPendingSound => hasPending;
        public SoundEvent LastHeard { get; private set; }

        public event Action<RobotState, RobotState> StateChanged;

        bool hasPending;
        SoundEvent pending;
        float pendingReadyTime;
        float searchEndTime;
        float stuckTime;

        public void Reset()
        {
            hasPending = false;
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
            SetState(RobotState.Capture);
        }

        /// <param name="arrived">The agent reached its current destination.</param>
        /// <param name="madeProgress">The agent moved meaningfully this frame (or has arrived).</param>
        public void Tick(float now, float dt, bool arrived, bool madeProgress)
        {
            if (State == RobotState.Capture) return;

            if (hasPending && now >= pendingReadyTime)
            {
                hasPending = false;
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
                    if (!IsSearching)
                    {
                        if (arrived)
                        {
                            IsSearching = true;
                            searchEndTime = now + searchWait;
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
                        GoReturn();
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
