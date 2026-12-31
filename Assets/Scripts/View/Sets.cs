using UnityEngine;
using Random = System.Random;

namespace Padel
{
    /// <summary>Buildings and furniture around the courts, put together from simple solids: bars, cabanas, the lifeguard tower, sofas, hotels and rocks. The front of every piece looks towards -z.</summary>
    public static class Sets
    {
        static Color C(float r, float g, float b, float a = 1) => new Color(r, g, b, a);
        public static readonly Color Teak = C(.40f, .255f, .155f), Dark = C(.115f, .085f, .070f), Cream = C(.90f, .865f, .79f), Coral = C(.88f, .33f, .22f), Teal = C(.07f, .40f, .46f), Iron = C(.085f, .09f, .105f);
        static Matrix4x4 Set(MeshKit k, Vector3 at, float yaw) { var keep = k.At; k.At = k.At * Matrix4x4.TRS(at, Quaternion.Euler(0, yaw, 0), Vector3.one); return keep; }
        static void Tilt(MeshKit k, Vector3 at, Vector3 turn, Vector3 size) { var keep = k.At; k.At = k.At * Matrix4x4.TRS(at, Quaternion.Euler(turn), Vector3.one); k.Box(Vector3.zero, size); k.At = keep; }

        /// <summary>A bar under a flat roof: counter with slats, shelves with bottles, stools and warm lamps.</summary>
        public static void Bar(MeshKit k, Vector3 at, float yaw, Color wall, Random r, float w = 9, float d = 4.6f)
        {
            var keep = Set(k, at, yaw); float f = -d * .5f, b = d * .5f; k.Paint = Teak * .8f; k.Box(new Vector3(0, .05f, 0), new Vector3(w + .8f, .14f, d + 1.6f)); k.Paint = wall; k.Box(new Vector3(0, 1.55f, b), new Vector3(w, 3.1f, .18f)); foreach (int s in new[] { -1, 1 }) k.Box(new Vector3(s * (w * .5f - .09f), 1.55f, b - .8f), new Vector3(.18f, 3.1f, 1.6f));
            for (int q = 0; q < 3; q++)
            {
                float y = 1.35f + q * .50f; k.Paint = Teak; k.Box(new Vector3(0, y, b - .26f), new Vector3(w * .84f, .05f, .32f)); k.Paint = C(1, .72f, .38f, .45f); k.Box(new Vector3(0, y - .035f, b - .12f), new Vector3(w * .82f, .02f, .02f));
                for (int i = 0; i < 20; i++) { float x = (-.5f + (i + .5f) / 20) * w * .80f + (float)r.NextDouble() * .08f, h = .20f + (float)r.NextDouble() * .12f; var glass = new[] { C(.10f, .30f, .16f), C(.42f, .20f, .06f), C(.62f, .56f, .44f), C(.12f, .22f, .36f), C(.50f, .10f, .08f) }[r.Next(5)]; k.Paint = glass; k.Lathe(new Vector3(x, y + .025f, b - .26f), 6, new Vector2(.042f, 0), new Vector2(.042f, h * .62f), new Vector2(.014f, h * .78f), new Vector2(.014f, h)); }
            }
            // counter
            k.Paint = Dark; k.Box(new Vector3(0, .58f, f + .45f), new Vector3(w * .92f, 1.04f, .55f)); int n = Mathf.RoundToInt(w * .92f / .17f); k.Paint = Teak; for (int i = 0; i < n; i++) k.Box(new Vector3((-.5f + (i + .5f) / n) * w * .92f, .58f, f + .15f), new Vector3(.095f, 1.0f, .05f)); k.Paint = Cream; k.Box(new Vector3(0, 1.13f, f + .40f), new Vector3(w * .96f, .07f, .82f)); k.Paint = C(1, .70f, .36f, .3f); k.Box(new Vector3(0, 1.075f, f + .06f), new Vector3(w * .92f, .02f, .02f));
            for (int i = 0; i < 6; i++) { var p = new Vector3((-.5f + (i + .5f) / 6) * w * .86f, .12f, f - .45f); k.Paint = Iron; k.Lathe(p, 8, new Vector2(.20f, 0), new Vector2(.19f, .03f), new Vector2(.022f, .05f), new Vector2(.022f, .68f)); k.Paint = i % 2 == 0 ? Coral : Teak; k.Lathe(p, 12, new Vector2(.10f, .68f), new Vector2(.19f, .70f), new Vector2(.20f, .75f), new Vector2(0, .77f)); }
            // roof with a wooden edge, posts and lamps
            k.Paint = Iron; foreach (int s in new[] { -1, 1 }) k.Box(new Vector3(s * (w * .5f + .15f), 1.6f, f - .35f), new Vector3(.12f, 3.2f, .12f)); k.Paint = Cream; k.Box(new Vector3(0, 3.27f, -.15f), new Vector3(w + 1.2f, .10f, d + 1.7f)); k.Paint = Teak; k.Box(new Vector3(0, 3.24f, f - 1.02f), new Vector3(w + 1.3f, .34f, .07f)); foreach (int s in new[] { -1, 1 }) k.Box(new Vector3(s * (w * .5f + .62f), 3.24f, -.15f), new Vector3(.07f, .34f, d + 1.8f)); n = Mathf.RoundToInt(w / .5f); k.Paint = Teak * .7f; for (int i = 0; i <= n; i++) k.Box(new Vector3((-.5f + i / (float)n) * w, 3.17f, -.15f), new Vector3(.07f, .10f, d + 1.5f));
            for (int i = 0; i < 5; i++) { var p = new Vector3((-.5f + (i + .5f) / 5) * w * .9f, 0, f + .42f); k.Paint = Iron; k.Box(p + Vector3.up * 2.85f, new Vector3(.012f, .6f, .012f)); k.Lathe(p, 10, new Vector2(.17f, 2.38f), new Vector2(.13f, 2.52f), new Vector2(.02f, 2.58f)); k.Paint = C(1, .74f, .40f, .05f); k.Lathe(p, 8, new Vector2(.01f, 2.32f), new Vector2(.075f, 2.38f), new Vector2(.03f, 2.46f)); } k.At = keep;
        }
        /// <summary>White posts, a cloth roof and gathered curtains around a day bed.</summary>
        public static void Cabana(MeshKit k, Vector3 at, float yaw, Color cushion)
        {
            var keep = Set(k, at, yaw); const float h = 1.35f; k.Paint = Cream; foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) { k.Box(new Vector3(x * h, 1.25f, z * h), new Vector3(.09f, 2.5f, .09f)); k.Lathe(new Vector3(x * (h - .13f), 0, z * (h - .13f)), 9, new Vector2(.17f, .10f), new Vector2(.12f, .7f), new Vector2(.065f, 1.15f), new Vector2(.12f, 1.6f), new Vector2(.19f, 2.42f)); }
            k.Box(new Vector3(0, 2.55f, 0), new Vector3(2.95f, .06f, 2.95f)); foreach (int s in new[] { -1, 1 }) { k.Box(new Vector3(0, 2.42f, s * 1.46f), new Vector3(2.95f, .26f, .03f)); k.Box(new Vector3(s * 1.46f, 2.42f, 0), new Vector3(.03f, .26f, 2.95f)); } k.Lathe(new Vector3(0, 2.57f, 0), 4, new Vector2(1.9f, 0), new Vector2(.02f, .50f));
            k.Paint = Teak; k.Box(new Vector3(0, .24f, .1f), new Vector3(2.1f, .30f, 1.9f)); k.Paint = Cream; k.Box(new Vector3(0, .48f, .1f), new Vector3(2.02f, .20f, 1.82f)); k.Paint = cushion; for (int i = -1; i <= 1; i++) Tilt(k, new Vector3(i * .62f, .76f, .84f), new Vector3(-18, 0, 0), new Vector3(.54f, .40f, .14f)); k.At = keep;
        }
        /// <summary>The lifeguard's hut on legs, with a ramp, a railing and a flag.</summary>
        public static void Lifeguard(MeshKit k, Vector3 at, float yaw, Color col)
        {
            var keep = Set(k, at, yaw); k.Paint = Cream; foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) k.Tube(new[] { new Vector3(x * 1.35f, 0, z * 1.25f), new Vector3(x * 1.05f, 1.75f, z * .95f) }, .075f, .075f, 6); foreach (int x in new[] { -1, 1 }) { k.Tube(new[] { new Vector3(x * 1.28f, .35f, -1.18f), new Vector3(x * 1.10f, 1.5f, 1.0f) }, .035f, .035f, 5); k.Tube(new[] { new Vector3(x * 1.28f, .35f, 1.18f), new Vector3(x * 1.10f, 1.5f, -1.0f) }, .035f, .035f, 5); }
            k.Paint = Teak; k.Box(new Vector3(0, 1.80f, -.1f), new Vector3(3.1f, .12f, 3.0f)); k.Paint = C(.93f, .92f, .88f); k.Box(new Vector3(0, 2.90f, .35f), new Vector3(2.2f, 2.1f, 1.8f)); k.Paint = col; k.Box(new Vector3(0, 2.18f, .35f), new Vector3(2.25f, .62f, 1.85f)); k.Box(new Vector3(0, 3.62f, .35f), new Vector3(2.25f, .16f, 1.85f)); for (int i = 0; i < 9; i++) { k.Paint = C(.80f, .79f, .74f); k.Box(new Vector3(-1.0f + i * .25f, 3.0f, -.56f), new Vector3(.015f, 1.1f, .01f)); }
            k.Paint = C(.05f, .09f, .12f); k.Box(new Vector3(.32f, 3.0f, -.565f), new Vector3(1.2f, .66f, .03f)); foreach (int s in new[] { -1, 1 }) k.Box(new Vector3(s * 1.105f, 3.0f, .35f), new Vector3(.03f, .60f, .95f)); k.Paint = Cream; k.Box(new Vector3(.32f, 2.64f, -.62f), new Vector3(1.36f, .05f, .14f)); k.Paint = col; Tilt(k, new Vector3(0, 4.02f, .1f), new Vector3(-7, 0, 0), new Vector3(3.0f, .10f, 2.9f));
            k.Paint = Cream; foreach (int s in new[] { -1, 1 }) { for (int i = 0; i < 4; i++) k.Box(new Vector3(s * 1.5f, 2.3f, -1.5f + i * .93f), new Vector3(.05f, .95f, .05f)); k.Box(new Vector3(s * 1.5f, 2.78f, -.1f), new Vector3(.07f, .06f, 2.95f)); k.Box(new Vector3(s * 1.5f, 2.35f, -.1f), new Vector3(.04f, .04f, 2.95f)); } k.Box(new Vector3(.45f, 2.78f, -1.55f), new Vector3(2.1f, .06f, .07f)); k.Box(new Vector3(.45f, 2.35f, -1.55f), new Vector3(2.1f, .04f, .04f)); k.Box(new Vector3(-.6f, 2.3f, -1.55f), new Vector3(.05f, .95f, .05f)); k.Paint = Teak; Tilt(k, new Vector3(-1.05f, .92f, -3.05f), new Vector3(-31, 0, 0), new Vector3(.8f, .07f, 3.5f)); k.Paint = Teak * .6f; for (int i = 0; i < 8; i++) Tilt(k, new Vector3(-1.05f, .16f + i * .225f, -4.36f + i * .375f), new Vector3(-31, 0, 0), new Vector3(.8f, .04f, .05f));
            var ring = new Vector3[17]; for (int i = 0; i < 17; i++) { float a = i * Mathf.PI / 8; ring[i] = new Vector3(1.05f + Mathf.Cos(a) * .27f, 2.42f + Mathf.Sin(a) * .27f, -1.62f); } k.Paint = Coral; k.Tube(ring, .06f, .06f, 6); k.Paint = Cream; k.Tube(new[] { new Vector3(1.3f, 3.9f, 1.1f), new Vector3(1.3f, 6.1f, 1.1f) }, .03f, .025f, 5); k.Paint = Coral; for (int j = 0; j < 4; j++) { float a = 1.3f + j * .26f; k.Quad(new Vector3(a, 5.4f, 1.1f), new Vector3(a + .26f, 5.4f, 1.1f), new Vector3(a + .26f, 6.05f, 1.1f), new Vector3(a, 6.05f, 1.1f), Vector2.one, new Vector4(.4f * j + .01f, .4f * j + .4f, .4f * j + .4f, .4f * j)); } k.At = keep;
        }
        /// <summary>A sofa of single cushions; corner adds the short side.</summary>
        public static void Sofa(MeshKit k, Vector3 at, float yaw, int seats, Color cloth, Color pillow, bool corner)
        {
            var keep = Set(k, at, yaw); float w = seats * .82f; void Side(float len, int n) { k.Paint = Teak; k.Box(new Vector3(0, .14f, 0), new Vector3(len + .16f, .12f, .92f)); for (int i = 0; i < n; i++) { float x = (-.5f + (i + .5f) / n) * len; k.Paint = cloth; k.Box(new Vector3(x, .31f, -.04f), new Vector3(len / n - .03f, .21f, .82f)); Tilt(k, new Vector3(x, .60f, .36f), new Vector3(-10, 0, 0), new Vector3(len / n - .03f, .42f, .18f)); if (i % 2 == 0) { k.Paint = pillow; Tilt(k, new Vector3(x - .12f, .58f, .17f), new Vector3(-20, 12, 0), new Vector3(.38f, .34f, .11f)); } } }
            Side(w, seats); if (corner) { var q = Set(k, new Vector3(-w * .5f - .02f, 0, -1.25f), -90); Side(1.64f, 2); k.At = q; } k.At = keep;
        }
        /// <summary>A low table; with a flame bowl it glows.</summary>
        public static void Table(MeshKit k, Vector3 at, bool fire)
        {
            k.Paint = fire ? C(.22f, .21f, .21f) : Teak; k.Box(at + Vector3.up * .20f, new Vector3(1.3f, .32f, .74f)); k.Paint = Cream * .9f; k.Box(at + Vector3.up * .38f, new Vector3(1.4f, .05f, .84f)); if (!fire) return; k.Paint = C(1, .46f, .12f, .1f); for (int i = 0; i < 7; i++) k.Lathe(at + new Vector3(-.42f + i * .14f, .40f, (i % 2) * .08f - .04f), 5, new Vector2(.045f, 0), new Vector2(.05f, .05f), new Vector2(0, .14f + (i % 3) * .05f));
        }
        /// <summary>A small light at the edge of the deck.</summary>
        public static void Bollard(MeshKit k, Vector3 at, bool lit) { k.Paint = Iron; k.Box(at + Vector3.up * .36f, new Vector3(.12f, .72f, .12f)); k.Paint = lit ? C(1, .74f, .42f, .1f) : C(.96f, .93f, .86f); k.Box(at + Vector3.up * .77f, new Vector3(.13f, .10f, .13f)); k.Paint = Iron; k.Box(at + Vector3.up * .84f, new Vector3(.16f, .03f, .16f)); }
        /// <summary>A hotel: glass behind balconies on every floor.</summary>
        public static void Hotel(MeshKit k, Vector3 at, float w, float d, int floors, float yaw, Color stone, float seed)
        {
            var keep = Set(k, at, yaw); const float F = 3.3f; float h = floors * F; k.Paint = C(.20f, .31f, .38f); k.Box(new Vector3(0, h * .5f, 0), new Vector3(w, h, d)); k.Paint = stone; for (int i = 1; i <= floors; i++) { float step = i > floors - 2 ? .82f : 1; k.Box(new Vector3(0, i * F, 0), new Vector3((w + 2.2f) * step, .34f, (d + 2.4f) * step)); k.Box(new Vector3(0, i * F + .55f, (d * .5f + 1.12f) * step), new Vector3((w + 2.2f) * step, .75f, .08f)); k.Box(new Vector3(0, i * F + .55f, -(d * .5f + 1.12f) * step), new Vector3((w + 2.2f) * step, .75f, .08f)); }
            int n = Mathf.Max(2, Mathf.RoundToInt(w / 5.5f)); for (int i = 0; i <= n; i++) k.Box(new Vector3((-.5f + i / (float)n) * w, h * .5f, 0), new Vector3(.45f, h, d + 1.8f)); k.Box(new Vector3(w * (seed - .5f) * .5f, h + 1.6f, 0), new Vector3(w * .35f, 3.2f, d * .5f)); k.Paint = C(.88f, .80f, .66f); k.Box(new Vector3(0, 1.6f, 0), new Vector3(w + 5, 3.2f, d + 6)); k.At = keep;
        }
        /// <summary>A breakwater of large stones.</summary>
        public static void Rocks(MeshKit k, Vector3 from, Vector3 to, int n, Random r)
        {
            float R(float a, float b) => a + (b - a) * (float)r.NextDouble(); for (int i = 0; i < n; i++) { var p = Vector3.Lerp(from, to, (i + R(0, 1)) / n) + new Vector3(0, R(-.2f, .5f), R(-1.6f, 1.6f)); float s = R(.8f, 1.7f); var keep = k.At; k.At = k.At * Matrix4x4.TRS(p, Quaternion.Euler(R(-30, 30), R(0, 360), R(-30, 30)), new Vector3(s * 1.3f, s, s)); k.Paint = Color.Lerp(C(.36f, .33f, .30f), C(.56f, .51f, .45f), R(0, 1)); k.Lathe(Vector3.zero, 6, new Vector2(.55f, -.7f), new Vector2(1, -.25f), new Vector2(.92f, .35f), new Vector2(.45f, .75f), new Vector2(0, .8f)); k.At = keep; }
        }
        /// <summary>A tall building with a free outline, for the city shader: corners seen from above, against the clock.</summary>
        public static void Tower(MeshKit k, Vector3 at, float y0, float y1, params Vector2[] p)
        {
            for (int i = 0; i < p.Length; i++) { var a = p[i]; var b = p[(i + 1) % p.Length]; float l = Vector2.Distance(a, b); k.Quad(at + new Vector3(b.x, y0, b.y), at + new Vector3(a.x, y0, a.y), at + new Vector3(a.x, y1, a.y), at + new Vector3(b.x, y1, b.y), new Vector2(l, y1 - y0)); k.Quad(at + new Vector3(0, y1, 0), at + new Vector3(b.x, y1, b.y), at + new Vector3(a.x, y1, a.y), at + new Vector3(a.x, y1, a.y), Vector2.zero); }
        }
    }
}
