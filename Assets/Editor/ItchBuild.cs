using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// One-click builds for itch.io: Solitarius > Build for itch.io. Each build goes to Builds/itch/<Platform>
// and is zipped next to it, ready to upload (the WebGL zip has index.html at its root, as itch.io needs).
public static class ItchBuild
{
    const string Root = "Builds/itch";
    const string Icon = "Assets/Art/SolitariusIcon.png";

    [MenuItem("Solitarius/Build for itch.io/Windows")]
    static void Windows() { BuildWindows(); BackToWindows(); }

    [MenuItem("Solitarius/Build for itch.io/WebGL")]
    static void Web() { BuildWeb(); BackToWindows(); }

    [MenuItem("Solitarius/Build for itch.io/Windows + WebGL")]
    static void Both()
    {
        if (BuildWindows()) BuildWeb();
        BackToWindows();
    }

    static bool BuildWindows() => Build(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64, "Windows", "Solitarius.exe");
    static bool BuildWeb() => Build(BuildTargetGroup.WebGL, BuildTarget.WebGL, "WebGL", null);

    static bool Build(BuildTargetGroup group, BuildTarget target, string platform, string exe)
    {
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(Icon);
        if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);

        if (EditorUserBuildSettings.activeBuildTarget != target &&
            !EditorUserBuildSettings.SwitchActiveBuildTarget(group, target))
        {
            Debug.LogError($"itch.io build: could not switch to {platform}. Is its build module installed?");
            return false;
        }

        string dir = Path.Combine(Root, platform);
        if (Directory.Exists(dir)) Directory.Delete(dir, true);
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = EditorBuildSettingsScene.GetActiveSceneList(EditorBuildSettings.scenes),
            target = target,
            targetGroup = group,
            locationPathName = exe == null ? dir : Path.Combine(dir, exe),
            options = BuildOptions.None,
        });
        if (report.summary.result != BuildResult.Succeeded)
        {
            Debug.LogError($"itch.io build: {platform} build {report.summary.result}, see the console above.");
            return false;
        }

        // Debug symbols Unity puts next to the player are not for players.
        foreach (string d in Directory.GetDirectories(dir, "*DoNotShip*")) Directory.Delete(d, true);

        string zip = Path.Combine(Root, $"Solitarius-{platform}-{PlayerSettings.bundleVersion}.zip");
        if (File.Exists(zip)) File.Delete(zip);
        ZipFile.CreateFromDirectory(dir, zip, System.IO.Compression.CompressionLevel.Optimal, false);
        Debug.Log($"itch.io build: {platform} ready, {new FileInfo(zip).Length / (1024f * 1024f):0.0} MB -> {Path.GetFullPath(zip)}");
        EditorUtility.RevealInFinder(zip);
        return true;
    }

    // Play mode and the editor stay on Windows between builds.
    static void BackToWindows()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64)
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);
    }
}
