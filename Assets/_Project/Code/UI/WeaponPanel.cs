using System;
using UnityEngine;

namespace SoulSeeker
{
    /// Left secondary button, out of combat: pick a weapon.
    public class WeaponPanel : FloatingPanel
    {
        [Serializable]
        public class Card { public PanelButton button; public Transform model; public Renderer[] parts; [NonSerialized] public Material[] materials; }

        [SerializeField] private Card[] _cards;
        [SerializeField] private Material _silhouette;
        [SerializeField] private float _turnSpeed = 40f;

        public event Action Opened;

        protected override void Awake()
        {
            base.Awake();
            for (int i = 0; i < _cards.Length; i++)
            {
                int index = i; var card = _cards[i];
                card.materials = new Material[card.parts.Length];
                for (int p = 0; p < card.parts.Length; p++) card.materials[p] = card.parts[p].sharedMaterial;
                card.button.Pressed += () => { PlayerRig.Instance.weapons.Equip(index); Close(); };
            }
        }

        public override void Open()
        {
            var weapons = PlayerRig.Instance.weapons;
            for (int i = 0; i < _cards.Length; i++)
            {
                var card = _cards[i]; var data = weapons.Data(i); bool locked = !weapons.Unlocked(i);
                float swing = data.lightCombo[0].windUp + data.lightCombo[0].active + data.lightCombo[0].recovery;
                card.button.Locked = locked;
                card.button.Text = locked ? $"{data.displayName}\nneeds level {data.requiredPlayerLevel}" : $"{data.displayName}{(weapons.Current == i ? " (in hand)" : "")}\nreach {data.reach:0.0} m, {1f / swing:0.0} hits/s";
                for (int p = 0; p < card.parts.Length; p++) card.parts[p].sharedMaterial = locked ? _silhouette : card.materials[p];
            }
            base.Open();
            Opened?.Invoke();
        }

        private void Update()
        {
            var rig = PlayerRig.Instance;
            if (rig == null) return;
            var island = Island.At(rig.FeetPosition);
            bool fighting = island != null && island.InCombat;
            if (IsOpen && (fighting || rig.stats.IsDead)) Close();
            if (rig.input.WeaponPanel.WasPressedThisFrame())
            {
                if (IsOpen) Close();
                else if (!fighting && !rig.stats.IsDead && rig.pointer.Panel == null) Open();
                else rig.Pulse(false, 0.1f, 0.05f);
            }
            if (!IsOpen) return;
            foreach (var c in _cards) c.model.Rotate(0f, _turnSpeed * Time.deltaTime, 0f, Space.World);
        }
    }
}
