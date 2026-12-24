#if UNITY_WEBGL && !UNITY_EDITOR
using System;
using System.Runtime.InteropServices;
using System.Text;

namespace Padel
{
    /// <summary>The bridge to the browser (Plugins/WebGL/PadelNet.jslib): key, meeting point and data channel. Everything is asked every frame, nothing calls back.</summary>
    public static class Web
    {
        const string L = "__Internal";
        [DllImport(L)] public static extern void PadelKey(string code, string salt); [DllImport(L)] public static extern int PadelKeyRead(byte[] b); [DllImport(L)] public static extern void PadelCopy(string s); [DllImport(L)] public static extern int PadelPage(byte[] b, int max); [DllImport(L)] public static extern int PadelInvited(byte[] b, int max);
        [DllImport(L)] public static extern void PadelListen(string url, string topic); [DllImport(L)] public static extern void PadelPost(string text); [DllImport(L)] public static extern int PadelNote(byte[] b, int max); [DllImport(L)] public static extern void PadelDeaf();
        [DllImport(L)] public static extern void PadelOffer(); [DllImport(L)] public static extern void PadelAnswer(string s); [DllImport(L)] public static extern void PadelRemote(string s); [DllImport(L)] public static extern int PadelLocal(byte[] b, int max); [DllImport(L)] public static extern int PadelState(); [DllImport(L)] public static extern int PadelSend(byte[] b, int n); [DllImport(L)] public static extern int PadelTake(byte[] b, int max); [DllImport(L)] public static extern void PadelHang();
        static readonly byte[] paper = new byte[12000];
        public static string Text(int n) => n > 0 ? Encoding.UTF8.GetString(paper, 0, n) : null;
        /// <summary>The address of this page, and the code when somebody came through an invitation.</summary>
        public static string Page() => Text(PadelPage(paper, paper.Length)); public static string Invited() => Text(PadelInvited(paper, paper.Length));
        public static Func<byte[]> Derive(string code) { PadelKey(code, Link.Salt); return () => { var b = new byte[44]; int n = PadelKeyRead(b); if (n < 0) throw new InvalidOperationException("no cryptography"); return n == 44 ? b : null; }; }

        public class Notes : IBoard
        {
            static readonly string[] Places = { "wss://broker.emqx.io:8084/mqtt", "wss://broker.hivemq.com:8884/mqtt" };      // the same two as in Board.cs
            public void Listen(string topic) { foreach (var p in Places) PadelListen(p, topic); }
            public void Post(string topic, string text) => PadelPost(text);
            public bool Read(out string text) { text = Web.Text(PadelNote(paper, paper.Length)); return text != null; } public void Close() => PadelDeaf();
        }
        public class Channel : IPeer
        {
            public void Offer() => PadelOffer(); public void Answer(string s) => PadelAnswer(s); public void Remote(string s) => PadelRemote(s); public string Local() => Web.Text(PadelLocal(paper, paper.Length)); public int State => PadelState(); public bool Send(byte[] b, int n) => PadelSend(b, n) == 1; public int Read(byte[] b) => PadelTake(b, b.Length); public void Close() => PadelHang();
        }
    }
}
#endif
