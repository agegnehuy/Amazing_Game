using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SplashScreenPoppinsAssigner
{
    private const string ScenePath = "Assets/Scenes/SplashScreen.unity";
    private const string FontFolder = "Assets/Fonts/Poppins";

    [MenuItem("Road Safety/Assign Poppins To Splash Screen")]
    public static void Assign()
    {
        AssetDatabase.ImportAsset($"{FontFolder}/Poppins-ExtraBold.ttf");
        AssetDatabase.ImportAsset($"{FontFolder}/Poppins-SemiBold.ttf");
        AssetDatabase.ImportAsset($"{FontFolder}/Poppins-Medium.ttf");

        TMP_FontAsset extraBold = GetOrCreateFontAsset(
            $"{FontFolder}/Poppins-ExtraBold.ttf",
            $"{FontFolder}/Poppins-ExtraBold SDF.asset");
        TMP_FontAsset semiBold = GetOrCreateFontAsset(
            $"{FontFolder}/Poppins-SemiBold.ttf",
            $"{FontFolder}/Poppins-SemiBold SDF.asset");
        TMP_FontAsset medium = GetOrCreateFontAsset(
            $"{FontFolder}/Poppins-Medium.ttf",
            $"{FontFolder}/Poppins-Medium SDF.asset");

        EditorSceneManager.OpenScene(ScenePath);

        AssignFont("Canvas/GameTitle/Title", extraBold);
        AssignFont("Canvas/Slogan/Text", semiBold);
        AssignFont("Canvas/LoadingText", semiBold);
        AssignFont("Canvas/PoweredByKidy/Text", medium);

        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    private static TMP_FontAsset GetOrCreateFontAsset(string fontPath, string assetPath)
    {
        TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
        if (existing != null)
        {
            return existing;
        }

        Font font = AssetDatabase.LoadAssetAtPath<Font>(fontPath);
        if (font == null)
        {
            Debug.LogError($"Could not load font at {fontPath}.");
            return null;
        }

        TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(font);
        fontAsset.name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
        AssetDatabase.CreateAsset(fontAsset, assetPath);
        return fontAsset;
    }

    private static void AssignFont(string path, TMP_FontAsset fontAsset)
    {
        TMP_Text text = GameObject.Find(path)?.GetComponent<TMP_Text>();
        if (text == null || fontAsset == null)
        {
            Debug.LogWarning($"Could not assign font for {path}.");
            return;
        }

        text.font = fontAsset;
        EditorUtility.SetDirty(text);
    }
}
