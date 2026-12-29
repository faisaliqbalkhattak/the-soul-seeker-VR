#if UNITY_EDITOR || UNITY_STANDALONE
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;

namespace SoulSeeker
{
    /// A headset and two controllers driven from script. The automated checks and the mouse and keyboard mode then use
    /// the same input path as a real headset, even with Unity in the background. Replaces the on-screen simulator.
    [DefaultExecutionOrder(-200)]
    public class VirtualRig : MonoBehaviour
    {
        public class Hand
        {
            public Vector3 position, home;                  // metres, relative to the body, y from the floor
            public Quaternion rotation = Quaternion.identity;
            public Vector2 stick;
            public bool trigger, grip, primary, secondary, menu;
        }

        public float headHeight = 1.65f;
        public Vector3 walked;                              // real steps in the room, relative to the play space
        public float yaw, pitch;                            // head direction in degrees, relative to the play space
        public readonly Hand left = new Hand { home = new Vector3(-0.2f, 1.28f, 0.36f) };
        public readonly Hand right = new Hand { home = new Vector3(0.2f, 1.28f, 0.36f) };

        private static VirtualRig _instance;
        private InputDevice _head, _left, _right;
        private PlayerRig _rig;
        private Comfort _comfort;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { _instance = null; Scripted = false; }

        /// An automated check is in control, so the mouse and keyboard stay out of it.
        public static bool Scripted { get; set; }

        public static VirtualRig Ensure()
        {
            if (_instance != null) return _instance;
            var go = new GameObject("Virtual rig");
            DontDestroyOnLoad(go);
            return _instance = go.AddComponent<VirtualRig>();
        }

        public void ReleaseAll()
        {
            foreach (var h in new[] { left, right }) { h.stick = Vector2.zero; h.trigger = h.grip = h.primary = h.secondary = h.menu = false; h.position = h.home; h.rotation = Quaternion.identity; }
        }

        private void OnEnable()
        {
            ReleaseAll();
            Connect();
            InputSystem.onAfterUpdate += Push;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDisable()
        {
            InputSystem.onAfterUpdate -= Push;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Disconnect();
        }

        /// Every scene brings its own simulator, whose fake controllers would replace ours.
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) { Disconnect(); Connect(); }

        private void Connect()
        {
            var simulator = GameObject.Find("XR Interaction Simulator");
            if (simulator != null) simulator.SetActive(false);
            _head = InputSystem.AddDevice("XRSimulatedHMD", "VirtualHead");
            _left = InputSystem.AddDevice("XRSimulatedController", "VirtualLeft");
            _right = InputSystem.AddDevice("XRSimulatedController", "VirtualRight");
            InputSystem.SetDeviceUsage(_left, UnityEngine.InputSystem.CommonUsages.LeftHand);
            InputSystem.SetDeviceUsage(_right, UnityEngine.InputSystem.CommonUsages.RightHand);
        }

        private void Disconnect() { InputSystem.RemoveDevice(_head); InputSystem.RemoveDevice(_left); InputSystem.RemoveDevice(_right); }

        /// Runs inside the game's own input update; at any other time an unfocused Game view would drop the values.
        private void Push()
        {
            if (InputState.currentUpdateType != InputUpdateType.Dynamic) return;
            // Without a real headset the rig adds a fixed eye height, so take it off again here, but keep the seated raise.
            if (_rig != PlayerRig.Instance) { _rig = PlayerRig.Instance; _comfort = _rig != null ? _rig.GetComponent<Comfort>() : null; }
            float offset = _rig != null ? _rig.head.parent.localPosition.y - (_comfort != null ? _comfort.Raise : 0f) : 0f;
            var look = Quaternion.Euler(pitch, yaw, 0f);
            var eye = new Vector3(0f, headHeight - offset, 0f) + walked;
            InputState.Change(_head, new XRSimulatedHMDState
            {
                isTracked = true, trackingState = 3, devicePosition = eye, deviceRotation = look, centerEyePosition = eye, centerEyeRotation = look,
                leftEyePosition = eye, leftEyeRotation = look, rightEyePosition = eye, rightEyeRotation = look
            });
            Feed(_left, left, offset); Feed(_right, right, offset);
        }

        private void Feed(InputDevice device, Hand h, float offset)
        {
            var body = Quaternion.Euler(0f, yaw, 0f);
            var state = new XRSimulatedControllerState
            {
                isTracked = true, trackingState = 3, primary2DAxis = h.stick, trigger = h.trigger ? 1f : 0f, grip = h.grip ? 1f : 0f,
                devicePosition = walked + body * h.position + Vector3.down * offset, deviceRotation = body * h.rotation
            };
            state = state.WithButton(ControllerButton.TriggerButton, h.trigger).WithButton(ControllerButton.GripButton, h.grip)
                .WithButton(ControllerButton.PrimaryButton, h.primary).WithButton(ControllerButton.SecondaryButton, h.secondary).WithButton(ControllerButton.MenuButton, h.menu);
            InputState.Change(device, state);
        }
    }
}
#endif
