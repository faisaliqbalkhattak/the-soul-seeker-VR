using UnityEngine;

namespace SoulSeeker
{
    /// A ray from the right hand that works the open panel. The weapon rests while a panel is open.
    [DefaultExecutionOrder(-50)]
    public class HandPointer : MonoBehaviour
    {
        [SerializeField] private PlayerRig _rig;
        [SerializeField] private LineRenderer _line;
        [SerializeField] private AudioClip _selectClip;
        [SerializeField] private float _length = 3f;

        private PanelButton _hover;

        public FloatingPanel Panel { get; private set; }

        public void Show(FloatingPanel panel)
        {
            if (Panel != null && Panel != panel) Panel.Close();
            Panel = panel;
            _rig.weapon.Blocked = true;
        }

        public void Hide(FloatingPanel panel)
        {
            if (Panel != panel) return;
            Panel = null; _hover = null; _line.enabled = false;
        }

        private void Update()
        {
            // Released one frame late, so the press that closed a panel does not also swing the weapon.
            if (Panel == null) { if (_rig.weapon.Blocked) _rig.weapon.Blocked = false; return; }

            var ray = new Ray(_rig.rightHand.position, _rig.rightHand.forward);
            float reach = _length; PanelButton found = null;
            foreach (var b in Panel.Buttons)
                if (b.isActiveAndEnabled && b.Area.Raycast(ray, out var hit, reach)) { reach = hit.distance; found = b; }
            if (found != _hover)
            {
                if (_hover != null) _hover.Hovered = false;
                _hover = found;
                if (_hover != null) { _hover.Hovered = true; _rig.Pulse(true, 0.15f, 0.03f); }
            }
            _line.enabled = true;
            _line.SetPosition(0, ray.origin + ray.direction * 0.08f);
            _line.SetPosition(1, ray.origin + ray.direction * reach);

            if (_hover == null || !_rig.input.Attack.WasPressedThisFrame()) return;
            _rig.Pulse(true, _hover.Locked ? 0.1f : 0.4f, 0.06f);
            if (!_hover.Locked && CombatFx.Instance != null) CombatFx.Instance.PlayAt(_selectClip, _hover.transform.position, 0.5f);
            _hover.Press();
        }
    }
}
