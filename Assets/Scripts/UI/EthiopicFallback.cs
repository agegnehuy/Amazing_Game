using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RoadSafetyLearningGame.UI
{
    /// <summary>Lets every screen show Amharic letters, for example in the child's name.</summary>
    public static class EthiopicFallback
    {
        private static TMP_FontAsset ethiopicFont;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            SceneManager.sceneLoaded -= Apply;
            SceneManager.sceneLoaded += Apply;
        }

        private static void Apply(Scene scene, LoadSceneMode mode)
        {
            if (ethiopicFont == null)
            {
                ethiopicFont = Resources.Load<TMP_FontAsset>("NotoSansEthiopic-Regular SDF");
            }
            if (ethiopicFont == null)
            {
                Font sourceFont = Resources.Load<Font>("NotoSansEthiopic-Regular");
                if (sourceFont != null)
                {
                    ethiopicFont = TMP_FontAsset.CreateFontAsset(sourceFont);
                    ethiopicFont.name = "NotoSansEthiopic-Regular Runtime SDF";
                }
            }

            if (ethiopicFont == null)
            {
                return;
            }

            foreach (TMP_Text text in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                TMP_FontAsset font = text.font;
                if (font != null && font != ethiopicFont && (font.fallbackFontAssetTable == null || !font.fallbackFontAssetTable.Contains(ethiopicFont)))
                {
                    font.fallbackFontAssetTable ??= new System.Collections.Generic.List<TMP_FontAsset>();
                    font.fallbackFontAssetTable.Add(ethiopicFont);
                }

                if (text.text != null && text.text.Contains("አ"))
                {
                    text.font = ethiopicFont;
                }
            }
        }
    }
}
