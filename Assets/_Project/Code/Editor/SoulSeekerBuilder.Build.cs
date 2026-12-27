using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.MetaQuestSupport;

namespace SoulSeeker.EditorTools
{
    /// Game builds, written next to the repository so they are never committed.
    public static partial class SoulSeekerBuilder
    {
        [MenuItem("Soul Seeker/Build/Windows (PC VR)")]
        public static void BuildWindows() => MakeBuild(BuildTarget.StandaloneWindows64, "Windows/SoulSeeker.exe");

        [MenuItem("Soul Seeker/Build/Android (Meta Quest)")]
        public static void BuildQuest() => BuildAndroid(true);

        [MenuItem("Soul Seeker/Build/Android (another standalone headset)")]
        public static void BuildOtherHeadset() => BuildAndroid(false);

        /// The Quest option is part of Unity's own OpenXR package. It only adds what the Quest needs to start an app in VR.
        private static void BuildAndroid(bool quest)
        {
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);   // headsets run 64-bit apps only
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.GameActivity;     // OpenXR asks for it on the Quest
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)29;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)34;     // what the headsets run, not the newest phone version
            var openxr = OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android);
            openxr.GetFeature<MetaQuestFeature>().enabled = quest; EditorUtility.SetDirty(openxr); AssetDatabase.SaveAssets();
            MakeBuild(BuildTarget.Android, "Android/SoulSeeker.apk", BuildOptions.None);     // full speed: a development build is slower in the headset
        }

        private static void MakeBuild(BuildTarget target, string file, BuildOptions options = BuildOptions.Development)
        {
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Builds", file));
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            AssetDatabase.Refresh();      // files changed by git must be read before the build starts, or the rendering files are left out
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                target = target, targetGroup = BuildPipeline.GetBuildTargetGroup(target), locationPathName = path, options = options
            });
            var s = report.summary;
            string line = $"{target} {s.result}: {s.totalErrors} errors, {s.totalWarnings} warnings, {s.totalSize / 1048576} MB, {s.totalTime.TotalSeconds:0} s, {path}";
            // Unity once left all its rendering files out and still said "Succeeded": the game started with a blank screen.
            int files = report.packedAssets.Sum(p => p.contents.Length);
            bool blank = files > 0 && !report.packedAssets.Any(p => p.contents.Any(c => c.sourceAssetPath.EndsWith("/CoreBlit.shader")));
            if (blank) Debug.LogError("SOULBUILD BROKEN (blank screen, build again): " + line);
            else Debug.Log("SOULBUILD " + line);
        }
    }
}
