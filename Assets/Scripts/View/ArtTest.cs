using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Padel
{
    /// <summary>Pictures for judging the look. Command line: -padelArt folder [venues, for example 012] (stills from fixed cameras in every venue)
    /// and -padelSpeed folder (time per frame of the match camera for several drawing heights).</summary>
    public partial class Game
    {
        System.Collections.IEnumerator Still(string file, Vector3 at, Vector3 look, float fov, float focus = 0)
        {
            cam.nearClipPlane = .1f; cam.transform.position = at; cam.transform.LookAt(look); cam.fieldOfView = fov; venue.Focus(focus); for (int i = 0; i < 26; i++) yield return null; yield return new WaitForEndOfFrame();
            var t = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(file, t.EncodeToPNG()); Destroy(t);
        }
        /// <summary>-padelSize 3840x2160: draws at this size, whatever the size of the screen.</summary>
        System.Collections.IEnumerator Size()
        {
            var a = System.Environment.GetCommandLineArgs(); int k = System.Array.IndexOf(a, "-padelSize"); if (k < 0) yield break; var z = a[k + 1].Split('x'); Screen.SetResolution(int.Parse(z[0]), int.Parse(z[1]), z.Length > 2 ? FullScreenMode.ExclusiveFullScreen : FullScreenMode.FullScreenWindow); yield return new WaitForSecondsRealtime(1.5f);
        }
        System.Collections.IEnumerator Rally(int v)
        {
            enabled = true; Time.timeScale = 1; ClearStand(); shot = 0; menu.Close(); titleOn = false; if (titleCanvas) titleCanvas.enabled = false; menu.Canvas.enabled = false; venue.Set(v); venue.Focus(0); seed = 5; Build(true, .8f); mode = Mode.Play; hud.ShowPlay(false); hud.Hint(""); Time.timeScale = 4; float end = Time.unscaledTime + 9; while (Time.unscaledTime < end && !(sim.Phase == Phase.Rally && sim.RallyHits >= 3 && sim.BallView.z > 1)) yield return null; Time.timeScale = 1; yield return new WaitForSeconds(.25f);
        }
        System.Collections.IEnumerator Art(string dir, string which)
        {
            Directory.CreateDirectory(dir); while (!ready) yield return null; yield return new WaitForSeconds(.5f); yield return Size(); var ar = System.Environment.GetCommandLineArgs(); int aq = System.Array.IndexOf(ar, "-padelQuality"); SetQuality(aq < 0 ? 3 : int.Parse(ar[aq + 1])); string P(string n) => Path.Combine(dir, n + ".png");
            foreach (char q in which)
            {
                int v = q - '0'; yield return Rally(v); hud.Canvas.enabled = false; closeUp.enabled = false; enabled = false; Time.timeScale = 0; var a = cam.transform.position; var b = a + cam.transform.forward * 12; float f = cam.fieldOfView;
                yield return Still(P($"v{v}_play"), a, b, f); yield return Still(P($"v{v}_low"), new Vector3(3.4f, 1.5f, -8.2f), new Vector3(-1.2f, 1.1f, 1), 48); yield return Still(P($"v{v}_glass"), new Vector3(-1.5f, 1.65f, 4.5f), new Vector3(4.6f, 1.5f, 10), 50); yield return Still(P($"v{v}_floor"), new Vector3(1.2f, .75f, -6.2f), new Vector3(.2f, 0, -3.2f), 50);
                var o = views[0].Head.position; yield return Still(P($"v{v}_body"), o + new Vector3(1.3f, .1f, 2.6f), o + Vector3.down * .55f, 38, 2.9f);
                Time.timeScale = 1; enabled = true; mode = Mode.Menu; Stand(3, Lineup()); yield return new WaitForSeconds(.8f); yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(P($"v{v}_lobby"), t.EncodeToPNG()); Destroy(t);
                for (int i = 0; i < 4; i++) { if (v != 1 && i % 2 == (v == 0 ? 0 : 1)) continue; enabled = true; Stand(0, i); yield return new WaitForSeconds(.7f); enabled = false; Time.timeScale = 0; var h = stand[0].Head.position + Vector3.up * .07f; yield return Still(P($"v{v}_face{i + 1}"), h + new Vector3(.38f, .02f, -1.2f), h, 20, 1.26f); if (v == 1) yield return Still(P($"v{v}_eye{i + 1}"), h + new Vector3(.05f, .0f, -.75f), h + new Vector3(0, -.01f, 0), 14, .72f); Time.timeScale = 1; }
            }
            File.WriteAllText(Path.Combine(dir, "done.txt"), "ok"); Application.Quit();
        }
        /// <summary>-padelParts folder: what each part of the picture costs, by leaving it out.</summary>
        System.Collections.IEnumerator Parts(string dir)
        {
            Directory.CreateDirectory(dir); while (!ready) yield return null; yield return new WaitForSeconds(.5f); yield return Size(); var log = new System.Text.StringBuilder(); var u = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline; yield return Rally(0); SetQuality(2); hud.Canvas.enabled = true; yield return new WaitForSeconds(.5f); int st = step; var lights = FindObjectsByType<Light>(FindObjectsSortMode.None); var kinds = System.Array.ConvertAll(lights, l => l.shadows); float far = u.shadowDistance; int casc = u.shadowCascadeCount; var post = cam.GetComponent<UniversalAdditionalCameraData>(); var fans = FindObjectsByType<Crowd>(FindObjectsSortMode.None); var glass = venue.parts.court.GetComponentsInChildren<Renderer>();
            void Ao(bool on) { foreach (var d in u.rendererDataList) if (d) foreach (var f in d.rendererFeatures) if (f) f.SetActive(on); }
            var tests = new (string name, System.Action off, System.Action on)[] { ("all", () => { }, () => { }), ("no ao", () => Ao(false), () => Ao(true)), ("no flood shadows", () => { foreach (var l in lights) if (l.type != LightType.Directional) l.shadows = LightShadows.None; }, () => { for (int i = 0; i < lights.Length; i++) lights[i].shadows = kinds[i]; }), ("no shadows", () => { foreach (var l in lights) l.shadows = LightShadows.None; }, () => { for (int i = 0; i < lights.Length; i++) lights[i].shadows = kinds[i]; }), ("2 cascades", () => u.shadowCascadeCount = 2, () => u.shadowCascadeCount = casc), ("no post", () => post.renderPostProcessing = false, () => post.renderPostProcessing = true), ("no crowd", () => { foreach (var f in fans) f.GetComponent<Renderer>().enabled = false; }, () => { foreach (var f in fans) f.GetComponent<Renderer>().enabled = true; }), ("no court glass", () => { foreach (var r in glass) if (r.name.Contains("Glass") || r.name.Contains("Mesh")) r.enabled = false; }, () => { foreach (var r in glass) r.enabled = true; }), ("no players", () => { foreach (var v in views) v.gameObject.SetActive(false); }, () => { foreach (var v in views) v.gameObject.SetActive(true); }), ("no interface", () => hud.Canvas.enabled = false, () => hud.Canvas.enabled = true), ("third step", () => Step(u, 4), () => Step(u, st)), ("all again", () => { }, () => { }) };
            enabled = false;
            foreach (var t in tests)
            {
                t.off(); for (int i = 0; i < 40; i++) yield return null; int n = 0, late = 0, tn = 0; double card = 0; var ft = new FrameTiming[1]; float t0 = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - t0 < 2.2f) { n++; FrameTimingManager.CaptureFrameTimings(); if (FrameTimingManager.GetLatestTimings(1, ft) > 0) { tn++; card += ft[0].gpuFrameTime; } if (Time.unscaledDeltaTime > .021f) late++; yield return null; }
                log.AppendLine($"{t.name,-18} {(Time.realtimeSinceStartup - t0) / n * 1000:F1} ms, late {late}/{n}, card {card / Mathf.Max(1, tn):F1}"); t.on();
            }
            File.WriteAllText(Path.Combine(dir, "parts.txt"), log.ToString()); Application.Quit();
        }
        System.Collections.IEnumerator Speed(string dir)
        {
            Directory.CreateDirectory(dir); while (!ready) yield return null; yield return new WaitForSeconds(.5f); yield return Size(); var log = new System.Text.StringBuilder(); log.AppendLine($"window {Screen.width}x{Screen.height}"); var u = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
            for (int v = 0; v < 3; v++)
            {
                yield return Rally(v); yield return new WaitForSeconds(.5f);
                var args = System.Environment.GetCommandLineArgs(); int only = System.Array.IndexOf(args, "-padelStep"); only = only < 0 ? -1 : int.Parse(args[only + 1]);   // one step per start gives clean numbers: video memory is not handed back at once
                for (int k = 0; k < (way == Way.Plain ? 1 : 5); k++)
                {
                    if (only >= 0 && k != only) continue; int sq = System.Array.IndexOf(args, "-padelQuality"); if (step != k || v == 0) { SetQuality(sq < 0 ? 3 : int.Parse(args[sq + 1])); if (way != Way.Plain) Step(u, k); } Application.targetFrameRate = -1; for (int i = 0; i < 30; i++) yield return null; float t0 = Time.realtimeSinceStartup, worst = 0; int n = 0, tn = 0, late = 0; double cpu = 0, draw = 0, gpu = 0; var ft = new FrameTiming[1]; while (Time.realtimeSinceStartup - t0 < 4f) { n++; FrameTimingManager.CaptureFrameTimings(); if (FrameTimingManager.GetLatestTimings(1, ft) > 0) { tn++; cpu += ft[0].cpuMainThreadFrameTime; draw += ft[0].cpuRenderThreadFrameTime; gpu += ft[0].gpuFrameTime; } worst = Mathf.Max(worst, Time.unscaledDeltaTime); if (Time.unscaledDeltaTime > .021f) late++; yield return null; }
                    log.AppendLine($"venue {v} {way} share {Steps[k]:F2}: {(Time.realtimeSinceStartup - t0) / n * 1000:F1} ms, worst {worst * 1000:F0}, late {late}/{n} (main {cpu / Mathf.Max(1, tn):F1}, draw {draw / Mathf.Max(1, tn):F1}, card {gpu / Mathf.Max(1, tn):F1})");
                }
            }
            File.WriteAllText(Path.Combine(dir, "speed.txt"), log.ToString()); Application.Quit();
        }
    }
}
