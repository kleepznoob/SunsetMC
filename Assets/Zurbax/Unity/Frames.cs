using System.Collections.Generic;
using Zurbax.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.XR.OpenXR.Features.Extensions.PerformanceSettings;
#endif

namespace Zurbax.View
{
    /// <summary>Keeps the game smooth on whatever it runs on. Pace decides when to draw less, this knows what that means.</summary>
    public sealed class Frames
    {
        /// <summary>How big the picture is, how many samples smooth its edges, and how much the corners of the lenses may blur.</summary>
        private static readonly (float Size, int Samples, float Edges)[] Headset = { (1f, 4, 0.6f), (0.9f, 4, 0.8f), (0.8f, 4, 1f), (0.7f, 2, 1f) };
        private static readonly (float Size, int Samples, float Edges)[] Monitor = { (1f, 4, 0), (0.85f, 4, 0), (0.7f, 2, 0), (0.55f, 1, 0) };

        private readonly Pace _pace = new Pace();
        private readonly UniversalRenderPipelineAsset _pipe;
        private readonly float _size;
        private readonly int _samples;
        private readonly FrameTiming[] _timing = new FrameTiming[1];
        private bool _vr, _set;
        private float _want = 1 / 60f, _look;
        private int _hints;

        /// <summary>For the computer in the lobby. Changes once a second at most.</summary>
        public string Note { get; private set; } = "";
        /// <summary>The same with everything there is to know, for F3.</summary>
        public string Story { get; private set; } = "";

        public Frames()
        {
            _pipe = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (_pipe != null) { _size = _pipe.renderScale; _samples = _pipe.msaaSampleCount; }
        }

        /// <summary>The pipeline is a file in the project, and the editor would remember what was done to it.</summary>
        public void Free() { if (_pipe != null) { _pipe.renderScale = _size; _pipe.msaaSampleCount = _samples; } }

        public void Tick(bool vr, List<XRDisplaySubsystem> displays, float dt)
        {
            if (!_set || vr != _vr) { _vr = vr; _set = true; _look = 0; Use(displays); }
            if ((_look -= dt) <= 0) { _look = 1f; Look(displays); }
            FrameTimingManager.CaptureFrameTimings();
            if (_pace.Tick(dt, _want)) Use(displays);
        }

        private void Look(List<XRDisplaySubsystem> displays)
        {
            float hz = 0;
            if (_vr) { foreach (XRDisplaySubsystem d in displays) if (d.running && d.TryGetDisplayRefreshRate(out float r)) hz = r; if (hz < 30) hz = 72; }
            else { hz = (float)Screen.currentResolution.refreshRateRatio.value; if (hz < 30 || hz > 1000) hz = 60; }
            // The headset keeps its own time. A monitor cannot show more than it shows, and drawing thousands of pictures that
            // nobody sees leaves nothing for the rest of the computer.
            int most = _vr ? -1 : Mathf.RoundToInt(Mathf.Min(hz, 144f)); if (Application.targetFrameRate != most) Application.targetFrameRate = most;
            _want = 1f / (_vr ? hz : Mathf.Min(hz, 60f));
            Hint();
            if (_pace.Frame <= 0) return;
            Note = Mathf.RoundToInt(1f / _pace.Frame) + " FPS"; string more = "";
            if (FrameTimingManager.GetLatestTimings(1, _timing) > 0)
            {
                if (_timing[0].cpuMainThreadFrameTime > 0) more += "   GAME " + _timing[0].cpuMainThreadFrameTime.ToString("0.0") + " MS";
                if (_timing[0].gpuFrameTime > 0) more += "   GRAPHICS " + _timing[0].gpuFrameTime.ToString("0.0") + " MS";
            }
            Story = Note + more + "   PICTURE " + Mathf.RoundToInt((_vr ? Headset : Monitor)[_pace.Step].Size * 100) + "%";
        }

        private void Use(List<XRDisplaySubsystem> displays)
        {
            (float size, int samples, float edges) = (_vr ? Headset : Monitor)[_pace.Step];
            if (_pipe != null) { _pipe.renderScale = _size * size; _pipe.msaaSampleCount = Mathf.Min(_samples, samples); }
            // Saves a lot of pixels at the edges, where a headset's lenses blur them anyway. Does nothing where it is unsupported.
            if (_vr) foreach (XRDisplaySubsystem d in displays) d.foveatedRenderingLevel = edges;
        }

        /// <summary>A Quest runs its chips slowly until a game says that it needs them.</summary>
        private void Hint()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!_vr || _hints >= 5) return; _hints++;
            bool ok = XrPerformanceSettingsFeature.SetPerformanceLevelHint(PerformanceDomain.Cpu, PerformanceLevelHint.SustainedHigh);
            ok &= XrPerformanceSettingsFeature.SetPerformanceLevelHint(PerformanceDomain.Gpu, PerformanceLevelHint.SustainedHigh);
            if (ok) _hints = 5;
#endif
        }
    }
}
