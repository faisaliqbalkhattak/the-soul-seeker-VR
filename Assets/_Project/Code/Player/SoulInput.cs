using UnityEngine;
using UnityEngine.InputSystem;

namespace SoulSeeker
{
    /// Generic OpenXR bindings, so no headset brand is assumed.
    public class SoulInput : MonoBehaviour
    {
        public InputAction Attack { get; private set; }
        public InputAction Parry { get; private set; }
        public InputAction LeftTrigger { get; private set; }
        public InputAction LeftGrip { get; private set; }
        public InputAction WeaponPanel { get; private set; }
        public InputAction Pause { get; private set; }

        private void Awake()
        {
            Attack = Button("Attack", "<XRController>{RightHand}/{TriggerButton}");
            Parry = Button("Parry", "<XRController>{RightHand}/{GripButton}");
            LeftTrigger = Button("LeftTrigger", "<XRController>{LeftHand}/{TriggerButton}");
            LeftGrip = Button("LeftGrip", "<XRController>{LeftHand}/{GripButton}");
            WeaponPanel = Button("WeaponPanel", "<XRController>{LeftHand}/{SecondaryButton}");
            Pause = Button("Pause", "<XRController>{LeftHand}/{MenuButton}");
        }

        private static InputAction Button(string name, string path) =>
            new InputAction(name, InputActionType.Button, path);

        private void OnEnable() { foreach (var a in All()) a.Enable(); }
        private void OnDisable() { foreach (var a in All()) a.Disable(); }
        private void OnDestroy() { foreach (var a in All()) a.Dispose(); }

        private InputAction[] All() =>
            new[] { Attack, Parry, LeftTrigger, LeftGrip, WeaponPanel, Pause };
    }
}
