using UnityEngine;
using UnityEngine.SceneManagement;

namespace SoulSeeker
{
    /// Shown after the last fragment: time, deaths and the way back to the start.
    public class EndPanel : FloatingPanel
    {
        [SerializeField] private ProgressData _progress;
        [SerializeField] private TextMesh _score;
        [SerializeField] private PanelButton _again;
        [SerializeField] private string _firstScene;

        protected override void Awake()
        {
            base.Awake();
            _again.Pressed += () => { _progress.Restart(); Close(); SceneManager.LoadScene(_firstScene); };
        }

        public override void Open()
        {
            int seconds = Mathf.RoundToInt(_progress.time);
            _score.text = $"Time {seconds / 60}:{seconds % 60:00}     Deaths {_progress.deaths}";
            base.Open();
        }
    }
}
