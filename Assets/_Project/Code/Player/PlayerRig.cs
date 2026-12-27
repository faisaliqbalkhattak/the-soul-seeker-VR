using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;

namespace SoulSeeker
{
    /// The one place other systems look up the player.
    [DefaultExecutionOrder(-100)]
    public class PlayerRig : MonoBehaviour
    {
        public Transform head, leftHand, rightHand;
        public HapticImpulsePlayer leftHaptics, rightHaptics;
        public PlayerStats stats;
        public SoulInput input;
        public WeaponController weapon;
        public PlayerWeapons weapons;
        public HandPointer pointer;
        public PlayerAbilities abilities;
        public SoulBlast blast;
        public TimeFlow time;

        public static PlayerRig Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        private void OnEnable() => Instance = this;
        /// Lets a standalone headset draw straight into the eye picture, which is a lot faster. Nothing in the game needs HDR.
        private void Start() { if (Application.isMobilePlatform) head.GetComponent<Camera>().allowHDR = false; }
        private void OnDisable() { if (Instance == this) Instance = null; }

        /// Point on the floor below the headset.
        public Vector3 FeetPosition
        {
            get { var p = head.position; p.y = transform.position.y; return p; }
        }

        public void Pulse(bool right, float amplitude, float duration)
        {
            var player = right ? rightHaptics : leftHaptics;
            if (player != null) player.SendHapticImpulse(amplitude, duration);
        }

        public void PulseBoth(float amplitude, float duration)
        {
            Pulse(true, amplitude, duration);
            Pulse(false, amplitude, duration);
        }
    }
}
