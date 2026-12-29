using UnityEngine;

namespace SoulSeeker
{
    /// While blocking, the left gauntlet supports the far part of the weapon. Only the picture moves, tracking is untouched.
    public class GuardHand : MonoBehaviour
    {
        [SerializeField] private PlayerRig _rig;
        [SerializeField] private Transform _gauntlet;
        [SerializeField] private float _time = 0.12f;

        private Vector3 _home;
        private float _weight;

        private void Awake() => _home = _gauntlet.localPosition;

        private void LateUpdate()
        {
            _weight = Mathf.MoveTowards(_weight, _rig.abilities.Guarding ? 1f : 0f, Time.deltaTime / _time);
            Vector3 rest = _gauntlet.parent.TransformPoint(_home);
            _gauntlet.position = _weight <= 0f ? rest : Vector3.Lerp(rest, _rig.weapon.Support, Mathf.SmoothStep(0f, 1f, _weight));
        }
    }
}
