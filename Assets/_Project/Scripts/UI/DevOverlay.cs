// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Özge (playtests).
// AI-assisted: Claude (Anthropic), 2026-12-19 (robot hunch measurements: response time, memory, counts). Reviewed by: Bünyamin.
// F1 in the Editor or a development build: robot states and player speed, for playtests and balancing.
using Clink.Player;
using Clink.Robot;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Clink.UI
{
    public class DevOverlay : MonoBehaviour
    {
        bool show;
        PlayerController player;

        void Start() { player = FindAnyObjectByType<PlayerController>(); }

        void Update()
        {
            if (!(Application.isEditor || Debug.isDebugBuild)) return;
            if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame) show = !show;
        }

        void OnGUI()
        {
            if (!show) return;
            GUILayout.BeginArea(new Rect(20, 120, 760, 460), GUI.skin.box);
            if (player != null) GUILayout.Label($"Player speed {player.CurrentSpeed:0.0} m/s  sneaking={player.IsSneaking}  footsteps={player.FootstepsEmitted}");
            foreach (var r in RobotBrain.All)
                GUILayout.Label($"{r.name} (room {r.roomIndex}): {r.State}  last heard {r.Machine.LastHeard.type} r={r.Machine.LastHeard.radius:0}  hunch: {r.LastHunchSource} {r.LastHunchNote}");
            // measurements for the report (requirement A7)
            GUILayout.Label(HunchModel.Summary());
            GUILayout.Label($"hunches: model {RobotBrain.HunchesFromModel}, rule {RobotBrain.HunchesFromFallback}, refused {RobotBrain.HunchesRefused}, none {RobotBrain.HunchesNone}");
            GUILayout.EndArea();
        }
    }
}
