using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using RoadSafetyLearningGame.MainMenu;

public static class MainMenuHowToPlayPopupInstaller
{
    private const string ScenePath = "Assets/Scenes/MainMenu.unity";
    private const string WhitePanelPath = "Assets/Art/UI/rounded_white_panel.png";
    private const string DarkPanelPath = "Assets/Art/UI/rounded_dark_bar.png";
    private const string GreenButtonPath = "Assets/Art/UI/rounded_green_fill.png";

    private static readonly Color32 Navy = new Color32(8, 30, 70, 255);
    private static readonly Color32 Blue = new Color32(23, 116, 217, 255);
    private static readonly Color32 Red = new Color32(229, 28, 35, 255);
    private static readonly Color32 Green = new Color32(78, 190, 0, 255);
    private static readonly Color32 Orange = new Color32(255, 172, 22, 255);
    private static readonly Color32 Ink = new Color32(10, 14, 42, 255);

    [MenuItem("Road Safety/Install How To Play Popup")]
    public static void Install()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            Debug.LogError("MainMenu scene does not contain a Canvas.");
            return;
        }

        TMP_FontAsset titleFont = LoadFont("Assets/Fonts/Poppins/Poppins-SemiBold SDF.asset");
        TMP_FontAsset bodyFont = LoadFont("Assets/Fonts/Poppins/Poppins-Medium SDF.asset");
        TMP_FontAsset badgeFont = LoadFont("Assets/Fonts/Poppins/Poppins-SemiBold SDF.asset");
        Sprite whitePanel = LoadSprite(WhitePanelPath);
        Sprite darkPanel = LoadSprite(DarkPanelPath);
        Sprite greenButton = LoadSprite(GreenButtonPath);

        RectTransform popupLayer = FindOrCreateRect("PopupLayer", canvas.transform);
        Stretch(popupLayer);
        popupLayer.SetAsLastSibling();

        Transform oldHowTo = popupLayer.Find("HowToPlayPanel");
        if (oldHowTo != null)
        {
            Object.DestroyImmediate(oldHowTo.gameObject);
        }

        RectTransform howToPanel = CreateRect("HowToPlayPanel", popupLayer);
        Stretch(howToPanel);
        CanvasGroup canvasGroup = howToPanel.gameObject.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        Image dim = CreateImage("DimBackground", howToPanel, null, new Color32(0, 0, 0, 172));
        Stretch(dim.rectTransform);
        Button dimButton = dim.gameObject.AddComponent<Button>();
        dimButton.transition = Selectable.Transition.None;

        RectTransform card = CreateRect("ContentCard", howToPanel);
        SetRect(card, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(940f, 790f));
        Image cardImage = CreateImage("Background", card, whitePanel, new Color32(255, 255, 255, 252));
        Stretch(cardImage.rectTransform);
        cardImage.type = Image.Type.Sliced;

        Image titleBg = CreateImage("TitleHeader", card, darkPanel, Blue);
        SetRect(titleBg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 28f), new Vector2(640f, 88f));
        titleBg.type = Image.Type.Sliced;
        TMP_Text title = CreateText("Title", titleBg.transform, "HOW TO PLAY", 48f, TextAlignmentOptions.Center, Color.white, titleFont, FontStyles.Bold);
        Stretch(title.rectTransform, 34f, 8f, 34f, 8f);

        Button closeButton = CreateCloseButton(card, whitePanel, titleFont);

        CreateInstruction(card, "Instruction1", 1, "EDGE", "<b><color=#13A000>STOP</color></b>\nStop at the edge of the road.", new Color32(42, 190, 0, 255), new Vector2(0f, -100f), bodyFont, badgeFont, whitePanel);
        CreateInstruction(card, "Instruction2", 2, "EYES", "<b><color=#008EEA>LOOK</color></b>\nLook left and right for vehicles.", new Color32(0, 161, 236, 255), new Vector2(0f, -194f), bodyFont, badgeFont, whitePanel);
        CreateInstruction(card, "Instruction3", 3, "RED\nLIGHT", "<b><color=#E51C23>WAIT FOR RED</color></b>\nWait until the traffic light for the cars turns RED.", Red, new Vector2(0f, -288f), bodyFont, badgeFont, whitePanel, true);
        CreateInstruction(card, "Instruction4", 4, "CAR\nOK", "<b><color=#6B4BDF>CHECK</color></b>\nMake sure all vehicles have completely stopped.", new Color32(106, 75, 223, 255), new Vector2(0f, -382f), bodyFont, badgeFont, whitePanel);
        CreateInstruction(card, "Instruction5", 5, "ZEBRA", "<b><color=#E51C23>CROSS</color></b>\nCross carefully on the zebra crossing.", new Color32(229, 28, 35, 255), new Vector2(0f, -476f), bodyFont, badgeFont, whitePanel);

        CreateSafetyTip(card, whitePanel, bodyFont, badgeFont);
        Button closeFooterButton = CreateFooterCloseButton(card, greenButton, titleFont);

        MenuPopupController controller = canvas.GetComponent<MenuPopupController>();
        if (controller == null)
        {
            controller = canvas.gameObject.AddComponent<MenuPopupController>();
        }

        Transform languagePanel = popupLayer.Find("LanguagePanel");
        SerializedObject controllerSo = new SerializedObject(controller);
        controllerSo.FindProperty("popupLayer").objectReferenceValue = popupLayer.gameObject;
        controllerSo.FindProperty("howToPlayPanel").objectReferenceValue = howToPanel.gameObject;
        controllerSo.FindProperty("languagePanel").objectReferenceValue = languagePanel != null ? languagePanel.gameObject : null;
        controllerSo.FindProperty("howToPlayCanvasGroup").objectReferenceValue = canvasGroup;
        controllerSo.FindProperty("howToPlayContentCard").objectReferenceValue = card;
        AssignMainMenuSelectables(controllerSo, canvas.transform, popupLayer);
        controllerSo.ApplyModifiedPropertiesWithoutUndo();

        ClearPersistentCalls(dimButton.onClick);
        ClearPersistentCalls(closeButton.onClick);
        ClearPersistentCalls(closeFooterButton.onClick);
        UnityEventTools.AddPersistentListener(dimButton.onClick, controller.CloseAll);
        UnityEventTools.AddPersistentListener(closeButton.onClick, controller.CloseAll);
        UnityEventTools.AddPersistentListener(closeFooterButton.onClick, controller.CloseAll);

        Button howToButton = FindButton(canvas.transform, "HowToPlayButton");
        if (howToButton != null)
        {
            ClearPersistentCalls(howToButton.onClick);
            UnityEventTools.AddPersistentListener(howToButton.onClick, controller.OpenHowToPlay);
        }
        else
        {
            Debug.LogWarning("Could not find HowToPlayButton to wire automatically.");
        }

        howToPanel.gameObject.SetActive(false);
        popupLayer.gameObject.SetActive(false);

        EditorUtility.SetDirty(controller);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    private static void AssignMainMenuSelectables(SerializedObject controllerSo, Transform canvas, RectTransform popupLayer)
    {
        Selectable[] selectables = canvas.GetComponentsInChildren<Selectable>(true);
        List<Selectable> menuSelectables = new List<Selectable>();
        foreach (Selectable selectable in selectables)
        {
            if (selectable != null && !selectable.transform.IsChildOf(popupLayer))
            {
                menuSelectables.Add(selectable);
            }
        }

        SerializedProperty array = controllerSo.FindProperty("mainMenuSelectables");
        array.arraySize = menuSelectables.Count;
        for (int i = 0; i < menuSelectables.Count; i++)
        {
            array.GetArrayElementAtIndex(i).objectReferenceValue = menuSelectables[i];
        }
    }

    private static void CreateInstruction(Transform parent, string name, int number, string icon, string instruction, Color32 color, Vector2 position, TMP_FontAsset font, TMP_FontAsset badgeFont, Sprite rowSprite, bool isPrimaryRule = false)
    {
        RectTransform row = CreateRect(name, parent);
        SetRect(row, new Vector2(0.5f, 1f), position, new Vector2(760f, 82f));
        Image rowBg = CreateImage("Background", row, rowSprite, isPrimaryRule ? new Color32(255, 238, 238, 252) : new Color32(255, 255, 255, 245));
        Stretch(rowBg.rectTransform);
        rowBg.type = Image.Type.Sliced;

        Image badge = CreateImage("NumberBadge", row, rowSprite, color);
        SetRect(badge.rectTransform, new Vector2(0f, 0.5f), new Vector2(32f, 0f), new Vector2(62f, 62f));
        badge.type = Image.Type.Sliced;
        TMP_Text numberText = CreateText("Number", badge.transform, number.ToString(), 34f, TextAlignmentOptions.Center, Color.white, badgeFont, FontStyles.Bold);
        Stretch(numberText.rectTransform);

        TMP_Text iconText = CreateText("Icon", row, icon, isPrimaryRule ? 30f : 25f, TextAlignmentOptions.Center, color, badgeFont, FontStyles.Bold);
        SetRect(iconText.rectTransform, new Vector2(0f, 0.5f), new Vector2(136f, 0f), new Vector2(120f, 58f));

        TMP_Text body = CreateText("Text", row, instruction, isPrimaryRule ? 30f : 29f, TextAlignmentOptions.Left, new Color32(31, 45, 90, 255), font, FontStyles.Normal);
        Stretch(body.rectTransform, 278f, 10f, 34f, 10f);
    }

    private static void CreateSafetyTip(Transform parent, Sprite sprite, TMP_FontAsset font, TMP_FontAsset titleFont)
    {
        RectTransform tip = CreateRect("SafetyTip", parent);
        SetRect(tip, new Vector2(0.5f, 1f), new Vector2(0f, -582f), new Vector2(760f, 118f));
        Image tipBg = CreateImage("Background", tip, sprite, new Color32(255, 242, 191, 255));
        Stretch(tipBg.rectTransform);
        tipBg.type = Image.Type.Sliced;

        TMP_Text shield = CreateText("Icon", tip, "SHIELD", 27f, TextAlignmentOptions.Center, new Color32(245, 163, 0, 255), titleFont, FontStyles.Bold);
        SetRect(shield.rectTransform, new Vector2(0f, 0.5f), new Vector2(72f, 0f), new Vector2(112f, 74f));

        TMP_Text title = CreateText("Title", tip, "SAFETY TIP", 31f, TextAlignmentOptions.Left, Navy, titleFont, FontStyles.Bold);
        SetRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(170f, -18f), new Vector2(470f, 36f));

        TMP_Text body = CreateText("Text", tip, "RED FOR CARS = WAIT, CHECK, THEN CROSS.", 27f, TextAlignmentOptions.Left, new Color32(31, 45, 90, 255), font, FontStyles.Normal);
        SetRect(body.rectTransform, new Vector2(0f, 1f), new Vector2(170f, -58f), new Vector2(540f, 42f));
    }

    private static Button CreateCloseButton(Transform parent, Sprite sprite, TMP_FontAsset font)
    {
        Image image = CreateImage("CloseCircleButton", parent, sprite, Red);
        SetRect(image.rectTransform, new Vector2(1f, 1f), new Vector2(-22f, -22f), new Vector2(62f, 62f));
        image.type = Image.Type.Sliced;
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        TMP_Text label = CreateText("Text", image.transform, "X", 36f, TextAlignmentOptions.Center, Color.white, font, FontStyles.Bold);
        Stretch(label.rectTransform);
        return button;
    }

    private static Button CreateFooterCloseButton(Transform parent, Sprite sprite, TMP_FontAsset font)
    {
        Image image = CreateImage("CloseButton", parent, sprite, Green);
        SetRect(image.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(340f, 78f));
        image.type = Image.Type.Sliced;
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.colors = CreateButtonColors();
        image.gameObject.AddComponent<ButtonScaleFeedback>();
        TMP_Text label = CreateText("Text", image.transform, "CLOSE", 34f, TextAlignmentOptions.Center, Color.white, font, FontStyles.Bold);
        Stretch(label.rectTransform, 18f, 8f, 18f, 8f);
        return button;
    }

    private static RectTransform FindOrCreateRect(string name, Transform parent)
    {
        Transform child = parent.Find(name);
        return child != null ? child.GetComponent<RectTransform>() : CreateRect(name, parent);
    }

    private static RectTransform CreateRect(string name, Transform parent)
    {
        RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }

    private static Image CreateImage(string name, Transform parent, Sprite sprite, Color color)
    {
        Image image = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = true;
        return image;
    }

    private static TMP_Text CreateText(string name, Transform parent, string text, float size, TextAlignmentOptions alignment, Color color, TMP_FontAsset font, FontStyles style = FontStyles.Bold)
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
        label.fontStyle = style;
        label.alignment = alignment;
        label.color = color;
        label.enableAutoSizing = true;
        label.fontSizeMin = Mathf.Max(14f, size * 0.72f);
        label.fontSizeMax = size;
        return label;
    }

    private static ColorBlock CreateButtonColors()
    {
        ColorBlock colors = ColorBlock.defaultColorBlock;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color32(245, 255, 245, 255);
        colors.pressedColor = new Color32(215, 235, 215, 255);
        colors.selectedColor = colors.highlightedColor;
        colors.disabledColor = new Color32(160, 160, 160, 255);
        colors.fadeDuration = 0.08f;
        return colors;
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

    private static Button FindButton(Transform parent, string name)
    {
        foreach (Button button in parent.GetComponentsInChildren<Button>(true))
        {
            if (button.name == name)
            {
                return button;
            }
        }

        return null;
    }

    private static void ClearPersistentCalls(UnityEvent unityEvent)
    {
        for (int i = unityEvent.GetPersistentEventCount() - 1; i >= 0; i--)
        {
            UnityEventTools.RemovePersistentListener(unityEvent, i);
        }
    }

    private static TMP_FontAsset LoadFont(string path)
    {
        return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path)
            ?? AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
    }

    private static Sprite LoadSprite(string path)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
