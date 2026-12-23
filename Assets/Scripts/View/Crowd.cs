using UnityEngine;

namespace Padel
{
    /// <summary>Spectators on the stands: camera-facing sprites that sit, clap and jump up.</summary>
    public class Crowd : MonoBehaviour
    {
        public Material material;
        public const float Shift = 5.4f;      // the stands leave room for running out through the doors
        const int Cols = 8, Frames = 6; const float W = 1.54f, H = 2.05f, Cell = 341f / 2048f;
        struct Fan { public Vector3 pos; public int look; public float seed, eager, size; }
        Fan[] fans; Vector3[] v; Vector2[] uv; Mesh mesh; float excite, clapFor;

        void Awake()
        {
            var r = new System.Random(4); var l = new System.Collections.Generic.List<Fan>(); float R() => (float)r.NextDouble();
            for (int s = -1; s <= 1; s += 2) for (int k = 0; k < 4; k++) for (int j = 0; j < 36; j++)
                if (R() < .74f) l.Add(new Fan { pos = new Vector3(s * (Shift + 7.6f + k * .8f + .42f), .35f + .38f * k - .13f, -9.2f + j * .52f + .22f), look = r.Next(Cols), seed = R() * 10, eager = R(), size = .93f + R() * .12f });
            fans = l.ToArray(); int n = fans.Length; v = new Vector3[n * 4]; uv = new Vector2[n * 4]; var t = new int[n * 6]; var c = new Color[n * 4];
            for (int i = 0; i < n; i++) { int a = i * 4, b = i * 6; t[b] = a; t[b + 1] = a + 1; t[b + 2] = a + 2; t[b + 3] = a; t[b + 4] = a + 2; t[b + 5] = a + 3; }
            mesh = new Mesh { name = "Crowd" }; mesh.MarkDynamic(); mesh.vertices = v; mesh.uv = uv; mesh.triangles = t; mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 60);
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh; var m = gameObject.AddComponent<MeshRenderer>(); m.sharedMaterial = material; m.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        /// <summary>power 0..1: from polite applause to everybody on their feet.</summary>
        public void React(float power) { excite = Mathf.Max(excite, power); clapFor = 1.8f + power * 2.2f; }

        public void Tick(float dt, Camera cam)
        {
            clapFor -= dt; if (clapFor < 0) excite = Mathf.MoveTowards(excite, 0, dt * .9f); var cp = cam.transform.position; var right = cam.transform.right; float t = Time.time;
            for (int i = 0; i < fans.Length; i++)
            {
                ref var f = ref fans[i]; int frame = Mathf.Repeat(t * .23f + f.seed, 1) < .5f ? 0 : 1; float bob = 0;
                if (excite > f.eager * .9f + .05f)
                {
                    bool up = excite > .55f + f.eager * .4f; float beat = Mathf.Repeat(t * (up ? 2.6f : 4.2f) + f.seed, 1); frame = (up ? 4 : 2) + (beat < .5f ? 0 : 1); if (up) bob = Mathf.Abs(Mathf.Sin(beat * Mathf.PI)) * .10f;
                }
                var d = f.pos - cp; d.y = 0; var side = Vector3.Cross(Vector3.up, d.normalized) * (W * .5f * f.size); bool flip = -Mathf.Sign(f.pos.x) * right.x < 0;
                int a = i * 4; var p = f.pos + Vector3.up * bob; var h = Vector3.up * (H * f.size); v[a] = p - side; v[a + 1] = p - side + h; v[a + 2] = p + side + h; v[a + 3] = p + side;
                float u0 = f.look / (float)Cols + .002f, u1 = u0 + 1f / Cols - .004f, y1 = 1 - frame * Cell - .001f, y0 = y1 - 339f / 2048f; if (flip) (u0, u1) = (u1, u0);
                uv[a] = new Vector2(u0, y0); uv[a + 1] = new Vector2(u0, y1); uv[a + 2] = new Vector2(u1, y1); uv[a + 3] = new Vector2(u1, y0);
            }
            mesh.vertices = v; mesh.uv = uv;
        }
    }
}
