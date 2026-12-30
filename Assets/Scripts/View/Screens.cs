using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Padel
{
    /// <summary>All pages outside the rally: menus, match introduction, results, tournament, tutorial and target challenge.</summary>
    public partial class Game
    {
        enum Mode { Menu, Intro, Play, Results } Mode mode = Mode.Menu; Menu menu; bool ready, cupMatch, champion, cheering; readonly Texture[] faces = new Texture[4]; float introAge; const float IntroTime = 3.4f; Light fill; int lesson = -1, targetScore, editing; float walked; Vector3 walkedFrom; GameObject cupObject;
        static readonly string[] LevelNames = { "Easy", "Medium", "Hard" }, LengthNames = { "Quick, first to 3 games", "Full set", "Best of three sets" }, CameraNames = { "Broadcast", "Close", "High" }; static readonly float[] Skills = { .15f, .5f, .9f };
        int[] Lineup() { int a = Profile.Player, b = Profile.Partner; var l = new List<int> { a, b }; for (int i = 0; i < 4; i++) if (i != a && i != b) l.Add(i); return l.ToArray(); }

        IEnumerator Boot(string test)
        {
            for (int i = 0; i < 3; i++) if (i != Profile.Venue) venue.Set(i); venue.Set(Profile.Venue); yield return null;
            // faces for the scoreboard, taken once in an empty corner of the world
            var c = new GameObject("Face camera").AddComponent<Camera>(); c.CopyFrom(cam); c.enabled = false; c.fieldOfView = 16; c.farClipPlane = 6; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(.13f, .19f, .29f); fill.enabled = true; fill.intensity = 2.6f;
            for (int i = 0; i < 4; i++)
            {
                var v = Instantiate(characterPrefabs[i], new Vector3(0, 60, 0), Quaternion.Euler(0, 180, 0)).GetComponent<CharacterView>(); for (int k = 0; k < 24; k++) v.Pose(.05f, true, new Vector3(0, 60 + v.HeadRest, -3)); var h = v.Head.position + new Vector3(0, .075f, 0); c.transform.position = h + new Vector3(.12f, .02f, -1.35f); c.transform.LookAt(h); fill.transform.position = h + new Vector3(-.7f, .5f, -1.2f); yield return null;
                var rt = new RenderTexture(320, 320, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) ; c.targetTexture = rt; for (int k = 0; k < 3; k++) { c.Render(); yield return null; } c.targetTexture = null; faces[i] = rt; Destroy(v.gameObject); yield return null;
            }
            Destroy(c.gameObject); Build(true, .6f); ready = true; MainPage(); mode = Mode.Menu; sfx.Music(1); hud.Fade(false); if (test != null) StartCoroutine(Shots(test));
        }

        /// <summary>Fade to black, do the change, fade back.</summary>
        IEnumerator Through(Action change)
        {
            busy = true; hud.Fade(true); while (!hud.Dark) yield return null; busy = false; paused = false; AudioListener.pause = false; change(); yield return null; yield return null; hud.Fade(false);
        }
        void Go(Action a) { if (!busy) StartCoroutine(Through(a)); }
        void ToMenu() => Go(() => { sfx.StopSting(); fx.Stop(); saved = null; lesson = -1; cupMatch = false; replay.Clear(); venue.Set(Profile.Venue); venue.Turn(false); Build(true, .6f); mode = Mode.Menu; hud.ShowPlay(false); hud.Hint(""); sfx.Music(1); champion = cheering = false; MainPage(); });

        // ---------------------------------------------------------------- pages
        void Page(string t, string s, Action back, int start, Action<RectTransform> card, params Row[] r) { shotAge = 0; menu.Open(t, s, r, back, start, card); }
        static string OnOff(bool b) => b ? "On" : "Off";
        int home;
        void MainPage()
        {
            Stand(0, Profile.Player); int was = home; var rows = new List<Row>
            {
                new Row("Quick match", () => Page1(SetupPage, 0), "Doubles: choose venue, level and length", true), new Row("Tournament", () => Page1(CupPage, 1), "Three rounds to the cup"), new Row("Practice and challenge", () => Page1(PracticePage, 2), "Shots, targets and a beginner tutorial"), new Row("Players", () => Page1(PlayersPage, 3), "Names, outfit colors and player choice"),
                new Row("Achievements", () => Page1(RecordsPage, 4), "Wins and records"), new Row("Settings", () => Page1(() => SettingsPage(MainPage), 5), "Sound, display and camera"), new Row("How to play", () => Page1(HowPage, 6), "Controls and rules"), new Row("Credits", () => Page1(CreditsPage, 7), "Sources and licenses")
            };
            if (!Application.isMobilePlatform) rows.Add(new Row("Quit", Application.Quit, "Close the game")); Page("Doubles padel", Profile.Taught ? "What are we playing today?" : "First time? Start with the tutorial under Practice", null, was, null, rows.ToArray());
        }
        void Page1(Action open, int from) { home = from; open(); }
        void MatchFaces() => Stand(1, Profile.Player, Profile.Partner);
        void SetupPage()
        {
            MatchFaces(); Page("Quick match", Profile.Name(Profile.Player) + " and " + Profile.Name(Profile.Partner), MainPage, 0, null,
                new Row("Start", () => Launch(false), "On to the court", true), new Row("My player", () => Profile.Name(Profile.Player), d => { Profile.Player += d; MatchFaces(); }, "The player you control"), new Row("Partner", () => Profile.Name(Profile.Partner), d => { Profile.Mate += d; MatchFaces(); }, "The other two are the opponents"),
                new Row("Venue", () => Venue.Names[Profile.Venue], d => { Profile.Venue += d; venue.Set(Profile.Venue); }, "Three venues with their own light and mood"), new Row("Speed", () => Profile.SpeedNames[Profile.Speed], d => Profile.Speed += d, "Speed of the ball and players"), new Row("Opponent level", () => LevelNames[Profile.Level], d => Profile.Level += d, "Easy has a wider timing window"), new Row("Length", () => LengthNames[Profile.Length], d => Profile.Length += d, "A full set has a golden point and a tiebreak"));
        }
        void Launch(bool cup)
        {
            cupMatch = cup; int st = Mathf.Max(0, Profile.Cup); Go(() =>
            {
                menu.Close(); saved = null; lesson = -1; venue.Set(cup ? Profile.StageVenue[st] : Profile.Venue); venue.Turn(false); Build(false, cup ? Profile.StageSkill[st] : Skills[Profile.Level], cup); ClearStand(); fx.Stop(); venue.Focus(0); mode = Mode.Intro; introAge = 0; hud.ShowPlay(false);
                hud.Intro(true, Venue.Names[venue.Now], cup ? "Tournament, " + Profile.Stages[st] : LengthNames[Profile.Length]); sfx.Music(0); sfx.Sting(0); crowd.React(.5f); sfx.React(.6f);
            });
        }
        void IntroStep(float dt)
        {
            introAge += dt; float u = Mathf.SmoothStep(0, 1, Mathf.Clamp01(introAge / IntroTime)), a = Mathf.Lerp(1.15f, 0, u), rad = Mathf.Lerp(12.5f, 15.6f, u); cam.transform.position = new Vector3(Mathf.Sin(a) * rad, Mathf.Lerp(3.2f, 6.5f, u), -Mathf.Cos(a) * rad); cam.transform.LookAt(new Vector3(0, Mathf.Lerp(2.2f, .2f, u), Mathf.Lerp(3, -2.7f, u))); cam.fieldOfView = Mathf.Lerp(56, 43, u);
            if (introAge < IntroTime) return; mode = Mode.Play; camPos = cam.transform.position; camLook = new Vector3(0, .2f, -2.7f); hud.Intro(false); hud.ShowPlay(true); Hints(); hud.Say(sim.Server == me ? "Your serve" : "Here we go", sim.Server == me && !touch.On ? Say("Hold {hit} and release on green") : "", 2.2f);
        }

        void PausePage()
        {
            var r = new List<Row> { new Row("Continue", () => Pause(false), "", true) };
            if (sim.Drill != Drill.None) { if (saved != null) r.Add(new Row("Back to the saved match", EndDrill)); else r.Add(new Row("Another drill", () => PracticePage(PausePage))); }
            else { r.Add(new Row("Restart", () => Launch(cupMatch), "The current match will be lost")); r.Add(new Row("Break for practice", () => PracticePage(PausePage), "The match is saved and continues later")); }
            r.Add(new Row("Settings", () => SettingsPage(PausePage))); r.Add(new Row("Main menu", ToMenu)); menu.Open("Paused", sim.Drill != Drill.None ? Hud.DrillNames[(int)sim.Drill] : Venue.Names[venue.Now], r, () => Pause(false));
        }
        void PracticePage() { Stand(0, Profile.Player); PracticePage(MainPage); }
        void PracticePage(Action back)
        {
            Row D(string n, Drill d, string h) => new Row(n, () => { lesson = -1; Enter(() => StartDrill(d)); }, h);
            Page("Practice and challenge", "The same ball again and again until it clicks", back, 0, null, new Row("Beginner tutorial", () => Enter(() => { lesson = 0; Lesson(); }), "Five short steps", !Profile.Taught), D("Target challenge", Drill.Targets, $"20 balls. Your best: {Profile.BestTargets} points"), D("Groundstrokes", Drill.Ground, "An easy ball near the service line"), D("Smash", Drill.Smash, "A high ball near the net"), D("Bandeja", Drill.Bandeja, "A defensive overhead that keeps the net"), D("Bajada", Drill.Bajada, "Attack a ball that comes high off the glass"), D("Por tres", Drill.Por3, "A smash that leaves over the side wall"));
        }
        void Enter(Action a) { if (mode == Mode.Play) a(); else Go(() => { ClearStand(); venue.Focus(0); a(); }); }

        // ---- tournament
        void CupPage()
        {
            MatchFaces(); int st = Mathf.Max(0, Profile.Cup); var rows = new List<Row> { new Row(Profile.Cup < 0 ? "Start tournament" : "On to the " + Profile.Stages[st], () => { if (Profile.Cup < 0) Profile.Cup = 0; Profile.Save(); Launch(true); }, Venue.Names[Profile.StageVenue[st]] + ", first to 3 games", true), new Row("My player", () => Profile.Name(Profile.Player), d => { Profile.Player += d; MatchFaces(); }), new Row("Partner", () => Profile.Name(Profile.Partner), d => { Profile.Mate += d; MatchFaces(); }) };
            if (Profile.Cup > 0) rows.Add(new Row("New tournament", () => { Profile.Cup = -1; CupPage(); }, "Progress will be lost"));
            Page("Tournament", "Opponents get better every round", MainPage, 0, p => { var l = new List<(string, string)>(); for (int i = 0; i < 3; i++) l.Add((Profile.Stages[i] + ", " + Venue.Names[Profile.StageVenue[i]], i < st ? "Passed" : i == st ? "Next" : "Locked")); Table(p, "Road to the cup", l); }, rows.ToArray());
        }

        // ---- players
        void PlayersPage() { editing = Profile.Player; Page2(0); }
        void Page2(int at)
        {
            Stand(2, editing); void Turn(int d) { editing = (editing + d + 4) % 4; Stand(2, editing); }
            Page("Players", "Names and colors are saved on this device", MainPage, at, null, new Row("Player", () => (editing + 1) + " of 4", Turn, "Switch between the four players"), new Row("Name", () => Profile.Name(editing), d => Rename(), "Press to edit, up to 12 characters") { Go = Rename }, new Row("Outfit", () => Profile.KitNames[Profile.Kit(editing)], d => { Profile.Kit(editing, Profile.Kit(editing) + d); foreach (var v in stand) v.Dress(editing, Profile.Kit(editing), venue); Profile.Save(); }, "Color of the shirt and the shorts or skirt"), new Row("Play as this player", () => { Profile.Player = editing; Profile.Save(); MainPage(); }, "", true));
        }
        void Rename() => menu.Edit("Player name", Profile.Name(editing), s => Profile.Name(editing, s));

        void RecordsPage()
        {
            Stand(0, Profile.Player); int m = Profile.Matches; Page("Achievements", "", MainPage, 0, p => Table(p, "My records", new List<(string, string)> { ("Matches", m.ToString()), ("Wins", m > 0 ? $"{Profile.Wins} ({Mathf.RoundToInt(Profile.Wins * 100f / m)}%)" : "0"), ("Cups", Profile.Titles.ToString()), ("Target challenge", Profile.BestTargets + " points"), ("Longest point", Profile.LongestRally + " shots"), ("Fastest shot", Profile.Fastest + " km/h") }), new Row("Back", MainPage));
        }
        void SettingsPage(Action back)
        {
            Row V(string n, Func<int> g, Action<int> s) => new Row(n, () => (g() * 10).ToString(), d => s(g() + d), "", () => g() * .1f); var r = new List<Row> { V("Music", () => Profile.Music, v => Profile.Music = v), V("Effects", () => Profile.Effects, v => Profile.Effects = v), V("Crowd", () => Profile.Fans, v => Profile.Fans = v),
                new Row("Quality", () => Quality[Profile.Quality].name, d => { Profile.Quality += d; SetQuality(Profile.Quality); }, "Frame rate and resolution"), new Row("Camera", () => CameraNames[Profile.Camera], d => Profile.Camera += d, "Match view"), new Row("Camera shake", () => OnOff(Profile.Shake), d => Profile.Shake = !Profile.Shake), new Row("Game speed", () => Profile.SpeedNames[Profile.Speed], d => Profile.Speed += d, "Speed of the ball and players"), new Row("Auto run", () => OnOff(Profile.AutoRun), d => Profile.AutoRun = !Profile.AutoRun, "With no movement input, the player runs to the ball"), new Row("Replay", () => OnOff(Profile.Replays), d => Profile.Replays = !Profile.Replays) }; if (!Ui.Touch) r.Add(new Row("Controls bar", () => OnOff(Profile.Hints), d => { Profile.Hints = !Profile.Hints; if (paused) Hints(); }));
            if (!Application.isMobilePlatform) r.Add(new Row("Full screen", () => OnOff(Screen.fullScreen), d => Screen.fullScreen = !Screen.fullScreen)); r.Add(new Row("Back", () => { Profile.Save(); back(); })); menu.Open("Settings", "", r, () => { Profile.Save(); back(); });
        }
        void HowPage()
        {
            Stand(-1); Page("How to play", "", MainPage, 0, p => { if (Ui.Touch) Table(p, "Touch screen", new List<(string, string)> { ("Move, push to the edge to sprint", "Left thumb"), ("Hold and release on green", "Hit"), ("Slide your finger meanwhile", "Aim"), ("Both opponents at the net", "Lob"), ("High ball", "Smash") }, 0); else Table(p, "Keyboard", new List<(string, string)> { ("Move", "WASD"), ("Hit: hold, release on green", "Space"), ("Aim", "Arrows"), ("Sprint", "Shift"), ("Partner to net / back", "E / Q"), ("Lob / smash", "L / I"), ("Bandeja / bajada", "B / N"), ("Backhand / forehand", "J / K") }, 0); Table(p, "The rules in short", new List<(string, string)> { ("The ball bounces once at most", "Floor"), ("Allowed after a bounce on your side", "Walls"), ("Straight into their wall: out", "Hit"), ("Diagonal, below the waist", "Serve"), ("Change after every odd game", "Ends") }, Ui.Touch ? 290 : 400); }, new Row("Go to the tutorial", () => Enter(() => { lesson = 0; Lesson(); }), "Learn by playing", true), new Row("Back", MainPage));
        }
        void CreditsPage() { Stand(0, Profile.Player); Page("Credits", "", MainPage, 0, p => { Table(p, "Sources and licenses", new List<(string, string)> { ("Motion", "100STYLE, Mason et al. 2022 (CC BY 4.0)"), ("Heads", "ICT-FaceKit, USC (MIT)"), ("Fonts", "Inter, Noto Sans Hebrew (OFL 1.1)"), ("Music, sound, venues", "Made for this game") }); }, new Row("Back", MainPage)); }

        /// <summary>Card with a heading and rows of label and value.</summary>
        static void Table(RectTransform p, string head, List<(string, string)> rows, float up = 0)
        {
            const float h = 40; var b = Ui.Box(p, "Card", Vector2.zero, new Vector2(0, up), new Vector2(640, 76 + rows.Count * h), Ui.Panel); Ui.Label(b.transform, head, 28, Ui.Accent, TextAnchor.MiddleRight, new Vector2(1, 1), new Vector2(-26, -12), new Vector2(580, 44), true);
            for (int i = 0; i < rows.Count; i++) { float y = -60 - i * h; Ui.Label(b.transform, rows[i].Item1, 22, Ui.Soft, TextAnchor.MiddleRight, new Vector2(1, 1), new Vector2(-26, y), new Vector2(400, h)); Ui.Label(b.transform, rows[i].Item2, rows[i].Item2.Length > 24 ? 18 : 23, Color.white, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(26, y), new Vector2(400, h), true); }
        }

        // ---------------------------------------------------------------- after a match
        void Results()
        {
            bool won = sim.Score.Winner == 0; var m = sim; mode = Mode.Results; hud.ShowPlay(false); hud.Hint(""); replay.Clear(); Profile.Record(m, won); int st = Mathf.Max(0, Profile.Cup); champion = false; string head = won ? "Victory!" : "Defeat", under = "";
            foreach (var f in m.Score.Finished) under += (under.Length > 0 ? ",  " : "") + f.a + ":" + f.b; var rows = new List<Row>();
            if (cupMatch)
            {
                if (won) { if (st >= 2) { champion = true; Profile.Titles++; Profile.Cup = -1; head = "Tournament champions!"; } else { Profile.Cup = st + 1; under = "You reached the " + Profile.Stages[st + 1] + "   " + under; rows.Add(new Row("On to the " + Profile.Stages[st + 1], () => Launch(true), Venue.Names[Profile.StageVenue[st + 1]], true)); } } else rows.Add(new Row("Try again", () => Launch(true), "The round stays open", true));
            }
            else rows.Add(new Row("Rematch", () => Launch(false), "", true)); rows.Add(new Row("Main menu", ToMenu)); Profile.Save();
            cheering = won; Stand(1, Profile.Player, Profile.Partner); if (won) fx.Confetti(new Vector3(0, 0, -11), champion ? 9 : 4); sfx.Music(2); crowd.React(won ? .8f : .3f); if (champion) sfx.Sting(1);
            string P(int[] a) => a[0] + " : " + a[1]; Page(head, under, ToMenu, 0, p => Table(p, "Us against them", new List<(string, string)> { ("Winners", P(m.Winners)), ("Errors", P(m.Errors)), ("Shots at the net", P(m.AtNet)), ("Longest point", m.LongestRally + " shots"), ("Fastest shot", Mathf.RoundToInt(m.FastestKmh) + " km/h") }), rows.ToArray());
        }

        // ---------------------------------------------------------------- practice results, tutorial and target challenge
        const int TargetBalls = 20;
        static readonly (string head, string text, Drill drill, int goal)[] Lessons = { ("Step 1: move", "Run around the court with {move}", Drill.Ground, 0), ("Step 2: hit", "As the ball comes, hold {hit} and release on green", Drill.Ground, 3), ("Step 3: aim", "While holding, aim with {aim} at the circle", Drill.Targets, 2), ("Step 4: smash", "High ball: hold {smash} and release as it drops", Drill.Smash, 2), ("Step 5: bandeja", "A soft overhead: hold {bandeja}", Drill.Bandeja, 2) };
        /// <summary>Puts the names of the keys, buttons or touch controls in use into a text.</summary>
        string Say(string s) { bool t = touch.On || Application.isMobilePlatform, p = padUsed; return s.Replace("{move}", t || p ? "the left stick" : "WASD").Replace("{hit}", t ? "Hit" : p ? "A" : "Space").Replace("{aim}", t || p ? "the left stick" : "the arrows").Replace("{smash}", t ? "Smash" : p ? "B" : "I").Replace("{bandeja}", t ? "Hit" : p ? "X" : "B").Replace("{bajada}", t ? "Hit" : p ? "RT" : "N"); }
        void Lesson() { var l = Lessons[lesson]; StartDrill(l.drill); walked = 0; walkedFrom = me.Pos; Card(); hud.Say(l.head, Say(l.text), 4); }
        void Card()
        {
            if (sim.Drill == Drill.None) return;
            if (lesson >= 0) { var l = Lessons[lesson]; hud.DrillCard(l.head, Say(l.text), l.goal == 0 ? "" : sim.DrillGood + " / " + l.goal); }
            else if (sim.Drill == Drill.Targets) hud.DrillCard(Hud.DrillNames[(int)sim.Drill], $"{TargetBalls - sim.DrillTries} balls left, best {Profile.BestTargets}", targetScore + " pts"); else hud.DrillCard(Hud.DrillNames[(int)sim.Drill], Say(DrillHelp[(int)sim.Drill]), sim.DrillGood + " / " + sim.DrillTries);
        }
        void Drilled(MatchSim.DrillResult d)
        {
            int p = 0; if (sim.Drill == Drill.Targets && d.Good) { float off = Vector3.Distance(new Vector3(d.Landing.x, 0, d.Landing.z), sim.Target); p = off < .45f ? 3 : off < .9f ? 2 : 1; targetScore += p; }
            string side = d.Landing.x < -1.2f ? "left" : d.Landing.x > 1.2f ? "right" : "center"; if (d.Hit) hud.Say(d.Good ? p == 3 ? "Bullseye!" : "Excellent" : "Again", p > 0 ? "+" + p + " points" : d.Landing.z > 0 ? $"{Mathf.RoundToInt(d.Kmh)} km/h, landed {side}" : "The ball did not land in their court", 1.5f, d.Good); else if (d.Miss != Miss.None) hud.Missed(d.Miss);
            if (d.Good) { sfx.Point(true); crowd.React(.2f); } Card();
            if (lesson >= 0 && Lessons[lesson].goal > 0 && sim.DrillGood >= Lessons[lesson].goal) StartCoroutine(NextLesson());
            else if (lesson < 0 && sim.Drill == Drill.Targets && sim.DrillTries >= TargetBalls) StartCoroutine(Through(TargetResults));
        }
        IEnumerator NextLesson()
        {
            var from = sim; yield return new WaitForSeconds(.9f); if (sim != from || lesson < 0) yield break; lesson++;
            if (lesson < Lessons.Length) { while (paused) yield return null; if (sim == from && lesson >= 0) { sfx.Click(2); Lesson(); } }
            else { Profile.Taught = true; Profile.Save(); hud.Say("Tutorial complete!", "You are ready for a first match", 3); fx.Confetti(new Vector3(0, 1.5f, -4), 2.5f); sfx.Sting(1); lesson = -1; yield return new WaitForSeconds(3.2f); if (sim == from) { if (saved != null) EndDrill(); else ToMenu(); } }
        }
        void LessonWalk() { if (lesson != 0 || sim.Drill != Drill.Ground || paused) return; float d = (me.Pos - walkedFrom).magnitude; walkedFrom = me.Pos; bool was = walked < 9; if (d < 1) walked += d; if (was && walked >= 9) { hud.Say("Nice", "", 1.2f); StartCoroutine(NextLesson()); } }
        void TargetResults()
        {
            bool best = targetScore > Profile.BestTargets; int good = sim.DrillGood; if (best) { Profile.BestTargets = targetScore; Profile.Save(); fx.Confetti(new Vector3(0, 0, -11), 4); } mode = Mode.Results; hud.ShowPlay(false); hud.Hint(""); cheering = best; Stand(0, Profile.Player); sfx.Music(2); sfx.Sting(best ? 1 : 0); int sc = targetScore;
            var r = new List<Row> { new Row("One more round", () => Enter(() => StartDrill(Drill.Targets)), "", true) }; if (saved != null) r.Add(new Row("Back to the saved match", () => Go(() => { ClearStand(); mode = Mode.Play; hud.ShowPlay(true); menu.Close(); venue.Focus(0); EndDrill(); Hints(); }))); r.Add(new Row("Main menu", ToMenu));
            Page(best ? "New record!" : "Challenge over", "", ToMenu, 0, p => Table(p, "Target challenge", new List<(string, string)> { ("Score", sc.ToString()), ("Hits", good + " of " + TargetBalls), ("Best", Profile.BestTargets.ToString()) }), r.ToArray());
        }

        // ---------------------------------------------------------------- characters standing in front of the menu camera
        readonly List<CharacterView> stand = new List<CharacterView>(); string standKey = ""; int shot; float shotAge, standAge;
        void ClearStand() { foreach (var v in stand) Destroy(v.gameObject); stand.Clear(); standKey = ""; fill.enabled = false; if (cupObject) cupObject.SetActive(false); }
        /// <summary>kind: 0 one player from the waist up, 1 a pair, 2 whole body, -1 nobody.</summary>
        void Stand(int kind, params int[] list)
        {
            string key = string.Join(",", list); shot = kind; if (key == standKey && (list.Length > 0) == stand.Count > 0) return; ClearStand(); standKey = key; standAge = 0;
            for (int i = 0; i < list.Length; i++) { float x = list.Length == 1 ? 0 : i == 0 ? -.36f : .36f; var v = Instantiate(characterPrefabs[list[i]], new Vector3(x, 0, -12), Quaternion.Euler(0, 180 - x * 22, 0)).GetComponent<CharacterView>(); v.name = "Portrait " + (list[i] + 1); v.Dress(list[i], Profile.Kit(list[i]), venue); stand.Add(v); }
        }
        void Stage(float dt)
        {
            standAge += dt; shotAge += dt; float t = Time.time, top = 1.72f; if (stand.Count > 0) { top = 0; foreach (var v in stand) top = Mathf.Max(top, v.HeadRest); }
            float D = shot == 0 ? 2.7f : shot == 1 ? 3.7f : 5.4f, y = shot == 0 ? top - .20f : shot == 1 ? top - .30f : .98f; if (shot < 0) { D = 8; y = 1.9f; } float w = .788f * D * cam.aspect / 1.778f; var pos = new Vector3(w * .19f + Mathf.Sin(t * .35f) * .05f, y + Mathf.Sin(t * .27f) * .02f, -12 - D); if (cheering && shot == 1) pos.y -= .02f;
            for (int i = 0; i < stand.Count; i++) { var v = stand[i]; v.Pose(dt, cheering || standAge % 8 > .4f && standAge % 8 < 3f, pos, cheering, i, stand.Count > 1 ? stand[1 - i] : null); if (shot == 2) v.transform.rotation = Quaternion.Euler(0, 180 + Mathf.Sin(standAge * .45f) * 38, 0); }
            cam.transform.position = pos; cam.transform.rotation = Quaternion.Euler(shot < 0 ? -2 : 1.5f, 0, 0); cam.fieldOfView = 25; camPos = pos; camLook = pos + Vector3.forward * 8; venue.Focus(D);
            fill.enabled = true; fill.transform.position = new Vector3(-1.0f, top + .45f, -13.9f); fill.intensity = venue.Now == Venue.Beach ? 1.2f : venue.Now == Venue.Roof ? 5.5f : 4.2f; fill.color = venue.Now == Venue.Roof ? new Color(1, .86f, .74f) : new Color(1, .95f, .88f);
            if (champion) { if (!cupObject) MakeCup(); cupObject.SetActive(true); cupObject.transform.position = new Vector3(0, top - .60f, -12.75f); cupObject.transform.rotation = Quaternion.Euler(0, t * 30, 0); } else if (cupObject) cupObject.SetActive(false);
        }
        void MakeCup()
        {
            var k = new MeshKit(); Vector2 P(float r, float h) => new Vector2(r, h); k.Lathe(Vector3.zero, 40, P(0, 0), P(.085f, 0), P(.085f, .05f), P(.055f, .06f), P(.022f, .10f), P(.018f, .16f), P(.045f, .19f), P(.095f, .25f), P(.115f, .34f), P(.120f, .42f), P(.112f, .42f), P(.100f, .30f), P(0, .22f));
            for (int s = -1; s <= 1; s += 2) { var h = new Vector3[13]; for (int i = 0; i < 13; i++) { float a = Mathf.Lerp(-1.2f, 1.5f, i / 12f); h[i] = new Vector3(s * (.095f + .075f * Mathf.Cos(a)), .32f + .075f * Mathf.Sin(a), 0); } k.Tube(h, .009f, .009f, 8); }
            cupObject = k.Object("Cup", null, venue.parts.trophy); cupObject.transform.localScale = Vector3.one * .72f;
        }
    }
}
