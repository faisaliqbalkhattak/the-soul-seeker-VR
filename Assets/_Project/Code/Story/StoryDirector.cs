using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SoulSeeker
{
    /// Plays the opening story around the player, who watches from one spot per scene, then loads the first level.
    /// The view is never moved while the player can see: every change of place happens in the dark.
    public class StoryDirector : MonoBehaviour
    {
        [Serializable]
        public class Stage
        {
            public GameObject root;
            public Transform view, scenery;        // the scenery shakes, the floor does not
            public Material sky;
            public Color fog, ambientSky, ambientEquator, ambientGround, sun;
            public float fogStart = 10f, fogEnd = 60f, sunPower = 1f;
            public Vector3 sunAngle = new Vector3(45f, -30f, 0f);
        }

        [Serializable] public class Motion { public string name; public AnimationClip clip; }
        [Serializable] public class Rising { public Transform piece; public Vector3 by; public float delay; public float tilt; [NonSerialized] public Vector3 from; [NonSerialized] public Quaternion turn; }

        private const float Knee = 2f, GettingUp = 4.1f;          // moments in the kneeling clip: down on one knee, and just before he stands

        private enum Place { War, Palace, Dungeon, City, Mind }

        [SerializeField] private StoryData _data;
        [SerializeField] private string _nextScene;
        [SerializeField] private PlayerRig _rig;
        [SerializeField] private ScreenFader _fader;
        [SerializeField] private StorySubtitles _subtitles;
        [SerializeField] private Light _sun;
        [SerializeField] private Stage[] _stages;
        [SerializeField] private Motion[] _motions;
        [Header("People. The stand-ins are used where a model is not installed")]
        [SerializeField] private StoryActor _king;
        [SerializeField] private StoryActor _kingStandIn, _morgat, _morgatStandIn, _soldier;
        [SerializeField] private StoryActor _beloved, _mother, _father, _follower, _enemyKing;
        [SerializeField] private Material _ghost;
        [Header("Things")]
        [SerializeField] private SoulFlow _souls;
        [SerializeField] private Transform _slash, _orb, _anchor;
        [SerializeField] private Renderer _sign;
        [SerializeField] private Transform[] _cages;
        [SerializeField] private Light _glow;
        [SerializeField] private Rising[] _rising;
        [SerializeField] private Transform _ground;
        [Header("Sound")]
        [SerializeField] private AudioSource _song;
        [SerializeField] private AudioSource _drums, _rumble, _voice;
        [SerializeField] private AudioClip _blast, _shatter, _swing, _heartbeat, _charge, _voices, _clear, _wisp, _step, _hurt;

        private static readonly int BaseColour = Shader.PropertyToID("_BaseColor");
        private static readonly Color Soul = new Color(0.35f, 0.78f, 1f), Red = new Color(0.9f, 0.16f, 0.12f), Pink = new Color(1f, 0.35f, 0.6f), Green = new Color(0.3f, 0.75f, 0.45f), Gold = new Color(0.95f, 0.68f, 0.2f);

        private readonly Dictionary<string, AnimationClip> _clips = new Dictionary<string, AnimationClip>();
        private readonly List<GameObject> _temporary = new List<GameObject>();
        private MaterialPropertyBlock _block;
        private StoryActor _theKing, _theMorgat;
        private Stage _stage;
        private Vector3 _sceneryHome;
        private float _shake, _shakeTarget, _drumTarget, _signLight, _signTarget, _held;
        private int _part;
        private bool _leaving;
        private Coroutine _reading;
        private float _lineStart;

        /// For tests and pictures.
        public string Now { get; private set; } = "";

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
            foreach (var m in _motions) _clips[m.name] = m.clip;
            foreach (var r in _rising) { r.from = r.piece.localPosition; r.turn = r.piece.localRotation; }
            foreach (var s in _stages) s.root.SetActive(false);
            _slash.gameObject.SetActive(false); _orb.gameObject.SetActive(false); _glow.enabled = false;
            foreach (var c in _cages) c.gameObject.SetActive(false);
            _theKing = Spawn(_king != null ? _king : _kingStandIn, "King"); _theMorgat = Spawn(_morgat != null ? _morgat : _morgatStandIn, "Morgat");
            // The brothers in their palace stand behind the start menu.
            Show(Place.Palace);
            Put(_theKing, new Vector3(-1.1f, 0f, 1.6f), 115f, "Idle_Loop"); Put(_theMorgat, new Vector3(1.1f, 0f, 1.7f), -115f, "Idle_Loop");
        }

        private void Start()
        {
            _fader.SetColour(Color.black);
            StartCoroutine(Tell());
        }

        private IEnumerator Tell()
        {
            yield return Part(War()); yield return Part(Peace()); yield return Part(Dungeon());
            yield return Part(Betrayal()); yield return Part(LastMoment()); yield return Part(Rise());
            Leave();
        }

        private IEnumerator Part(IEnumerator scene) { yield return scene; _part++; }

        // ------------------------------------------------------------ the six scenes

        /// The throne room on the last night of the war.
        private IEnumerator War()
        {
            yield return Enter(Place.War, 0.8f);
            Put(_theKing, new Vector3(-1.5f, 0f, 1.5f), 75f, "Fixing_Kneeling", Knee, Knee); _theMorgat.gameObject.SetActive(false);
            var holders = new[] { Soldier(new Vector3(-2.35f, 0f, 1.2f), 80f, "Sword_Idle"), Soldier(new Vector3(-2.1f, 0f, 2.3f), 105f, "Sword_Idle") };
            var first = Soldier(new Vector3(1f, 0f, 3f), -100f, "Sword_Idle"); var second = Soldier(new Vector3(2.9f, 0f, 3.3f), -95f, "Sword_Idle");
            var third = Soldier(new Vector3(4.6f, 0f, 4.6f), -140f, "Sword_Idle"); var fourth = Soldier(new Vector3(2.4f, 0f, 5f), 170f, "Sword_Idle");
            var others = new List<StoryActor> { Soldier(new Vector3(-3.3f, 0f, 6.5f), 150f, "Sword_Idle"), Soldier(new Vector3(-1.4f, 0f, 9f), 170f, "Sword_Idle") };
            var tyrant = Person(_enemyKing, new Vector3(0.5f, 0f, 8.4f), 180f, "Idle_FoldArms_Loop");
            var father = Person(_father, new Vector3(0.1f, 0f, 2.9f), -115f, "Fixing_Kneeling", Knee, Knee); var mother = Person(_mother, new Vector3(1.9f, 0f, 3.1f), -110f, "Fixing_Kneeling", Knee, Knee);
            yield return Lit();
            yield return Say(0);

            Subtitle(1); yield return Until(1, 1);
            first.Play(_clips["Sword_Attack"], 0.1f); Sound(_swing); yield return Wait(0.65f); Lose(father, Gold); yield return Wait(1f);
            first.Play(_clips["Sword_Idle"], 0.3f); second.Play(_clips["Sword_Attack"], 0.1f); Sound(_swing); yield return Wait(0.65f); Lose(mother, Green); yield return Wait(0.8f); second.Play(_clips["Sword_Idle"], 0.3f);
            yield return End(1);

            Subtitle(2); var wife = Person(_beloved, new Vector3(-3.9f, 0f, 4.4f), 125f, "Sprint_Loop"); wife.Go(new Vector3(-0.45f, 0f, 1.9f), 1.3f);
            first.Play(_clips["Jog_Fwd_Loop"]); first.Turn(-140f); first.Go(new Vector3(0.75f, 0f, 1.9f), 1.2f);
            yield return Wait(1.25f); wife.Turn(90f); wife.Play(_clips["Idle_Loop"], 0.15f); first.Turn(-90f); first.Play(_clips["Sword_Attack"], 0.1f); Sound(_swing);
            yield return Wait(0.5f); wife.Play(_clips["Hit_Chest"], 0.05f); yield return Wait(0.3f); Lose(wife, Pink); Sound(_heartbeat); _drumTarget = 0f;
            yield return Wait(1f); first.Play(_clips["Walk_Loop"]); first.Turn(35f); first.Go(new Vector3(1.6f, 0f, 5.6f), 3f);
            yield return End(2);

            Subtitle(3); _drumTarget = 1f; first.Turn(170f); first.Play(_clips["Sword_Idle"]);
            Put(_theMorgat, new Vector3(8.5f, 0f, 3.6f), -92f, "Sprint_Loop"); _theMorgat.Go(new Vector3(4f, 0f, 3.35f), 1.6f); Sound(_shatter); yield return Wait(1.6f);
            _theMorgat.Play(_clips["Sword_Idle"], 0.2f); second.Turn(90f); yield return Until(3, 1);
            foreach (var enemy in new[] { second, third, fourth })
            {
                Vector3 to = enemy.transform.position - _theMorgat.transform.position; _theMorgat.Turn(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
                _theMorgat.Play(_clips["Sword_Attack"], 0.1f, 1.5f); Sound(_swing); yield return Wait(0.5f); Lose(enemy, Red); yield return Wait(0.45f);
            }
            var fifth = Soldier(new Vector3(7f, 0f, 4.6f), -100f, "Sprint_Loop"); var sixth = Soldier(new Vector3(3.4f, 0f, 9f), 180f, "Sprint_Loop"); others.Add(fifth); others.Add(sixth);
            fifth.Go(new Vector3(3.7f, 0f, 2.9f), 0.9f); sixth.Go(new Vector3(3f, 0f, 3.9f), 0.9f); yield return Wait(0.85f);
            fifth.Play(_clips["Sword_Idle"]); sixth.Play(_clips["Sword_Idle"]); _theMorgat.Turn(-100f); _theMorgat.Play(_clips["Hit_Chest"], 0.1f); Sound(_hurt); _theMorgat.Go(new Vector3(2.6f, 0f, 2.6f), 0.5f);
            yield return Wait(0.5f); _theMorgat.Play(_clips["Fixing_Kneeling"], 0.3f, 1.5f, 0f, Knee);
            yield return Until(3, 2);
            _drumTarget = 0.3f; tyrant.Play(_clips["Walk_Loop"], 0.3f); tyrant.Go(new Vector3(1.15f, 0f, 2.45f), 4.4f); yield return Wait(4.4f); tyrant.Play(_clips["Idle_Talking_Loop"], 0.3f); tyrant.Turn(-110f);
            yield return Until(3, 3);
            tyrant.Turn(84f); for (int cut = 0; cut < 2; cut++)
            {
                tyrant.Play(_clips["Sword_Attack"], 0.25f, 0.8f); yield return Wait(0.8f); Sound(_swing); Sound(_hurt);
                CombatFx.Instance.Hit(_theMorgat.Bone(HumanBodyBones.Head).position, Vector3.right, Red, false); _theMorgat.Play(_clips["Fixing_Kneeling"], 0.1f, 0.5f, 1.4f, Knee); yield return Wait(1.3f);
            }
            yield return End(3);

            Subtitle(4); Sound(_voices); Sound(_heartbeat); _drumTarget = 0f; _shakeTarget = 0.5f; Glow(_theKing.transform, 1.5f); tyrant.Turn(-110f); tyrant.Play(_clips["Sword_Idle"], 0.4f);
            yield return Until(4, 1);
            _souls.Circle(_theKing.transform, 1f); Sound(_charge); Sound(_blast); foreach (var h in holders) Lose(h, Red);
            _theKing.Play(_clips["Fixing_Kneeling"], 0f, 1.2f, GettingUp); _shakeTarget = 0.8f; Glow(_theKing.transform, 2.8f); yield return Wait(0.9f);
            _theKing.Draw(true); _theKing.Play(_clips["Sword_Idle"], 0.4f); _theKing.Turn(70f); foreach (var o in others) o.Play(_clips["Sword_Block"]); first.Play(_clips["Sword_Block"]);
            yield return Until(4, 2);
            _theKing.Play(_clips["Sword_Attack"], 0.1f); yield return Wait(0.6f);
            Sound(_blast); Sound(_swing); yield return Slash(_theKing.Chest + _theKing.transform.forward * 0.5f, tyrant.Chest, 0.28f);
            Split(tyrant, _theKing.transform.forward); Lose(first, Red); foreach (var o in others) { yield return Wait(0.12f); Lose(o, Red); }
            _theMorgat.Play(_clips["Fixing_Kneeling"], 0f, 0.8f, GettingUp); _shakeTarget = 0f; yield return End(4); yield return Wait(0.8f);
        }

        private IEnumerator Peace()
        {
            yield return Enter(Place.Palace, 0f);
            Put(_theKing, new Vector3(-0.95f, 0f, 1.5f), 90f, "Idle_Loop"); Put(_theMorgat, new Vector3(0.95f, 0f, 1.5f), -90f, "Idle_Loop");
            yield return Lit();
            yield return Say(0);
            _theMorgat.Play(_clips["Idle_Talking_Loop"]); yield return Say(1); _theMorgat.Play(_clips["Idle_FoldArms_Loop"], 0.5f);
            _theKing.Play(_clips["Idle_Talking_Loop"]); yield return Say(2); _theKing.Play(_clips["Idle_Loop"], 0.5f);
            _theMorgat.Turn(20f); _theMorgat.Play(_clips["Walk_Loop"], 0.4f); _theMorgat.Go(new Vector3(3.1f, 0f, 7.6f), 6f); yield return Say(3);
        }

        private IEnumerator Dungeon()
        {
            yield return Enter(Place.Dungeon, 0f);
            Put(_theKing, new Vector3(-7.2f, 0f, 1.9f), 90f, "Idle_Loop"); Put(_theMorgat, new Vector3(0.75f, 0f, 1.35f), 90f, "Idle_Loop"); _theMorgat.gameObject.SetActive(false);
            var follower = Person(_follower, new Vector3(2.5f, 0f, 2.7f), -100f, "Idle_Talking_Loop"); var beloved = Person(_beloved, new Vector3(0.75f, 0f, 1.35f), 90f, "LayToIdle", 0f, 0f);
            yield return Lit();
            yield return Say(0); follower.Play(_clips["Idle_FoldArms_Loop"], 0.5f);

            Subtitle(1); _souls.Circle(_theKing.transform, 0.75f); Glow(_theKing.transform, 1.6f); _theKing.Play(_clips["Sprint_Loop"]); _theKing.Go(new Vector3(-2.7f, 0f, 1.95f), 1.4f);
            yield return Wait(1.35f); _theKing.Play(_clips["Idle_Loop"], 0.25f); yield return Until(1, 1);
            _theKing.Play(_clips["Walk_Loop"], 0.3f, 0.7f); _theKing.Go(new Vector3(-0.85f, 0f, 1.95f), 2.6f); yield return Wait(2.6f); _theKing.Play(_clips["Idle_Loop"], 0.3f); _theKing.Turn(150f);
            yield return End(1);
            Subtitle(2); _theKing.Play(_clips["Fixing_Kneeling"], 0.4f, 1f, 0f, Knee); yield return Until(2, 1);
            Sound(_wisp); _souls.Stream(_theKing.transform, Vector3.up * 0.95f, _anchor, Vector3.up * 0.15f, 0.45f); yield return End(2);

            Subtitle(3); Sound(_heartbeat); Sound(_charge); _signTarget = 1f; Glow(_anchor, 2.5f); _souls.Stream(_theKing.transform, Vector3.up * 0.95f, _anchor, Vector3.zero, 0.8f); _shakeTarget = 0.35f; yield return End(3);

            Subtitle(4); Lose(beloved, Soul); _theMorgat.gameObject.SetActive(true); _theMorgat.Play(_clips["LayToIdle"], 0f, 0.75f); Sound(_shatter); yield return Wait(1.4f); _theMorgat.Turn(-80f);
            _theKing.Play(_clips["Crouch_Idle_Loop"], 0.6f); _theKing.Turn(100f); yield return End(4);

            Subtitle(5); _theMorgat.Play(_clips["Idle_Talking_Loop"], 0.4f); yield return Until(5, 1);
            _theMorgat.Play(_clips["PickUp_Table"], 0.5f, 0.35f); _theMorgat.Go(new Vector3(-0.1f, 0f, 1.75f), 1f); yield return Until(5, 2);
            _theMorgat.Play(_clips["Idle_Loop"], 0.6f); yield return End(5);
        }

        /// Same place, no cut: the king's rage, his fall, the three cages.
        private IEnumerator Betrayal()
        {
            Subtitle(0); _shakeTarget = 0.5f; _drumTarget = 0.6f; Glow(_theKing.transform, 3f); _theKing.Play(_clips["Idle_Loop"], 0.8f);
            yield return Until(0, 1);
            _theKing.Play(_clips["Spell_Simple_Idle_Loop"], 0.35f); Sound(_blast); _drumTarget = 1f; _shakeTarget = 1f; Glow(_theKing.transform, 5f);
            _theMorgat.Play(_clips["Hit_Chest"], 0.1f); _theMorgat.Go(new Vector3(1.7f, 0f, 1.7f), 0.5f);
            _souls.Stream(_theKing.transform, Vector3.up * 1.1f, _anchor, Vector3.zero, 1f); _orb.gameObject.SetActive(true); StartCoroutine(Grow(_orb, 0.05f, 1.2f, 7f));
            yield return Wait(0.8f); _theMorgat.Play(_clips["Idle_Shield_Loop"], 0.4f); yield return End(0);

            Subtitle(1); yield return Until(1, 1); _souls.Stop(); _theKing.Play(_clips["Death01"], 0.25f); Sound(_heartbeat); Glow(_orb, 5f);
            StartCoroutine(Grow(_orb, 1.2f, 1.7f, 3f)); yield return End(1);

            Subtitle(2); _theMorgat.Play(_clips["Idle_Talking_Loop"], 0.4f); yield return Until(2, 1);
            _theMorgat.Play(_clips["Spell_Simple_Shoot"], 0.2f, 0.6f); Sound(_blast); Sound(_shatter); CombatFx.Instance.SoulLight(_orb.position);
            StartCoroutine(Grow(_orb, 1.7f, 0.01f, 0.5f)); yield return Cages(1.6f); Sound(_clear); yield return Until(2, 2);
            _theMorgat.Turn(-95f); _theMorgat.Play(_clips["Idle_Loop"], 0.5f); yield return End(2);

            // The city, seen from a piece of ground that stays where it is.
            yield return Enter(Place.City, 1f);
            _orb.gameObject.SetActive(false); foreach (var c in _cages) c.gameObject.SetActive(false);
            _theKing.gameObject.SetActive(false); Put(_theMorgat, new Vector3(-3.6f, 0f, 9.6f), 160f, "Sword_Idle"); _theMorgat.transform.SetParent(_rising[0].piece, true);
            for (int i = 0; i < 3; i++) { var s = Soldier(new Vector3(-5.9f + i * 1.05f, 0f, 10.4f + (i % 2) * 0.9f), 160f, "Sword_Idle"); s.transform.SetParent(_rising[0].piece, true); }
            yield return Lit();
            _shakeTarget = 1f; StartCoroutine(RaiseCity(10f)); yield return Say(3);
            Glow(_theMorgat.transform, 5f, Red); Sound(_charge); yield return Say(4);
            _theMorgat.transform.SetParent(transform, true);
        }

        private IEnumerator LastMoment()
        {
            yield return Enter(Place.Mind, 0f);
            Put(_theKing, new Vector3(0f, 0f, 2.6f), 90f, "Death01", 60f);
            yield return Lit();
            yield return Say(0);
            var brother = Spawn(_morgat != null ? _morgat : _morgatStandIn, "Memory of Morgat"); _temporary.Add(brother.gameObject); Put(brother, new Vector3(-1.35f, 0.1f, 3.9f), 165f, "Idle_Loop"); brother.Wear(_ghost); Sound(_wisp);
            yield return Say(1);
            var beloved = Person(_beloved, new Vector3(1.35f, 0.1f, 3.9f), 195f, "Idle_Loop"); beloved.Wear(_ghost); Sound(_wisp);
            yield return Say(2);
            Subtitle(3); Sound(_voices); yield return Until(3, 1); Sound(_voices); Sound(_heartbeat); Glow(_theKing.transform, 1.6f, Red); _shakeTarget = 0.4f; yield return End(3);
            _theKing.Play(_clips["LayToIdle"], 0.5f, 0.4f); yield return Say(4);
            Subtitle(5); Sound(_shatter); Lose(brother, Soul); yield return Wait(0.5f); Sound(_shatter); Lose(beloved, Soul); _shakeTarget = 0f; yield return Until(5, 1);
            _theKing.Draw(true); _theKing.Play(_clips["Sword_Idle"], 0.5f); Glow(_theKing.transform, 1.6f); yield return End(5);
        }

        private IEnumerator Rise()
        {
            yield return Enter(Place.City, 0.3f);
            CityUp(); _theMorgat.gameObject.SetActive(false);
            Put(_theKing, new Vector3(0f, 0f, 2f), 150f, "Fixing_Kneeling", Knee, Knee); _theKing.Draw(true, true);
            yield return Lit();
            Subtitle(0); Sound(_heartbeat); Sound(_charge); _shakeTarget = 0.9f; Glow(_theKing.transform, 2f); _souls.Stream(_stage.root.transform, new Vector3(0f, 4.5f, 5f), _theKing.transform, Vector3.up * 0.9f, 0.45f); yield return End(0);
            Subtitle(1); yield return Until(1, 1); Sound(_heartbeat); _theKing.Draw(true); _theKing.Play(_clips["Fixing_Kneeling"], 0f, 0.55f, GettingUp); yield return End(1);
            Subtitle(2); _shakeTarget = 0f; _theKing.Play(_clips["Sword_Idle"], 0.5f); _souls.Circle(_theKing.transform, 0.35f); Sound(_clear); yield return End(2); yield return Wait(0.6f);
        }

        // ------------------------------------------------------------ staging

        /// Darkens the view, changes the set and moves the player there. Lit() brings the light back.
        private IEnumerator Enter(Place place, float drums)
        {
            if (_reading != null) StopCoroutine(_reading);
            _subtitles.Clear(); _fader.Fade(0f, 1f, _data.fade); yield return Wait(_data.fade + 0.05f);
            foreach (var g in _temporary) if (g != null) Destroy(g);
            _temporary.Clear(); _souls.Stop(true); _glow.enabled = false; _shake = _shakeTarget = 0f; _signLight = _signTarget = 0f; _slash.gameObject.SetActive(false);
            _drumTarget = drums; Show(place); Stand();
        }

        private IEnumerator Lit() { yield return null; Stand(); _subtitles.Jump(); _fader.Fade(1f, 0f, _data.fade); yield return Wait(_data.fade * 0.6f); }

        private void Show(Place place)
        {
            if (_stage != null) { _stage.scenery.localPosition = _sceneryHome; _stage.root.SetActive(false); }
            var s = _stage = _stages[(int)place]; s.root.SetActive(true); _sceneryHome = s.scenery.localPosition;
            RenderSettings.skybox = s.sky; RenderSettings.fogColor = s.fog; RenderSettings.fogStartDistance = s.fogStart; RenderSettings.fogEndDistance = s.fogEnd;
            RenderSettings.ambientSkyColor = s.ambientSky; RenderSettings.ambientEquatorColor = s.ambientEquator; RenderSettings.ambientGroundColor = s.ambientGround;
            _sun.color = s.sun; _sun.intensity = s.sunPower; _sun.transform.rotation = Quaternion.Euler(s.sunAngle);
        }

        /// Puts the player on the scene's viewing spot, looking at the stage, wherever they really stand and look.
        private void Stand()
        {
            Vector3 look = _rig.head.forward; look.y = 0f;
            if (look.sqrMagnitude > 0.01f) _rig.transform.rotation = Quaternion.FromToRotation(look.normalized, _stage.view.forward) * _rig.transform.rotation;
            _rig.transform.rotation = Quaternion.Euler(0f, _rig.transform.eulerAngles.y, 0f);
            Vector3 off = _rig.head.position - _rig.transform.position; off.y = 0f;
            _rig.transform.position = _stage.view.position - off;
        }

        private StoryActor Spawn(StoryActor prefab, string title) { var a = Instantiate(prefab, transform); a.name = title; return a; }

        private void Put(StoryActor who, Vector3 at, float yaw, string clip, float from = 0f, float stopAt = float.MaxValue)
        {
            who.gameObject.SetActive(true); who.transform.SetParent(_stage.root.transform, false); who.transform.localScale = Vector3.one;
            who.At(at, yaw); who.Draw(false); who.Play(_clips[clip], 0f, 1f, from, stopAt);
        }

        private StoryActor Soldier(Vector3 at, float yaw, string clip) { var s = Spawn(_soldier, "Soldier"); _temporary.Add(s.gameObject); Put(s, at, yaw, clip, UnityEngine.Random.value); return s; }

        private StoryActor Person(StoryActor prefab, Vector3 at, float yaw, string clip, float from = 0f, float stopAt = float.MaxValue)
        {
            var p = Spawn(prefab, prefab.name); _temporary.Add(p.gameObject); Put(p, at, yaw, clip, from, stopAt); return p;
        }

        /// Shows a line page by page while the scene goes on. Until and End let the action wait for the words.
        private void Subtitle(int line)
        {
            if (_reading != null) StopCoroutine(_reading);
            _lineStart = Time.time; _reading = StartCoroutine(Read(line));
        }

        private IEnumerator Read(int line)
        {
            var l = Line(line);
            for (int i = 0; i < l.pages.Length; i++) { Now = $"{_part}.{line}.{i}"; _subtitles.Say(l, l.pages[i]); yield return Wait(_data.Seconds(l.pages[i])); }
        }

        private StoryData.Line Line(int i) => _data.parts[_part].lines[i];
        private IEnumerator Say(int line) { Subtitle(line); yield return End(line); }
        private IEnumerator Until(int line, int page) { float at = _lineStart + _data.Before(Line(line), page); while (Time.time < at) yield return null; }
        private IEnumerator End(int line) => Until(line, int.MaxValue);
        private static IEnumerator Wait(float seconds) { for (float t = 0f; t < seconds; t += Time.deltaTime) yield return null; }

        // ------------------------------------------------------------ effects

        private void Sound(AudioClip clip) { if (clip != null) _voice.PlayOneShot(clip); }

        private void Lose(StoryActor who, Color colour)
        {
            CombatFx.Instance.Shatter(who.Chest - Vector3.up * 0.3f, Vector3.up * 0.4f, colour, 1.6f); who.gameObject.SetActive(false);
        }

        private void Glow(Transform on, float power) => Glow(on, power, Soul);
        private void Glow(Transform on, float power, Color colour) { _glow.enabled = true; _glow.transform.SetParent(on, false); _glow.transform.localPosition = Vector3.up * 1.3f; _glow.intensity = power; _glow.color = colour; }

        private static IEnumerator Grow(Transform what, float from, float to, float seconds)
        {
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds) { what.localScale = Vector3.one * Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t)); yield return null; }
            what.localScale = Vector3.one * to;
        }

        private IEnumerator Slash(Vector3 from, Vector3 to, float seconds)
        {
            _slash.gameObject.SetActive(true); Vector3 dir = (to - from).normalized; _slash.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(0f, 0f, 28f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds) { _slash.position = from + (to - from) * t; _slash.localScale = Vector3.one * Mathf.Lerp(0.5f, 1.5f, t); yield return null; }
            StartCoroutine(FinishSlash(from, to, 1f, seconds));
        }

        /// The wave flies on through the enemy while the story continues.
        private IEnumerator FinishSlash(Vector3 from, Vector3 to, float t, float seconds)
        {
            for (; t < 4f; t += Time.deltaTime / seconds) { _slash.position = from + (to - from) * t; yield return null; }
            _slash.gameObject.SetActive(false);
        }

        private void Split(StoryActor foe, Vector3 direction)
        {
            Vector3 normal = Quaternion.AngleAxis(28f, direction) * Vector3.up; CombatFx.Instance.Hit(foe.Chest, direction, Soul, true);
            var halves = foe.Cut(foe.Chest - Vector3.up * 0.12f, normal);
            foreach (var h in halves) _temporary.Add(h.gameObject);
            StartCoroutine(Fall(halves, direction, normal));
        }

        private IEnumerator Fall(Transform[] halves, Vector3 direction, Vector3 normal)
        {
            Vector3 slide = Vector3.ProjectOnPlane(Vector3.down, normal).normalized; Vector3 axis = Vector3.Cross(Vector3.up, direction); float speed = 0f;
            for (float t = 0f; t < 1.5f; t += Time.deltaTime)
            {
                if (halves[0] == null) yield break;
                speed += (t < 0.45f ? 0.9f : 6f) * Time.deltaTime;
                if (halves[0].position.y > 0.25f) { halves[0].position += (t < 0.45f ? slide : Vector3.down) * speed * Time.deltaTime; halves[0].Rotate(axis, 38f * Time.deltaTime, Space.World); }
                if (t > 0.6f) halves[1].RotateAround(new Vector3(halves[1].position.x, _stage.root.transform.position.y, halves[1].position.z), axis, 62f * Time.deltaTime);
                yield return null;
            }
            foreach (var h in halves) if (h != null) { CombatFx.Instance.Shatter(h.position, Vector3.up * 0.3f, Red, 0.7f); h.gameObject.SetActive(false); }
        }

        private IEnumerator Cages(float seconds)
        {
            Vector3 from = _orb.position; var home = new Vector3[_cages.Length]; var size = new Vector3[_cages.Length];
            for (int i = 0; i < _cages.Length; i++) { home[i] = _cages[i].position; size[i] = _cages[i].localScale; _cages[i].gameObject.SetActive(true); }
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
            {
                float k = Mathf.SmoothStep(0f, 1f, t);
                for (int i = 0; i < _cages.Length; i++) { _cages[i].position = Vector3.Lerp(from, home[i], k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.8f); _cages[i].localScale = size[i] * Mathf.Lerp(0.15f, 1f, k); }
                yield return null;
            }
            for (int i = 0; i < _cages.Length; i++) { _cages[i].position = home[i]; _cages[i].localScale = size[i]; }
        }

        private IEnumerator RaiseCity(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                foreach (var r in _rising) Lift(r, Mathf.Clamp01((t - r.delay) / (seconds - r.delay)));
                _ground.localPosition = Vector3.down * (45f * Mathf.Pow(Mathf.Clamp01((t - 1f) / seconds), 2f));
                yield return null;
            }
        }

        private void CityUp() { foreach (var r in _rising) Lift(r, 1f); _ground.localPosition = Vector3.down * 45f; }

        private static void Lift(Rising r, float t)
        {
            float k = Mathf.SmoothStep(0f, 1f, t);
            r.piece.localPosition = r.from + r.by * k; r.piece.localRotation = Quaternion.Euler(r.tilt * k, 0f, -r.tilt * 0.6f * k) * r.turn;
        }

        // ------------------------------------------------------------ every frame

        private void Update()
        {
            float dt = Time.deltaTime;
            _shake = Mathf.MoveTowards(_shake, _shakeTarget, dt * 1.2f); float a = _shake * _data.shake, n = Time.time * 13f;
            _stage.scenery.localPosition = _sceneryHome + new Vector3(Mathf.PerlinNoise(n, 0f) - 0.5f, Mathf.PerlinNoise(0f, n) - 0.5f, Mathf.PerlinNoise(n, n) - 0.5f) * (2f * a);
            _rumble.volume = _shake * 0.5f; _drums.volume = Mathf.MoveTowards(_drums.volume, _drumTarget * 0.3f, dt * 0.35f);
            _signLight = Mathf.MoveTowards(_signLight, _signTarget, dt * 0.8f);
            float pulse = _signLight * (0.8f + 0.2f * Mathf.Sin(Time.time * 6f)); _block.SetColor(BaseColour, new Color(0.35f, 0.78f, 1f, 0.05f + 0.95f * pulse)); _sign.SetPropertyBlock(_block);
            Skipping();
        }

        private void Skipping()
        {
            if (_leaving) return;
            bool held = _rig.input.Attack.IsPressed() && Time.timeSinceLevelLoad > 1f;
            _held = held && _armed ? _held + Time.unscaledDeltaTime / _data.skipHold : 0f; _armed |= !held;      // the press on Begin does not count
            _subtitles.Skip(Mathf.Clamp01(_held), true);
            if (_held >= 1f) { StopAllCoroutines(); Leave(); }
        }
        private bool _armed;

        private void Leave() { if (_leaving) return; _leaving = true; StartCoroutine(Leaving()); }

        /// White, like the light of his soul: the player opens his eyes as the king.
        private IEnumerator Leaving()
        {
            _subtitles.Skip(0f, false); _fader.SetColour(Color.white); _fader.Fade(0f, 1f, 1f);
            for (float t = 0f; t < 1.2f; t += Time.deltaTime) { _song.volume *= 1f - Time.deltaTime * 2f; yield return null; }
            SceneManager.LoadScene(_nextScene);
        }
    }
}
