using UnityEngine;

namespace Padel
{
    /// <summary>Shows where the ball will come down: a mark on the floor and a wide ring that closes on it. The moment they meet is the moment of the bounce, and the ring runs outwards again.
    /// On the own side it is large and in the colour of the ball, on the other side small and pale.</summary>
    public class Fall : MonoBehaviour
    {
        Transform mark, ring; Material markM, ringM; float show, wave = 9, size = 1, pale = 1; Vector3 at, waveAt; static readonly Color Felt = new Color(.93f, 1f, .22f);
        const float R = .44f, Line = .80f;      // Line: where the ring lies in the shader, as a share of the square

        public static Fall Make(Material fx)
        {
            var f = new GameObject("Landing").AddComponent<Fall>(); var q = new Mesh { name = "Square", vertices = new[] { new Vector3(-1, 0, -1), new Vector3(-1, 0, 1), new Vector3(1, 0, 1), new Vector3(1, 0, -1) }, uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right }, colors = new[] { Color.white, Color.white, Color.white, Color.white }, triangles = new[] { 0, 1, 2, 0, 2, 3 } }; q.RecalculateBounds();
            Transform T(string n, float shape, out Material m) { var g = new GameObject(n); g.transform.SetParent(f.transform, false); g.AddComponent<MeshFilter>().sharedMesh = q; var r = g.AddComponent<MeshRenderer>(); m = r.sharedMaterial = new Material(fx); m.SetFloat("_Shape", shape); m.SetFloat("_Add", 0); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; g.SetActive(false); return g.transform; }
            f.mark = T("Mark", 4, out f.markM); f.ring = T("Ring", 5, out f.ringM); return f;
        }
        public bool On => mark.gameObject.activeSelf; public bool Closing => ring.gameObject.activeSelf && wave >= 1; public Vector3 At => at;

        /// <summary>One picture. left: seconds until the bounce, negative after it.</summary>
        public void Step(bool on, Vector3 where, float left, bool own, float dt)
        {
            on &= left > 0; if (on) { if ((where - at).sqrMagnitude > .04f) show = Mathf.Min(show, .25f); at = where; size = own ? 1 : .66f; pale = own ? 1 : .55f; } show = Mathf.MoveTowards(show, on ? 1 : 0, dt * (on ? 7 : 5)); wave += dt / .42f;
            Put(mark, markM, show > .01f, at, R * size * (1 + .5f * (1 - show)), .055f, own ? Felt : Color.white, show * pale);
            if (wave < 1) { float u = 1 - (1 - wave) * (1 - wave); Put(ring, ringM, true, waveAt, R * size * (1 + 1.7f * u), .06f * (1 - u) + .01f, Color.white, (1 - wave) * .9f * pale); }
            else { float far = Mathf.Clamp01(left / 1.1f), r = R * size * (1 + 2.7f * far); Put(ring, ringM, on, at, r, .040f * R * size / r + .008f, Color.Lerp(Felt, Color.white, far), show * pale * Mathf.Lerp(.95f, .30f, far)); }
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
