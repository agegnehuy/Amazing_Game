using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class SceneFlowRepair
{
    private const string SplashScenePath = "Assets/Scenes/SplashScreen.unity";
    private const string LoginScenePath = "Assets/Scenes/LoginScene.unity";
    private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
    private const string LevelSelectScenePath = "Assets/Scenes/LevelSelect.unity";

    [InitializeOnLoadMethod]
    private static void PinPlayModeToSplashScreen()
    {
        if (!System.IO.File.Exists(SplashScenePath))
        {
            return;
        }

        SceneAsset splashScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(SplashScenePath);
        if (splashScene != null)
        {
            EditorSceneManager.playModeStartScene = splashScene;
        }
    }

    [MenuItem("Road Safety/Repair Scene Flow")]
    public static void Repair()
    {
        RepairEventSystem(SplashScenePath);
        RepairEventSystem(LoginScenePath);
        RepairEventSystem(MainMenuScenePath);
        RepairEventSystem(LevelSelectScenePath);
        AddSceneToBuildSettings(MainMenuScenePath);
        AddSceneToBuildSettings(LevelSelectScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    [MenuItem("Road Safety/Open From Splash Screen")]
    public static void OpenFromSplashScreen()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Exit Play Mode before opening SplashScreen from the editor menu.");
            return;
        }

        if (!System.IO.File.Exists(SplashScenePath))
        {
            Debug.LogError($"Missing splash scene at {SplashScenePath}");
            return;
        }

        AddSceneToBuildSettings(SplashScenePath);
        AddSceneToBuildSettings(LoginScenePath);
        AddSceneToBuildSettings(MainMenuScenePath);
        AddSceneToBuildSettings(LevelSelectScenePath);

        SceneAsset splashScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(SplashScenePath);
        EditorSceneManager.playModeStartScene = splashScene;
        EditorSceneManager.OpenScene(SplashScenePath, OpenSceneMode.Single);

        Debug.Log("Ready to play from SplashScreen. Press Play in the Unity Editor.");
    }

    [MenuItem("Road Safety/Repair Splash Screen Visuals")]
    public static void RepairSplashScreenVisuals()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Exit Play Mode before repairing SplashScreen visuals.");
            return;
        }

        if (!System.IO.File.Exists(SplashScenePath))
        {
            Debug.LogError($"Missing splash scene at {SplashScenePath}");
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(SplashScenePath, OpenSceneMode.Single);
        EnsureMainCamera();

        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas != null)
        {
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.worldCamera = null;
            canvas.targetDisplay = 0;
            canvas.transform.localScale = Vector3.one;

            RectTransform canvasRect = canvas.GetComponent<RectTransform>();
            if (canvasRect != null)
            {
                canvasRect.localScale = Vector3.one;
            }

            RepairSplashBackgrounds(canvas.transform);
            EditorUtility.SetDirty(canvas.gameObject);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("SplashScreen visuals repaired: camera restored, canvas scale reset, and background set to the menu background image.");
    }

    private static void RepairEventSystem(string scenePath)
    {
        if (!System.IO.File.Exists(scenePath))
        {
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(scenePath);
        EventSystem eventSystem = Object.FindFirstObjectByType<EventSystem>();
        if (eventSystem == null)
        {
            eventSystem = new GameObject("EventSystem", typeof(EventSystem)).GetComponent<EventSystem>();
        }

        StandaloneInputModule oldInputModule = eventSystem.GetComponent<StandaloneInputModule>();
        if (oldInputModule == null)
        {
            oldInputModule = eventSystem.gameObject.AddComponent<StandaloneInputModule>();
        }
        oldInputModule.enabled = true;

        InputSystemUIInputModule inputSystemModule = eventSystem.GetComponent<InputSystemUIInputModule>();
        if (inputSystemModule != null)
        {
            Object.DestroyImmediate(inputSystemModule);
        }

        EditorUtility.SetDirty(eventSystem.gameObject);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void EnsureMainCamera()
    {
        Camera camera = Camera.main;
        if (camera == null)
        {
            GameObject cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            camera = cameraObject.GetComponent<Camera>();
        }

        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.black;
        camera.orthographic = true;
        camera.transform.position = new Vector3(0f, 0f, -10f);
        EditorUtility.SetDirty(camera.gameObject);
    }

    private static void RepairSplashBackgrounds(Transform canvasTransform)
    {
        Sprite backgroundSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/SplashBackground.png");
        bool assignedMainBackground = false;

        for (int i = 0; i < canvasTransform.childCount; i++)
        {
            Transform child = canvasTransform.GetChild(i);
            if (child.name != "Background")
            {
                continue;
            }

            Image image = child.GetComponent<Image>();
            RectTransform rect = child.GetComponent<RectTransform>();
            bool fullScreen = rect != null
                && rect.anchorMin == Vector2.zero
                && rect.anchorMax == Vector2.one
                && rect.offsetMin == Vector2.zero
                && rect.offsetMax == Vector2.zero;

            if (!fullScreen)
            {
                continue;
            }

            if (!assignedMainBackground)
            {
                child.gameObject.SetActive(true);
                if (image != null)
                {
                    image.sprite = backgroundSprite;
                    image.color = Color.white;
                    image.type = Image.Type.Simple;
                    image.preserveAspect = true;
                    EditorUtility.SetDirty(image);
                }
                assignedMainBackground = true;
            }
            else
            {
                child.gameObject.SetActive(false);
            }

            EditorUtility.SetDirty(child.gameObject);
        }
    }

    private static void AddSceneToBuildSettings(string scenePath)
    {
        if (!System.IO.File.Exists(scenePath))
        {
            return;
        }

        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (scenes.Exists(scene => scene.path == scenePath))
        {
            return;
        }

        scenes.Add(new EditorBuildSettingsScene(scenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static void SetRect(RectTransform rect, Vector2 anchor, Vector2 anchoredPosition, Vector2 size)
    {
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
