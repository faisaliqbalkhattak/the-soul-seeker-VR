using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;

namespace SoulSeeker
{
    /// Applies the comfort settings to the rig and narrows the view while the game moves the player.
    public class Comfort : MonoBehaviour
    {
        [SerializeField] private ComfortSettings _settings;
        [SerializeField] private ScreenFader _fader;
        [SerializeField] private PlayerLeap _leap;
        [SerializeField] private PlayerAbilities _abilities;
        [SerializeField] private Transform _cameraOffset;
        [SerializeField] private ControllerInputActionManager _rightHand;

        private Vector3 _lastPosition;
        private float _lastYaw, _raise, _height;

        /// Metres added for a seated player.
        public float Raise => _raise;

        private void Awake() => _settings.Load();
        private void OnEnable() => _settings.Changed += Apply;
        private void OnDisable() => _settings.Changed -= Apply;
        private void Start() { _lastPosition = transform.position; Apply(); }

        private void Apply()
        {
            _rightHand.smoothTurnEnabled = _settings.smoothTurn;
            float raise = _settings.seated ? _settings.seatedRaise : 0f;
            _cameraOffset.localPosition += Vector3.up * (raise - _raise);
            _raise = raise; _height = _cameraOffset.localPosition.y;
        }

        private void LateUpdate()
        {
            if (!Mathf.Approximately(_cameraOffset.localPosition.y, _height)) { _raise = 0f; Apply(); }   // a headset that starts late resets the height
            float dt = Time.deltaTime;
            Vector3 step = transform.position - _lastPosition; step.y = 0f;
            float turn = Mathf.Abs(Mathf.DeltaAngle(_lastYaw, transform.eulerAngles.y));
            _lastPosition = transform.position; _lastYaw = transform.eulerAngles.y;
            if (_leap.Leaping || dt <= 0f) return;      // the leap sets its own, full vignette
            if (_abilities.Countering) { _fader.SetVignette(0.9f); return; }     // the dash is faster than walking
            bool moving = step.magnitude > 0.3f * dt || (turn > 5f * dt && turn < 20f);
            _fader.SetVignette(moving ? _settings.vignetteLevels[_settings.vignette] : 0f);
        }
    }
}
