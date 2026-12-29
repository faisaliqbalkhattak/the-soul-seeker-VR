using UnityEditor;
using UnityEngine;

namespace SoulSeeker.EditorTools
{
    /// Soul Seeker > Test: lets the open level play itself through a virtual headset.
    [InitializeOnLoad]
    public static class SoulSeekerTests
    {
        private const string Key = "SoulSeeker.AutoPlay";

        static SoulSeekerTests() => EditorApplication.playModeStateChanged += change =>
        {
            if (change != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Key, false)) return;
            SessionState.SetBool(Key, false);
            if (SessionState.GetBool(Key + ".Checks", false)) RigChecks.Begin(); else AutoPlayer.Begin();
        };

        [MenuItem("Soul Seeker/Test/Auto-play this level")]
        private static void AutoPlay() => Begin(false);

        [MenuItem("Soul Seeker/Test/Check the controls (open Level 1 first)")]
        private static void Controls() => Begin(true);

        private static void Begin(bool checks)
        {
            if (EditorApplication.isPlaying) { if (checks) RigChecks.Begin(); else AutoPlayer.Begin(); return; }
            SessionState.SetBool(Key, true); SessionState.SetBool(Key + ".Checks", checks);
            EditorApplication.EnterPlaymode();
        }
    }
}
