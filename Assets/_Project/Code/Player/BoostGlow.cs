using UnityEngine;

namespace SoulSeeker
{
    /// Blue blade, rising sparks and a hum while boosted. The hum climbs during the last two seconds.
    public class BoostGlow : MonoBehaviour
    {
        [SerializeField] private PlayerRig _rig;
        [SerializeField] private PlayerAbilities _abilities;
        [SerializeField] private Renderer[] _blades;
        [SerializeField] private ParticleSystem[] _sparks;
        [SerializeField] private AudioSource _hum;
        [SerializeField] private Color _metal = Color.white, _soul = Color.blue;

        private static readonly int ColourId = Shader.PropertyToID("_BaseColor");
        private MaterialPropertyBlock _block;
        private float _glow, _shown = -1f, _refused;

        private void Awake() => _block = new MaterialPropertyBlock();
        private void OnEnable() => _abilities.ParryRefused += OnRefused;
        private void OnDisable() => _abilities.ParryRefused -= OnRefused;
        private void OnRefused() => _refused = 0.2f;

        private void Update()
        {
            bool boosted = _rig.stats.Boosted;
            _glow = Mathf.MoveTowards(_glow, boosted ? 1f : 0f, Time.deltaTime * 4f);
            foreach (var s in _sparks)
                if (boosted != s.isEmitting) { if (boosted) s.Play(); else s.Stop(true, ParticleSystemStopBehavior.StopEmitting); }

            if (_glow > 0f && !_hum.isPlaying) _hum.Play(); else if (_glow <= 0f && _hum.isPlaying) _hum.Stop();
            _hum.volume = _glow * 0.22f;
            _hum.pitch = 1f + Mathf.Clamp01((2f - _rig.stats.BoostRemaining) / 2f) * (boosted ? 0.6f : 0f);

            _refused = Mathf.Max(0f, _refused - Time.deltaTime);
            float value = _refused > 0f ? 2f + _refused : _glow;
            if (Mathf.Approximately(value, _shown)) return;
            _shown = value;
            var colour = _refused > 0f ? _metal * 0.45f : Color.Lerp(_metal, _soul, _glow * 0.85f);
            _block.SetColor(ColourId, colour);
            foreach (var b in _blades) b.SetPropertyBlock(_block);
        }
    }
}
