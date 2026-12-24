using UnityEngine;

namespace SoulSeeker
{
    /// White fade, red hurt edge and leap vignette, drawn on one quad in front of the eyes.
    public class ScreenFader : MonoBehaviour
    {
        [SerializeField] private Renderer _quad;
        [SerializeField] private PlayerStats _stats;

        private static readonly int FadeId = Shader.PropertyToID("_Fade");
        private static readonly int HurtId = Shader.PropertyToID("_Hurt");
        private static readonly int VignetteId = Shader.PropertyToID("_Vignette");
        private MaterialPropertyBlock _block;
        private float _fade, _from, _to, _time, _duration, _hurt, _vignette, _vignetteTarget;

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
        public float Vignette => _vignette;
        public void SetVignette(float amount) => _vignetteTarget = amount;

        private void Update()
        {
            if (_time < _duration) { _time += Time.deltaTime; _fade = Mathf.Lerp(_from, _to, _time / _duration); }
            _hurt = Mathf.MoveTowards(_hurt, 0f, Time.deltaTime / 0.3f);
            _vignette = Mathf.MoveTowards(_vignette, _vignetteTarget, Time.deltaTime * 6f);
            Push();
        }

        private void Push()
        {
            bool visible = _fade > 0.001f || _hurt > 0.001f || _vignette > 0.001f;
            if (_quad.enabled != visible) _quad.enabled = visible;   // costs nothing when idle
            if (!visible) return;
            _block.SetFloat(FadeId, _fade); _block.SetFloat(HurtId, _hurt); _block.SetFloat(VignetteId, _vignette);
            _quad.SetPropertyBlock(_block);
        }
    }
}
