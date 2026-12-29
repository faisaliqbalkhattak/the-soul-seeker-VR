#if UNITY_EDITOR
using System.Collections;
using UnityEngine;

namespace SoulSeeker
{
    /// Tries every control the auto-player does not use, through the virtual headset. Log lines start with CHECK.
    public class RigChecks : MonoBehaviour
    {
        private VirtualRig _v;
        private PlayerRig _rig;
        private int _passed, _failed;

        public static void Begin() => new GameObject("Rig checks").AddComponent<RigChecks>();

        private void Check(string what, bool ok, string measured = "")
        {
            if (ok) _passed++; else _failed++;
            Debug.Log($"CHECK {(ok ? "ok" : "FAILED")}: {what} {measured}");
        }

        private static WaitForSecondsRealtime Wait(float seconds) => new WaitForSecondsRealtime(seconds);

        private IEnumerator Start()
        {
            _v = VirtualRig.Ensure(); VirtualRig.Scripted = true;
            yield return Wait(1.6f);
            _rig = PlayerRig.Instance;
            _rig.stats.GodMode = true;
            if (_rig.pointer.Panel != null)
            {
                Check("start menu is open at the start of a run", _rig.pointer.Panel is MenuPanel);
                yield return Press("Begin");
                Check("Begin closes it", _rig.pointer.Panel == null);
            }

            // walking and turning
            Vector3 from = _rig.transform.position;
            _v.left.stick = new Vector2(0f, 1f); yield return new WaitForSeconds(1f);
            float vignette = _rig.GetComponent<ScreenFader>().Vignette;
            _v.left.stick = Vector2.zero; yield return Wait(0.2f);
            float walked = Vector3.Distance(from, _rig.transform.position);
            Check("left stick runs at 4 m/s", walked > 3.4f && walked < 4.6f, $"{walked:0.00} m in 1 s");
            Check("the view narrows while walking", vignette > 0.3f, $"{vignette:0.00}");
            float turned = 0f; yield return Turn(0.1f, r => turned = r);
            Check("right stick turns in steps of 45 degrees", Mathf.Abs(turned - 45f) < 2f, $"{turned:0}");

            // pause and comfort
            _v.left.menu = true; yield return Wait(0.1f); _v.left.menu = false; yield return Wait(0.3f);
            Check("menu button pauses the game", _rig.pointer.Panel is MenuPanel && Time.timeScale == 0f, $"time scale {Time.timeScale}");
            float height = _rig.head.position.y;
            yield return Press("Comfort"); yield return Press("Turning"); yield return Press("Height");
            Check("seated raises the view by 0.4 m", Mathf.Abs(_rig.head.position.y - height - 0.4f) < 0.03f, $"{_rig.head.position.y - height:0.00} m");
            yield return Press("Back"); yield return Press("Resume");
            Check("Resume continues the game", _rig.pointer.Panel == null && Time.timeScale == 1f);
            yield return Turn(1f, r => turned = r);
            Check("smooth turning works after choosing it", turned > 55f && turned < 95f, $"{turned:0} degrees in 1 s");
            _v.left.menu = true; yield return Wait(0.1f); _v.left.menu = false; yield return Wait(0.3f);
            yield return Press("Comfort"); yield return Press("Turning"); yield return Press("Height"); yield return Press("Back"); yield return Press("Resume");
            Check("height goes back to standing", Mathf.Abs(_rig.head.position.y - height) < 0.03f);

            // attacks
            yield return Wait(0.3f);
            _v.right.trigger = true; yield return new WaitForSeconds(0.7f); _v.right.trigger = false; yield return Wait(0.06f);
            Check("holding the trigger gives the heavy attack", _rig.weapon.CurrentMoveName == _rig.weapon.Data.heavy.name, _rig.weapon.CurrentMoveName);
            yield return Wait(1f);

            int blasts = 0; _rig.blast.Blasted += () => blasts++;
            _v.left.grip = _v.right.grip = _v.left.trigger = _v.right.trigger = true; yield return Wait(4.2f); _v.ReleaseAll(); yield return Wait(2.6f);
            Check("both grips and triggers release the Soul Blast", blasts == 1, $"{blasts} blast");
            Check("it takes all health and starts the timer", _rig.stats.Health == 0f && _rig.stats.Exhausted && !_rig.stats.IsDead, $"{_rig.stats.TimeLeft:0.0} s left");
            Cross(); yield return Wait(1.5f); bool started = _rig.blast.Busy; _v.ReleaseAll(); yield return Wait(0.3f);
            Check("no second blast while dying", !started && blasts == 1);
            _rig.stats.GodMode = false; yield return new WaitForSeconds(3f); float left = _rig.stats.TimeLeft;
            _rig.stats.RenewTime(); Check("a wisp gives the time back", left < 7.5f && _rig.stats.TimeLeft > 9.9f, $"{left:0.0} to {_rig.stats.TimeLeft:0.0} s");
            _rig.stats.GodMode = true; _rig.stats.Recover(); Check("a part of the soul restores all health", _rig.stats.Health == _rig.stats.MaxHealth && !_rig.stats.Exhausted);
            Cross(); yield return Wait(4f); bool aiming = _rig.blast.Current == SoulBlast.Stage.Aim; float slow = Time.timeScale; _v.ReleaseAll(); yield return Wait(2.6f);
            Check("crossed hands aim in slow motion, then release it", aiming && slow < 0.3f && blasts == 2, $"speed {slow:0.00}, {blasts} in all");
            _rig.stats.GodMode = false; bool alive = false;        // a wisp may still renew the time by itself
            for (float t = 0f; t < 45f && !_rig.stats.IsDead; t += Time.deltaTime) { alive = _rig.stats.TimeLeft < 0.5f; yield return null; }
            Check("the timer ends in death", alive && _rig.stats.IsDead);

            Debug.Log($"CHECK finished: {_passed} ok, {_failed} failed");
        }

        private void Cross() { _v.left.position = new Vector3(0.07f, 1.25f, 0.3f); _v.right.position = new Vector3(-0.07f, 1.3f, 0.34f); }

        private IEnumerator Turn(float seconds, System.Action<float> result)
        {
            float before = _rig.transform.eulerAngles.y;
            _v.right.stick = new Vector2(1f, 0f); yield return new WaitForSeconds(seconds);
            _v.right.stick = Vector2.zero; yield return Wait(0.4f);
            result(Mathf.Abs(Mathf.DeltaAngle(before, _rig.transform.eulerAngles.y)));
        }

        /// Aims at the visible button whose text starts like this and taps the trigger.
        private IEnumerator Press(string text)
        {
            var panel = _rig.pointer.Panel; PanelButton button = null;
            if (panel != null) foreach (var b in panel.Buttons) if (b.isActiveAndEnabled && b.Text.StartsWith(text)) button = b;
            if (button == null) { Check($"button '{text}' is there", false); yield break; }
            for (float t = 0f; t < 0.4f; t += Time.unscaledDeltaTime)
            {
                Vector3 to = button.transform.position - _rig.rightHand.position;
                _v.right.rotation = Quaternion.Inverse(_rig.transform.rotation * Quaternion.Euler(0f, _v.yaw, 0f)) * Quaternion.LookRotation(to);
                yield return null;
            }
            _v.right.trigger = true; yield return Wait(0.08f); _v.right.trigger = false; yield return Wait(0.2f);
            _v.right.rotation = Quaternion.identity;
        }
    }
}
#endif
