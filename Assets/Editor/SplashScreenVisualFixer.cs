using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class SplashScreenVisualFixer
{
    private const string ScenePath = "Assets/Scenes/SplashScreen.unity";
    private const string BackgroundPath = "Assets/Art/UI/city_road_background.png";
    private const string LogoPath = "Assets/Art/UI/kidy_road_safety_logo.png";
    private const string WhitePanelPath = "Assets/Art/UI/rounded_white_panel.png";

    [MenuItem("Road Safety/Fix Splash Visual Assignments")]
    public static void Fix()
    {
        ImportSprite(BackgroundPath, Vector4.zero);
        ImportSprite(LogoPath, Vector4.zero);
        ImportSprite(WhitePanelPath, new Vector4(32, 32, 32, 32));

        var scene = EditorSceneManager.OpenScene(ScenePath);
        var backgroundSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BackgroundPath);
        var logoSprite = AssetDatabase.LoadAssetAtPath<Sprite>(LogoPath);
        var cardSprite = AssetDatabase.LoadAssetAtPath<Sprite>(WhitePanelPath);

        var canvas = GameObject.Find("Canvas");
        AssignImage("Canvas/Background", backgroundSprite, Image.Type.Simple, false, Color.white);

        var logo = SetRect("Canvas/Logo", new Vector2(0.5f, 1f), new Vector2(0f, -82f), new Vector2(190f, 170f));
        if (logo != null && logo.GetComponent<CanvasGroup>() == null)
        {
            logo.gameObject.AddComponent<CanvasGroup>();
        }

        AssignImage("Canvas/Logo/RoadSignLogo", logoSprite, Image.Type.Simple, true, Color.white);

        SetRect("Canvas/GameTitle", new Vector2(0.5f, 1f), new Vector2(0f, -280f), new Vector2(820f, 150f));
        var title = GameObject.Find("Canvas/GameTitle/Title")?.GetComponent<TextMeshProUGUI>();
        if (title != null)
        {
            title.text = "ROAD SAFETY\n<color=#D71920>LEARNING GAME</color>";
            title.fontSizeMax = 66f;
            title.fontSizeMin = 34f;
            title.alignment = TextAlignmentOptions.Center;
            title.color = new Color32(7, 25, 65, 255);
        }

        SetRect("Canvas/Slogan", new Vector2(0.5f, 1f), new Vector2(0f, -420f), new Vector2(520f, 62f));
        var sloganText = GameObject.Find("Canvas/Slogan/Text")?.GetComponent<TextMeshProUGUI>();
        if (sloganText != null)
        {
            sloganText.text = "LEARN • PLAY • STAY SAFE";
            sloganText.fontSizeMax = 30f;
        }

        SetRect("Canvas/PoweredByKidy", new Vector2(0.5f, 0f), new Vector2(0f, 106f), new Vector2(360f, 118f));
        AssignImage("Canvas/PoweredByKidy/Background", cardSprite, Image.Type.Sliced, false, Color.white);
        var poweredText = GameObject.Find("Canvas/PoweredByKidy/Text")?.GetComponent<TextMeshProUGUI>();
        if (poweredText != null)
        {
            poweredText.text = "Powered by\n<size=48><color=#1260B7>KIDY</color></size>\n<size=22><color=#15356A>FOUNDATION</color></size>";
            poweredText.alignment = TextAlignmentOptions.Center;
            poweredText.color = new Color32(12, 24, 60, 255);
        }

        SetRect("Canvas/LoadingBar", new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(720f, 30f));
        SetRect("Canvas/LoadingText", new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(240f, 32f));

        if (canvas != null)
        {
            EditorUtility.SetDirty(canvas);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    private static void ImportSprite(string path, Vector4 border)
    {
        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (importer == null)
        {
            return;
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.spriteBorder = border;
        importer.SaveAndReimport();
    }

    private static RectTransform SetRect(string path, Vector2 anchor, Vector2 anchoredPosition, Vector2 size)
    {
        var rect = GameObject.Find(path)?.GetComponent<RectTransform>();
        if (rect == null)
        {
            Debug.LogWarning($"Could not find RectTransform at {path}.");
            return null;
        }

        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;
        EditorUtility.SetDirty(rect);
        return rect;
    }

    private static void AssignImage(string path, Sprite sprite, Image.Type type, bool preserveAspect, Color color)
    {
        var image = GameObject.Find(path)?.GetComponent<Image>();
        if (image == null)
        {
            Debug.LogWarning($"Could not find Image at {path}.");
            return;
        }

        image.sprite = sprite;
        image.type = type;
        image.preserveAspect = preserveAspect;
        image.color = color;
        EditorUtility.SetDirty(image);
    }
}
