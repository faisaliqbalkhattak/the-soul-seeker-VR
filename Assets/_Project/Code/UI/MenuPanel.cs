using UnityEngine;
using UnityEngine.SceneManagement;

namespace SoulSeeker
{
    /// The start menu of a new run and, afterwards, the pause menu (left menu button). Both share the comfort page.
    public class MenuPanel : FloatingPanel
    {
        [SerializeField] private ProgressData _progress;
        [SerializeField] private ComfortSettings _settings;
        [SerializeField] private TextMesh _title, _line;
        [SerializeField] private GameObject _main, _comfort;
        [SerializeField] private PanelButton _first, _second, _third, _turn, _vignette, _height, _back;
        [SerializeField] private string _firstScene;
        [Tooltip("Switched off until the player presses Begin. Empty in later levels")]
        [SerializeField] private Behaviour[] _waitForBegin;

        private static readonly string[] VignetteNames = { "off", "low", "high" };
        private bool _starting;

        protected override void Awake()
        {
            base.Awake();
            _first.Pressed += First; _third.Pressed += Third;
            _second.Pressed += () => ShowPage(true); _back.Pressed += () => ShowPage(false);
            _turn.Pressed += () => { _settings.smoothTurn = !_settings.smoothTurn; Changed(); };
            _vignette.Pressed += () => { _settings.vignette = (_settings.vignette + 1) % _settings.vignetteLevels.Length; Changed(); };
            _height.Pressed += () => { _settings.seated = !_settings.seated; Changed(); };
            _starting = _waitForBegin.Length > 0 && !_progress.started;
            if (_starting) foreach (var b in _waitForBegin) b.enabled = false;
            _progress.started |= !_starting;
        }

        private System.Collections.IEnumerator Start()
        {
            if (!_starting) yield break;
            yield return new WaitForSeconds(0.5f);      // the headset needs a moment before its direction is known
            Open();
        }

        private void OnDisable() => Time.timeScale = 1f;

        public override void Open()
        {
            _title.text = _starting ? "THE SOUL SEEKER" : "Paused";
            _line.text = _starting ? "Morgat broke your soul in three. Take it back." : "";
            _first.Text = _starting ? "Begin" : "Resume"; _second.Text = "Comfort"; _third.Text = _starting ? "Quit" : "Start over";
            ShowPage(false);
            base.Open();
            if (!_starting) Time.timeScale = 0f;        // the world waits; head and hands keep moving
        }

        public override void Close() { base.Close(); Time.timeScale = 1f; }

        private void Update()
        {
            var rig = PlayerRig.Instance;
            if (rig == null || _starting || !rig.input.Pause.WasPressedThisFrame()) return;
            if (IsOpen) Close(); else if (!rig.stats.IsDead) Open();
        }

        private void First()
        {
            if (_starting)
            {
                _starting = false; _progress.started = true;
                foreach (var b in _waitForBegin) b.enabled = true;
            }
            Close();
        }

        private void Third()
        {
            if (!_starting) { _progress.Restart(); Close(); SceneManager.LoadScene(_firstScene); return; }
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void Changed() { _settings.Apply(); Describe(); }

        private void ShowPage(bool comfort) { _main.SetActive(!comfort); _comfort.SetActive(comfort); if (comfort) Describe(); }

        private void Describe()
        {
            _turn.Text = _settings.smoothTurn ? "Turning: smooth" : "Turning: in steps";
            _vignette.Text = "Vignette: " + VignetteNames[Mathf.Clamp(_settings.vignette, 0, VignetteNames.Length - 1)];
            _height.Text = _settings.seated ? "Height: seated" : "Height: standing";
        }
    }
}
