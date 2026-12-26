using UnityEngine;

namespace SoulSeeker
{
    /// White fade, red hurt edge, leap vignette and the blue of the Soul Blast, drawn on one quad in front of the eyes.
    public class ScreenFader : MonoBehaviour
    {
        [SerializeField] private Renderer _quad;
        [SerializeField] private PlayerStats _stats;

        private static readonly int FadeId = Shader.PropertyToID("_Fade");
        private static readonly int HurtId = Shader.PropertyToID("_Hurt");
        private static readonly int VignetteId = Shader.PropertyToID("_Vignette");
        private static readonly int SoulId = Shader.PropertyToID("_Soul");
        private static readonly int BeatId = Shader.PropertyToID("_Beat");
        private static readonly int ColourId = Shader.PropertyToID("_FadeColour");
        private MaterialPropertyBlock _block;
        private Color _colour = Color.white;
        private float _fade, _from, _to, _time, _duration, _hurt, _vignette, _vignetteTarget, _soul, _beat, _dying;

        private void Awake() { _block = new MaterialPropertyBlock(); Push(); }
        private void OnEnable() { if (_stats != null) _stats.Hurt += OnHurt; }
        private void OnDisable() { if (_stats != null) _stats.Hurt -= OnHurt; }

        private void OnHurt(float amount)
        {
            _hurt = 1f;
            var rig = PlayerRig.Instance;
            if (rig == null) return;
            rig.PulseBoth(0.5f, 0.15f);
            if (CombatFx.Instance != null) CombatFx.Instance.Hurt(rig.head.position);
        }

        public void Fade(float from, float to, float seconds) { _from = from; _to = to; _duration = seconds; _time = 0f; _fade = from; Push(); }
        /// White in the levels, black between the scenes of the story.
        public void SetColour(Color colour) => _colour = colour;
        public float Vignette => _vignette;
        /// Blue energy over the whole view.
        public void SetSoul(float amount) => _soul = amount;
        /// Red edges after a Soul Blast.
        public void SetDying(float amount) => _dying = amount;
        /// One blue pulse from the edges.
        public void Beat() => _beat = 1f;
        public void SetVignette(float amount) => _vignetteTarget = amount;

        private void Update()
        {
            if (_time < _duration) { _time += Time.deltaTime; _fade = Mathf.Lerp(_from, _to, _time / _duration); }
            _hurt = Mathf.MoveTowards(_hurt, 0f, Time.deltaTime / 0.3f);
            _beat = Mathf.MoveTowards(_beat, 0f, Time.unscaledDeltaTime / 0.6f);
            _vignette = Mathf.MoveTowards(_vignette, _vignetteTarget, Time.deltaTime * 6f);
            Push();
        }

        private void Push()
        {
            bool visible = _fade > 0.001f || _hurt > 0.001f || _vignette > 0.001f || _soul > 0.001f || _beat > 0.001f || _dying > 0.001f;
            if (_quad.enabled != visible) _quad.enabled = visible;   // costs nothing when idle
            if (!visible) return;
            _block.SetFloat(FadeId, _fade); _block.SetColor(ColourId, _colour); _block.SetFloat(HurtId, Mathf.Max(_hurt, _dying)); _block.SetFloat(SoulId, _soul); _block.SetFloat(BeatId, _beat); _block.SetFloat(VignetteId, _vignette);
            _quad.SetPropertyBlock(_block);
        }
    }
}
