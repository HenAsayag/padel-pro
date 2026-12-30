using System.Collections.Generic;
using UnityEngine;

namespace Padel
{
    /// <summary>Everything that can be heard: racket, ball, glass, shoes, people, menus and music.</summary>
    public class Sfx : MonoBehaviour
    {
        AudioSource[] pool; int next; AudioSource murmur, applause, cheer; float excite, cheerLevel, hush = 1;

        void Awake()
        {
            Load(); pool = new AudioSource[16];
            for (int i = 0; i < pool.Length; i++) { var g = new GameObject("Voice " + i); g.transform.SetParent(transform); pool[i] = g.AddComponent<AudioSource>(); pool[i].spatialBlend = .55f; pool[i].minDistance = 9; pool[i].playOnAwake = false; }
            racket = new GameObject("Racket voice").AddComponent<AudioSource>(); racket.transform.SetParent(transform); racket.spatialBlend = .45f; racket.minDistance = 10; racket.playOnAwake = false; racket.priority = 0;
            murmur = Loop("Murmur", Any("murmur")); applause = Loop("Applause", Any("applause")); cheer = Loop("Cheer", Any("cheer"));
            music = Voice("Music"); music.loop = true; ui = Voice("Interface"); sting = Voice("Jingle"); menuMusic = Resources.Load<AudioClip>("music_menu"); calmMusic = Resources.Load<AudioClip>("music_calm"); intro = Resources.Load<AudioClip>("music_intro"); win = Resources.Load<AudioClip>("music_win"); lose = Resources.Load<AudioClip>("music_lose");
        }
        AudioSource Voice(string n) { var g = new GameObject(n); g.transform.SetParent(transform); var s = g.AddComponent<AudioSource>(); s.spatialBlend = 0; s.playOnAwake = false; s.ignoreListenerPause = true; s.priority = 1; return s; }
        AudioSource music, ui, sting; AudioClip menuMusic, calmMusic, intro, win, lose; int want; float level; static float Fx => Profile.Effects * .1f;
        /// <summary>0 none, 1 menu theme, 2 calm theme.</summary>
        public void Music(int k) => want = k;
        public void Click(int k) => ui.PlayOneShot(all["ui"][k], .55f * Fx); public void Wipe() => ui.PlayOneShot(Any("wipe"), .4f * Fx);
        /// <summary>0 match introduction, 1 win, 2 defeat.</summary>
        public void Sting(int k) { sting.clip = k == 0 ? intro : k == 1 ? win : lose; sting.volume = .62f * Profile.Music * .1f; sting.Play(); } public void StopSting() => sting.Stop();
        void Update()
        {
            var c = want == 1 ? menuMusic : want == 2 ? calmMusic : null; float dt = Profile.Step; if (music.clip != c || !c) { level = Mathf.MoveTowards(level, 0, dt * 1.4f); if (level <= 0) { music.clip = c; if (c) music.Play(); else music.Stop(); } } else level = Mathf.MoveTowards(level, 1, dt * .9f);
            music.volume = level * (want == 2 ? .30f : .42f) * Profile.Music * .1f;
        }
        /// <summary>The clips of Resources/Sound: small bodies that were struck, worked out by padel-web/src/sound/make.py. Several of every kind, so that no two strokes sound the same.</summary>
        void Load()
        {
            var a = Resources.Load<TextAsset>("Sound"); using var r = new System.IO.BinaryReader(new System.IO.MemoryStream(a.bytes)); int count = r.ReadInt32();
            for (int k = 0; k < count; k++) { string n = System.Text.Encoding.ASCII.GetString(r.ReadBytes(r.ReadByte())); int rate = r.ReadInt32(), len = r.ReadInt32(); var b = r.ReadBytes(len * 2); var d = new float[len]; for (int i = 0; i < len; i++) d[i] = (short)(b[i * 2] | b[i * 2 + 1] << 8) / 32768f; var c = AudioClip.Create(n, len, 1, rate, false); c.SetData(d, 0); string kind = n.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9'); if (!all.TryGetValue(kind, out var l)) all[kind] = l = new List<AudioClip>(); l.Add(c); }
            Resources.UnloadAsset(a);
        }
        readonly Dictionary<string, List<AudioClip>> all = new Dictionary<string, List<AudioClip>>(); readonly Dictionary<string, int> last = new Dictionary<string, int>();
        /// <summary>One of the clips of a kind, never the same twice in a row.</summary>
        AudioClip Any(string kind) { var l = all[kind]; last.TryGetValue(kind, out int was); int k = l.Count < 2 ? 0 : (was + 1 + Random.Range(0, l.Count - 1)) % l.Count; last[kind] = k; return l[k]; }
        AudioSource Loop(string n, AudioClip c) { var g = new GameObject(n); g.transform.SetParent(transform); var s = g.AddComponent<AudioSource>(); s.clip = c; s.loop = true; s.volume = 0; s.spatialBlend = 0; s.Play(); return s; }
        /// <summary>Crowd reaction, 0..1. It decays by itself.</summary>
        public void React(float power) { excite = Mathf.Max(excite, power); if (power > .45f) cheerLevel = Mathf.Max(cheerLevel, power); }
        public void Tick(float dt, bool rally, bool menu)
        {
            excite = Mathf.MoveTowards(excite, 0, dt * .28f); cheerLevel = Mathf.MoveTowards(cheerLevel, 0, dt * .5f); hush = Mathf.MoveTowards(hush, menu ? .35f : rally ? .45f : 1, dt * .8f);
            float fans = Profile.Fans * .1f; murmur.volume = .13f * hush * fans; applause.volume = Mathf.Clamp01(excite * 1.3f) * .40f * (menu ? .3f : 1) * fans; cheer.volume = cheerLevel * cheerLevel * .48f * (menu ? .3f : 1) * fans;
        }
        public void Step(Vector3 p, float speed) { if (speed < 1.2f) return; Play(Any("step"), p, .10f + speed * .045f, Random.Range(.94f, 1.06f)); if (speed > 4.2f && Random.value < .10f) Play(Any("slide"), p, .16f, 1); }
        /// <summary>The racket goes through the air just before it meets the ball.</summary>
        public void Swing(Vector3 p, bool hard) => Play(Any("air"), p, hard ? .42f : .16f, hard ? .92f : 1.12f);
        void Play(AudioClip c, Vector3 p, float v, float pitch) { var s = pool[next++ % pool.Length]; s.transform.position = p; s.clip = c; s.volume = Mathf.Clamp01(v) * Fx; s.pitch = pitch * Random.Range(.96f, 1.04f); s.Play(); }
        /// <summary>The racket is the most important sound: it has its own voice, and bounces close to it are turned down.</summary>
        public void Hit(Vector3 p, bool hard, bool gentle = false) { lastHit = Time.time; racket.transform.position = p; racket.clip = Any(hard ? "smash" : gentle ? "soft" : "hit"); racket.volume = (hard ? 1 : gentle ? .55f : .8f) * Fx; racket.pitch = Random.Range(.97f, 1.03f); racket.Play(); }
        AudioSource racket; float lastHit = -9;
        public void Contact(BallEvent e, Vector3 p, float speed)
        {
            if (speed < .8f) return; float v = Mathf.InverseLerp(0, 14, speed); v = .12f + .88f * Mathf.Pow(v, .8f); if (Time.time - lastHit < .09f) v *= .3f; float pitch = .96f + .06f * v;      // a harder blow is louder and a little brighter
            if (e == BallEvent.Floor) Play(Any("floor"), p, v * .85f, pitch); else if (e == BallEvent.Glass) Play(Any("glass"), p, v * .80f, pitch);
            else if (e == BallEvent.Mesh) Play(Any("mesh"), p, v * .75f, pitch); else if (e == BallEvent.Net || e == BallEvent.Cord) Play(Any("net"), p, .25f + v * .4f, 1);
        }
        public void Point(bool won) => Play(Any(won ? "good" : "bad"), Camera.main ? Camera.main.transform.position : Vector3.zero, .28f, 1);
    }
}
