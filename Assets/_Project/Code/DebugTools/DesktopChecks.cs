#if UNITY_EDITOR
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace SoulSeeker
{
    /// Plays with a virtual mouse and keyboard to check DesktopPlayer. Log lines start with CHECK.
    public class DesktopChecks : MonoBehaviour
    {
        private Keyboard _keyboard;
        private Mouse _mouse;
        private Key _key;
        private bool _left, _right;
        private Vector2 _look;
        private PlayerRig _rig;
        private int _passed, _failed;

        public static void Begin() => new GameObject("Desktop checks").AddComponent<DesktopChecks>();

        private void Check(string what, bool ok, string measured = "")
        {
            if (ok) _passed++; else _failed++;
            Debug.Log($"CHECK {(ok ? "ok" : "FAILED")}: {what} {measured}");
        }

        private void OnEnable()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>("CheckKeyboard"); _mouse = InputSystem.AddDevice<Mouse>("CheckMouse");
            InputSystem.onAfterUpdate += Push;
        }

        private void OnDisable() { InputSystem.onAfterUpdate -= Push; InputSystem.RemoveDevice(_keyboard); InputSystem.RemoveDevice(_mouse); }

        private void Push()
        {
            if (InputState.currentUpdateType != InputUpdateType.Dynamic) return;
            _keyboard.MakeCurrent(); _mouse.MakeCurrent();
            InputState.Change(_keyboard, _key == Key.None ? new KeyboardState() : new KeyboardState(_key));
            var state = new MouseState { position = new Vector2(Screen.width, Screen.height) * 0.5f, delta = _look };
            InputState.Change(_mouse, state.WithButton(MouseButton.Left, _left).WithButton(MouseButton.Right, _right));
        }

        private static WaitForSecondsRealtime Wait(float seconds) => new WaitForSecondsRealtime(seconds);

        private IEnumerator Tap(Key key, float seconds = 0.1f) { _key = key; yield return Wait(seconds); _key = Key.None; yield return Wait(0.3f); }
        private IEnumerator Click(float seconds = 0.08f) { _left = true; yield return Wait(seconds); _left = false; yield return Wait(0.06f); }

        private IEnumerator Start()
        {
            yield return Wait(1.6f);
            _rig = PlayerRig.Instance; _rig.stats.GodMode = true;
            var desktop = FindAnyObjectByType<DesktopPlayer>();
            Check("the mode exists and waits for a click", desktop != null && !desktop.Active);
            yield return Click(); yield return Wait(0.3f);
            Check("a click starts it", desktop.Active);
            yield return LookAt("Begin"); yield return Click(); yield return Wait(0.3f);
            Check("looking at Begin and clicking starts the game", _rig.pointer.Panel == null);

            Vector3 from = _rig.transform.position; float yaw = _rig.head.eulerAngles.y;
            yield return Tap(Key.W, 1f);
            float walked = Vector3.Distance(from, _rig.transform.position);
            Check("W runs", walked > 3.4f && walked < 5f, $"{walked:0.00} m in 1 s");
            _look = new Vector2(20f, 0f); yield return Wait(0.3f); _look = Vector2.zero; yield return Wait(0.1f);
            Check("moving the mouse turns the view", Mathf.Abs(Mathf.DeltaAngle(yaw, _rig.head.eulerAngles.y)) > 10f, $"{Mathf.DeltaAngle(yaw, _rig.head.eulerAngles.y):0} degrees");

            yield return Click();
            Check("a click strikes", _rig.weapon.CurrentPhase != WeaponController.Phase.Idle && _rig.weapon.CurrentMoveName != _rig.weapon.Data.heavy.name, _rig.weapon.CurrentMoveName);
            yield return Wait(1.2f); yield return Click(0.7f);
            Check("hold and let go gives the heavy blow", _rig.weapon.CurrentMoveName == _rig.weapon.Data.heavy.name, _rig.weapon.CurrentMoveName);
            yield return Wait(1.2f);

            int blasts = 0; _rig.blast.Blasted += () => blasts++;
            _right = true; yield return Wait(0.3f); bool guarding = _rig.abilities.Guarding; yield return Wait(2.2f); bool over = !_rig.abilities.Guarding; _right = false; yield return Wait(0.3f);
            Check("holding right click blocks", guarding); Check("a block ends after 2 seconds", over);
            yield return Tap(Key.Q, 1.5f);
            Check("letting Q go early costs nothing", blasts == 0 && !_rig.stats.Exhausted);
            _key = Key.Q; yield return Wait(4.2f);
            Check("holding Q slows the world and shows the reach", _rig.blast.Current == SoulBlast.Stage.Aim && Time.timeScale < 0.3f, $"{_rig.blast.Current}, speed {Time.timeScale:0.00}");
            _key = Key.None; yield return Wait(2.6f);
            Check("letting Q go releases the Soul Blast", blasts == 1 && _rig.stats.Exhausted && !_rig.blast.Busy);
            Check("the world runs at full speed again", Time.timeScale > 0.99f); _rig.stats.Recover();
            yield return Tap(Key.M);
            Check("M opens the menu", _rig.pointer.Panel is MenuPanel);
            yield return LookAt("Resume"); yield return Click(); yield return Wait(0.3f);
            Check("Resume can be clicked", _rig.pointer.Panel == null);
            yield return Tap(Key.Escape);
            Check("Esc lets go of the mouse", !desktop.Active);
            Debug.Log($"CHECK finished: {_passed} ok, {_failed} failed");
        }

        /// Moves the mouse until the middle of the view is on the button with this text.
        private IEnumerator LookAt(string text)
        {
            var panel = _rig.pointer.Panel; PanelButton button = null;
            if (panel != null) foreach (var b in panel.Buttons) if (b.isActiveAndEnabled && b.Text.StartsWith(text)) button = b;
            if (button == null) { Check($"button '{text}' is there", false); yield break; }
            for (float t = 0f; t < 0.8f; t += Time.unscaledDeltaTime)
            {
                Vector3 to = Quaternion.Inverse(_rig.head.rotation) * (button.transform.position - _rig.head.position);
                _look = new Vector2(Mathf.Atan2(to.x, to.z), Mathf.Atan2(to.y, to.z)) * Mathf.Rad2Deg * 2f;
                yield return null;
            }
            _look = Vector2.zero;
        }
    }
}
#endif
