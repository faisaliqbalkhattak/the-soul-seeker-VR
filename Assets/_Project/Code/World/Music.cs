using UnityEngine;

namespace SoulSeeker
{
    /// A quiet pad all the time, with drums that fade in during a fight. Both loops have the same length and start together.
    public class Music : MonoBehaviour
    {
        [SerializeField] private AudioSource _calm, _fight;
        [SerializeField] private float _calmVolume = 0.35f, _fightVolume = 0.45f, _fadeIn = 1.5f, _fadeOut = 3f;

        private void Start()
        {
            double at = AudioSettings.dspTime + 0.2;
            _calm.volume = _calmVolume; _fight.volume = 0f;
            _calm.PlayScheduled(at); _fight.PlayScheduled(at);
        }

        private void Update()
        {
            var rig = PlayerRig.Instance;
            var island = rig != null ? Island.At(rig.FeetPosition) : null;
            bool fighting = island != null && island.InCombat && !rig.stats.IsDead;
            _fight.volume = Mathf.MoveTowards(_fight.volume, fighting ? _fightVolume : 0f, _fightVolume * Time.unscaledDeltaTime / (fighting ? _fadeIn : _fadeOut));
        }
    }
}
