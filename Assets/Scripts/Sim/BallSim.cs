using UnityEngine;

namespace Padel
{
    public enum BallEvent { None, Floor, Glass, Mesh, Net, Cord, Outside, Dead }

    /// <summary>Deterministic ball flight with air drag and spin. Court: x -5..5, z -10..10, net at z = 0, metres.
    /// The match and every prediction use this same struct; a prediction simply runs on a copy.</summary>
    public struct BallSim
    {
        public const float Step = 1f / 240f, Gravity = 9.81f, Radius = .033f, HalfW = 5f, HalfL = 10f, Door = 1f, OutsideX = 12.5f;
        const float FloorBounce = .76f, FloorSlip = .34f, Friction = .35f, GlassBounce = .80f, MeshBounce = .48f, Drag = .0165f, Magnus = .0009f, WallGrip = Radius * .22f;

        public Vector3 Pos, Vel, Spin;          // Spin in rad/s; top spin for a ball flying to +z points to +x
        public bool Outside;

        public static float NetHeight(float x) => .88f + .04f * Mathf.Abs(x) / HalfW;
        public static Vector3 TopSpin(Vector3 vel, float rad) { var f = new Vector3(vel.x, 0, vel.z); return f.sqrMagnitude < 1e-6f ? Vector3.zero : Vector3.Cross(Vector3.up, f.normalized) * rad; }

        /// <summary>Top spin together with side spin. side above 0 bends the ball to the right of its way; the axis leans, so that the ball also jumps to that side from the floor.</summary>
        public static Vector3 Twist(Vector3 vel, float top, float side) { var t = TopSpin(vel, top); if (side == 0) return t; var f = new Vector3(vel.x, 0, vel.z); if (f.sqrMagnitude < 1e-6f) return t; return t + Vector3.up * side - f.normalized * (side * .85f); }

        /// <summary>Total height of the enclosure and height of its glass part at a side wall position.</summary>
        static void SideWall(float z, out float top, out float glass)
        {
            z = Mathf.Abs(z);
            if (z > 8f) { top = 4f; glass = 3f; }
            else if (z > 6f) { top = 3f; glass = 2f; }
            else { top = 3f; glass = 0f; }
        }
        /// <summary>The two access doors beside the net post are open.</summary>
        static bool InDoor(Vector3 p) => Mathf.Abs(p.z) < Door && p.y < 2.9f;

        /// <summary>Free flight only: gravity, drag and spin.</summary>
        public void Fly()
        {
            float s = Vel.magnitude; var a = Vel * (-Drag * s) + Vector3.Cross(Spin, Vel) * Magnus; a.y -= Gravity;
            Pos += Vel * Step + a * (.5f * Step * Step); Vel += a * Step;
        }

        /// <summary>Advances one fixed step and reports the most relevant contact.</summary>
        public BallEvent Advance()
        {
            var old = Pos; Fly(); var e = BallEvent.None;
            if (!Outside)
            {
                if (old.z * Pos.z <= 0f && old.z != Pos.z && Mathf.Abs(Pos.x) < HalfW && Pos.y < NetHeight(Pos.x) + Radius * .5f)
                {
                    if (Pos.y > NetHeight(Pos.x) - .03f && Mathf.Abs(Vel.z) > 5f)
                    {   // clips the tape and drops over
                        Vel = new Vector3(Vel.x * .7f, Mathf.Abs(Vel.y) * .2f + 1.3f, Vel.z * .42f); Pos.y = NetHeight(Pos.x) + Radius; Spin *= .4f;
                        return BallEvent.Cord;
                    }
                    Pos.z = old.z >= 0f ? Radius : -Radius;
                    Vel = new Vector3(Vel.x * .25f, Vel.y * .3f, -Vel.z * .08f); Spin = Vector3.zero;
                    return BallEvent.Net;
                }
                if (Mathf.Abs(Pos.z) > HalfL - Radius && Pos.z * Vel.z > 0f)
                {
                    if (Pos.y > 4f) { Outside = true; return BallEvent.Outside; }
                    Pos.z = Mathf.Sign(Pos.z) * (HalfL - Radius);
                    bool g = Pos.y < 3f;
                    Vel.z *= g ? -GlassBounce : -MeshBounce; if (g) Vel.x -= Mathf.Sign(Pos.z) * Spin.y * WallGrip; Spin *= .5f;      // side spin runs along the glass
                    if (!g) MeshKick(ref Vel.x);
                    e = g ? BallEvent.Glass : BallEvent.Mesh;
                }
                if (Mathf.Abs(Pos.x) > HalfW - Radius && Pos.x * Vel.x > 0f)
                {
                    SideWall(Pos.z, out var top, out var glass);
                    if (Pos.y > top || InDoor(Pos)) { Outside = true; return BallEvent.Outside; }
                    Pos.x = Mathf.Sign(Pos.x) * (HalfW - Radius);
                    bool g = Pos.y < glass;
                    Vel.x *= g ? -GlassBounce : -MeshBounce; if (g) Vel.z += Mathf.Sign(Pos.x) * Spin.y * WallGrip; Spin *= .5f;
                    if (!g) MeshKick(ref Vel.z);
                    e = g ? BallEvent.Glass : BallEvent.Mesh;
                }
            }
            else
            {
                if (Mathf.Abs(Pos.x) > OutsideX || Mathf.Abs(Pos.z) > 11.5f) { Vel *= .3f; return BallEvent.Dead; }      // stands and banners
                if (Mathf.Abs(Pos.x) < HalfW - Radius && Mathf.Abs(Pos.z) < HalfL - Radius)
                {   // comes back over the wall or through a door; otherwise it hits the outside of the fence
                    bool side = Mathf.Abs(old.x) >= HalfW - Radius; float top = 4f; if (side) SideWall(Pos.z, out top, out _);
                    if (Pos.y > top || side && InDoor(Pos)) Outside = false;
                    else { if (side) { Pos.x = Mathf.Sign(old.x) * (HalfW + Radius); Vel.x *= -MeshBounce; } else { Pos.z = Mathf.Sign(old.z) * (HalfL + Radius); Vel.z *= -MeshBounce; } return BallEvent.Mesh; }
                }
            }
            if (Pos.y < Radius && Vel.y < 0f)
            {
                Pos.y = Radius;
                float down = -Vel.y, along = Mathf.Sqrt(Vel.x * Vel.x + Vel.z * Vel.z), top = along > .1f ? Vector3.Dot(Spin, Vector3.Cross(Vector3.up, new Vector3(Vel.x, 0, Vel.z) / along)) : 0;
                Vel.y = down * FloorBounce * (1 + Mathf.Clamp(top * (top < -150 ? .0015f : .0011f), -.42f, .28f));                  // top spin jumps, slice stays low
                if (Vel.y < .25f) Vel.y = 0f;
                // sanded turf: friction grows with the impact, up to the point where the ball rolls
                float grip = along > .1f ? 1 - Mathf.Min(Friction * (1 + FloorBounce) * down / along, FloorSlip) : 1; var kick = Vector3.Cross(Spin, Vector3.up) * (Radius * .22f);
                Vel.x = Vel.x * grip + kick.x; Vel.z = Vel.z * grip + kick.z; Spin *= .55f;
                return BallEvent.Floor;
            }
            return e;
        }

        // The wire mesh gives an awkward rebound. It depends only on the contact point, so prediction stays exact.
        void MeshKick(ref float along)
        {
            float n = Mathf.Sin(Pos.x * 91.7f + Pos.y * 47.3f + Pos.z * 73.1f);
            along = along * .7f + n * 1.2f;
            Vel.y += n * .5f;
        }
    }

    public static class Ballistics
    {
        /// <summary>Launch velocity that lands on target at roughly the wanted ground speed and clears the net, with the real flight model.</summary>
        public static Vector3 Solve(Vector3 from, Vector3 target, float speed, float clearance, float spin = 0, float side = 0)
        {
            target.y = BallSim.Radius; var aim = target; var flat = new Vector3(target.x - from.x, 0, target.z - from.z); float t = Mathf.Max(.18f, flat.magnitude / speed); Vector3 v = default;
            for (int i = 0; i < 48; i++)
            {
                float over = 0;
                for (int k = 0; k < 4; k++)
                {
                    var d = aim - from; v = new Vector3(d.x / t, (d.y + .5f * BallSim.Gravity * t * t) / t, d.z / t);
                    var land = Flight(from, v, spin, side, out over); var miss = new Vector3(target.x - land.x, 0, target.z - land.z); if (miss.sqrMagnitude < 1e-4f) break; aim += miss;
                }
                if (from.z * target.z >= 0f || over >= clearance) return v;
                t *= 1.06f;
            }
            return v;
        }

        /// <summary>First landing point without walls; over is the height above the net while crossing it.</summary>
        static Vector3 Flight(Vector3 from, Vector3 v, float spin, float side, out float over)
        {
            var b = new BallSim { Pos = from, Vel = v, Spin = BallSim.Twist(v, spin, side) }; over = 99;
            for (int i = 0; i < 900; i++)
            {
                var old = b.Pos; b.Fly(); if (old.z * b.Pos.z <= 0 && old.z != b.Pos.z) over = b.Pos.y - BallSim.NetHeight(b.Pos.x);
                if (b.Pos.y < BallSim.Radius && b.Vel.y < 0) { float u = Mathf.InverseLerp(old.y, b.Pos.y, BallSim.Radius); return Vector3.Lerp(old, b.Pos, u); }
            }
            return b.Pos;
        }
    }
}
