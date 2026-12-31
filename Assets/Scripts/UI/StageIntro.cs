using System.Collections;
using RoadSafetyLearningGame.Stages;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RoadSafetyLearningGame.UI
{
    /// <summary>Opens a stage with its number, name and progress dots, then fades away.</summary>
    public sealed class StageIntro : MonoBehaviour
    {
        public static void Show(Transform canvas, TMP_FontAsset font, Sprite roundSprite, int stage)
        {
            Image cover = NewImage(canvas, "StageIntro", null, new Color(0.035f, 0.14f, 0.32f, 1f), Vector2.zero, Vector2.zero);
            cover.rectTransform.anchorMin = Vector2.zero;
            cover.rectTransform.anchorMax = Vector2.one;
            // Nothing behind the title can be pressed until it is gone.
            cover.raycastTarget = true;
            NewText(cover.transform, font, $"STAGE {stage}", 110f, new Color(1f, 0.8f, 0.13f), 90f);
            NewText(cover.transform, font, StageList.All[stage - 1].title, 54f, Color.white, -20f);
            for (int i = 1; i <= StageList.Count; i++)
            {
                Color color = i < stage ? new Color(0.25f, 0.78f, 0.35f) : i == stage ? new Color(1f, 0.8f, 0.13f) : new Color(1f, 1f, 1f, 0.25f);
                NewImage(cover.transform, "Dot", roundSprite, color, new Vector2((i - (StageList.Count + 1) * 0.5f) * 78f, -130f), Vector2.one * (i == stage ? 50f : 36f)).type = Image.Type.Sliced;
            }
            cover.gameObject.AddComponent<StageIntro>();
        }

        private IEnumerator Start()
        {
            CanvasGroup group = gameObject.AddComponent<CanvasGroup>();
            transform.SetAsLastSibling();
            yield return new WaitForSeconds(1.5f);
            for (float t = 0f; t < 0.4f; t += Time.deltaTime)
            {
                group.alpha = 1f - t / 0.4f;
                yield return null;
            }
            Destroy(gameObject);
        }

        private static void NewText(Transform parent, TMP_FontAsset font, string value, float size, Color color, float y)
        {
            TextMeshProUGUI text = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            text.transform.SetParent(parent, false);
            text.font = font;
            text.text = value;
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            text.rectTransform.anchoredPosition = new Vector2(0f, y);
            text.rectTransform.sizeDelta = new Vector2(1060f, 140f);
        }

        private static Image NewImage(Transform parent, string name, Sprite sprite, Color color, Vector2 position, Vector2 size)
        {
            Image image = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            image.rectTransform.anchoredPosition = position;
            image.rectTransform.sizeDelta = size;
            return image;
        }
    }
}
