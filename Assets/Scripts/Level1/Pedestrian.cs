using UnityEngine;

namespace RoadSafetyLearningGame.Level1
{
    /// <summary>Strolls back and forth along a sidewalk and stops now and then to look around.</summary>
    public sealed class Pedestrian : MonoBehaviour
    {
        private RectTransform rect;
        private float minX;
        private float maxX;
        private float maxSpeed;
        private float targetX;
        private float speed;
        private float pause;

        public void Configure(float from, float to, float walkingSpeed)
        {
            rect = (RectTransform)transform;
            minX = from;
            maxX = to;
            maxSpeed = walkingSpeed;
            targetX = Random.Range(minX, maxX);
        }

        private void Update()
        {
            if (pause > 0f)
            {
                pause -= Time.deltaTime;
                return;
            }

            float remaining = targetX - rect.anchoredPosition.x;
            if (Mathf.Abs(remaining) < 1f)
            {
                speed = 0f;
                pause = Random.Range(1.5f, 4f);
                // Always a real walk, never a one-step shuffle.
                float middle = (minX + maxX) * 0.5f;
                targetX = targetX > middle ? Random.Range(minX, middle - 60f) : Random.Range(middle + 60f, maxX);
                return;
            }

            // The art faces left; mirror it to walk right.
            rect.localScale = new Vector3(remaining > 0f ? -rect.localScale.y : rect.localScale.y, rect.localScale.y, 1f);

            // Ease in from a stop and out before the target.
            float target = Mathf.Min(maxSpeed, Mathf.Abs(remaining) * 1.5f + 4f);
            speed = Mathf.MoveTowards(speed, target, Time.deltaTime * 80f);
            rect.anchoredPosition += new Vector2(Mathf.Sign(remaining) * Mathf.Min(speed * Time.deltaTime, Mathf.Abs(remaining)), 0f);
        }
    }
}
