using System;
using UnityEngine;

namespace SoulSeeker
{
    /// One selectable card on a floating panel.
    public class PanelButton : MonoBehaviour
    {
        [SerializeField] private Collider _area;
        [SerializeField] private Renderer _back;
        [SerializeField] private TextMesh _label;
        [SerializeField] private Color _normal, _hover, _lockedColour;

        private static readonly int ColourId = Shader.PropertyToID("_BaseColor");
        private MaterialPropertyBlock _block;
        private bool _hovered, _locked;

        public event Action Pressed;
        public Collider Area => _area;
        public string Text { get => _label.text; set => _label.text = value; }
        public bool Hovered { set { _hovered = value; Paint(); } }
        public bool Locked { get => _locked; set { _locked = value; Paint(); } }

        private void OnEnable() { _hovered = false; Paint(); }

        public void Press() { if (!_locked) Pressed?.Invoke(); }

        private void Paint()
        {
            _block ??= new MaterialPropertyBlock();
            _block.SetColor(ColourId, _locked ? _lockedColour : _hovered ? _hover : _normal);
            _back.SetPropertyBlock(_block);
        }
    }
}
