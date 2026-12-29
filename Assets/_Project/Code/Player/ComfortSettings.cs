using System;
using UnityEngine;

namespace SoulSeeker
{
    /// The player's comfort choices, remembered between runs.
    [CreateAssetMenu(menuName = "Soul Seeker/Comfort")]
    public class ComfortSettings : ScriptableObject
    {
        [Tooltip("Vignette strength while moving: off, low, high")] public float[] vignetteLevels = { 0f, 0.5f, 0.85f };
        [Tooltip("Metres added to the view when seated")] public float seatedRaise = 0.4f;

        [NonSerialized] public bool smoothTurn, seated;
        [NonSerialized] public int vignette = 1;
        public event Action Changed;

        public void Load()
        {
            smoothTurn = PlayerPrefs.GetInt("SmoothTurn", 0) == 1;
            seated = PlayerPrefs.GetInt("Seated", 0) == 1;
            vignette = Mathf.Clamp(PlayerPrefs.GetInt("Vignette", 1), 0, vignetteLevels.Length - 1);
        }

        public void Apply()
        {
            PlayerPrefs.SetInt("SmoothTurn", smoothTurn ? 1 : 0); PlayerPrefs.SetInt("Seated", seated ? 1 : 0); PlayerPrefs.SetInt("Vignette", vignette);
            Changed?.Invoke();
        }
    }
}
