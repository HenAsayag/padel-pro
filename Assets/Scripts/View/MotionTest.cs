using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Padel
{
    /// <summary>Motion check. Command line: -padelMotion folder. Plays the same match every time with a fixed frame time, measures
    /// how much planted shoes slide and how suddenly joints change speed, and saves picture strips of one player.</summary>
    public partial class Game
    {
        int seed;
        System.Collections.IEnumerator Motion(string dir, int frames = 3000)
        {
            Directory.CreateDirectory(dir); while (!ready) yield return null; seed = 4711; Random.InitState(7); Time.captureDeltaTime = 1 / 60f; StopCameraWork(); ClearStand(); shot = 0; menu.Close(); titleOn = false; if (titleCanvas) titleCanvas.enabled = false; Build(true, .7f); yield return null;
            const int W = 300, H = 380, Cols = 8, Rows = 3; var rt = new RenderTexture(W, H, 24) { antiAliasing = 4 }; var lab = new GameObject("Motion camera").AddComponent<Camera>(); lab.CopyFrom(cam); lab.targetTexture = rt; lab.fieldOfView = 34; lab.rect = new Rect(0, 0, 1, 1); lab.depth = -5;
            var j = new Transform[4][]; var rest = new float[4][]; var pos = new Vector3[4, 2]; var rot = new Quaternion[4, 13]; var spin = new Vector3[4, 13]; for (int i = 0; i < 4; i++) { j[i] = new Transform[13]; rest[i] = new float[2]; views[i].Probe(j[i], rest[i]); }
            var slides = new List<float>(); var fastSlides = new List<float>(); var jumps = new List<float>(); var weight = new List<float>(); int all = 0, under = 0; int pops = 0; var bare = new Vector3[4, 2]; string ended = "full"; var log = new System.Text.StringBuilder(); var feetLog = new System.Text.StringBuilder("f,p,k,y,slide,v,run,rawy,raw\n"); var sheet = new Texture2D(W * Cols, H * Rows, TextureFormat.RGB24, false); int tile = 0, page = 0; var mine = sim;
            for (int f = 0; f < frames && sim == mine; f++)
            {
                var a = sim.Players[0]; lab.transform.position = a.ViewPos + new Vector3(2.6f, 1.35f, 2.3f); lab.transform.LookAt(a.ViewPos + Vector3.up * .95f); lab.enabled = f % 4 == 0 && page < 12 && sim.Phase != Phase.PreServe; yield return new WaitForEndOfFrame(); if (sim != mine || !j[0][0]) { ended = $"match replaced at frame {f}"; break; }
                if (lab.enabled) { var was = RenderTexture.active; RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, W, H), tile % Cols * W, (Rows - 1 - tile / Cols) * H); RenderTexture.active = was; if (++tile == Cols * Rows) { sheet.Apply(); File.WriteAllBytes(Path.Combine(dir, $"m{page++:00}.jpg"), sheet.EncodeToJPG(88)); tile = 0; } }
                for (int i = 0; i < 4; i++)
                {
                    float ground = views[i].transform.position.y, v = new Vector2(sim.Players[i].Velocity.x, sim.Players[i].Velocity.z).magnitude;
                    for (int k = 0; k < 2; k++) { var p = j[i][k].position; feetLog.AppendLine($"{f},{i},{k},{p.y - ground - rest[i][k]:F3},{new Vector2(p.x - pos[i, k].x, p.z - pos[i, k].z).magnitude * 60:F2},{v:F2},{(sim.Players[i].Swing != Swing.None ? 2 : sim.Players[i].Running ? 1 : 0)},{views[i].RawToe[k].y - ground - rest[i][k]:F3},{new Vector2(views[i].RawToe[k].x - bare[i, k].x, views[i].RawToe[k].z - bare[i, k].z).magnitude * 60:F2}"); bare[i, k] = views[i].RawToe[k]; if (f > 2 && p.y - ground < rest[i][k] + .02f && pos[i, k].y - ground < rest[i][k] + .02f) { float s = new Vector2(p.x - pos[i, k].x, p.z - pos[i, k].z).magnitude * 60; (v > 1.2f ? fastSlides : slides).Add(s); if (p.y - ground < rest[i][k] + .004f && pos[i, k].y - ground < rest[i][k] + .004f) weight.Add(s); } if (f > 2) { all++; if (p.y - ground < rest[i][k] - .015f) under++; } pos[i, k] = p; }
                    for (int k = 2; k < 13; k++) { var q = j[i][k].rotation; var d = q * Quaternion.Inverse(rot[i, k]); d.ToAngleAxis(out float g, out var ax); if (g > 180) g -= 360; var w = f > 1 ? ax * (g * Mathf.Deg2Rad * 60) : Vector3.zero; if (f > 4) { float n = (w - spin[i, k]).magnitude; jumps.Add(n); if (n > 9) { pops++; var q0 = sim.Players[i]; log.AppendLine($"{f} P{i} {j[i][k].name.Substring(j[i][k].name.IndexOf(':') + 1)} {n:F0} swing {q0.Swing} t {q0.SwingTime - MatchSim.ContactTime[(int)q0.Swing]:F2} prep {q0.Prep:F2} v {v:F1} {sim.Phase} {views[i].State}"); } } spin[i, k] = w; rot[i, k] = q; }
                }
                
            }
            slides.Sort(); fastSlides.Sort(); jumps.Sort(); weight.Sort(); float P(List<float> l, float q) => l.Count == 0 ? 0 : l[Mathf.Min(l.Count - 1, (int)(l.Count * q))]; float Mean(List<float> l) { double s = 0; foreach (var x in l) s += x; return (float)(s / Mathf.Max(1, l.Count)); }
            File.WriteAllText(Path.Combine(dir, "motion.txt"), $"foot slide standing, cm/s: mean {Mean(slides) * 100:F1}  95% {P(slides, .95f) * 100:F0}  ({slides.Count})\nfoot slide running, cm/s: mean {Mean(fastSlides) * 100:F1}  95% {P(fastSlides, .95f) * 100:F0}  ({fastSlides.Count})\njoint speed change per frame, rad/s: 99% {P(jumps, .99f):F2}  99.9% {P(jumps, .999f):F2}  max {P(jumps, 1):F1}  sudden {pops}\nshoes with weight on them, cm/s: mean {Mean(weight) * 100:F1}  90% {P(weight, .9f) * 100:F0}  ({weight.Count})   below the turf {100f * under / Mathf.Max(1, all):F1}%\nhits {sim.RallyHits} phase {sim.Phase} {ended}\n");
            File.WriteAllText(Path.Combine(dir, "pops.txt"), log.ToString()); File.WriteAllText(Path.Combine(dir, "feet.csv"), feetLog.ToString()); Application.Quit();
        }
    }
}
