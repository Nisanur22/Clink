// AI-assisted: Claude (Anthropic), 2026-12-19. Reviewed by: Özge Ceren (level), Bünyamin (gameplay).
// Room 5 vault lever. E opens the vault door for a few seconds, but the clank is so loud that every robot
// in the room comes to look at the lever. Pull it, then get to the vault by another way before it shuts.
using Clink.Core;
using Clink.Player;
using Clink.Sound;
using UnityEngine;

namespace Clink.Puzzle
{
    public class NoiseLever : MonoBehaviour, IInteractable
    {
        public Door vaultDoor;
        [Tooltip("Rotates when pulled (local X axis).")]
        public Transform handle;
        [Tooltip("Seconds the vault stays open. It will not shut on the player (the door's hold area).")]
        public float openSeconds = 14f;
        [Tooltip("Hearing radius of the clank. Big on purpose: it is the trade-off.")]
        public float noiseRadius = 16f;
        public float cooldown = 2f;
        public AudioClip pullClip;
        [Range(0f, 1f)] public float pullVolume = 0.9f;
        [Tooltip("Lamp on the lever: red = ready, amber = vault open.")]
        public Renderer lamp;

        public int Pulls { get; private set; }
        public bool TimerRunning => closeAt > 0f;
        public float SecondsLeft => TimerRunning ? Mathf.Max(0f, closeAt - Time.time) : 0f;

        float closeAt = -1f;
        float readyAt;
        float angle;
        MaterialPropertyBlock mpb;
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        public string Prompt
        {
            get
            {
                if (vaultDoor == null || vaultDoor.IsOpen || TimerRunning || Time.time < readyAt) return "";
                return "E – Pull the vault lever (loud!)";
            }
        }

        public void Interact(PlayerInventory inventory)
        {
            if (vaultDoor == null || vaultDoor.IsOpen || TimerRunning || Time.time < readyAt) return;
            Pulls++;
            vaultDoor.SetOpen(true);
            closeAt = Time.time + openSeconds;
            readyAt = Time.time + cooldown;
            SoundEventBus.Emit(transform.position + Vector3.up, noiseRadius, SoundType.Lever);
            SfxPlayer.PlayAt(pullClip, transform.position + Vector3.up, pullVolume, 0f);
        }

        /// <summary>Back to the start state (respawn in Room 5).</summary>
        public void ResetLever()
        {
            closeAt = -1f;
            if (vaultDoor != null) vaultDoor.SetOpen(false);
        }

        void Update()
        {
            if (TimerRunning && Time.time >= closeAt)
            {
                closeAt = -1f;
                if (vaultDoor != null) vaultDoor.SetOpen(false);
            }
            bool down = TimerRunning || (vaultDoor != null && vaultDoor.IsOpen);
            angle = Mathf.MoveTowards(angle, down ? 55f : -35f, Time.deltaTime * 400f);
            if (handle != null) handle.localRotation = Quaternion.Euler(angle, 0f, 0f);
            if (lamp != null)
            {
                if (mpb == null) mpb = new MaterialPropertyBlock();
                // ready: slow red pulse so it reads as "use me"; open: amber blink that speeds up as time runs out
                Color c;
                if (TimerRunning)
                {
                    float rate = SecondsLeft < 4f ? 10f : 4f;
                    c = new Color(1f, 0.6f, 0.1f) * (Mathf.Sin(Time.time * rate) > 0f ? 3f : 0.6f);
                }
                else c = new Color(1f, 0.12f, 0.08f) * (1.2f + 0.8f * Mathf.Sin(Time.time * 2.5f));
                lamp.GetPropertyBlock(mpb);
                mpb.SetColor(EmissionId, c);
                mpb.SetColor(BaseColorId, new Color(Mathf.Min(1f, c.r), Mathf.Min(1f, c.g), Mathf.Min(1f, c.b)));
                lamp.SetPropertyBlock(mpb);
            }
        }
    }
}
