using UnityEngine;

namespace Padel
{
    /// <summary>Small synthesised sound set, so the prototype ships without audio files.</summary>
    public class Sfx : MonoBehaviour
    {
        AudioClip step, squeak, hit, smash, floor, glass, mesh, net, good, bad; AudioSource[] pool; int next; AudioSource murmur, applause, cheer; float excite, cheerLevel, hush = 1;
        const int Rate = 44100;

        void Awake()
        {
            pool = new AudioSource[14];
            for (int i = 0; i < pool.Length; i++) { var g = new GameObject("Voice " + i); g.transform.SetParent(transform); pool[i] = g.AddComponent<AudioSource>(); pool[i].spatialBlend = .55f; pool[i].minDistance = 9; pool[i].playOnAwake = false; }
            racket = new GameObject("Racket voice").AddComponent<AudioSource>(); racket.transform.SetParent(transform); racket.spatialBlend = .45f; racket.minDistance = 10; racket.playOnAwake = false; racket.priority = 0;
            hit = Tone("hit", .16f, 26, .55f, 420, 760, 1180); smash = Tone("smash", .22f, 18, .8f, 300, 610, 990);
            floor = Tone("floor", .09f, 48, .35f, 190, 330); glass = Tone("glass", .30f, 14, .25f, 240, 1480, 2230, 3170);
            mesh = Tone("mesh", .45f, 9, .7f, 610, 1370, 2110, 2950); net = Tone("net", .18f, 24, .9f, 120, 170);
            step = Tone("step", .07f, 60, .5f, 95, 140); squeak = Tone("squeak", .10f, 26, .02f, 1650, 2480);
            murmur = Loop("Murmur", CrowdBed(6f, false)); applause = Loop("Applause", Claps(4f)); cheer = Loop("Cheer", CrowdBed(5f, true));
            music = Voice("Music"); music.loop = true; ui = Voice("Interface"); sting = Voice("Jingle"); menuMusic = Resources.Load<AudioClip>("music_menu"); calmMusic = Resources.Load<AudioClip>("music_calm"); intro = Resources.Load<AudioClip>("music_intro"); win = Resources.Load<AudioClip>("music_win"); lose = Resources.Load<AudioClip>("music_lose");
            click = new[] { Tone("move", .05f, 70, .1f, 900, 1350), Tone("step1", .06f, 60, .1f, 1150, 1720), Tone("accept", .16f, 22, .05f, 660, 990, 1320), Tone("back", .13f, 26, .05f, 520, 390) }; wipe = Tone("wipe", .4f, 7, 1.2f, 90, 140);
            good = Tone("good", .5f, 6, 0, 523, 659, 784); bad = Tone("bad", .45f, 7, 0, 196, 233);
        }
        AudioSource Voice(string n) { var g = new GameObject(n); g.transform.SetParent(transform); var s = g.AddComponent<AudioSource>(); s.spatialBlend = 0; s.playOnAwake = false; s.ignoreListenerPause = true; s.priority = 1; return s; }
        AudioSource music, ui, sting; AudioClip menuMusic, calmMusic, intro, win, lose, wipe; AudioClip[] click; int want; float level; static float Fx => Profile.Effects * .1f;
        /// <summary>0 none, 1 menu theme, 2 calm theme.</summary>
        public void Music(int k) => want = k;
        public void Click(int k) => ui.PlayOneShot(click[k], .35f * Fx); public void Wipe() => ui.PlayOneShot(wipe, .5f * Fx);
        /// <summary>0 match introduction, 1 win, 2 defeat.</summary>
        public void Sting(int k) { sting.clip = k == 0 ? intro : k == 1 ? win : lose; sting.volume = .62f * Profile.Music * .1f; sting.Play(); } public void StopSting() => sting.Stop();
        void Update()
        {
            var c = want == 1 ? menuMusic : want == 2 ? calmMusic : null; float dt = Time.unscaledDeltaTime; if (music.clip != c || !c) { level = Mathf.MoveTowards(level, 0, dt * 1.4f); if (level <= 0) { music.clip = c; if (c) music.Play(); else music.Stop(); } } else level = Mathf.MoveTowards(level, 1, dt * .9f);
            music.volume = level * (want == 2 ? .30f : .42f) * Profile.Music * .1f;
        }
        static AudioClip Tone(string name, float len, float decay, float noise, params float[] f)
        {
            int n = (int)(len * Rate); var d = new float[n]; var r = new System.Random(name.Length * 31 + n); float lp = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate, s = 0; for (int k = 0; k < f.Length; k++) s += Mathf.Sin(6.2832f * f[k] * t) * Mathf.Exp(-decay * (1 + k * .35f) * t) / (k + 1.3f);
                lp += ((float)r.NextDouble() * 2 - 1 - lp) * .45f; d[i] = (s * .5f + lp * noise * Mathf.Exp(-decay * 2.6f * t)) * Mathf.Min(1, i / 40f) * Mathf.Min(1, (n - i) / 400f) * .7f;
            }
            var c = AudioClip.Create(name, n, 1, Rate, false); c.SetData(d, 0); return c;
        }
        AudioSource Loop(string n, AudioClip c) { var g = new GameObject(n); g.transform.SetParent(transform); var s = g.AddComponent<AudioSource>(); s.clip = c; s.loop = true; s.volume = 0; s.spatialBlend = 0; s.Play(); return s; }
        // Many overlapping voices: glottal pulses through moving vowel formants, plus breath noise.
        static AudioClip CrowdBed(float len, bool loud)
        {
            int n = (int)(len * Rate), voices = loud ? 26 : 34; var d = new float[n]; var r = new System.Random(loud ? 5 : 9); float R(float a, float b) => a + (b - a) * (float)r.NextDouble();
            for (int v = 0; v < voices; v++)
            {
                int start = r.Next(n), dur = (int)(R(loud ? 1.4f : .25f, loud ? 3f : .9f) * Rate), words = loud ? 1 : 5; float f0 = R(95, 250) * (loud ? 1.5f : 1), ph = 0, y1 = 0, y2 = 0, z1 = 0, z2 = 0;
                for (int w = 0; w < words; w++, start += (int)(dur * R(1.0f, 1.8f)))
                {
                    float F1 = R(380, 780), F2 = R(900, 2000), g = R(.5f, 1), bend = R(-.15f, .2f);
                    for (int i = 0; i < dur; i++)
                    {
                        float u = i / (float)dur, env = Mathf.Sin(Mathf.PI * u); env *= loud ? 1 : .6f + .4f * Mathf.Sin(u * 40); ph += f0 * (1 + bend * u + .02f * Mathf.Sin(i * .0008f)) / Rate; if (ph > 1) ph -= 1;
                        float x = (ph < .4f ? 1 - ph * 5 : -.25f) + R(-.25f, .25f);
                        float a1 = 2 * .985f * Mathf.Cos(6.2832f * F1 / Rate), o = x + a1 * y1 - .970f * y2; y2 = y1; y1 = o; float a2 = 2 * .98f * Mathf.Cos(6.2832f * F2 / Rate), q = x + a2 * z1 - .960f * z2; z2 = z1; z1 = q;
                        d[(start + i) % n] += (o * .03f + q * .02f) * env * g;
                    }
                }
            }
            return Finish(loud ? "cheer" : "murmur", d);
        }
        static AudioClip Claps(float len)
        {
            int n = (int)(len * Rate); var d = new float[n]; var r = new System.Random(3);
            for (int p = 0; p < 60; p++)
            {
                float rate = 3.2f + (float)r.NextDouble() * 1.8f, off = (float)r.NextDouble(), tone = .25f + (float)r.NextDouble() * .5f, g = .3f + (float)r.NextDouble() * .7f; int count = Mathf.RoundToInt(len * rate);
                for (int c = 0; c < count; c++) { int s = (int)((c + off + (float)r.NextDouble() * .12f) / count * n); float lp = 0; for (int i = 0; i < 900; i++) { lp += ((float)r.NextDouble() * 2 - 1 - lp) * tone; d[(s + i) % n] += lp * g * Mathf.Exp(-i * .009f); } }
            }
            return Finish("applause", d);
        }
        static AudioClip Finish(string name, float[] d) { float m = 1e-4f; foreach (var x in d) m = Mathf.Max(m, Mathf.Abs(x)); for (int i = 0; i < d.Length; i++) d[i] = (float)System.Math.Tanh(d[i] / m * 2.4f) * .6f; var c = AudioClip.Create(name, d.Length, 1, Rate, false); c.SetData(d, 0); return c; }

        /// <summary>Crowd reaction, 0..1. It decays by itself.</summary>
        public void React(float power) { excite = Mathf.Max(excite, power); if (power > .45f) cheerLevel = Mathf.Max(cheerLevel, power); }
        public void Tick(float dt, bool rally, bool menu)
        {
            excite = Mathf.MoveTowards(excite, 0, dt * .28f); cheerLevel = Mathf.MoveTowards(cheerLevel, 0, dt * .5f); hush = Mathf.MoveTowards(hush, menu ? .35f : rally ? .45f : 1, dt * .8f);
            float fans = Profile.Fans * .1f; murmur.volume = .13f * hush * fans; applause.volume = Mathf.Clamp01(excite * 1.3f) * .40f * (menu ? .3f : 1) * fans; cheer.volume = cheerLevel * cheerLevel * .48f * (menu ? .3f : 1) * fans;
        }
        public void Step(Vector3 p, float speed) { if (speed < 1.2f) return; Play(step, p, .05f + speed * .035f, 1); if (speed > 3f && Random.value < .10f) Play(squeak, p, .05f, Random.Range(.85f, 1.2f)); }
        void Play(AudioClip c, Vector3 p, float v, float pitch) { var s = pool[next++ % pool.Length]; s.transform.position = p; s.clip = c; s.volume = Mathf.Clamp01(v) * Fx; s.pitch = pitch * Random.Range(.96f, 1.04f); s.Play(); }
        /// <summary>The racket is the most important sound: it has its own voice, and bounces close to it are turned down.</summary>
        public void Hit(Vector3 p, bool hard) { lastHit = Time.time; racket.transform.position = p; racket.clip = hard ? smash : hit; racket.volume = (hard ? 1 : .8f) * Fx; racket.pitch = Random.Range(.96f, 1.04f); racket.Play(); }
        AudioSource racket; float lastHit = -9;
        public void Contact(BallEvent e, Vector3 p, float speed)
        {
            if (speed < .8f) return; float v = Mathf.InverseLerp(0, 14, speed); if (Time.time - lastHit < .09f) v *= .3f;
            if (e == BallEvent.Floor) Play(floor, p, .25f + v * .6f, 1); else if (e == BallEvent.Glass) Play(glass, p, .2f + v * .6f, 1);
            else if (e == BallEvent.Mesh) Play(mesh, p, .2f + v * .6f, 1); else if (e == BallEvent.Net || e == BallEvent.Cord) Play(net, p, .5f, 1);
        }
        public void Point(bool won) => Play(won ? good : bad, Camera.main ? Camera.main.transform.position : Vector3.zero, .4f, 1);
    }
}
