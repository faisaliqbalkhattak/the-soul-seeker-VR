using System;
using UnityEngine;

namespace SoulSeeker
{
    /// What one run remembers between scenes. A death reloads the level from these values.
    [CreateAssetMenu(menuName = "Soul Seeker/Progress")]
    public class ProgressData : ScriptableObject
    {
        [Tooltip("Off = as designed: a level restarts with the health it was entered with")] public bool fullHealthAfterDeath;

        [NonSerialized] public bool started;
        [NonSerialized] public int playerLevel = 1, weapon, deaths;
        [NonSerialized] public float health = -1f;      // below zero = full
        [NonSerialized] public float time;

        public void Restart()
        {
            started = false; playerLevel = 1; weapon = 0; deaths = 0; health = -1f; time = 0f;
        }

        private void OnEnable()
        {
            Restart();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.playModeStateChanged += OnPlayMode;   // Play does not reload assets here
#endif
        }

#if UNITY_EDITOR
        private void OnDisable() => UnityEditor.EditorApplication.playModeStateChanged -= OnPlayMode;
        private void OnPlayMode(UnityEditor.PlayModeStateChange change) { if (change == UnityEditor.PlayModeStateChange.ExitingEditMode) Restart(); }
#endif
    }
}
