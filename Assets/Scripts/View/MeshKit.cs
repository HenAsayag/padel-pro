using System.Collections.Generic;
using UnityEngine;

namespace Padel
{
    /// <summary>Small mesh builder for scenery. Colour alpha below 1 glows (Prop shader); uv.y is the amount of wind.</summary>
    public class MeshKit
    {
        readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); readonly List<Vector2> uv = new List<Vector2>(); readonly List<Color> c = new List<Color>(); readonly List<int> t = new List<int>();
        public Color Paint = Color.white; public Matrix4x4 At = Matrix4x4.identity; public int Count => v.Count;
        public void Quad(Vector3 a, Vector3 b, Vector3 d, Vector3 e, Vector2 size, Vector4 wind = default)
        {
            int k = v.Count; var q = new[] { a, b, d, e }; var no = At.MultiplyVector(Vector3.Cross(b - a, e - a)).normalized; var u = new[] { Vector2.zero, new Vector2(size.x, 0), size, new Vector2(0, size.y) };
            for (int i = 0; i < 4; i++) { v.Add(At.MultiplyPoint3x4(q[i])); n.Add(no); uv.Add(wind != default ? new Vector2(0, wind[i]) : u[i]); c.Add(Paint); } t.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
        }
        /// <summary>A flat piece that fades out from the edge a-b to the edge e-d.</summary>
        public void Fade(Vector3 a, Vector3 b, Vector3 d, Vector3 e, float dark) { Paint = new Color(0, 0, 0, dark); Quad(a, b, d, e, Vector2.one); var none = new Color(0, 0, 0, 0); c[c.Count - 1] = c[c.Count - 2] = none; }
        /// <summary>Axis-aligned box. metres: uv in metres for the city shader, otherwise uv stays zero (no wind).</summary>
        public void Box(Vector3 mid, Vector3 s, bool metres = false, float yaw = 0)
        {
            var keep = At; At = At * Matrix4x4.TRS(mid, Quaternion.Euler(0, yaw, 0), Vector3.one); var h = s * .5f; Vector2 m(float a, float b) => metres ? new Vector2(a, b) : Vector2.zero;
            Vector3 P(int x, int y, int z) => new Vector3(x * h.x, y * h.y, z * h.z);
            Quad(P(1, -1, -1), P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), m(s.x, s.y)); Quad(P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), m(s.x, s.y));
            Quad(P(1, -1, 1), P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), m(s.z, s.y)); Quad(P(-1, -1, -1), P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), m(s.z, s.y));
            Quad(P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), P(-1, 1, -1), m(s.x, s.z)); At = keep;
        }
        /// <summary>Turned shape: pairs of radius and height.</summary>
        public void Lathe(Vector3 at, int sides, params Vector2[] p)
        {
            for (int j = 0; j < p.Length - 1; j++)
            {
                int k = v.Count; var d = p[j + 1] - p[j]; var nn = new Vector2(d.y, -d.x).normalized;
                for (int i = 0; i <= sides; i++) { float a = i * Mathf.PI * 2 / sides, s = Mathf.Sin(a), co = Mathf.Cos(a); for (int m = 0; m < 2; m++) { var q = p[j + m]; v.Add(At.MultiplyPoint3x4(at + new Vector3(co * q.x, q.y, s * q.x))); n.Add(At.MultiplyVector(new Vector3(co * nn.x, nn.y, s * nn.x)).normalized); uv.Add(Vector2.zero); c.Add(Paint); } }
                for (int i = 0; i < sides; i++) { int a = k + i * 2; t.AddRange(new[] { a, a + 1, a + 3, a, a + 3, a + 2 }); }
            }
        }
        public void Tube(Vector3[] path, float r0, float r1, int sides, float wind0 = 0, float wind1 = 0)
        {
            int k = v.Count; for (int j = 0; j < path.Length; j++)
            {
                float f = j / (path.Length - 1f); var dir = (path[Mathf.Min(j + 1, path.Length - 1)] - path[Mathf.Max(j - 1, 0)]).normalized; var s = Vector3.Cross(dir, Mathf.Abs(dir.y) > .9f ? Vector3.right : Vector3.up).normalized; var w = Vector3.Cross(s, dir);
                for (int i = 0; i <= sides; i++) { float a = i * Mathf.PI * 2 / sides; var o = s * Mathf.Cos(a) + w * Mathf.Sin(a); v.Add(At.MultiplyPoint3x4(path[j] + o * Mathf.Lerp(r0, r1, f))); n.Add(At.MultiplyVector(o)); uv.Add(new Vector2(0, Mathf.Lerp(wind0, wind1, f))); c.Add(Paint); }
            }
            int q = sides + 1; for (int j = 0; j < path.Length - 1; j++) for (int i = 0; i < sides; i++) { int a = k + j * q + i; t.AddRange(new[] { a, a + q + 1, a + 1, a, a + q, a + q + 1 }); }
        }
        public Mesh Build(string name)
        {
            var m = new Mesh { name = name, indexFormat = v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateBounds(); return m;
        }
        public GameObject Object(string name, Transform parent, Material mat, bool shadows = true)
        {
            var g = new GameObject(name); g.transform.SetParent(parent, false); g.AddComponent<MeshFilter>().sharedMesh = Build(name); var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off; return g;
        }

        // ---- ready-made pieces
        public void Palm(Vector3 at, float height, float lean, System.Random r)
        {
            float R(float a, float b) => a + (b - a) * (float)r.NextDouble(); float dir = R(0, 6.28f); var top = at + new Vector3(Mathf.Cos(dir) * lean, height, Mathf.Sin(dir) * lean); var path = new Vector3[9];
            for (int i = 0; i < 9; i++) { float f = i / 8f; path[i] = Vector3.Lerp(at, top, f); path[i].x = Mathf.Lerp(at.x, top.x, f * f); path[i].z = Mathf.Lerp(at.z, top.z, f * f); }
            Paint = new Color(.36f, .27f, .19f); Tube(path, .19f, .12f, 9, 0, .06f); for (int i = 1; i < 26; i++) { float f = i / 26f; var p = Vector3.Lerp(at, top, f); p.x = Mathf.Lerp(at.x, top.x, f * f); p.z = Mathf.Lerp(at.z, top.z, f * f); float w = Mathf.Lerp(.215f, .135f, f); Paint = new Color(.27f, .20f, .14f); Lathe(p, 9, new Vector2(w * .9f, -.05f), new Vector2(w, .02f), new Vector2(w * .85f, .03f)); }
            int fronds = 20; for (int k = 0; k < fronds; k++)
            {
                float a = k * 2.399f + R(-.2f, .2f), up = Mathf.Lerp(1.15f, -.35f, k / (float)fronds) + R(-.12f, .12f), len = R(2.1f, 2.8f); var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var side = new Vector3(-d.z, 0, d.x); var g = Color.Lerp(new Color(.13f, .27f, .09f), new Color(.30f, .38f, .13f), R(0, 1)); if (k > fronds - 4) g = new Color(.42f, .34f, .17f); Vector3 q = top; const int seg = 13; var prev = q;
                for (int i = 0; i < seg; i++)
                {
                    float f = (i + 1f) / seg; float tilt = up - f * f * 1.9f; var step = (d * Mathf.Cos(tilt) + Vector3.up * Mathf.Sin(tilt)) * (len / seg); q = prev + step; float w = .62f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(f * .86f + .10f)); Paint = g * R(.85f, 1.15f); Paint.a = 1;
                    for (int s = -1; s <= 1; s += 2) { var tip = prev + step * 1.9f + side * (s * w) - Vector3.up * (.18f + w * .42f); float w0 = .1f + .5f * f, w1 = w0 + .25f; Quad(prev, q, tip, tip, Vector2.one, new Vector4(w0, w0, w1, w1)); }
                    prev = q;
                }
            }
        }
        public void Umbrella(Vector3 at, float r, Color col)
        {
            Paint = new Color(.85f, .82f, .76f); Lathe(at, 8, new Vector2(.03f, 0), new Vector2(.03f, 2.35f)); for (int i = 0; i < 8; i++) { Paint = i % 2 == 0 ? col : new Color(.94f, .92f, .87f); float a = i * Mathf.PI / 4, b = a + Mathf.PI / 4; var top = at + Vector3.up * 2.55f; var p = at + new Vector3(Mathf.Cos(a) * r, 2.05f, Mathf.Sin(a) * r); var q = at + new Vector3(Mathf.Cos(b) * r, 2.05f, Mathf.Sin(b) * r); Quad(p, top, top, q, Vector2.zero); Quad(p, q, q + Vector3.down * .16f, p + Vector3.down * .16f, Vector2.zero); }
        }
        public void Lounger(Vector3 at, float yaw, Color cloth)
        {
            var keep = At; At = At * Matrix4x4.TRS(at, Quaternion.Euler(0, yaw, 0), Vector3.one); Paint = new Color(.55f, .38f, .22f); Box(new Vector3(0, .24f, 0), new Vector3(.66f, .06f, 1.3f)); foreach (var x in new[] { -.28f, .28f }) foreach (var z in new[] { -.55f, .55f }) Box(new Vector3(x, .11f, z), new Vector3(.06f, .22f, .06f)); Paint = cloth; Box(new Vector3(0, .31f, 0), new Vector3(.60f, .08f, 1.28f)); At = At * Matrix4x4.TRS(new Vector3(0, .30f, .62f), Quaternion.Euler(-48, 0, 0), Vector3.one); Box(new Vector3(0, .02f, .34f), new Vector3(.60f, .08f, .74f)); At = keep;
        }
        public void Planter(Vector3 at, Vector3 s, System.Random r)
        {
            Paint = new Color(.78f, .74f, .68f); Box(at + Vector3.up * s.y * .5f, s); float R(float a, float b) => a + (b - a) * (float)r.NextDouble(); int k = Mathf.RoundToInt(s.x * s.z * 46 + 10);
            for (int i = 0; i < k; i++) { var p = at + new Vector3(R(-.5f, .5f) * s.x * .9f, s.y, R(-.5f, .5f) * s.z * .9f); float a = R(0, 6.28f), h = R(.25f, .75f); var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var w = new Vector3(-d.z, 0, d.x) * R(.04f, .09f); Paint = Color.Lerp(new Color(.10f, .24f, .08f), new Color(.34f, .42f, .16f), R(0, 1)); if (R(0, 1) < .10f) Paint = new Color(.75f, .16f, .38f); Quad(p - w, p + w, p + w * .6f + d * h * .4f + Vector3.up * h * .7f, p - w * .6f + d * h * .4f + Vector3.up * h * .7f, Vector2.one, new Vector4(0.001f, 0, .12f, .12f)); }
        }
    }
}
