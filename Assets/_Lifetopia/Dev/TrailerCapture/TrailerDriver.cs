using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Lifetopia.Audio;
using Lifetopia.CameraSystem;
using Lifetopia.Controls;
using Lifetopia.Core;
using Lifetopia.DevTools;
using Lifetopia.Farming;
using Lifetopia.Fishing;
using Lifetopia.Housing;
using Lifetopia.Interaction;
using Lifetopia.InventorySystem;
using Lifetopia.Items;
using Lifetopia.Player;
using Lifetopia.Quests;
using Lifetopia.SaveSystem;
using Lifetopia.TimeSystem;
using Lifetopia.UI;
using Lifetopia.World;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Lifetopia.Dev.TrailerCapture
{
    /// <summary>
    /// DEVELOPMENT ONLY. Spawned by <see cref="TrailerSession"/> in a capture Play Mode session. Prepares a
    /// recording-only game state on top of a fresh new game (nothing is ever saved), drives the real systems
    /// with <see cref="TrailerPilot"/>, records clips with <see cref="TrailerRecorder"/> and writes a result
    /// file per shot. Ends Play Mode when the shot is done.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class TrailerDriver : MonoBehaviour
    {
        public const int VideoBitRate = 24_000_000;

        private sealed class NullAudioStore : IAudioPrefsStore
        {
            public string Read() => null;
            public bool Write(string json) => true;
        }

        [Serializable]
        private sealed class ClipResult
        {
            public string shot, file, status, notes, startedLocal;
            public int frames, width, height, fps, errors, focusLosses, audioChannels, audioRate;
            public long audioSampleFrames;
            public float audioPeak;
            public int audioZeroSampleFrames;
            public int audioRenderFailures;
            public long audioPaddedSampleFrames;
            public bool audioStarted;
            public float seconds, realSeconds;
            public bool hud;
            public List<string> errorMessages = new List<string>();
        }

        private string _shot;
        private TrailerPilot _pilot;
        private TrailerRecorder _recorder;
        private ClipResult _clip;
        private float _clipRealStart;
        private int _errors;
        private int _focusLosses;
        private readonly List<string> _errorMessages = new List<string>();
        private readonly List<(Canvas canvas, bool enabled)> _hiddenCanvases = new List<(Canvas, bool)>();
        private bool _finished;
        private bool _wasMuted;

        // ------------------------------------------------------------------ scene bindings
        public PlayerProfileHost ProfileHost { get; private set; }
        public PlayerProfile Profile => ProfileHost != null ? ProfileHost.Profile : null;
        public GameClockHost Clock { get; private set; }
        public FarmFieldHost Farm { get; private set; }
        public FishingController Fishing { get; private set; }
        public MarketPanelUI Market { get; private set; }
        public DialogueUI Dialogue { get; private set; }
        public HomeTransitionController Home { get; private set; }
        public HousingSessionHost Housing { get; private set; }
        public QuestHost Tutorial { get; private set; }
        public GameplayInputGate Gate { get; private set; }
        public AudioManager Audio { get; private set; }
        public CameraFollow2D CameraFollow { get; private set; }
        public Camera Cam { get; private set; }
        public WorldBounds Bounds { get; private set; }
        public PlayerMotor2D Player { get; private set; }
        public PlayerInputReader Input { get; private set; }
        public InteractionDetector Detector { get; private set; }
        public TrailerPilot Pilot => _pilot;
        public TrailerRecorder Recorder => _recorder;
        public TrailerNavGrid Nav { get; private set; }
        public string Shot => _shot;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoSpawn()
        {
            string shot = TrailerSession.CurrentShot;
            if (string.IsNullOrEmpty(shot)) return;
            var go = new GameObject("[TrailerCaptureDriver]");
            go.AddComponent<TrailerDriver>()._shot = shot;
        }

        private void Awake()
        {
            Application.logMessageReceived += OnLog;
            WebFocusBridge.FocusLost += OnFocusLost;
        }

        private void OnDestroy()
        {
            Application.logMessageReceived -= OnLog;
            WebFocusBridge.FocusLost -= OnFocusLost;
            CleanUp();
        }

        private void Update()
        {
            _pilot?.Tick();
            if (_recorder != null && (Time.frameCount % 10 == 0)) ConvertOverlayCanvases();
        }

        /// <summary>
        /// Capture only: screen-overlay canvases become camera-space canvases of the game camera (same size,
        /// same scaler, drawn on the top sorting layer in their own order) so one camera render holds the HUD.
        /// </summary>
        public void ConvertOverlayCanvases()
        {
            if (Cam == null) return;
            SortingLayer[] layers = SortingLayer.layers;
            int top = layers.Length > 0 ? layers[layers.Length - 1].id : 0;
            foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = Cam;
                canvas.planeDistance = 1f;
                canvas.sortingLayerID = top;
            }
        }

        private int _diagFrames;
        public void Diag(string what)
        {
            TrailerSession.Log($"diag {what} pos={PlayerPos} vel={Player.Velocity} move={Input.Move} stick={_pilot.Stick} blocked={Gate.IsBlocked} t={Clock.Clock.Hour:00}:{Clock.Clock.Minute:00}");
        }

        private IEnumerator Start()
        {
            StartCoroutine(RecordLoop());
            yield return null;
            yield return null;
            yield return null;
            string failure = null;
            try { Setup(); }
            catch (Exception e) { failure = "setup: " + e; }
            if (failure == null)
            {
                IEnumerator body = TrailerShots.Create(_shot, this);
                if (body == null) failure = "unknown shot " + _shot;
                else yield return Guard(body, e => failure = e.ToString());
            }
            if (failure != null) TrailerSession.Log("SHOT FAILED " + _shot + ": " + failure);
            if (_clip != null) EndClip(failure != null ? "failed" : null);
            Finish();
        }

        /// <summary>Runs a coroutine (nested ones too) and reports the first exception instead of throwing.</summary>
        private static IEnumerator Guard(IEnumerator routine, Action<Exception> onError)
        {
            var stack = new Stack<IEnumerator>();
            stack.Push(routine);
            while (stack.Count > 0)
            {
                IEnumerator top = stack.Peek();
                bool moved;
                try { moved = top.MoveNext(); }
                catch (Exception e) { onError(e); yield break; }
                if (!moved) { stack.Pop(); continue; }
                if (top.Current is IEnumerator nested) stack.Push(nested);
                else yield return top.Current;
            }
        }

        private void Setup()
        {
            Application.runInBackground = true;
            Time.captureFramerate = TrailerSession.Fps;

            ProfileHost = Need<PlayerProfileHost>();
            Clock = Need<GameClockHost>();
            Farm = Need<FarmFieldHost>();
            Fishing = Need<FishingController>();
            Market = Need<MarketPanelUI>();
            Dialogue = Need<DialogueUI>();
            Home = Need<HomeTransitionController>();
            Housing = Need<HousingSessionHost>();
            Tutorial = Need<QuestHost>();
            Gate = Need<GameplayInputGate>();
            Audio = Object.FindFirstObjectByType<AudioManager>(FindObjectsInactive.Include);
            CameraFollow = Need<CameraFollow2D>();
            Cam = CameraFollow.GetComponent<Camera>();
            if (Cam == null) Cam = Camera.main;
            Bounds = Need<WorldBounds>();
            Player = Need<PlayerMotor2D>();
            Input = Need<PlayerInputReader>();
            Detector = Player.GetComponentInChildren<InteractionDetector>(true);
            if (Detector == null) Detector = Need<InteractionDetector>();

            // Development overlays (OnGUI help text) must never appear in footage.
            foreach (var t in Object.FindObjectsByType<TimeDebugTools>(FindObjectsInactive.Include, FindObjectsSortMode.None)) t.enabled = false;
            foreach (var t in Object.FindObjectsByType<FarmDebugTools>(FindObjectsInactive.Include, FindObjectsSortMode.None)) t.enabled = false;
            foreach (var t in Object.FindObjectsByType<InventoryDebugTools>(FindObjectsInactive.Include, FindObjectsSortMode.None)) t.enabled = false;

            // Recording state is never saved (the Editor prefs are restored by TrailerSession anyway).
            foreach (var save in Object.FindObjectsByType<SaveGameHost>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                SetSerialized(save, "savingEnabled", false);
            // The clock keeps running if the Editor window loses focus during a capture.
            SetSerialized(Clock, "pauseOnFocusLoss", false);

            if (Audio != null)
            {
                Audio.SetStore(new NullAudioStore());
                Audio.ResetToDefault();
                Audio.SetVolume(AudioBus.Music, 0f); // no background music in raw footage; SFX + ambience stay
                Audio.Unlock();
            }

            _wasMuted = EditorUtility.audioMasterMute;
            EditorUtility.audioMasterMute = false; // Game view "Mute Audio" would silence the offline render
            int listeners = Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length;
            int playing = 0;
            foreach (var src in Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None)) if (src.isPlaying) playing++;
            TrailerSession.Log($"audio: editorMuteWas={_wasMuted} listeners={listeners} listenerVolume={AudioListener.volume} paused={AudioListener.pause} sourcesPlaying={playing} unlocked={(Audio != null && Audio.IsUnlocked)} rate={AudioSettings.outputSampleRate} mode={AudioSettings.speakerMode}");

            if (Screen.width != TrailerSession.Width || Screen.height != TrailerSession.Height)
                TrailerSession.Log($"WARNING game view is {Screen.width}x{Screen.height}, expected {TrailerSession.Width}x{TrailerSession.Height}");

            _pilot = new TrailerPilot();
            _recorder = new TrailerRecorder(TrailerSession.Width, TrailerSession.Height) { FlipVertical = false, Camera = Cam };
            ConvertOverlayCanvases();
            TrailerSession.Log($"setup ok shot={_shot} screen={Screen.width}x{Screen.height} dpi={Screen.dpi} flip={_recorder.FlipVertical} audio={(Audio != null)}");
        }

        private T Need<T>() where T : Object
        {
            T found = Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);
            if (found == null) throw new InvalidOperationException(typeof(T).Name + " not found in the scene");
            return found;
        }

        /// <summary>Changes one serialized field on a scene instance in Play Mode only (never saved).</summary>
        public static void SetSerialized(Object target, string field, bool value)
        {
            if (target == null) return;
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(field);
            if (p == null) { TrailerSession.Log("field not found: " + target.GetType().Name + "." + field); return; }
            p.boolValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static Object GetSerializedObject(Object target, string field)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(field);
            return p != null ? p.objectReferenceValue : null;
        }

        private void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            _errors++;
            if (_errorMessages.Count < 12) _errorMessages.Add(type + ": " + condition);
        }

        private void OnFocusLost()
        {
            _focusLosses++;
            StartCoroutine(RegainFocusNextFrame());
        }

        private IEnumerator RegainFocusNextFrame()
        {
            yield return null;
            WebFocusBridge.NotifyFocusGained();
        }

        // ------------------------------------------------------------------ recording

        private IEnumerator RecordLoop()
        {
            var endOfFrame = new WaitForEndOfFrame();
            while (true)
            {
                yield return endOfFrame;
                if (_recorder != null && _recorder.IsRecording) _recorder.CaptureFrame();
            }
        }

        public void BeginClip(string fileName, bool hud, bool audio = true)
        {
            if (_clip != null) EndClip(null);
            SetHud(hud);
            string path = Path.Combine(TrailerSession.FootageDir, fileName);
            _errors = 0;
            _errorMessages.Clear();
            _focusLosses = 0;
            _clip = new ClipResult
            {
                shot = _shot, file = fileName, hud = hud, width = TrailerSession.Width, height = TrailerSession.Height, fps = TrailerSession.Fps,
                startedLocal = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            };
            _clipRealStart = Time.realtimeSinceStartup;
            _recorder.Begin(path, audio, TrailerSession.Fps, VideoBitRate);
            TrailerSession.Log("clip begin " + fileName + " hud=" + hud);
        }

        public void EndClip(string status, string notes = null)
        {
            if (_clip == null) return;
            _recorder.End();
            _clip.frames = _recorder.Frames;
            _clip.seconds = _recorder.Frames / (float)TrailerSession.Fps;
            _clip.realSeconds = Time.realtimeSinceStartup - _clipRealStart;
            _clip.audioChannels = _recorder.AudioChannels;
            _clip.audioRate = _recorder.AudioRate;
            _clip.audioSampleFrames = _recorder.AudioSampleFrames;
            _clip.audioPeak = _recorder.AudioPeak;
            _clip.audioZeroSampleFrames = _recorder.ZeroSampleFrames;
            _clip.audioStarted = _recorder.AudioStarted;
            _clip.audioRenderFailures = _recorder.RenderFailures;
            _clip.audioPaddedSampleFrames = _recorder.PaddedSampleFrames;
            _clip.errors = _errors;
            _clip.errorMessages = new List<string>(_errorMessages);
            _clip.focusLosses = _focusLosses;
            _clip.status = status ?? (_errors > 0 ? "recorded-with-console-errors" : "recorded");
            _clip.notes = notes ?? "";
            string dir = Path.Combine(TrailerSession.WorkDir, "results");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, Path.GetFileNameWithoutExtension(_clip.file) + ".json"), JsonUtility.ToJson(_clip, true));
            TrailerSession.Log($"clip end {_clip.file} frames={_clip.frames} ({_clip.seconds:F2}s, real {_clip.realSeconds:F0}s) errors={_errors} focusLost={_focusLosses} status={_clip.status} audioPeak={_clip.audioPeak:F3} zeroFrames={_clip.audioZeroSampleFrames} renderFail={_clip.audioRenderFailures} padded={_clip.audioPaddedSampleFrames}");
            _clip = null;
        }

        public void Still(string name)
        {
            ConvertOverlayCanvases();
            _recorder.Grab();
            _recorder.SavePng(Path.Combine(TrailerSession.WorkDir, "stills", name + ".png"));
        }

        private void Finish()
        {
            if (_finished) return;
            _finished = true;
            CleanUp();
            TrailerSession.Log("shot done " + _shot);
            EditorApplication.isPlaying = false;
        }

        private void CleanUp()
        {
            _recorder?.Dispose();
            _recorder = null;
            _pilot?.Dispose();
            _pilot = null;
            Time.captureFramerate = 0;
            EditorUtility.audioMasterMute = _wasMuted;
        }

        // ------------------------------------------------------------------ HUD

        /// <summary>Shows or hides every screen UI canvas (the transition fade always stays).</summary>
        public void SetHud(bool visible)
        {
            foreach (var (canvas, enabled) in _hiddenCanvases) if (canvas != null) canvas.enabled = enabled;
            _hiddenCanvases.Clear();
            HideKeyboardHints();
            if (visible) return;
            foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!canvas.isRootCanvas || canvas.name.IndexOf("Fade", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                _hiddenCanvases.Add((canvas, canvas.enabled));
                canvas.enabled = false;
            }
        }

        /// <summary>The desktop key-hint panel is a help overlay, not gameplay: hidden in every clip.</summary>
        public void HideKeyboardHints()
        {
            foreach (var hint in Object.FindObjectsByType<KeyboardHintUI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                hint.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ timing

        public static IEnumerator Hold(float seconds)
        {
            int frames = Mathf.Max(1, Mathf.RoundToInt(seconds * TrailerSession.Fps));
            for (int i = 0; i < frames; i++) yield return null;
        }

        public IEnumerator WaitUntil(Func<bool> condition, float timeoutSeconds, string what)
        {
            int frames = Mathf.RoundToInt(timeoutSeconds * TrailerSession.Fps);
            for (int i = 0; i < frames; i++)
            {
                if (condition()) yield break;
                yield return null;
            }
            throw new TimeoutException("timed out waiting for " + what);
        }

        // ------------------------------------------------------------------ player control

        public Vector2 PlayerPos => Player.GetComponent<Rigidbody2D>().position;

        public void BuildNav(Rect area, float cell = 0.2f)
        {
            var col = Player.GetComponent<CircleCollider2D>();
            float radius = col != null ? col.radius * Mathf.Abs(Player.transform.lossyScale.x) : 0.3f;
            int mask = Physics2D.GetLayerCollisionMask(Player.gameObject.layer);
            var ignore = new HashSet<Collider2D>(Player.GetComponentsInChildren<Collider2D>(true));
            Nav = new TrailerNavGrid(area, cell, radius * 1.15f, mask, ignore);
        }

        public void BuildOutdoorNav() => BuildNav(Bounds.Rect);

        public void Teleport(Vector2 p)
        {
            Player.Teleport(p);
            CameraFollow.SnapToTarget();
        }

        /// <summary>Walks along an A* path to <paramref name="target"/> with natural acceleration and turns.</summary>
        public IEnumerator WalkTo(Vector2 target, float speed = 1f, float arrive = 0.08f)
        {
            if (Nav == null) BuildOutdoorNav();
            List<Vector2> path = Nav.FindPath(PlayerPos, target) ?? new List<Vector2> { target };
            yield return FollowPath(path, speed, arrive);
        }

        public IEnumerator FollowPath(IList<Vector2> path, float speed = 1f, float arrive = 0.08f)
        {
            int index = 0;
            Vector2 stick = _pilot.Stick;
            float lastProgressTime = 0f;
            float bestRemaining = float.MaxValue;
            int frame = 0;
            while (index < path.Count)
            {
                Vector2 pos = PlayerPos;
                bool last = index == path.Count - 1;
                float d = Vector2.Distance(pos, path[index]);
                if (!last && d < 0.3f) { index++; continue; }
                if (last && d < arrive) break;

                float remaining = d;
                for (int i = index; i < path.Count - 1; i++) remaining += Vector2.Distance(path[i], path[i + 1]);
                if (remaining < bestRemaining - 0.02f) { bestRemaining = remaining; lastProgressTime = frame; }
                if (frame - lastProgressTime > TrailerSession.Fps * 2.5f)
                    throw new InvalidOperationException($"walk stuck at {pos} heading to {path[path.Count - 1]}");

                Vector2 desired = (path[index] - pos).normalized * speed;
                if (remaining < 0.9f) desired *= Mathf.Lerp(0.3f, 1f, remaining / 0.9f);
                stick = Vector2.MoveTowards(stick, desired, 9f / TrailerSession.Fps);
                _pilot.Stick = stick;
                if (++_diagFrames % 60 == 0) Diag("walk");
                frame++;
                yield return null;
            }
            _pilot.Stick = Vector2.zero;
            yield return Hold(0.12f);
        }

        /// <summary>Turns the character towards <paramref name="dir"/> with a tiny step, like a player tapping the stick.</summary>
        public IEnumerator Face(Vector2 dir)
        {
            _pilot.Stick = dir.normalized * 0.4f;
            yield return Hold(0.05f);
            _pilot.Stick = Vector2.zero;
            yield return Hold(0.15f);
        }

        public IEnumerator Press()
        {
            while (!_pilot.PressSouth()) yield return null;
            while (_pilot.SouthBusy) yield return null;
        }

        /// <summary>Waits until the detector targets <paramref name="target"/>, then presses Interact.</summary>
        public IEnumerator InteractWith(IInteractable target, float timeout = 2f)
        {
            yield return WaitUntil(() => ReferenceEquals(Detector.Current, target), timeout, "interaction target " + ((target as Component) != null ? ((Component)target).name : "?"));
            yield return Press();
        }

        public ItemDefinition Item(string id)
        {
            if (!ProfileHost.Catalog.TryGet(id, out ItemDefinition item)) throw new ArgumentException("unknown item " + id);
            return item;
        }

        public void Give(string id, int quantity) => ProfileHost.GiveItem(Item(id), quantity);

        /// <summary>Selects the hotbar slot holding <paramref name="id"/> (puts it on slot 5 first if needed).</summary>
        public void Equip(string id)
        {
            ItemDefinition item = Item(id);
            int index = Profile.Hotbar.IndexOf(item);
            if (index < 0)
            {
                Profile.Hotbar.Assign(4, item);
                index = 4;
            }
            Profile.Hotbar.Select(index);
        }

        public bool SetTime(int hour, int minute = 0) => Clock.Runner.Clock.SetTime(Clock.Clock.Day, hour * 60 + minute);

        // ------------------------------------------------------------------ camera

        public Vector3 CameraPos => Cam.transform.position;

        /// <summary>Clamps a camera centre so the view stays inside the world bounds.</summary>
        public Vector2 ClampCamera(Vector2 c)
        {
            Rect r = Bounds.Rect;
            float hh = Cam.orthographicSize, hw = hh * Cam.aspect;
            float x = r.width <= hw * 2f ? r.center.x : Mathf.Clamp(c.x, r.xMin + hw, r.xMax - hw);
            float y = r.height <= hh * 2f ? r.center.y : Mathf.Clamp(c.y, r.yMin + hh, r.yMax - hh);
            return new Vector2(x, y);
        }

        /// <summary>Takes the camera off the player and glides it (smoothstep) between two points.</summary>
        public IEnumerator Pan(Vector2 from, Vector2 to, float seconds, float? orthoFrom = null, float? orthoTo = null)
        {
            CameraFollow.enabled = false;
            float z = Cam.transform.position.z;
            float baseSize = Cam.orthographicSize;
            int frames = Mathf.Max(1, Mathf.RoundToInt(seconds * TrailerSession.Fps));
            for (int i = 0; i <= frames; i++)
            {
                float t = i / (float)frames;
                float e = t * t * (3f - 2f * t);
                if (orthoFrom.HasValue && orthoTo.HasValue) Cam.orthographicSize = Mathf.Lerp(orthoFrom.Value, orthoTo.Value, e);
                Vector2 c = ClampCamera(Vector2.Lerp(from, to, e));
                Cam.transform.position = new Vector3(c.x, c.y, z);
                if (i < frames) yield return null;
            }
            if (!orthoFrom.HasValue) Cam.orthographicSize = baseSize;
        }

        public void FollowPlayerAgain()
        {
            CameraFollow.enabled = true;
        }
    }
}
