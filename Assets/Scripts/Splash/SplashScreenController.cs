using System.Collections;
using System.Collections.Generic;
using RoadSafetyLearningGame.Level1;
using RoadSafetyLearningGame.Stages;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RoadSafetyLearningGame.Splash
{
    public sealed class SplashScreenController : MonoBehaviour
    {
        [Header("Scene Flow")]
        [SerializeField] private string nextSceneName = "LoginScene";
        [Tooltip("Opened instead when the child already gave a name.")]
        [SerializeField] private string knownChildSceneName = "MainMenu";
        [SerializeField, Min(0.1f)] private float loadingDuration = 3f;

        [Header("Animated Elements")]
        [SerializeField] private CanvasGroup logoGroup;
        [SerializeField] private LoadingBarController loadingBar;
        [SerializeField] private TMP_Text loadingText;

        [Header("Timing")]
        [SerializeField, Min(0f)] private float logoFadeDuration = 0.65f;
        [SerializeField, Min(0.05f)] private float loadingTextStepDuration = 0.35f;

        private const float ChildScale = 0.8f;

        private readonly List<RectTransform> balloons = new List<RectTransform>();
        private readonly List<RectTransform> clouds = new List<RectTransform>();
        private RectTransform child;
        private Coroutine loadingTextRoutine;

        private void Awake()
        {
            // Phones default to 30 frames per second, which makes the traffic look jerky.
            Application.targetFrameRate = 60;
            SetCanvasGroupAlpha(logoGroup, 0f);
            loadingBar?.SetProgress(0f);

            if (loadingText != null)
            {
                loadingText.text = "LOADING.";
            }
        }

        private void Start()
        {
            BuildScenery();
            StartCoroutine(PlaySplashSequence());
        }

        // Clouds and balloons drift by, and a child walks along the loading bar to school.
        private void BuildScenery()
        {
            for (int i = 0; i < 4; i++)
            {
                RectTransform cloud = StageKit.NewImage(transform, "Cloud", Resources.Load<Sprite>("LevelPictures/Cloud"), new Color(1f, 1f, 1f, 0.75f), new Vector2(-900f + i * 620f, i % 2 == 0 ? 440f : 330f), new Vector2(330f, 154f)).rectTransform;
                cloud.SetSiblingIndex(1);
                clouds.Add(cloud);
            }
            Color[] colors = { new Color(0.95f, 0.26f, 0.26f), new Color(1f, 0.78f, 0.1f), new Color(0.2f, 0.68f, 0.3f), new Color(0.2f, 0.52f, 0.95f), new Color(0.95f, 0.45f, 0.7f), new Color(0.6f, 0.36f, 0.9f) };
            for (int i = 0; i < colors.Length; i++)
            {
                // Up both sides, away from the title.
                float side = i % 2 == 0 ? -1f : 1f;
                RectTransform balloon = StageKit.NewImage(transform, "Balloon", Resources.Load<Sprite>("UI/Balloon"), colors[i], new Vector2(side * (500f + 60f * (i / 2)), -700f - i * 170f), new Vector2(96f, 192f)).rectTransform;
                balloon.SetSiblingIndex(5);
                balloons.Add(balloon);
            }

            RectTransform bar = (RectTransform)loadingBar.transform;
            RectTransform school = StageKit.NewImage(bar, "School", Resources.Load<Sprite>("Maze/School"), Color.white, new Vector2(bar.rect.width * 0.5f + 40f, 74f), new Vector2(170f, 170f)).rectTransform;
            school.SetAsFirstSibling();
            child = new GameObject("Child", typeof(RectTransform)).GetComponent<RectTransform>();
            child.SetParent(bar, false);
            child.sizeDelta = new Vector2(205f, 285f);
            // The art faces left.
            child.localScale = new Vector3(-ChildScale, ChildScale, 1f);
            MoveChild();
            CharacterRig.Create(child, PlayerPrefs.GetString("RoadSafety_SelectedCharacter") == "Girl" ? "Girl" : "Boy", CharacterRig.View.Side);
        }

        private void MoveChild()
        {
            RectTransform bar = (RectTransform)loadingBar.transform;
            // The feet are 88 units below the middle of the artwork, on the top edge of the bar.
            child.anchoredPosition = new Vector2(bar.rect.width * (loadingBar.Progress * 0.88f - 0.48f), bar.rect.height * 0.5f + 84f * ChildScale);
        }

        private void Update()
        {
            MoveChild();
            for (int i = 0; i < clouds.Count; i++)
            {
                clouds[i].anchoredPosition += new Vector2((18f + 6f * i) * Time.deltaTime, 0f);
            }
            for (int i = 0; i < balloons.Count; i++)
            {
                balloons[i].anchoredPosition += new Vector2(Mathf.Sin(Time.time * 1.3f + i) * 14f, 230f + 25f * (i % 3)) * Time.deltaTime;
                balloons[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 1.6f + i * 2f) * 6f);
            }
        }

        private IEnumerator PlaySplashSequence()
        {
            loadingTextRoutine = StartCoroutine(AnimateLoadingText());

            yield return PlayLogo();
            StartCoroutine(StageKit.Pop(logoGroup.transform));
            yield return FadeCanvasGroup(logoGroup, 0f, 1f, logoFadeDuration);
            yield return FillLoadingBar();

            if (loadingTextRoutine != null)
            {
                StopCoroutine(loadingTextRoutine);
            }

            if (loadingText != null)
            {
                loadingText.text = "LOADING...";
            }

            bool knownChild = PlayerPrefs.GetString("ChildName", string.Empty).Trim().Length > 0;
            SceneManager.LoadScene(knownChild ? knownChildSceneName : nextSceneName);
        }

        // The brand opening on navy: the shield, then the star, then the name word by word.
        private IEnumerator PlayLogo()
        {
            const float popTime = 0.4f;
            Image cover = StageKit.NewImage(transform, "LogoCover", null, new Color(0.031f, 0.118f, 0.275f), Vector2.zero, Vector2.zero);
            cover.rectTransform.anchorMin = Vector2.zero;
            cover.rectTransform.anchorMax = Vector2.one;
            CanvasGroup group = cover.gameObject.AddComponent<CanvasGroup>();

            (string name, Vector2 position, float start)[] parts =
            {
                ("Shield", new Vector2(-321.5f, 0f), 0.15f),
                ("Star", new Vector2(-321f, 92.5f), 0.6f),
                ("Road", Vector2.zero, 1f),
                ("Safety", Vector2.zero, 1.15f),
                ("Heroes", Vector2.zero, 1.3f)
            };
            float[] wordHeights = { 184.5f, -15.5f, -181f };
            RectTransform[] images = new RectTransform[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                Sprite art = Resources.Load<Sprite>("Brand/" + parts[i].name);
                // The words start at the same left edge.
                Vector2 position = i < 2 ? parts[i].position : new Vector2(-6f + art.rect.width * 0.5f, wordHeights[i - 2]);
                images[i] = StageKit.NewImage(cover.transform, parts[i].name, art, Color.white, position, art.rect.size).rectTransform;
                images[i].localScale = Vector3.zero;
            }

            // The first frame after a scene load can be long.
            yield return null;
            bool starSound = false;
            for (float time = 0f; time < 2.3f; time += Mathf.Min(Time.deltaTime, 0.05f))
            {
                for (int i = 0; i < images.Length; i++)
                {
                    float u = Mathf.Clamp01((time - parts[i].start) / popTime) - 1f;
                    images[i].localScale = Vector3.one * (1f + 2.7f * u * u * u + 1.7f * u * u);
                    if (i == 1)
                    {
                        images[i].localRotation = Quaternion.Euler(0f, 0f, 144f * u * u);
                    }
                }
                if (!starSound && time >= parts[1].start)
                {
                    starSound = true;
                    UI.GameAudio.Play("Star");
                }
                yield return null;
            }

            yield return FadeCanvasGroup(group, 1f, 0f, 0.35f);
            Destroy(cover.gameObject);
        }

        private IEnumerator FillLoadingBar()
        {
            var elapsed = 0f;

            while (elapsed < loadingDuration)
            {
                elapsed += Time.deltaTime;
                loadingBar?.SetProgress(elapsed / loadingDuration);
                yield return null;
            }

            loadingBar?.SetProgress(1f);
        }

        private IEnumerator AnimateLoadingText()
        {
            var dotCount = 1;

            while (true)
            {
                if (loadingText != null)
                {
                    loadingText.text = $"LOADING{new string('.', dotCount)}";
                }

                dotCount = dotCount % 3 + 1;
                yield return new WaitForSeconds(loadingTextStepDuration);
            }
        }

        private static IEnumerator FadeCanvasGroup(CanvasGroup group, float from, float to, float duration)
        {
            if (group == null)
            {
                yield break;
            }

            if (duration <= 0f)
            {
                group.alpha = to;
                yield break;
            }

            var elapsed = 0f;
            group.alpha = from;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                group.alpha = Mathf.Lerp(from, to, elapsed / duration);
                yield return null;
            }

            group.alpha = to;
        }

        private static void SetCanvasGroupAlpha(CanvasGroup group, float alpha)
        {
            if (group != null)
            {
                group.alpha = alpha;
            }
        }
    }
}
