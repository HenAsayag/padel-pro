using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Padel
{
    /// <summary>Scene entry point: reads input, ticks the match and updates characters, ball, camera and HUD.</summary>
    public partial class Game : MonoBehaviour
    {
        public GameObject[] characterPrefabs; public Transform ball; public Camera cam; public Material markerMaterial; public Crowd crowd; public Venue venue;
        MatchSim sim; readonly CharacterView[] views = new CharacterView[4]; Hud hud; Sfx sfx; Athlete me; Fall landing; Transform spot; TrailRenderer trail; Material spotMat;
        bool demo, paused; Replay replay; float hold; Camera closeUp; CharacterView star; float starTime; float shakeLeft, shakeSize; Vector3 camPos, camLook; Fx fx;
        bool padUsed;
        MatchSim saved; TouchPad touch; Transform target; Material targetMat; int[] who = { 0, 1, 2, 3 }; bool swapDue, busy;
        static readonly (string name, int fps, int height)[] Quality = { ("Saver, 30 / 540p", 30, 540), ("Balanced, 60 / 900p", 60, 900), ("High, 60 / 1080p", 60, 1080), ("Ultra", 0, 9999) };

        void Start()
        {
            var args = Environment.GetCommandLineArgs(); int shots = Array.IndexOf(args, "-padelShots"); Profile.Frozen = shots >= 0; SetQuality(Profile.Quality); if (Application.isMobilePlatform) Screen.sleepTimeout = SleepTimeout.NeverSleep; padUsed = Profile.Tv;
            hud = new GameObject("HUD").AddComponent<Hud>(); sfx = new GameObject("Sound").AddComponent<Sfx>(); menu = new GameObject("Menu").AddComponent<Menu>(); menu.Sound = sfx.Click; fx = new GameObject("Effects").AddComponent<Fx>(); fx.Build(venue.parts.fx);
            touch = hud.gameObject.AddComponent<TouchPad>(); touch.Build(hud.Canvas); touch.Far = px => mode == Mode.Play && me != null && cam && MarkAt(px, out _, .12f);
            landing = Fall.Make(venue.parts.fx); spot = Marker("Contact spot", .34f, out spotMat); BuildSoft(); target = Marker("Target", 1.3f, out targetMat); foreach (var q in new[] { .45f, .9f }) { var inner = Marker("Ring", q, out var im); im.color = new Color(1, .95f, .62f, .8f); inner.SetParent(target, false); inner.localRotation = Quaternion.identity; inner.gameObject.SetActive(true); } targetMat.color = new Color(1, 1, 1, .9f);
            CharacterView.Holds = id => Profile.Names == null && id == Profile.Player ? Club.Racket : -1;
            trail = ball.gameObject.AddComponent<TrailRenderer>(); trail.time = .20f; trail.startWidth = .06f; trail.endWidth = 0; trail.material = new Material(markerMaterial) { color = new Color(.9f, 1f, .3f, .35f) }; trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            closeUp = new GameObject("Close-up").AddComponent<Camera>(); closeUp.CopyFrom(cam); closeUp.depth = cam.depth + 1; closeUp.farClipPlane = 60; closeUp.fieldOfView = 24; closeUp.rect = new Rect(.0175f, .56f, .19f, .34f); closeUp.enabled = true;   // drawn once at start so its first real use does not stutter
            fill = new GameObject("Portrait light").AddComponent<Light>(); fill.type = LightType.Point; fill.range = 7; fill.color = new Color(1, .95f, .88f); fill.enabled = false;
            ballRender = ball.GetComponentInChildren<Renderer>(); ballSize = ball.localScale; flashLight = new GameObject("Hit flash").AddComponent<Light>(); flashLight.type = LightType.Point; flashLight.range = 2.2f; flashLight.color = new Color(1, .97f, .75f); flashLight.enabled = false;
            replay = new Replay(); lab = Array.IndexOf(args, "-padelMotion") >= 0; desktop = Mac && Screen.fullScreen ? new Vector2Int(Screen.width, Screen.height) : new Vector2Int(Display.main.systemWidth, Display.main.systemHeight); if (!Profile.Web && !Mac && !Array.Exists(args, a => a.StartsWith("-padel")) && Screen.fullScreen) FullSize();   /* a Mac already starts in the real size of its screen */ StartCoroutine(Boot(shots >= 0 && shots + 1 < args.Length ? args[shots + 1] : null)); int film = Array.IndexOf(args, "-padelMotion"); if (film >= 0 && film + 1 < args.Length) { Profile.Frozen = true; StartCoroutine(Motion(args[film + 1])); }
            int pages = Array.IndexOf(args, "-padelMenus"); if (pages >= 0 && pages + 1 < args.Length) { Profile.Frozen = true; StartCoroutine(Menus(args[pages + 1])); }
            int art = Array.IndexOf(args, "-padelArt"); if (art >= 0 && art + 1 < args.Length) { Profile.Frozen = true; StartCoroutine(Art(args[art + 1], art + 2 < args.Length && char.IsDigit(args[art + 2][0]) ? args[art + 2] : "012")); } int race = Array.IndexOf(args, "-padelSpeed"); if (race >= 0 && race + 1 < args.Length) { Profile.Frozen = true; StartCoroutine(Speed(args[race + 1])); }
            int art3 = Array.IndexOf(args, "-padelSkills"); if (art3 >= 0 && art3 + 1 < args.Length) { Profile.Frozen = true; StartCoroutine(SkillCheck(args[art3 + 1])); } int bits = Array.IndexOf(args, "-padelParts"); if (bits >= 0 && bits + 1 < args.Length) { Profile.Frozen = true; StartCoroutine(Parts(args[bits + 1])); }
            int line = Array.IndexOf(args, "-padelNet"); if (line >= 0 && line + 1 < args.Length) { var q = args[line + 1].Split(','); float N(int i) => float.Parse(q[i], System.Globalization.CultureInfo.InvariantCulture); Link.Slow = N(0); Link.Jitter = N(1); Link.Loss = loss = N(2); } int given = Array.IndexOf(args, "-padelCode"); if (given >= 0 && given + 1 < args.Length) Link.Fixed = args[given + 1]; int two = Array.IndexOf(args, "-padelDuel"); if (two >= 0 && two + 2 < args.Length) { Profile.Frozen = true; StartCoroutine(DuelTest(args[two + 1], args[two + 2] == "host")); }
            int reel = Array.IndexOf(args, "-padelFilm"); if (reel >= 0 && reel + 2 < args.Length) { Profile.Frozen = true; StartCoroutine(Film(args[reel + 1], args[reel + 2])); }
            int cross = Array.IndexOf(args, "-padelHands"); if (cross >= 0 && cross + 1 < args.Length) { Profile.Frozen = true; StartCoroutine(HandsOnly(args[cross + 1])); }
            int near = Array.IndexOf(args, "-padelFaces"); if (near >= 0 && near + 1 < args.Length) { Profile.Frozen = true; StartCoroutine(Faces(args[near + 1])); }
        }
        void Hints() => hud.Hint(touch.On || ByTouch || !Profile.Hints || demo ? "" : KeyRow());
        /// <summary>The keys in use, for the row at the lower edge. Orders go to the partner only where there is one that the computer plays.</summary>
        string KeyRow()
        {
            bool p = padUsed, w = Profile.Web, mate = sim != null && !sim.Solo && sim.Drill == Drill.None && (duel == null || room.Versus); string s = p ? "Stick=Run, aim|A=Hit|Y=Lob|X=Smash" : w ? "Arrows=Run, aim|A=Hit|S=Lob|D=Smash" : "WASD=Run, aim|Space=Hit|L=Lob|K=Smash";
            return s + (p ? "|LT=Sprint" : "|Shift=Sprint") + (mate ? p ? "|D-pad=Partner" : "|E Q=Partner" : "") + (p ? "|Start=Pause" : w ? "|P=Pause" : "|Esc=Pause");
        }

        /// <summary>Frame rate and rendering height. The interface always stays at full resolution.</summary>
        void SetQuality(int q)
        {
            int quality = Mathf.Clamp(q, 0, 3); int fps = Quality[quality].fps; if (fps == 0) fps = Mathf.Clamp(Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value), 60, 165); QualitySettings.vSyncCount = Application.platform == RuntimePlatform.WindowsPlayer && Screen.fullScreenMode == FullScreenMode.ExclusiveFullScreen && Screen.currentResolution.refreshRateRatio.value < 62 && fps >= 60 ? 1 : 0; QualitySettings.skinWeights = SkinWeights.FourBones;   // phones and browsers start with two, which makes the shoulders pointed
            bool browser = Application.platform == RuntimePlatform.WebGLPlayer; Application.targetFrameRate = browser ? -1 : fps;   // a browser sets the pace itself
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset u)
            {
                if (Temporal()) { bool lean = Screen.height > 1500 && quality < 3; u.hdrColorBufferPrecision = lean ? HDRColorBufferPrecision._32Bits : HDRColorBufferPrecision._64Bits; venue.Lean(lean); Share(u, SharpHeight[quality] / (float)Mathf.Max(1, Screen.height)); first = step; }
                else { u.renderScale = scale = Mathf.Clamp((Profile.Slim ? SlimHeight[quality] : Quality[quality].height) / (float)Mathf.Max(1, Screen.height), .35f, 1); u.upscalingFilter = scale < .99f && !browser ? UpscalingFilterSelection.FSR : UpscalingFilterSelection.Auto; u.msaaSampleCount = Profile.Slim ? quality == 3 ? 4 : 2 : quality == 0 ? 2 : quality == 3 ? 8 : 4; }
            }
            slowness = 0; pace = 1f / Mathf.Min(60, fps);
        }
        static readonly int[] SlimHeight = { 540, 720, 900, 1440 }; static readonly string[] SlimNames = { "Saver, 30 fps", "Balanced", "High", "Ultra" };
        static readonly int[] SharpHeight = { 540, 720, 1080, 1440 }; int first, drawn; static readonly string[] SharpNames = { "Saver, 30 fps", "Balanced, 60 fps", "High, 60 fps", "Ultra" };
        float scale = 1, slowness, pace = 1 / 60f, average = 1 / 60f;
        float quick;
        /// <summary>A phone screen with 120 pictures a second makes the game run hot for nothing: every second picture is enough there. The controls are still read every time.</summary>
        void Rest() { if (!Application.isMobilePlatform || UnityEngine.Rendering.OnDemandRendering.renderFrameInterval > 1) return; quick = average < 1 / 88f ? quick + Time.unscaledDeltaTime : 0; if (quick > 2) UnityEngine.Rendering.OnDemandRendering.renderFrameInterval = 2; }
        /// <summary>Smooth movement comes first: when the computer or phone cannot keep up, the picture is drawn a little smaller.</summary>
        void KeepPace(float dt)
        {
            if (Profile.Frozen) return; if (drawn != Screen.height) { drawn = Screen.height; SetQuality(Profile.Quality); } if (dt > .2f) return; average = Mathf.Lerp(average, dt, .03f); if (Profile.Slim) Rest(); slowness = average > pace * 1.18f ? slowness + dt : 0; if (slowness < 2.5f || !(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset u)) return; if (way != Way.Plain) { slowness = 0; if (step < Mathf.Min(first + 2, Steps.Length - 1)) Step(u, step + 1); return; } if (u.renderScale <= scale * .62f) return;
            slowness = 0; u.renderScale = Mathf.Max(scale * .6f, u.renderScale * .88f); if (Application.platform != RuntimePlatform.WebGLPlayer) u.upscalingFilter = UpscalingFilterSelection.FSR;
        }

        void Pause(bool on)
        {
            if (paused == on || busy) return; paused = on; if (shaking != null) { shaking.ResetHaptics(); shaking = null; } hud.Veil(on); soft = false; if (on) { reticle.On = false; gauge.Step(false, null, "", 0); PausePage(); } else menu.Close(); sfx.Music(on || sim.Drill != Drill.None ? 2 : 0); venue.Focus(0); shakeLeft = 0; cam.transform.position = camPos; heldA = heldB = null; if (duel == null) for (int i = 0; i < 2; i++) sim.Feed(i, new PlayerInput { Cancel = true }); AudioListener.pause = on;
        }

        // Practice runs in its own match object; the real one waits untouched and is simply used again afterwards.
        void StartDrill(Drill d)
        {
            Pause(false); gained = 0; if (teach >= 0 && d != Drill.Spin + teach) StopTeaching(); if (sim.Drill == Drill.None) saved = demo ? null : sim; var o = sim; var s = new MatchSim(0, Environment.TickCount, true, d) { Difficulty = o.Difficulty, TimingHelp = Help[Profile.Level], Forgive = Kindness[Profile.Level], Feel = Club.Feel };
            for (int k = 0; k < 9; k++) { s.ContactOffset[k] = o.ContactOffset[k]; s.ShoulderOffset[k] = o.ShoulderOffset[k]; }
            demo = false; menu.Close(); mode = Mode.Play; hud.ShowPlay(true); Use(s); Hook(s); targetScore = 0; Hints(); sfx.Music(2); Card(); hud.Say("", "", 0);
        }
        static readonly float[] Kindness = { .95f, .72f, .55f }, Help = { 1.4f, 1.25f, 1.1f };
        static readonly string[] DrillHelp = { "", "{Holdsmash}, let go as the ball drops", "{Holdsmash}, let go in the green", "Let it come off the glass, then {holdsmash}", "{Holdsmash}, aim short and to the side", "Hold {hit}, let go in the green", "Hold {hit}, aim at the rings with {aim}", "{spin}, let go in the green", "{wall}, let go in the green", "{legs}, let go in the green" };
        void EndDrill() { Pause(false); lesson = -1; StopTeaching(); if (saved == null) { ToMenu(); return; } Use(saved); saved = null; sfx.Music(0); hud.Say("Back to the match", "", 1.5f); }
        void Use(MatchSim s) { sim = s; me = s.Players[0]; soft = false; tips = 0; replay.Clear(); hold = 0; star = null; starTime = 0; trail.Clear(); pointAge = 0; swapDue = false; camPos = CamGoal(out camLook); }

        void Build(bool auto, float skill, bool cup = false)
        {
            duel = null; demo = auto; int sets = Profile.Length == 2 && !cup ? 2 : 1; bool coins = placeOf >= 0 && !auto, quick = auto || cup || coins || Profile.Length == 0, solo = Profile.Solo && !auto && !cup; if (coins) sets = 1; sim = new MatchSim(auto ? -1 : 0, seed != 0 ? seed : Environment.TickCount, quick, Drill.None, sets, solo, coins ? Rounds : 3) { Difficulty = skill, TimingHelp = Help[Strength], Forgive = Kindness[Strength], Feel = auto ? default : Club.Feel };
            Team(auto ? null : sim.Players[0], Lineup(solo));
        }
        /// <summary>Puts the four players of the present match on the court. The first one is the person at this computer.</summary>
        void Team(Athlete mine, int[] list)
        {
            trail.time = Club.Trail == 0 ? .20f : .34f; trail.startWidth = Club.Trail == 0 ? .06f : .09f; trail.material.color = Club.Trail == 1 ? new Color(1f, .45f, .08f, .75f) : Club.Trail == 2 ? new Color(.45f, .85f, 1f, .75f) : new Color(.9f, 1f, .3f, .35f);
            me = mine; who = list; hud.Teams(who, faces, sim.Solo); swapDue = false; pointAge = 0;
            for (int i = 0; i < 4; i++)
            {
                if (views[i]) Destroy(views[i].gameObject);
                views[i] = Instantiate(characterPrefabs[Profile.Model(who[i])]).GetComponent<CharacterView>(); views[i].name = "Player " + (who[i] + 1); views[i].Dress(who[i], Profile.Kit(who[i]), venue);
            }
            replay.Clear(); hold = 0;
            for (int k = 1; k <= 8; k++) { Vector3 v = Vector3.zero, w = v; foreach (var c in views) { v += c.SampleContact((Swing)k, out var sh); w += sh; } sim.ContactOffset[k] = v / 4; sim.ShoulderOffset[k] = w / 4; }
            for (int i = 0; i < 4; i++) views[i].OnStep += (p, v) => sfx.Step(p, v);
            Hook(sim); camPos = CamGoal(out camLook); star = null; starTime = 0;
        }

        void Hook(MatchSim sim)
        {
            sim.OnHit += (p, s) =>
            {
                // split step: opponents hop as the ball is struck
                for (int i = 0; i < 4; i++) { var o = sim.Players[i]; if (o.Team != p.Team && o.Swing == Swing.None && new Vector2(o.Velocity.x, o.Velocity.z).magnitude < 2f) views[i].Play(Gesture.Split); }
                if (demo || sim.Drill != Drill.None) return; if (s == Shot.Save) { hud.Chip("Saved from outside the court!"); crowd.React(.4f); sfx.React(.5f); } else if (s == Shot.Kick) hud.Chip($"Kick smash {Mathf.RoundToInt(sim.LastKmh)} km/h"); else if (s == Shot.Smash) { if (p == me) hud.Chip($"{(p.Clean ? "Perfect smash" : "Smash")} {Mathf.RoundToInt(sim.LastKmh)} km/h"); sfx.React(.15f); } else if (s == Shot.Tween) { hud.Chip("Between the legs!"); crowd.React(.4f); sfx.React(.45f); } else if (p == me && p.Clean && sim.RallyHits > 1) hud.Chip("Perfect");
                if (sim.RallyHits == 14 || sim.RallyHits == 22) { crowd.React(.25f); sfx.React(.35f); }
            };
            sim.OnHit += Judge; sim.OnHit += Tally;
            sim.OnLet += () => { if (!demo) hud.Say("Let", "Serve again", 1.4f); };
            sim.OnHit += (p, s) => { bool big = s == Shot.Smash || s == Shot.Kick; sfx.Hit(sim.Ball.Pos, big, s is Shot.Drop or Shot.Chiquita); fx.Hit(sim.Ball.Pos, sim.Ball.Vel, big); if (big && mode == Mode.Play) { shakeLeft = .16f; shakeSize = Mathf.InverseLerp(60, 140, sim.LastKmh) * .10f + .03f; } trail.Clear(); flash = .09f; if (big && mode == Mode.Play && sim.LastKmh > 70) freeze = .045f; if (p == me) Rumble(big ? .75f : .25f, big ? .9f : .45f, big ? .20f : .09f); };
            sim.OnContact += (e, p, v) => { sfx.Contact(e, p, v); if (e == BallEvent.Floor) { fx.Bounce(p, v, venue.Dust); if (!demo && me != null && landing.On) landing.Bounce(p, p.z * me.Forward < 0); } else if (e == BallEvent.Glass && v > 4) fx.Glass(p, v); };
            sim.OnFault += () => { if (!demo) hud.Say("Fault", "Second serve", 1.4f); };
            sim.OnPoint += OnPoint;
            sim.OnMiss += (p, m) => { if (p == me) hud.Missed(m); };
            sim.OnDrill += Drilled;
        }

        /// <summary>Counts shots for the tasks of the day.</summary>
        void Tally(Athlete p, Shot s) { if (p != me || demo || sim.Drill != Drill.None || mode != Mode.Play) return; if (s == Shot.Lob) Tally(Purse.Deed.Lob); else if (s == Shot.Drop) Tally(Purse.Deed.Soft); else if (s == Shot.Spin || s == Shot.Tween || s == Shot.OwnGlass && p.Ask == Ask.Wall) Tally(Purse.Deed.Special); }
        void Tally(Purse.Deed d) { if (!Club.Count(d, 1, Clock)) return; Keep(); hud.Chip("Task done, coins are waiting"); }
        void OnPoint(int team, PointReason r, bool game)
        {
            React(team, r, game); bool big = r == PointReason.OverBack || r == PointReason.OverSide || sim.LastShot == Shot.Smash && r == PointReason.DoubleBounce || sim.RallyHits >= 14 || game;
            pointWon = team; float power = big ? .95f : sim.RallyHits > 6 ? .55f : .3f; crowd.React(power); sfx.React(power);
            if (demo) return; hold = 0; swapDue = sim.Score.ChangeEnds; if (Profile.Replays && duel == null && sim.Score.Winner < 0 && (r == PointReason.OverBack || r == PointReason.OverSide || game && r == PointReason.DoubleBounce)) hold = .8f;
            for (int i = 0; i < 4; i++) if (sim.Players[i].Team == team && !sim.Players[i].Away && (sim.Players[i].Human || !star || UnityEngine.Random.value < .5f)) star = views[i];
            starTime = 1.5f; met = false; gameOver = game;
            bool won = team == me.Team; sfx.Point(won); if (won) { Earn(1); if (earned == 1) hud.Chip("+1 star"); } if (won && sim.LastHitter == me && (sim.LastShot == Shot.Smash || sim.LastShot == Shot.Kick)) Tally(Purse.Deed.Smash); if (sim.RallyHits >= 12) Tally(Purse.Deed.Rally); if (game) Keep(); string our = sim.Solo ? "Your" : "Our";
            string why = r == PointReason.OverBack ? "Por cuatro! Out over the back wall" : r == PointReason.OverSide ? "Por tres! Out over the side wall" : r == PointReason.IntoNet ? "Into the net" : r == PointReason.DoubleBounce ? "Not returned" : r == PointReason.DoubleFault ? "Double fault" : r == PointReason.WallFirst ? "Hit the wall before the floor" : "Out";
            if (sim.Score.Winner >= 0) { hud.Say(won ? "You won the match!" : sim.Solo ? Profile.Name(who[2]) + " won" : "The opponents won", why, 3.2f, won); sfx.Music(0); sfx.Sting(won ? 1 : 2); if (won) fx.Confetti(new Vector3(0, 1.5f, -4), 3); }
            else { bool set = game && sim.Score.Games[0] + sim.Score.Games[1] == 0; hud.Say(set ? (won ? our + " set" : "Their set") : game ? (won ? our + " game" : "Their game") : won ? our + " point" : "Their point", sim.Score.GoldenPoint ? "Golden point" : why, game ? 1.5f : 1.1f, won, true); }
        }

        /// <summary>Small, everyday reactions that fit what just happened. They play on the upper body, so nobody has to wait for them.</summary>
        void React(int team, PointReason r, bool game)
        {
            var hit = sim.LastHitter; bool error = hit != null && hit.Team != team; float R() => UnityEngine.Random.value;
            for (int i = 0; i < 4; i++)
            {
                bool up = sim.Players[i].Team == team, mine = hit != null && hit.Index == i; Gesture g; if (sim.Players[i].Away) continue;
                if (up) g = mine ? (sim.RallyHits >= 8 || game || R() < .5f ? Gesture.Pump : Gesture.Nod) : !error ? (R() < .6f ? Gesture.Clap : Gesture.Nod) : R() < .5f ? Gesture.Nod : Gesture.None;
                else if (error) g = mine ? (R() < .4f ? Gesture.Strings : R() < .5f ? Gesture.Hips : Gesture.Sorry) : R() < .7f ? Gesture.Nod : Gesture.None;
                else g = R() < .35f ? Gesture.Wipe : R() < .5f ? Gesture.Hips : R() < .5f ? Gesture.Strings : Gesture.None;
                views[i].Play(g, sim.Solo ? null : views[i ^ 1], UnityEngine.Random.value * .18f);
            }
        }
        /// <summary>After a game the partners walk to each other and touch rackets.</summary>
        void Meet()
        {
            if (!gameOver || met || sim.Solo || sim.Phase != Phase.PointOver || pointAge < .35f) return;
            for (int i = 0; i < 4; i += 2) if (Vector3.Distance(sim.Players[i].Pos, sim.Players[i + 1].Pos) < 2.0f && !tapped[i / 2]) { tapped[i / 2] = true; views[i].Play(Gesture.Tap, views[i + 1], 0); views[i + 1].Play(Gesture.Tap, views[i], 0); }
        }
        bool gameOver, met; readonly bool[] tapped = new bool[2]; float Rate => duel != null ? duel.Rate : demo || sim.Drill != Drill.None ? showing > 0 ? .62f : 1 : Profile.Speeds[Profile.Speed];

        float tension = 1, freeze, rumble; Gamepad shaking;
        /// <summary>Time around big moments: almost still for a blink when a smash is struck, slow motion while the last point of a match dies away.</summary>
        float Tension(float dt)
        {
            if (duel != null) freeze = 0; freeze -= dt; rumble -= dt; if (rumble <= 0 && shaking != null) { shaking.ResetHaptics(); shaking = null; } bool end = !demo && duel == null && mode == Mode.Play && sim.Score.Winner >= 0 && pointAge < 1.1f && sim.Phase != Phase.MatchOver; tension = freeze > 0 ? .06f : Mathf.MoveTowards(tension < .1f ? 1 : tension, end ? .38f : 1, dt * (end ? 6 : 2)); return tension;
        }
        void Rumble(float low, float high, float time) { var g = Pads.Used; if (!Profile.Rumble || !padUsed || g == null) return; shaking = g; shaking.SetMotorSpeeds(low, high); rumble = time; }
        void OnApplicationFocus(bool on) { if (!on && shaking != null) { shaking.ResetHaptics(); shaking = null; } }
        void OnDisable() { if (shaking != null) shaking.ResetHaptics(); }

        void Update()
        {
            Retreat(); KeepBuffers(); KeepPace(Time.unscaledDeltaTime); NetStep(Time.unscaledDeltaTime); ReadInput(); if (duel != null) DuelStep(Time.unscaledDeltaTime); if (paused || busy || mode == Mode.Intro || !ready) return;
            if (replay.Playing) return;
            LessonWalk(); Coach(); if (sim.Phase != Phase.PointOver) tapped[0] = tapped[1] = false; Meet(); if (duel != null) Tension(Profile.Step); else if (!Alone) sim.Tick(Time.deltaTime * Rate * Tension(Profile.Step)); if (!demo && duel == null) replay.Record(sim, HeldBall());
            if (hold > 0 && (hold -= Time.deltaTime) <= 0 && !demo) { foreach (var v in views) v.Play(Gesture.None); replay.Begin(); if (replay.Playing) sfx.Wipe(); hud.Say("", "", 0); starTime = 0; }
            if (demo && sim.Phase == Phase.MatchOver) Build(true, .6f);
            else if (mode == Mode.Play && sim.Phase == Phase.MatchOver) StartCoroutine(Through(Results));
            else if (swapDue && hold <= 0 && (pointAge > .9f || sim.Phase == Phase.PreServe)) { swapDue = false; StartCoroutine(Through(() => { venue.Turn(!venue.Turned); hud.Say("Change of ends", "", 1.6f); camPos = CamGoal(out camLook); trail.Clear(); })); }
        }

        // ---- input: every source ends in one PlayerInput per person, given to the match exactly once per frame
        readonly bool[] swung = new bool[4]; ButtonControl heldA, heldB; bool rightA, rightB, padSeen;
        static void Button(ButtonControl b, Ask ask, ref ButtonControl held, ref PlayerInput q) { if (held == null && b.wasPressedThisFrame) { held = b; q.Press = true; q.Ask = ask; } }
        static void Buttons(Gamepad g, ref ButtonControl held, ref PlayerInput q)
        {
            Button(g.buttonSouth, Ask.Any, ref held, ref q); Button(g.buttonNorth, Ask.Lob, ref held, ref q); Button(g.buttonWest, Ask.Smash, ref held, ref q); Button(g.rightShoulder, Ask.Drop, ref held, ref q); q.ResetAim |= g.leftStickButton.wasPressedThisFrame;
        }
        /// <summary>The partner's pad: both sticks aim, a right stick takes the aim over.</summary>
        static void Sticks(Athlete p, Vector2 left, Vector2 right, bool pressed, ref bool rightUsed, ref PlayerInput q)
        {
            bool loading = pressed || p.Armed || p.Swing != Swing.None && !p.SwingHit; if (!loading || pressed) rightUsed = false; if (right.magnitude > .25f) rightUsed = true;
            if (right.magnitude > .25f) { q.Aim = right; q.Steer = true; q.Move += left; } else if (loading && !rightUsed) { if (left.magnitude > .25f) { q.Aim = left; q.Steer = true; } } else q.Move += left;
        }

        void ReadInput()
        {
            var k = Keyboard.current; var pads = Pads.All; var g = pads.Count > 0 ? pads[0] : null; var a = new PlayerInput(); bool start = false, esc = false;
            bool playing = mode == Mode.Play && !paused && !demo; bool tap = Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame; if (tap) { wantTouch = true; if (Application.isMobilePlatform) padUsed = false; if (Profile.Web) Finger(true); } else if (k != null && k.anyKey.wasPressedThisFrame && !Application.isMobilePlatform) { wantTouch = false; if (Profile.Web) Finger(false); }
            bool was = touch.On; touch.Show(playing && (wantTouch || ByTouch)); if (touch.On != was) { Hints(); if (playing) Card(); } touch.Read(); int nx = 0, ny = 0; bool ok = false;
            if (k != null) { start = k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame; esc = k.escapeKey.wasPressedThisFrame || Profile.Web && !menu.Editing && k.pKey.wasPressedThisFrame; ok = start || k.spaceKey.wasPressedThisFrame || Profile.Web && !menu.Editing && k.aKey.wasPressedThisFrame; nx = (k.rightArrowKey.isPressed ? 1 : 0) - (k.leftArrowKey.isPressed ? 1 : 0); ny = (k.upArrowKey.isPressed ? 1 : 0) - (k.downArrowKey.isPressed ? 1 : 0); }
            if (g != null) { var st = g.leftStick.ReadValue(); nx += (g.dpad.right.isPressed || st.x > .6f ? 1 : 0) - (g.dpad.left.isPressed || st.x < -.6f ? 1 : 0); ny += (g.dpad.up.isPressed || st.y > .6f ? 1 : 0) - (g.dpad.down.isPressed || st.y < -.6f ? 1 : 0); start |= g.startButton.wasPressedThisFrame; ok |= g.buttonSouth.wasPressedThisFrame; if (menu.IsOpen) esc |= g.buttonEast.wasPressedThisFrame || paused && g.startButton.wasPressedThisFrame; }
            bool pad = padUsed; if (k != null && k.anyKey.wasPressedThisFrame && !Profile.Tv) pad = false; else if (g != null && (g.leftStick.ReadValue().magnitude > .5f || g.buttonSouth.wasPressedThisFrame || g.startButton.wasPressedThisFrame || g.dpad.IsActuated())) pad = true; if (pad != padUsed) { padUsed = pad; if (pad && Application.isMobilePlatform) wantTouch = false; if (mode == Mode.Play) { Hints(); Card(); } }
            if (!ready || busy) return;
            if (titleOn) { if (titleAge > .4f && (ok || esc || tap || k != null && k.anyKey.wasPressedThisFrame || g != null && g.startButton.wasPressedThisFrame || Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)) { titleOn = false; sfx.Click(2); Welcome(); } return; }
            if (menu.IsOpen) { menu.Drive(Math.Sign(nx), Math.Sign(ny), ok, esc, Profile.Step); return; }
            if (mode == Mode.Intro) { if (introAge > .5f && (ok || esc || tap || Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)) introAge = IntroTime; return; }
            if (mode != Mode.Play || me == null) return;
            if (esc || touch.Pause || g != null && g.startButton.wasPressedThisFrame) { if (replay.Playing) replay.Stop(); Pause(true); return; }

            Vector2 left = Vector2.zero, right = Vector2.zero;
            if (g != null) { left = g.leftStick.ReadValue(); right = g.rightStick.ReadValue(); Buttons(g, ref heldA, ref a); }
            if (touch.On) { left += touch.Move; if (touch.Press) { a.Press = true; a.Ask = touch.Ask; if (touch.Again) Buzz(10); } a.Release |= touch.Release; a.Cancel |= touch.Cancel; }
            if (k != null)
            {
                if (Profile.Web) { Button(k.aKey, Ask.Any, ref heldA, ref a); Button(k.sKey, Ask.Lob, ref heldA, ref a); Button(k.dKey, Ask.Smash, ref heldA, ref a); }
                Button(k.spaceKey, Ask.Any, ref heldA, ref a); Button(k.lKey, Ask.Lob, ref heldA, ref a); Button(k.kKey, Ask.Smash, ref heldA, ref a); a.ResetAim |= k.cKey.wasPressedThisFrame; Button(k.fKey, Ask.Drop, ref heldA, ref a);
            }
            if (!touch.On && !Application.isMobilePlatform && Mouse.current != null) Button(Mouse.current.rightButton, Ask.Drop, ref heldA, ref a);
            if (heldA != null && !heldA.isPressed) { a.Release = true; heldA = null; }
            if (replay.Playing) { if (a.Press || start || touch.Tap) replay.Stop(); return; }
            if (showing > 0) { if (!a.Press) { Show(); touch.Animate(false, me.Preparing ? me.Charge : 0, Time.deltaTime); return; } a.Press = false; a.Cancel = true; heldA = null; YourTurn(); }      // a shot button skips the example
            Vector2 t = Vector2.zero;
            if (k != null)
            {   // keys: WASD is the running hand, arrows only slide the aim, so a short tap makes a small change. In a browser the arrows do both
                if (!Profile.Web) { if (k.aKey.isPressed) left.x--; if (k.dKey.isPressed) left.x++; if (k.sKey.isPressed) left.y--; if (k.wKey.isPressed) left.y++; }
                if (k.leftArrowKey.isPressed) t.x--; if (k.rightArrowKey.isPressed) t.x++; if (k.downArrowKey.isPressed) t.y--; if (k.upArrowKey.isPressed) t.y++;
            }
            runs = left; Hands(left, right, t, ref a); Auto(ref a);
            a.Sprint = k != null && (k.leftShiftKey.isPressed || k.rightShiftKey.isPressed) || g != null && g.leftTrigger.ReadValue() > .4f || touch.On && touch.Move.magnitude > .97f;
            int order = k != null && k.eKey.wasPressedThisFrame || g != null && g.dpad.up.wasPressedThisFrame ? 1 : k != null && k.qKey.wasPressedThisFrame || g != null && g.dpad.down.wasPressedThisFrame ? -1 : 0;
            bool over = sim.Phase == Phase.Rally && sim.Drill == Drill.None && me.Plan.Valid && sim.NetTaken(me.Team); touch.Coming = Coming(); SmashNow(); touch.Animate(over, me.Preparing ? me.Charge : 0, Time.deltaTime); if (over && !told && tips < 1) { tips++; if (sim.Solo) hud.Chip(touch.On ? "At the net: lob, slide up" : padUsed ? "At the net: lob (Y)" : Profile.Web ? "At the net: lob (S)" : "At the net: lob (L)"); else hud.Chip(touch.On ? "Both at the net: lob, slide up" : padUsed ? "Both at the net: lob (Y)" : Profile.Web ? "Both at the net: lob (S)" : "Both at the net: lob (L)"); } told = over;
            if (sim.Solo || duel != null && !room.Versus) order = 0; if (order != 0 && sim.Drill == Drill.None) { if (duel == null) sim.Order(0, order); hud.Chip(order > 0 ? "Partner goes to the net" : "Partner stays back"); }
            a.Move = Vector2.ClampMagnitude(a.Move, 1); if (duel != null) { if (duel.Running && !ran) a = new PlayerInput { Cancel = true }; ran = duel.Running; duel.Input(a, order); return; } sim.Feed(0, a);

            // a second gamepad times and aims the partner, who keeps running alone
            var mate = sim.Players[1]; var g2 = pads.Count > 1 && !sim.Solo ? pads[1] : null; if (mate.Human != (g2 != null)) { sim.Feed(1, new PlayerInput { Cancel = true }); mate.Human = mate.AutoMove = g2 != null; heldB = null; }
            if (g2 != null) { var b = new PlayerInput(); Buttons(g2, ref heldB, ref b); if (heldB != null && !heldB.isPressed) { b.Release = true; heldB = null; } Sticks(mate, g2.leftStick.ReadValue(), g2.rightStick.ReadValue(), b.Press, ref rightB, ref b); if (b.Press && b.Ask == Ask.Drop) { b.Aim = SoftStart; b.Steer = true; } b.Move = Vector2.zero; sim.Feed(1, b); }
        }
        bool wantTouch, told; int tips;
        /// <summary>A phone or tablet without a gamepad in use. There the touch controls are always shown; a tap brings them back.</summary>
        bool ByTouch => Application.isMobilePlatform && !Profile.Tv && !padUsed;
        /// <summary>In a browser the way a person plays decides about the menus: a tablet that calls itself a computer still gets the large ones.</summary>
        void Finger(bool on) { if (Ui.Touch == on) return; Ui.Touch = on; if (menu.IsOpen && mode == Mode.Menu) { if (menu.Title == "Your player" || menu.Title == "Players") Page2(menu.Index); else if (menu.Title == "Friendly match") FriendlyPage(); else if (link == null) menu.Again(); else if (inLobby) OnlineLobby(); else WaitPage(); } }

        /// <summary>In the lobby and on the first page the players stand in front, so nobody plays behind them: it would be the same people twice.</summary>
        bool Alone => mode == Mode.Menu && (shot == 3 || shot == 5) && stand.Count > 0 && !titleOn;

        void LateUpdate()
        {
            TitleStep(Profile.Step); if (!ready) return; float dt = Time.deltaTime;
            crowd.Tick(dt, cam); sfx.Tick(dt, sim.Phase == Phase.Rally, mode != Mode.Play && mode != Mode.Intro);
            if (replay.Playing) { ShowReplay(dt); return; }
            if (paused) return; ShowPower(dt); if (mode == Mode.Intro) IntroStep(dt); float body = dt * Rate * tension; flash -= dt; bool calm = sim.Phase == Phase.PreServe || sim.Phase == Phase.PointOver || sim.Phase == Phase.MatchOver; if (duel != null && !duel.Running && sim.Phase != Phase.PreServe && sim.Phase != Phase.MatchOver) body = 0;
            bool empty = Alone; if (!empty && near > 0 && mode != Mode.Menu) cam.nearClipPlane = near; for (int i = 0; i < 4; i++) { bool there = !empty && !sim.Players[i].Away; if (views[i].gameObject.activeSelf != there) views[i].gameObject.SetActive(there); } if (ball.gameObject.activeSelf == empty) { ball.gameObject.SetActive(!empty); trail.Clear(); }
            if (!empty) for (int i = 0; i < 4; i++)
            {
                var a = sim.Players[i]; if (a.Away) continue; bool over = sim.Phase == Phase.PointOver || sim.Phase == Phase.MatchOver; var mate = views[sim.Solo ? 2 - i : i ^ 1].Head.position;
                var eyeOn = over ? mate : sim.BallHeld ? (a == sim.Server ? a.ViewPos + views[i].transform.forward * 6 + Vector3.up * .8f : views[sim.Server.Index].Head.position) : sim.BallView; if (sim.Phase == Phase.PreServe && views[i].Busy) eyeOn = mate;
                views[i].Render(a, sim, body, eyeOn, calm && a.Swing == Swing.None, over ? (a.Team == pointWon ? 1 : -1) : 0); bool swish = a.Swing != Swing.None && Mathf.Abs(a.SwingTime - MatchSim.ContactTime[(int)a.Swing]) < .11f; fx.Swish(i, views[i].Racket, swish); if (swish && !swung[i]) sfx.Swing(a.ViewPos + Vector3.up, a.Swing is Swing.Smash or Swing.Serve); swung[i] = swish;
            }
            ball.position = sim.BallHeld ? HeldBall() : sim.BallView; ballRender.enabled = !(sim.BallHeld && sim.Drill != Drill.None);
            // the ball is drawn larger than it is, most of all far away and on a phone; the collision size never changes
            float away = Vector3.Distance(cam.transform.position, ball.position); bool match = mode == Mode.Play || mode == Mode.Intro; ball.localScale = ballSize * (match ? Grown(away) : 1); Under(match && !sim.BallHeld); flashLight.enabled = flash > 0 && mode == Mode.Play; flashLight.transform.position = ball.position; flashLight.intensity = Mathf.Max(0, flash) * 45;
            if (!sim.BallHeld) { var v = sim.Ball.Vel; ball.Rotate(Vector3.Cross(Vector3.up, v).normalized, Mathf.Min(v.magnitude * 90, 1200) * dt, Space.World); }
            trail.emitting = !sim.BallHeld;

            bool live = sim.Phase == Phase.Rally && !demo; var plan = me != null ? me.Plan : default;
            if (me != null) landing.Step(live, sim.Landing, sim.LandsIn, sim.Landing.z * me.Forward < 0, dt * Rate);
            spot.gameObject.SetActive(live && sim.Drill != Drill.None && plan.Valid && me.Swing == Swing.None);
            ShowAim(dt); if (plan.Valid) spot.position = new Vector3(plan.Stand.x, .014f, plan.Stand.z);
            ShowSoft(dt); if (live) SkillTip();
            bool goalOn = sim.Drill == Drill.Targets && !demo && sim.Phase == Phase.Rally; target.gameObject.SetActive(goalOn); if (goalOn) { target.position = new Vector3(sim.Target.x, .02f, sim.Target.z); target.localScale = Vector3.one * (1 + .04f * Mathf.Sin(Time.time * 6)); }

            if (titleOn) { closeUp.enabled = false; target.gameObject.SetActive(false); return; } if (mode == Mode.Menu || mode == Mode.Results) { Stage(dt); closeUp.enabled = Time.frameCount < 6; target.gameObject.SetActive(false); return; } if (mode == Mode.Intro) return; cam.fieldOfView = view;
            var goal = CamGoal(out var look); float s = 1 - Mathf.Exp(-3.2f * dt); camPos = Vector3.Lerp(camPos, goal, s); camLook = Vector3.Lerp(camLook, look, s);
            shakeLeft = Mathf.Max(0, shakeLeft - dt); float shake = Profile.Shake ? shakeSize * Mathf.Pow(shakeLeft / .16f, 1.5f) * 2 : 0; cam.transform.position = camPos + new Vector3(Mathf.PerlinNoise(Time.time * 30, 0) - .5f, Mathf.PerlinNoise(0, Time.time * 30) - .5f, 0) * shake; cam.transform.LookAt(camLook);
            pointAge = sim.Phase == Phase.PointOver ? pointAge + dt : 0; CloseUp(dt); hud.Quiet(false); hud.Render(sim, me);
        }

        /// <summary>How much larger than in reality the ball is drawn at a distance from the camera. In the hand it is nearly its real size.</summary>
        float Grown(float away)
        {
            float small = Ui.Touch ? 1.75f : 1.45f, far = Ui.Touch ? 3.2f : 2.45f, want = Mathf.Lerp(small, far, Mathf.Clamp01((away - 9) / 15)); grown = Mathf.MoveTowards(grown, sim.BallHeld ? 1.2f : want, Time.deltaTime * 9); return Mathf.Min(grown, want);
        }
        /// <summary>A soft dark patch straight under the ball: it says how high the ball is and where it is over the court.</summary>
        void Under(bool on)
        {
            if (!under) under = Fall.Patch("Under the ball", null, 0, venue.parts.fx, out underM);
            var p = ball.position; on &= p.y > 0 && Mathf.Abs(p.x) < 5.2f && Mathf.Abs(p.z) < 10.2f; if (under.gameObject.activeSelf != on) under.gameObject.SetActive(on); if (!on) return; float h = Mathf.Clamp01(p.y / 5); under.position = new Vector3(p.x, .012f, p.z); under.localScale = Vector3.one * Mathf.Lerp(.17f, .34f, h) * Mathf.Lerp(1, grown, .5f); underM.color = new Color(0, 0, 0, Mathf.Lerp(.75f, .30f, h));
        }
        float grown = 1; Transform under; Material underM;
        float pointAge, flash; int pointWon; Renderer ballRender; Light flashLight; Vector3 ballSize;

        // Slow motion from a low camera beside the net.
        void ShowReplay(float dt)
        {
            if (!replay.Step(dt, out var f)) { trail.Clear(); camPos = CamGoal(out camLook); return; }
            hud.Chip(touch.On ? "Replay  (tap to skip)" : padUsed ? "Replay  (A to skip)" : "Replay  (Space to skip)"); reticle.On = false; gauge.Step(false, null, "", 0); landing.Hide(); spot.gameObject.SetActive(false); closeUp.enabled = false; flashLight.enabled = false; hud.Quiet(true); float slow = dt * replay.Rate;
            for (int i = 0; i < 4; i++) if (!sim.Players[i].Away) views[i].Render(f.players[i], sim, slow, f.ball, false, 0);
            ball.position = f.ball; ball.localScale = ballSize * 1.3f; Under(true); trail.emitting = true; var hero = f.players[replay.Hero].Pos; float s = Mathf.Sign(hero.x + .01f), fz = replay.Hero < 2 ? 1 : -1;
            var goal = new Vector3(-s * 3.6f, 1.9f, hero.z * .25f + fz * 1.2f); var at = Vector3.Lerp(hero + Vector3.up * 1.25f, f.ball, .35f);
            if (replay.Fresh) { camPos = goal; camLook = at; trail.Clear(); } camPos = Vector3.Lerp(camPos, goal, 1 - Mathf.Exp(-1.5f * dt)); camLook = Vector3.Lerp(camLook, at, 1 - Mathf.Exp(-6 * dt));
            cam.transform.position = camPos; cam.transform.LookAt(camLook); cam.fieldOfView = 50;
        }

        // Small window with the face of the player who won the point.
        void CloseUp(float dt)
        {
            starTime -= dt; bool on = starTime > 0 && starTime < 1.42f && star && !Profile.Slim; closeUp.enabled = on || Time.frameCount < 6 && !Profile.Slim; hud.Frame(on); if (!on) { if (starTime <= 0) star = null; return; }
            var h = star.Head.position + Vector3.up * .08f; var f = star.transform.forward; closeUp.transform.position = h + f * 1.35f + star.transform.right * -.45f; closeUp.transform.LookAt(h);
        }

        float view = 43;
        Vector3 CamGoal(out Vector3 look)
        {
            float x = me != null ? me.ViewPos.x : 0, b = sim.BallHeld ? 0 : sim.BallView.x, mate = me == null ? 0 : sim.Solo ? x : sim.Players[1].ViewPos.x;
            if (sim.Phase == Phase.PointOver && !demo && sim.Score.Winner >= 0 && pointAge > .5f) { look = new Vector3(x * .5f, 1f, -3f); return new Vector3(x * .5f, 4.6f, -13.2f); }
            // widen for high or wide balls, keep the partner in the picture and follow anybody who runs out through a door
            float outside = Mathf.Max(0, Mathf.Abs(x) - 4.9f, Mathf.Abs(mate) - 4.9f), high = sim.BallHeld ? 0 : Mathf.Clamp01((sim.BallView.y - 4.5f) / 4), wide = Mathf.Clamp01(Mathf.Abs(x - mate) / 9);
            view = Mathf.Lerp(view, (Profile.Camera == 1 ? 52 : 43) + high * 6 + Mathf.Min(outside, 5) * 1.6f + Mathf.Max(0, wide - .75f) * 10, 1 - Mathf.Exp(-2.5f * Time.deltaTime)); float side = Mathf.Abs(x) > 4.9f ? x * .62f : x * .36f;
            look = new Vector3(x * (Mathf.Abs(x) > 4.9f ? .5f : .24f) + b * .07f, .2f + high * .7f, -2.7f); if (Profile.Camera == 1) { look.y += .25f; return new Vector3(side * 1.25f, 4.1f, -13.6f); } if (Profile.Camera == 2) { look.z += .9f; return new Vector3(side * .6f, 10.2f, -15.8f); } return new Vector3(side, 6.5f, -15.6f - Mathf.Min(outside, 5) * .5f);
        }

        Vector3 HeldBall()
        {
            var sv = views[sim.Server.Index]; var held = sv.LeftHand.position + sv.LeftHand.up * .09f;
            if (sim.Phase != Phase.Serving) return held;
            // drop, one bounce, up to the racket
            float u = Mathf.Clamp01(sim.Server.SwingTime / MatchSim.ContactTime[(int)Swing.Serve]);
            var hit = sim.Server.ViewPos + MatchSim.Turn(sim.ContactOffset[(int)Swing.Serve], sim.Server.Forward > 0 ? 0 : 180);
            if (u < .5f) { float q = u / .5f; var p = Vector3.Lerp(held, hit, q * .6f); p.y = Mathf.Lerp(held.y, .033f, q * q); return p; }
            { float q = (u - .5f) / .5f; var p = Vector3.Lerp(held, hit, .6f + q * .4f); p.y = Mathf.Lerp(.033f, hit.y, 1 - (1 - q) * (1 - q)); return p; }
        }

        Transform Marker(string n, float r, out Material m)
        {
            var g = new GameObject(n); var l = g.AddComponent<LineRenderer>(); l.useWorldSpace = false; l.loop = true; l.widthMultiplier = .045f; l.positionCount = 40; l.alignment = LineAlignment.TransformZ; l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; g.transform.rotation = Quaternion.Euler(90, 0, 0);
            for (int i = 0; i < 40; i++) { float a = i / 40f * Mathf.PI * 2; l.SetPosition(i, new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0)); }
            m = l.material = new Material(markerMaterial); g.SetActive(false); return g.transform;
        }
    }
}
