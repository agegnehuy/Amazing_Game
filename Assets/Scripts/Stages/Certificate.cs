using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RoadSafetyLearningGame.Stages
{
    /// <summary>The reward for finishing every stage: a certificate with the child's name, stars and points.</summary>
    public static class Certificate
    {
        public static bool Earned
        {
            get
            {
                for (int stage = 1; stage <= StageList.Count; stage++)
                {
                    if (!StageList.IsComplete(stage))
                    {
                        return false;
                    }
                }
                return true;
            }
        }

        public static void Show(MonoBehaviour owner, Transform canvas, StageKit kit)
        {
            Image dim = StageKit.NewImage(canvas, "Certificate", null, new Color(0.02f, 0.08f, 0.2f, 0.8f), Vector2.zero, Vector2.zero);
            dim.rectTransform.anchorMin = Vector2.zero;
            dim.rectTransform.anchorMax = Vector2.one;
            dim.raycastTarget = true;
            Transform frame = kit.NewPanel(dim.transform, "Frame", StageKit.Gold, Vector2.zero, new Vector2(1180f, 880f)).transform;
            Transform card = kit.NewPanel(frame, "Card", new Color(1f, 0.985f, 0.93f), Vector2.zero, new Vector2(1136f, 836f)).transform;

            int stars = 0;
            for (int stage = 1; stage <= StageList.Count; stage++)
            {
                stars += StageList.StarsFor(StageList.BestPoints(stage));
            }

            string child = PlayerPrefs.GetString("ChildName", string.Empty).Trim();
            kit.NewText(card, 34f, StageKit.Blue, new Vector2(0f, 350f), new Vector2(1000f, 50f)).text = "CERTIFICATE";
            kit.NewText(card, 76f, StageKit.Green, new Vector2(0f, 275f), new Vector2(1080f, 100f)).text = "ROAD SAFETY HERO";
            StageKit.NewImage(card, "Logo", Resources.Load<Sprite>("Brand/LogoShield"), Color.white, new Vector2(-468f, 302f), new Vector2(132f, 150f)).preserveAspect = true;
            StageKit.AddStars(owner, card, 3, new Vector2(0f, 135f), 130f);
            TMP_Text name = kit.NewText(card, 84f, StageKit.Navy, new Vector2(0f, -10f), new Vector2(1000f, 110f));
            name.enableAutoSizing = true;
            name.fontSizeMin = 36f;
            name.fontSizeMax = 84f;
            name.richText = false;
            name.text = child.Length == 0 ? "You!" : child;
            kit.NewText(card, 34f, StageKit.Navy, new Vector2(0f, -115f), new Vector2(1000f, 60f)).text = $"finished all {StageList.Count} stages and knows how to cross safely";
            kit.NewText(card, 40f, StageKit.Blue, new Vector2(0f, -185f), new Vector2(1000f, 60f)).text = $"{stars} of {StageList.Count * 3} stars   {StageList.TotalPoints} points";
            kit.NewText(card, 28f, StageKit.Navy, new Vector2(0f, -240f), new Vector2(1000f, 44f)).text = DateTime.Now.ToString("d MMMM yyyy", System.Globalization.CultureInfo.InvariantCulture);
            // Named like the other popups' buttons, so B and Escape close it too.
            kit.NewButton(card, "CloseButton", "CLOSE", StageKit.Blue, new Vector2(0f, -335f), new Vector2(340f, 104f), () => UnityEngine.Object.Destroy(dim.gameObject));
            owner.StartCoroutine(StageKit.Pop(frame));
            owner.StartCoroutine(StageKit.Confetti(dim.transform));
            UI.GameAudio.Play("Win");
        }
    }
}
