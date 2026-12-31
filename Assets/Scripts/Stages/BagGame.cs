using System.Collections.Generic;
using RoadSafetyLearningGame.Level1;
using UnityEngine;
using UnityEngine.UI;

namespace RoadSafetyLearningGame.Stages
{
    /// <summary>Stage 8: walk left and right to catch things that keep you safe, and let the others fall.</summary>
    public sealed class BagGame : StageGame
    {
        private const int GoodItems = 12;
        private const int BadItems = 6;
        private const float ChildSpeed = 720f;
        private const float ChildScale = 0.95f;
        private const float GroundY = -380f;
        private static readonly string[] Good = { "Helmet", "Vest", "Torch", "Bag" };
        private static readonly string[] Bad = { "Phone", "Headphones", "Ball" };

        private readonly List<Image> falling = new List<Image>();
        private readonly bool[] order = new bool[GoodItems + BadItems];
        private RectTransform child;
        private float nextDrop;
        private int dropped;
        private int caught;

        protected override void Build()
        {
            for (int i = 0; i < GoodItems; i++)
            {
                order[i] = true;
            }
            Shuffle(order);

            Image ground = Kit.NewPanel(Canvas, "Ground", new Color(0.45f, 0.72f, 0.36f), new Vector2(0f, GroundY - 95f), new Vector2(3200f, 150f));
            Kit.NewPanel(ground.transform, "Path", new Color(0.93f, 0.88f, 0.76f), new Vector2(0f, 35f), new Vector2(3200f, 58f));
            child = new GameObject("Child", typeof(RectTransform)).GetComponent<RectTransform>();
            child.SetParent(Canvas, false);
            child.sizeDelta = new Vector2(205f, 285f);
            child.localScale = Vector3.one * ChildScale;
            // The feet are 88 units below the middle of the artwork.
            child.anchoredPosition = new Vector2(0f, GroundY - 50f + 88f * ChildScale);
            CharacterRig.Create(child, ChildArt, CharacterRig.View.Side).FootstepSounds = true;
            Say("Catch the things that keep you safe!");
            UI.PadNavigation.GameplayActive = true;
        }

        private void Update()
        {
            if (!Playing)
            {
                return;
            }

            Move();
            if (dropped < order.Length && Time.time >= nextDrop)
            {
                Drop();
            }

            for (int i = falling.Count - 1; i >= 0; i--)
            {
                Image item = falling[i];
                float speed = 300f + 9f * dropped;
                item.rectTransform.anchoredPosition += Vector2.down * (speed * Time.deltaTime);
                item.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 10f * Mathf.Sin(Time.time * 3f + i));
                Vector2 position = item.rectTransform.anchoredPosition;
                bool touched = Mathf.Abs(position.x - child.anchoredPosition.x) < 105f && position.y < GroundY + 130f && position.y > GroundY - 60f;
                if (!touched && position.y > GroundY - 70f)
                {
                    continue;
                }

                falling.RemoveAt(i);
                Destroy(item.gameObject);
                if (touched)
                {
                    Catch(item.name);
                }
            }

            if (dropped == order.Length && falling.Count == 0)
            {
                Finish($"You packed {caught} of {GoodItems} safety things!");
            }
        }

        private void Move()
        {
            float direction = 0f;
            Vector2 held = UI.PadNavigation.HeldDirection;
            if (held.x != 0f)
            {
                direction = Mathf.Clamp(held.x, -1f, 1f);
            }
            else if (TryGetPointer(Canvas, out Vector2 point) && Mathf.Abs(point.x - child.anchoredPosition.x) > 14f)
            {
                direction = Mathf.Sign(point.x - child.anchoredPosition.x);
            }

            if (direction == 0f)
            {
                return;
            }

            float edge = PlayArea.x * 0.5f - 90f;
            child.anchoredPosition = new Vector2(Mathf.Clamp(child.anchoredPosition.x + direction * ChildSpeed * Time.deltaTime, -edge, edge), child.anchoredPosition.y);
            // The art faces left.
            child.localScale = new Vector3(direction > 0f ? -ChildScale : ChildScale, ChildScale, 1f);
        }

        private void Drop()
        {
            string[] kinds = order[dropped] ? Good : Bad;
            string kind = kinds[Random.Range(0, kinds.Length)];
            // Never so far from the child that it cannot be reached.
            float x = Mathf.Clamp(child.anchoredPosition.x + Random.Range(-620f, 620f), -580f, 580f);
            falling.Add(StageKit.NewImage(Canvas, kind, Resources.Load<Sprite>("Items/" + kind), Color.white, new Vector2(x, 330f), new Vector2(150f, 150f)));
            dropped++;
            nextDrop = Time.time + Mathf.Lerp(1.6f, 1.05f, dropped / (float)order.Length);
        }

        private void Catch(string kind)
        {
            if (System.Array.IndexOf(Good, kind) >= 0)
            {
                caught++;
                Score.Add(StageList.MaxPoints / GoodItems);
                Say(kind switch
                {
                    "Helmet" => "A helmet protects your head!",
                    "Vest" => "Drivers can see your bright vest!",
                    "Torch" => "A light helps people see you in the dark!",
                    _ => "Your school bag. Keep your hands free!"
                });
                return;
            }

            Score.Add(-15);
            Say(kind switch
            {
                "Phone" => "No phone near the road. Look at the cars!",
                "Headphones" => "No loud music. You need to hear the cars!",
                _ => "No ball games near the road!"
            });
        }
    }
}
