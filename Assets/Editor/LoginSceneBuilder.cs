using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using RoadSafetyLearningGame.Login;

public static class LoginSceneBuilder
{
    private static readonly Color32 Ink = new Color32(10, 12, 20, 255);
    private static readonly Color32 Navy = new Color32(8, 30, 70, 255);
    private static readonly Color32 FieldText = new Color32(16, 20, 31, 255);
    private static readonly Color32 PlaceholderText = new Color32(46, 53, 70, 235);
    private static readonly Color32 FieldWhite = new Color32(255, 255, 255, 255);

    private const string ScenePath = "Assets/Scenes/LoginScene.unity";
    private const string PrefabFolder = "Assets/Prefabs/UI";
    private const string BackgroundPath = "Assets/Art/UI/SplashBackground.png";
    private const string LogoPath = "Assets/Art/UI/kidy_road_safety_logo.png";
    private const string WhitePanelPath = "Assets/Art/UI/rounded_white_panel.png";
    private const string DarkPanelPath = "Assets/Art/UI/rounded_dark_bar.png";
    private const string GreenButtonPath = "Assets/Art/UI/rounded_green_fill.png";

    [MenuItem("Road Safety/Build Login Scene")]
    public static void Build()
    {
        System.IO.Directory.CreateDirectory("Assets/Scenes");
        System.IO.Directory.CreateDirectory(PrefabFolder);

        TMP_FontAsset poppinsExtraBold = GetOrCreateFont("Assets/Fonts/Poppins/Poppins-ExtraBold.ttf", "Assets/Fonts/Poppins/Poppins-ExtraBold SDF.asset");
        TMP_FontAsset poppinsSemiBold = GetOrCreateFont("Assets/Fonts/Poppins/Poppins-SemiBold.ttf", "Assets/Fonts/Poppins/Poppins-SemiBold SDF.asset");
        TMP_FontAsset poppinsMedium = GetOrCreateFont("Assets/Fonts/Poppins/Poppins-Medium.ttf", "Assets/Fonts/Poppins/Poppins-Medium SDF.asset");
        TMP_FontAsset notoSansEthiopic = GetOrCreateFont("Assets/Fonts/NotoSansEthiopic/NotoSansEthiopic-Regular.ttf", "Assets/Resources/NotoSansEthiopic-Regular SDF.asset");
        AddFallback(poppinsExtraBold, notoSansEthiopic);
        AddFallback(poppinsSemiBold, notoSansEthiopic);
        AddFallback(poppinsMedium, notoSansEthiopic);

        Sprite backgroundSprite = LoadSprite(BackgroundPath);
        Sprite logoSprite = LoadSprite(LogoPath);
        Sprite whitePanelSprite = LoadSprite(WhitePanelPath);
        Sprite darkPanelSprite = LoadSprite(DarkPanelPath);
        Sprite greenButtonSprite = LoadSprite(GreenButtonPath);

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        scene.name = "LoginScene";

        Canvas canvas = CreateCanvas();
        CreateEventSystem();
        CreateCamera();

        Image background = CreateImage("Background", canvas.transform, backgroundSprite, Color.white);
        Stretch(background.rectTransform);
        background.preserveAspect = true;

        RectTransform panel = CreateGroup("LoginPanel", canvas.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 920f));
        Image panelBackground = CreateImage("Background", panel, whitePanelSprite, new Color32(255, 255, 255, 244));
        Stretch(panelBackground.rectTransform);
        panelBackground.type = Image.Type.Sliced;

        RectTransform logo = CreateGroup("Logo", panel, new Vector2(0.5f, 1f), new Vector2(0f, -35f), new Vector2(145f, 130f));
        Image logoImage = CreateImage("RoadSignLogo", logo, logoSprite, Color.white);
        Stretch(logoImage.rectTransform);
        logoImage.preserveAspect = true;

        TMP_Text welcome = CreateText("WelcomeText", panel, "Welcome!", 54f, TextAlignmentOptions.Center, Navy, poppinsExtraBold);
        SetRect(welcome.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -190f), new Vector2(560f, 62f));

        TMP_Text subtitle = CreateText("SubtitleText", panel, "Let's learn road safety together.", 30f, TextAlignmentOptions.Center, Ink, poppinsMedium);
        SetRect(subtitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -250f), new Vector2(640f, 44f));

        TMP_InputField nameInput = CreateInputField("ChildNameInput", panel, "Child Name", "Enter your name", new Vector2(0f, -380f), poppinsMedium, poppinsSemiBold, whitePanelSprite);

        RectTransform languageGroup = CreateGroup("LanguageGroup", panel, new Vector2(0.5f, 1f), new Vector2(0f, -525f), new Vector2(640f, 154f));

        TMP_Text languageLabel = CreateText("LanguageLabel", languageGroup, "Language", 30f, TextAlignmentOptions.Left, Ink, poppinsSemiBold);
        SetRect(languageLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(640f, 44f));

        Button englishButton = CreateLanguageButton("EnglishButton", languageGroup, "English", new Vector2(-170f, -76f), true, poppinsSemiBold, whitePanelSprite);
        Button amharicButton = CreateLanguageButton("AmharicButton", languageGroup, "አማርኛ", new Vector2(170f, -76f), false, notoSansEthiopic, whitePanelSprite);
        Image englishCheck = englishButton.transform.Find("SelectedIndicator").GetComponent<Image>();
        Image amharicCheck = amharicButton.transform.Find("SelectedIndicator").GetComponent<Image>();

        TMP_Text validation = CreateText("ValidationMessage", panel, "Enter your name to start.", 24f, TextAlignmentOptions.Center, Navy, poppinsMedium);
        SetRect(validation.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -700f), new Vector2(650f, 42f));

        Button startButton = CreateStartButton(panel, greenButtonSprite, poppinsExtraBold);

        LoginController controller = canvas.gameObject.AddComponent<LoginController>();
        SerializedObject controllerSo = new SerializedObject(controller);
        controllerSo.FindProperty("childNameInput").objectReferenceValue = nameInput;
        controllerSo.FindProperty("validationMessageText").objectReferenceValue = validation;
        controllerSo.FindProperty("englishButton").objectReferenceValue = englishButton;
        controllerSo.FindProperty("amharicButton").objectReferenceValue = amharicButton;
        controllerSo.FindProperty("englishSelectedIndicator").objectReferenceValue = englishCheck;
        controllerSo.FindProperty("amharicSelectedIndicator").objectReferenceValue = amharicCheck;
        controllerSo.FindProperty("startGameButton").objectReferenceValue = startButton;
        controllerSo.ApplyModifiedPropertiesWithoutUndo();

        PrefabUtility.SaveAsPrefabAsset(panel.gameObject, $"{PrefabFolder}/LoginPanel.prefab");
        PrefabUtility.SaveAsPrefabAsset(nameInput.gameObject, $"{PrefabFolder}/LoginInputField.prefab");
        PrefabUtility.SaveAsPrefabAsset(startButton.gameObject, $"{PrefabFolder}/StartGameButton.prefab");

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddSceneToBuildSettings(ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    private static Canvas CreateCanvas()
    {
        GameObject canvasObject = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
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
        camera.backgroundColor = new Color32(50, 77, 121, 255);
        camera.orthographic = true;
    }

    private static TMP_InputField CreateInputField(string name, Transform parent, string label, string placeholder, Vector2 position, TMP_FontAsset medium, TMP_FontAsset semiBold, Sprite fieldSprite)
    {
        RectTransform group = CreateGroup($"{name}Group", parent, new Vector2(0.5f, 1f), position, new Vector2(640f, 112f));

        TMP_Text labelText = CreateText("Label", group, label, 30f, TextAlignmentOptions.Left, Ink, semiBold);
        SetRect(labelText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(640f, 42f));

        Image fieldBackground = CreateImage(name, group, fieldSprite, FieldWhite);
        SetRect(fieldBackground.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(640f, 72f));
        fieldBackground.type = Image.Type.Sliced;
        fieldBackground.raycastTarget = true;

        TMP_InputField input = fieldBackground.gameObject.AddComponent<TMP_InputField>();
        fieldBackground.gameObject.AddComponent<TmpInputTypingBridge>();
        input.targetGraphic = fieldBackground;
        input.transition = Selectable.Transition.ColorTint;
        input.interactable = true;
        input.readOnly = false;
        input.shouldActivateOnSelect = true;

        RectTransform viewport = CreateGroup("TextViewport", fieldBackground.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(570f, 56f));
        Mask mask = viewport.gameObject.AddComponent<Mask>();
        mask.showMaskGraphic = false;
        Image viewportImage = viewport.gameObject.AddComponent<Image>();
        viewportImage.color = Color.clear;
        viewportImage.raycastTarget = false;

        TMP_Text text = CreateText("Text", viewport, string.Empty, 34f, TextAlignmentOptions.Left, FieldText, medium);
        Stretch(text.rectTransform, 0f, 0f, 0f, 0f);
        text.raycastTarget = false;

        TMP_Text placeholderText = CreateText("Placeholder", viewport, placeholder, 32f, TextAlignmentOptions.Left, PlaceholderText, medium);
        Stretch(placeholderText.rectTransform, 0f, 0f, 0f, 0f);
        placeholderText.fontStyle = FontStyles.Normal;
        placeholderText.raycastTarget = false;

        input.textViewport = viewport;
        input.textComponent = text;
        input.placeholder = placeholderText;
        return input;
    }

    private static Button CreateLanguageButton(string name, Transform parent, string text, Vector2 position, bool selected, TMP_FontAsset font, Sprite buttonSprite)
    {
        Image background = CreateImage(name, parent, buttonSprite, selected ? new Color32(23, 116, 217, 255) : new Color32(255, 255, 255, 245));
        SetRect(background.rectTransform, new Vector2(0.5f, 1f), position, new Vector2(310f, 76f));
        background.type = Image.Type.Sliced;

        Button button = background.gameObject.AddComponent<Button>();
        button.targetGraphic = background;

        TMP_Text label = CreateText("Text", background.transform, text, 32f, TextAlignmentOptions.Center, selected ? Color.white : Ink, font);
        Stretch(label.rectTransform);

        Image indicator = CreateImage("SelectedIndicator", background.transform, buttonSprite, new Color32(255, 211, 33, 255));
        SetRect(indicator.rectTransform, new Vector2(1f, 0.5f), new Vector2(-26f, 0f), new Vector2(28f, 28f));
        indicator.type = Image.Type.Sliced;
        indicator.enabled = selected;
        return button;
    }

    private static Button CreateStartButton(Transform parent, Sprite buttonSprite, TMP_FontAsset font)
    {
        Image image = CreateImage("StartGameButton", parent, buttonSprite, new Color32(78, 190, 0, 255));
        SetRect(image.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(640f, 88f));
        image.type = Image.Type.Sliced;

        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.interactable = false;
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color32(235, 255, 225, 255);
        colors.pressedColor = new Color32(215, 245, 205, 255);
        colors.selectedColor = Color.white;
        colors.disabledColor = Color.white;
        button.colors = colors;

        TMP_Text text = CreateText("Text", image.transform, "START GAME", 42f, TextAlignmentOptions.Center, Color.white, font);
        Stretch(text.rectTransform);
        return button;
    }

    private static RectTransform CreateGroup(string name, Transform parent, Vector2 anchor, Vector2 anchoredPosition, Vector2 size)
    {
        RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        SetRect(rect, anchor, anchoredPosition, size);
        return rect;
    }

    private static Image CreateImage(string name, Transform parent, Sprite sprite, Color color)
    {
        Image image = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        image.sprite = sprite;
        image.color = color;
        return image;
    }

    private static TMP_Text CreateText(string name, Transform parent, string text, float size, TextAlignmentOptions alignment, Color color, TMP_FontAsset font)
    {
        TextMeshProUGUI label = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        label.transform.SetParent(parent, false);
        label.text = text;
        label.font = font;
        if (font != null && font.material != null)
        {
            label.fontSharedMaterial = font.material;
        }
        label.fontSize = size;
        label.fontStyle = FontStyles.Bold;
        label.alignment = alignment;
        label.color = color;
        label.enableAutoSizing = true;
        label.fontSizeMin = Mathf.Max(12f, size * 0.75f);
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

    private static TMP_FontAsset GetOrCreateFont(string fontPath, string assetPath)
    {
        AssetDatabase.DeleteAsset(assetPath);

        Font font = AssetDatabase.LoadAssetAtPath<Font>(fontPath);
        if (font == null)
        {
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        }

        TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(font);
        fontAsset.name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
        AssetDatabase.CreateAsset(fontAsset, assetPath);
        if (fontAsset.atlasTexture != null)
        {
            fontAsset.atlasTexture.name = $"{fontAsset.name} Atlas";
            AssetDatabase.AddObjectToAsset(fontAsset.atlasTexture, fontAsset);
        }

        Shader shader = Shader.Find("TextMeshPro/Distance Field");
        if (shader != null)
        {
            Material material = new Material(shader)
            {
                name = $"{fontAsset.name} Material"
            };
            material.SetTexture(ShaderUtilities.ID_MainTex, fontAsset.atlasTexture);
            fontAsset.material = material;
            AssetDatabase.AddObjectToAsset(material, fontAsset);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        return fontAsset;
    }

    private static void AddFallback(TMP_FontAsset fontAsset, TMP_FontAsset fallback)
    {
        if (fontAsset == null || fallback == null || fontAsset == fallback)
        {
            return;
        }

        fontAsset.fallbackFontAssetTable ??= new List<TMP_FontAsset>();
        if (!fontAsset.fallbackFontAssetTable.Contains(fallback))
        {
            fontAsset.fallbackFontAssetTable.Add(fallback);
            EditorUtility.SetDirty(fontAsset);
        }
    }

    private static Sprite LoadSprite(string path)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static void AddSceneToBuildSettings(string scenePath)
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (scenes.Exists(scene => scene.path == scenePath))
        {
            return;
        }

        int insertIndex = scenes.FindIndex(scene => scene.path == "Assets/Scenes/SplashScreen.unity");
        scenes.Insert(insertIndex >= 0 ? insertIndex + 1 : 0, new EditorBuildSettingsScene(scenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
