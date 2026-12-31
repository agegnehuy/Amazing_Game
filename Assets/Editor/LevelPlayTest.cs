using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using RoadSafetyLearningGame.Level1;
using RoadSafetyLearningGame.Signs;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

/// <summary>Plays all three levels automatically and checks their rules. Menu: Road Safety/Play-test Levels.</summary>
public static class LevelPlayTest
{
    private const string PendingKey = "LevelPlayTest";
    private static readonly List<string> Failures = new List<string>();
    private static IEnumerator routine;
    private static TrafficLightLevelController level;

    [MenuItem("Road Safety/Play-test Levels")]
    public static void Run()
    {
        SessionState.SetBool(PendingKey, true);
        EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    private static void Hook()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(PendingKey, false)) return;
            SessionState.SetBool(PendingKey, false);
            Failures.Clear();
            routine = PlayAll();
            EditorApplication.update += Tick;
        };
    }

    private static void Tick()
    {
        bool running;
        try
        {
            running = EditorApplication.isPlaying && routine.MoveNext();
        }
        catch (System.Exception exception)
        {
            Failures.Add(exception.ToString());
            running = false;
        }

        if (running) return;
        EditorApplication.update -= Tick;
        Time.captureDeltaTime = 0f;
        foreach (string failure in Failures) Debug.LogError("PLAYTEST FAIL " + failure);
        Debug.Log(Failures.Count == 0 ? "PLAYTEST PASSED" : "PLAYTEST FAILED");
        if (Application.isBatchMode) EditorApplication.Exit(Failures.Count == 0 ? 0 : 1);
        else EditorApplication.ExitPlaymode();
    }

    private static IEnumerator PlayAll()
    {
        // The test must not unlock levels or change the child's saved choices.
        var complete = new int[4];
        for (int i = 1; i <= 3; i++) complete[i] = PlayerPrefs.GetInt($"RoadSafety_Level{i}Complete", 0);
        string character = PlayerPrefs.GetString("RoadSafety_SelectedCharacter", "");
        Time.captureDeltaTime = 1f / 30f;

        // Near lane is red in phases 3, 4, 5 and 0. Tapping at any of them must be safe.
        foreach (int phase in new[] { 3, 4, 5, 0 })
            for (IEnumerator run = SafeCrossing($"red, phase {phase}", phase, 1f); run.MoveNext();) yield return null;
        for (IEnumerator run = SafeCrossing("just before red ends", 0, 4.8f); run.MoveNext();) yield return null;

        for (IEnumerator load = Load(1); load.MoveNext();) yield return null;
        for (float end = Time.time + 1f; Time.time < end;) yield return null;
        Tap("TryCross");
        for (float end = Time.time + 3f; Time.time < end;) yield return null;
        Check(level.GameEnded, "crossing on green must end in an accident");

        for (IEnumerator watch = WatchTraffic(60f); watch.MoveNext();) yield return null;

        for (IEnumerator pad = PlayWithController(); pad.MoveNext();) yield return null;
        for (IEnumerator signs = PlaySignPuzzle(); signs.MoveNext();) yield return null;
        for (IEnumerator challenge = PlayChallenge(); challenge.MoveNext();) yield return null;

        for (int i = 1; i <= 3; i++) PlayerPrefs.SetInt($"RoadSafety_Level{i}Complete", complete[i]);
        PlayerPrefs.SetString("RoadSafety_SelectedCharacter", character);
        PlayerPrefs.Save();
    }

    private static IEnumerator PlayWithController()
    {
        InputSettings settings = InputSystem.settings;
        InputSettings.BackgroundBehavior background = settings.backgroundBehavior;
        InputSettings.EditorInputBehaviorInPlayMode editorInput = settings.editorInputBehaviorInPlayMode;
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        Gamepad pad = InputSystem.AddDevice<Gamepad>();

        // A new player: only stage 1 is open.
        PlayerPrefs.SetInt("RoadSafety_Level1Complete", 0);
        PlayerPrefs.SetInt("RoadSafety_Level2Complete", 0);
        SceneManager.LoadScene("LevelSelect");
        for (float end = Time.time + 1f; Time.time < end;) yield return null;
        for (IEnumerator press = Press(pad, GamepadButton.DpadDown); press.MoveNext();) yield return null;
        for (IEnumerator press = Press(pad, GamepadButton.South); press.MoveNext();) yield return null;
        for (float end = Time.time + 3f; Time.time < end;) yield return null;
        level = Object.FindAnyObjectByType<TrafficLightLevelController>();
        Check(level != null, "controller: A on the map did not open stage 1");
        if (level != null)
        {
            for (IEnumerator press = Press(pad, GamepadButton.DpadRight); press.MoveNext();) yield return null;
            for (IEnumerator press = Press(pad, GamepadButton.DpadRight); press.MoveNext();) yield return null;
            for (IEnumerator press = Press(pad, GamepadButton.South); press.MoveNext();) yield return null;
            Check(level.GameplayStarted && PlayerPrefs.GetString("RoadSafety_SelectedCharacter") == "Girl", "controller: could not choose the girl");
            for (int lane = 0; lane < 2; lane++)
            {
                for (float end = Time.time + 40f; Time.time < end && (lane == 0 ? level.NearLight : level.FarLight) != TrafficLightLevelController.LightColor.Red;) yield return null;
                Set("acceptInputAfter", 0f);
                if (lane == 1) Set("centerInputArmed", true);
                for (IEnumerator press = Press(pad, GamepadButton.South); press.MoveNext();) yield return null;
                for (float end = Time.time + 3f; Time.time < end;) yield return null;
            }
            Check(level.GameEnded, "controller: A did not cross the road");
            for (float end = Time.time + 3f; Time.time < end;) yield return null;
            // Right from PLAY AGAIN is NEXT STAGE.
            for (IEnumerator press = Press(pad, GamepadButton.DpadRight); press.MoveNext();) yield return null;
            for (IEnumerator press = Press(pad, GamepadButton.DpadRight); press.MoveNext();) yield return null;
            for (IEnumerator press = Press(pad, GamepadButton.South); press.MoveNext();) yield return null;
            for (float end = Time.time + 3f; Time.time < end;) yield return null;
            Check(SceneManager.GetActiveScene().name == "Level2_TrafficSigns", "controller: NEXT STAGE did not open stage 2");
            for (IEnumerator press = Press(pad, GamepadButton.East); press.MoveNext();) yield return null;
            for (float end = Time.time + 1f; Time.time < end;) yield return null;
            Check(SceneManager.GetActiveScene().name == "LevelSelect", "controller: B did not go back");
            // Stage 1 is done, so the child walks to stage 2 and the controller starts there. Left then goes to stage 1.
            for (IEnumerator press = Press(pad, GamepadButton.DpadDown); press.MoveNext();) yield return null;
            for (IEnumerator press = Press(pad, GamepadButton.DpadLeft); press.MoveNext();) yield return null;
            for (IEnumerator press = Press(pad, GamepadButton.DpadRight); press.MoveNext();) yield return null;
            for (IEnumerator press = Press(pad, GamepadButton.South); press.MoveNext();) yield return null;
            for (float end = Time.time + 5f; Time.time < end;) yield return null;
            Check(SceneManager.GetActiveScene().name == "Level2_TrafficSigns", "controller: could not open stage 2 on the map");
        }

        InputSystem.RemoveDevice(pad);
        settings.backgroundBehavior = background;
        settings.editorInputBehaviorInPlayMode = editorInput;
    }

    private static IEnumerator Press(Gamepad pad, GamepadButton button)
    {
        InputSystem.QueueStateEvent(pad, new GamepadState(button));
        for (int frame = Time.frameCount; Time.frameCount < frame + 3;) yield return null;
        InputSystem.QueueStateEvent(pad, new GamepadState());
        for (int frame = Time.frameCount; Time.frameCount < frame + 3;) yield return null;
    }

    private static IEnumerator PlaySignPuzzle()
    {
        PlayerPrefs.SetInt("RoadSafety_Level2Complete", 0);
        SignQuestionView previous = Object.FindAnyObjectByType<SignQuestionView>();
        SceneManager.LoadScene("Level2_TrafficSigns");
        SignQuestionView view;
        while ((view = Object.FindAnyObjectByType<SignQuestionView>()) == null || view == previous) yield return null;
        for (int i = 0; i < SignQuestionView.Signs.Length; i++)
        {
            view.Answer((view.CorrectAnswer + 1) % 3);
            Check(PlayerPrefs.GetInt("RoadSafety_Level2Complete", 0) == 0, "Level 2 finished on a wrong answer");
            view.Answer(view.CorrectAnswer);
            for (float end = Time.time + 2f; Time.time < end;) yield return null;
        }
        Check(PlayerPrefs.GetInt("RoadSafety_Level2Complete", 0) == 1, "Level 2 did not finish after every sign");
    }

    private static IEnumerator PlayChallenge()
    {
        PlayerPrefs.SetInt("RoadSafety_Level3Complete", 0);
        for (int round = 1; round <= 3; round++)
        {
            Check(PlayerPrefs.GetInt("RoadSafety_Level3Complete", 0) == 0, "Level 3 finished too early");
            TrafficLightLevelController previous = level;
            if (round == 1) SceneManager.LoadScene("Level3_SafeRoadChallenge");
            else level.Retry();
            while ((level = Object.FindAnyObjectByType<TrafficLightLevelController>()) == null || level == previous) yield return null;
            for (int frame = Time.frameCount; Time.frameCount < frame + 2;) yield return null;
            level.SelectBoy();
            SignQuestionView view = Object.FindAnyObjectByType<SignQuestionView>();
            Check(view != null && !level.GameplayStarted, "Level 3 must ask about a sign first");
            view.Answer(view.CorrectAnswer);
            for (float end = Time.time + 2f; Time.time < end;) yield return null;
            Check(level.GameplayStarted, "Level 3 did not start after the sign");
            for (float end = Time.time + 40f; Time.time < end && level.NearLight != TrafficLightLevelController.LightColor.Red;) yield return null;
            Tap("TryCross");
            for (float end = Time.time + 3f; Time.time < end;) yield return null;
            for (float end = Time.time + 40f; Time.time < end && level.FarLight != TrafficLightLevelController.LightColor.Red;) yield return null;
            Tap("TryCrossSecondLane");
            for (float end = Time.time + 3f; Time.time < end;) yield return null;
            Check(level.GameEnded, $"Level 3 round {round} did not finish");
        }
        Check(PlayerPrefs.GetInt("RoadSafety_Level3Complete", 0) == 1, "Level 3 did not finish after three rounds");
    }

    private static IEnumerator Load(int phase)
    {
        // Editor ticks can outnumber game frames, so wait for the new level rather than a number of ticks.
        TrafficLightLevelController previous = level;
        Application.targetFrameRate = -1;
        SceneManager.LoadScene("Level1_TrafficLight");
        while ((level = Object.FindAnyObjectByType<TrafficLightLevelController>()) == null || level == previous) yield return null;
        for (int frame = Time.frameCount; Time.frameCount < frame + 2;) yield return null;
        Set("currentSignalPhase", phase);
        Set("startingPhaseRemaining", phase % 3 == 0 ? 5f : phase % 3 == 1 ? 6f : 3f);
        level.SelectBoy();
    }

    private static IEnumerator SafeCrossing(string label, int phase, float tapAt)
    {
        for (IEnumerator load = Load(phase); load.MoveNext();) yield return null;
        for (float end = Time.time + tapAt; Time.time < end;) yield return null;
        Tap("TryCross");
        for (float end = Time.time + 3f; Time.time < end;) yield return null;
        Check(!level.GameEnded, $"{label}: safe first crossing was punished");
        if (level.GameEnded) yield break;

        bool triedEarly = false;
        for (float end = Time.time + 30f; Time.time < end && level.FarLight != TrafficLightLevelController.LightColor.Red;)
        {
            if (!triedEarly) Tap("TryCrossSecondLane");
            triedEarly = true;
            Check(!level.Crossing, $"{label}: left the island while the far light was not red");
            yield return null;
        }
        Tap("TryCrossSecondLane");
        for (float end = Time.time + 3f; Time.time < end;) yield return null;
        Check(level.GameEnded && PlayerPrefs.GetInt("RoadSafety_Level1Complete", 0) == 1, $"{label}: did not finish");
        PlayerPrefs.SetInt("RoadSafety_Level1Complete", 0);
    }

    private static IEnumerator WatchTraffic(float seconds)
    {
        for (IEnumerator load = Load(0); load.MoveNext();) yield return null;
        Level1TrafficVehicle[] cars = Object.FindObjectsByType<Level1TrafficVehicle>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var lastX = new Dictionary<Level1TrafficVehicle, float>();
        int jumps = 0, onZebraAtRed = 0, overlaps = 0, finished = 0;
        float lastTime = Time.time;
        for (float end = Time.time + seconds; Time.time < end;)
        {
            yield return null;
            float allowed = 260f * (Time.time - lastTime) + 1f;
            lastTime = Time.time;
            foreach (Level1TrafficVehicle car in cars)
            {
                if (!car.gameObject.activeSelf)
                {
                    if (lastX.Remove(car)) finished++;
                    continue;
                }
                RectTransform rect = (RectTransform)car.transform;
                float x = rect.anchoredPosition.x;
                if (lastX.TryGetValue(car, out float before) && Mathf.Abs(x - before) > allowed)
                {
                    Debug.Log($"PLAYTEST {car.name} moved from {before:F0} to {x:F0} in one frame");
                    // A car that has just left may re-enter from the other end in the same frame; both ends are off-screen.
                    if (Mathf.Abs(before) > 1380f && Mathf.Abs(x) > 1380f && before * x < 0f) finished++;
                    else jumps++;
                }
                lastX[car] = x;

                bool near = rect.parent.name == "LowerRightMovingLane";
                bool red = (near ? level.NearLight : level.FarLight) == TrafficLightLevelController.LightColor.Red;
                if (red && Mathf.Abs(x) < 125f + rect.rect.width * 0.5f) onZebraAtRed++;
                foreach (Level1TrafficVehicle other in cars)
                {
                    if (other == car || !other.gameObject.activeSelf || other.transform.parent != rect.parent) continue;
                    RectTransform otherRect = (RectTransform)other.transform;
                    if (Mathf.Abs(otherRect.anchoredPosition.x - x) < (rect.rect.width + otherRect.rect.width) * 0.5f) overlaps++;
                }
            }
        }
        Debug.Log($"PLAYTEST traffic: {finished} cars passed, {jumps} jumps, {onZebraAtRed} on zebra at red, {overlaps} overlaps");
        Check(finished >= 10, $"only {finished} cars passed in {seconds} s");
        Check(jumps == 0, $"cars teleported {jumps} times");
        Check(onZebraAtRed == 0, "a car was on the zebra while its light was red");
        Check(overlaps == 0, "cars drove through each other");
    }

    private static void Tap(string method)
    {
        // Taps are gated by real time, but the test runs faster than real time.
        Set("acceptInputAfter", 0f);
        if (method == "TryCrossSecondLane") Set("centerInputArmed", true);
        typeof(TrafficLightLevelController).GetMethod(method, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Invoke(level, null);
    }

    private static void Set(string field, object value)
    {
        typeof(TrafficLightLevelController).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(level, value);
    }

    private static void Check(bool ok, string message)
    {
        if (!ok && !Failures.Contains(message)) Failures.Add(message);
    }
}
