#if UNITY_EDITOR
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SoulSeeker
{
    /// Presses random buttons for a while and watches for things that must never happen. Log lines start with CHAOS.
    [DefaultExecutionOrder(300)]
    public class ChaosPlayer : MonoBehaviour
    {
        public float speed = 3f, seconds = 120f;            // seconds of game time

        private VirtualRig _v;
        private PlayerRig _rig;
        private Vector2 _walk, _turn;
        private Vector3 _leftOffset, _rightOffset;
        private float _next, _spin, _time;
        private int _buttons, _frames, _noFloor, _frozen, _deaths, _levels, _blasts, _hits, _hurts, _errors, _warnings;
        private long _garbage;
        private ProfilerRecorder _alloc;

        public static ChaosPlayer Begin()
        {
            var go = new GameObject("Chaos player"); DontDestroyOnLoad(go);
            return go.AddComponent<ChaosPlayer>();
        }

        private void OnEnable()
        {
            _v = VirtualRig.Ensure(); VirtualRig.Scripted = true;
            _alloc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            Application.logMessageReceived += OnLog;
        }

        private void OnDisable() { _alloc.Dispose(); Application.logMessageReceived -= OnLog; }

        private void OnLog(string text, string stack, LogType type) { if (type == LogType.Warning) _warnings++; else if (type != LogType.Log) _errors++; }

        private void Update()
        {
            var rig = PlayerRig.Instance;
            if (rig == null) return;
            if (rig != _rig)
            {
                _rig = rig; _levels++;
                rig.stats.Died += () => _deaths++; rig.stats.Hurt += a => _hurts++; rig.weapon.HitLanded += i => _hits++;
                rig.blast.Blasted += () => _blasts++;
            }
            rig.time.TestSpeed = speed;
            _time += Time.deltaTime; _frames++; _garbage += _alloc.LastValue;

            _next -= Time.unscaledDeltaTime;
            if (_next <= 0f)
            {
                _next = Random.Range(0.05f, 0.4f);
                _walk = Random.value < 0.8f ? Random.insideUnitCircle.normalized : Vector2.zero;
                _turn = Random.value < 0.2f ? new Vector2(Random.value < 0.5f ? -1f : 1f, 0f) : Vector2.zero;
                _spin = Random.Range(-120f, 120f);
                _buttons = Random.Range(0, 256) & Random.Range(0, 256);         // each one down a quarter of the time
                _leftOffset = Random.insideUnitSphere * 0.4f; _rightOffset = Random.insideUnitSphere * 0.4f;
            }
            _v.ReleaseAll();
            if (rig.pointer.Panel is MenuPanel && Time.timeScale != 0f)     // the start menu: press Begin, not Quit
            {
                Vector3 to = rig.pointer.Panel.Buttons[0].transform.position - rig.rightHand.position;
                _v.right.rotation = Quaternion.Inverse(rig.transform.rotation * Quaternion.Euler(0f, _v.yaw, 0f)) * Quaternion.LookRotation(to);
                _v.right.trigger = Vector3.Angle(rig.rightHand.forward, to) < 2f && Time.frameCount % 20 < 5;
                return;
            }
            _v.yaw += _spin * Time.deltaTime;
            _v.left.stick = _walk; _v.right.stick = _turn;
            _v.left.position += _leftOffset; _v.right.position += _rightOffset;
            _v.left.trigger = On(0); _v.left.grip = On(1); _v.right.trigger = On(2); _v.right.grip = On(3);
            _v.left.secondary = On(4) && On(5); _v.left.menu = On(6) && On(7);

            bool panel = rig.pointer.Panel != null;
            if (Time.timeScale == 0f && !panel) _frozen++;

            if (_time < seconds) return;
            Debug.Log($"CHAOS {SceneManager.GetActiveScene().name}: {_time:0} s of play, {_frames} frames, {_errors} errors, {_warnings} warnings, {_noFloor} frames without floor, {_frozen} frames frozen without a menu, " +
                      $"{_levels} level starts, {_deaths} deaths, {_hits} hits landed, {_hurts} hits taken, {_blasts} blasts, {_garbage / Mathf.Max(1, _frames) / 1024f:0.0} KB of garbage per frame");
            enabled = false; _v.ReleaseAll();
        }

        /// After the edge guard, so it sees what the player sees.
        private void LateUpdate()
        {
            if (_rig == null || _rig.GetComponent<PlayerLeap>().Leaping) return;
            if (Physics.Raycast(_rig.FeetPosition + Vector3.up, Vector3.down, 3f, ~0, QueryTriggerInteraction.Ignore)) return;
            if (_noFloor++ % 25 == 0) Debug.Log($"NO FLOOR: {SceneManager.GetActiveScene().name} {Time.timeSinceLevelLoad:0.0}s feet {_rig.FeetPosition} countering {_rig.abilities.Countering} dead {_rig.stats.IsDead}");
        }

        private bool On(int bit) => (_buttons & (1 << bit)) != 0;
    }
}
#endif
