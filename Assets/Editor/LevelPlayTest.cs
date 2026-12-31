using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using RoadSafetyLearningGame.Level1;
using RoadSafetyLearningGame.Signs;
using RoadSafetyLearningGame.Splash;
using RoadSafetyLearningGame.Stages;
using RoadSafetyLearningGame.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

/// <summary>Plays every stage automatically and checks their rules. Menu: Road Safety/Play-test Levels.</summary>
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
            Application.logMessageReceived += CatchException;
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
        Application.logMessageReceived -= CatchException;
        Time.captureDeltaTime = 0f;
        foreach (string failure in Failures) Debug.LogError("PLAYTEST FAIL " + failure);
        Debug.Log(Failures.Count == 0 ? "PLAYTEST PASSED" : "PLAYTEST FAILED");
        if (Application.isBatchMode) EditorApplication.Exit(Failures.Count == 0 ? 0 : 1);
        else EditorApplication.ExitPlaymode();
    }

    private static void CatchException(string message, string stack, LogType type)
    {
        // The editor's own search index can fail in batch mode; that is not the game.
        Check(type != LogType.Exception || stack.Contains("UnityEditor.Search"), $"exception: {message}\n{stack}");
    }

    private static IEnumerator PlayAll()
    {
        // The test must not unlock levels or change the child's saved choices.
        int count = StageList.Count;
        var complete = new int[count + 1];
        var points = new int[count + 1];
        for (int i = 1; i <= count; i++)
        {
            complete[i] = PlayerPrefs.GetInt($"RoadSafety_Level{i}Complete", 0);
            points[i] = StageList.BestPoints(i);
            PlayerPrefs.SetInt($"RoadSafety_Level{i}Points", 0);
        }
        string childName = PlayerPrefs.GetString("ChildName", "");
        string character = PlayerPrefs.GetString("RoadSafety_SelectedCharacter", "");
        Time.captureDeltaTime = 1f / 30f;

        // The virtual controller must work while the editor window is in the background.
        InputSettings settings = InputSystem.settings;
        InputSettings.BackgroundBehavior background = settings.backgroundBehavior;
        InputSettings.EditorInputBehaviorInPlayMode editorInput = settings.editorInputBehaviorInPlayMode;
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;

        // PLAYTEST_PART=new plays stages 4 to 9, last plays 10 to 14, old the first three; leave it out for all.
        string part = System.Environment.GetEnvironmentVariable("PLAYTEST_PART");
        if (part != "old" && part != "last")
        {
            CheckMazes();
            for (IEnumerator run = CheckNameAndScores(); run.MoveNext();) yield return null;
            for (IEnumerator run = CheckMapAndSound(); run.MoveNext();) yield return null;
            for (IEnumerator run = PlayNewStages(4, 9); run.MoveNext();) yield return null;
        }
        if (part != "old" && part != "new")
        {
            for (IEnumerator run = PlayNewStages(10, StageList.Count); run.MoveNext();) yield return null;
        }
        if (part != "new" && part != "last")
        {
            for (IEnumerator run = PlayFirstStages(); run.MoveNext();) yield return null;
        }

        settings.backgroundBehavior = background;
        settings.editorInputBehaviorInPlayMode = editorInput;
        for (int i = 1; i <= count; i++)
        {
            PlayerPrefs.SetInt($"RoadSafety_Level{i}Complete", complete[i]);
            PlayerPrefs.SetInt($"RoadSafety_Level{i}Points", points[i]);
        }
        PlayerPrefs.SetString("RoadSafety_SelectedCharacter", character);
        PlayerPrefs.SetString("ChildName", childName);
        PlayerPrefs.Save();
    }

    private static void CheckMazes()
    {
        for (int seed = 0; seed < 500; seed++)
        {
            var grid = seed % 3 == 2 ? new MazeGrid(21, 13, new[] { 6, 10, 16 }, new System.Random(seed)) : seed % 3 == 0 ? new MazeGrid(13, 9, new[] { 6 }, new System.Random(seed)) : new MazeGrid(17, 11, new[] { 6, 12 }, new System.Random(seed));
            int[,] steps = grid.StepsFrom(new Vector2Int(1, 1));
            for (int x = 1; x < grid.Columns; x += 2)
                for (int y = 1; y < grid.Rows; y += 2)
                    Check(steps[x, y] >= 0, $"maze {seed}: a square cannot be reached");
            for (int i = 0; i < grid.Roads.Length; i++)
            {
                int openings = 0;
                for (int y = 0; y < grid.Rows; y++) if (grid.IsOpen(new Vector2Int(grid.Roads[i], y))) openings++;
                Check(openings == 1, $"maze {seed}: a road needs exactly one zebra crossing");
                Check(grid.TryGetLightSquare(i, out _), $"maze {seed}: no place for the traffic light");
            }
        }
    }

    private static IEnumerator CheckNameAndScores()
    {
        foreach (string name in new[] { "", "Test" })
        {
            PlayerPrefs.SetString("ChildName", name);
            SceneManager.LoadScene("SplashScreen");
            for (float end = Time.time + 7f; Time.time < end;) yield return null;
            Check(SceneManager.GetActiveScene().name == (name == "" ? "LoginScene" : "MainMenu"), $"splash opened the wrong screen for the name '{name}'");
        }

        int before = StageList.TotalPoints;
        Check(StageList.Finish(9, 200) && !StageList.Finish(9, 100) && StageList.BestPoints(9) == 200, "a worse try must not lower the best score");
        Check(StageList.TotalPoints == before + 200, "the total must count the best score once");
        PlayerPrefs.SetInt("RoadSafety_Level9Points", 0);
        PlayerPrefs.SetInt("RoadSafety_Level9Complete", 0);
    }

    private static IEnumerator CheckMapAndSound()
    {
        foreach (string clip in new[] { "MusicMenu", "MusicPlay", "MusicNight", "Tap", "Good", "Bad", "Win", "Flip", "Step1", "Step2", "Step3", "Accident" })
            Check(Resources.Load<AudioClip>("Audio/" + clip) != null, $"the sound {clip} is missing");

        SceneManager.LoadScene("LevelSelect");
        for (float end = Time.time + 2f; Time.time < end;) yield return null;
        Check(GameAudio.CurrentMusic == "MusicMenu", "the map must play the menu music");
        int listeners = 0;
        foreach (AudioListener listener in Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None)) if (listener.enabled) listeners++;
        Check(listeners == 1, $"{listeners} audio listeners instead of one");

        // Pull the map far past both ends: it must still cover the whole screen.
        var scroll = Object.FindAnyObjectByType<UnityEngine.UI.ScrollRect>();
        foreach (float pull in new[] { 99999f, -99999f })
        {
            scroll.content.anchoredPosition = new Vector2(pull, scroll.content.anchoredPosition.y);
            scroll.velocity = new Vector2(pull, 0f);
            for (int frame = Time.frameCount; Time.frameCount < frame + 3;) yield return null;
            float half = scroll.content.rect.width * scroll.content.localScale.x * 0.5f, screen = scroll.viewport.rect.width * 0.5f, x = scroll.content.anchoredPosition.x;
            Check(x - half <= -screen + 1f && x + half >= screen - 1f, "empty space shows at the end of the map");
        }

        SceneManager.LoadScene("Level3_SafeRoadChallenge");
        for (float end = Time.time + 1f; Time.time < end;) yield return null;
        Check(GameAudio.CurrentMusic == "MusicNight", "Stage 3 must play the evening music");
        Check(!Certificate.Earned, "the certificate must wait for every stage");
    }

    private static IEnumerator PlayNewStages(int from, int to)
    {
        Gamepad pad = InputSystem.AddDevice<Gamepad>();
        for (int stage = from; stage <= to; stage++)
        {
            PlayerPrefs.SetInt($"RoadSafety_Level{stage}Complete", 0);
            Check(stage == StageList.Count || !StageList.IsUnlocked(stage + 1), $"stage {stage + 1} was open too early");
            StageGame previous = Object.FindAnyObjectByType<StageGame>();
            StageList.Open(stage);
            StageGame game;
            while ((game = Object.FindAnyObjectByType<StageGame>()) == null || game == previous) yield return null;
            for (float end = Time.time + 2.2f; Time.time < end;) yield return null;

            IEnumerator run = game switch
            {
                MazeGame maze => PlayMaze(maze, stage, pad),
                MemoryGame memory => PlayMemory(memory),
                SafeOrNotGame stories => PlayStories(stories),
                OrderGame steps => PlayOrder(steps),
                RideGame ride => PlayRide(ride, pad),
                HelperGame helper => PlayHelper(helper, pad),
                QuizGame quiz => PlayQuiz(quiz),
                _ => PlayBag(pad)
            };
            while (run.MoveNext()) yield return null;
            Check(StageList.IsComplete(stage), $"stage {stage} did not finish");
            Debug.Log($"PLAYTEST stage {stage}: {StageList.BestPoints(stage)} points");
        }
        for (int stage = 1; stage <= StageList.Count; stage++) PlayerPrefs.SetInt($"RoadSafety_Level{stage}Complete", 1);
        Check(Certificate.Earned, "finishing every stage must earn the certificate");
        InputSystem.RemoveDevice(pad);
    }

    private static IEnumerator PlayMaze(MazeGame maze, int stage, Gamepad pad)
    {
        int waits = 0;
        for (float end = Time.time + 120f; Time.time < end && !StageList.IsComplete(stage);)
        {
            // Walk along the shortest way to the target, like a child who knows the maze.
            int[,] steps = maze.Grid.StepsFrom(maze.Target);
            Vector2Int best = Vector2Int.zero;
            foreach (Vector2Int side in MazeGrid.Sides)
            {
                Vector2Int square = maze.Cell + side;
                if (maze.Grid.IsOpen(square) && steps[square.x, square.y] < steps[maze.Cell.x, maze.Cell.y]) best = side;
            }
            int road = (maze.Cell + best).x;
            bool blocked = maze.Grid.RoadAt(road) >= 0 && maze.Grid.RoadAt(maze.Cell.x) < 0 && !maze.CarsStopped(road);
            // The first time, push against the light to see that it holds the child back.
            if (blocked) waits++;
            Hold(pad, blocked && waits > 5 ? Vector2Int.zero : best);
            Vector2Int before = maze.Cell;
            yield return null;
            Check(!blocked || maze.Cell == before || maze.Grid.RoadAt(maze.Cell.x) < 0, $"stage {stage}: the child crossed while the cars were driving");
        }
    }

    private static IEnumerator PlayMemory(MemoryGame memory)
    {
        for (int a = 0; a < memory.Signs.Length; a++)
        {
            int b = System.Array.LastIndexOf(memory.Signs, memory.Signs[a]);
            if (b <= a) continue;
            memory.Turn(a);
            memory.Turn(a);
            memory.Turn(b);
            for (float end = Time.time + 2.4f; Time.time < end;) yield return null;
        }
        Check(StageList.BestPoints(5) == 300, "stage 5: a perfect game must earn 300 points");
    }

    private static IEnumerator PlayStories(SafeOrNotGame stories)
    {
        for (int i = 0; i < 10; i++)
        {
            // One wrong answer: 270 points.
            stories.Answer(i == 0 ? !stories.CurrentIsSafe : stories.CurrentIsSafe);
            for (float end = Time.time + 2.7f; Time.time < end;) yield return null;
        }
        Check(StageList.BestPoints(7) == 270, "stage 7: nine right answers must earn 270 points");
    }

    private static IEnumerator PlayOrder(OrderGame steps)
    {
        for (int i = 0; i < 12; i++)
        {
            // One wrong tap: 295 points.
            if (i == 0) steps.Tap((steps.CorrectCard + 1) % 4);
            steps.Tap(steps.CorrectCard);
            for (float end = Time.time + (i % 4 == 3 ? 2.3f : 0.3f); Time.time < end;) yield return null;
        }
        Check(StageList.BestPoints(10) == 295, "stage 10: one wrong tap must leave 295 points");
    }

    private static IEnumerator PlayRide(RideGame ride, Gamepad pad)
    {
        for (float end = Time.time + 80f; Time.time < end && !StageList.IsComplete(11);)
        {
            int turn = ride.BestLane.CompareTo(ride.Lane);
            Hold(pad, new Vector2Int(0, -turn));
            for (int frame = Time.frameCount; Time.frameCount < frame + 3;) yield return null;
            Hold(pad, Vector2Int.zero);
            for (int frame = Time.frameCount; Time.frameCount < frame + 3;) yield return null;
        }
        Check(StageList.BestPoints(11) >= 200, "stage 11: a good rider must earn at least 200 points");
    }

    private static IEnumerator PlayHelper(HelperGame helper, Gamepad pad)
    {
        // Wait for a few children, stop the cars, and let them go when the zebra is empty. The last child may come alone.
        float alone = 0f;
        for (float end = Time.time + 110f; Time.time < end && !StageList.IsComplete(12);)
        {
            bool press = helper.CarsStopped ? helper.Waiting == 0 && helper.ZebraEmpty : helper.Waiting >= 2 || alone > 5f;
            alone = helper.Waiting == 1 && !helper.CarsStopped ? alone + Time.deltaTime : 0f;
            if (press)
            {
                for (IEnumerator tap = Press(pad, GamepadButton.South); tap.MoveNext();) yield return null;
                for (float wait = Time.time + 1.5f; Time.time < wait;) yield return null;
            }
            yield return null;
        }
        Check(StageList.BestPoints(12) >= 250, $"stage 12: a careful helper must earn at least 250 points (waiting {(helper == null ? -1 : helper.Waiting)}, stopped {helper != null && helper.CarsStopped})");
    }

    private static IEnumerator PlayQuiz(QuizGame quiz)
    {
        for (int i = 0; i < 10; i++)
        {
            if (i == 0) quiz.Answer((quiz.CorrectAnswer + 1) % 3);
            quiz.Answer(quiz.CorrectAnswer);
            for (float end = Time.time + 1.8f; Time.time < end;) yield return null;
        }
        Check(StageList.BestPoints(14) == 290, "stage 14: one wrong answer must leave 290 points");
    }

    private static IEnumerator PlayBag(Gamepad pad)
    {
        for (float end = Time.time + 60f; Time.time < end && !StageList.IsComplete(8);)
        {
            // Walk under the lowest thing that belongs in the bag.
            RectTransform child = null, item = null;
            foreach (UnityEngine.UI.Image image in Object.FindObjectsByType<UnityEngine.UI.Image>(FindObjectsSortMode.None))
            {
                if (image.name == "Shadow") child = (RectTransform)image.transform.parent;
                bool good = image.name == "Helmet" || image.name == "Vest" || image.name == "Torch" || image.name == "Bag";
                if (good && (item == null || image.rectTransform.anchoredPosition.y < item.anchoredPosition.y)) item = image.rectTransform;
            }
            float offset = child != null && item != null ? item.anchoredPosition.x - child.anchoredPosition.x : 0f;
            Hold(pad, Mathf.Abs(offset) < 60f ? Vector2Int.zero : new Vector2Int(offset > 0f ? 1 : -1, 0));
            yield return null;
        }
        Hold(pad, Vector2Int.zero);
        Check(StageList.BestPoints(8) >= 200, "stage 8: the good things could not be caught");
    }

    private static void Hold(Gamepad pad, Vector2Int direction)
    {
        InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = direction });
    }

    private static IEnumerator PlayFirstStages()
    {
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

    }

    private static IEnumerator PlayWithController()
    {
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
        Check(StageList.BestPoints(3) == 300, "Level 3: a perfect challenge must earn 300 points");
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
