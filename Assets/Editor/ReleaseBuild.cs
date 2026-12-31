using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Release builds from the command line: -executeMethod ReleaseBuild.Mac, .Apk or .PlayStore, with OUT as the file to write.
/// The Android ones are signed when KEYSTORE and KEYSTORE_PASS are set.
/// </summary>
public static class ReleaseBuild
{
    [MenuItem("Road Safety/Set App Icons")]
    public static void SetIcons()
    {
        Texture2D Load(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Art/Brand/{name}.png");
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { Load("AppIcon") }, IconKind.Any);
        int sizes = PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Application).Length;
        PlayerSettings.SetIcons(NamedBuildTarget.Standalone, Enumerable.Repeat(Load("MacIcon"), sizes).ToArray(), IconKind.Application);
        foreach (PlatformIconKind kind in PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android))
        {
            PlatformIcon[] icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
            foreach (PlatformIcon icon in icons)
            {
                // Two layers is the adaptive icon: background, then the shield.
                icon.SetTextures(icon.minLayerCount >= 2 ? new[] { Load("AndroidBackground"), Load("AndroidForeground") } : new[] { Load("AppIcon") });
            }
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
        }
        AssetDatabase.SaveAssets();
    }

    public static void Mac()
    {
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.resizableWindow = true;
        Build(BuildTarget.StandaloneOSX);
    }

    public static void Apk() => Android(false);

    public static void PlayStore() => Android(true);

    private static void Android(bool bundle)
    {
        string keystore = Environment.GetEnvironmentVariable("KEYSTORE");
        PlayerSettings.Android.useCustomKeystore = !string.IsNullOrEmpty(keystore);
        if (PlayerSettings.Android.useCustomKeystore)
        {
            PlayerSettings.Android.keystoreName = keystore;
            PlayerSettings.Android.keyaliasName = "upload";
            PlayerSettings.Android.keystorePass = PlayerSettings.Android.keyaliasPass = Environment.GetEnvironmentVariable("KEYSTORE_PASS");
        }
        EditorUserBuildSettings.buildAppBundle = bundle;
        Build(BuildTarget.Android);
    }

    private static void Build(BuildTarget target)
    {
        string[] scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
        BuildSummary summary = BuildPipeline.BuildPlayer(scenes, Environment.GetEnvironmentVariable("OUT"), target, BuildOptions.None).summary;
        Debug.Log($"BUILD {summary.result} errors {summary.totalErrors}");
        EditorApplication.Exit(summary.result == BuildResult.Succeeded ? 0 : 1);
    }
}
