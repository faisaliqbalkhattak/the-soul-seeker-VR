using System;
using UnityEngine;

namespace SoulSeeker
{
    /// The weapons the king owns. One is in the hand; higher player levels unlock more.
    public class PlayerWeapons : MonoBehaviour
    {
        [Serializable]
        public class Slot { public WeaponData data; public Transform pivot, bladeBase, bladeTip; public TrailRenderer trail; }

        [SerializeField] private PlayerRig _rig;
        [SerializeField] private ProgressData _progress;
        [SerializeField] private Slot[] _slots;

        public int Current { get; private set; }
        public int Count => _slots.Length;
        public WeaponData Data(int i) => _slots[i].data;
        public bool Unlocked(int i) => _rig.stats.Level >= _slots[i].data.requiredPlayerLevel;

        public void Equip(int i)
        {
            if (i < 0 || i >= _slots.Length || !Unlocked(i)) return;
            var s = _slots[i];
            Current = i; _progress.weapon = i;
            _rig.weapon.Equip(s.data, s.pivot, s.bladeBase, s.bladeTip, s.trail);
        }
    }
}
