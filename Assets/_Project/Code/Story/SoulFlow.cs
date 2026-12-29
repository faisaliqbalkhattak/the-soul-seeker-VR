using UnityEngine;

namespace SoulSeeker
{
    /// Blue soul pieces that circle a point or stream from one point to another. One particle system, so one draw call.
    public class SoulFlow : MonoBehaviour
    {
        [SerializeField] private ParticleSystem _system;
        [SerializeField] private int _count = 110;
        [SerializeField] private Color _colour = new Color(0.35f, 0.78f, 1f);
        [SerializeField] private float _size = 0.055f;

        private ParticleSystem.Particle[] _p;
        private Vector4[] _seed;
        private float _amount, _target, _time;
        private bool _circle;
        private Transform _from, _to;
        private Vector3 _fromOffset, _toOffset;

        private void Awake()
        {
            _p = new ParticleSystem.Particle[_count]; _seed = new Vector4[_count];
            for (int i = 0; i < _count; i++) _seed[i] = new Vector4(Random.value, Random.value, Random.value, Random.value);
        }

        public void Circle(Transform centre, float amount) { _circle = true; _from = centre; _target = amount; }

        public void Stream(Transform from, Vector3 fromOffset, Transform to, Vector3 toOffset, float amount)
        {
            _circle = false; _from = from; _fromOffset = fromOffset; _to = to; _toOffset = toOffset; _target = amount;
        }

        /// Stops at once, for a change of scene, or lets the pieces run out.
        public void Stop(bool atOnce = false) { _target = 0f; if (atOnce) { _amount = 0f; _system.Clear(); } }

        private void LateUpdate()
        {
            _amount = Mathf.MoveTowards(_amount, _target, Time.deltaTime * 0.9f); _time += Time.deltaTime;
            int shown = _from == null ? 0 : Mathf.RoundToInt(_amount * _count);
            for (int i = 0; i < shown; i++)
            {
                var s = _seed[i]; float size = _size * (0.5f + s.w);
                if (_circle)
                {
                    float a = (s.x + _time * (0.25f + 0.35f * s.y)) * Mathf.PI * 2f, r = 0.45f + 0.5f * s.z;
                    _p[i].position = _from.position + new Vector3(Mathf.Cos(a) * r, 0.15f + 1.75f * s.w + 0.12f * Mathf.Sin(_time * 2f + s.x * 9f), Mathf.Sin(a) * r);
                }
                else
                {
                    float t = Mathf.Repeat(s.x + _time * (0.45f + 0.5f * s.y), 1f), wide = Mathf.Sin(t * Mathf.PI), a = s.z * 6.28f + t * 5f;
                    _p[i].position = Vector3.Lerp(_from.position + _fromOffset, _to.position + _toOffset, t) + new Vector3(Mathf.Cos(a), 0.7f + Mathf.Sin(a) * 0.5f, Mathf.Sin(a)) * (wide * 0.4f * (0.4f + s.w));
                    size *= Mathf.Clamp01(wide * 3f);
                }
                _p[i].startSize = size; _p[i].startColor = _colour; _p[i].rotation3D = new Vector3(s.x, s.y + _time * 0.4f, s.z) * 360f;
                _p[i].remainingLifetime = 1f; _p[i].startLifetime = 1f;
            }
            _system.SetParticles(_p, shown);
        }
    }
}
