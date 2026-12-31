using System.Linq;
using RoadSafetyLearningGame.LevelSelect;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class LevelSelectSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/LevelSelect.unity";
    private static readonly Color Navy = Hex("1F2D5A");
    private static readonly Color Blue = Hex("1266D6");
    private static readonly Color Green = Hex("20B84A");
    private static readonly Color Orange = Hex("FF8A18");
    private static readonly Color Purple = Hex("6C45D9");
    private static readonly Color Gold = Hex("F5B620");

    [MenuItem("Road Safety/Build Level Select Scene")]
    public static void Build()
    {
        AssetDatabase.ImportAsset("Assets/Scripts/LevelSelect/LevelSelectController.cs");
        AssetDatabase.ImportAsset("Assets/Scripts/LevelSelect/LevelCardUI.cs");
        AssetDatabase.Refresh();

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        scene.name = "LevelSelect";

        Camera camera = new GameObject("Main Camera").AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Hex("35B8EE");
        camera.orthographic = true;
        camera.transform.position = new Vector3(0f, 0f, -10f);

        Canvas canvas = CreateCanvas();
        TMP_FontAsset semiBold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/Poppins/Poppins-SemiBold SDF.asset");
        TMP_FontAsset medium = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/Poppins/Poppins-Medium SDF.asset");
        Sprite background = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/SplashBackground.png");
        Sprite logo = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/kidy_road_safety_logo.png");
        Sprite whitePanel = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/rounded_white_panel.png");
        Sprite greenFill = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/rounded_green_fill.png");

        Image bg = CreateImage("Background", canvas.transform, background, Color.white);
        Stretch(bg.rectTransform);
        bg.preserveAspect = true;
        bg.type = Image.Type.Simple;

        Image wash = CreateImage("BlueOverlay", canvas.transform, null, new Color(0.04f, 0.5f, 0.86f, 0.18f));
        Stretch(wash.rectTransform);

        GameObject controllerObject = new GameObject("LevelSelectController");
        controllerObject.transform.SetParent(canvas.transform, false);
        LevelSelectController controller = controllerObject.AddComponent<LevelSelectController>();

        CreateHeader(canvas.transform, logo, semiBold, medium);

        RectTransform cardsRoot = CreateUI("LevelCards", canvas.transform);
        cardsRoot.anchorMin = new Vector2(0.5f, 0.5f);
        cardsRoot.anchorMax = new Vector2(0.5f, 0.5f);
        cardsRoot.pivot = new Vector2(0.5f, 0.5f);
        cardsRoot.anchoredPosition = new Vector2(0f, -35f);
        cardsRoot.sizeDelta = new Vector2(1620f, 560f);
        HorizontalLayoutGroup layout = cardsRoot.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 40f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = false;
        layout.childControlHeight = false;

        LevelCardUI[] cards =
        {
            CreateCard(cardsRoot, controller, 1, "TRAFFIC LIGHT CROSSING", "Learn when it is safe to cross at traffic lights.", "TRAFFIC\nLIGHT", Green, Blue, semiBold, medium, whitePanel, greenFill),
            CreateCard(cardsRoot, controller, 2, "TRAFFIC SIGN PUZZLE", "Match common traffic signs with their meanings.", "ROAD\nSIGN", Orange, Gold, semiBold, medium, whitePanel, greenFill),
            CreateCard(cardsRoot, controller, 3, "SAFE ROAD CHALLENGE", "Use everything you learned in a final road-safety challenge.", "SHIELD\nTROPHY", Purple, Gold, semiBold, medium, whitePanel, greenFill)
        };

        SetObjectArray(controller, "levelCards", cards);

        Button backButton = CreateButton(canvas.transform, "BackButton", "BACK", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(280f, 78f), new Vector2(0f, 48f), Blue, semiBold, 34);
        UnityEventTools.AddPersistentListener(backButton.onClick, controller.BackToMainMenu);

        EnsureEventSystem();
        SetObject(controller, "backButton", backButton);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AddSceneToBuildSettings(ScenePath);
        UpdateMainMenuPlayTarget();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    private static Canvas CreateCanvas()
    {
        Canvas canvas = new GameObject("Canvas").AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvas.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvas.gameObject.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    private static void CreateHeader(Transform parent, Sprite logo, TMP_FontAsset semiBold, TMP_FontAsset medium)
    {
        Image logoImage = CreateImage("RoadSafetyLogo", parent, logo, Color.white);
        SetRect(logoImage.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(260f, 140f), new Vector2(0f, -92f));
        logoImage.preserveAspect = true;

        TMP_Text title = CreateText("Title", parent, "CHOOSE YOUR LEVEL", semiBold, 72, Navy, TextAlignmentOptions.Center);
        SetRect(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(1180f, 94f), new Vector2(0f, -186f));

        TMP_Text subtitle = CreateText("Subtitle", parent, "Learn. Practice. Stay Safe.", medium, 34, Color.white, TextAlignmentOptions.Center);
        SetRect(subtitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(760f, 48f), new Vector2(0f, -254f));
        subtitle.textWrappingMode = TextWrappingModes.NoWrap;
    }

    private static LevelCardUI CreateCard(Transform parent, LevelSelectController controller, int number, string title, string description, string icon, Color accent, Color buttonColor, TMP_FontAsset semiBold, TMP_FontAsset medium, Sprite panelSprite, Sprite buttonSprite)
    {
        RectTransform card = CreateUI($"Level{number}Card", parent);
        card.sizeDelta = new Vector2(500f, 550f);
        Image cardImage = CreateImage("CardBackground", card, panelSprite, Color.white);
        Stretch(cardImage.rectTransform);
        cardImage.type = Image.Type.Sliced;

        CanvasGroup canvasGroup = card.gameObject.AddComponent<CanvasGroup>();
        LevelCardUI cardUi = card.gameObject.AddComponent<LevelCardUI>();

        Image accentBar = CreateImage("AccentBar", card, null, accent);
        SetRect(accentBar.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 18f), new Vector2(0f, -9f));

        TMP_Text level = CreateText("LevelNumber", card, $"LEVEL {number}", semiBold, 30, accent, TextAlignmentOptions.Center);
        SetRect(level.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(-60f, 46f), new Vector2(0f, -58f));

        TMP_Text iconText = CreateText("Icon", card, icon, semiBold, 40, buttonColor, TextAlignmentOptions.Center);
        SetRect(iconText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(250f, 105f), new Vector2(0f, -132f));

        TMP_Text titleText = CreateText("Title", card, title, semiBold, 32, Navy, TextAlignmentOptions.Center);
        SetRect(titleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(-62f, 82f), new Vector2(0f, -236f));

        TMP_Text descriptionText = CreateText("Description", card, description, medium, 24, Hex("263968"), TextAlignmentOptions.Center);
        SetRect(descriptionText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(-78f, 92f), new Vector2(0f, -326f));

        TMP_Text stars = CreateText("Stars", card, "☆ ☆ ☆", semiBold, 40, Gold, TextAlignmentOptions.Center);
        SetRect(stars.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(-80f, 54f), new Vector2(0f, 132f));

        TMP_Text status = CreateText("Status", card, "Unlocked", semiBold, 24, Navy, TextAlignmentOptions.Center);
        SetRect(status.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(-80f, 42f), new Vector2(0f, 92f));

        Button button = CreateButton(card, "ActionButton", "PLAY", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(300f, 76f), new Vector2(0f, 36f), buttonColor, semiBold, 32);
        TMP_Text buttonLabel = button.GetComponentInChildren<TMP_Text>();
        if (buttonSprite != null)
        {
            Image image = button.GetComponent<Image>();
            image.sprite = buttonSprite;
            image.type = Image.Type.Sliced;
        }

        SerializedObject serialized = new SerializedObject(cardUi);
        serialized.FindProperty("levelNumber").intValue = number;
        serialized.FindProperty("controller").objectReferenceValue = controller;
        serialized.FindProperty("canvasGroup").objectReferenceValue = canvasGroup;
        serialized.FindProperty("accentImage").objectReferenceValue = accentBar;
        serialized.FindProperty("actionButton").objectReferenceValue = button;
        serialized.FindProperty("statusText").objectReferenceValue = status;
        serialized.FindProperty("buttonLabelText").objectReferenceValue = buttonLabel;
        serialized.FindProperty("unlockedAccent").colorValue = accent;
        serialized.FindProperty("lockedAccent").colorValue = Hex("9399A8");
        serialized.ApplyModifiedPropertiesWithoutUndo();

        return cardUi;
    }

    private static Button CreateButton(Transform parent, string name, string label, Vector2 min, Vector2 max, Vector2 pivot, Vector2 size, Vector2 pos, Color color, TMP_FontAsset font, int fontSize)
    {
        Image image = CreateImage(name, parent, null, color);
        SetRect(image.rectTransform, min, max, pivot, size, pos);
        Button button = image.gameObject.AddComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = color;
        colors.highlightedColor = Color.Lerp(color, Color.white, 0.16f);
        colors.pressedColor = Color.Lerp(color, Color.black, 0.12f);
        colors.disabledColor = Hex("A7ADB7");
        button.colors = colors;

        TMP_Text text = CreateText("Text", image.transform, label, font, fontSize, Color.white, TextAlignmentOptions.Center);
        Stretch(text.rectTransform);
        return button;
    }

    private static TMP_Text CreateText(string name, Transform parent, string value, TMP_FontAsset font, int size, Color color, TextAlignmentOptions alignment)
    {
        TMP_Text text = new GameObject(name).AddComponent<TextMeshProUGUI>();
        text.transform.SetParent(parent, false);
        text.text = value;
        text.font = font;
        text.fontSize = size;
        text.color = color;
        text.alignment = alignment;
        text.enableAutoSizing = false;
        text.textWrappingMode = TextWrappingModes.Normal;
        return text;
    }

    private static Image CreateImage(string name, Transform parent, Sprite sprite, Color color)
    {
        Image image = new GameObject(name).AddComponent<Image>();
        image.transform.SetParent(parent, false);
        image.sprite = sprite;
        image.color = color;
        return image;
    }

    private static RectTransform CreateUI(string name, Transform parent)
    {
        RectTransform rect = new GameObject(name).AddComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }

    private static void SetRect(RectTransform rect, Vector2 min, Vector2 max, Vector2 pivot, Vector2 size, Vector2 pos)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.pivot = pivot;
        rect.sizeDelta = size;
        rect.anchoredPosition = pos;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void EnsureEventSystem()
    {
        GameObject eventSystem = new GameObject("EventSystem");
        eventSystem.AddComponent<EventSystem>();
        eventSystem.AddComponent<StandaloneInputModule>();
    }

    private static void AddSceneToBuildSettings(string path)
    {
        EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
        int existing = System.Array.FindIndex(scenes, scene => scene.path == path);
        if (existing >= 0)
        {
            scenes[existing] = new EditorBuildSettingsScene(path, true);
            EditorBuildSettings.scenes = scenes.OrderBy(scene => GetSceneOrder(scene.path)).ToArray();
            return;
        }

        EditorBuildSettings.scenes = scenes
            .Concat(new[] { new EditorBuildSettingsScene(path, true) })
            .OrderBy(scene => GetSceneOrder(scene.path))
            .ToArray();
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

    private static void UpdateMainMenuPlayTarget()
    {
        Scene mainMenu = EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);
        foreach (RoadSafetyLearningGame.MainMenu.MainMenuController controller in Object.FindObjectsByType<RoadSafetyLearningGame.MainMenu.MainMenuController>(FindObjectsSortMode.None))
        {
            SerializedObject serialized = new SerializedObject(controller);
            SerializedProperty sceneName = serialized.FindProperty("levelSelectSceneName");
            if (sceneName != null)
            {
                sceneName.stringValue = "LevelSelect";
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        EditorSceneManager.SaveScene(mainMenu);
    }

    private static void SetObjectArray(Object target, string propertyName, Object[] values)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(propertyName);
        property.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
        {
            property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetObject(Object target, string propertyName, Object value)
    {
        SerializedObject serialized = new SerializedObject(target);
        serialized.FindProperty(propertyName).objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out Color color);
        return color;
    }
}
