using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using RoadSafetyLearningGame.Splash;

public static class SplashScreenBuilder
{
    private const string ScenePath = "Assets/Scenes/SplashScreen.unity";
    private const string UiArtFolder = "Assets/Art/UI";
    private const string PrefabFolder = "Assets/Prefabs/UI";
    private const string BackgroundPath = "Assets/Art/UI/SplashBackground.png";
    private const string LogoPath = "Assets/Art/UI/kidy_road_safety_logo.png";

    [MenuItem("Road Safety/Build Splash Screen")]
    public static void Build()
    {
        Directory.CreateDirectory("Assets/Scenes");
        Directory.CreateDirectory(UiArtFolder);
        Directory.CreateDirectory(PrefabFolder);

        var roundedDark = CreateSlicedSprite("rounded_dark_bar", new Color32(7, 25, 48, 255), 48);
        var roundedGreen = CreateSlicedSprite("rounded_green_fill", new Color32(91, 201, 0, 255), 48);
        var roundedWhite = CreateSlicedSprite("rounded_white_panel", new Color32(255, 255, 255, 245), 42);

        var backgroundSprite = LoadFirstSprite(BackgroundPath);
        var logoSprite = LoadFirstSprite(LogoPath);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        scene.name = "SplashScreen";

        var canvas = CreateCanvas();
        CreateCamera();
        CreateEventSystem();

        var background = CreateImage("Background", canvas.transform, backgroundSprite, new Color32(255, 255, 255, 255));
        Stretch(background.rectTransform);
        background.preserveAspect = true;

        var logo = CreateGroup("Logo", canvas.transform, new Vector2(0.5f, 1f), new Vector2(0f, -92f), new Vector2(210f, 170f));
        logo.gameObject.AddComponent<CanvasGroup>();
        var logoImage = CreateImage("RoadSignLogo", logo, logoSprite, Color.white);
        Stretch(logoImage.rectTransform);
        logoImage.preserveAspect = true;

        var title = CreateGroup("GameTitle", canvas.transform, new Vector2(0.5f, 1f), new Vector2(0f, -300f), new Vector2(780f, 156f));
        title.gameObject.AddComponent<CanvasGroup>();
        var titleText = CreateText("Title", title, "ROAD SAFETY\n<color=#D71920>LEARNING GAME</color>", 68, TextAlignmentOptions.Center, new Color32(7, 25, 65, 255));
        Stretch(titleText.rectTransform);

        var slogan = CreateGroup("Slogan", canvas.transform, new Vector2(0.5f, 1f), new Vector2(0f, -445f), new Vector2(470f, 58f));
        var sloganBg = CreateImage("Background", slogan, roundedDark, new Color32(7, 25, 48, 245));
        Stretch(sloganBg.rectTransform);
        sloganBg.type = Image.Type.Sliced;
        var sloganText = CreateText("Text", slogan, "LEARN • PLAY • STAY SAFE", 29, TextAlignmentOptions.Center, Color.white);
        Stretch(sloganText.rectTransform);

        var powered = CreateGroup("PoweredByKidy", canvas.transform, new Vector2(0.5f, 0f), new Vector2(0f, 104f), new Vector2(360f, 118f));
        var poweredBg = CreateImage("Background", powered, roundedWhite, Color.white);
        Stretch(poweredBg.rectTransform);
        poweredBg.type = Image.Type.Sliced;
        var poweredText = CreateText("Text", powered, "Powered by\n<size=48><color=#1260B7>KIDY</color></size>\n<size=22><color=#15356A>FOUNDATION</color></size>", 23, TextAlignmentOptions.Center, new Color32(12, 24, 60, 255));
        Stretch(poweredText.rectTransform, 20f, 10f, 20f, 10f);

        var loadingBar = CreateGroup("LoadingBar", canvas.transform, new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(700f, 28f));
        var barBg = CreateImage("Background", loadingBar, roundedDark, new Color32(7, 25, 48, 230));
        Stretch(barBg.rectTransform);
        barBg.type = Image.Type.Sliced;
        var barFill = CreateImage("Fill", loadingBar, roundedGreen, new Color32(91, 201, 0, 255));
        Stretch(barFill.rectTransform, 4f, 4f, 4f, 4f);
        barFill.type = Image.Type.Filled;
        barFill.fillMethod = Image.FillMethod.Horizontal;
        barFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        barFill.fillAmount = 0f;
        var loadingBarController = loadingBar.gameObject.AddComponent<LoadingBarController>();
        SerializedObject barSo = new SerializedObject(loadingBarController);
        barSo.FindProperty("fillImage").objectReferenceValue = barFill;
        barSo.ApplyModifiedPropertiesWithoutUndo();

        var loadingText = CreateText("LoadingText", canvas.transform, "LOADING...", 28, TextAlignmentOptions.Center, Color.white);
        SetRect(loadingText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(230f, 32f));

        var controller = canvas.gameObject.AddComponent<SplashScreenController>();
        SerializedObject controllerSo = new SerializedObject(controller);
        controllerSo.FindProperty("logoGroup").objectReferenceValue = logo.GetComponent<CanvasGroup>();
        controllerSo.FindProperty("titleGroup").objectReferenceValue = title.GetComponent<CanvasGroup>();
        controllerSo.FindProperty("loadingBar").objectReferenceValue = loadingBarController;
        controllerSo.FindProperty("loadingText").objectReferenceValue = loadingText;
        controllerSo.ApplyModifiedPropertiesWithoutUndo();

        PrefabUtility.SaveAsPrefabAsset(loadingBar.gameObject, $"{PrefabFolder}/LoadingBar.prefab");
        PrefabUtility.SaveAsPrefabAsset(slogan.gameObject, $"{PrefabFolder}/SloganPill.prefab");
        PrefabUtility.SaveAsPrefabAsset(powered.gameObject, $"{PrefabFolder}/PoweredByKidy.prefab");

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddSceneToBuildSettings(ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    private static Canvas CreateCanvas()
    {
        var canvasObject = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.pixelPerfect = false;

        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        return canvas;
    }

    private static void CreateEventSystem()
    {
        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
    }

    private static void CreateCamera()
    {
        GameObject cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        cameraObject.tag = "MainCamera";
        cameraObject.transform.position = new Vector3(0f, 0f, -10f);

        Camera camera = cameraObject.GetComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color32(39, 170, 225, 255);
        camera.orthographic = true;
    }

    private static RectTransform CreateGroup(string name, Transform parent, Vector2 anchor, Vector2 anchoredPosition, Vector2 size)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        SetRect(rect, anchor, anchoredPosition, size);
        return rect;
    }

    private static Image CreateImage(string name, Transform parent, Sprite sprite, Color color)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        image.sprite = sprite;
        image.color = color;
        return image;
    }

    private static TMP_Text CreateText(string name, Transform parent, string text, float size, TextAlignmentOptions alignment, Color color)
    {
        var label = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        label.transform.SetParent(parent, false);
        label.text = text;
        label.fontSize = size;
        label.fontStyle = FontStyles.Bold;
        label.alignment = alignment;
        label.color = color;
        label.enableAutoSizing = true;
        label.fontSizeMin = Mathf.Max(12f, size * 0.55f);
        label.fontSizeMax = size;
        return label;
    }

    private static void SetRect(RectTransform rect, Vector2 anchor, Vector2 anchoredPosition, Vector2 size)
    {
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;
    }

    private static void Stretch(RectTransform rect, float left = 0f, float top = 0f, float right = 0f, float bottom = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
    }

    private static Sprite LoadFirstSprite(string path)
    {
        foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
        {
            if (asset is Sprite sprite)
            {
                return sprite;
            }
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static Sprite CreateSlicedSprite(string name, Color32 color, int radius)
    {
        var path = $"{UiArtFolder}/{name}.png";
        if (!File.Exists(path))
        {
            var texture = new Texture2D(96, 96, TextureFormat.RGBA32, false);
            for (var y = 0; y < texture.height; y++)
            {
                for (var x = 0; x < texture.width; x++)
                {
                    var dx = Mathf.Max(radius - x, x - (texture.width - radius - 1), 0);
                    var dy = Mathf.Max(radius - y, y - (texture.height - radius - 1), 0);
                    var alpha = dx * dx + dy * dy <= radius * radius ? color.a : 0;
                    texture.SetPixel(x, y, new Color32(color.r, color.g, color.b, (byte)alpha));
                }
            }

            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
        }

        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.spriteBorder = new Vector4(32, 32, 32, 32);
        importer.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static void AddSceneToBuildSettings(string scenePath)
    {
        var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (scenes.Exists(scene => scene.path == scenePath))
        {
            return;
        }

        scenes.Insert(0, new EditorBuildSettingsScene(scenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
