using UnityEngine;
using UnityEngine.UI;

namespace RoadSafetyLearningGame.Level1
{
    /// <summary>Fades a traffic lamp on and off, with a soft glow around it while it is lit.</summary>
    public sealed class SignalLamp : MonoBehaviour
    {
        private Image lamp;
        private Image glow;
        private Color litColor;
        private Color offColor;
        private bool lit;
        private float level;

        public void SetLit(bool value, Color color)
        {
            if (lamp == null)
            {
                lamp = GetComponent<Image>();
                glow = CharacterRig.AddImage(transform, "Glow", "SoftGlow", Color.clear);
                glow.rectTransform.sizeDelta = lamp.rectTransform.sizeDelta * 3.2f;
                level = value ? 1f : 0f;
            }

            lit = value;
            litColor = color;
            offColor = Color.Lerp(new Color(0.025f, 0.03f, 0.035f, 1f), color, 0.18f);
            Apply();
        }

        private void Update()
        {
            level = Mathf.MoveTowards(level, lit ? 1f : 0f, Time.deltaTime * 5f);
            Apply();
        }

        private void Apply()
        {
            lamp.color = Color.Lerp(offColor, litColor, level);
            float pulse = 0.5f + 0.1f * Mathf.Sin(Time.time * 3f);
            glow.color = new Color(litColor.r, litColor.g, litColor.b, level * pulse);
        }
    }
}
