using UnityEngine;

namespace SoulSeeker
{
    /// Survives scene loads inside one run. Reset by the first scene.
    [CreateAssetMenu(menuName = "Soul Seeker/Progress")]
    public class ProgressData : ScriptableObject
    {
        [System.NonSerialized] public int playerLevel = 1;
        private void OnEnable() => playerLevel = 1;
    }
}
