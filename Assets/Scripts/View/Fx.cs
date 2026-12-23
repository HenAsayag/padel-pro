using UnityEngine;

namespace Padel
{
    /// <summary>Sand puffs, hit sparks, rings on the glass, racket streaks and confetti.</summary>
    public class Fx : MonoBehaviour
    {
        ParticleSystem dust, spark, ring, paper; readonly TrailRenderer[] swish = new TrailRenderer[4]; Material solid; float rain; Vector3 rainAt;
        ParticleSystem Make(string n, Material m, float gravity, float drag, ParticleSystemRenderMode mode, int max)
        {
            var g = new GameObject(n); g.transform.SetParent(transform); var p = g.AddComponent<ParticleSystem>(); p.Stop(); var a = p.main; a.playOnAwake = false; a.loop = false; a.simulationSpace = ParticleSystemSimulationSpace.World; a.maxParticles = max; a.gravityModifier = gravity; a.startSpeed = 0; var e = p.emission; e.enabled = false; var s = p.shape; s.enabled = false;
            if (drag > 0) { var l = p.limitVelocityOverLifetime; l.enabled = true; l.drag = drag; l.limit = 100; } var c = p.colorOverLifetime; c.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(.75f, .5f), new GradientAlphaKey(0, 1) }); c.color = gr;
            var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = m; r.renderMode = mode; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return p;
        }
        static void Grow(ParticleSystem p, float a, float b) { var s = p.sizeOverLifetime; s.enabled = true; s.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, a, 1, b)); }
        public void Build(Material fx)
        {
            Material M(float shape, float add) { var m = new Material(fx); m.SetFloat("_Shape", shape); m.SetFloat("_Add", add); return m; } solid = M(2, 0);
            dust = Make("Dust", M(0, 0), .12f, 3, ParticleSystemRenderMode.Billboard, 200); Grow(dust, .35f, 1); spark = Make("Sparks", M(0, .8f), .4f, 4, ParticleSystemRenderMode.Stretch, 200); var sr = spark.GetComponent<ParticleSystemRenderer>(); sr.lengthScale = 1.5f; sr.velocityScale = .05f;
            ring = Make("Rings", M(1, .6f), 0, 0, ParticleSystemRenderMode.Mesh, 24); Grow(ring, .15f, 1); var q = new Mesh { vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(.5f, -.5f), new Vector3(.5f, .5f), new Vector3(-.5f, .5f) }, uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up }, triangles = new[] { 0, 1, 2, 0, 2, 3 } }; q.RecalculateNormals(); var rr = ring.GetComponent<ParticleSystemRenderer>(); rr.mesh = q; rr.alignment = ParticleSystemRenderSpace.World;
            paper = Make("Confetti", solid, .22f, 1.6f, ParticleSystemRenderMode.Mesh, 900); var pr = paper.GetComponent<ParticleSystemRenderer>(); pr.mesh = q; pr.alignment = ParticleSystemRenderSpace.World; var ro = paper.rotationOverLifetime; ro.enabled = true; ro.separateAxes = true; ro.x = new ParticleSystem.MinMaxCurve(-7, 7); ro.y = new ParticleSystem.MinMaxCurve(-5, 5); ro.z = new ParticleSystem.MinMaxCurve(-3, 3); var no = paper.noise; no.enabled = true; no.strength = .5f; no.frequency = .4f;
        }
        static Vector3 Rnd(float r) => Random.insideUnitSphere * r;
        public void Bounce(Vector3 p, float speed, Color c)
        {
            float k = Mathf.InverseLerp(3, 22, speed); int n = 3 + (int)(k * 9); for (int i = 0; i < n; i++) { var v = Rnd(.5f + k * 1.4f); v.y = Mathf.Abs(v.y) * .8f + .2f; dust.Emit(new ParticleSystem.EmitParams { position = p + Vector3.up * .03f, velocity = v, startSize = Random.Range(.10f, .20f) + k * .20f, startLifetime = Random.Range(.25f, .55f), startColor = new Color(c.r, c.g, c.b, .16f + .20f * k) }, 1); }
        }
        public void Hit(Vector3 p, Vector3 dir, bool big)
        {
            int n = big ? 20 : 7; dir.Normalize(); for (int i = 0; i < n; i++) spark.Emit(new ParticleSystem.EmitParams { position = p, velocity = dir * Random.Range(1, big ? 9f : 4f) + Rnd(big ? 4 : 2), startSize = Random.Range(.02f, .045f), startLifetime = Random.Range(.10f, .28f), startColor = new Color(1, .95f, .55f, .9f) }, 1);
            Ring(p, dir, big ? 1.5f : .7f, big ? .28f : .18f, new Color(1, 1, .8f, big ? .55f : .28f));
        }
        void Ring(Vector3 p, Vector3 normal, float size, float life, Color c) => ring.Emit(new ParticleSystem.EmitParams { position = p, startSize = size, startLifetime = life, startColor = c, rotation3D = Quaternion.LookRotation(normal).eulerAngles }, 1);
        public void Glass(Vector3 p, float speed) { bool back = Mathf.Abs(p.z) > 9.7f; Ring(p, back ? Vector3.forward : Vector3.right, .5f + speed * .05f, .45f, new Color(.8f, .93f, 1, .32f)); }
        public void Confetti(Vector3 at, float seconds) { rain = seconds; rainAt = at; }
        static readonly Color[] Paper = { new Color(.84f, .95f, .18f), new Color(1, .42f, .28f), new Color(.2f, .7f, 1), new Color(1, 1, 1), new Color(1, .78f, .2f), new Color(.95f, .3f, .6f) };

        /// <summary>A pale streak behind the racket around the moment of contact.</summary>
        public void Swish(int i, Transform racket, bool on)
        {
            if (!swish[i] || swish[i].transform.parent != racket) { if (swish[i]) Destroy(swish[i].gameObject); var g = new GameObject("Streak"); g.transform.SetParent(racket, false); g.transform.localPosition = new Vector3(0, .36f, 0); var t = swish[i] = g.AddComponent<TrailRenderer>(); t.time = .10f; t.startWidth = .20f; t.endWidth = .02f; t.sharedMaterial = solid; t.startColor = new Color(1, 1, 1, .20f); t.endColor = new Color(1, 1, 1, 0); t.minVertexDistance = .03f; t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            if (on && !swish[i].emitting) swish[i].Clear(); swish[i].emitting = on;
        }
        void Update()
        {
            if (rain <= 0) return; rain -= Time.deltaTime; int n = Mathf.CeilToInt(150 * Time.deltaTime);
            for (int i = 0; i < n; i++) paper.Emit(new ParticleSystem.EmitParams { position = rainAt + new Vector3(Random.Range(-4f, 4f), Random.Range(4.2f, 5.2f), Random.Range(-1.5f, 4f)), velocity = Rnd(.8f), startSize3D = new Vector3(.045f, .085f, 1) * Random.Range(.8f, 1.3f), startLifetime = 5.5f, startColor = Paper[Random.Range(0, 6)], rotation3D = Rnd(180) }, 1);
        }
        public void Stop() { rain = 0; paper.Clear(); }
    }
}
