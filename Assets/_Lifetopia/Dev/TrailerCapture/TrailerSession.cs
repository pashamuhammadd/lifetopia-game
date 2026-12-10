using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Lifetopia.Audio;
using Lifetopia.SaveSystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lifetopia.Dev.TrailerCapture
{
    /// <summary>
    /// DEVELOPMENT ONLY (Unity Fellowship raw trailer footage). Runs one Play Mode session per shot in the local
    /// village scene, with the Game view at 1920x1080, and lets <see cref="TrailerDriver"/> play and record it.
    /// Never part of a player build (assembly define constraint UNITY_EDITOR).
    ///
    /// Save safety: the Editor's own PlayerPrefs ("lifetopia.save.*", audio settings) are copied to a JSON file
    /// before the first shot, cleared before every shot (each shot starts as a fresh game that never writes:
    /// the driver turns saving off), and put back exactly when the run ends. Browser/Android saves are never
    /// touched. Nothing here saves a scene or an asset.
    /// </summary>
    [InitializeOnLoad]
    public static class TrailerSession
    {
        public const string ScenePath = "Assets/_Lifetopia/Scenes/GameplayPrototype.unity";
        public const int Width = 1920, Height = 1080, Fps = 60;

        private const string QueueKey = "Lifetopia.Trailer.Queue";
        private const string CurrentKey = "Lifetopia.Trailer.Current";
        private const string ExitKey = "Lifetopia.Trailer.ExitWhenDone";
        private const string NextAtKey = "Lifetopia.Trailer.NextAt";
        private const string SavePrefix = "lifetopia.save.";

        private static bool s_pumpScheduled;

        public static string OutputRoot => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "TrailerOutput", "UnityFellowship"));
        public static string FootageDir => Path.Combine(OutputRoot, "RawFootage");
        public static string WorkDir => Path.Combine(OutputRoot, "_work");
        private static string PrefsBackupPath => Path.Combine(WorkDir, "editor-prefs-backup.json");

        /// <summary>Shot currently being played (empty when no capture runs).</summary>
        public static string CurrentShot => SessionState.GetString(CurrentKey, "");

        /// <summary>
        /// When true the Game view grab is flipped before encoding. Set from the survey stills (D3D grabs are
        /// upside down). Override with -trailerFlip=0/1.
        /// </summary>
        public static bool FlipVertical
        {
            get => SessionState.GetBool("Lifetopia.Trailer.Flip", SystemInfo.graphicsUVStartsAtTop);
            set => SessionState.SetBool("Lifetopia.Trailer.Flip", value);
        }

        static TrailerSession()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            if (Queue.Count > 0 && !EditorApplication.isPlayingOrWillChangePlaymode) SchedulePump(2.0);
        }

        // ------------------------------------------------------------------ entry points

        /// <summary>Command line: -executeMethod Lifetopia.Dev.TrailerCapture.TrailerSession.RunFromCommandLine -trailerShots=01,02</summary>
        public static void RunFromCommandLine()
        {
            string shots = "";
            foreach (string arg in Environment.GetCommandLineArgs())
            {
                if (arg.StartsWith("-trailerShots=", StringComparison.Ordinal)) shots = arg.Substring("-trailerShots=".Length);
                if (arg == "-trailerFlip=0") FlipVertical = false;
                if (arg == "-trailerFlip=1") FlipVertical = true;
            }
            SessionState.SetBool(ExitKey, true);
            Begin(string.IsNullOrEmpty(shots) ? TrailerShots.AllIds : shots.Split(','));
        }

        [MenuItem("Lifetopia/Dev/Trailer Capture/Record All Shots")]
        private static void MenuAll() { SessionState.SetBool(ExitKey, false); Begin(TrailerShots.AllIds); }

        [MenuItem("Lifetopia/Dev/Trailer Capture/Survey (layout + stills)")]
        private static void MenuSurvey() { SessionState.SetBool(ExitKey, false); Begin(new[] { "survey" }); }

        [MenuItem("Lifetopia/Dev/Trailer Capture/Abort And Restore Prefs")]
        private static void MenuAbort()
        {
            SessionState.SetString(QueueKey, "");
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
            else Finish();
        }

        public static void Begin(IList<string> shots)
        {
            Directory.CreateDirectory(FootageDir);
            Directory.CreateDirectory(WorkDir);
            BackUpPrefs();
            var clean = new List<string>();
            foreach (string s in shots) if (!string.IsNullOrWhiteSpace(s)) clean.Add(s.Trim());
            SessionState.SetString(QueueKey, string.Join(",", clean));
            Log("BEGIN queue=" + string.Join(",", clean) + " flip=" + FlipVertical + " unity=" + Application.unityVersion);
            SchedulePump(0.5);
        }

        // ------------------------------------------------------------------ state machine

        private static List<string> Queue
        {
            get
            {
                string raw = SessionState.GetString(QueueKey, "");
                var list = new List<string>();
                foreach (string s in raw.Split(',')) if (s.Length > 0) list.Add(s);
                return list;
            }
        }

        private static void SchedulePump(double delaySeconds)
        {
            SessionState.SetFloat(NextAtKey, (float)(EditorApplication.timeSinceStartup + delaySeconds));
            if (s_pumpScheduled) return;
            s_pumpScheduled = true;
            EditorApplication.update += WaitThenPump;
        }

        private static void WaitThenPump()
        {
            if (EditorApplication.timeSinceStartup < SessionState.GetFloat(NextAtKey, 0f)) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
            EditorApplication.update -= WaitThenPump;
            s_pumpScheduled = false;
            Pump();
        }

        private static void Pump()
        {
            List<string> queue = Queue;
            if (queue.Count == 0) { Finish(); return; }
            string shot = queue[0];
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
            {
                // The gameplay scene with the original art is local-only (not in the public repository).
                Log($"ABORT: scene not found: {ScenePath}. Open the project on the machine that has the local GameplayPrototype scene.");
                SessionState.SetString(QueueKey, "");
                Finish();
                return;
            }
            try
            {
                if (SceneManager.GetActiveScene().path != ScenePath) EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                PlayModeWindow.SetViewType(PlayModeWindow.PlayModeViewTypes.GameView);
                PlayModeWindow.SetCustomRenderingResolution(Width, Height, "Lifetopia Trailer 1080p");
                PlayModeWindow.SetPlayModeFocused(true);
                PlayModeWindow.GetRenderingResolution(out uint w, out uint h);
                ClearGameSaves();
                SessionState.SetString(CurrentKey, shot);
                Log($"START {shot} gameView={w}x{h}");
                EditorApplication.isPlaying = true;
            }
            catch (Exception e)
            {
                Log("PUMP FAILED " + shot + ": " + e);
                SessionState.SetString(CurrentKey, "");
                Pop(shot);
                SchedulePump(1.0);
            }
        }

        private static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change != PlayModeStateChange.EnteredEditMode) return;
            string shot = CurrentShot;
            if (string.IsNullOrEmpty(shot)) return;
            SessionState.SetString(CurrentKey, "");
            Pop(shot);
            Log("END " + shot);
            SchedulePump(1.5);
        }

        private static void Pop(string shot)
        {
            List<string> queue = Queue;
            int i = queue.IndexOf(shot);
            if (i >= 0) queue.RemoveAt(i);
            SessionState.SetString(QueueKey, string.Join(",", queue));
        }

        private static void Finish()
        {
            RestorePrefs();
            Log("FINISH");
            if (SessionState.GetBool(ExitKey, false))
            {
                SessionState.SetBool(ExitKey, false);
                EditorApplication.Exit(0);
            }
        }

        // ------------------------------------------------------------------ Editor PlayerPrefs safety

        private static IEnumerable<string> PrefKeys()
        {
            // Slot names as written by SaveSlots (literals, so the tool does not depend on one save-system version).
            // Keys that do not exist are skipped by the backup.
            string[] slots = { "main", "backup", "corrupt", "corrupt-backup",
                "premigration-v1", "premigration-v2", "premigration-v3", "premigration-v4",
                "prerestore", "prerestore-older" };
            foreach (string s in slots) yield return SavePrefix + s;
            yield return AudioPrefs.Key;
        }

        [Serializable] private sealed class PrefEntry { public string key; public string value; }
        [Serializable] private sealed class PrefBackup { public string createdUtc; public List<PrefEntry> entries = new List<PrefEntry>(); }

        private static void BackUpPrefs()
        {
            if (File.Exists(PrefsBackupPath))
            {
                Log("prefs backup already exists (unfinished earlier run) - kept as is: " + PrefsBackupPath);
                return;
            }
            var backup = new PrefBackup { createdUtc = DateTime.UtcNow.ToString("o") };
            foreach (string key in PrefKeys())
                if (PlayerPrefs.HasKey(key)) backup.entries.Add(new PrefEntry { key = key, value = PlayerPrefs.GetString(key) });
            File.WriteAllText(PrefsBackupPath, JsonUtility.ToJson(backup, true), new UTF8Encoding(false));
            Log("prefs backed up: " + backup.entries.Count + " keys");
        }

        private static void ClearGameSaves()
        {
            foreach (string key in PrefKeys()) PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
        }

        private static void RestorePrefs()
        {
            if (!File.Exists(PrefsBackupPath)) { Log("no prefs backup to restore"); return; }
            var backup = JsonUtility.FromJson<PrefBackup>(File.ReadAllText(PrefsBackupPath));
            ClearGameSaves();
            foreach (PrefEntry e in backup.entries) PlayerPrefs.SetString(e.key, e.value);
            PlayerPrefs.Save();
            string done = Path.Combine(WorkDir, "editor-prefs-backup.restored-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".json");
            File.Move(PrefsBackupPath, done);
            Log("prefs restored: " + backup.entries.Count + " keys (backup kept as " + Path.GetFileName(done) + ")");
        }

        public static void Log(string line)
        {
            try
            {
                Directory.CreateDirectory(WorkDir);
                File.AppendAllText(Path.Combine(WorkDir, "capture-log.txt"), DateTime.Now.ToString("HH:mm:ss ") + line + "\n");
            }
            catch (Exception) { /* logging must never break a capture */ }
            Debug.Log("[Trailer] " + line);
        }
    }
}
