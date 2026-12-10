using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;

namespace Lifetopia.Dev.TrailerCapture
{
    /// <summary>
    /// DEVELOPMENT ONLY. A virtual gamepad that feeds the game's real input path (LifetopiaControls:
    /// left stick = Move, South = Interact), so the character walks, faces and acts exactly as when a player
    /// holds a controller. Real mouse/keyboard/touch are disabled while it runs (no hover, no stray keys),
    /// and input keeps flowing when the Editor window is not focused. Everything is undone in Dispose.
    /// </summary>
    public sealed class TrailerPilot : IDisposable
    {
        private readonly Gamepad _pad;
        private readonly InputSettings _originalSettings;
        private readonly InputSettings _settings;
        private readonly List<InputDevice> _disabled = new List<InputDevice>();
        private int _southFrames;
        private int _southCooldown;

        /// <summary>Stick value queued every frame (|v| ≤ 1).</summary>
        public Vector2 Stick { get; set; }

        public TrailerPilot()
        {
            _originalSettings = InputSystem.settings;
            _settings = Object.Instantiate(_originalSettings);
            _settings.name = "TrailerCaptureInputSettings (runtime copy)";
            _settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            _settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings = _settings;

            foreach (InputDevice device in InputSystem.devices)
            {
                if (!device.enabled) continue;
                if (device is Mouse || device is Keyboard || device is Touchscreen || device is Pen || device is Gamepad || device is Joystick)
                {
                    InputSystem.DisableDevice(device);
                    _disabled.Add(device);
                }
            }
            _pad = InputSystem.AddDevice<Gamepad>("LifetopiaTrailerPad");
            _pad.MakeCurrent();
        }

        /// <summary>Queue one Interact press (held 3 frames, then a short release gap).</summary>
        public bool PressSouth()
        {
            if (_southFrames > 0 || _southCooldown > 0) return false;
            _southFrames = 3;
            return true;
        }

        public bool SouthBusy => _southFrames > 0 || _southCooldown > 0;

        /// <summary>Call once per frame, early (the event is processed in the next input update).</summary>
        public void Tick()
        {
            bool south = _southFrames > 0;
            if (_southFrames > 0)
            {
                _southFrames--;
                if (_southFrames == 0) _southCooldown = 3;
            }
            else if (_southCooldown > 0) _southCooldown--;

            var state = new GamepadState { leftStick = Vector2.ClampMagnitude(Stick, 1f) };
            if (south) state = state.WithButton(GamepadButton.South);
            InputSystem.QueueStateEvent(_pad, state);
        }

        public void Dispose()
        {
            if (_pad != null && _pad.added) InputSystem.RemoveDevice(_pad);
            foreach (InputDevice device in _disabled) if (device.added) InputSystem.EnableDevice(device);
            _disabled.Clear();
            if (_originalSettings != null) InputSystem.settings = _originalSettings;
            if (_settings != null) Object.Destroy(_settings);
        }
    }

    /// <summary>
    /// DEVELOPMENT ONLY. Walkability grid sampled from the real 2D colliders (circle of the player's radius,
    /// non-trigger colliders on layers the player collides with), plus an 8-way A* with line-of-sight
    /// smoothing, so scripted walks follow believable paths around houses, trees and water.
    /// </summary>
    public sealed class TrailerNavGrid
    {
        private readonly Rect _area;
        private readonly float _cell;
        private readonly int _w, _h;
        private readonly bool[] _blocked;

        public float Cell => _cell;
        public Rect Area => _area;
        public int Width => _w;
        public int Height => _h;

        public TrailerNavGrid(Rect area, float cell, float radius, int layerMask, ICollection<Collider2D> ignore)
        {
            _area = area;
            _cell = cell;
            _w = Mathf.Max(1, Mathf.CeilToInt(area.width / cell));
            _h = Mathf.Max(1, Mathf.CeilToInt(area.height / cell));
            _blocked = new bool[_w * _h];
            var filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(layerMask);
            var hits = new List<Collider2D>(8);
            for (int y = 0; y < _h; y++)
                for (int x = 0; x < _w; x++)
                {
                    hits.Clear();
                    int n = Physics2D.OverlapCircle(Center(x, y), radius, filter, hits);
                    bool blocked = false;
                    for (int i = 0; i < n && !blocked; i++) blocked = !ignore.Contains(hits[i]);
                    _blocked[y * _w + x] = blocked;
                }
        }

        public Vector2 Center(int x, int y) => new Vector2(_area.xMin + (x + 0.5f) * _cell, _area.yMin + (y + 0.5f) * _cell);

        public bool InGrid(int x, int y) => x >= 0 && y >= 0 && x < _w && y < _h;

        public bool Blocked(int x, int y) => !InGrid(x, y) || _blocked[y * _w + x];

        public bool BlockedAt(Vector2 p) { ToCell(p, out int x, out int y); return Blocked(x, y); }

        public void ToCell(Vector2 p, out int x, out int y)
        {
            x = Mathf.FloorToInt((p.x - _area.xMin) / _cell);
            y = Mathf.FloorToInt((p.y - _area.yMin) / _cell);
        }

        private bool NearestFree(int sx, int sy, out int fx, out int fy)
        {
            for (int r = 0; r < 40; r++)
                for (int dy = -r; dy <= r; dy++)
                    for (int dx = -r; dx <= r; dx++)
                    {
                        if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) != r) continue;
                        if (!Blocked(sx + dx, sy + dy)) { fx = sx + dx; fy = sy + dy; return true; }
                    }
            fx = sx; fy = sy;
            return false;
        }

        /// <summary>Path from <paramref name="from"/> to <paramref name="to"/> (world points), or null.</summary>
        public List<Vector2> FindPath(Vector2 from, Vector2 to)
        {
            ToCell(from, out int sx, out int sy);
            ToCell(to, out int gx, out int gy);
            if (Blocked(sx, sy) && !NearestFree(sx, sy, out sx, out sy)) return null;
            bool goalMoved = false;
            if (Blocked(gx, gy)) { if (!NearestFree(gx, gy, out gx, out gy)) return null; goalMoved = true; }

            int count = _w * _h;
            var g = new float[count];
            var parent = new int[count];
            var closed = new bool[count];
            for (int i = 0; i < count; i++) { g[i] = float.MaxValue; parent[i] = -1; }
            var open = new SortedSet<(float f, int id)>();
            int start = sy * _w + sx, goal = gy * _w + gx;
            g[start] = 0f;
            open.Add((Heuristic(sx, sy, gx, gy), start));
            int[] dxs = { 1, -1, 0, 0, 1, 1, -1, -1 };
            int[] dys = { 0, 0, 1, -1, 1, -1, 1, -1 };
            while (open.Count > 0)
            {
                var current = open.Min;
                open.Remove(current);
                int id = current.id;
                if (closed[id]) continue;
                closed[id] = true;
                if (id == goal) break;
                int cx = id % _w, cy = id / _w;
                for (int k = 0; k < 8; k++)
                {
                    int nx = cx + dxs[k], ny = cy + dys[k];
                    if (Blocked(nx, ny)) continue;
                    if (k >= 4 && (Blocked(cx + dxs[k], cy) || Blocked(cx, cy + dys[k]))) continue; // no corner cutting
                    int nid = ny * _w + nx;
                    if (closed[nid]) continue;
                    float cost = g[id] + (k >= 4 ? 1.41421f : 1f);
                    if (cost >= g[nid]) continue;
                    g[nid] = cost;
                    parent[nid] = id;
                    open.Add((cost + Heuristic(nx, ny, gx, gy), nid));
                }
            }
            if (parent[goal] < 0 && goal != start) return null;

            var cells = new List<int>();
            for (int id = goal; id >= 0; id = parent[id]) { cells.Add(id); if (id == start) break; }
            cells.Reverse();
            var raw = new List<Vector2>(cells.Count + 1);
            foreach (int id in cells) raw.Add(Center(id % _w, id / _w));
            if (!goalMoved && !BlockedAt(to)) raw[raw.Count - 1] = to;
            return Smooth(from, raw);
        }

        private static float Heuristic(int x, int y, int gx, int gy)
        {
            int dx = Mathf.Abs(x - gx), dy = Mathf.Abs(y - gy);
            return (dx + dy) + (1.41421f - 2f) * Mathf.Min(dx, dy);
        }

        private List<Vector2> Smooth(Vector2 from, List<Vector2> raw)
        {
            var result = new List<Vector2>();
            Vector2 anchor = from;
            int i = 0;
            while (i < raw.Count)
            {
                int far = i;
                for (int j = raw.Count - 1; j > i; j--)
                    if (LineClear(anchor, raw[j])) { far = j; break; }
                result.Add(raw[far]);
                anchor = raw[far];
                i = far + 1;
            }
            return result;
        }

        public bool LineClear(Vector2 a, Vector2 b)
        {
            float length = Vector2.Distance(a, b);
            int steps = Mathf.Max(1, Mathf.CeilToInt(length / (_cell * 0.4f)));
            for (int s = 0; s <= steps; s++)
                if (BlockedAt(Vector2.Lerp(a, b, s / (float)steps))) return false;
            return true;
        }

        /// <summary>Text map for the survey ('#' blocked, '.' free), top row first.</summary>
        public string ToAscii(Func<int, int, char?> overlay = null)
        {
            var sb = new System.Text.StringBuilder();
            for (int y = _h - 1; y >= 0; y--)
            {
                for (int x = 0; x < _w; x++)
                {
                    char? o = overlay?.Invoke(x, y);
                    sb.Append(o ?? (_blocked[y * _w + x] ? '#' : '.'));
                }
                sb.Append('\n');
            }
            return sb.ToString();
        }
    }
}
