using UnityEngine;

namespace SoulSeeker
{
    /// Subtitles low in the view. They trail behind the head and only move when the player has turned away from them.
    public class StorySubtitles : MonoBehaviour
    {
        [SerializeField] private Transform _panel, _skipBar;
        [SerializeField] private GameObject _back;
        [SerializeField] private TextMesh _speaker, _text, _skip;
        [SerializeField] private float _distance = 1.7f, _drop = 0.955f;
        [SerializeField] private Color _thought = Color.white, _king = Color.white, _morgat = Color.white, _follower = Color.white;

        private bool _following = true, _jump = true;

        private void Awake() { Clear(); Skip(0f, false); }

        public void Say(StoryData.Line line, string page)
        {
            Color c = line.speaker == StoryData.Speaker.King ? _king : line.speaker == StoryData.Speaker.Morgat ? _morgat : line.speaker == StoryData.Speaker.Follower ? _follower : _thought;
            _speaker.text = line.speaker == StoryData.Speaker.Thought ? "" : line.speaker.ToString().ToUpperInvariant();
            _speaker.color = c; _text.text = page; _text.color = line.speaker == StoryData.Speaker.Thought ? _thought : Color.white;
            _back.SetActive(true);
        }

        public void Clear() { _speaker.text = _text.text = ""; _back.SetActive(false); }
        public void Jump() => _jump = true;

        public void Skip(float held, bool visible)
        {
            _skip.gameObject.SetActive(visible);
            _skipBar.gameObject.SetActive(held > 0.01f); _skipBar.localScale = new Vector3(held, 1f, 1f);
        }

        private void LateUpdate()
        {
            var rig = PlayerRig.Instance;
            if (rig == null) return;
            Vector3 forward = rig.head.forward; forward.y = 0f;
            if (forward.sqrMagnitude < 0.01f) return;
            Vector3 goal = rig.head.position + forward.normalized * _distance + Vector3.down * _drop;
            float gap = Vector3.Distance(goal, _panel.position);
            if (gap > 0.75f) _following = true;
            if (gap < 0.05f) _following = false;
            if (_jump || gap > 3f) { _panel.position = goal; _jump = false; }
            else if (_following) _panel.position = Vector3.Lerp(_panel.position, goal, 1f - Mathf.Exp(-5f * Time.unscaledDeltaTime));
            _panel.rotation = Quaternion.LookRotation(_panel.position - rig.head.position);
        }
    }
}
