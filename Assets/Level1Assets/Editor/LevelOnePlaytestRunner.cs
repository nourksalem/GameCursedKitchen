using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CursedKitchen.EditorTools
{
    /// <summary>
    /// Tools > Cursed Kitchen > Run automated Level One playtest: opens LevelOne, enters Play Mode and adds the
    /// LevelOneAutoTester, which writes Logs/PlaytestResults.txt and screenshots next to the Unity project.
    /// </summary>
    [InitializeOnLoad]
    public static class LevelOnePlaytestRunner
    {
        const string ActiveKey = "CK_PLAYTEST_ACTIVE";
        const string QuitKey = "CK_PLAYTEST_QUIT";
        const double TimeoutSeconds = 600;
        static double startedAt;

        public static string LogsFolder { get { return Path.GetFullPath(Path.Combine(Application.dataPath, "../../Logs")); } }

        static LevelOnePlaytestRunner()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            EditorApplication.update += Watchdog;
        }

        [MenuItem("Tools/Cursed Kitchen/Run automated Level One playtest", false, 20)]
        public static void RunFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Begin(false);
        }

        public static void Begin(bool quitWhenDone)
        {
            EditorSceneManager.OpenScene(LevelOneSceneBuilder.LevelScenePath);
            SessionState.SetBool(ActiveKey, true);
            SessionState.SetBool(QuitKey, quitWhenDone);
            EditorApplication.isPlaying = true;
        }

        static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(ActiveKey, false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                Directory.CreateDirectory(Path.Combine(LogsFolder, "PlaytestScreenshots"));
                LevelOneAutoTester.resultFile = Path.Combine(LogsFolder, "PlaytestResults.txt");
                LevelOneAutoTester.screenshotFolder = Path.Combine(LogsFolder, "PlaytestScreenshots");
                startedAt = EditorApplication.timeSinceStartup;
                new GameObject("LevelOneAutoTester").AddComponent<LevelOneAutoTester>();
            }
            else if (state == PlayModeStateChange.EnteredEditMode)
            {
                SessionState.SetBool(ActiveKey, false);
                bool ok = LevelOneAutoTester.done && LevelOneAutoTester.failures == 0;
                Debug.Log("CURSED_KITCHEN_PLAYTEST_" + (ok ? "OK" : "FAILED") + ": see " + Path.Combine(LogsFolder, "PlaytestResults.txt"));
                if (SessionState.GetBool(QuitKey, false)) EditorApplication.Exit(ok ? 0 : 1);
            }
        }

        static void Watchdog()
        {
            if (!SessionState.GetBool(ActiveKey, false) || !EditorApplication.isPlaying || startedAt <= 0) return;
            if (EditorApplication.timeSinceStartup - startedAt > TimeoutSeconds)
            {
                Debug.LogError("PLAYTEST timed out");
                startedAt = 0;
                EditorApplication.isPlaying = false;
            }
        }
    }

    /// <summary>Entry points for Unity's -executeMethod command-line option.</summary>
    public static class CommandLine
    {
        /// <summary>Generates pack assets (if needed), both scenes, HUD and Build Settings, then quits.</summary>
        public static void Build()
        {
            try
            {
                LevelOneSceneBuilder.BuildAll();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        /// <summary>Build, then run the automated Play Mode test and quit with its result as the exit code.</summary>
        public static void BuildAndPlaytest()
        {
            try
            {
                LevelOneSceneBuilder.BuildAll();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
                return;
            }
            EditorApplication.delayCall += () => LevelOnePlaytestRunner.Begin(true);
        }

        /// <summary>Runs the automated Play Mode test on the existing scenes and quits.</summary>
        public static void Playtest()
        {
            EditorApplication.delayCall += () => LevelOnePlaytestRunner.Begin(true);
        }
    }
}
