using UnityEngine;

namespace SoulSeeker
{
    /// The seconds left after a Soul Blast, low in the view, with a heartbeat that quickens.
    public class LifeTimer : MonoBehaviour
    {
        [SerializeField] private PlayerStats _stats;
        [SerializeField] private ScreenFader _fader;
        [SerializeField] private TextMesh _text;
        [SerializeField] private AudioClip _heartbeat;

        private static readonly string[] Numbers = MakeNumbers();
        private float _phase;
        private int _shown = -1;

        private static string[] MakeNumbers() { var n = new string[61]; for (int i = 0; i < n.Length; i++) n[i] = i.ToString(); return n; }

        private void Update()
        {
            bool dying = _stats.Exhausted && !_stats.IsDead;
            if (_text.gameObject.activeSelf != dying) { _text.gameObject.SetActive(dying); _shown = -1; _phase = 0f; }
            if (!dying) { _fader.SetDying(0f); return; }
            int seconds = Mathf.Clamp(Mathf.CeilToInt(_stats.TimeLeft), 0, Numbers.Length - 1);
            if (seconds != _shown) { _shown = seconds; _text.text = Numbers[seconds]; }

            float urgency = 1f - Mathf.Clamp01(_stats.TimeLeft / _stats.Tuning.exhaustedTime);
            float before = _phase;
            _phase = (_phase + Time.deltaTime * Mathf.Lerp(1f, 2f, urgency)) % 1f;       // never faster than two blinks a second
            _fader.SetDying(Mathf.Lerp(0.3f, 1f, 0.5f + 0.5f * Mathf.Cos(_phase * Mathf.PI * 2f)));
            if (_phase >= before && before > 0f) return;
            if (CombatFx.Instance != null) CombatFx.Instance.PlayAt(_heartbeat, _fader.transform.position + Vector3.up, 0.7f);
            var rig = PlayerRig.Instance; if (rig != null) rig.PulseBoth(0.35f, 0.08f);
        }
    }
}
