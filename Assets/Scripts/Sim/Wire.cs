using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

namespace Padel
{
    /// <summary>One network packet. The same calls write and read, so both sides always agree about the order of the values.
    /// Reading past the end or a value that cannot be right only sets Bad; nothing is thrown for a broken packet.</summary>
    public class Wire
    {
        public const int Room = 1200;      // fits every ordinary connection, tunnels included, without being split
        [StructLayout(LayoutKind.Explicit)] struct Bits { [FieldOffset(0)] public float f; [FieldOffset(0)] public uint u; }
        public readonly byte[] B = new byte[Room]; public int N, At; public bool Reading, Bad;

        public Wire Write() { N = At = 0; Reading = Bad = false; return this; }
        public Wire Read(byte[] from, int start, int count) { Reading = true; At = 0; N = Mathf.Clamp(count, 0, Room); Bad = count > Room; System.Buffer.BlockCopy(from, start, B, 0, N); return this; }
        public Wire Again() { Reading = true; At = 0; Bad = false; return this; }

        public void Byte(ref int v) { if (Reading) { if (At >= N) { Bad = true; v = 0; return; } v = B[At++]; } else if (N >= Room) Bad = true; else B[N++] = (byte)v; }
        public void UInt(ref uint v) { uint r = 0; for (int i = 0; i < 4; i++) { int b = (int)(v >> (8 * i)) & 255; Byte(ref b); r |= (uint)b << (8 * i); } v = r; }
        public void Int(ref int v) { uint u = (uint)v; UInt(ref u); v = (int)u; }
        public void Short(ref int v) { int a = v & 255, b = v >> 8 & 255; Byte(ref a); Byte(ref b); v = a | b << 8; }
        public void Float(ref float v) { var b = new Bits { f = v }; UInt(ref b.u); v = b.f; if (Reading && (float.IsNaN(v) || float.IsInfinity(v))) { v = 0; Bad = true; } }
        public void Bool(ref bool v) { int b = v ? 1 : 0; Byte(ref b); v = b != 0; }
        /// <summary>A small number with a known limit, used as an index or an enum.</summary>
        public void Small(ref int v, int below) { Byte(ref v); if (v >= below) { v = 0; Bad = true; } }
        public void Flat(ref Vector3 v) { Float(ref v.x); Float(ref v.z); if (Reading) v.y = 0; }
        public void Vec(ref Vector3 v) { Float(ref v.x); Float(ref v.y); Float(ref v.z); }
        public void Vec(ref Vector2 v) { Float(ref v.x); Float(ref v.y); }
        public void Text(ref string s, int most)
        {
            if (!Reading) { s ??= ""; if (s.Length > most) s = s.Substring(0, most); var b = Encoding.UTF8.GetBytes(s); int n = b.Length; Byte(ref n); foreach (var x in b) { int q = x; Byte(ref q); } return; }
            int c = 0; Byte(ref c); if (At + c > N) { Bad = true; s = ""; return; } s = Encoding.UTF8.GetString(B, At, c); At += c; if (s.Length > most) s = s.Substring(0, most);
        }
    }

    /// <summary>The controls of one person during one step, in six bytes. Both computers play with these rounded values, so they stay equal.</summary>
    public struct Move6
    {
        const int Steer = 1, Reset = 2, Down = 4, Up = 8, Cancel = 16, Sprint = 32, Loose = 64, Guided = 128, Go = 64, Stroke = 128, Edges = Reset | Down | Up | Cancel;
        sbyte mx, my, ax, ay; byte flags, rest;      // rest: 4 bits what the button asks for, 2 bits order for the partner, then a tap and a swipe. A guided player needs no direction to run, so those two bytes carry the tapped place, or power and bend of the swipe
        static sbyte Q(float v) => (sbyte)Mathf.RoundToInt(Mathf.Clamp(v, -1, 1) * 127);
        public static Move6 From(PlayerInput i, int order)
        {
            var one = i.Guided ? i.Stroke ? new Vector2(i.Power, i.Curve) : i.Go ? i.Spot : Vector2.zero : i.Move;
            return new Move6 { mx = Q(one.x), my = Q(one.y), ax = Q(i.Aim.x), ay = Q(i.Aim.y), rest = (byte)((int)i.Ask | (order > 0 ? 1 : order < 0 ? 2 : 0) << 4 | (i.Guided ? i.Stroke ? Stroke : i.Go ? Go : 0 : 0)), flags = (byte)((i.Steer ? Steer : 0) | (i.ResetAim ? Reset : 0) | (i.Press ? Down : 0) | (i.Release ? Up : 0) | (i.Cancel ? Cancel : 0) | (i.Sprint ? Sprint : 0) | (i.Loose ? Loose : 0) | (i.Guided ? Guided : 0)) };
        }
        public PlayerInput Input
        {
            get
            {
                var one = new Vector2(mx, my) / 127f; bool guided = (flags & Guided) != 0, stroke = guided && (rest & Stroke) != 0, go = guided && !stroke && (rest & Go) != 0;
                return new PlayerInput { Move = guided ? Vector2.zero : one, Aim = new Vector2(ax, ay) / 127f, Steer = (flags & Steer) != 0, ResetAim = (flags & Reset) != 0, Press = (flags & Down) != 0, Release = (flags & Up) != 0, Cancel = (flags & Cancel) != 0, Sprint = (flags & Sprint) != 0, Loose = (flags & Loose) != 0, Ask = (rest & 15) > (int)Ask.Legs ? Ask.Any : (Ask)(rest & 15), Guided = guided, Go = go, Stroke = stroke, Spot = go ? one : Vector2.zero, Power = stroke ? one.x : 0, Curve = stroke ? one.y : 0 };
            }
        }
        public int Order => (rest >> 4 & 3) == 1 ? 1 : (rest >> 4 & 3) == 2 ? -1 : 0;
        public bool Presses => (flags & Edges) != 0 || rest >> 4 != 0;
        /// <summary>What stays true while nothing new is known: the direction, but no presses.</summary>
        public Move6 Held { get { var h = this; h.flags = (byte)(flags & ~Edges); h.rest = (byte)(rest & 15); return h; } }
        /// <summary>Adds presses that came too late for their own step.</summary>
        public Move6 With(Move6 late) { var h = this; h.flags |= (byte)(late.flags & Edges); if ((late.rest & 48) != 0) h.rest = (byte)(h.rest & ~48 | late.rest & 48); if ((late.flags & Down) != 0) h.rest = (byte)(h.rest & ~15 | late.rest & 15);
            // of two gestures in one step the swipe counts, otherwise the newer one
            if ((late.rest & Stroke) != 0) { h.rest = (byte)(h.rest & 48 | late.rest & (15 | Stroke)); h.flags |= (byte)(late.flags & Guided); h.mx = late.mx; h.my = late.my; h.ax = late.ax; h.ay = late.ay; } else if ((late.rest & Go) != 0 && (h.rest & Stroke) == 0) { h.rest |= Go; h.flags |= (byte)(late.flags & Guided); h.mx = late.mx; h.my = late.my; } return h; }
        public void Sync(Wire w)
        {
            int a = (byte)mx, b = (byte)my, c = (byte)ax, d = (byte)ay, e = flags, f = rest; w.Byte(ref a); w.Byte(ref b); w.Byte(ref c); w.Byte(ref d); w.Byte(ref e); w.Byte(ref f);
            mx = (sbyte)(byte)a; my = (sbyte)(byte)b; ax = (sbyte)(byte)c; ay = (sbyte)(byte)d; flags = (byte)e; rest = (byte)f;
        }
    }
}
