using UnityEngine;

namespace SoulSeeker
{
    /// A panel that opens in front of the player and then stays where it is. Only one is open at a time.
    public class FloatingPanel : MonoBehaviour
    {
        [SerializeField] private GameObject _content;
        [SerializeField] private PanelButton[] _buttons;
        [SerializeField] private float _distance = 1.5f, _drop = 0.12f;

        public bool IsOpen => _content.activeSelf;
        public PanelButton[] Buttons => _buttons;

        protected virtual void Awake() => _content.SetActive(false);

        public virtual void Open()
        {
            var rig = PlayerRig.Instance;
            Vector3 forward = rig.head.forward; forward.y = 0f;
            forward = forward.sqrMagnitude > 0.01f ? forward.normalized : rig.transform.forward;
            transform.position = rig.head.position + forward * _distance + Vector3.down * _drop;
            transform.rotation = Quaternion.LookRotation(forward);
            _content.SetActive(true);
            rig.pointer.Show(this);
        }

        public virtual void Close()
        {
            _content.SetActive(false);
            var rig = PlayerRig.Instance;
            if (rig != null) rig.pointer.Hide(this);
        }
    }
}
