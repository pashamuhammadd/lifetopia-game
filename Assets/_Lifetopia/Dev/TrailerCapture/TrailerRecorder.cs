using System;
using System.IO;
using Unity.Collections;
using UnityEditor;
using UnityEditor.Media;
using UnityEngine;

namespace Lifetopia.Dev.TrailerCapture
{
    /// <summary>
    /// DEVELOPMENT ONLY. Grabs the finished Game view frame (UI included, no OS cursor) and writes it to an
    /// H.264 MP4 with Unity's built-in <see cref="MediaEncoder"/> (Windows Media Foundation, the same encoder
    /// Unity Recorder uses), plus the game's own audio rendered offline with <see cref="AudioRenderer"/> so
    /// sound stays in sync with <c>Time.captureFramerate</c>. Call <see cref="CaptureFrame"/> once per frame
    /// after WaitForEndOfFrame.
    /// </summary>
    public sealed class TrailerRecorder : IDisposable
    {
        private readonly int _width, _height;
        private readonly RenderTexture _grab, _flipped;
        private readonly Texture2D _cpu;
        private MediaEncoder _encoder;
        private bool _audio;
        private int _channels;

        public bool FlipVertical { get; set; }
        public bool IsRecording => _encoder != null;
        public int Frames { get; private set; }
        public long AudioSampleFrames { get; private set; }
        public int AudioChannels => _channels;
        public int AudioRate { get; private set; }
        public string Path { get; private set; }
        public float AudioPeak { get; private set; }
        public int ZeroSampleFrames { get; private set; }
        public bool AudioStarted { get; private set; }
        public int RenderFailures { get; private set; }
        public long PaddedSampleFrames { get; private set; }
        private double _fractional;
        private int _fps = 60;

        public TrailerRecorder(int width, int height)
        {
            _width = width;
            _height = height;
            // Linear project: sRGB render textures keep the grabbed bytes identical to what the screen shows.
            _grab = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "TrailerGrab", antiAliasing = 1 };
            _flipped = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "TrailerFlip" };
            _cpu = new Texture2D(width, height, TextureFormat.RGBA32, false, false) { name = "TrailerFrame" };
        }

        public void Begin(string path, bool withAudio, int fps, int bitRate)
        {
            End();
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
            if (File.Exists(path)) File.Delete(path);
            Path = path;
            Frames = 0;
            AudioSampleFrames = 0;
            AudioPeak = 0f;
            ZeroSampleFrames = 0;
            RenderFailures = 0;
            PaddedSampleFrames = 0;
            _fractional = 0;
            _fps = fps;

            var h264 = new H264EncoderAttributes { gopSize = 30, numConsecutiveBFrames = 0, profile = VideoEncodingProfile.H264High };
            var video = new VideoTrackEncoderAttributes(h264)
            {
                frameRate = new MediaRational(fps),
                width = (uint)_width,
                height = (uint)_height,
                targetBitRate = (uint)bitRate,
                bitRateMode = VideoBitrateMode.High,
                includeAlpha = false,
            };

            _audio = withAudio;
            if (_audio)
            {
                _channels = ChannelCount(AudioSettings.speakerMode);
                AudioRate = AudioSettings.outputSampleRate;
                var audio = new AudioTrackAttributes { sampleRate = new MediaRational(AudioRate), channelCount = (ushort)_channels, language = "" };
                _encoder = new MediaEncoder(path, video, audio);
                AudioStarted = AudioRenderer.Start();
            }
            else
            {
                _encoder = new MediaEncoder(path, video);
            }
        }

        /// <summary>
        /// Camera that renders each frame into the capture texture. Screen-space UI is switched to camera space
        /// by the driver, so this one render contains world + HUD and is always the current frame.
        /// </summary>
        public Camera Camera { get; set; }

        /// <summary>Renders the current frame into <see cref="LastFrame"/> without encoding (stills).</summary>
        public Texture2D Grab()
        {
            if (Camera != null)
            {
                RenderTexture previousTarget = Camera.targetTexture;
                Camera.targetTexture = _grab;
                Camera.Render();
                Camera.targetTexture = previousTarget;
            }
            else ScreenCapture.CaptureScreenshotIntoRenderTexture(_grab);
            RenderTexture source = _grab;
            if (FlipVertical)
            {
                Graphics.Blit(_grab, _flipped, new Vector2(1f, -1f), new Vector2(0f, 1f));
                source = _flipped;
            }
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = source;
            _cpu.ReadPixels(new Rect(0, 0, _width, _height), 0, 0, false);
            _cpu.Apply(false);
            RenderTexture.active = previous;
            return _cpu;
        }

        public Texture2D LastFrame => _cpu;

        public void CaptureFrame()
        {
            if (_encoder == null) return;
            Grab();
            _encoder.AddFrame(_cpu);
            Frames++;
            if (!_audio) return;
            // Per the AudioRenderer docs: Render every frame with a buffer of exactly the reported count,
            // a zero-length one included, or the capture stops producing samples.
            int samples = Mathf.Max(0, AudioRenderer.GetSampleCountForCaptureFrame());
            if (samples == 0) ZeroSampleFrames++;
            var buffer = new NativeArray<float>(samples * _channels, Allocator.Temp);
            if (!AudioRenderer.Render(buffer)) RenderFailures++;
            if (samples > 0)
            {
                _encoder.AddSamples(buffer);
                for (int i = 0; i < buffer.Length; i++) { float a = Mathf.Abs(buffer[i]); if (a > AudioPeak) AudioPeak = a; }
                AudioSampleFrames += samples;
            }
            buffer.Dispose();
        }

        /// <summary>Pads the audio track with silence so it is as long as the video.</summary>
        private void PadAudio()
        {
            long expected = (long)Math.Round(Frames * (double)AudioRate / _fps);
            long missing = expected - AudioSampleFrames;
            if (missing <= 0) return;
            var silence = new NativeArray<float>((int)missing * _channels, Allocator.Temp);
            _encoder.AddSamples(silence);
            silence.Dispose();
            AudioSampleFrames += missing;
            PaddedSampleFrames = missing;
        }

        public void SavePng(string path)
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
            File.WriteAllBytes(path, _cpu.EncodeToPNG());
        }

        public void End()
        {
            if (_encoder == null) return;
            if (_audio) { PadAudio(); AudioRenderer.Stop(); }
            _encoder.Dispose();
            _encoder = null;
            _audio = false;
        }

        public void Dispose()
        {
            End();
            UnityEngine.Object.Destroy(_grab);
            UnityEngine.Object.Destroy(_flipped);
            UnityEngine.Object.Destroy(_cpu);
        }

        private static int ChannelCount(AudioSpeakerMode mode) => mode switch
        {
            AudioSpeakerMode.Mono => 1,
            AudioSpeakerMode.Quad => 4,
            AudioSpeakerMode.Surround => 5,
            AudioSpeakerMode.Mode5point1 => 6,
            AudioSpeakerMode.Mode7point1 => 8,
            _ => 2,
        };
    }
}
