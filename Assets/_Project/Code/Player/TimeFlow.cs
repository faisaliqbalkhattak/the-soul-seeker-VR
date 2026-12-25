using UnityEngine;

namespace SoulSeeker
{
    /// The only place that slows the game down. Head and hands are always tracked at full speed.
    [DefaultExecutionOrder(-150)]
    public class TimeFlow : MonoBehaviour
    {
        [Tooltip("How quickly the speed changes, per real second")] [SerializeField] private float _change = 6f;

        private float _now = 1f;

        /// Wanted speed of the world: 1 = normal.
        public float Slow { get; set; } = 1f;
        /// The test bots play faster than real time.
        public float TestSpeed { get; set; } = 1f;
        /// Seconds since the last frame that slow motion does not stretch. Zero while a menu pauses the game.
        public float RealDelta => Time.timeScale <= 0f ? 0f : Mathf.Min(Time.unscaledDeltaTime, 0.05f) * TestSpeed;

        private void Update()
        {
            if (Time.timeScale <= 0f) return;       // paused by a menu
            _now = Mathf.MoveTowards(_now, Slow, Time.unscaledDeltaTime * _change);
            Time.timeScale = _now * TestSpeed;
        }

        private void OnDisable() => Time.timeScale = 1f;
    }
}
