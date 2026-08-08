using System.Linq;
using RoadSafetyLearningGame.Level1;
using RoadSafetyLearningGame.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class TrafficLightLevelSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/Level1_TrafficLight.unity";
    private const string BackgroundPath = "Assets/Art/Level1/RoadCrossingEnvironmentTwoWay.png";
    private const string BoySpritePath = "Assets/Art/Characters/PlayerBoy.png";
    private const string GirlSpritePath = "Assets/Art/Characters/PlayerGirl.png";
    private const string BoyPrefabPath = "Assets/Prefabs/Characters/PlayerBoy.prefab";
    private const string GirlPrefabPath = "Assets/Prefabs/Characters/PlayerGirl.prefab";
    private const string RoundedPanelPath = "Assets/Art/UI/rounded_white_panel.png";
    private const string RoundedFillPath = "Assets/Art/UI/rounded_green_fill.png";
    private const string TrafficLampPath = "Assets/Art/Level1/TrafficLampCircle.png";
    private const string CenterWaitingIslandPath = "Assets/Resources/Level1/CenterWaitingIsland.png";

    private static readonly string[] CarPaths =
    {
        "Assets/Art/Level1/CarRed.png",
        "Assets/Art/Level1/CarBlue.png",
        "Assets/Art/Level1/CarYellow.png",
        "Assets/Art/Level1/CarGreen.png",
        "Assets/Art/Level1/CarWhiteVan.png"
    };

    // The supplied artwork has mixed native directions. Keep this paired with CarPaths
    // so every lower-lane car faces right and every upper-lane car faces left.
    private static readonly bool[] CarSpritesFaceLeft =
    {
        true,  // Red
        false, // Blue
        true,  // Yellow
        true,  // Green
        false  // White van
    };

    private static readonly Color Navy = Hex("273142");
    private static readonly Color Green = Hex("00672D");
    private static readonly Color Brown = Hex("4C2604");
    private static readonly Color White = Color.white;

    [MenuItem("Road Safety/Build Level 1 - Reference Design")]
    public static void Build()
    {
        ConfigureSprite(BackgroundPath, false);
        ConfigureSprite(BoySpritePath, true);
        ConfigureSprite(GirlSpritePath, true);
        ConfigureSprite(TrafficLampPath, true);
        ConfigureSprite(CenterWaitingIslandPath, true);
        foreach (string path in CarPaths)
        {
            ConfigureSprite(path, true);
        }

        AssetDatabase.Refresh();
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        scene.name = "Level1_TrafficLight";

        CreateCamera();
        Canvas canvas = CreateCanvas();
        EnsureEventSystem();

        TMP_FontAsset extraBold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/Poppins/Poppins-ExtraBold SDF.asset");
        TMP_FontAsset semiBold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/Poppins/Poppins-SemiBold SDF.asset");
        TMP_FontAsset medium = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/Poppins/Poppins-Medium SDF.asset");
        Sprite panelSprite = LoadSprite(RoundedPanelPath);
        Sprite fillSprite = LoadSprite(RoundedFillPath);
        Sprite boySprite = RequireSprite(BoySpritePath);
        Sprite girlSprite = RequireSprite(GirlSpritePath);

        Image background = CreateImage("RoadCrossingEnvironment", canvas.transform, RequireSprite(BackgroundPath), White);
        Stretch(background.rectTransform);
        background.preserveAspect = false;
        background.raycastTarget = false;

        GameObject boyPrefab = CreateCharacterPrefab("PlayerBoy", boySprite, BoyPrefabPath);
        GameObject girlPrefab = CreateCharacterPrefab("PlayerGirl", girlSprite, GirlPrefabPath);
        RectTransform boy = CreateCharacterInstance(canvas.transform, boyPrefab, "PlayerBoy");
        RectTransform girl = CreateCharacterInstance(canvas.transform, girlPrefab, "PlayerGirl");
        boy.gameObject.SetActive(false);
        girl.gameObject.SetActive(false);

        RectTransform trafficViewport = CreateTrafficViewport(canvas.transform);
        RectTransform farLaneViewport = CreateLaneViewport("UpperLeftMovingLane", trafficViewport, 120f, 120f);
        RectTransform nearLaneViewport = CreateLaneViewport("LowerRightMovingLane", trafficViewport, -56f, 170f);
        RectTransform nearLaneSpawn = CreateMarker("NearLaneSpawn", nearLaneViewport, new Vector2(-820f, 0f));
        RectTransform nearLaneExit = CreateMarker("NearLaneExit", nearLaneViewport, new Vector2(1120f, 0f));
        RectTransform farLaneSpawn = CreateMarker("FarLaneSpawn", farLaneViewport, new Vector2(820f, 0f));
        RectTransform farLaneExit = CreateMarker("FarLaneExit", farLaneViewport, new Vector2(-1120f, 0f));
        CreateCars(nearLaneViewport, farLaneViewport, out RectTransform[] nearLaneCars, out RectTransform[] farLaneCars);

        Image waitingIsland = CreateImage("CenterWaitingIsland", canvas.transform, RequireSprite(CenterWaitingIslandPath), White);
        SetRect(waitingIsland.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -90f), new Vector2(1900f, 130f));
        waitingIsland.rectTransform.pivot = new Vector2(0.5f, 0.22f);
        waitingIsland.rectTransform.anchoredPosition = new Vector2(0f, -90f);
        waitingIsland.preserveAspect = false;
        waitingIsland.raycastTarget = false;
        waitingIsland.rectTransform.SetSiblingIndex(trafficViewport.GetSiblingIndex());

        Sprite lampSprite = RequireSprite(TrafficLampPath);
        RectTransform nearTrafficLight = CreateTrafficLight("RightMovingTrafficLight", canvas.transform, panelSprite, lampSprite, new Vector2(-400f, -315f), "RIGHT LANE", semiBold);
        RectTransform farTrafficLight = CreateTrafficLight("LeftMovingTrafficLight", canvas.transform, panelSprite, lampSprite, new Vector2(400f, 155f), "LEFT LANE", semiBold);
        Image nearRedLamp = nearTrafficLight.Find("Head/RedLamp").GetComponent<Image>();
        Image nearYellowLamp = nearTrafficLight.Find("Head/YellowLamp").GetComponent<Image>();
        Image nearGreenLamp = nearTrafficLight.Find("Head/GreenLamp").GetComponent<Image>();
        Image farRedLamp = farTrafficLight.Find("Head/RedLamp").GetComponent<Image>();
        Image farYellowLamp = farTrafficLight.Find("Head/YellowLamp").GetComponent<Image>();
        Image farGreenLamp = farTrafficLight.Find("Head/GreenLamp").GetComponent<Image>();

        // Pedestrians must render above road traffic but below modal overlays.
        boy.SetAsLastSibling();
        girl.SetAsLastSibling();

        RectTransform choiceOverlay = CreateCharacterChoiceOverlay(canvas.transform, extraBold, semiBold, panelSprite, fillSprite, boySprite, girlSprite);
        Button boyButton = choiceOverlay.Find("CharacterChoicePanel/BoyButton").GetComponent<Button>();
        Button girlButton = choiceOverlay.Find("CharacterChoicePanel/GirlButton").GetComponent<Button>();

        RectTransform resultPanel = CreateResultPanel(canvas.transform, extraBold, medium, panelSprite, fillSprite);
        TMP_Text resultTitle = resultPanel.Find("ResultTitle").GetComponent<TMP_Text>();
        TMP_Text resultMessage = resultPanel.Find("ResultMessage").GetComponent<TMP_Text>();
        Button retryButton = resultPanel.Find("RetryButton").GetComponent<Button>();
        Button levelSelectButton = resultPanel.Find("LevelSelectButton").GetComponent<Button>();
        resultPanel.gameObject.SetActive(false);

        TrafficLightLevelController controller = canvas.gameObject.AddComponent<TrafficLightLevelController>();
        SetReference(controller, "characterChoiceOverlay", choiceOverlay);
        SetReference(controller, "boyButton", boyButton);
        SetReference(controller, "girlButton", girlButton);
        SetReference(controller, "boyRect", boy);
        SetReference(controller, "girlRect", girl);
        SetReference(controller, "nearLaneSpawn", nearLaneSpawn);
        SetReference(controller, "nearLaneExit", nearLaneExit);
        SetArray(controller, "nearLaneCars", nearLaneCars);
        SetReference(controller, "farLaneSpawn", farLaneSpawn);
        SetReference(controller, "farLaneExit", farLaneExit);
        SetArray(controller, "farLaneCars", farLaneCars);
        SetReference(controller, "nearRedLight", nearRedLamp);
        SetReference(controller, "nearYellowLight", nearYellowLamp);
        SetReference(controller, "nearGreenLight", nearGreenLamp);
        SetReference(controller, "farRedLight", farRedLamp);
        SetReference(controller, "farYellowLight", farYellowLamp);
        SetReference(controller, "farGreenLight", farGreenLamp);
        SetReference(controller, "resultPanel", resultPanel);
        SetReference(controller, "resultTitle", resultTitle);
        SetReference(controller, "resultMessage", resultMessage);
        SetReference(controller, "retryButton", retryButton);
        SetReference(controller, "levelSelectButton", levelSelectButton);

        boy.GetComponent<Level1PlayerCollisionRelay>().Configure(controller);
        girl.GetComponent<Level1PlayerCollisionRelay>().Configure(controller);

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddSceneToBuildSettings(ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Level1_TrafficLight reference-design scene created successfully.");
    }

    [MenuItem("Road Safety/Validate Level 1 - Reference Design")]
    public static void Validate()
    {
        Sprite boySprite = RequireSprite(BoySpritePath);
        Sprite girlSprite = RequireSprite(GirlSpritePath);
        ValidateCharacterPrefab(BoyPrefabPath, boySprite, "PlayerBoy");
        ValidateCharacterPrefab(GirlPrefabPath, girlSprite, "PlayerGirl");
        foreach (string path in CarPaths)
        {
            RequireSprite(path);
        }

        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        string[] required =
        {
            "RoadCrossingEnvironment", "PlayerBoy", "PlayerGirl", "CharacterChoicePanel",
            "BoyButton", "GirlButton", "TrafficViewport", "UpperLeftMovingLane", "LowerRightMovingLane",
            "CenterWaitingIsland",
            "RightMovingTrafficLight", "LeftMovingTrafficLight", "CarRed", "CarBlue",
            "CarYellow", "CarGreen", "CarWhiteVan", "ResultPanel"
        };

        foreach (string name in required)
        {
            if (FindInScene(scene, name) == null)
            {
                throw new MissingReferenceException("Missing Level 1 object: " + name);
            }
        }

        RectTransform roadViewport = FindInScene(scene, "TrafficViewport").GetComponent<RectTransform>();
        RectTransform upperLane = FindInScene(scene, "UpperLeftMovingLane").GetComponent<RectTransform>();
        RectTransform lowerLane = FindInScene(scene, "LowerRightMovingLane").GetComponent<RectTransform>();
        if (roadViewport.GetComponent<RectMask2D>() == null ||
            upperLane.GetComponent<RectMask2D>() == null ||
            lowerLane.GetComponent<RectMask2D>() == null)
        {
            throw new MissingReferenceException("The asphalt and both lanes must have clipping masks.");
        }

        float upperLaneBottom = upperLane.anchoredPosition.y - upperLane.rect.height * 0.5f;
        float lowerLaneTop = lowerLane.anchoredPosition.y + lowerLane.rect.height * 0.5f;
        if (upperLaneBottom - lowerLaneTop < 8f ||
            !Mathf.Approximately(upperLane.rect.height, 120f) ||
            !Mathf.Approximately(lowerLane.rect.height, 170f))
        {
            throw new System.InvalidOperationException("The two traffic lanes overlap or do not match the asphalt perspective.");
        }

        TrafficLightLevelController controller = Object.FindAnyObjectByType<TrafficLightLevelController>();
        if (controller == null)
        {
            throw new MissingReferenceException("TrafficLightLevelController is missing.");
        }

        SerializedObject serialized = new SerializedObject(controller);
        string[] references =
        {
            "characterChoiceOverlay", "boyButton", "girlButton", "boyRect", "girlRect",
            "nearLaneSpawn", "nearLaneExit", "farLaneSpawn", "farLaneExit",
            "nearRedLight", "nearYellowLight", "nearGreenLight",
            "farRedLight", "farYellowLight", "farGreenLight",
            "resultPanel", "resultTitle", "resultMessage",
            "retryButton", "levelSelectButton"
        };

        foreach (string name in references)
        {
            SerializedProperty property = serialized.FindProperty(name);
            if (property == null || property.objectReferenceValue == null)
            {
                throw new MissingReferenceException("Missing controller reference: " + name);
            }
        }

        string[] arrays = { "nearLaneCars", "farLaneCars" };
        for (int laneIndex = 0; laneIndex < arrays.Length; laneIndex++)
        {
            string name = arrays[laneIndex];
            SerializedProperty property = serialized.FindProperty(name);
            if (property == null || !property.isArray || property.arraySize != CarPaths.Length)
            {
                throw new MissingReferenceException("Missing controller array: " + name);
            }

            for (int i = 0; i < property.arraySize; i++)
            {
                if (property.GetArrayElementAtIndex(i).objectReferenceValue == null)
                {
                    throw new MissingReferenceException(name + " has an empty item at " + i);
                }

                RectTransform car = property.GetArrayElementAtIndex(i).objectReferenceValue as RectTransform;
                RectTransform artwork = car != null ? car.Find("Artwork") as RectTransform : null;
                bool shouldFaceLeft = laneIndex == 1;
                RectTransform expectedLane = shouldFaceLeft ? upperLane : lowerLane;
                float requiredMargin = shouldFaceLeft ? 8f : 20f;
                float expectedScaleX = CarSpritesFaceLeft[i] != shouldFaceLeft ? -1f : 1f;
                if (artwork == null || !Mathf.Approximately(artwork.localScale.x, expectedScaleX))
                {
                    throw new System.InvalidOperationException(name + " car " + i + " faces against its travel direction.");
                }

                if (car.parent != expectedLane || car.rect.height > expectedLane.rect.height - requiredMargin ||
                    !Mathf.Approximately(car.anchoredPosition.y, 0f))
                {
                    throw new System.InvalidOperationException(name + " car " + i + " is not fully centered inside its asphalt lane.");
                }
            }
        }

        EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
        if (scenes.Length < 5 || scenes[4].path != ScenePath || !scenes[4].enabled)
        {
            throw new System.InvalidOperationException("Level 1 is not enabled at build index 4.");
        }

        Debug.Log("LEVEL 1 REFERENCE DESIGN VALIDATION PASSED.");
    }

    private static RectTransform CreateMarker(string name, Transform parent, Vector2 position)
    {
        RectTransform marker = CreateUI(name, parent);
        SetRect(marker, new Vector2(0.5f, 0.5f), position, Vector2.one);
        return marker;
    }

    private static RectTransform CreateTrafficViewport(Transform parent)
    {
        RectTransform viewport = CreateUI("TrafficViewport", parent);
        SetRect(viewport, new Vector2(0.5f, 0.5f), new Vector2(0f, -124f), new Vector2(1920f, 352f));
        viewport.gameObject.AddComponent<RectMask2D>();
        return viewport;
    }

    private static RectTransform CreateLaneViewport(string name, Transform parent, float y, float height)
    {
        RectTransform lane = CreateUI(name, parent);
        SetRect(lane, new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(1920f, height));
        lane.gameObject.AddComponent<RectMask2D>();
        return lane;
    }

    private static void CreateCars(Transform nearParent, Transform farParent, out RectTransform[] nearLaneCars, out RectTransform[] farLaneCars)
    {
        string[] names = { "CarRed", "CarBlue", "CarYellow", "CarGreen", "CarWhiteVan" };
        Vector2[] nearSizes =
        {
            new Vector2(220f, 112f),
            new Vector2(285f, 112f),
            new Vector2(232f, 112f),
            new Vector2(232f, 112f),
            new Vector2(243f, 112f)
        };

        nearLaneCars = new RectTransform[CarPaths.Length];
        farLaneCars = new RectTransform[CarPaths.Length];
        for (int i = 0; i < CarPaths.Length; i++)
        {
            Sprite sprite = RequireSprite(CarPaths[i]);
            nearLaneCars[i] = CreateCar(names[i], nearParent, sprite, nearSizes[i], CarSpritesFaceLeft[i], false);
            farLaneCars[i] = CreateCar("Far" + names[i], farParent, sprite, nearSizes[i], CarSpritesFaceLeft[i], true);
        }
    }

    private static RectTransform CreateCar(string name, Transform parent, Sprite sprite, Vector2 size, bool spriteFacesLeft, bool shouldFaceLeft)
    {
        RectTransform root = CreateUI(name, parent);
        SetRect(root, new Vector2(0.5f, 0.5f), Vector2.zero, size);
        root.gameObject.AddComponent<Level1TrafficVehicle>();

        BoxCollider2D collider = root.gameObject.AddComponent<BoxCollider2D>();
        collider.size = size * new Vector2(0.82f, 0.52f);
        collider.isTrigger = true;

        Image artwork = CreateImage("Artwork", root, sprite, White);
        Stretch(artwork.rectTransform);
        artwork.preserveAspect = true;
        artwork.raycastTarget = false;
        bool flipHorizontally = spriteFacesLeft != shouldFaceLeft;
        artwork.rectTransform.localScale = new Vector3(flipHorizontally ? -1f : 1f, 1f, 1f);
        root.gameObject.SetActive(false);
        return root;
    }

    private static RectTransform CreateTrafficLight(string name, Transform parent, Sprite panel, Sprite lampSprite, Vector2 position, string label, TMP_FontAsset font)
    {
        RectTransform root = CreateUI(name, parent);
        SetRect(root, new Vector2(0.5f, 0.5f), position, new Vector2(150f, 320f));

        Image pole = CreateImage("Pole", root, null, new Color(0.15f, 0.17f, 0.18f, 1f));
        SetRect(pole.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -92f), new Vector2(18f, 100f));
        pole.raycastTarget = false;

        Image basePlate = CreateImage("Base", root, null, new Color(0.08f, 0.10f, 0.11f, 1f));
        SetRect(basePlate.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -148f), new Vector2(76f, 16f));
        basePlate.raycastTarget = false;

        Image head = CreateImage("Head", root, panel, new Color(0.045f, 0.055f, 0.065f, 1f));
        SetRect(head.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 42f), new Vector2(98f, 214f));
        head.type = Image.Type.Sliced;
        head.raycastTarget = false;
        CreateCompactLamp(head.transform, "RedLamp", new Vector2(0f, 68f), lampSprite);
        CreateCompactLamp(head.transform, "YellowLamp", Vector2.zero, lampSprite);
        CreateCompactLamp(head.transform, "GreenLamp", new Vector2(0f, -68f), lampSprite);

        TMP_Text direction = CreateText("DirectionLabel", root, label, 18f, White, font);
        SetRect(direction.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -104f), new Vector2(148f, 32f));
        direction.raycastTarget = false;
        return root;
    }

    private static void CreateCompactLamp(Transform parent, string name, Vector2 position, Sprite sprite)
    {
        Image lamp = CreateImage(name, parent, sprite, new Color(0.12f, 0.14f, 0.16f, 0.86f));
        SetRect(lamp.rectTransform, new Vector2(0.5f, 0.5f), position, new Vector2(54f, 54f));
        lamp.type = Image.Type.Simple;
        lamp.raycastTarget = false;
        Outline bezel = lamp.gameObject.AddComponent<Outline>();
        bezel.effectColor = new Color(0.015f, 0.02f, 0.025f, 1f);
        bezel.effectDistance = new Vector2(3f, -3f);
        bezel.useGraphicAlpha = true;
    }

    private static RectTransform CreateCharacterChoiceOverlay(Transform parent, TMP_FontAsset extraBold, TMP_FontAsset semiBold, Sprite panel, Sprite fill, Sprite boy, Sprite girl)
    {
        Image overlay = CreateImage("CharacterChoiceOverlay", parent, null, new Color(0.02f, 0.04f, 0.07f, 0.62f));
        Stretch(overlay.rectTransform);
        CreateCharacterChoicePanel(overlay.transform, extraBold, semiBold, panel, fill, boy, girl);
        return overlay.rectTransform;
    }

    private static RectTransform CreateTrafficLightOverlay(Transform parent, Sprite panel, Sprite lampSprite)
    {
        Image head = CreateImage("TrafficLightOverlay", parent, panel, new Color(0.045f, 0.055f, 0.065f, 1f));
        SetRect(head.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(620f, 155f), new Vector2(126f, 292f));
        head.type = Image.Type.Sliced;
        head.raycastTarget = false;

        CreateLamp(head.transform, "RedLamp", new Vector2(0f, 88f), lampSprite);
        CreateLamp(head.transform, "YellowLamp", Vector2.zero, lampSprite);
        CreateLamp(head.transform, "GreenLamp", new Vector2(0f, -88f), lampSprite);
        return head.rectTransform;
    }

    private static void CreateLamp(Transform parent, string name, Vector2 position, Sprite sprite)
    {
        Image lamp = CreateImage(name, parent, sprite, new Color(0.12f, 0.14f, 0.16f, 0.86f));
        SetRect(lamp.rectTransform, new Vector2(0.5f, 0.5f), position, new Vector2(66f, 66f));
        lamp.type = Image.Type.Simple;
        lamp.raycastTarget = false;
    }

    private static RectTransform CreateCharacterChoicePanel(Transform parent, TMP_FontAsset extraBold, TMP_FontAsset semiBold, Sprite panel, Sprite fill, Sprite boy, Sprite girl)
    {
        Image root = CreateImage("CharacterChoicePanel", parent, panel, new Color(1f, 1f, 1f, 0.99f));
        SetRect(root.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 35f), new Vector2(930f, 650f));
        root.type = Image.Type.Sliced;

        TMP_Text title = CreateText("Title", root.transform, "CHOOSE CHARACTER", 54f, Navy, extraBold);
        SetRect(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -48f), new Vector2(800f, 78f));

        CreateCharacterButton(root.transform, "BoyButton", "BOY", boy, new Vector2(-230f, -65f), Green, fill, semiBold);
        CreateCharacterButton(root.transform, "GirlButton", "GIRL", girl, new Vector2(230f, -65f), Brown, fill, semiBold);
        return root.rectTransform;
    }

    private static void CreateCharacterButton(Transform parent, string name, string label, Sprite artwork, Vector2 position, Color color, Sprite fill, TMP_FontAsset font)
    {
        Image card = CreateImage(name, parent, fill, color);
        SetRect(card.rectTransform, new Vector2(0.5f, 0.5f), position, new Vector2(365f, 440f));
        card.type = Image.Type.Sliced;
        Button button = card.gameObject.AddComponent<Button>();
        button.targetGraphic = card;
        ColorBlock block = button.colors;
        block.normalColor = Color.white;
        block.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
        block.pressedColor = new Color(0.82f, 0.86f, 0.82f, 1f);
        button.colors = block;
        button.gameObject.AddComponent<ButtonPop>();

        Image preview = CreateImage("ExactCharacterArtwork", card.transform, artwork, White);
        SetRect(preview.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(310f, 330f));
        preview.preserveAspect = true;
        preview.raycastTarget = false;

        TMP_Text text = CreateText("Label", card.transform, label, 42f, White, font);
        SetRect(text.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(300f, 70f));
        text.raycastTarget = false;
    }

    private static RectTransform CreateResultPanel(Transform parent, TMP_FontAsset extraBold, TMP_FontAsset medium, Sprite panel, Sprite fill)
    {
        Image root = CreateImage("ResultPanel", parent, panel, new Color(1f, 1f, 1f, 0.99f));
        SetRect(root.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 450f));
        root.type = Image.Type.Sliced;

        TMP_Text title = CreateText("ResultTitle", root.transform, "ACCIDENT!", 62f, Navy, extraBold);
        SetRect(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -58f), new Vector2(650f, 82f));
        TMP_Text message = CreateText("ResultMessage", root.transform, string.Empty, 30f, Navy, medium);
        SetRect(message.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 24f), new Vector2(640f, 130f));

        CreateButton(root.transform, "RetryButton", "PLAY AGAIN", new Vector2(-170f, 58f), new Vector2(270f, 86f), Green, fill, extraBold);
        CreateButton(root.transform, "LevelSelectButton", "LEVEL SELECT", new Vector2(170f, 58f), new Vector2(270f, 86f), Navy, fill, extraBold);
        return root.rectTransform;
    }

    private static void CreateButton(Transform parent, string name, string label, Vector2 position, Vector2 size, Color color, Sprite fill, TMP_FontAsset font)
    {
        Image image = CreateImage(name, parent, fill, color);
        SetRect(image.rectTransform, new Vector2(0.5f, 0f), position, size);
        image.type = Image.Type.Sliced;
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.gameObject.AddComponent<ButtonPop>();
        TMP_Text text = CreateText("Label", image.transform, label, 28f, White, font);
        Stretch(text.rectTransform, 8f, 5f, 8f, 5f);
        text.raycastTarget = false;
    }

    private static GameObject CreateCharacterPrefab(string name, Sprite sprite, string path)
    {
        GameObject root = new GameObject(name, typeof(RectTransform));
        RectTransform rootRect = root.GetComponent<RectTransform>();
        rootRect.sizeDelta = new Vector2(205f, 285f);
        root.AddComponent<Level1PlayerCollisionRelay>();
        BoxCollider2D collider = root.AddComponent<BoxCollider2D>();
        collider.size = new Vector2(105f, 205f);
        collider.isTrigger = true;
        Image artwork = CreateImage("Artwork", rootRect, sprite, White);
        Stretch(artwork.rectTransform);
        artwork.preserveAspect = true;
        artwork.raycastTarget = false;
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static RectTransform CreateCharacterInstance(Transform parent, GameObject prefab, string name)
    {
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        instance.name = name;
        RectTransform rect = instance.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        SetRect(rect, new Vector2(0.5f, 0.5f), new Vector2(0f, -425f), new Vector2(205f, 285f));
        return rect;
    }

    private static void ValidateCharacterPrefab(string path, Sprite expected, string name)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        Image artwork = prefab != null ? prefab.GetComponentInChildren<Image>(true) : null;
        if (prefab == null || prefab.name != name || artwork == null || artwork.sprite != expected)
        {
            throw new MissingReferenceException(name + " does not use its exact sprite.");
        }
    }

    private static GameObject FindInScene(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == name)
                {
                    return child.gameObject;
                }
            }
        }

        return null;
    }

    private static void ConfigureSprite(string path, bool alpha)
    {
        if (!System.IO.File.Exists(path))
        {
            throw new System.IO.FileNotFoundException("Required Level 1 art is missing.", path);
        }

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            throw new System.InvalidOperationException("Could not import sprite: " + path);
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = alpha;
        importer.mipmapEnabled = false;
        importer.sRGBTexture = true;
        importer.filterMode = FilterMode.Bilinear;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 2048;
        importer.SaveAndReimport();
    }

    private static Sprite RequireSprite(string path)
    {
        Sprite sprite = LoadSprite(path);
        if (sprite == null)
        {
            throw new MissingReferenceException("Sprite could not be loaded: " + path);
        }

        return sprite;
    }

    private static Sprite LoadSprite(string path)
    {
        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
        {
            if (asset is Sprite sprite)
            {
                return sprite;
            }
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static void AddSceneToBuildSettings(string path)
    {
        EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
        int index = System.Array.FindIndex(scenes, scene => scene.path == path);
        if (index < 0)
        {
            scenes = scenes.Concat(new[] { new EditorBuildSettingsScene(path, true) }).ToArray();
        }
        else
        {
            scenes[index] = new EditorBuildSettingsScene(path, true);
        }

        EditorBuildSettings.scenes = scenes.OrderBy(scene => SceneOrder(scene.path)).ToArray();
    }

    private static int SceneOrder(string path)
    {
        return path switch
        {
            "Assets/Scenes/SplashScreen.unity" => 0,
            "Assets/Scenes/LoginScene.unity" => 1,
            "Assets/Scenes/MainMenu.unity" => 2,
            "Assets/Scenes/LevelSelect.unity" => 3,
            ScenePath => 4,
            _ => 99
        };
    }

    private static void SetReference(Object target, string name, Object value)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(name);
        property.objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetArray(Object target, string name, Object[] values)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(name);
        property.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
        {
            property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CreateCamera()
    {
        GameObject cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        cameraObject.tag = "MainCamera";
        cameraObject.transform.position = new Vector3(0f, 0f, -10f);
        Camera camera = cameraObject.GetComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.2f, 0.7f, 0.95f, 1f);
        camera.orthographic = true;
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

    private static void EnsureEventSystem()
    {
        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
    }

    private static Image CreateImage(string name, Transform parent, Sprite sprite, Color color)
    {
        Image image = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        image.sprite = sprite;
        image.color = color;
        return image;
    }

    private static RectTransform CreateUI(string name, Transform parent)
    {
        RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }

    private static TMP_Text CreateText(string name, Transform parent, string value, float size, Color color, TMP_FontAsset font)
    {
        TextMeshProUGUI text = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        text.transform.SetParent(parent, false);
        text.text = value;
        text.font = font;
        if (font != null && font.material != null)
        {
            text.fontSharedMaterial = font.material;
        }
        text.fontSize = size;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.color = color;
        text.enableAutoSizing = true;
        text.fontSizeMin = Mathf.Max(14f, size * 0.7f);
        text.fontSizeMax = size;
        return text;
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

    private static Color Hex(string value)
    {
        ColorUtility.TryParseHtmlString("#" + value, out Color color);
        return color;
    }
}
