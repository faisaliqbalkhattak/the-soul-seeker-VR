#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SoulSeeker
{
    /// Plays a level by itself through the virtual headset, to check that it can be finished. Log lines start with BOT.
    public class AutoPlayer : MonoBehaviour
    {
        public bool fight = true, parry = true, blast = true;
        public float parryReaction = 0.18f;

        private static AutoPlayer _instance;
        private VirtualRig _v;
        private PlayerRig _rig;
        private PlayerLeap _leap;
        private Fragment _fragment;
        private LeapPad[] _pads;
        private Island _last;
        private float _swing, _cross, _seenTelegraph;
        private bool _reportedClear;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _instance = null;

        public static AutoPlayer Begin()
        {
            if (_instance != null) return _instance;
            var go = new GameObject("Auto player");
            DontDestroyOnLoad(go);
            return _instance = go.AddComponent<AutoPlayer>();
        }

        private void Awake() => _v = VirtualRig.Ensure();

        private void Log(string text) =>
            Debug.Log($"BOT {SceneManager.GetActiveScene().name} {Time.timeSinceLevelLoad:0.0}s hp {_rig.stats.Health:0} soul {_rig.stats.Soul:0}: {text}");

        private void Meet(PlayerRig rig)
        {
            _rig = rig; _last = null; _reportedClear = false;
            _leap = rig.GetComponent<PlayerLeap>();
            _fragment = FindAnyObjectByType<Fragment>();
            _pads = FindObjectsByType<LeapPad>(FindObjectsInactive.Exclude);
            var abilities = rig.GetComponent<PlayerAbilities>();
            abilities.Parried += () => Log("parried");
            abilities.Blasted += () => Log("soul blast");
            rig.stats.BoostStarted += () => Log("took a wisp");
            rig.stats.Hurt += a => Log($"hurt by {a:0.0}");
            rig.stats.Died += () => Log("DIED");
            _leap.Landed += () => Log("landed on " + (Island.At(_rig.FeetPosition) != null ? Island.At(_rig.FeetPosition).name : "NOTHING"));
            _v.yaw = 0f;
            Log("level started, player level " + rig.stats.Level);
        }

        private void Update()
        {
            var rig = PlayerRig.Instance;
            if (rig == null) return;
            if (rig != _rig) Meet(rig);
            _v.ReleaseAll();
            if (rig.stats.IsDead || _leap.Leaping) return;
            Vector3 feet = rig.FeetPosition;
            var here = Island.At(feet);
            if (here == null) return;
            if (here != _last) { _last = here; _reportedClear = false; }

            HuskController foe = null; float near = float.MaxValue; int close = 0;
            foreach (var e in here.Enemies)
            {
                if (e == null || !e.IsAlive) continue;
                float d = Flat(e.transform.position - feet).magnitude;
                if (d < 4.5f) close++;
                if (d < near) { near = d; foe = e; }
            }
            var wisp = rig.stats.Boosted ? null : here.NearestWisp(feet, 9f);

            if (foe != null && fight) { if (wisp != null) Walk(wisp.transform.position, 0.1f, foe.transform.position); else Fight(foe, near, close); return; }
            if (!here.IsCleared) return;
            if (!_reportedClear) { _reportedClear = true; Log("cleared " + here.name); }
            if (_fragment != null && _fragment.isActiveAndEnabled && _fragment.IsOpen) { Walk(_fragment.transform.position, 0.1f, _fragment.transform.position); return; }
            foreach (var pad in _pads)
                if (pad.Open && here.Contains(pad.transform.position)) { Walk(pad.transform.position, 0.15f, pad.transform.position); return; }
        }

        private void Fight(HuskController foe, float distance, int close)
        {
            Vector3 at = foe.transform.position;
            Walk(at, 1.15f, at);
            if (distance < 0.8f) _v.left.stick = new Vector2(0f, -1f);

            _cross -= Time.deltaTime;
            if (blast && _cross < -1f && close >= 2 && _rig.stats.Soul >= _rig.stats.Tuning.blastCost) _cross = 0.5f;
            if (_cross > 0f)
            {
                _v.left.position = new Vector3(0.07f, 1.25f, 0.3f); _v.right.position = new Vector3(-0.07f, 1.3f, 0.34f);
                return;
            }

            _seenTelegraph = foe.CanBeParried ? _seenTelegraph + Time.deltaTime : 0f;
            if (parry && _rig.stats.Boosted && _seenTelegraph > parryReaction) { _v.right.grip = true; return; }

            _swing += Time.deltaTime;
            if (_swing > 0.4f) _swing = 0f;
            _v.right.trigger = distance < 1.6f && Mathf.Abs(Turn(at)) < 30f && _swing < 0.08f;
        }

        private static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        private float Turn(Vector3 target)
        {
            Vector3 d = Flat(target - _rig.head.position);
            return Vector3.SignedAngle(Flat(_rig.head.forward), d, Vector3.up);
        }

        /// Turns the head toward one point while walking to another with the left stick.
        private void Walk(Vector3 target, float stop, Vector3 lookAt)
        {
            if (Flat(lookAt - _rig.head.position).magnitude > 0.3f) _v.yaw += Mathf.Clamp(Turn(lookAt), -200f * Time.deltaTime, 200f * Time.deltaTime);
            Vector3 d = Flat(target - _rig.FeetPosition);
            if (d.magnitude <= stop) return;
            Vector3 dir = d.normalized;
            Vector3 chest = _rig.FeetPosition + Vector3.up * 0.8f;
            foreach (float angle in new[] { 0f, 35f, -35f, 70f, -70f, 100f, -100f })
            {
                Vector3 way = Quaternion.Euler(0f, angle, 0f) * dir;
                bool blocked = Physics.SphereCast(chest, 0.25f, way, out var hit, Mathf.Min(1f, d.magnitude), ~0, QueryTriggerInteraction.Ignore) && !(hit.collider is CharacterController);
                if (blocked) continue;
                Vector3 local = Quaternion.Inverse(Quaternion.LookRotation(Flat(_rig.head.forward))) * way;
                _v.left.stick = new Vector2(local.x, local.z);
                return;
            }
        }
    }
}
#endif
