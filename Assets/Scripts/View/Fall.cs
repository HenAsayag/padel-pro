using UnityEngine;

namespace Padel
{
    /// <summary>Shows where the ball will come down: a point on the floor. On the own side it has the colour of the ball, and one thin line closes on it: the moment they meet is the bounce.
    /// On the other side there is only a small pale point.</summary>
    public class Fall : MonoBehaviour
    {
        Transform mark, ring; Material markM, ringM; float show, wave = 9, size = 1, pale = 1; Vector3 at, waveAt; static readonly Color Felt = new Color(.93f, 1f, .22f);
        const float R = .44f, Line = .80f;      // Line: where the ring lies in the shader, as a share of the square

        static Mesh square;
        /// <summary>A flat square on the floor that shows one of the shapes of the effects shader.</summary>
        public static Transform Patch(string n, Transform over, float shape, Material fx, out Material m)
        {
            if (!square) { square = new Mesh { name = "Square", vertices = new[] { new Vector3(-1, 0, -1), new Vector3(-1, 0, 1), new Vector3(1, 0, 1), new Vector3(1, 0, -1) }, uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right }, colors = new[] { Color.white, Color.white, Color.white, Color.white }, triangles = new[] { 0, 1, 2, 0, 2, 3 } }; square.RecalculateBounds(); }
            var g = new GameObject(n); g.transform.SetParent(over, false); g.AddComponent<MeshFilter>().sharedMesh = square; var r = g.AddComponent<MeshRenderer>(); m = r.sharedMaterial = new Material(fx); m.SetFloat("_Shape", shape); m.SetFloat("_Add", 0); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; g.SetActive(false); return g.transform;
        }
        public static Fall Make(Material fx) { var f = new GameObject("Landing").AddComponent<Fall>(); f.mark = Patch("Point", f.transform, 4, fx, out f.markM); f.ring = Patch("Ring", f.transform, 5, fx, out f.ringM); return f;
        }
        public bool On => mark.gameObject.activeSelf; public bool Closing => ring.gameObject.activeSelf && wave >= 1; public Vector3 At => at;

        /// <summary>One picture. left: seconds until the bounce, negative after it.</summary>
        public void Step(bool on, Vector3 where, float left, bool own, float dt)
        {
            on &= left > 0; if (on) { if ((where - at).sqrMagnitude > .04f) show = Mathf.Min(show, .25f); at = where; size = own ? 1 : .66f; pale = own ? 1 : .55f; } show = Mathf.MoveTowards(show, on ? 1 : 0, dt * (on ? 7 : 5)); wave += dt / .42f;
            Put(mark, markM, show > .01f, at, R * size * (1 + .5f * (1 - show)), .055f, own ? Felt : Color.white, show * pale);
            if (wave < 1) { float u = 1 - (1 - wave) * (1 - wave); Put(ring, ringM, true, waveAt, R * size * (1 + 1.7f * u), .045f * (1 - u) + .008f, Color.white, (1 - wave) * .7f * pale); }
            else { float far = Mathf.Clamp01(left / .9f), r = R * size * (1 + 1.9f * far); Put(ring, ringM, on && pale > .9f, at, r, .030f * R * size / r + .006f, Color.white, show * Mathf.Lerp(.85f, .12f, far)); }
        }
        /// <summary>The ball has touched the floor there.</summary>
        public void Bounce(Vector3 p, bool own) { wave = 0; waveAt = p; size = own ? 1 : .66f; pale = own ? 1 : .55f; }
        public void Hide() { show = 0; wave = 9; mark.gameObject.SetActive(false); ring.gameObject.SetActive(false); }
        static void Put(Transform t, Material m, bool on, Vector3 p, float r, float wide, Color c, float a)
        {
            if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on); if (!on) return; t.position = new Vector3(p.x, .014f, p.z); t.localScale = new Vector3(r / Line, 1, r / Line); c.a = a; m.color = c; m.SetFloat("_Edge", wide);
        }
    }
}
