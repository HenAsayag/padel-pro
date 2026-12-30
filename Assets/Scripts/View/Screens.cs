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
        enum Mode { Menu, Intro, Play, Results } Mode mode = Mode.Menu; Menu menu; bool ready, cupMatch, champion, cheering; readonly Texture[] faces = new Texture[6]; float introAge; const float IntroTime = 3.4f; Light fill; int lesson = -1, targetScore, editing; float walked; Vector3 walkedFrom; GameObject cupObject;
        static readonly string[] LevelNames = { "Easy", "Medium", "Hard" }, LengthNames = { "First to 3 games", "Full set", "Best of 3 sets" }, CameraNames = { "Broadcast", "Close", "High" }; static readonly float[] Skills = { .15f, .5f, .9f };
        /// <summary>Who stands where: the player, the partner, two opponents. One against one: the player, nobody, the opponent, nobody.</summary>
        static int[] Lineup(bool solo) { int a = Profile.Player, b = Profile.Partner; var l = new List<int>(); for (int i = 0; i < Profile.Mine; i++) if (i != a && i != b) l.Add(i); return solo ? new[] { a, l[0], b, l[1] } : new[] { a, b, l[0], l[1] }; }
        int[] Lineup() => Lineup(Profile.Solo);
        void LobbyStand() { var l = Lineup(); if (Profile.Solo) Stand(3, l[0], l[2]); else Stand(3, l); }

        IEnumerator Boot(string test)
        {
            Wordmark(true); yield return null; yield return Pictures(); venue.Set(Profile.Venue); yield return null;
            // faces for the scoreboard, taken once in an empty corner of the world
            faceEye = new GameObject("Face camera").AddComponent<Camera>(); faceEye.CopyFrom(cam); faceEye.enabled = false; faceEye.fieldOfView = 16; faceEye.farClipPlane = 6; faceEye.clearFlags = CameraClearFlags.SolidColor; faceEye.backgroundColor = new Color(.13f, .19f, .29f);
            for (int i = 0; i < Profile.All; i++) yield return Portrait(i); faceOf[0] = FaceKey(Profile.Mine); Build(true, .6f); ready = true; CharacterView.Eyes = new[] { cam, closeUp }; SetQuality(Profile.Quality); mode = Mode.Menu; sfx.Music(1); hud.Fade(false); if (lab) MainPage(); else titleOn = true; if (test != null) StartCoroutine(Shots(test));
        }

        Camera faceEye; readonly string[] faceOf = new string[2]; bool taking;
        IEnumerator Portrait(int id)
        {
            var c = faceEye; var v = Instantiate(characterPrefabs[Profile.Model(id)], new Vector3(0, 60, 0), Quaternion.Euler(0, 180, 0)).GetComponent<CharacterView>(); if (id >= Profile.Mine) v.Dress(id, Profile.Kit(id), venue); for (int k = 0; k < 24; k++) v.Pose(.05f, true, new Vector3(0, 60 + v.HeadRest, -3)); var h = v.Head.position + new Vector3(0, .075f, 0); c.transform.position = h + new Vector3(.12f, .02f, -1.35f); c.transform.LookAt(h); yield return null;
            var rt = faces[id] as RenderTexture; if (!rt) faces[id] = rt = new RenderTexture(320, 320, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); c.targetTexture = rt; for (int k = 0; k < 3; k++) { bool was = fill.enabled; float bright = fill.intensity; fill.enabled = true; fill.intensity = 2.6f; fill.transform.position = h + new Vector3(-.7f, .5f, -1.2f); c.Render(); fill.enabled = was; fill.intensity = bright; yield return null; } c.targetTexture = null; Destroy(v.gameObject); yield return null;
        }
        static string FaceKey(int id) => string.Join(",", Profile.Look(id) ?? new int[0]) + "," + Profile.Kit(id);
        /// <summary>Takes a new picture of a self-made player whose look has changed.</summary>
        void FreshFaces() { if (!taking && faceEye) StartCoroutine(Fresh()); IEnumerator Fresh() { taking = true; for (int i = 0; i < 2; i++) { if (i == 1 && Profile.Worn == null) continue; string k = FaceKey(Profile.Mine + i); if (k == faceOf[i]) continue; faceOf[i] = k; yield return Portrait(Profile.Mine + i); i--; } taking = false; } }

        // ---------------------------------------------------------------- pictures for the main page, taken from the game itself while it loads
        readonly RenderTexture[] views3 = new RenderTexture[3]; bool lab;
        IEnumerator Pictures()
        {
            var c = new GameObject("Picture camera").AddComponent<Camera>(); c.CopyFrom(cam); c.enabled = false; UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(c).renderPostProcessing = true;
            RenderTexture Take(int w, int h) => new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            IEnumerator Shoot(RenderTexture rt) { c.targetTexture = rt; for (int k = 0; k < 2; k++) { c.Render(); yield return null; } c.targetTexture = null; }
            foreach (int i in new[] { Venue.Arena, Venue.Beach, Venue.Roof })
            {
                venue.Set(i); yield return null; c.fieldOfView = 46; c.transform.position = new Vector3(8.6f, 4.4f, -13.5f); c.transform.LookAt(new Vector3(-1.2f, 1.7f, 0)); yield return Shoot(views3[i] = Take(960, 540)); load = .15f + .2f * i;
            }
            Destroy(c.gameObject);
        }

        // ---------------------------------------------------------------- loading and title
        Canvas titleCanvas; CanvasGroup titleGroup; Text titlePress; Image titleBar; float load, titleAge; bool titleOn;
        void Wordmark(bool on)
        {
            if (titleCanvas) return; titleCanvas = Ui.Screen("Title canvas", 9); titleGroup = titleCanvas.gameObject.AddComponent<CanvasGroup>(); var t = titleCanvas.transform; var mid = Vector2.one * .5f; var shade = Ui.Box(t, "Shade", new Vector2(.5f, 0), Vector2.zero, new Vector2(900, 3000), new Color(.020f, .022f, .030f, .85f), false); shade.sprite = Ui.Fade; shade.rectTransform.pivot = mid; shade.rectTransform.localRotation = Quaternion.Euler(0, 0, 90);
            Ui.Label(t, "PADEL PRO", 150, Color.white, TextAnchor.MiddleCenter, mid, new Vector2(0, 40), new Vector2(1500, 170), true, true); Ui.Label(t, "Doubles and one on one", 40, Color.white, TextAnchor.MiddleCenter, mid, new Vector2(0, -62), new Vector2(1000, 60), true, true); titlePress = Ui.Label(t, "", 28, Color.white, TextAnchor.MiddleCenter, new Vector2(.5f, 0), new Vector2(0, 96), new Vector2(1200, 50), false, true); var tr = Ui.Box(t, "Track", new Vector2(.5f, 0), new Vector2(0, 84), new Vector2(360, 6), new Color(1, 1, 1, .16f)); titleBar = Ui.Box(tr.transform, "Fill", new Vector2(0, .5f), Vector2.zero, new Vector2(6, 6), Ui.Accent);
        }
        /// <summary>The camera travels around the court while four players keep a rally going.</summary>
        void TitleStep(float dt)
        {
            if (!titleCanvas) return; if (!ready) { load = Mathf.MoveTowards(load, .95f, dt * .12f); titleBar.rectTransform.sizeDelta = new Vector2(360 * load, 6); Ui.Put(titlePress, ""); return; }
            titleBar.transform.parent.gameObject.SetActive(false); titleAge += dt; titleGroup.alpha = Mathf.MoveTowards(titleGroup.alpha, titleOn ? 1 : 0, dt * 3.5f); if (!titleOn) { if (titleGroup.alpha <= 0) { Destroy(titleCanvas.gameObject); titleCanvas = null; } return; }
            Ui.Put(titlePress, padUsed ? "Press A" : Application.isMobilePlatform ? "Tap to start" : "Press any key"); titlePress.color = new Color(1, 1, 1, .62f + .38f * Mathf.Cos(titleAge * 2.6f)); float a = -.75f + titleAge * .055f; cam.transform.position = new Vector3(Mathf.Sin(a) * 13.4f, 3.7f + Mathf.Sin(titleAge * .13f) * .9f, -Mathf.Cos(a) * 14.2f); cam.transform.LookAt(new Vector3(0, 1.35f, 0)); cam.fieldOfView = 44; venue.Focus(0); fill.enabled = false;
        }

        /// <summary>Fade to black, do the change, fade back.</summary>
        IEnumerator Through(Action change)
        {
            busy = true; hud.Fade(true); while (!hud.Dark) yield return null; busy = false; paused = false; AudioListener.pause = false; change(); yield return null; yield return null; hud.Fade(false);
        }
        void Go(Action a) { if (!busy) StartCoroutine(Through(a)); }
        void ToMenu() => Home(MainPage);
        /// <summary>Leaves the match and shows a page in front of the lobby.</summary>
        void Home(Action page) => Go(() => { Clean(); venue.Set(Profile.Venue); page(); });
        void Clean() { sfx.StopSting(); fx.Stop(); saved = null; lesson = -1; cupMatch = false; placeOf = -1; Keep(); replay.Clear(); venue.Turn(false); Build(true, .6f); mode = Mode.Menu; hud.ShowPlay(false); hud.Hint(""); sfx.Music(1); champion = cheering = false; StopTeaching(); }

        // ---------------------------------------------------------------- pages
        void Page(string t, string s, Action back, int start, Action<RectTransform> card, params Row[] r) { shotAge = 0; menu.Open(t, s, r, back, start, card); }
        static string OnOff(bool b) => b ? "On" : "Off";
        int home, lobbyAt;
        /// <summary>The page of a match without coins: everything can be chosen.</summary>
        void FriendlyPage()
        {
            placeOf = -1; LobbyStand(); FreshFaces(); bool solo = Profile.Solo; int was = lobbyAt; var l = Lineup(); if (solo) l = new[] { l[0], l[2] }; Row Nav(string n, Action open, int from) => new Row(n, () => { lobbyAt = from; open(); }).As(Part.Nav); Row Chip(string n, string v, Action open) => new Row(n, () => v, null) { Go = open }.As(Part.Chip); Row Who(int i, string role, Action open) => new Row(Profile.Name(l[i]), open, role, i < l.Length / 2).As(Part.Player, null, () => Above(i));
            var rows = new List<Row>
            {
                new Row("Play", () => Launch(false), "", true).As(Part.Play), Nav("Home", MainPage, 0), Nav("Practice", PracticePage, 2), Nav("Settings", () => { Stand(0, Profile.Player); SettingsPage(FriendlyPage); }, 3),
                Chip("Match", ModeNames[solo ? 1 : 0], ChooseMode), Chip("Court", Venue.Names[Profile.Venue], ChooseCourt), Chip(solo ? "Opponent" : "Opponents", LevelNames[Profile.Level], ChooseLevel), Chip("Speed", Profile.SpeedNames[Profile.Speed], ChooseSpeed), Chip("Length", LengthNames[Profile.Length], ChooseLength),
                Who(0, "You", PlayersPage), Who(1, solo ? "Opponent" : "Partner", ChooseMate)
            };
            if (!solo) { rows.Add(Who(2, "Opponent", ChooseLevel)); rows.Add(Who(3, "Opponent", ChooseLevel)); } Page("Friendly match", "", PracticePage, was, null, rows.ToArray());
        }
        /// <summary>Point on the screen just over a player's hair.</summary>
        Vector3 Above(int i) => i < stand.Count ? cam.WorldToScreenPoint(stand[i].transform.position + Vector3.up * (stand[i].HeadRest + .27f)) : Vector3.zero;

        /// <summary>One match setting on a panel over the lobby. Choosing the marked option once more goes back, like Done.</summary>
        void Choose(string head, int from, string[] names, string[] notes, Func<int> now, Action<int> set, Func<int, Texture> picture = null)
        {
            lobbyAt = from; var rows = new List<Row>(); for (int i = 0; i < names.Length; i++) { int k = i; rows.Add(new Row(names[i], () => { if (now() == k) { FriendlyPage(); return; } set(k); Profile.Save(); }, notes == null ? "" : notes[i]) { On = () => now() == k }.As(Part.Option, picture == null ? null : () => picture(k))); }
            rows.Add(new Row("Done", FriendlyPage, "", true).As(Part.Done)); LobbyStand(); Page(head, "", FriendlyPage, now(), null, rows.ToArray());
        }
        string[] Names(int from, int count) { var n = new string[count]; for (int i = 0; i < count; i++) n[i] = Profile.Name((from + i) % Profile.All); return n; }
        static readonly string[] ModeNames = { "2 on 2", "1 on 1" };
        void ChooseMode() => Choose("How do you want to play?", 4, new[] { "Two on two", "One on one" }, new[] { "With a partner at your side", "Only you and your opponent" }, () => Profile.Solo ? 1 : 0, k => { Profile.Solo = k == 1; LobbyStand(); });
        void ChooseCourt() => Choose("Choose a court", 5, Venue.Names, null, () => Profile.Venue, k => { Profile.Venue = k; venue.Set(k); }, k => views3[k]);
        void ChooseLevel() => Choose(Profile.Solo ? "How strong is the opponent?" : "How strong are the opponents?", 6, LevelNames, new[] { "Slower opponents and more time to hit", "A balanced match", "Fast opponents, precise timing" }, () => Profile.Level, k => Profile.Level = k);
        void ChooseSpeed() => Choose("Game speed", 7, Profile.SpeedNames, new[] { "Calm, good for learning", "Everything moves quicker", "For quick thumbs" }, () => Profile.Speed, k => Profile.Speed = k);
        void ChooseLength() => Choose("Match length", 8, LengthNames, new[] { "Short and quick", "Golden point and tie-break", "Win two sets" }, () => Profile.Length, k => Profile.Length = k);
        void ChooseMate() => Choose(Profile.Solo ? "Who is your opponent?" : "Who is your partner?", 10, Names(Profile.Player + 1, Profile.All - 1), null, () => Profile.Mate - 1, k => { Profile.Mate = k + 1; LobbyStand(); }, k => faces[(Profile.Player + 1 + k) % Profile.All]);
        void Page1(Action open, int from) { lobbyAt = from; open(); }
        void MatchFaces() => Stand(1, Profile.Player, Profile.Partner);
        void Launch(bool cup)
        {
            cupMatch = cup; earned = 0; int st = Mathf.Max(0, Profile.Cup); Go(() =>
            {
                menu.Close(); saved = null; lesson = -1; venue.Set(cup ? Profile.StageVenue[st] : placeOf >= 0 ? Purse.Places[placeOf].Court : Profile.Venue); venue.Turn(false); Build(false, cup ? Profile.StageSkill[st] : Skills[Strength], cup); ClearStand(); fx.Stop(); venue.Focus(0); mode = Mode.Intro; introAge = 0; hud.ShowPlay(false);
                hud.Intro(true, Venue.Names[venue.Now], cup ? "Tournament, " + Profile.Stages[st] : placeOf >= 0 ? $"First to {Rounds} games, {Money(pot)} coins for the winner" : (sim.Solo ? "One on one, " : "") + (sim.Solo ? LengthNames[Profile.Length].ToLower() : LengthNames[Profile.Length])); sfx.Music(0); sfx.Sting(0); crowd.React(.5f); sfx.React(.6f);
            });
        }
        void IntroStep(float dt)
        {
            introAge += dt; float u = Mathf.SmoothStep(0, 1, Mathf.Clamp01(introAge / IntroTime)), a = Mathf.Lerp(1.15f, 0, u), rad = Mathf.Lerp(12.5f, 15.6f, u); cam.transform.position = new Vector3(Mathf.Sin(a) * rad, Mathf.Lerp(3.2f, 6.5f, u), -Mathf.Cos(a) * rad); cam.transform.LookAt(new Vector3(0, Mathf.Lerp(2.2f, .2f, u), Mathf.Lerp(3, -2.7f, u))); cam.fieldOfView = Mathf.Lerp(56, 43, u);
            if (introAge < IntroTime) return; mode = Mode.Play; camPos = cam.transform.position; camLook = new Vector3(0, .2f, -2.7f); hud.Intro(false); hud.ShowPlay(true); Hints(); hud.Say(sim.Server == me ? "Your serve" : "Let's play", sim.Server == me ? Say("Hold {hit}, let go in the green") : "", 2.2f);
        }

        void PausePage()
        {
            var r = new List<Row> { new Row("Resume", () => Pause(false), "", true) }; if (duel != null) { r.Add(new Row("Settings", () => SettingsPage(PausePage))); if (Hosting) r.Add(new Row("Back to the match settings", Regroup, "The current match will be lost")); r.Add(new Row("Leave the match", LeaveOnline)); menu.Open("Paused", "The match waits for both of you", r, () => Pause(false)); return; }
            if (sim.Drill != Drill.None) { if (saved != null) r.Add(new Row("Back to the saved match", EndDrill)); else r.Add(new Row("Another drill", () => PracticePage(PausePage))); }
            else { if (placeOf < 0) r.Add(new Row("Restart", () => Launch(cupMatch), "The current match will be lost")); r.Add(new Row("Practice break", () => PracticePage(PausePage), "The match is kept and goes on later")); }
            r.Add(new Row("Settings", () => SettingsPage(PausePage))); r.Add(new Row("Main menu", ToMenu, placeOf >= 0 && sim.Drill == Drill.None ? "The coins you paid are lost" : "")); menu.Open("Paused", sim.Drill != Drill.None ? Hud.DrillNames[(int)sim.Drill] : Venue.Names[venue.Now], r, () => Pause(false));
        }
        void PracticePage() { Stand(0, Profile.Player); PracticePage(MainPage); }
        void PracticePage(Action back) => PracticeTiles(back);
        void Enter(Action a) { if (mode == Mode.Play) a(); else Go(() => { ClearStand(); venue.Focus(0); a(); }); }

        // ---- tournament
        // ---- players
        bool entry; int zoom; float zoomed = 1;   // zoom: 0 the face, 1 from the waist up, 2 the whole body
        void PlayersPage() { entry = false; editing = Profile.Player; Page2(0); }
        /// <summary>The first page of the game: people put their own player together and run into the game with it.</summary>
        void FirstPage() { entry = true; editing = Profile.Player; zoomed = 2; Page2(99); }
        /// <summary>The number under which a player of this device is known in a match between two homes.</summary>
        int Known(int id) => id == Profile.Mine && link != null && !Hosting ? id + 1 : id;
        void Page2(int at)
        {
            bool own = editing == Profile.Mine, online = link != null; Stand(4, Known(editing));
            void Dress() { int id = Known(editing); if (Profile.Kits != null) Profile.Kits[id] = Profile.OwnKit(editing); if (own && Profile.Worn != null) Profile.Worn[id - Profile.Mine] = Profile.OwnLook(); foreach (var v in stand) v.Dress(id, Profile.Kit(id), venue); Profile.Save(); }
            void Turn(int d) { editing = (editing + d + Profile.All) % Profile.All; if (own || editing == Profile.Mine) Page2(0); else Stand(4, editing); }
            Row Pick(string n, int k, string help) => new Row(n, () => Looks.Names[k][Profile.OwnLook(k)], d => { Profile.OwnLook(k, Profile.OwnLook(k) + d); Dress(); }, help) { Focus = () => zoom = 0 };
            var rows = new List<Row>(); if (!online) rows.Add(new Row("Player", () => own ? "My own" : editing + 1 + " of 4", Turn, "Your own player, or one of the four") { Focus = () => zoom = 1 });
            if (own) { rows.Add(Pick("Hair", 0, "Seven styles")); rows.Add(Pick("Hair color", 1, "Beard and eyebrows follow")); rows.Add(Pick("Beard", 2, "From stubble to a full beard")); rows.Add(Pick("Skin", 3, "Skin color of face and body")); }
            rows.Add(new Row("Outfit", () => Profile.KitNames[Profile.OwnKit(editing)], d => { int k = Profile.OwnKit(editing), n = Profile.KitNames.Length; do k = (k + d + n) % n; while (k >= Profile.FreeKits && !Club.HasShirt(k - Profile.FreeKits)); Profile.Kit(editing, k); Dress(); }, "Color of the shirt and the shorts or skirt") { Focus = () => zoom = 2 }); rows.Add(new Row("Name", () => Profile.OwnName(editing), d => Rename(), "Select to edit, up to 12 letters") { Go = Rename, Focus = () => zoom = 1 });
            rows.Add(new Row(online ? "Done" : entry ? "Let's go" : "Play as this player", () => { if (online) { OnlineLobby(); return; } Profile.Player = editing; Profile.Save(); Dash(); }, "", true) { Focus = () => zoom = 1 });
            Page(entry ? "Your player" : "Players", "Saved on this device", entry ? null : online ? OnlineLobby : (Action)MainPage, Mathf.Min(at, rows.Count - 1), null, rows.ToArray());
        }
        void Rename() => menu.Edit("Player name", Profile.OwnName(editing), s => Profile.Name(editing, s));

        // the chosen player runs towards the camera and on into the game
        float dash = -1; readonly Athlete runner = new Athlete { Index = 2, Team = 1, Side = 1 };
        void Dash()
        {
            if (busy || dash >= 0 || stand.Count != 1) return; menu.Close(); dash = 0; var v = stand[0]; runner.Pos = runner.ViewPos = v.transform.position; runner.Yaw = runner.ViewYaw = v.transform.eulerAngles.y; v.OnStep += (p, f) => sfx.Step(p, f);
        }
        void Running(float dt)
        {
            dash += dt; var v = stand[0]; float fast = 5.4f * Mathf.SmoothStep(0, 1, dash / .55f), k = 1 - Mathf.Exp(-3.6f * dt); var p = runner.ViewPos; p.z = Mathf.Max(-20, p.z - fast * dt); runner.Pos = runner.ViewPos = p; runner.Velocity = new Vector3(0, 0, -fast); runner.Yaw = runner.ViewYaw = Mathf.MoveTowardsAngle(runner.ViewYaw, 180, dt * 200);
            v.Render(runner, sim, dt, cam.transform.position, false, 1); camPos = Vector3.Lerp(camPos, new Vector3(.75f, 1.05f, -17.6f), k); if (dash < .9f) camLook = Vector3.Lerp(camLook, p + Vector3.up * 1.12f, 1 - Mathf.Exp(-9 * dt)); cam.transform.position = camPos; cam.transform.LookAt(camLook); cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 34, k); venue.Focus(Mathf.Max(1, camPos.z < p.z ? p.z - camPos.z : 1));
            fill.transform.position = p + new Vector3(-1, 2.1f, -1.9f); if (dash > .85f && !busy) Go(MainPage);
        }

        static bool CanQuit => !Profile.Web && (!Application.isMobilePlatform || Profile.Tv);
        static readonly string[] SettingTabs = { "Sound", "Display", "Game" };
        void SettingsPage(Action back) => SettingsPage(back, 0, 1);
        void SettingsPage(Action back, int tab, int start)
        {
            Row V(string n, Func<int> g, Action<int> s) => new Row(n, () => (g() * 10).ToString(), d => s(g() + d), "", () => g() * .1f); Row Switch(string n, Func<bool> g, Action<bool> s, string help = "") => new Row(n, () => OnOff(g()), d => s(!g()), help) { On = g };
            var r = new List<Row> { Row.Strip(SettingTabs, () => tab, d => { Profile.Save(); SettingsPage(back, ((tab + d) % 3 + 3) % 3, 0); }) };
            if (tab == 0) { r.Add(V("Music", () => Profile.Music, v => Profile.Music = v)); r.Add(V("Effects", () => Profile.Effects, v => Profile.Effects = v)); r.Add(V("Crowd", () => Profile.Fans, v => Profile.Fans = v)); }
            else if (tab == 1)
            {
                r.Add(new Row("Quality", () => Profile.Slim ? SlimNames[Profile.Quality] : way != Way.Plain ? SharpNames[Profile.Quality] : Quality[Profile.Quality].name, d => { Profile.Quality += d; SetQuality(Profile.Quality); }, "Ultra uses the full resolution and speed of your screen")); r.Add(new Row("Camera", () => CameraNames[Profile.Camera], d => Profile.Camera += d, "The view during play")); r.Add(Switch("Camera shake", () => Profile.Shake, v => Profile.Shake = v)); r.Add(Switch("Replays", () => Profile.Replays, v => Profile.Replays = v, "After special points"));
                if (!Ui.Touch) r.Add(Switch("Key reminder", () => Profile.Hints, v => { Profile.Hints = v; if (paused) Hints(); }, "A line with the keys at the bottom of the screen")); if (!Application.isMobilePlatform) r.Add(Switch("Full screen", () => fullWanted ?? Screen.fullScreen, v => { fullWanted = v; if (v && !Profile.Web) FullSize(); else if (!Profile.Web) Screen.SetResolution(1280, 720, FullScreenMode.Windowed); else Screen.fullScreen = v; }));
                if (Larger() is Resolution big) r.Add(new Row("Resolution", () => Picked() is Resolution now ? $"{now.width} x {now.height}" : "Same as Windows", d => { Profile.Size += d; if (Profile.Size == 2 && Middle() == null) Profile.Size += d; if (fullWanted ?? Screen.fullScreen) FullSize(); }, "Full screen only. Smaller sizes run faster"));
            }
            else { if (!Profile.Tv) r.Add(new Row("Controls", () => Profile.Swipe ? "Tap and swipe" : Ui.Touch ? "Stick and button" : "Keyboard", d => { Profile.Swipe = !Profile.Swipe; thumb = true; if (paused) { Hints(); Card(); } }, "Tap the court to run, swipe to hit. A gamepad always works")); if (duel == null) r.Add(new Row("Computer players", () => Profile.MannerNames[Profile.Manner], d => { Profile.Manner += d; if (sim.Drill == Drill.None) Manners(sim); else if (saved != null) Manners(saved); }, "Classic smashes a lot. The pros hold the net with trays and volleys")); if (duel == null) r.Add(new Row("Game speed", () => Profile.SpeedNames[Profile.Speed], d => Profile.Speed += d, "Speed of the ball and the players")); r.Add(Switch("Landing circle", () => Profile.Circle, v => Profile.Circle = v, "While you hold a shot button: where your ball will land")); r.Add(Switch(Ui.Touch ? "Vibration" : "Controller rumble", () => Profile.Rumble, v => Profile.Rumble = v, Ui.Touch ? "When you change the shot, on phones that can" : "On your own shots")); }
            if (tab == 2 && CanQuit && mode == Mode.Menu) r.Add(new Row("Quit the game", Application.Quit)); r.Add(new Row("Back", () => { Profile.Save(); back(); })); menu.Open("Settings", "", r, () => { Profile.Save(); back(); }, start);
        }
        bool? fullWanted;
        void HowPage()
        {
            Stand(-1); Page("How to play", "", MainPage, 0, p => { if (Profile.Swipe && !padUsed && !Profile.Tv) Table(p, Ui.Touch ? "Touch screen" : "Mouse or finger", SwipeTable, 0, 0, 2); else if (Ui.Touch) Table(p, "Touch screen", new List<(string, string)> { ("Run and aim; at the edge: sprint", "Left thumb"), ("Hit: hold and you run to the ball", "Racket"), ("Let go in the green", "Full power"), ("Lob, over two at the net", "Drag up"), ("Smash, on a high ball", "Drag down"), ("Soft shot to an exact place", "Touch their court"), ("Learned shots: they come by themselves", "Your aim") }, 0, 0, 2, new[] { Ui.RunSign, Ui.RacketSign, Ui.TargetSign, Ui.LobSign, Ui.SmashSign, Ui.SoftSign, Ui.StarSign }); else if (Profile.Web) Table(p, "Keyboard", new List<(string, string)> { ("Run and aim", "Arrows"), ("Hit: hold to run, let go in the green", "A"), ("Lob, over two at the net", "S"), ("Smash, on a high ball", "D"), ("Soft shot: move the target, let go", "F"), ("Sprint", "Shift"), ("Partner to the net / back", "E / Q"), ("Learned shots: by themselves", "Your aim"), ("Pause", "P") }, 0); else Table(p, "Keyboard", new List<(string, string)> { ("Run and aim", "WASD"), ("Hit: hold to run, let go in the green", "Space"), ("Lob, over two at the net", "L"), ("Smash, on a high ball", "K"), ("Soft shot: move the target, let go", "F"), ("Aim without running", "Arrows"), ("Sprint", "Shift"), ("Partner to the net / back", "E / Q"), ("Learned shots: by themselves", "Your aim") }, 0); Table(p, "The rules in short", new List<(string, string)> { ("The ball may bounce once at most", "Floor"), ("Allowed after a bounce on your side", "Walls"), ("Straight into their wall is out", "Hit"), ("Diagonal, below the waist", "Serve"), ("Change after odd games", "Ends") }, 442, 1, 2); }, new Row("Start the tutorial", () => Enter(() => { lesson = 0; Lesson(); }), "Learn while you play", true), new Row("Back", MainPage));
        }
        void CreditsPage() { Stand(0, Profile.Player); Page("Credits", "", MainPage, 0, p => { Table(p, "Sources and licenses", new List<(string, string)> { ("Motion", "100STYLE, Mason et al. 2022 (CC BY 4.0)"), ("Heads", "ICT-FaceKit, USC (MIT)"), ("Fonts", "Inter, Noto Sans Hebrew (OFL 1.1)"), ("Racket marks", "padelful.com, 26 December 2026"), ("Racket names", "Belong to their makers. Drawn for this game"), ("Rackets, benches, cup", "Modelled with Bob (MIT)"), ("Music, sound, venues", "Made for this game") }, 0, 0); }, new Row("Back", MainPage)); }

        /// <summary>Card with a heading and rows of label and value.</summary>
        void Table(RectTransform p, string head, List<(string, string)> rows, float up = 0, int slot = -1, int of = 1, int[] signs = null)
        {
            if (Ui.Touch)
            {   // large print; slot >= 0 puts the table under the heading, otherwise it goes below the list, or into the lower right corner when there is no room
                bool top = slot >= 0; float room = menu.High - menu.Bottom - 48, high = top ? Mathf.Min(60, (menu.High - 398) / rows.Count) : Mathf.Min(50, (room - 84) / rows.Count); bool under = !top && high >= 40; if (!top && !under) high = 50; float wide = top ? Mathf.Min(of == 1 ? 1060 : 860, (menu.SheetWidth - (of - 1) * 20) / of) : under ? 720 : Mathf.Min(600, menu.SheetWidth - 740), tall = 84 + rows.Count * high; var c = Ui.Card(top || under ? menu.Sheet : p, "Card", top || under ? new Vector2(0, 1) : new Vector2(1, 0), top ? new Vector2(slot * (wide + 20), -156) : under ? new Vector2(0, tall + 28 - menu.High) : Vector2.zero, new Vector2(wide, tall)); float inside = signs == null ? 28 : 88;
                Ui.Label(c.transform, head, 34, Ui.Warm, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(28, -14), new Vector2(wide - 56, 48), true);
                int size = top ? 29 : 26, print = size; var both = new List<Text>();
                for (int i = 0; i < rows.Count; i++)
                {
                    float y = -68 - i * high; var a = Ui.Label(c.transform, rows[i].Item1, size, Ui.Soft, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(inside, y), new Vector2(wide * .6f, high)); if (signs != null) Ui.Sign(c.transform, signs[i], new Vector2(0, 1), new Vector2(26, y - (high - 48) * .5f), 48, Color.white); var b2 = Ui.Label(c.transform, rows[i].Item2, size, Color.white, TextAnchor.MiddleRight, new Vector2(1, 1), new Vector2(-28, y), new Vector2(wide * .6f, high), true);
                    float need = a.preferredWidth + b2.preferredWidth + 24, have = wide - 28 - inside; if (need > have) print = Mathf.Min(print, Mathf.Max(17, (int)(size * have / need))); both.Add(a); both.Add(b2);
                }
                foreach (var x in both) x.fontSize = print; return;      // one size for the whole card
            }
            const float h = 40; var b = Ui.Card(p, "Card", new Vector2(1, 0), new Vector2(0, up), new Vector2(640, 76 + rows.Count * h)); Ui.Label(b.transform, head, 28, Ui.Warm, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(26, -12), new Vector2(580, 44), true);
            var all = new List<(Text, Text)>(); float fit = 1;
            for (int i = 0; i < rows.Count; i++) { float y = -60 - i * h; var l = Ui.Label(b.transform, rows[i].Item1, 22, Ui.Soft, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(26, y), new Vector2(480, h)); var v = Ui.Label(b.transform, rows[i].Item2, 22, Color.white, TextAnchor.MiddleRight, new Vector2(1, 1), new Vector2(-26, y), new Vector2(520, h), true); all.Add((l, v)); fit = Mathf.Min(fit, 588 / (l.preferredWidth + v.preferredWidth + 20)); }
            if (fit < 1) foreach (var (l, v) in all) l.fontSize = v.fontSize = Mathf.Max(16, (int)(22 * fit));      // one size for the whole card
        }

        // ---------------------------------------------------------------- after a match
        void Results()
        {
            bool won = sim.Score.Winner == 0, cup = cupMatch, friend = duel != null; var m = sim; mode = Mode.Results; hud.ShowPlay(false); hud.Hint(""); replay.Clear(); Profile.Record(m, won); int st = Mathf.Max(0, Profile.Cup), at = placeOf; champion = cup && won && st >= 2; if (won) Earn(cup ? 10 : 5); int got = earned; earned = 0; string head = champion ? "Champions!" : won ? "You won!" : "You lost", under = "";
            foreach (var f in m.Score.Finished) under += (under.Length > 0 ? ",  " : "") + f.a + " : " + f.b; prize = Club.End(won, champion ? Purse.CupPrize : friend ? Purse.FriendCoins : at >= 0 ? pot : 0, at, Clock, champion ? 2 : -1); var ways = new List<(string, Action, string)>();
            if (friend) { if (Hosting) { ways.Add(("Rematch", StartOnline, "")); ways.Add(("Settings", Regroup, "")); } else under += (under.Length > 0 ? ".  " : "") + OtherName + " can start the next match"; ways.Add(("Leave", LeaveOnline, "")); }
            else if (cup)
            {
                if (champion) { Profile.Titles++; Profile.Cup = -1; under = "You won the weekend cup,  " + under; } else if (won) { Profile.Cup = st + 1; under = "You reached the " + Profile.Stages[st + 1].ToLower() + ",  " + under; ways.Add(("Play the " + Profile.Stages[st + 1].ToLower(), () => Launch(true), "")); ways.Add(("Home", ToMenu, "")); } else { Profile.Cup = -1; under = "Out in the " + Profile.Stages[st].ToLower() + ",  " + under; }
                if (!won || champion) { ways.Add(("Home", ToMenu, "")); ways.Add(("New cup", () => Home(CupPage), "")); }
            }
            else if (at >= 0) { bool again = Club.Can(at); if (again) ways.Add(("Rematch", () => PlayPlace(at), Club.Fee(at) == 0 ? "" : Money(Club.Fee(at)))); ways.Add(("Home", ToMenu, "")); ways.Add(("Places", () => Home(() => PlacesPage(Profile.Solo)), "")); } else { ways.Add(("Rematch", () => Launch(false), "")); ways.Add(("Home", ToMenu, "")); ways.Add(("Change", () => Home(FriendlyPage), "")); }
            Keep(); cheering = won; Stand(6, sim.Solo ? new[] { who[0] } : new[] { who[0], who[1] }); if (won) fx.Confetti(new Vector3(0, 0, -11), champion ? 9 : 4); sfx.Music(2); crowd.React(won ? .8f : .3f); if (champion) sfx.Sting(1);
            string P(int[] a) => a[0] + " : " + a[1]; PrizePage(won, under, prize, got, ways, new List<(string, string)> { ("Winners, you and them", P(m.Winners)), ("Errors", P(m.Errors)), ("Longest rally", m.LongestRally + " shots"), ("Fastest shot", Mathf.RoundToInt(m.FastestKmh) + " km/h") }, friend ? (Action)null : ToMenu, head);
        }

        // ---------------------------------------------------------------- practice results, tutorial and target challenge
        const int TargetBalls = 20;
        static readonly (string head, string text, Drill drill, int goal)[] Lessons = { ("Step 1: Run", "Move with {move}", Drill.Ground, 0), ("Step 2: Hit", "Hold {hit}: you run to the ball. Let go in the green", Drill.Ground, 3), ("Step 3: Aim", "Hold {hit}, aim at the rings with {aim}", Drill.Targets, 2), ("Step 4: Smash", "High ball: {holdsmash}, let go as it drops", Drill.Smash, 2), ("Step 5: Bandeja", "From further back it is softer: {holdsmash}", Drill.Bandeja, 2), ("Step 6: Soft shot", "{soft}", Drill.Ground, 2) };
        /// <summary>Puts the names of the keys, buttons or touch controls in use into a text. {soft} and the special shots are whole phrases, the others are names.</summary>
        string Say(string s)
        {
            if (ByThumb && SwipeWords.TryGetValue(s, out var other)) return other; bool t = touch.On || ByTouch; string By(string finger, string pad, string web, string keys) => t ? finger : padUsed ? pad : Profile.Web ? web : keys;
            foreach (var (a, b) in new[] { ("{move}", By("the left stick", "the left stick", "the arrows", "WASD")), ("{aim}", By("the left stick", "the left stick", "the arrows", "the arrows")), ("{spin}", "Hold {hit}, aim wide to a side"), ("{wall}", "Hold {hit}, aim back at your glass"), ("{legs}", "Run back, hold {hit}, aim back"), ("{softkey}", By("touch their court", "R1", "F", "F")), ("{holdsmash}", By("drag the racket down", "hold X", "hold D", "hold K")), ("{Holdsmash}", By("Drag the racket down", "Hold X", "Hold D", "Hold K")), ("{smash}", By("drag down", "X", "D", "K")), ("{hit}", By("the racket", "A", "A", "Space")),
                ("{soft}", By("Touch their court close to the net, let go", "Hold R1, move the target with a stick, let go", "Hold F, move the target with the arrows, let go", "Hold F, move the target with the arrows, let go")) }) s = s.Replace(a, b); return s;
        }
        int done;
        void Lesson() { var l = Lessons[lesson]; done = 0; StartDrill(l.drill); walked = 0; walkedFrom = me.Pos; Card(); }
        void Card()
        {
            if (sim.Drill == Drill.None) return;
            if (teach >= 0) hud.DrillCard(SkillNames[teach], Say(Moments[teach][Mathf.Clamp(moment, 0, 2)]), showing > 0 ? "Watch" : done + " / " + ToLearn);
            else if (lesson >= 0) { var l = Lessons[lesson]; hud.DrillCard(l.head, Say(l.text), l.goal == 0 ? "" : done + " / " + l.goal); }
            else if (sim.Drill == Drill.Targets) hud.DrillCard(Hud.DrillNames[(int)sim.Drill], $"{TargetBalls - sim.DrillTries} balls left, best {Profile.BestTargets}", targetScore + " pts"); else hud.DrillCard(Hud.DrillNames[(int)sim.Drill], Say(DrillHelp[(int)sim.Drill]), sim.DrillGood + " / " + sim.DrillTries);
        }
        void Drilled(MatchSim.DrillResult d)
        {
            if (showing > 0) { if (--showing == 0) YourTurn(); return; }
            if (d.Good && gained < DrillPoints) { gained++; Earn(1); if (gained == 1) hud.Chip("+1 star"); }
            int p = 0; if (sim.Drill == Drill.Targets && d.Good) { float off = Vector3.Distance(new Vector3(d.Landing.x, 0, d.Landing.z), sim.Target); p = off < .45f ? 3 : off < .9f ? 2 : 1; targetScore += p; Tally(Purse.Deed.Target); }
            string side = d.Landing.x < -1.2f ? "left" : d.Landing.x > 1.2f ? "right" : "middle"; if (d.Hit) hud.Say(d.Good ? p == 3 ? "Bullseye!" : "Great" : "Again", p > 0 ? "+" + p + " points" : d.Landing.z > 0 ? $"{Mathf.RoundToInt(d.Kmh)} km/h, landed {side}" : "The ball did not land in their court", 1.5f, d.Good); else if (d.Miss != Miss.None) MissedBall(d.Miss);
            if (d.Good) { sfx.Point(true); crowd.React(.2f); if (lesson != 5 || d.Shot == Shot.Drop) done++; } Card();
            if (teach >= 0) { if (d.Good && done == ToLearn) StartCoroutine(Learnt()); return; }
            if (lesson >= 0 && Lessons[lesson].goal > 0 && done == Lessons[lesson].goal && d.Good) StartCoroutine(NextLesson());
            else if (lesson < 0 && sim.Drill == Drill.Targets && sim.DrillTries >= TargetBalls) StartCoroutine(Through(TargetResults));
        }
        IEnumerator NextLesson()
        {
            var from = sim; yield return new WaitForSeconds(.9f); if (sim != from || lesson < 0) yield break; lesson++;
            if (lesson < Lessons.Length) { while (paused) yield return null; if (sim == from && lesson >= 0) { sfx.Click(2); Lesson(); } }
            else { if (!Profile.Taught) Earn(10); Profile.Taught = true; Profile.Save(); hud.Say("Tutorial complete!", "You are ready for your first match", 3); fx.Confetti(new Vector3(0, 1.5f, -4), 2.5f); sfx.Sting(1); lesson = -1; yield return new WaitForSeconds(3.2f); if (sim == from) { if (saved != null) EndDrill(); else ToMenu(); } }
        }
        void LessonWalk() { if (lesson != 0 || sim.Drill != Drill.Ground || paused) return; float d = (me.Pos - walkedFrom).magnitude; walkedFrom = me.Pos; bool was = walked < 9; if (d < 1) walked += d; if (was && walked >= 9) { hud.Say("Nice", "", 1.2f); StartCoroutine(NextLesson()); } }
        void TargetResults()
        {
            bool best = targetScore > Profile.BestTargets; int good = sim.DrillGood; if (best) { Profile.BestTargets = targetScore; Profile.Save(); fx.Confetti(new Vector3(0, 0, -11), 4); } mode = Mode.Results; hud.ShowPlay(false); hud.Hint(""); cheering = best; Stand(6, Profile.Player); sfx.Music(2); sfx.Sting(best ? 1 : 0); int sc = targetScore;
            var gift = new Prize { Coins = good * Purse.TargetCoins }; Club.Get(gift.Coins); Keep(); int stars = earned; earned = 0; var ways = new List<(string, Action, string)> { ("One more", () => Enter(() => StartDrill(Drill.Targets)), "") }; if (saved != null) ways.Add(("Back to the match", () => Go(() => { ClearStand(); mode = Mode.Play; hud.ShowPlay(true); menu.Close(); venue.Focus(0); EndDrill(); Hints(); }), "")); ways.Add(("Home", ToMenu, ""));
            PrizePage(true, "Target challenge", gift, stars, ways, new List<(string, string)> { ("Points", sc.ToString()), ("Hits", good + " of " + TargetBalls), ("Best", Profile.BestTargets.ToString()), ("Stars for skills", "+" + stars) }, ToMenu, best ? "New record!" : "Well played");
        }

        // ---------------------------------------------------------------- characters standing in front of the menu camera
        readonly List<CharacterView> stand = new List<CharacterView>(); string standKey = ""; int shot; float shotAge, standAge, nextGesture; static readonly Gesture[] Idles = { Gesture.Strings, Gesture.Wipe, Gesture.Pump, Gesture.Nod };
        void ClearStand() { dash = -1; foreach (var v in stand) Destroy(v.gameObject); stand.Clear(); standKey = ""; fill.enabled = false; if (cupObject) cupObject.SetActive(false); }
        /// <summary>kind: 0 one player from the waist up, 1 a pair, 2 whole body, 3 all beside each other, 5 the whole body on the left of the picture, 4 one player as close as "zoom" says, -1 nobody.</summary>
        /// <summary>The court alone, behind pages full of cards. The player stays loaded and is only hidden.</summary>
        void Empty() { shot = -1; foreach (var v in stand) v.gameObject.SetActive(false); }
        void Stand(int kind, params int[] list)
        {
            string key = string.Join(",", list); foreach (int id in list) key += FaceKey(id); key += Club.Racket; shot = kind; foreach (var v in stand) v.gameObject.SetActive(true); if (dash < 0 && key == standKey && (list.Length > 0) == stand.Count > 0) return; ClearStand(); standKey = key; standAge = 0; nextGesture = 3.5f;
            for (int i = 0; i < list.Length; i++) { float x = list.Length == 1 ? 0 : list.Length == 4 ? Lobby[i] : (i == 0 ? -1 : 1) * (kind == 3 ? 1.35f : .36f); var v = Instantiate(characterPrefabs[Profile.Model(list[i])], new Vector3(x, 0, -12), Quaternion.Euler(0, 180 - x * (kind == 3 ? 5 : 22), 0)).GetComponent<CharacterView>(); v.name = "Portrait " + (list[i] + 1); v.Dress(list[i], Profile.Kit(list[i]), venue); stand.Add(v); }
        }
        static readonly float[] Lobby = { -2.05f, -.95f, .95f, 2.05f };
        float swing = 34, near;   // in the lobby nothing between the camera and the four players is drawn: plants and parasols stand there
        void Stage(float dt)
        {
            if (dash >= 0 && stand.Count == 1) { Running(dt); return; } standAge += dt; shotAge += dt; float t = Time.time, top = 1.72f; if (stand.Count > 0) { top = 0; foreach (var v in stand) top = Mathf.Max(top, v.HeadRest); }
            float lens = 25, D = shot == 0 ? 2.7f : shot == 1 || shot == 6 ? 3.7f : 5.4f, y = shot == 0 ? top - .20f : shot == 1 || shot == 6 ? top - .30f : .98f; if (shot < 0) { D = 8; y = 1.9f; } if (shot == 6) { float far = stand.Count > 1 ? Mathf.Clamp(1.8f / cam.aspect, 1, 1.4f) : 1; D *= far; y -= .16f * (far - 1); } if (shot == 4) { zoomed = Mathf.Lerp(zoomed, zoom, 1 - Mathf.Exp(-5 * dt)); float a = Mathf.Min(1, zoomed), b = Mathf.Max(0, zoomed - 1); D = Mathf.Lerp(Mathf.Lerp(1.55f, 2.7f, a), 5.4f, b); y = Mathf.Lerp(Mathf.Lerp(top + .01f, top - .20f, a), .98f, b); } if (shot == 3) { float tall = top + .24f, H = menu.High, room = H - Menu.LobbyLow - Menu.LobbyHigh, all = Mathf.Max(tall * H / room, 5.7f / cam.aspect); D = Mathf.Min(7.4f, all / (2 * Mathf.Tan(12.5f * Mathf.Deg2Rad))); lens = 2 * Mathf.Atan(all / (2 * D)) * Mathf.Rad2Deg; y = all * (.5f - (Menu.LobbyLow + (room - tall / all * H) * .4f) / H); } if (shot == 5) { float all = top + .62f; D = all / (2 * Mathf.Tan(12.5f * Mathf.Deg2Rad)); y = top + .50f - all * .5f; } float w = .788f * D * cam.aspect / 1.778f; var pos = new Vector3((shot == 3 ? 0 : shot == 5 ? .218f * 2 * D * Mathf.Tan(12.5f * Mathf.Deg2Rad) * cam.aspect : w * (shot == 6 ? cam.aspect < 1.6f ? .30f : .25f : Ui.Touch ? -.27f : -.19f)) + Mathf.Sin(t * .35f) * .05f, y + Mathf.Sin(t * .27f) * .02f, -12 - D); if (cheering && (shot == 1 || shot == 6)) pos.y -= .02f;
            for (int i = 0; i < stand.Count; i++) { var v = stand[i]; if (!v.gameObject.activeSelf) continue; v.Pose(dt, cheering || standAge % 8 > .4f && standAge % 8 < 3f, shot == 4 && zoom == 0 ? v.transform.position + v.transform.forward * 4 + Vector3.up * v.HeadRest : pos, cheering, i, stand.Count > 1 ? stand[i ^ 1] : null); if (shot == 5) v.transform.rotation = Quaternion.Euler(0, 172 + Mathf.Sin(standAge * .4f) * 9, 0); if (shot == 2 || shot == 4) { swing = Mathf.Lerp(swing, zoom == 0 && shot == 4 ? 62 : 34, dt * 2); v.transform.rotation = Quaternion.Euler(0, 180 + Mathf.Sin(standAge * .55f) * swing, 0); } }
            if (!cheering && stand.Count > 0 && shot >= 0 && standAge > nextGesture) { nextGesture = standAge + UnityEngine.Random.Range(5f, 9f); int one = UnityEngine.Random.Range(0, stand.Count); stand[one].Play(Idles[UnityEngine.Random.Range(0, stand.Count > 1 ? 4 : 3)], stand.Count > 1 ? stand[one ^ 1] : null); }
            cam.transform.position = pos; cam.transform.rotation = Quaternion.Euler(shot < 0 ? -2 : shot == 3 || shot == 5 ? 0 : 1.5f, 0, 0); cam.fieldOfView = lens; if (near == 0) near = cam.nearClipPlane; cam.nearClipPlane = shot == 3 ? 2.5f : near; camPos = pos; camLook = pos + Vector3.forward * 8; venue.Focus(D);
            fill.enabled = true; fill.transform.position = new Vector3(-1.0f, top + .45f, -13.9f); fill.intensity = venue.Now == Venue.Beach ? 1.2f : venue.Now == Venue.Roof ? 5.5f : 4.2f; fill.color = venue.Now == Venue.Roof ? new Color(1, .86f, .74f) : new Color(1, .95f, .88f); fill.range = 7; if (shot == 3) { fill.transform.position = new Vector3(-.4f, 2.5f, -15.6f); fill.range = 11; fill.intensity *= 2.6f; }
            if (champion) { if (!cupObject) MakeCup(); cupObject.SetActive(true); cupObject.transform.position = new Vector3(0, top - .60f, -12.75f); cupObject.transform.rotation = Quaternion.Euler(0, t * 30, 0); } else if (cupObject) cupObject.SetActive(false);
        }
        void MakeCup()
        {
cupObject = new GameObject("Cup"); cupObject.AddComponent<MeshFilter>().sharedMesh = Kit.Get("cup"); cupObject.AddComponent<MeshRenderer>().sharedMaterials = new[] { venue.parts.trophy, venue.Prop(0, .7f, Color.white, 0) }; cupObject.transform.localScale = Vector3.one * .72f;
        }
    }
}
