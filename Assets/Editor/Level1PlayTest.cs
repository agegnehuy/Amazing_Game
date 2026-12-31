using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using RoadSafetyLearningGame.Level1;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Plays Level 1 automatically and checks its rules. Menu: Road Safety/Play-test Level 1.</summary>
public static class Level1PlayTest
{
    private const string PendingKey = "Level1PlayTest";
    private static readonly List<string> Failures = new List<string>();
    private static IEnumerator routine;
    private static TrafficLightLevelController level;

    [MenuItem("Road Safety/Play-test Level 1")]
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
        int complete = PlayerPrefs.GetInt("RoadSafety_Level1Complete", 0);
        string character = PlayerPrefs.GetString("RoadSafety_SelectedCharacter", "");
        Time.captureDeltaTime = 1f / 30f;

        // Near lane is red in phases 3, 4, 5 and 0. Tapping at any of them must be safe.
        foreach (int phase in new[] { 3, 4, 5, 0 })
            for (IEnumerator run = SafeCrossing($"red, phase {phase}", phase, 1f); run.MoveNext();) yield return null;
        for (IEnumerator run = SafeCrossing("just before red ends", 0, 4.8f); run.MoveNext();) yield return null;

        for (IEnumerator load = Load(1); load.MoveNext();) yield return null;
        for (float end = Time.time + 1f; Time.time < end;) yield return null;
        Tap("TryCross");
        for (float end = Time.time + 2f; Time.time < end;) yield return null;
        Check(level.GameEnded, "crossing on green must end in an accident");

        for (IEnumerator watch = WatchTraffic(60f); watch.MoveNext();) yield return null;

        PlayerPrefs.SetInt("RoadSafety_Level1Complete", complete);
        PlayerPrefs.SetString("RoadSafety_SelectedCharacter", character);
        PlayerPrefs.Save();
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
        for (float end = Time.time + 2f; Time.time < end;) yield return null;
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
        for (float end = Time.time + 2f; Time.time < end;) yield return null;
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
                if (lastX.TryGetValue(car, out float before) && Mathf.Abs(x - before) > allowed) jumps++;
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
