namespace Lifetopia.Player
{
    /// <summary>
    /// Time → frame for one action clip (plain C#, unit tested). A one-shot clip plays each frame once and then
    /// reports <see cref="Finished"/>; a looping clip never finishes. <see cref="ContactReached"/> becomes true
    /// exactly once, on the step that first shows the contact frame (cosmetic feedback only).
    /// </summary>
    public sealed class ActionPlayback
    {
        public int FrameCount { get; private set; }
        public float Fps { get; private set; }
        public bool Loop { get; private set; }
        public int ContactFrame { get; private set; } = -1;
        public float Elapsed { get; private set; }
        public int Frame { get; private set; }
        public bool Finished { get; private set; }
        /// <summary>True only after the <see cref="Advance"/> call that reached the contact frame.</summary>
        public bool ContactReached { get; private set; }
        public bool IsRunning => FrameCount > 0 && !Finished;

        private bool _contactDone;

        /// <summary>Seconds a one-shot clip lasts (0 for loops or empty clips).</summary>
        public float Duration => Loop || FrameCount <= 0 || Fps <= 0f ? 0f : FrameCount / Fps;

        public void Start(int frameCount, float fps, bool loop, int contactFrame)
        {
            FrameCount = frameCount < 0 ? 0 : frameCount;
            Fps = fps > 0f && !float.IsInfinity(fps) ? fps : 0f;
            Loop = loop;
            ContactFrame = contactFrame >= 0 && contactFrame < FrameCount ? contactFrame : -1;
            Elapsed = 0f;
            Frame = 0;
            Finished = FrameCount == 0;
            _contactDone = false;
            ContactReached = false;
            CheckContact();
        }

        public void Stop()
        {
            FrameCount = 0;
            Finished = true;
            ContactReached = false;
        }

        /// <summary>Advances by <paramref name="deltaSeconds"/>; returns the frame to show.</summary>
        public int Advance(float deltaSeconds)
        {
            ContactReached = false;
            if (!IsRunning) return Frame;
            if (deltaSeconds > 0f && !float.IsInfinity(deltaSeconds)) Elapsed += deltaSeconds;
            if (FrameCount == 1 || Fps <= 0f)
            {
                Frame = 0;
                if (!Loop && Fps > 0f && Elapsed >= Duration) Finished = true;
                CheckContact();
                return Frame;
            }
            long step = (long)(Elapsed * Fps);
            if (Loop) Frame = (int)(step % FrameCount);
            else if (step >= FrameCount) { Frame = FrameCount - 1; Finished = true; }
            else Frame = (int)step;
            CheckContact();
            return Frame;
        }

        private void CheckContact()
        {
            if (_contactDone || ContactFrame < 0) return;
            if (Frame >= ContactFrame || Finished)
            {
                _contactDone = true;
                ContactReached = true;
            }
        }
    }
}
