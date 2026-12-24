using System;
using System.Collections.Generic;
using System.Net;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace Padel
{
    /// <summary>The other end of a browser's data channel. A browser cannot send plain packets, it only speaks WebRTC: it finds the way with signed STUN questions,
    /// encrypts with DTLS 1.2 and packs messages with SCTP. This class answers exactly that much, on the socket that the game already uses, for one browser at a time.
    /// It never starts anything: the browser offers and opens, this side only answers. The packets inside carry the signature of the game as everywhere else.</summary>
    public class Rtc
    {
        public readonly string Ufrag, Pwd; public byte[] Print { get; private set; } public bool Ready => prepared.IsCompleted && !prepared.IsFaulted; public bool Open { get; private set; } public IPEndPoint Peer { get; private set; }
        /// <summary>Sends a datagram; receives a message of the browser.</summary>
        public Action<byte[], int, IPEndPoint> Out; public Action<byte[], int, int> Got; public string Trouble { get; private set; } = "";
        readonly Task prepared; readonly RandomNumberGenerator dice = RandomNumberGenerator.Create(); double now; string farUfrag, farPwd; readonly List<IPEndPoint> far = new List<IPEndPoint>(); double knockedAt = -9;

        public Rtc() { Ufrag = Hex(Some(4)); Pwd = Hex(Some(16)); prepared = Task.Run(Prepare); }
        byte[] Some(int n) { var b = new byte[n]; lock (dice) dice.GetBytes(b); return b; }
        static string Hex(byte[] b) => BitConverter.ToString(b).Replace("-", "").ToLowerInvariant();

        /// <summary>What the browser said about itself: the words for its STUN and where it may be reached.</summary>
        public void Meet(string ufrag, string pwd, IEnumerable<IPEndPoint> at) { if (farUfrag != ufrag) { far.Clear(); farUfrag = ufrag; farPwd = pwd; } foreach (var e in at) if (far.Count < 12 && !far.Contains(e)) far.Add(e); }
        public void Poll(double time)
        {
            now = time; if (farUfrag != null && !Open && now - knockedAt > .3) { knockedAt = now; foreach (var e in far) Knock(e); }      // opens the own router towards the browser
            if (work != null && work.IsCompleted) { var w = work; work = null; if (w.IsFaulted) { Trouble = w.Exception.InnerException?.Message ?? "?"; Reset(); } else { var f = then; then = null; f?.Invoke(); } }
            if (Open) Flush();
        }
        void Say(byte[] b, int n) { if (Peer != null) Out?.Invoke(b, n, Peer); }

        // ================================================================ STUN: RFC 8489 and 8445
        static readonly uint[] crcTable = Table(0xEDB88320), crcC = Table(0x82F63B78);
        static uint[] Table(uint poly) { var t = new uint[256]; for (uint i = 0; i < 256; i++) { uint c = i; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? poly ^ c >> 1 : c >> 1; t[i] = c; } return t; }
        static uint Crc(uint[] t, byte[] b, int from, int n) { uint c = ~0u; for (int i = from; i < from + n; i++) c = t[(c ^ b[i]) & 255] ^ c >> 8; return ~c; }
        static void P16(byte[] b, int at, int v) { b[at] = (byte)(v >> 8); b[at + 1] = (byte)v; } static void P32(byte[] b, int at, uint v) { b[at] = (byte)(v >> 24); b[at + 1] = (byte)(v >> 16); b[at + 2] = (byte)(v >> 8); b[at + 3] = (byte)v; }
        static int G16(byte[] b, int at) => b[at] << 8 | b[at + 1]; static uint G32(byte[] b, int at) => (uint)b[at] << 24 | (uint)b[at + 1] << 16 | (uint)b[at + 2] << 8 | b[at + 3];

        class Pack { public byte[] b = new byte[600]; public int n = 20; public void Attr(int kind, byte[] v, int len = -1) { if (len < 0) len = v.Length; P16(b, n, kind); P16(b, n + 2, len); Buffer.BlockCopy(v, 0, b, n + 4, len); n += 4 + (len + 3 & ~3); } }
        static Pack Begin(int kind, byte[] id, int at) { var p = new Pack(); P16(p.b, 0, kind); P32(p.b, 4, 0x2112A442); Buffer.BlockCopy(id, at, p.b, 8, 12); return p; }
        static void Sign(Pack p, string pwd) { P16(p.b, 2, p.n - 20 + 24); using (var h = new HMACSHA1(Encoding.ASCII.GetBytes(pwd))) p.Attr(8, h.ComputeHash(p.b, 0, p.n)); P16(p.b, 2, p.n - 20 + 8); var f = new byte[4]; P32(f, 0, Crc(crcTable, p.b, 0, p.n) ^ 0x5354554E); p.Attr(0x8028, f); }
        /// <summary>A question of the browser: "do you hear me here?". Only questions signed with the own password are answered.</summary>
        public void Stun(byte[] b, int n, IPEndPoint from)
        {
            if (n < 20 || G32(b, 4) != 0x2112A442 || G16(b, 2) + 20 != n) return; bool mine = false, signed = false, chosen = false;
            for (int at = 20; at + 4 <= n;)
            {
                int kind = G16(b, at), len = G16(b, at + 2); if (at + 4 + len > n) return; if (kind == 6) mine = Encoding.ASCII.GetString(b, at + 4, len).StartsWith(Ufrag + ":", StringComparison.Ordinal); if (kind == 0x25) chosen = true;
                if (kind == 8 && len == 20) { var c = new byte[at]; Buffer.BlockCopy(b, 0, c, 0, at); P16(c, 2, at - 20 + 24); using (var h = new HMACSHA1(Encoding.ASCII.GetBytes(Pwd))) { var x = h.ComputeHash(c); int diff = 0; for (int i = 0; i < 20; i++) diff |= x[i] ^ b[at + 4 + i]; signed = diff == 0; } break; }
                at += 4 + (len + 3 & ~3);
            }
            if (!mine || !signed) return; var p = Begin(0x0101, b, 8); var a = from.Address.GetAddressBytes(); var v = new byte[4 + a.Length]; v[1] = (byte)(a.Length == 4 ? 1 : 2); P16(v, 2, from.Port ^ 0x2112); for (int i = 0; i < a.Length; i++) v[4 + i] = (byte)(a[i] ^ b[4 + i]); p.Attr(0x20, v); Sign(p, Pwd); Out?.Invoke(p.b, p.n, from);
            if (Peer == null || chosen && !Peer.Equals(from)) Peer = new IPEndPoint(from.Address, from.Port);
        }
        void Knock(IPEndPoint to)
        {
            var p = Begin(1, Some(12), 0); p.Attr(6, Encoding.ASCII.GetBytes(farUfrag + ":" + Ufrag)); var pr = new byte[4]; P32(pr, 0, 1862270975); p.Attr(0x24, pr); p.Attr(0x8029, tie); Sign(p, farPwd); Out?.Invoke(p.b, p.n, to);
        }
        readonly byte[] tie = { 1, 2, 3, 4, 5, 6, 7, 8 };

        // ================================================================ P-256, only as fast as one connection needs it
        static readonly BigInteger P = Big("FFFFFFFF00000001000000000000000000000000FFFFFFFFFFFFFFFFFFFFFFFF"), N = Big("FFFFFFFF00000000FFFFFFFFFFFFFFFFBCE6FAADA7179E84F3B9CAC2FC632551"), B = Big("5AC635D8AA3A93E7B3EBBD55769886BC651D06B0CC53B0F63BCE3C3E27D2604B"), Gx = Big("6B17D1F2E12C4247F8BCE6E563A440F277037D812DEB33A0F4A13945D898C296"), Gy = Big("4FE342E2FE1A7F9B8EE7EB4A7C0F9E162BCE33576B315ECECBB6406837BF51F5");
        static BigInteger Big(string hex) { BigInteger v = 0; foreach (char c in hex) v = v * 16 + Convert.ToInt32(c.ToString(), 16); return v; }
        static BigInteger Big(byte[] b, int at, int n) { var r = new byte[n + 1]; for (int i = 0; i < n; i++) r[n - 1 - i] = b[at + i]; return new BigInteger(r); }
        static byte[] Raw(BigInteger v) { var r = new byte[32]; var b = v.ToByteArray(); for (int i = 0; i < b.Length && i < 32; i++) r[31 - i] = b[i]; return r; }
        static BigInteger M(BigInteger v) { v %= P; return v.Sign < 0 ? v + P : v; }
        static BigInteger Inv(BigInteger v, BigInteger m) => BigInteger.ModPow(v, m - 2, m);
        struct Dot { public BigInteger x, y, z; }      // Jacobian; z = 0 is the point at infinity
        static Dot Twice(Dot a)
        {
            if (a.z.IsZero || a.y.IsZero) return default; var zz = M(a.z * a.z); var al = M(3 * (a.x - zz) * (a.x + zz)); var ga = M(a.y * a.y); var be = M(a.x * ga); var x = M(al * al - 8 * be); var z = M((a.y + a.z) * (a.y + a.z) - ga - zz); return new Dot { x = x, y = M(al * (4 * be - x) - 8 * ga * ga), z = z };
        }
        static Dot Add(Dot a, Dot b)
        {
            if (a.z.IsZero) return b; if (b.z.IsZero) return a; var z1 = M(a.z * a.z); var z2 = M(b.z * b.z); var u1 = M(a.x * z2); var u2 = M(b.x * z1); var s1 = M(a.y * b.z * z2); var s2 = M(b.y * a.z * z1); var h = M(u2 - u1); var r = M(s2 - s1); if (h.IsZero) return r.IsZero ? Twice(a) : default;
            var hh = M(h * h); var hhh = M(h * hh); var v = M(u1 * hh); var x = M(r * r - hhh - 2 * v); return new Dot { x = x, y = M(r * (v - x) - s1 * hhh), z = M(a.z * b.z * h) };
        }
        static (BigInteger x, BigInteger y) Times(BigInteger k, BigInteger px, BigInteger py)
        {
            var g = new Dot { x = px, y = py, z = 1 }; Dot r = default; var bits = k.ToByteArray(); for (int i = bits.Length * 8 - 1; i >= 0; i--) { r = Twice(r); if ((bits[i / 8] >> i % 8 & 1) != 0) r = Add(r, g); } var zi = Inv(r.z, P); var z2 = M(zi * zi); return (M(r.x * z2), M(r.y * z2 * zi));
        }
        BigInteger Secret() { while (true) { var v = Big(Some(32), 0, 32); if (v > 0 && v < N) return v; } }
        static byte[] PointOf((BigInteger x, BigInteger y) p) { var r = new byte[65]; r[0] = 4; Raw(p.x).CopyTo(r, 1); Raw(p.y).CopyTo(r, 33); return r; }

        // ---------------------------------------------------------------- the certificate that signs itself
        BigInteger certKey, ephKey; byte[] cert, ephPoint;
        static byte[] Der(int tag, params byte[][] parts) { int n = 0; foreach (var p in parts) n += p.Length; var l = new List<byte> { (byte)tag }; if (n < 128) l.Add((byte)n); else if (n < 256) { l.Add(0x81); l.Add((byte)n); } else { l.Add(0x82); l.Add((byte)(n >> 8)); l.Add((byte)n); } foreach (var p in parts) l.AddRange(p); return l.ToArray(); }
        static byte[] Number(BigInteger v) { var b = v.ToByteArray(); Array.Reverse(b); return Der(2, b); }
        static readonly byte[] EcdsaSha256 = Der(0x30, Der(6, new byte[] { 0x2A, 0x86, 0x48, 0xCE, 0x3D, 4, 3, 2 }));
        byte[] Ecdsa(byte[] data) { byte[] h; using (var s = SHA256.Create()) h = s.ComputeHash(data); var e = Big(h, 0, 32); while (true) { var k = Secret(); var r = Times(k, Gx, Gy).x % N; if (r.IsZero) continue; var s = Inv(k, N) * (e + r * certKey) % N; if (s.IsZero) continue; return Der(0x30, Number(r), Number(s)); } }
        void Prepare()
        {
            certKey = Secret(); ephKey = Secret(); ephPoint = PointOf(Times(ephKey, Gx, Gy)); var pub = PointOf(Times(certKey, Gx, Gy)); var bits = new byte[66]; pub.CopyTo(bits, 1); var name = Der(0x30, Der(0x31, Der(0x30, Der(6, new byte[] { 0x55, 4, 3 }), Der(0x0C, Encoding.ASCII.GetBytes("game"))))); var id = Some(8); id[0] = (byte)(id[0] & 0x7F | 1);
            string T(DateTime d) => d.ToString("yyMMddHHmmss", System.Globalization.CultureInfo.InvariantCulture) + "Z"; var day = DateTime.UtcNow; var time = Der(0x30, Der(0x17, Encoding.ASCII.GetBytes(T(day.AddDays(-2)))), Der(0x17, Encoding.ASCII.GetBytes(T(day.AddDays(30)))));
            var spki = Der(0x30, Der(0x30, Der(6, new byte[] { 0x2A, 0x86, 0x48, 0xCE, 0x3D, 2, 1 }), Der(6, new byte[] { 0x2A, 0x86, 0x48, 0xCE, 0x3D, 3, 1, 7 })), Der(3, bits)); var tbs = Der(0x30, Der(0xA0, Der(2, new byte[] { 2 })), Der(2, id), EcdsaSha256, name, time, name, spki); var sig = Ecdsa(tbs); var sb = new byte[sig.Length + 1]; sig.CopyTo(sb, 1); cert = Der(0x30, tbs, EcdsaSha256, Der(3, sb)); using (var s = SHA256.Create()) Print = s.ComputeHash(cert);
        }

        // ================================================================ AES-128-GCM
        class Gcm
        {
            readonly ICryptoTransform aes; readonly ulong[] hi = new ulong[16], lo = new ulong[16]; readonly byte[] iv; readonly byte[] ctr = new byte[16], pad = new byte[16];
            static readonly ulong[] drop = { 0x0000, 0x1C20, 0x3840, 0x2460, 0x7080, 0x6CA0, 0x48C0, 0x54E0, 0xE100, 0xFD20, 0xD940, 0xC560, 0x9180, 0x8DA0, 0xA9C0, 0xB5E0 };
            public Gcm(byte[] key, byte[] salt)
            {
                iv = salt; var a = new AesManaged { Mode = CipherMode.ECB, Padding = PaddingMode.None, KeySize = 128, Key = key }; aes = a.CreateEncryptor(); var h = new byte[16]; aes.TransformBlock(new byte[16], 0, 16, h, 0); ulong vh = G64(h, 0), vl = G64(h, 8); hi[8] = vh; lo[8] = vl;
                for (int i = 4; i > 0; i >>= 1) { ulong t = (vl & 1) != 0 ? 0xE100000000000000 : 0; vl = vh << 63 | vl >> 1; vh = vh >> 1 ^ t; hi[i] = vh; lo[i] = vl; } for (int i = 2; i <= 8; i *= 2) for (int j = 1; j < i; j++) { hi[i + j] = hi[i] ^ hi[j]; lo[i + j] = lo[i] ^ lo[j]; }
            }
            static ulong G64(byte[] b, int at) => (ulong)G32(b, at) << 32 | G32(b, at + 4);
            void Mix(byte[] y) { int l = y[15] & 15; ulong zh = hi[l], zl = lo[l]; for (int i = 15; i >= 0; i--) { l = y[i] & 15; int u = y[i] >> 4; if (i != 15) { int r = (int)zl & 15; zl = zh << 60 | zl >> 4; zh = zh >> 4 ^ drop[r] << 48; zh ^= hi[l]; zl ^= lo[l]; } { int r = (int)zl & 15; zl = zh << 60 | zl >> 4; zh = zh >> 4 ^ drop[r] << 48; zh ^= hi[u]; zl ^= lo[u]; } } P32(y, 0, (uint)(zh >> 32)); P32(y, 4, (uint)zh); P32(y, 8, (uint)(zl >> 32)); P32(y, 12, (uint)zl); }
            void Hash(byte[] y, byte[] d, int at, int n) { for (int i = 0; i < n; i += 16) { int m = Math.Min(16, n - i); for (int k = 0; k < m; k++) y[k] ^= d[at + i + k]; Mix(y); } }
            void Flow(byte[] b, int at, int n) { for (int i = 0; i < n; i += 16) { P32(ctr, 12, (uint)(i / 16 + 2)); aes.TransformBlock(ctr, 0, 16, pad, 0); int m = Math.Min(16, n - i); for (int k = 0; k < m; k++) b[at + i + k] ^= pad[k]; } }
            byte[] Tag(byte[] aad, byte[] b, int at, int n) { var y = new byte[16]; Hash(y, aad, 0, aad.Length); Hash(y, b, at, n); var len = new byte[16]; P32(len, 4, (uint)aad.Length * 8); P32(len, 12, (uint)n * 8); Hash(y, len, 0, 16); P32(ctr, 12, 1); aes.TransformBlock(ctr, 0, 16, pad, 0); for (int i = 0; i < 16; i++) y[i] ^= pad[i]; return y; }
            void Nonce(byte[] b, int at) { Buffer.BlockCopy(iv, 0, ctr, 0, 4); Buffer.BlockCopy(b, at, ctr, 4, 8); }
            /// <summary>In place: the 8 bytes before the text are the visible part of the nonce, the 16 behind it take the seal.</summary>
            public void Close(byte[] aad, byte[] b, int at, int n) { Nonce(b, at - 8); Flow(b, at, n); Tag(aad, b, at, n).CopyTo(b, at + n); }
            public bool Unlock(byte[] aad, byte[] b, int at, int n) { Nonce(b, at - 8); var t = Tag(aad, b, at, n); int diff = 0; for (int i = 0; i < 16; i++) diff |= t[i] ^ b[at + n + i]; if (diff != 0) return false; Flow(b, at, n); return true; }
        }

        // ================================================================ DTLS 1.2, the answering side (RFC 6347 and 5246)
        enum At { Nothing, Sent, Keyed, Up } At stage; byte[] farRandom, random, master; bool extended; readonly List<byte> talk = new List<byte>(); byte[] flight, last; double saidAt; int expect; ulong seq0, seq1; Gcm seal, unseal; Task work; Action then; readonly List<byte[]> waiting = new List<byte[]>();
        class Part { public byte[] b; public bool[] has; public int got, kind; } readonly Dictionary<int, Part> parts = new Dictionary<int, Part>();
        void Reset() { stage = At.Nothing; Open = false; farRandom = null; talk.Clear(); parts.Clear(); waiting.Clear(); flight = last = null; expect = 0; seq0 = seq1 = 0; seal = unseal = null; then = null; work = null; Forget(); }

        static byte[] Prf(byte[] secret, string label, byte[] seed, int n)
        {
            var s = new byte[label.Length + seed.Length]; Encoding.ASCII.GetBytes(label).CopyTo(s, 0); seed.CopyTo(s, label.Length); var r = new byte[n]; using (var h = new HMACSHA256(secret)) { var a = h.ComputeHash(s); for (int at = 0; at < n; at += 32) { var x = new byte[32 + s.Length]; a.CopyTo(x, 0); s.CopyTo(x, 32); Buffer.BlockCopy(h.ComputeHash(x), 0, r, at, Math.Min(32, n - at)); a = h.ComputeHash(a); } } return r;
        }
        static byte[] Join(params byte[][] p) { int n = 0; foreach (var x in p) n += x.Length; var r = new byte[n]; n = 0; foreach (var x in p) { x.CopyTo(r, n); n += x.Length; } return r; }
        byte[] TalkHash() { using (var s = SHA256.Create()) return s.ComputeHash(talk.ToArray()); }
        /// <summary>A handshake message with its header; it also becomes part of the talk that both sides sign at the end.</summary>
        byte[] Message(int kind, int seq, byte[] body) { var m = new byte[12 + body.Length]; m[0] = (byte)kind; m[2] = (byte)(body.Length >> 8); m[3] = (byte)body.Length; P16(m, 4, seq); m[10] = m[2]; m[11] = m[3]; body.CopyTo(m, 12); talk.AddRange(m); return m; }
        void Record(List<byte> to, int kind, byte[] body)
        {
            bool closed = seal != null && stage >= At.Keyed && kind != 20; int n = body.Length; var h = new byte[13 + (closed ? 24 : 0) + n]; h[0] = (byte)kind; h[1] = 254; h[2] = 253; ulong s = closed ? seq1++ : seq0++; if (closed) h[4] = 1; for (int i = 0; i < 6; i++) h[10 - i] = (byte)(s >> 8 * i); P16(h, 11, n + (closed ? 24 : 0)); if (!closed) { body.CopyTo(h, 13); to.AddRange(h); return; }
            var aad = new byte[13]; Buffer.BlockCopy(h, 3, aad, 0, 8); aad[8] = (byte)kind; aad[9] = 254; aad[10] = 253; P16(aad, 11, n); Buffer.BlockCopy(h, 3, h, 13, 8); body.CopyTo(h, 21); seal.Close(aad, h, 21, n); to.AddRange(h);
        }
        void SendFlight(byte[] f) { if (f == null) return; saidAt = now; Say(f, f.Length); }

        /// <summary>One datagram may hold several records, and one record several messages or pieces of one.</summary>
        public void Dtls(byte[] b, int n, IPEndPoint from)
        {
            if (!Ready) return; for (int at = 0; at + 13 <= n;)
            {
                int kind = b[at], epoch = G16(b, at + 3), len = G16(b, at + 11), body = at + 13; if (body + len > n || b[at + 1] != 254) return; at = body + len;
                if (epoch == 0) { if (kind == 22) { if (Handshake(b, body, len, from)) continue; } else if (kind == 21 && len == 2 && b[body] == 2 && stage == At.Sent) { Trouble = "alert " + b[body + 1]; Reset(); return; } continue; }
                if (unseal == null) { if (waiting.Count < 24) { var c = new byte[13 + len]; Buffer.BlockCopy(b, body - 13, c, 0, c.Length); waiting.Add(c); } continue; }
                if (len < 24) continue; var aad = new byte[13]; Buffer.BlockCopy(b, body - 10, aad, 0, 8); aad[8] = (byte)kind; aad[9] = 254; aad[10] = 253; int size = len - 24; P16(aad, 11, size); if (!unseal.Unlock(aad, b, body + 8, size)) continue; if (Peer == null || !Peer.Equals(from)) Peer = new IPEndPoint(from.Address, from.Port);
                if (kind == 22) Handshake(b, body + 8, size, from, true); else if (kind == 23 && stage == At.Up) Sctp(b, body + 8, size); else if (kind == 21 && size == 2 && (b[body + 9] == 0 || b[body + 8] == 2)) { Trouble = "closed"; Reset(); return; }
            }
        }
        bool Handshake(byte[] b, int at, int n, IPEndPoint from, bool secret = false)
        {
            int end = at + n; while (at + 12 <= end)
            {
                int kind = b[at], size = b[at + 1] << 16 | G16(b, at + 2), seq = G16(b, at + 4), off = b[at + 6] << 16 | G16(b, at + 7), len = b[at + 9] << 16 | G16(b, at + 10); at += 12; if (at + len > end || size > 8000 || off + len > size) return false; int body = at; at += len;
                if (kind == 1 && seq <= 1)
                {   // a hello: a new one starts from the beginning, the same one again means that our answer got lost
                    if (stage != At.Nothing && off == 0 && len >= 34 && farRandom != null) { bool same = true; for (int i = 0; i < 32; i++) same &= farRandom[i] == b[body + 2 + i]; if (same) { if (stage == At.Sent && now - saidAt > .1) SendFlight(flight); return true; } Reset(); Peer = null; }
                    if (stage != At.Nothing || work != null) return true; if (Peer == null) Peer = new IPEndPoint(from.Address, from.Port); expect = seq;
                }
                if (seq < expect) { if (stage == At.Up && kind == 20 && now - saidAt > .1) SendFlight(last); continue; } if (seq > expect + 6) continue;
                if (!parts.TryGetValue(seq, out var p) || p.b.Length != size) parts[seq] = p = new Part { b = new byte[size], has = new bool[size], kind = kind }; for (int i = 0; i < len; i++) if (!p.has[off + i]) { p.has[off + i] = true; p.b[off + i] = b[body + i]; p.got++; }
                while (parts.TryGetValue(expect, out var q) && q.got == q.b.Length && work == null) { parts.Remove(expect); expect++; Step(q.kind, expect - 1, q.b); }
            }
            return true;
        }
        void Step(int kind, int seq, byte[] m)
        {
            if (kind == 1 && stage == At.Nothing) Hello(seq, m);
            else if (kind == 16 && stage == At.Sent)
            {
                if (m.Length != 66 || m[0] != 65 || m[1] != 4) { Trouble = "key"; Reset(); return; } Message(16, seq, m); var x = Big(m, 2, 32); var y = Big(m, 34, 32); if (x >= P || y >= P || M(y * y - x * x * x + 3 * x - B) != 0) { Trouble = "point"; Reset(); return; } var hash = TalkHash(); byte[] made = null;
                work = Task.Run(() => { var pre = Raw(Times(ephKey, x, y).x); made = extended ? Prf(pre, "extended master secret", hash, 48) : Prf(pre, "master secret", Join(farRandom, random), 48); });
                then = () => { master = made; var k = Prf(master, "key expansion", Join(random, farRandom), 40); byte[] Cut(int a, int c) { var r = new byte[c]; Buffer.BlockCopy(k, a, r, 0, c); return r; } unseal = new Gcm(Cut(0, 16), Cut(32, 4)); seal = new Gcm(Cut(16, 16), Cut(36, 4)); var w = waiting.ToArray(); waiting.Clear(); foreach (var r in w) if (Peer != null) Dtls(r, r.Length, Peer); };
            }
            else if (kind == 20 && stage == At.Sent && master != null)
            {
                var want = Prf(master, "client finished", TalkHash(), 12); int diff = m.Length ^ 12; for (int i = 0; i < 12 && i < m.Length; i++) diff |= want[i] ^ m[i]; if (diff != 0) { Trouble = "finish"; Reset(); return; } Message(20, seq, m);
                var l = new List<byte>(); Record(l, 20, new byte[] { 1 }); stage = At.Keyed; Record(l, 22, Message(20, 4, Prf(master, "server finished", TalkHash(), 12))); last = l.ToArray(); SendFlight(last); stage = At.Up;
            }
        }
        void Hello(int seq, byte[] m)
        {
            int at = 34; if (m.Length < 40) return; farRandom = new byte[32]; Buffer.BlockCopy(m, 2, farRandom, 0, 32); at += 1 + m[at]; at += 1 + m[at]; int ciphers = G16(m, at); at += 2; bool ours = false, renew = false; for (int i = 0; i < ciphers && at + i + 1 < m.Length; i += 2) { int c = G16(m, at + i); ours |= c == 0xC02B; renew |= c == 0xFF; } at += ciphers; at += 1 + m[at]; extended = false;
            if (at + 2 <= m.Length) { int end = Math.Min(m.Length, at + 2 + G16(m, at)); at += 2; while (at + 4 <= end) { int k = G16(m, at); if (k == 0x17) extended = true; if (k == 0xFF01) renew = true; at += 4 + G16(m, at + 2); } } if (!ours) { Trouble = "cipher"; Reset(); return; }
            talk.Clear(); Message(1, seq, m); random = Some(32); var ext = new List<byte>(); if (renew) ext.AddRange(new byte[] { 0xFF, 1, 0, 1, 0 }); if (extended) ext.AddRange(new byte[] { 0, 0x17, 0, 0 }); ext.AddRange(new byte[] { 0, 11, 0, 2, 1, 0 }); byte[] sig = null, curve = Join(new byte[] { 3, 0, 0x17, 65 }, ephPoint); stage = At.Sent; saidAt = now;
            work = Task.Run(() => sig = Ecdsa(Join(farRandom, random, curve))); then = () =>
            {
                var l = new List<byte>(); Record(l, 22, Message(2, 0, Join(new byte[] { 254, 253 }, random, new byte[] { 0, 0xC0, 0x2B, 0, 0, (byte)ext.Count }, ext.ToArray()))); int c = cert.Length; Record(l, 22, Message(11, 1, Join(new byte[] { 0, (byte)(c + 3 >> 8), (byte)(c + 3), 0, (byte)(c >> 8), (byte)c }, cert)));
                Record(l, 22, Message(12, 2, Join(curve, new byte[] { 4, 3, (byte)(sig.Length >> 8), (byte)sig.Length }, sig))); Record(l, 22, Message(14, 3, new byte[0])); flight = l.ToArray(); SendFlight(flight);
            };
        }

        // ================================================================ SCTP inside, only what an unordered channel without repeats needs (RFC 9260, 8831, 3758)
        uint tagFar, tagNear, tsn, farCum, farAcked; bool heardData, sackDue; readonly SortedSet<uint> above = new SortedSet<uint>(); readonly Queue<(uint tsn, double at)> sent = new Queue<(uint, double)>(); uint skip; bool skipDue; double sackAt, skipAt;
        void Forget() { tagFar = 0; heardData = sackDue = skipDue = false; above.Clear(); sent.Clear(); }
        static bool After(uint a, uint b) => (int)(a - b) > 0;
        void Emit(uint tag, byte[] chunks, int n)
        {
            var b = new byte[12 + n]; P16(b, 0, 5000); P16(b, 2, 5000); P32(b, 4, tag); Buffer.BlockCopy(chunks, 0, b, 12, n); uint c = Crc(crcC, b, 0, b.Length); b[8] = (byte)c; b[9] = (byte)(c >> 8); b[10] = (byte)(c >> 16); b[11] = (byte)(c >> 24); var l = new List<byte>(b.Length + 40); Record(l, 23, b); var a = l.ToArray(); Say(a, a.Length);
        }
        void Sctp(byte[] b, int at, int n)
        {
            if (n < 16) return; uint tag = G32(b, at + 4); int end = at + n; for (int c = at + 12; c + 4 <= end;)
            {
                int kind = b[c], flags = b[c + 1], len = G16(b, c + 2); if (len < 4 || c + len > end) return;
                if (kind == 1 && len >= 20)
                {   // the browser opens; also again when it did not hear the answer
                    if (tagFar != G32(b, c + 4) || tagNear == 0) { Forget(); tagFar = G32(b, c + 4); tagNear = G32(Some(4), 0) | 1; tsn = G32(Some(4), 0); farAcked = tsn - 1; Open = false; } farCum = G32(b, c + 16) - 1; var r = new byte[44]; r[0] = 2; P16(r, 2, 44); P32(r, 4, tagNear); P32(r, 8, 1 << 20); P16(r, 12, 65535); P16(r, 14, 65535); P32(r, 16, tsn);
                    P16(r, 20, 0xC000); P16(r, 22, 4); P16(r, 24, 0x8008); P16(r, 26, 5); r[28] = 192; P16(r, 32, 7); P16(r, 34, 12); P32(r, 36, tagNear); P32(r, 40, tagFar); Emit(tagFar, r, 44);
                }
                else if (tag != tagNear) return;
                else if (kind == 10) { Emit(tagFar, new byte[] { 11, 0, 0, 4 }, 4); Open = true; }
                else if (kind == 0 && len > 16)
                {
                    uint t = G32(b, c + 4); bool fresh = After(t, farCum) && !above.Contains(t); if (fresh) { above.Add(t); Pull(); } sackDue = true; if (fresh && (flags & 3) == 3 && G32(b, c + 12) != 50) Got?.Invoke(b, c + 16, len - 16);
                }
                else if (kind == 3 && len >= 16) { uint a = G32(b, c + 4); if (After(a, farAcked)) farAcked = a; }
                else if (kind == 192 && len >= 8) { uint t = G32(b, c + 4); if (After(t, farCum)) { farCum = t; above.RemoveWhere(x => !After(x, farCum)); Pull(); } sackDue = true; }
                else if (kind == 4) { var r = new byte[len]; Buffer.BlockCopy(b, c, r, 0, len); r[0] = 5; Emit(tagFar, r, len); }
                else if (kind == 6 || kind == 7) { Trouble = "channel closed"; Open = false; tagNear = 0; if (kind == 7) Emit(tagFar, new byte[] { 8, 0, 0, 4 }, 4); return; }
                c += len + 3 & ~3;
            }
        }
        void Pull() { while (above.Remove(farCum + 1)) farCum++; }
        /// <summary>Confirms what arrived and tells the browser not to wait for packets that got lost.</summary>
        void Flush()
        {
            if (sackDue && now - sackAt > .04) { sackAt = now; sackDue = false; var g = new List<(int, int)>(); foreach (var t in above) { int d = (int)(t - farCum); if (d > 60000) break; if (g.Count > 0 && g[g.Count - 1].Item2 == d - 1) g[g.Count - 1] = (g[g.Count - 1].Item1, d); else if (g.Count < 20) g.Add((d, d)); else break; } var r = new byte[16 + g.Count * 4]; r[0] = 3; P16(r, 2, r.Length); P32(r, 4, farCum); P32(r, 8, 1 << 20); P16(r, 12, g.Count); for (int i = 0; i < g.Count; i++) { P16(r, 16 + i * 4, g[i].Item1); P16(r, 18 + i * 4, g[i].Item2); } Emit(tagFar, r, r.Length); }
            while (sent.Count > 0 && (now - sent.Peek().at > .15 || !After(sent.Peek().tsn, farAcked))) { skip = sent.Dequeue().tsn; skipDue = true; }
            if (skipDue && now - skipAt > .1) { skipAt = now; if (After(skip, farAcked)) { var r = new byte[8]; r[0] = 192; P16(r, 2, 8); P32(r, 4, skip); Emit(tagFar, r, 8); } else skipDue = false; }
        }
        public bool Send(byte[] b, int n)
        {
            if (!Open || n > 1150) return false; int len = 16 + n; var r = new byte[len + 3 & ~3]; r[1] = 7; P16(r, 2, len); P32(r, 4, tsn); P32(r, 12, 53); Buffer.BlockCopy(b, 0, r, 16, n); sent.Enqueue((tsn, now)); tsn++; Emit(tagFar, r, r.Length); return true;
        }
        public void Bye() { if (stage != At.Up) return; if (Open) Emit(tagFar, new byte[] { 6, 0, 0, 4 }, 4); var l = new List<byte>(); Record(l, 21, new byte[] { 1, 0 }); var a = l.ToArray(); Say(a, a.Length); Open = false; }
    }
}
