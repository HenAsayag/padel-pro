using UnityEngine;

namespace Padel
{
    /// <summary>Soft dark patches under the shoes and the body, so a player stands on the floor and does not float over it. One small mesh per player, on every device.</summary>
    [DefaultExecutionOrder(200)]
    public class Footing : MonoBehaviour
    {
        /// <summary>The effects material, set by the venue.</summary>
        public static Material Fx;
        static Material dark; Transform[] foot; Transform hips; Mesh mesh; GameObject patch; readonly Vector3[] v = new Vector3[12]; readonly Color[] c = new Color[12];
        const float Floor = .011f;

        public void Set(Transform footL, Transform toeL, Transform footR, Transform toeR, Transform middle)
        {
            foot = new[] { footL, toeL, footR, toeR }; hips = middle; if (!Fx) return; if (!dark) { dark = new Material(Fx) { name = "Contact shade", renderQueue = Fx.renderQueue - 6 }; dark.SetFloat("_Shape", 0); dark.SetFloat("_Add", 0); dark.color = Color.white; }
            var uv = new Vector2[12]; var t = new int[18]; for (int k = 0; k < 3; k++) { int a = k * 4, b = k * 6; uv[a] = Vector2.zero; uv[a + 1] = Vector2.up; uv[a + 2] = Vector2.one; uv[a + 3] = Vector2.right; t[b] = a; t[b + 1] = a + 1; t[b + 2] = a + 2; t[b + 3] = a; t[b + 4] = a + 2; t[b + 5] = a + 3; }
            mesh = new Mesh { name = "Contact" }; mesh.MarkDynamic(); mesh.vertices = v; mesh.uv = uv; mesh.colors = c; mesh.triangles = t; mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 90);
            patch = new GameObject("Contact shade"); patch.AddComponent<MeshFilter>().sharedMesh = mesh; var r = patch.AddComponent<MeshRenderer>(); r.sharedMaterial = dark; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        }
        void Put(int k, Vector3 at, Vector3 along, float half, float wide, float a)
        {
            var s = new Vector3(along.z, 0, -along.x) * wide; along *= half; at.y = Floor; int i = k * 4; v[i] = at - s - along; v[i + 1] = at - s + along; v[i + 2] = at + s + along; v[i + 3] = at + s - along; var q = new Color(0, 0, 0, a); c[i] = c[i + 1] = c[i + 2] = c[i + 3] = q;
        }
        void LateUpdate()
        {
            if (!patch) return; float most = Profile.Slim ? 1 : .72f; bool near = hips.position.y < 6; if (patch.activeSelf != near) patch.SetActive(near); if (!near) return;      // the portraits are taken high above the court
            for (int k = 0; k < 2; k++)
            {
                Vector3 h = foot[k * 2].position, t = foot[k * 2 + 1].position, d = t - h; d.y = 0; d = d.sqrMagnitude > 1e-5f ? d.normalized : Vector3.forward; float up = Mathf.Max(0, Mathf.Min(h.y - .10f, t.y - .03f)), low = Mathf.Clamp01(1 - up / .34f);
                Put(k, Vector3.Lerp(h, t, .55f), d, .27f + up * .3f, .155f + up * .3f, .74f * most * low * low);
            }
            var m = (foot[0].position + foot[2].position) * .3f + hips.position * .4f; Put(2, m, Vector3.forward, .62f, .62f, .34f * most * Mathf.Clamp01(1.35f - hips.position.y * .35f)); mesh.vertices = v; mesh.colors = c;
        }
        void OnEnable() { if (patch) patch.SetActive(true); }
        void OnDisable() { if (patch) patch.SetActive(false); }
        void OnDestroy() { if (patch) Destroy(patch); if (mesh) Destroy(mesh); }
    }
}
