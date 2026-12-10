using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Lifetopia.Interaction;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Lifetopia.Dev.TrailerCapture
{
    /// <summary>DEVELOPMENT ONLY. The scripted shots (one Play Mode session each).</summary>
    public static partial class TrailerShots
    {
        public static readonly string[] AllIds =
        {
            "01", "02", "03", "04", "05", "06", "07", "08", "09", "10", "11", "12", "13", "14", "15",
        };

        public static IEnumerator Create(string id, TrailerDriver d)
        {
            switch (id)
            {
                case "survey": return Survey(d);
                default: return CreateShot(id, d);
            }
        }

        static partial void CreateShotPartial(string id, TrailerDriver d, ref IEnumerator result);

        private static IEnumerator CreateShot(string id, TrailerDriver d)
        {
            IEnumerator result = null;
            CreateShotPartial(id, d, ref result);
            return result;
        }

        // ------------------------------------------------------------------ survey

        private static IEnumerator Survey(TrailerDriver d)
        {
            string dir = Path.Combine(TrailerSession.WorkDir, "survey");
            Directory.CreateDirectory(dir);
            yield return TrailerDriver.Hold(0.5f);

            var sb = new StringBuilder();
            Vector2 spawn = d.PlayerPos;
            var col = d.Player.GetComponent<CircleCollider2D>();
            sb.AppendLine($"screen {Screen.width}x{Screen.height} dpi {Screen.dpi}");
            sb.AppendLine($"player {spawn} layer {LayerMask.LayerToName(d.Player.gameObject.layer)} radius {(col != null ? col.radius : -1)} scale {d.Player.transform.lossyScale} speed {d.Player.MoveSpeed}");
            sb.AppendLine($"camera {d.Cam.transform.position} ortho {d.Cam.orthographicSize} aspect {d.Cam.aspect}");
            sb.AppendLine($"bounds {d.Bounds.Rect}");
            sb.AppendLine($"clock day {d.Clock.Clock.Day} {d.Clock.Clock.Hour:00}:{d.Clock.Clock.Minute:00}");
            sb.AppendLine($"wallet {d.Profile.Wallet.Coins}");
            sb.AppendLine("hotbar:");
            for (int i = 0; i < 5; i++) sb.AppendLine($"  {i}: {(d.Profile.Hotbar.GetItem(i) != null ? d.Profile.Hotbar.GetItem(i).ItemId : "-")}");
            sb.AppendLine("canvases:");
            foreach (Canvas c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                sb.AppendLine($"  {PathOf(c.transform)} root={c.isRootCanvas} mode={c.renderMode} enabled={c.enabled} active={c.gameObject.activeInHierarchy} order={c.sortingOrder}");
            sb.AppendLine("farm plots:");
            for (int i = 0; i < d.Farm.Field.Count; i++) sb.AppendLine($"  {i}: {d.Farm.PlotPosition(i)}");

            var pois = new List<(string tag, char mark, Vector2 pos, Component comp)>();
            sb.AppendLine("interactables:");
            foreach (MonoBehaviour mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!(mb is IInteractable it)) continue;
                string type = mb.GetType().Name;
                sb.AppendLine($"  {type} '{PathOf(mb.transform)}' at {mb.transform.position} point {it.InteractionPoint} prompt '{SafePrompt(it)}' active={mb.isActiveAndEnabled}");
                char mark = type.Contains("Farm") ? 'F' : type.Contains("Fishing") ? 'S' : type.Contains("Merchant") ? 'M'
                    : type.Contains("Talking") ? 'N' : type.Contains("Door") ? 'D' : type.Contains("Gather") ? 'G' : 'i';
                pois.Add((type + "_" + mb.name, mark, it.InteractionPoint, mb));
            }
            sb.AppendLine("named roots:");
            foreach (GameObject root in d.gameObject.scene.GetRootGameObjects()) sb.AppendLine($"  {root.name} {root.transform.position} children={root.transform.childCount}");
            File.WriteAllText(System.IO.Path.Combine(dir, "layout.txt"), sb.ToString());

            d.BuildNav(d.Bounds.Rect, 0.5f);
            TrailerNavGrid nav = d.Nav;
            var marks = new Dictionary<int, char>();
            foreach (var p in pois) { nav.ToCell(p.pos, out int x, out int y); if (nav.InGrid(x, y)) marks[y * nav.Width + x] = p.mark; }
            { nav.ToCell(spawn, out int x, out int y); if (nav.InGrid(x, y)) marks[y * nav.Width + x] = 'P'; }
            string ascii = nav.ToAscii((x, y) => marks.TryGetValue(y * nav.Width + x, out char c) ? c : (char?)null);
            File.WriteAllText(System.IO.Path.Combine(dir, "navmap-0.5.txt"),
                $"cell 0.5, area {nav.Area}, x→ from {nav.Area.xMin}, top row = y {nav.Area.yMax}\nP player F plot S fishing M merchant N npc D door G gather i other\n" + ascii);

            // stills
            d.SetHud(true);
            yield return TrailerDriver.Hold(0.3f);
            d.Still("survey_spawn_hud");
            d.SetHud(false);
            yield return TrailerDriver.Hold(0.1f);
            d.Still("survey_spawn_nohud");
            d.SetHud(true);

            foreach (var p in pois)
            {
                d.Teleport(FreeNear(nav, p.pos + new Vector2(0f, -0.8f)));
                yield return TrailerDriver.Hold(0.25f);
                d.Still("poi_" + Sanitize(p.tag));
            }

            // a coarse overview grid of the whole map without HUD
            d.SetHud(false);
            Rect r = d.Bounds.Rect;
            float hh = d.Cam.orthographicSize, hw = hh * d.Cam.aspect;
            int gx = 0;
            for (float x = r.xMin + hw; x < r.xMax + hw - 0.01f; x += hw * 2f, gx++)
            {
                int gy = 0;
                for (float y = r.yMin + hh; y < r.yMax + hh - 0.01f; y += hh * 2f, gy++)
                {
                    d.CameraFollow.enabled = false;
                    Vector2 c = d.ClampCamera(new Vector2(x, y));
                    d.Cam.transform.position = new Vector3(c.x, c.y, d.Cam.transform.position.z);
                    yield return TrailerDriver.Hold(0.1f);
                    d.Still($"tile_x{gx}_y{gy}_{c.x:F0}_{c.y:F0}");
                }
            }
            d.FollowPlayerAgain();
            d.Teleport(spawn);
            yield return TrailerDriver.Hold(0.3f);

            // pipeline test: 3 s of walking, HUD on, with audio
            d.BeginClip("_survey_test.mp4", true);
            yield return TrailerDriver.Hold(0.5f);
            Vector2 target = FreeNear(nav, spawn + new Vector2(3f, 0f));
            yield return d.WalkTo(target);
            yield return TrailerDriver.Hold(0.5f);
            d.Still("survey_test_lastframe");
            d.EndClip(null, "pipeline test");
        }

        public static Vector2 FreeNear(TrailerNavGrid nav, Vector2 p)
        {
            if (!nav.BlockedAt(p)) return p;
            for (float r = nav.Cell; r < 6f; r += nav.Cell)
                for (int k = 0; k < 16; k++)
                {
                    float a = k * Mathf.PI / 8f;
                    Vector2 q = p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                    if (!nav.BlockedAt(q)) return q;
                }
            return p;
        }

        private static string SafePrompt(IInteractable it)
        {
            try { return it.PromptText; } catch (Exception) { return "?"; }
        }

        private static string PathOf(Transform t) => t.parent == null ? t.name : PathOf(t.parent) + "/" + t.name;

        private static string Sanitize(string s)
        {
            var sb = new StringBuilder();
            foreach (char c in s) sb.Append(char.IsLetterOrDigit(c) || c == '_' ? c : '-');
            return sb.ToString();
        }
    }
}
