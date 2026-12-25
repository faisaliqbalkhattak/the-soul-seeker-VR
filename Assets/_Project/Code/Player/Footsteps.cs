using UnityEngine;

namespace SoulSeeker
{
    /// A quiet step for every stride. The view itself never bobs.
    public class Footsteps : MonoBehaviour
    {
        [SerializeField] private PlayerRig _rig;
        [SerializeField] private PlayerLeap _leap;
        [SerializeField] private AudioClip _step;
        [SerializeField] private float _stride = 1.35f, _volume = 0.22f;

        private Vector3 _last;
        private float _distance;

        private void Start() => _last = _rig.FeetPosition;

        private void LateUpdate()
        {
            Vector3 feet = _rig.FeetPosition, moved = feet - _last; moved.y = 0f; _last = feet;
            if (_leap.Leaping || _rig.abilities.Countering || moved.magnitude > 0.5f) return;
            if (moved.magnitude < 0.5f * Time.deltaTime) { _distance = _stride * 0.6f; return; }    // the first step comes quickly
            _distance += moved.magnitude;
            if (_distance < _stride) return;
            _distance = 0f;
            if (CombatFx.Instance != null) CombatFx.Instance.PlayAt(_step, feet, _volume, Random.Range(0.9f, 1.1f));
        }
    }
}
