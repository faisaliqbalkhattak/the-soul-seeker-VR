using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SoulSeeker.EditorTools
{
    /// Game builds, written next to the repository so they are never committed.
    public static partial class SoulSeekerBuilder
    {
        [MenuItem("Soul Seeker/Build/Windows (PC VR)")]
        public static void BuildWindows() => MakeBuild(BuildTarget.StandaloneWindows64, "Windows/SoulSeeker.exe");

        [MenuItem("Soul Seeker/Build/Android (standalone headset)")]
        public static void BuildAndroid() => MakeBuild(BuildTarget.Android, "Android/SoulSeeker.apk");

        private static void MakeBuild(BuildTarget target, string file)
        {
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Builds", file));
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                target = target, targetGroup = BuildPipeline.GetBuildTargetGroup(target), locationPathName = path, options = BuildOptions.Development
            });
            var s = report.summary;
            Debug.Log($"SOULBUILD {target} {s.result}: {s.totalErrors} errors, {s.totalWarnings} warnings, {s.totalSize / 1048576} MB, {s.totalTime.TotalSeconds:0} s, {path}");
        }
    }
}
