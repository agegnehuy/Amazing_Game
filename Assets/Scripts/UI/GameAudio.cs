using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RoadSafetyLearningGame.UI
{
    /// <summary>
    /// Music and sound effects for the whole game. It lives through every scene, picks the music for each one,
    /// and gives every button a tap sound. The clips are in Resources/Audio.
    /// </summary>
    public sealed class GameAudio : MonoBehaviour
    {
        public const string SoundEnabledKey = "SoundEnabled";
        private const float MusicVolume = 0.55f;
        private const float FadeTime = 0.8f;

        private static GameAudio instance;
        private readonly AudioSource[] music = new AudioSource[2];
        private AudioSource effects;
        private AudioSource steps;
        private int playing;
        private float quietUntil;
        private int lastStep;

        public static string CurrentMusic => instance != null && instance.music[instance.playing].clip != null ? instance.music[instance.playing].clip.name : null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            ApplySetting();
            GameObject host = new GameObject(nameof(GameAudio), typeof(AudioListener));
            DontDestroyOnLoad(host);
            instance = host.AddComponent<GameAudio>();
        }

        /// <summary>Turns all sound on or off, as chosen with the speaker button.</summary>
        public static void ApplySetting()
        {
            AudioListener.volume = PlayerPrefs.GetInt(SoundEnabledKey, 1) == 1 ? 1f : 0f;
        }

        private void Awake()
        {
            for (int i = 0; i < 2; i++)
            {
                music[i] = NewSource();
                music[i].loop = true;
                music[i].volume = 0f;
            }
            effects = NewSource();
            steps = NewSource();
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private AudioSource NewSource()
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            return source;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            // This object has the one listener, because some scenes have none of their own.
            foreach (AudioListener listener in FindObjectsByType<AudioListener>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                listener.enabled = listener.gameObject == gameObject;
            }
            foreach (Button button in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                AddTap(button);
            }

            PlayMusic(scene.name switch
            {
                "Level3_SafeRoadChallenge" => "MusicNight",
                "StageGames" => Stages.StageList.Current == 9 ? "MusicNight" : "MusicPlay",
                "Level1_TrafficLight" or "Level2_TrafficSigns" => "MusicPlay",
                _ => "MusicMenu"
            });
        }

        public static void AddTap(Button button) => button.onClick.AddListener(() => Play("Tap"));

        private void PlayMusic(string clip)
        {
            if (CurrentMusic == clip)
            {
                return;
            }

            playing = 1 - playing;
            music[playing].clip = Resources.Load<AudioClip>("Audio/" + clip);
            music[playing].Play();
        }

        private void Update()
        {
            for (int i = 0; i < 2; i++)
            {
                // The music steps back while a win or an accident plays.
                float goal = i != playing ? 0f : Time.unscaledTime < quietUntil ? MusicVolume * 0.3f : MusicVolume;
                music[i].volume = Mathf.MoveTowards(music[i].volume, goal, MusicVolume / FadeTime * Time.unscaledDeltaTime);
                if (i != playing && music[i].volume <= 0f && music[i].isPlaying)
                {
                    music[i].Stop();
                }
            }
        }

        public static void Play(string clip)
        {
            if (instance == null)
            {
                return;
            }

            if (clip is "Win" or "Accident")
            {
                instance.quietUntil = Time.unscaledTime + 2f;
            }
            instance.effects.PlayOneShot(Resources.Load<AudioClip>("Audio/" + clip));
        }

        /// <summary>One footstep; never the same one twice in a row.</summary>
        public static void Step()
        {
            if (instance == null)
            {
                return;
            }

            instance.lastStep = (instance.lastStep + Random.Range(1, 3)) % 3;
            instance.steps.pitch = Random.Range(0.92f, 1.08f);
            instance.steps.PlayOneShot(Resources.Load<AudioClip>("Audio/Step" + (instance.lastStep + 1)), 0.7f);
        }
    }
}
