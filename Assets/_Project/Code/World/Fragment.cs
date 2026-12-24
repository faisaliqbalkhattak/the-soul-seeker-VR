using UnityEngine;

namespace SoulSeeker
{
    /// The soul fragment at the end of a level. Appears usable once its island is cleared; touch it to finish.
    public class Fragment : MonoBehaviour
    {
        [SerializeField] private Island _island;
        [SerializeField] private GameFlow _flow;
        [SerializeField] private GameObject _shell;       // the cage that hides it until the island is cleared
        [SerializeField] private float _handRadius = 0.45f;
        [SerializeField] private float _bodyRadius = 0.9f;
        private bool _taken;

        private void Update()
        {
            bool open = _island == null || _island.IsCleared;
            if (_shell != null && _shell.activeSelf == open) _shell.SetActive(!open);
            var rig = PlayerRig.Instance;
            if (_taken || !open || rig == null || rig.stats.IsDead) return;
            Vector3 flat = rig.head.position - transform.position; flat.y = 0f;
            bool touched = Vector3.Distance(rig.leftHand.position, transform.position) < _handRadius
                        || Vector3.Distance(rig.rightHand.position, transform.position) < _handRadius
                        || flat.magnitude < _bodyRadius;
            if (!touched) return;
            _taken = true;
            rig.stats.LevelUp();
            rig.PulseBoth(1f, 0.5f);
            if (CombatFx.Instance != null) CombatFx.Instance.Clear(transform.position);
            if (_flow != null) _flow.FragmentTaken();
            gameObject.SetActive(false);
        }
    }
}
