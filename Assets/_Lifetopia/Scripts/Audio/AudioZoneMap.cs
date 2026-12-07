using System;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Lifetopia.Audio
{
    /// <summary>
    /// Scene data for audio only (no colliders, no gameplay meaning): world rectangles that mark the beach (beach
    /// music + waves) and the footstep surface (sand, wood dock, dirt path). Where no rectangle applies, an optional
    /// path tilemap gives "dirt"; otherwise the ground is grass. Higher <see cref="Zone.priority"/> wins (the dock
    /// over the beach).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AudioZoneMap : MonoBehaviour
    {
        [Serializable]
        public struct Zone
        {
            public string name;
            [Tooltip("World-space rectangle (x, y = lower-left corner).")]
            public Rect area;
            public FootstepSurface surface;
            [Tooltip("Part of the beach for music/ambience (waves).")]
            public bool beach;
            public int priority;
        }

        [SerializeField] private Zone[] zones = Array.Empty<Zone>();
        [Tooltip("Optional: logical path tilemap; its cells count as dirt where no zone applies.")]
        [SerializeField] private Tilemap pathTiles;
        [SerializeField] private FootstepSurface pathSurface = FootstepSurface.Dirt;
        [SerializeField] private FootstepSurface defaultSurface = FootstepSurface.Grass;

        public Zone[] Zones => zones;

        /// <summary>Runtime/test setup.</summary>
        public void SetZones(Zone[] newZones, Tilemap path = null)
        {
            zones = newZones ?? Array.Empty<Zone>();
            pathTiles = path;
        }

        public FootstepSurface SurfaceAt(Vector2 p)
        {
            int best = int.MinValue;
            FootstepSurface s = defaultSurface;
            bool found = false;
            foreach (Zone z in zones)
            {
                if (!z.area.Contains(p) || z.priority < best) continue;
                if (found && z.priority == best) continue; // first listed wins a tie
                best = z.priority;
                s = z.surface;
                found = true;
            }
            if (found) return s;
            if (pathTiles != null && pathTiles.HasTile(pathTiles.WorldToCell(p))) return pathSurface;
            return defaultSurface;
        }

        /// <summary>True when <paramref name="p"/> is inside a beach zone grown by <paramref name="margin"/> on every side.</summary>
        public bool IsBeach(Vector2 p, float margin = 0f)
        {
            foreach (Zone z in zones)
            {
                if (!z.beach) continue;
                Rect r = z.area;
                if (margin > 0f) r = new Rect(r.x - margin, r.y - margin, r.width + 2f * margin, r.height + 2f * margin);
                if (r.Contains(p)) return true;
            }
            return false;
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            foreach (Zone z in zones)
            {
                Gizmos.color = z.beach ? new Color(0.2f, 0.6f, 1f, 0.8f)
                    : z.surface == FootstepSurface.Wood ? new Color(0.6f, 0.4f, 0.2f, 0.8f) : new Color(0.8f, 0.7f, 0.3f, 0.8f);
                Gizmos.DrawWireCube(z.area.center, z.area.size);
            }
        }
#endif
    }
}
