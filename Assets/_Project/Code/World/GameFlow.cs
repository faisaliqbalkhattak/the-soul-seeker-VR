using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SoulSeeker
{
    /// Per-scene flow: death restarts the level; taking the fragment sends a wave of colour through the world,
    /// then loads the next scene.
    public class GameFlow : MonoBehaviour
    {
        [SerializeField] private string _nextScene;
        [SerializeField] private ScreenFader _fader;
        [SerializeField] private ProgressData _progress;
        [Tooltip("Player level on entering this scene. Level 1 also starts a fresh king")]
        [SerializeField, Range(1, 3)] private int _entryLevel = 1;
        [SerializeField] private EndPanel _endPanel;      // only in the last level
        [SerializeField] private Light _sun;
        [SerializeField] private float _endDelay = 3f;
        [SerializeField] private float _waveTime = 3f;
        [SerializeField] private float _waveRadius = 110f;
        [SerializeField] private Color _accentFog = Color.white;

        private static readonly int WaveId = Shader.PropertyToID("_SoulWave");   // xyz = origin, w = radius
        private bool _busy;

        private void Start()
        {
            Shader.SetGlobalVector(WaveId, Vector4.zero);
            var rig = PlayerRig.Instance;
            if (rig == null) return;
            if (_entryLevel == 1) { _progress.playerLevel = 1; _progress.health = -1f; _progress.weapon = 0; }
            _progress.playerLevel = Mathf.Max(_progress.playerLevel, _entryLevel);
            rig.stats.Restore(_progress.playerLevel, _progress.health);
            rig.weapons.Equip(_progress.weapon);
            rig.stats.Died += OnDied;
            if (Application.isMobilePlatform && _sun != null) _sun.shadows = LightShadows.None;   // too costly on a standalone headset
            if (_fader != null) _fader.Fade(1f, 0f, 1f);
        }

        private void Update() { if (!_busy && _progress.started) _progress.time += Time.deltaTime; }

        private void OnDisable() => Shader.SetGlobalVector(WaveId, Vector4.zero);

        private void OnDied() { if (!_busy) StartCoroutine(Restart()); }

        private IEnumerator Restart()
        {
            _busy = true; _progress.deaths++;
            if (_progress.fullHealthAfterDeath) _progress.health = -1f;
            if (_fader != null) _fader.Fade(0f, 1f, 1.5f);
            yield return new WaitForSeconds(2f);
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        public void FragmentTaken(Vector3 origin)
        {
            if (_busy) return;
            var stats = PlayerRig.Instance.stats;
            _progress.playerLevel = stats.Level; _progress.health = stats.Health;
            StartCoroutine(Finish(origin));
        }

        private IEnumerator Finish(Vector3 origin)
        {
            _busy = true;
            Color fog = RenderSettings.fogColor;
            for (float t = 0f; t < 1f; t += Time.deltaTime / _waveTime)
            {
                Shader.SetGlobalVector(WaveId, new Vector4(origin.x, origin.y, origin.z, _waveRadius * t * t));
                RenderSettings.fogColor = Color.Lerp(fog, _accentFog, t);
                yield return null;
            }
            Shader.SetGlobalVector(WaveId, new Vector4(origin.x, origin.y, origin.z, _waveRadius));
            yield return new WaitForSeconds(_endDelay);
            if (_endPanel != null) _endPanel.Open();
            if (string.IsNullOrEmpty(_nextScene)) yield break;
            if (_fader != null) _fader.Fade(0f, 1f, 1f);
            yield return new WaitForSeconds(1.1f);
            LoadNext();
        }

        public void LoadNext()
        {
            if (!string.IsNullOrEmpty(_nextScene)) SceneManager.LoadScene(_nextScene);
        }
    }
}
