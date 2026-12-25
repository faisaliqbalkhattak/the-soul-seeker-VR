#if UNITY_EDITOR || UNITY_STANDALONE
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.XR;

namespace SoulSeeker
{
    /// Mouse and keyboard for a PC without a headset: play tests, videos and a fallback for the demo.
    /// It only moves the virtual headset and controllers, so the game itself behaves as it does in VR.
    public class DesktopPlayer : MonoBehaviour
    {
        private const float LookSpeed = 0.08f, FieldOfView = 75f;
        private static readonly Color Background = new Color(0.04f, 0.05f, 0.09f, 0.94f);   // dark enough to read on snow
        private const string Help = "WASD  run      Mouse  look\nLeft click  strike      Hold and let go  heavy blow\nHold right click  block, then left click  counter\nHold Q, let go  Soul Blast (costs all health)\nTab  weapons      M  menu      Esc  free the mouse      H  hide this";

        // Hand places relative to the eyes, so they stay in the narrower view of a flat screen.
        private static readonly Vector3 LeftPlace = new Vector3(-0.27f, -0.21f, 0.5f), RightPlace = new Vector3(0.21f, -0.27f, 0.44f);
        private static readonly Vector3 LeftCrossed = new Vector3(0.07f, -0.24f, 0.4f), RightCrossed = new Vector3(-0.07f, -0.19f, 0.44f);
        private static readonly Vector3 LeftGuard = new Vector3(-0.25f, -0.16f, 0.5f), RightGuard = new Vector3(0.25f, -0.2f, 0.46f);
        private const float HandSpeed = 12f;

        private readonly List<XRDisplaySubsystem> _displays = new List<XRDisplaySubsystem>();
        private VirtualRig _v;
        private bool _active, _armed, _help = true;
        private Vector3 _leftAt = LeftPlace, _rightAt = RightPlace;
        private GUIStyle _style;

        public bool Active => _active;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (PlayerRig.Instance == null) return;             // one of the team's scenes without our player
            var go = new GameObject("Desktop player");
            DontDestroyOnLoad(go);
            go.AddComponent<DesktopPlayer>();
        }

        private bool HeadsetRunning()
        {
            SubsystemManager.GetSubsystems(_displays);
            foreach (var d in _displays) if (d.running) return true;
            return false;
        }

        private void OnApplicationFocus(bool focus) { if (!focus) Pause(); }

        private void Pause()
        {
            if (!_active) return;
            _active = false;
            _v.ReleaseAll();
            Cursor.lockState = CursorLockMode.None;
        }

        private void Update()
        {
            var rig = PlayerRig.Instance; var mouse = Mouse.current; var keys = Keyboard.current;
            if (rig == null || mouse == null || keys == null || VirtualRig.Scripted || HeadsetRunning()) return;
            if (!_active)
            {
                Vector2 at = mouse.position.ReadValue();
                bool inside = at.x >= 0f && at.y >= 0f && at.x <= Screen.width && at.y <= Screen.height;
                if (!inside || !mouse.leftButton.wasPressedThisFrame) return;
                _v = VirtualRig.Ensure();
                _active = true; _armed = false;                 // this click must not swing the weapon
                Cursor.lockState = CursorLockMode.Locked;
                return;
            }
            if (keys.escapeKey.wasPressedThisFrame) { Pause(); return; }
            if (keys.hKey.wasPressedThisFrame) _help = !_help;
            rig.head.GetComponent<Camera>().fieldOfView = FieldOfView;

            Vector2 look = mouse.delta.ReadValue() * LookSpeed;
            _v.yaw += look.x; _v.pitch = Mathf.Clamp(_v.pitch - look.y, -60f, 60f);
            _v.left.stick = Vector2.ClampMagnitude(new Vector2(Axis(keys.dKey, keys.aKey), Axis(keys.wKey, keys.sKey)), 1f);

            if (!mouse.leftButton.isPressed) _armed = true;
            _v.right.trigger = _armed && mouse.leftButton.isPressed;
            _v.right.grip = mouse.rightButton.isPressed;
            _v.left.secondary = keys.tabKey.isPressed;
            _v.left.menu = keys.mKey.isPressed;

            bool crossed = keys.qKey.isPressed;
            var tilt = Quaternion.Euler(_v.pitch, 0f, 0f); var eyes = Vector3.up * _v.headHeight;
            bool guard = !crossed && rig.abilities.Guarding;
            float k = 1f - Mathf.Exp(-HandSpeed * Time.unscaledDeltaTime);
            _leftAt = Vector3.Lerp(_leftAt, crossed ? LeftCrossed : guard ? LeftGuard : LeftPlace, k);
            _rightAt = Vector3.Lerp(_rightAt, crossed ? RightCrossed : guard ? RightGuard : RightPlace, k);
            _v.left.position = eyes + tilt * _leftAt;
            _v.right.position = eyes + tilt * _rightAt;
            _v.left.rotation = _v.right.rotation = tilt;
            if (rig.pointer.Panel == null) return;
            // With a panel open the right hand points at the middle of the view, like a cursor.
            Vector3 aim = tilt * Vector3.forward * 1.5f - tilt * _rightAt;
            _v.right.rotation = Quaternion.LookRotation(aim);
        }

        private static float Axis(KeyControl plus, KeyControl minus) => (plus.isPressed ? 1f : 0f) - (minus.isPressed ? 1f : 0f);

        private void OnGUI()
        {
            if (!_help || VirtualRig.Scripted || HeadsetRunning()) return;
            if (_style == null)
            {
                _style = new GUIStyle { alignment = TextAnchor.MiddleLeft, padding = new RectOffset(16, 16, 10, 10) };
                _style.normal.textColor = Color.white;
            }
            _style.fontSize = Mathf.Max(14, Screen.height / 45);
            var content = new GUIContent(_active ? Help : "No headset found.\nClick here to play with mouse and keyboard.");
            Vector2 size = _style.CalcSize(content);
            var place = _active ? new Rect(Screen.width - size.x - 10f, Screen.height - size.y - 10f, size.x, size.y) : new Rect((Screen.width - size.x) / 2f, Screen.height * 0.8f, size.x, size.y);
            GUI.DrawTexture(place, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, Background, 0f, 0f);
            GUI.Label(place, content, _style);
        }
    }
}
#endif
