using UnityEngine;

namespace Lifetopia.Audio
{
    /// <summary>Where the player is, for music and ambience.</summary>
    public readonly struct AudioContextState
    {
        public readonly bool Inside;
        public readonly bool Night;
        public readonly bool Beach;

        public AudioContextState(bool inside, bool night, bool beach)
        {
            Inside = inside;
            Night = night;
            Beach = beach;
        }

        public override string ToString() => $"inside={Inside} night={Night} beach={Beach}";
    }

    /// <summary>
    /// Music and ambience for a context (pure, tested). Founder priority: Home &gt; Night &gt; Beach Day &gt; Village Day.
    /// Ambience: interior inside; night insects at night (a beach at night keeps the waves as a second layer);
    /// waves on the beach by day; village birds/wind otherwise.
    /// </summary>
    public static class AudioContextRules
    {
        public static AudioCue Music(AudioContextState s)
        {
            if (s.Inside) return AudioCue.BgmHome;
            if (s.Night) return AudioCue.BgmNight;
            if (s.Beach) return AudioCue.BgmBeachDay;
            return AudioCue.BgmVillageDay;
        }

        /// <summary>Main ambience layer.</summary>
        public static AudioCue AmbiencePrimary(AudioContextState s)
        {
            if (s.Inside) return AudioCue.AmbHomeInterior;
            if (s.Night) return AudioCue.AmbNightInsects;
            if (s.Beach) return AudioCue.AmbBeachWaves;
            return AudioCue.AmbVillageDay;
        }

        /// <summary>Second ambience layer (None when unused): waves stay on a beach at night.</summary>
        public static AudioCue AmbienceSecondary(AudioContextState s) =>
            !s.Inside && s.Night && s.Beach ? AudioCue.AmbBeachWaves : AudioCue.None;
    }

    /// <summary>
    /// Anti-spam: a cue plays again only after its cooldown (real seconds). Fixed array, no allocation per call.
    /// </summary>
    public sealed class CueCooldowns
    {
        private readonly float[] _last = new float[AudioCues.TableSize];

        public CueCooldowns() => Reset();

        public void Reset()
        {
            for (int i = 0; i < _last.Length; i++) _last[i] = float.NegativeInfinity;
        }

        /// <summary>True (and records <paramref name="now"/>) when <paramref name="cue"/> may play.</summary>
        public bool TryConsume(AudioCue cue, float now, float cooldown)
        {
            int i = (int)cue;
            if (i <= 0 || i >= _last.Length) return false;
            if (now - _last[i] < cooldown) return false;
            _last[i] = now;
            return true;
        }
    }

    public static class CrossfadeMath
    {
        /// <summary>Equal-power gains at progress <paramref name="t"/> (0..1): the outgoing and incoming track.</summary>
        public static void Gains(float t, out float outgoing, out float incoming)
        {
            float x = Mathf.Clamp01(t) * (Mathf.PI * 0.5f);
            outgoing = Mathf.Cos(x);
            incoming = Mathf.Sin(x);
        }
    }

    /// <summary>
    /// Zone membership with hysteresis (pure, tested), so standing on a boundary never flips music back and
    /// forth. Entering needs the point inside the zone for <see cref="EnterSeconds"/>; leaving needs it outside the
    /// zone grown by <see cref="ExitMargin"/> for <see cref="ExitSeconds"/>.
    /// </summary>
    public sealed class ZoneHysteresis
    {
        public float EnterSeconds { get; }
        public float ExitSeconds { get; }
        public float ExitMargin { get; }
        public bool Inside { get; private set; }
        private float _pending;

        public ZoneHysteresis(float enterSeconds, float exitSeconds, float exitMargin)
        {
            EnterSeconds = Mathf.Max(0f, enterSeconds);
            ExitSeconds = Mathf.Max(0f, exitSeconds);
            ExitMargin = Mathf.Max(0f, exitMargin);
        }

        /// <summary>Sets the state at once (first frame, teleports).</summary>
        public void Force(bool inside)
        {
            Inside = inside;
            _pending = 0f;
        }

        /// <summary>
        /// Advances by <paramref name="deltaSeconds"/>. <paramref name="inCore"/>: inside the zone itself;
        /// <paramref name="inOuter"/>: inside the zone grown by the exit margin. Returns true when the state changed.
        /// </summary>
        public bool Step(bool inCore, bool inOuter, float deltaSeconds)
        {
            bool wantsChange = Inside ? !inOuter : inCore;
            if (!wantsChange) { _pending = 0f; return false; }
            _pending += Mathf.Max(0f, deltaSeconds);
            if (_pending < (Inside ? ExitSeconds : EnterSeconds)) return false;
            Inside = !Inside;
            _pending = 0f;
            return true;
        }
    }

    /// <summary>Ground the player walks on.</summary>
    public enum FootstepSurface
    {
        Grass = 0,
        Dirt = 1,
        Sand = 2,
        Wood = 3,
    }

    /// <summary>
    /// Footstep rules (pure, tested). Pack 01 v0.3 has one file per sound family: grass also serves dirt
    /// (founder pack note); sand and wood are separate. Variation comes from a small pitch/volume change that never
    /// repeats the previous step's value.
    /// </summary>
    public static class FootstepRules
    {
        public static AudioCue CueFor(FootstepSurface surface) => surface switch
        {
            FootstepSurface.Sand => AudioCue.StepSand,
            FootstepSurface.Wood => AudioCue.StepWood,
            _ => AudioCue.StepGrass, // grass and dirt
        };

        /// <summary>Pitch steps used in turn (±4 %), chosen so the same value never plays twice in a row.</summary>
        public static readonly float[] PitchSteps = { 1.0f, 0.96f, 1.04f, 0.98f, 1.02f };

        /// <summary>Next pitch index: a different one than <paramref name="previous"/>, picked from <paramref name="roll"/> (0..1).</summary>
        public static int NextVariation(int previous, float roll)
        {
            int n = PitchSteps.Length;
            int pick = Mathf.Clamp((int)(Mathf.Clamp01(roll) * (n - 1)), 0, n - 2);
            if (previous >= 0 && previous < n && pick >= previous) pick++;
            return pick;
        }

        /// <summary>
        /// True when walk frame <paramref name="frame"/> of a <paramref name="frameCount"/>-frame cycle is a foot
        /// contact: the first frame and the middle frame (8-frame walk: frames 0 and 4).
        /// </summary>
        public static bool IsContactFrame(int frame, int frameCount)
        {
            if (frameCount <= 0 || frame < 0) return false;
            if (frameCount == 1) return frame == 0;
            return frame == 0 || frame == frameCount / 2;
        }
    }
}
