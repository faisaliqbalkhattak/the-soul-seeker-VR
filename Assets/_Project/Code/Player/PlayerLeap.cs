using System;
using UnityEngine;

namespace SoulSeeker
{
    /// Carries the rig along an arc at constant pace. The view is never rotated.
    public class PlayerLeap : MonoBehaviour
    {
        [SerializeField] private PlayerRig _rig;
        [SerializeField] private CharacterController _body;
        [SerializeField] private GameObject _locomotion;
        [SerializeField] private ScreenFader _fader;
        [SerializeField] private float _duration = 0.9f;
        [SerializeField] private float _arcHeight = 1.6f;

        private Vector3 _from, _to;
        private float _t = -1f;

        public bool Leaping => _t >= 0f;
        public event Action Landed;

        /// Moves so that the headset, not the play-space centre, ends above the target.
        public void LeapTo(Vector3 feetTarget)
        {
            if (Leaping) return;
            Vector3 headOffset = _rig.head.position - transform.position; headOffset.y = 0f;
            _from = transform.position;
            _to = feetTarget - headOffset;
            _t = 0f;
            _rig.stats.Invulnerable = true;
            if (_body != null) _body.enabled = false;
            if (_locomotion != null) _locomotion.SetActive(false);
            if (_fader != null) _fader.SetVignette(1f);
            _rig.PulseBoth(0.3f, 0.1f);
        }

        private void Update()
        {
            if (_t < 0f) return;
            _t += Time.deltaTime / _duration;
            float t = Mathf.Clamp01(_t);
            Vector3 p = Vector3.Lerp(_from, _to, t);
            p.y += Mathf.Sin(t * Mathf.PI) * _arcHeight;
            transform.position = p;
            if (_t < 1f) return;
            _t = -1f;
            transform.position = _to;
            if (_body != null) _body.enabled = true;
            if (_locomotion != null) _locomotion.SetActive(true);
            if (_fader != null) _fader.SetVignette(0f);
            _rig.stats.Invulnerable = false;
            _rig.PulseBoth(0.5f, 0.12f);
            Landed?.Invoke();
        }
    }
}
