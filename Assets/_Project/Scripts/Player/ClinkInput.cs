// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Bünyamin.
// Input System actions for the controls in GDD section 3, defined in code so no generated asset is needed.
using UnityEngine.InputSystem;

namespace Clink.Player
{
    public class ClinkInput : System.IDisposable
    {
        public readonly InputAction Move = new InputAction("Move", InputActionType.Value);
        public readonly InputAction Look = new InputAction("Look", InputActionType.Value, "<Mouse>/delta");
        public readonly InputAction Sneak = new InputAction("Sneak", InputActionType.Button, "<Keyboard>/leftShift");
        public readonly InputAction Interact = new InputAction("Interact", InputActionType.Button, "<Keyboard>/e");
        public readonly InputAction Throw = new InputAction("Throw", InputActionType.Button, "<Mouse>/leftButton");
        public readonly InputAction Restart = new InputAction("Restart", InputActionType.Button, "<Keyboard>/r");
        public readonly InputAction Pause = new InputAction("Pause", InputActionType.Button, "<Keyboard>/escape");

        public ClinkInput()
        {
            Move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
        }

        public void Enable()
        {
            Move.Enable(); Look.Enable(); Sneak.Enable(); Interact.Enable(); Throw.Enable(); Restart.Enable(); Pause.Enable();
        }

        public void Disable()
        {
            Move.Disable(); Look.Disable(); Sneak.Disable(); Interact.Disable(); Throw.Disable(); Restart.Disable(); Pause.Disable();
        }

        public void Dispose()
        {
            Move.Dispose(); Look.Dispose(); Sneak.Dispose(); Interact.Dispose(); Throw.Dispose(); Restart.Dispose(); Pause.Dispose();
        }
    }
}
