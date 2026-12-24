using UnityEngine;

namespace Padel
{
    /// <summary>Small life in the background of a venue: dust in the light, warm motes at sunset, sea birds in the sky.</summary>
    public class Life : MonoBehaviour
    {
        struct Bird { public float r, h, speed, phase, beat; public Vector3 mid; }
        Bird[] birds; Mesh flock; Vector3[] v; ParticleSystem air;
        public static void Fill(Transform root, int venue, Material fx)
        {
            var g = new GameObject("Life"); g.transform.SetParent(root, false); var l = g.AddComponent<Life>(); l.Motes(venue, fx); if (venue != Venue.Arena) l.Flock(venue, fx);
        }
        void Motes(int venue, Material fx)
        {
            var m = new Material(fx); m.SetFloat("_Shape", 0); m.SetFloat("_Add", 1); air = new GameObject("Motes").AddComponent<ParticleSystem>(); air.transform.SetParent(transform, false); air.transform.localPosition = new Vector3(0, 4, 0); air.Stop(); var a = air.main; a.loop = true; a.prewarm = true; a.startLifetime = new ParticleSystem.MinMaxCurve(8, 15); a.startSpeed = 0; a.maxParticles = Profile.Slim ? 90 : 260; a.simulationSpace = ParticleSystemSimulationSpace.Local;
            a.startSize = venue == Venue.Arena ? new ParticleSystem.MinMaxCurve(.015f, .045f) : new ParticleSystem.MinMaxCurve(.02f, .06f); a.startColor = venue == Venue.Arena ? new Color(.75f, .85f, 1, .30f) : venue == Venue.Roof ? new Color(1, .72f, .38f, .42f) : new Color(1, .97f, .88f, .16f);
            var e = air.emission; e.rateOverTime = Profile.Slim ? 7 : 20; var s = air.shape; s.enabled = true; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(26, 8, 30); var n = air.noise; n.enabled = !Profile.Slim; n.strength = .22f; n.frequency = .18f; n.scrollSpeed = .1f; var c = air.colorOverLifetime; c.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .3f), new GradientAlphaKey(1, .7f), new GradientAlphaKey(0, 1) }); c.color = gr;
            var r = air.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; air.Play();
        }
        void Flock(int venue, Material fx)
        {
            var r = new System.Random(5 + venue); float R(float a, float b) => a + (b - a) * (float)r.NextDouble(); birds = new Bird[venue == Venue.Beach ? 16 : 11]; for (int i = 0; i < birds.Length; i++) birds[i] = new Bird { mid = new Vector3(R(-30, 30), 0, R(50, 120)), r = R(18, 46), h = R(venue == Venue.Beach ? 15 : 12, 34), speed = R(.10f, .19f) * (r.Next(2) * 2 - 1), phase = R(0, 6.28f), beat = R(5, 8) };
            int n = birds.Length; v = new Vector3[n * 8]; var c = new Color[n * 8]; var t = new int[n * 12]; for (int i = 0; i < c.Length; i++) c[i] = venue == Venue.Beach ? new Color(.93f, .95f, .97f, 1) : new Color(.12f, .09f, .13f, 1); for (int i = 0; i < n * 2; i++) { int a = i * 4, b = i * 6; t[b] = a; t[b + 1] = a + 1; t[b + 2] = a + 2; t[b + 3] = a; t[b + 4] = a + 2; t[b + 5] = a + 3; }
            flock = new Mesh { name = "Birds" }; flock.MarkDynamic(); flock.vertices = v; flock.colors = c; flock.uv = new Vector2[n * 8]; flock.triangles = t; flock.bounds = new Bounds(new Vector3(0, 25, 80), Vector3.one * 260); var g = new GameObject("Birds"); g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = flock; var m = new Material(fx); m.SetFloat("_Shape", 2); m.SetFloat("_Add", 0); var q = g.AddComponent<MeshRenderer>(); q.sharedMaterial = m; q.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        void Update()
        {
            if (birds == null) return; float t = Time.time;
            for (int i = 0; i < birds.Length; i++)
            {
                var b = birds[i]; float a = b.phase + t * b.speed; var p = b.mid + new Vector3(Mathf.Cos(a) * b.r, b.h + Mathf.Sin(t * .3f + b.phase) * 1.5f, Mathf.Sin(a) * b.r); var f = new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a)) * Mathf.Sign(b.speed); var s = Vector3.Cross(Vector3.up, f);
                float glide = Mathf.Clamp01(Mathf.Sin(t * .5f + b.phase * 3) * 2 + .6f), w = Mathf.Lerp(.22f, Mathf.Sin(t * b.beat + b.phase) * .55f, glide);      // some beats, then a glide
                for (int k = 0; k < 2; k++) { int q = (i * 2 + k) * 4; var o = s * (k == 0 ? -1 : 1); var elbow = p + o * .55f + Vector3.up * (w * .55f); var tip = p + o * 1.15f + Vector3.up * (w * .75f) - f * .25f; v[q] = p + f * .22f; v[q + 1] = p - f * .22f; v[q + 2] = elbow - f * .12f; v[q + 3] = tip; }
            }
            flock.vertices = v;
        }
    }
}
