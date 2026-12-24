using UnityEngine;

namespace SoulSeeker
{
    /// Stand on a lit pad to leap to its partner. It lights up when its island is cleared.
    public class LeapPad : MonoBehaviour
    {
        [SerializeField] private LeapPad _target;
        [SerializeField] private Island _island;          // empty = always open
        [SerializeField] private GameObject _beacon;
        [SerializeField] private float _radius = 0.8f;
        [SerializeField] private float _standTime = 0.35f;

        private float _stood;
        private bool _armed = true;

        public bool Open => _target != null && (_island == null || _island.IsCleared);
        public LeapPad Target => _target;

        /// The arriving player must step off before this pad works again.
        public void Disarm() => _armed = false;

        private void Update()
        {
            if (_beacon != null && _beacon.activeSelf != Open) _beacon.SetActive(Open);
            var rig = PlayerRig.Instance;
            if (rig == null || !Open) return;
            Vector3 d = rig.FeetPosition - transform.position;
            bool on = new Vector2(d.x, d.z).magnitude < _radius && Mathf.Abs(d.y) < 1.5f;
            if (!on) { _armed = true; _stood = 0f; return; }
            if (!_armed) return;
            _stood += Time.deltaTime;
            if (_stood < _standTime) return;
            var leap = rig.GetComponent<PlayerLeap>();
            if (leap == null || leap.Leaping) return;
            _stood = 0f; _armed = false;
            _target.Disarm();
            leap.LeapTo(_target.transform.position + Vector3.up * 0.05f);
        }
    }
}
