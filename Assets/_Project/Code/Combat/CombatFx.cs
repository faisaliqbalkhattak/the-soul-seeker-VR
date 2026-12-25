using UnityEngine;

namespace SoulSeeker
{
    /// Shared, pooled effects: shard bursts and one-shot spatial sounds.
    public class CombatFx : MonoBehaviour
    {
        [SerializeField] private ParticleSystem _shards;
        [SerializeField] private ParticleSystem _sparks;
        [SerializeField] private AudioClip _hitClip, _heavyClip, _shatterClip, _telegraphClip, _parryClip, _wispClip, _blastClip, _hurtClip, _clearClip;
        [SerializeField] private int _voices = 12;
        [Tooltip("Metres within which a sound is at full volume, so every enemy in reach is heard clearly")]
        [SerializeField] private float _fullVolumeDistance = 2.5f;

        private AudioSource[] _pool;
        private int _next;

        public static CombatFx Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        private void OnEnable() => Instance = this;
        private void OnDisable() { if (Instance == this) Instance = null; }

        private void Awake()
        {
            _pool = new AudioSource[_voices];
            for (int i = 0; i < _voices; i++)
            {
                var go = new GameObject("Voice " + i);
                go.transform.SetParent(transform);
                var s = go.AddComponent<AudioSource>();
                s.playOnAwake = false; s.spatialBlend = 1f; s.minDistance = _fullVolumeDistance; s.maxDistance = 25f;
                _pool[i] = s;
            }
        }

        public void PlayAt(AudioClip clip, Vector3 point, float volume = 1f, float pitch = 1f)
        {
            if (clip == null) return;
            var s = _pool[_next]; _next = (_next + 1) % _pool.Length;
            s.transform.position = point; s.clip = clip; s.volume = volume; s.pitch = pitch; s.Play();
        }

        public void Hit(Vector3 point, Vector3 direction, Color colour, bool heavy)
        {
            Burst(_shards, point, direction, colour, heavy ? 15 : 7, 2.2f, 0.03f);
            PlayAt(heavy ? _heavyClip : _hitClip, point, 1f, Random.Range(0.92f, 1.08f));
        }

        public void Shatter(Vector3 centre, Vector3 direction, Color colour, float height)
        {
            for (int i = 0; i < 40; i++)
            {
                var p = centre + new Vector3(Random.Range(-0.22f, 0.22f), Random.Range(-0.5f, 0.5f) * height, Random.Range(-0.18f, 0.18f));
                Burst(_shards, p, direction, colour, 1, 2.6f, 0.02f);
            }
            PlayAt(_shatterClip, centre);
        }

        public void Telegraph(Vector3 point) => PlayAt(_telegraphClip, point, 0.8f);
        public void Wisp(Vector3 point) => PlayAt(_wispClip, point, 0.9f);
        public void Blast(Vector3 point) => PlayAt(_blastClip, point);
        public void Hurt(Vector3 point) => PlayAt(_hurtClip, point, 0.9f);
        public void Clear(Vector3 point) => PlayAt(_clearClip, point);

        public void Parry(Vector3 point)
        {
            Burst(_sparks, point, Vector3.up, new Color(0.25f, 0.72f, 1f), 24, 3.5f, 0.02f);
            PlayAt(_parryClip, point);
        }

        /// Light that leaves the king's body as the Soul Blast begins.
        public void SoulLight(Vector3 point) => Burst(_sparks, point, Vector3.up, new Color(0.45f, 0.85f, 1f), 60, 7f, 0.1f);

        /// An enemy dissolving in the blast.
        public void Consumed(Vector3 centre, Vector3 direction, float height) => Shatter(centre, direction, new Color(0.35f, 0.78f, 1f), height);

        private static void Burst(ParticleSystem system, Vector3 point, Vector3 direction, Color colour, int count, float speed, float spread)
        {
            if (system == null) return;
            var emit = new ParticleSystem.EmitParams { startColor = colour };
            for (int i = 0; i < count; i++)
            {
                emit.position = point + Random.insideUnitSphere * spread;
                emit.velocity = (direction * 0.6f + Random.insideUnitSphere + Vector3.up * 0.5f) * speed * Random.Range(0.4f, 1f);
                emit.startSize = Random.Range(0.03f, 0.09f);
                emit.rotation3D = Random.insideUnitSphere * 360f;
                system.Emit(emit, 1);
            }
        }
    }
}
