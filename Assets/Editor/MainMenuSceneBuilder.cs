using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using RoadSafetyLearningGame.MainMenu;

public static class MainMenuSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/MainMenu.unity";
    private const string PrefabFolder = "Assets/Prefabs/UI";
    private const string BackgroundPath = "Assets/Art/UI/SplashBackground.png";
    private const string LogoPath = "Assets/Art/UI/kidy_road_safety_logo.png";
    private const string WhitePanelPath = "Assets/Art/UI/rounded_white_panel.png";
    private const string DarkPanelPath = "Assets/Art/UI/rounded_dark_bar.png";
    private const string GreenButtonPath = "Assets/Art/UI/rounded_green_fill.png";
    private const string EmojiTtfPath = "Assets/Fonts/Emoji/NotoColorEmoji.ttf";
    private const string EmojiFontAssetPath = "Assets/Fonts/Emoji/NotoColorEmoji SDF.asset";

    private static readonly Color32 Navy = new Color32(8, 30, 70, 255);
    private static readonly Color32 Red = new Color32(229, 28, 35, 255);
    private static readonly Color32 Green = new Color32(78, 190, 0, 255);
    private static readonly Color32 Blue = new Color32(23, 116, 217, 255);
    private static readonly Color32 Orange = new Color32(255, 149, 24, 255);
    private static readonly Color32 ExitRed = new Color32(225, 44, 45, 255);
    private static readonly Color32 Ink = new Color32(10, 12, 20, 255);

    [MenuItem("Road Safety/Build Main Menu Scene")]
    public static void Build()
    {
        System.IO.Directory.CreateDirectory("Assets/Scenes");
        System.IO.Directory.CreateDirectory(PrefabFolder);

        TMP_FontAsset extraBold = LoadFont("Assets/Fonts/Poppins/Poppins-ExtraBold SDF.asset");
        TMP_FontAsset semiBold = LoadFont("Assets/Fonts/Poppins/Poppins-SemiBold SDF.asset");
        TMP_FontAsset medium = LoadFont("Assets/Fonts/Poppins/Poppins-Medium SDF.asset");
        TMP_FontAsset ethiopic = LoadFont("Assets/Resources/NotoSansEthiopic-Regular SDF.asset");
        TMP_FontAsset emoji = GetOrCreateEmojiFont();
        AddFallback(semiBold, ethiopic);
        AddFallback(medium, ethiopic);
        AddFallback(extraBold, emoji);
        AddFallback(semiBold, emoji);
        AddFallback(medium, emoji);

        Sprite backgroundSprite = LoadSprite(BackgroundPath);
        Sprite logoSprite = LoadSprite(LogoPath);
        Sprite whitePanelSprite = LoadSprite(WhitePanelPath);
        Sprite darkPanelSprite = LoadSprite(DarkPanelPath);
        Sprite greenButtonSprite = LoadSprite(GreenButtonPath);

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        scene.name = "MainMenu";

        Canvas canvas = CreateCanvas();
        CreateCamera();
        CreateEventSystem();

        Image background = CreateImage("Background", canvas.transform, backgroundSprite, Color.white);
        Stretch(background.rectTransform);
        background.preserveAspect = true;

        RectTransform header = CreateGroup("Header", canvas.transform, new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(1180f, 360f));
        Image logo = CreateImage("RoadSafetyLogo", header, logoSprite, Color.white);
        SetRect(logo.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 8f), new Vector2(166f, 150f));
        logo.preserveAspect = true;

        TMP_Text roadSafety = CreateText("RoadSafetyTitle", header, "ROAD SAFETY", 104f, TextAlignmentOptions.Center, Navy, extraBold);
        roadSafety.outlineWidth = 0.16f;
        roadSafety.outlineColor = Color.white;
        SetRect(roadSafety.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -120f), new Vector2(980f, 112f));

        TMP_Text learningGame = CreateText("LearningGameTitle", header, "LEARNING GAME", 82f, TextAlignmentOptions.Center, Red, extraBold);
        learningGame.outlineWidth = 0.12f;
        learningGame.outlineColor = Color.white;
        SetRect(learningGame.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -224f), new Vector2(1050f, 92f));

        TMP_Text welcome = CreateText("WelcomeText", header, "Welcome!", 34f, TextAlignmentOptions.Center, Navy, semiBold);
        SetRect(welcome.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -316f), new Vector2(640f, 46f));

        RectTransform menuPanel = CreateGroup("MenuPanel", canvas.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -118f), new Vector2(660f, 480f));

        Button playButton = CreateMenuButton("PlayButton", menuPanel, "PLAY", ">", Green, new Vector2(0f, 170f), greenButtonSprite, semiBold);
        Button howToButton = CreateMenuButton("HowToPlayButton", menuPanel, "HOW TO PLAY", "?", Blue, new Vector2(0f, 50f), whitePanelSprite, semiBold);
        Button languageButton = CreateMenuButton("LanguageButton", menuPanel, "LANGUAGE", "A", Orange, new Vector2(0f, -70f), whitePanelSprite, semiBold);
        Button exitButton = CreateMenuButton("ExitButton", menuPanel, "EXIT", "X", ExitRed, new Vector2(0f, -190f), whitePanelSprite, semiBold);

        Button soundButton = CreateCircleButton("SoundButton", canvas.transform, "SOUND", new Vector2(0f, 1f), new Vector2(92f, -92f), Blue, semiBold, whitePanelSprite);
        CreateCircleButton("SettingsButton", canvas.transform, "SET", new Vector2(1f, 1f), new Vector2(-92f, -92f), Blue, semiBold, whitePanelSprite);

        RectTransform footer = CreateGroup("FooterMessage", canvas.transform, new Vector2(0.5f, 0f), new Vector2(0f, 66f), new Vector2(860f, 76f));
        Image footerBg = CreateImage("Background", footer, darkPanelSprite, new Color32(4, 29, 68, 238));
        Stretch(footerBg.rectTransform);
        footerBg.type = Image.Type.Sliced;
        TMP_Text footerText = CreateText("Text", footer, "Learn the rules. Play the game. <color=#FFD51E>Be smart.</color> <color=#33E65C>Stay safe!</color>", 30f, TextAlignmentOptions.Center, Color.white, semiBold);
        Stretch(footerText.rectTransform, 34f, 8f, 34f, 8f);

        RectTransform popupLayer = CreateGroup("PopupLayer", canvas.transform, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        Stretch(popupLayer);
        GameObject howToPanel = CreateHowToPlayPanel(popupLayer, whitePanelSprite, semiBold, medium);
        GameObject languagePanel = CreateLanguagePanel(popupLayer, whitePanelSprite, semiBold, medium, ethiopic);
        popupLayer.gameObject.SetActive(false);

        MainMenuController mainController = canvas.gameObject.AddComponent<MainMenuController>();
        MenuPopupController popupController = canvas.gameObject.AddComponent<MenuPopupController>();
        AudioToggleController audioController = canvas.gameObject.AddComponent<AudioToggleController>();

        SerializedObject mainSo = new SerializedObject(mainController);
        mainSo.FindProperty("welcomeText").objectReferenceValue = welcome;
        mainSo.FindProperty("footerText").objectReferenceValue = footerText;
        mainSo.ApplyModifiedPropertiesWithoutUndo();

        SerializedObject popupSo = new SerializedObject(popupController);
        popupSo.FindProperty("popupLayer").objectReferenceValue = popupLayer.gameObject;
        popupSo.FindProperty("howToPlayPanel").objectReferenceValue = howToPanel;
        popupSo.FindProperty("languagePanel").objectReferenceValue = languagePanel;
        popupSo.FindProperty("statusText").objectReferenceValue = languagePanel.transform.Find("ContentCard/StatusText").GetComponent<TMP_Text>();
        popupSo.FindProperty("mainMenuController").objectReferenceValue = mainController;
        popupSo.ApplyModifiedPropertiesWithoutUndo();

        SerializedObject audioSo = new SerializedObject(audioController);
        audioSo.FindProperty("soundButton").objectReferenceValue = soundButton;
        audioSo.FindProperty("iconText").objectReferenceValue = soundButton.GetComponentInChildren<TMP_Text>();
        audioSo.ApplyModifiedPropertiesWithoutUndo();

        UnityEventTools.AddPersistentListener(playButton.onClick, mainController.Play);
        UnityEventTools.AddPersistentListener(howToButton.onClick, popupController.OpenHowToPlay);
        UnityEventTools.AddPersistentListener(languageButton.onClick, popupController.OpenLanguage);
        UnityEventTools.AddPersistentListener(exitButton.onClick, mainController.Exit);
        UnityEventTools.AddPersistentListener(howToPanel.transform.Find("ContentCard/CloseButton").GetComponent<Button>().onClick, popupController.CloseAll);
        UnityEventTools.AddPersistentListener(languagePanel.transform.Find("ContentCard/CloseButton").GetComponent<Button>().onClick, popupController.CloseAll);
        UnityEventTools.AddPersistentListener(languagePanel.transform.Find("ContentCard/EnglishButton").GetComponent<Button>().onClick, popupController.SelectEnglish);
        UnityEventTools.AddPersistentListener(languagePanel.transform.Find("ContentCard/AmharicButton").GetComponent<Button>().onClick, popupController.SelectAmharic);

        PrefabUtility.SaveAsPrefabAsset(playButton.gameObject, $"{PrefabFolder}/MainMenuButton.prefab");

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddSceneToBuildSettings("Assets/Scenes/SplashScreen.unity");
        AddSceneToBuildSettings("Assets/Scenes/LoginScene.unity");
        AddSceneToBuildSettings(ScenePath);
        AddSceneToBuildSettings("Assets/Scenes/LevelSelect.unity");
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    private static GameObject CreateHowToPlayPanel(Transform parent, Sprite cardSprite, TMP_FontAsset titleFont, TMP_FontAsset bodyFont)
    {
        RectTransform panel = CreatePopupPanel("HowToPlayPanel", parent, cardSprite);
        RectTransform card = panel.Find("ContentCard").GetComponent<RectTransform>();
        card.sizeDelta = new Vector2(720f, 580f);

        TMP_Text title = CreateText("Title", card, "HOW TO PLAY 🚦", 54f, TextAlignmentOptions.Center, Navy, titleFont);
        SetRect(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -36f), new Vector2(640f, 62f));

        Image accentBar = CreateImage("AccentBar", card, null, Green);
        SetRect(accentBar.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -108f), new Vector2(620f, 6f));

        string[] steps =
        {
            "🛑  1. STOP at the edge of the road.",
            "👀  2. LOOK left and right for cars.",
            "🚗  3. WAIT until every car has stopped!",
            "🚶  4. Cross ONLY at the zebra crossing. ⭐"
        };
        Color32[] stepColors = { Red, Orange, Green, Blue };
        for (int i = 0; i < steps.Length; i++)
        {
            TMP_Text step = CreateText($"Step{i + 1}", card, steps[i], 30f, TextAlignmentOptions.Left, stepColors[i], bodyFont);
            SetRect(step.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -148f - i * 74f), new Vector2(600f, 54f));
        }

        CreateSmallButton("CloseButton", card, "GOT IT ⭐", new Vector2(0.5f, 0f), new Vector2(0f, 36f), Green, titleFont, cardSprite);
        return panel.gameObject;
    }

    private static GameObject CreateLanguagePanel(Transform parent, Sprite cardSprite, TMP_FontAsset titleFont, TMP_FontAsset bodyFont, TMP_FontAsset ethiopicFont)
    {
        RectTransform panel = CreatePopupPanel("LanguagePanel", parent, cardSprite);
        RectTransform card = panel.Find("ContentCard").GetComponent<RectTransform>();
        TMP_Text title = CreateText("Title", card, "LANGUAGE", 48f, TextAlignmentOptions.Center, Navy, titleFont);
        SetRect(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -44f), new Vector2(520f, 64f));
        CreateSmallButton("EnglishButton", card, "English", new Vector2(0.5f, 1f), new Vector2(0f, -150f), Blue, titleFont, cardSprite);
        CreateSmallButton("AmharicButton", card, "አማርኛ", new Vector2(0.5f, 1f), new Vector2(0f, -250f), Orange, ethiopicFont ?? bodyFont, cardSprite);
        TMP_Text status = CreateText("StatusText", card, "Selected language will be saved.", 24f, TextAlignmentOptions.Center, Ink, bodyFont);
        SetRect(status.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -340f), new Vector2(520f, 42f));
        CreateSmallButton("CloseButton", card, "CLOSE", new Vector2(0.5f, 0f), new Vector2(0f, 34f), Blue, titleFont, cardSprite);
        return panel.gameObject;
    }

    private static RectTransform CreatePopupPanel(string name, Transform parent, Sprite cardSprite)
    {
        RectTransform panel = CreateGroup(name, parent, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        Stretch(panel);
        Image dim = CreateImage("DimBackground", panel, null, new Color32(0, 0, 0, 140));
        Stretch(dim.rectTransform);
        RectTransform card = CreateGroup("ContentCard", panel, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640f, 520f));
        Image cardImage = CreateImage("Background", card, cardSprite, new Color32(255, 255, 255, 252));
        Stretch(cardImage.rectTransform);
        cardImage.type = Image.Type.Sliced;
        panel.gameObject.SetActive(false);
        return panel;
    }

    private static Button CreateMenuButton(string name, Transform parent, string label, string icon, Color32 color, Vector2 position, Sprite sprite, TMP_FontAsset font)
    {
        Image image = CreateImage(name, parent, sprite, color);
        SetRect(image.rectTransform, new Vector2(0.5f, 0.5f), position, new Vector2(585f, 104f));
        image.type = Image.Type.Sliced;
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        AddButtonColors(button);
        Image iconCircle = CreateImage("IconCircle", image.transform, sprite, Color.white);
        SetRect(iconCircle.rectTransform, new Vector2(0f, 0.5f), new Vector2(36f, 0f), new Vector2(74f, 74f));
        iconCircle.type = Image.Type.Sliced;
        TMP_Text iconText = CreateText("Icon", iconCircle.transform, icon, 40f, TextAlignmentOptions.Center, color, font);
        Stretch(iconText.rectTransform);
        TMP_Text text = CreateText("Text", image.transform, label, 46f, TextAlignmentOptions.Center, Color.white, font);
        Stretch(text.rectTransform, 118f, 0f, 38f, 0f);
        return button;
    }

    private static Button CreateCircleButton(string name, Transform parent, string label, Vector2 anchor, Vector2 position, Color32 color, TMP_FontAsset font, Sprite sprite)
    {
        Image image = CreateImage(name, parent, sprite, color);
        SetRect(image.rectTransform, anchor, position, new Vector2(104f, 104f));
        image.type = Image.Type.Sliced;
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        AddButtonColors(button);
        TMP_Text text = CreateText("Text", image.transform, label, 22f, TextAlignmentOptions.Center, Color.white, font);
        Stretch(text.rectTransform, 8f, 8f, 8f, 8f);
        return button;
    }

    private static Button CreateSmallButton(string name, Transform parent, string label, Vector2 anchor, Vector2 position, Color32 color, TMP_FontAsset font, Sprite sprite)
    {
        Image image = CreateImage(name, parent, sprite, color);
        SetRect(image.rectTransform, anchor, position, new Vector2(420f, 74f));
        image.type = Image.Type.Sliced;
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        AddButtonColors(button);
        TMP_Text text = CreateText("Text", image.transform, label, 32f, TextAlignmentOptions.Center, Color.white, font);
        Stretch(text.rectTransform);
        return button;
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
        camera.backgroundColor = new Color32(39, 170, 225, 255);
        camera.orthographic = true;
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
        label.fontSizeMin = Mathf.Max(12f, size * 0.7f);
        label.fontSizeMax = size;
        return label;
    }

    private static RectTransform CreateGroup(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
    {
        RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        SetRect(rect, anchor, position, size);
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

    private static void SetRect(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static void Stretch(RectTransform rect, float left = 0f, float top = 0f, float right = 0f, float bottom = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
    }

    private static void AddButtonColors(Button button)
    {
        ColorBlock colors = button.colors;
        colors.highlightedColor = new Color32(245, 255, 255, 255);
        colors.pressedColor = new Color32(220, 235, 245, 255);
        colors.disabledColor = new Color32(160, 160, 160, 255);
        colors.fadeDuration = 0.08f;
        button.colors = colors;
    }

    private static TMP_FontAsset LoadFont(string path)
    {
        return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path)
            ?? AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
    }

    private static TMP_FontAsset GetOrCreateEmojiFont()
    {
        if (!System.IO.File.Exists(EmojiTtfPath))
        {
            return null;
        }

        TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(EmojiFontAssetPath);
        if (existing != null)
        {
            return existing;
        }

        try
        {
            Font font = AssetDatabase.LoadAssetAtPath<Font>(EmojiTtfPath);
            if (font == null)
            {
                return null;
            }

            TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(font);
            fontAsset.name = System.IO.Path.GetFileNameWithoutExtension(EmojiFontAssetPath);
            AssetDatabase.CreateAsset(fontAsset, EmojiFontAssetPath);
            if (fontAsset.material != null)
            {
                fontAsset.material.name = $"{fontAsset.name} Material";
                AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(EmojiFontAssetPath, ImportAssetOptions.ForceUpdate);
            return fontAsset;
        }
        catch (System.Exception exception)
        {
            Debug.LogWarning($"Could not create emoji font asset: {exception.Message}");
            AssetDatabase.DeleteAsset(EmojiFontAssetPath);
            return null;
        }
    }

    private static Sprite LoadSprite(string path)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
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

    private static void AddSceneToBuildSettings(string scenePath)
    {
        if (!System.IO.File.Exists(scenePath))
        {
            return;
        }

        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        int existing = scenes.FindIndex(scene => scene.path == scenePath);
        if (existing >= 0)
        {
            scenes[existing] = new EditorBuildSettingsScene(scenePath, true);
        }
        else
        {
            scenes.Add(new EditorBuildSettingsScene(scenePath, true));
        }

        scenes.Sort((left, right) => GetSceneOrder(left.path).CompareTo(GetSceneOrder(right.path)));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static int GetSceneOrder(string scenePath)
    {
        return scenePath switch
        {
            "Assets/Scenes/SplashScreen.unity" => 0,
            "Assets/Scenes/LoginScene.unity" => 1,
            "Assets/Scenes/MainMenu.unity" => 2,
            "Assets/Scenes/LevelSelect.unity" => 3,
            _ => 99
        };
    }
}
