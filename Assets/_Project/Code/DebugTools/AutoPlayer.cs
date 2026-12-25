#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SoulSeeker
{
    /// Plays a level by itself through the virtual headset, to check that it can be finished. Log lines start with BOT.
    public class AutoPlayer : MonoBehaviour
    {
        public bool fight = true, parry = true, blast = true, spear = true;
        public bool walkEdges;                             // instead of playing, try to walk off the island in every direction
        public string stopAt = "";                          // a button text to wait at, for screenshots
        public float parryReaction = 0.18f, swingEvery = 0.4f;   // seconds; larger numbers play like a slower person
        public float blastBelow = 0.35f;                    // uses the Soul Blast under this share of health
        public float speed = 1f;                            // 2 = everything twice as fast, to save time
        public int rounds;                                  // repeat the last island of this level this many times
        public float startHealth;                           // above 0: health at the start of each round
        public bool dodge;                                  // step back from an attack when it cannot be parried
        public bool returnToStart;                          // press the button on the ending panel too

        private static AutoPlayer _instance;
        private VirtualRig _v;
        private PlayerRig _rig;
        private PlayerLeap _leap;
        private Fragment _fragment;
        private LeapPad[] _pads;
        private Island _last;
        private readonly int[] _hits = new int[4];
        private float _swing, _cross, _seenTelegraph, _lost, _entered;
        private bool _reportedClear, _askedSpear;
        private FloatingPanel _seenPanel;
        private float _panelAge, _closest = 99f, _edgeTime;
        private int _round, _wins, _edgeRound = -1, _noFloor, _edgeFrames, _drawCalls, _triangles, _warnings;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _instance = null;

        public static AutoPlayer Begin()
        {
            if (_instance != null) return _instance;
            var go = new GameObject("Auto player");
            DontDestroyOnLoad(go);
            return _instance = go.AddComponent<AutoPlayer>();
        }

        /// Reacts, swings and dodges about like a careful beginner.
        public void LikeAPerson() { parryReaction = 0.3f; swingEvery = 0.6f; dodge = true; }

        private void Awake() { _v = VirtualRig.Ensure(); VirtualRig.Scripted = true; }
        private void OnEnable() => Application.logMessageReceived += OnLog;
        private void OnDisable() => Application.logMessageReceived -= OnLog;
        private void OnLog(string text, string stack, LogType type) { if (type != LogType.Log) _warnings++; }

        private void Log(string text) =>
            Debug.Log($"BOT {SceneManager.GetActiveScene().name} {Time.timeSinceLevelLoad:0.0}s hp {_rig.stats.Health:0} {(_rig.stats.Exhausted ? $"dying {_rig.stats.TimeLeft:0.0}" : "")}: {text}");

        private void Meet(PlayerRig rig)
        {
            _rig = rig; _last = null; _reportedClear = _askedSpear = false; _seenPanel = null;
            _leap = rig.GetComponent<PlayerLeap>();
            _fragment = FindAnyObjectByType<Fragment>();
            _pads = FindObjectsByType<LeapPad>(FindObjectsSortMode.None);
            var abilities = rig.GetComponent<PlayerAbilities>();
            abilities.Parried += () => Log("blocked");
            abilities.Countered += () => Log("countered");
            rig.blast.Blasted += () => Log("soul blast");
            rig.stats.TimeRenewed += () => Log("time renewed by a wisp");
            rig.stats.BoostStarted += () => Log("took a wisp");
            rig.stats.Hurt += a => { _lost += a; Log($"hurt by {a:0.0}"); };
            rig.stats.Died += () => Log($"DIED, round {_round}");
            rig.weapon.HitLanded += i => _hits[(int)i.kind]++;
            _leap.Landed += () => Log("landed on " + (Island.At(_rig.FeetPosition) != null ? Island.At(_rig.FeetPosition).name : "NOTHING"));
            _v.yaw = 0f; _lost = 0f;
            Log("level started, player level " + rig.stats.Level);
            if (rounds <= 0) return;
            if (startHealth > 0f) rig.stats.Restore(rig.stats.Level, startHealth);
            if (++_round > rounds) { Log($"ROUNDS finished: won {_wins} of {rounds}"); fight = false; rounds = 0; return; }
            var body = rig.GetComponent<CharacterController>(); body.enabled = false;       // straight to the last island
            foreach (var pad in _pads) if (Island.At(pad.transform.position) == Island.At(_fragment.transform.position)) rig.transform.position = pad.transform.position + Vector3.up * 0.05f;
            body.enabled = true;
        }

        private void Update()
        {
            var rig = PlayerRig.Instance;
            if (rig == null) return;
            if (rig != _rig) Meet(rig);
            _v.ReleaseAll();
            rig.time.TestSpeed = speed;
            _drawCalls = Mathf.Max(_drawCalls, UnityEditor.UnityStats.drawCalls); _triangles = Mathf.Max(_triangles, UnityEditor.UnityStats.triangles);
            if (rig.stats.IsDead || _leap.Leaping || UsePanels()) return;
            Vector3 feet = rig.FeetPosition;
            if (walkEdges) { WalkEdges(feet); return; }
            var here = Island.At(feet);
            if (here == null) return;
            if (here != _last) { _last = here; _reportedClear = false; _lost = 0f; _entered = Time.timeSinceLevelLoad; }

            HuskController foe = null; float near = float.MaxValue; int close = 0;
            foreach (var e in here.Enemies)
            {
                if (e == null || !e.IsAlive) continue;
                float d = Flat(e.transform.position - feet).magnitude;
                if (d < 4.5f) close++;
                if (d < near) { near = d; foe = e; }
                var body = e.GetComponentInChildren<Animator>();
                _closest = Mathf.Min(_closest, (body.GetBoneTransform(HumanBodyBones.Head).position - rig.head.position).magnitude);
            }
            var wisp = rig.stats.Exhausted ? here.NearestWisp(feet, 30f) : rig.stats.Boosted ? null : here.NearestWisp(feet, 9f);

            if (foe != null && fight) { if (wisp != null) Walk(wisp.transform.position, 0.1f, foe.transform.position); else Fight(foe, near, close); return; }
            if (rig.stats.Exhausted && rig.stats.TimeLeft < 6f && wisp != null) { Walk(wisp.transform.position, 0.1f, wisp.transform.position); return; }
            if (!here.IsCleared) return;
            if (!_reportedClear) { _reportedClear = true; Log($"cleared {here.name}, {_warnings} warnings or errors so far, in {Time.timeSinceLevelLoad - _entered:0} s, health lost {_lost:0}, weapon hits so far: {_hits[0]} light, {_hits[1]} heavy, closest enemy head {_closest:0.00} m, at most {_drawCalls} draw calls and {_triangles / 1000}k triangles"); }
            if (rounds > 0 && _fragment != null && here.Contains(_fragment.transform.position))
            {
                Log($"ROUND {_round} won with {rig.stats.Health:0} health"); _wins++; _reportedClear = false;
                _rig = null; SceneManager.LoadScene(SceneManager.GetActiveScene().name); enabled = false; Invoke(nameof(Resume), 0.2f);
                return;
            }
            if (_fragment != null && _fragment.isActiveAndEnabled && _fragment.IsOpen) { Walk(_fragment.transform.position, 0.1f, _fragment.transform.position); return; }
            foreach (var pad in _pads)
                if (pad.Open && here.Contains(pad.transform.position)) { Walk(pad.transform.position, 0.15f, pad.transform.position); return; }
        }

        private void Resume() => enabled = true;

        /// Eight rounds with the stick, then four by really walking out of the play space.
        private void WalkEdges(Vector3 feet)
        {
            _edgeTime += Time.deltaTime;
            if (_edgeRound < 0 || _edgeTime > 3.6f)
            {
                if (_edgeRound >= 0) Log($"edge round {_edgeRound}: ended {Flat(feet - Island.At(feet).transform.position).magnitude:0.0} m from the middle, frames without floor {_noFloor} of {_edgeFrames}");
                _edgeRound++; _edgeTime = 0f; _noFloor = _edgeFrames = 0; _v.walked = Vector3.zero;
                if (_edgeRound >= 12) { Log("edge test finished"); walkEdges = false; fight = false; return; }
                Vector3 home = _last != null ? _last.transform.position : Island.At(feet).transform.position; _last = Island.At(home);
                var body = _rig.GetComponent<CharacterController>(); body.enabled = false; _rig.transform.position = home + Vector3.up * 0.05f; body.enabled = true;
                _v.yaw = _edgeRound * 45f + 20f;
                return;
            }
            _edgeFrames++;
            if (!Physics.Raycast(feet + Vector3.up, Vector3.down, 2.4f, ~0, QueryTriggerInteraction.Ignore)) _noFloor++;
            if (_edgeRound < 8) _v.left.stick = new Vector2(0f, 1f);
            else _v.walked += Quaternion.Euler(0f, _v.yaw, 0f) * Vector3.forward * 2.2f * Time.deltaTime;
        }

        /// Points the right hand at a button and pulls the trigger, like a player would.
        private bool UsePanels()
        {
            var panel = _rig.pointer.Panel;
            if (panel != _seenPanel) { _seenPanel = panel; _panelAge = 0f; if (panel != null) Log("panel open: " + panel.name); }
            _panelAge += Time.unscaledDeltaTime;
            if (panel == null)
            {
                bool wanted = spear && !_askedSpear && _rig.weapons.Unlocked(1) && _rig.weapons.Current == 0 && Time.timeSinceLevelLoad > 1.5f;
                if (!wanted) return false;
                _v.left.secondary = true; _askedSpear = true;
                return true;
            }
            var button = panel.Buttons[panel is WeaponPanel ? 1 : 0];
            Vector3 to = button.transform.position - _rig.rightHand.position;
            _v.right.rotation = Quaternion.Inverse(_rig.transform.rotation * Quaternion.Euler(0f, _v.yaw, 0f)) * Quaternion.LookRotation(to);
            bool aimed = Vector3.Angle(_rig.rightHand.forward, to) < 2f && _panelAge > 1f;
            if (aimed && (returnToStart || !(panel is EndPanel)) && button.Text != stopAt && _panelAge % 0.5f < 0.1f)
            {
                if (!_v.right.trigger && _panelAge % 0.5f < 0.03f) Log("pressing " + button.Text.Split('\n')[0]);
                _v.right.trigger = true;
            }
            return true;
        }

        private void Fight(HuskController foe, float distance, int close)
        {
            Vector3 at = foe.transform.position;
            float reach = _rig.weapons.Current == 1 ? 1.7f : 1.15f;
            Walk(at, reach, at);
            if (distance < reach - 0.35f) _v.left.stick = new Vector2(0f, -1f);

            bool lastResort = blast && close >= 2 && _rig.stats.Health < _rig.stats.MaxHealth * blastBelow && !_rig.stats.Exhausted;
            if (_rig.blast.Current == SoulBlast.Stage.Aim) _cross += Time.unscaledDeltaTime; else _cross = 0f;
            if (_rig.blast.Current != SoulBlast.Stage.Burst && (lastResort || _rig.blast.Busy) && _cross < 1f)
            {
                _v.left.position = new Vector3(0.07f, 1.25f, 0.3f); _v.right.position = new Vector3(-0.07f, 1.3f, 0.34f);
                return;
            }

            if (dodge && !parry)
            {
                Vector3 away = Vector3.zero;
                foreach (var e in _last.Enemies) if (e != null && e.CanBeParried && e.TimeInState > parryReaction) away += Flat(_rig.FeetPosition - e.transform.position).normalized;
                if (away != Vector3.zero)
                {
                    Vector3 local = Quaternion.Inverse(Quaternion.LookRotation(Flat(_rig.head.forward))) * away.normalized;
                    _v.left.stick = new Vector2(local.x, local.z);
                    return;
                }
            }

            _seenTelegraph = foe.CanBeParried ? _seenTelegraph + Time.deltaTime : 0f;
            if (parry && !_rig.abilities.CounterReady && (_seenTelegraph > parryReaction || _rig.abilities.Guarding)) { _v.right.grip = true; return; }
            if (_rig.abilities.CounterReady) { _v.right.trigger = Time.frameCount % 12 < 4; return; }

            _swing += Time.deltaTime;
            if (_swing > swingEvery) _swing = 0f;
            _v.right.trigger = distance < reach + 0.45f && Mathf.Abs(Turn(at)) < 30f && _swing < 0.08f;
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
