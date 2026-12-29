using UnityEngine;

namespace SoulSeeker
{
    /// Health and boost bars on the left wrist. After a Soul Blast the health bar is empty and the blue bar shows the time left. Bars are scaled quads, so no canvas is needed.
    public class WristHud : MonoBehaviour
    {
        [SerializeField] private PlayerStats _stats;
        [SerializeField] private Transform _health, _time, _boost;

        private void LateUpdate()
        {
            Set(_health, _stats.Health / _stats.MaxHealth);
            Set(_time, _stats.Exhausted ? _stats.TimeLeft / _stats.Tuning.exhaustedTime : 0f);
            Set(_boost, _stats.BoostRemaining / _stats.Current.boostDuration);
        }

        private static void Set(Transform bar, float value) => bar.localScale = new Vector3(Mathf.Clamp01(value), 1f, 1f);
    }
}
