using UnityEngine;

namespace SoulSeeker
{
    /// Health, soul and boost bars on the left wrist. Bars are scaled quads, so no canvas is needed.
    public class WristHud : MonoBehaviour
    {
        [SerializeField] private PlayerStats _stats;
        [SerializeField] private Transform _health, _soul, _boost;

        private void LateUpdate()
        {
            Set(_health, _stats.Health / _stats.MaxHealth);
            Set(_soul, _stats.Soul / _stats.Tuning.maxSoul);
            Set(_boost, _stats.BoostRemaining / _stats.Current.boostDuration);
        }

        private static void Set(Transform bar, float value) => bar.localScale = new Vector3(Mathf.Clamp01(value), 1f, 1f);
    }
}
