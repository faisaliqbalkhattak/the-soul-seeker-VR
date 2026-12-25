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
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)29;
            var openxr = OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android);
            openxr.GetFeature<MetaQuestFeature>().enabled = quest; EditorUtility.SetDirty(openxr); AssetDatabase.SaveAssets();
            MakeBuild(BuildTarget.Android, "Android/SoulSeeker.apk");
        }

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
