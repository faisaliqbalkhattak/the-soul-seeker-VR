using UnityEngine;

namespace SoulSeeker
{
    /// The soul fragment at the end of a level. Its cage opens when the island is cleared and it floats down
    /// to the player's reach. Touching it finishes the level.
    public class Fragment : MonoBehaviour
    {
        [SerializeField] private Island _island;
        [SerializeField] private GameFlow _flow;
        [SerializeField] private GameObject _shell;       // the cage
        [SerializeField] private Vector3 _openOffset;     // where it floats to once free
        [SerializeField] private float _openTime = 2f;
        [SerializeField] private float _handRadius = 0.45f;
        [SerializeField] private float _bodyRadius = 0.7f;

        private Vector3 _home;
        private float _moved;
        private bool _taken;

        public bool IsOpen { get; private set; }

        private void Awake() => _home = transform.position;

        private void Update()
        {
            if (_taken) return;
            if (!IsOpen)
            {
                if (_island != null && !_island.IsCleared) return;
                IsOpen = true;
                if (_shell != null) _shell.SetActive(false);
            }
            _moved = Mathf.MoveTowards(_moved, 1f, Time.deltaTime / _openTime);
            transform.position = _home + _openOffset * Mathf.SmoothStep(0f, 1f, _moved);

            var rig = PlayerRig.Instance;
            if (_moved < 1f || rig == null || rig.stats.IsDead) return;
            Vector3 flat = rig.head.position - transform.position; flat.y = 0f;
            bool touched = Vector3.Distance(rig.leftHand.position, transform.position) < _handRadius
                        || Vector3.Distance(rig.rightHand.position, transform.position) < _handRadius
                        || flat.magnitude < _bodyRadius;
            if (!touched) return;
            _taken = true;
            rig.stats.LevelUp();
            rig.PulseBoth(1f, 0.5f);
            if (CombatFx.Instance != null) CombatFx.Instance.Clear(transform.position);
            if (_flow != null) _flow.FragmentTaken(transform.position);
            gameObject.SetActive(false);
        }
    }
}
