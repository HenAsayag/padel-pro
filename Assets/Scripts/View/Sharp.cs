using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#if UNITY_STANDALONE_WIN && ENABLE_NVIDIA && PADEL_NVIDIA
using UnityEngine.NVIDIA;
#endif

namespace Padel
{
    /// <summary>Sharpness on computers. The picture is drawn at a lower height and rebuilt at the full height of the screen from several frames:
    /// with DLSS on NVIDIA cards, with Unity's STP on others and on a Mac. Phones and browsers keep the plain way (MSAA).</summary>
    public partial class Game
    {
        enum Way { Plain, Dlss, Stp }
        Way way; int step; UniversalAdditionalCameraData eye; Vector3 lastEye; Quaternion lastTurn; int cutAt = -9;
        static readonly int FrameId = Shader.PropertyToID("_PadelFrame");
        /// <summary>Part of the screen height that is drawn, from the sharpest step to the fastest.</summary>
        static readonly float[] Steps = { 1, .667f, .58f, .5f, .333f };
        static UniversalRenderPipeline Pipe => RenderPipelineManager.currentPipeline as UniversalRenderPipeline;
#if UNITY_STANDALONE_WIN && ENABLE_NVIDIA && PADEL_NVIDIA
        static readonly DLSSQuality[] Modes = { DLSSQuality.DLAA, DLSSQuality.MaximumQuality, DLSSQuality.Balanced, DLSSQuality.MaximumPerformance, DLSSQuality.UltraPerformance };
        static readonly DLSSPreset? Asked = Preset(); static DLSSPreset Net => Asked ?? (Screen.height > 1500 ? DLSSPreset.Preset_F : DLSSPreset.Preset_K);   // F needs less than half the video memory of K, which counts at 4K
        /// <summary>-padelPreset F: another network, for tests. K costs much less than the newest ones on small cards.</summary>
        static DLSSPreset? Preset() { var a = System.Environment.GetCommandLineArgs(); int k = System.Array.IndexOf(a, "-padelPreset"); return k >= 0 && System.Enum.TryParse<DLSSPreset>("Preset_" + a[k + 1], out var p) ? p : (DLSSPreset?)null; }
        static bool Dlss(int s) { if (!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset u)) return false; foreach (var o in u.upscalerOptions) if (o is DLSSOptions d) { d.dlssRenderPresetQuality = d.dlssRenderPresetBalanced = d.dlssRenderPresetPerformance = d.dlssRenderPresetUltraPerformance = d.dlssRenderPresetDLAA = Net; d.dlssQualityMode = Modes[s]; return true; } return false; }
#else
        static bool Dlss(int s) => false;
#endif
        /// <summary>Picks the way of drawing once; false when only the plain way works here.</summary>
        bool Temporal()
        {
            if (!ready || Application.isMobilePlatform || Profile.Web || Pipe == null || SystemInfo.graphicsShaderLevel < 50) return false; if (way != Way.Plain) return true;
            if (broken || Forced == "plain") return false; if (Forced == null && Dlss(1) && Pipe.SetUpscaler("nvidia.dlss4")) way = Way.Dlss; else if (Pipe.SetUpscaler("unity.stp")) { way = Way.Stp; Application.logMessageReceived += Watch; } else return false;
            eye = cam.GetUniversalAdditionalCameraData(); eye.antialiasing = AntialiasingMode.TemporalAntiAliasing; var small = closeUp.GetUniversalAdditionalCameraData(); small.antialiasing = AntialiasingMode.TemporalAntiAliasing; small.renderPostProcessing = true; RenderPipelineManager.beginContextRendering += Before; var all = Screen.resolutions; Debug.Log($"PADEL picture: {way}, screen {Screen.width}x{Screen.height}, desktop {Display.main.systemWidth}x{Display.main.systemHeight}, largest {(all.Length > 0 ? all[all.Length - 1].ToString() : "?")}, {all.Length} sizes"); return true;
        }
        /// <summary>-padelWay stp or plain: the ways of computers without an NVIDIA card (a Mac, for example), for tests; "broken" lets STP fail on purpose.</summary>
        static readonly string Forced = Named(); static string Named() { var a = System.Environment.GetCommandLineArgs(); int k = System.Array.IndexOf(a, "-padelWay"); return k >= 0 && k + 1 < a.Length ? a[k + 1] : null; }
        bool broken; int faults;
        /// <summary>A graphics card that cannot rebuild the picture reports it again in every frame: go back to the plain way before anybody sees a black screen for long.</summary>
        void Watch(string text, string trace, LogType kind)
        {
            if (broken || way != Way.Stp || kind != LogType.Exception && kind != LogType.Error) return; string all = text + trace; if (all.IndexOf("STP", System.StringComparison.Ordinal) < 0 && all.IndexOf("Upscal", System.StringComparison.OrdinalIgnoreCase) < 0 && all.IndexOf("RenderGraph", System.StringComparison.Ordinal) < 0) return; if (++faults >= 3) broken = true;
        }
        /// <summary>Leaves STP for good. Not from inside the message itself, because the pipeline is in the middle of a frame then.</summary>
        void Retreat()
        {
            if (Forced == "broken" && way == Way.Stp && faults < 3) Debug.LogError("STP test fault"); if (!broken || way != Way.Stp) return; Application.logMessageReceived -= Watch; way = Way.Plain; Pipe.SetUpscaler("unity.auto"); eye.antialiasing = AntialiasingMode.None; closeUp.GetUniversalAdditionalCameraData().antialiasing = AntialiasingMode.None; Shader.SetGlobalVector(FrameId, Vector4.zero); SetQuality(Profile.Quality); Debug.Log("PADEL picture: STP failed here, drawing the plain way");
        }
        const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance;
        int keepAt;
        /// <summary>Unity throws the rebuilding buffers of a camera away when it has not drawn for 400 frames, and makes new ones for its next picture. The driver does not give the old memory back:
        /// about 20 MB for every portrait after a point in 4K, until the card is full and the game slows down. So the buffers of the two cameras are kept. Unity has no setting for it.</summary>
        void KeepBuffers()
        {
            if (way == Way.Plain || !ready || Time.frameCount < keepAt) return; keepAt = Time.frameCount + 100;
            try
            {
                var up = typeof(UniversalRenderPipeline).GetField("upscaling", Hidden)?.GetValue(null); var man = up?.GetType().GetField("m_ContextManager", Hidden)?.GetValue(up); if (!(man?.GetType().GetField("m_Contexts", Hidden)?.GetValue(man) is System.Collections.IDictionary all)) { keepAt = int.MaxValue; return; }
                ulong a = EntityId.ToULong(cam.GetEntityId()), b = EntityId.ToULong(closeUp.GetEntityId());
                foreach (System.Collections.DictionaryEntry e in all) if (e.Value is IUpscalerContext c && e.Key.GetType().GetField("cameraId", Hidden)?.GetValue(e.Key) is ulong id && (id == a || id == b)) c.lastUsedFrame = Time.frameCount;
            }
            catch (System.Exception x) { keepAt = int.MaxValue; Debug.LogWarning("PADEL picture: buffers are not kept, " + x.Message); }
        }
        /// <summary>The largest size of the screen when it is clearly more than the desktop uses (a 4K screen that Windows drives at 1080 lines).</summary>
        static Resolution? Larger()
        {
            if (Application.platform != RuntimePlatform.WindowsPlayer || SystemInfo.graphicsMemorySize < 3500) return null; var all = Screen.resolutions; if (all.Length == 0) return null; var r = all[all.Length - 1]; return r.height > Display.main.systemHeight * 1.2f && r.refreshRateRatio.value > 55 ? r : (Resolution?)null;
        }
        /// <summary>1440 lines on a 4K screen: a little softer, always smooth.</summary>
        static Resolution? Middle() { if (!(Larger() is Resolution big) || big.height < 2000 || Display.main.systemHeight > 1300) return null; Resolution? best = null; foreach (var r in Screen.resolutions) if (r.width == 2560 && r.height == 1440 && r.refreshRateRatio.value > 55 && r.refreshRateRatio.value < 62) best = r; return best; }
        Resolution? Picked() => Profile.Size == 1 ? Larger() : Profile.Size == 2 ? Middle() : null;
        static bool Mac => Application.platform == RuntimePlatform.OSXPlayer;
        Vector2Int desktop;
        /// <summary>Full screen in the chosen size; the desktop gets its own size back when the game closes.</summary>
        void FullSize()
        {
            var r = Picked();
            if (r != null) Screen.SetResolution(r.Value.width, r.Value.height, FullScreenMode.ExclusiveFullScreen, r.Value.refreshRateRatio); else Screen.SetResolution(desktop.x, desktop.y, FullScreenMode.FullScreenWindow);
        }
        /// <summary>Draws with at least this share of the screen height.</summary>
        void Share(UniversalRenderPipelineAsset u, float share) { int s = 0; while (s < Steps.Length - 1 && Steps[s + 1] >= share - .02f) s++; Step(u, s); }
        void Step(UniversalRenderPipelineAsset u, int s) { step = Mathf.Clamp(s, 0, Steps.Length - 1); u.msaaSampleCount = 1; if (way == Way.Dlss) { u.renderScale = 1; Dlss(step); } else u.renderScale = Steps[step]; Cut(); }
        /// <summary>The next frames have nothing to do with the last ones: forget them.</summary>
        void Cut() { if (eye) { eye.resetHistory = true; cutAt = Time.frameCount; } }
        void Before(ScriptableRenderContext c, System.Collections.Generic.List<Camera> list) { if (this && list.Contains(cam)) Steady(); }
        void OnDestroy() { RenderPipelineManager.beginContextRendering -= Before; Application.logMessageReceived -= Watch; }
        /// <summary>Once per frame, after the camera has moved.</summary>
        void Steady()
        {
            Shader.SetGlobalVector(FrameId, new Vector4(way == Way.Plain ? 0 : 1, Time.frameCount % 64 * 5.588238f, 0, 0)); if (way == Way.Plain) return; var t = cam.transform;
            if (cutAt != Time.frameCount && ((t.position - lastEye).sqrMagnitude > 1.2f || Quaternion.Angle(t.rotation, lastTurn) > 14)) Cut(); lastEye = t.position; lastTurn = t.rotation;
        }
    }
}
