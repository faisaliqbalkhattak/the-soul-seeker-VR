using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SoulSeeker
{
    /// Per-scene flow: death restarts the level, taking the fragment returns the colour and loads the next scene.
    public class GameFlow : MonoBehaviour
    {
        [SerializeField] private string _nextScene;
        [SerializeField] private ScreenFader _fader;
        [SerializeField] private ProgressData _progress;
        [SerializeField] private float _endDelay = 4f;
        [SerializeField] private float _colourTime = 3f;

        private static readonly int ColourId = Shader.PropertyToID("_SoulColourAmount");
        private bool _busy;

        private void Start()
        {
            Shader.SetGlobalFloat(ColourId, 0f);
            var rig = PlayerRig.Instance;
            if (rig == null) return;
            if (_progress != null) rig.stats.SetLevel(_progress.playerLevel);
            rig.stats.Heal(rig.stats.MaxHealth);
            rig.stats.Died += OnDied;
            if (_fader != null) _fader.Fade(1f, 0f, 1f);
        }

        private void OnDied() { if (!_busy) StartCoroutine(Restart()); }

        private IEnumerator Restart()
        {
            _busy = true;
            if (_fader != null) _fader.Fade(0f, 1f, 1.5f);
            yield return new WaitForSeconds(2f);
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        public void FragmentTaken()
        {
            if (_busy) return;
            if (_progress != null && PlayerRig.Instance != null) _progress.playerLevel = PlayerRig.Instance.stats.Level;
            StartCoroutine(Finish());
        }

        private IEnumerator Finish()
        {
            _busy = true;
            for (float t = 0f; t < 1f; t += Time.deltaTime / _colourTime) { Shader.SetGlobalFloat(ColourId, t); yield return null; }
            Shader.SetGlobalFloat(ColourId, 1f);
            yield return new WaitForSeconds(_endDelay);
            LoadNext();
        }

        public void LoadNext()
        {
            if (string.IsNullOrEmpty(_nextScene)) return;
            SceneManager.LoadScene(_nextScene);
        }
    }
}
