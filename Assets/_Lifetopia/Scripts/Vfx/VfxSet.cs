using System;
using UnityEngine;

namespace Lifetopia.Vfx
{
    /// <summary>
    /// Frame lists for the small one-shot effects (64x64, centre pivot, PPU 64). Local-only when it points
    /// to original art; without a set no effect is shown (public build keeps the plot pulse feedback).
    /// </summary>
    [CreateAssetMenu(menuName = "Lifetopia/VFX Set", fileName = "VfxSet")]
    public sealed class VfxSet : ScriptableObject
    {
        [SerializeField, Min(1f)] private float framesPerSecond = 12f;
        [SerializeField] private Sprite[] soil = Array.Empty<Sprite>();
        [SerializeField] private Sprite[] water = Array.Empty<Sprite>();
        [SerializeField] private Sprite[] harvest = Array.Empty<Sprite>();
        [SerializeField] private Sprite[] reward = Array.Empty<Sprite>();

        public float FramesPerSecond => framesPerSecond;

        public Sprite[] Frames(VfxKind kind) => kind switch
        {
            VfxKind.Soil => soil,
            VfxKind.Water => water,
            VfxKind.Harvest => harvest,
            VfxKind.Reward => reward,
            _ => null
        };

        public bool Has(VfxKind kind)
        {
            Sprite[] f = Frames(kind);
            if (f == null || f.Length == 0) return false;
            foreach (Sprite s in f) if (s == null) return false;
            return true;
        }
    }
}
