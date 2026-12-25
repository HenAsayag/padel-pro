using System;
using System.Collections.Generic;
using UnityEngine;

namespace Padel
{
    /// <summary>What the host decides about a match over the internet. Sent again and again, so nothing has to be confirmed.</summary>
    public class Room
    {
        /// <summary>0 against each other with computer partners, 1 one against one, 2 together against the computer.</summary>
        public int Mode; public bool Versus => Mode < 2; public bool Solo => Mode == 1;
        /// <summary>Cast: four numbers out of six, the four people and the own players of host (4) and guest (5). Kits and names belong to those numbers.</summary>
        public int Venue, Speed, Length, Level, Match; public readonly int[] Cast = { 0, 1, 2, 3 }, Kits = new int[6]; public readonly string[] Names = { "", "", "", "", "", "" }; public readonly int[][] Worn = { new int[4], new int[4] };
        public static void Look(Wire w, int[] l) { for (int k = 0; k < 4; k++) w.Small(ref l[k], Looks.Names[k].Length); }
        public int Host => Cast[0]; public int Guest => Cast[Versus ? 2 : 1];
        public void Sync(Wire w)
        {
            w.Small(ref Mode, 3); w.Small(ref Venue, 3); w.Small(ref Speed, 3); w.Small(ref Length, 3); w.Small(ref Level, 3); w.Short(ref Match); int all = 0;
            for (int i = 0; i < 4; i++) { w.Small(ref Cast[i], 6); if ((all & 1 << Cast[i]) != 0) w.Bad = true; all |= 1 << Cast[i]; }
            for (int i = 0; i < 6; i++) { w.Small(ref Kits[i], Profile.KitNames.Length); w.Text(ref Names[i], 12); } foreach (var l in Worn) Look(w, l);
        }
    }
    /// <summary>What the guest wants: which player, under which name, in which colour, and how the own player looks.</summary>
    public class Seat { public int Wish, Kit; public string Name = ""; public int[] Worn = new int[4]; public void Sync(Wire w) { w.Small(ref Wish, Profile.All); w.Small(ref Kit, Profile.KitNames.Length); w.Text(ref Name, 12); Room.Look(w, Worn); } }

    /// <summary>Playing from two computers: the pages, the lobby and the running match.</summary>
    public partial class Game
    {
        Link link; Duel duel; Room room = new Room(); Seat seat = new Seat(); readonly Wire packet = new Wire(), parcel = new Wire(); int playing, matches, joined; float netSend, idle; bool roomKnown, inLobby, lost, ran; string roomKey = "", onPaper = "";
        /// <summary>The game in the browser; behind # the code, which the browser keeps to itself.</summary>
        const string Site = "https://henasayag.github.io/padel-web/"; float knock; bool Hosting => link != null && link.Host; int MyCast => Hosting ? room.Host : room.Guest; int OtherCast => Hosting ? room.Guest : room.Host; string OtherName => room.Names[OtherCast] ?? "";

        // ---------------------------------------------------------------- pages
        void OnlinePage()
        {
            Stand(1, Profile.Player, Profile.Partner); Page("Play online", "Two homes, one match. Computer, phone and browser play together", MainPage, 0, Homes, new Row("Create a game", () => Connect(true, Link.NewCode()), "You get a code for the other player", true), new Row("Join with a code", EnterCode, "Type the code that the other player sees"), new Row("Back", MainPage));
        }
        void Homes(RectTransform p) => Table(p, "How it works", new List<(string, string)> { ("One player", "Create a game, send the code or link"), ("The other player", "Join with the code, or open the link"), ("Windows, Mac, Android, browser", "Any two of them, same version") });
        void EnterCode() => menu.Edit("Code from the other player", "", s => Connect(false, s), true);

        void Connect(bool host, string code)
        {
            code = Link.Clean(code); if (code.Length != 8) { OnlinePage(); return; } Hangup(); joined = playing = matches = 0; roomKnown = lost = false; room = new Room { Mode = Profile.Solo ? 1 : 0, Venue = Profile.Venue, Speed = Profile.Speed, Length = Profile.Length, Level = Profile.Level }; seat = new Seat(); link = NewLink(host, code); link.Got = Parcel; WaitPage();
        }
#if UNITY_WEBGL && !UNITY_EDITOR
        static Link NewLink(bool host, string code) { Link.Derive = Web.Derive; return new Link(host, code, new Web.Notes(), new Web.Channel()); }
        static void Copy(string s) => Web.PadelCopy(s); static string Here => Web.Page();
        /// <summary>Somebody opened the link of a game that is waiting.</summary>
        void Invited(float dt) { if (!ready || mode != Mode.Menu || busy || (knock -= dt) > 0) return; knock = .5f; var c = Web.Invited(); if (c == null) return; titleOn = false; MainPage(); Connect(false, c); }
#else
        static Link NewLink(bool host, string code) => new Link(host, code, Board.New()); static void Copy(string s) => GUIUtility.systemCopyBuffer = s; static string Here => Site; void Invited(float dt) { }
#endif
        void WaitPage()
        {
            inLobby = false; Stand(1, Profile.Player, Profile.Partner); var r = new List<Row>(); if (link.Host) {
                int copied = -1; void Give(int k, string name, string help, Func<string> what) { var row = new Row(name, null, help, k == 0); row.Name = () => copied == k ? "Copied" : name; row.Go = () => { onPaper = what(); if (!Profile.Frozen) Copy(onPaper); copied = k; menu.Refresh(); }; r.Add(row); }
                Give(0, "Copy a link", "Opens the game in the browser and joins at once", () => Here + "#join=" + link.Code); Give(1, "Copy the code", "For the game on a computer or phone", () => Link.Pretty(link.Code));
            } else r.Add(new Row("Another code", () => { Hangup(); OnlinePage(); EnterCode(); }));
            r.Add(new Row("Cancel", Cancel)); Page(link.Host ? "Code:  " + Link.Pretty(link.Code) : "Joining " + Link.Pretty(link.Code), " ", Cancel, 0, Homes, r.ToArray()); menu.Under(Progress());
        }
        void Cancel() { Hangup(); OnlinePage(); }
        string Progress()
        {
            switch (link.At)
            {
                case Link.Stage.Starting: return "Getting ready"; case Link.Stage.Waiting: return link.Since > 6 && !link.Online ? "No internet connection. In the same home it still works" : "Waiting for the other player. Keep this page open";
                case Link.Stage.OtherVersion: return "The other side has a different version of the game"; case Link.Stage.Failed: return "This device does not allow the connection"; case Link.Stage.Open: return "Connected";
            }
            if (link.Taken) return "This game already has two players"; if (link.Found) return link.Since < 15 ? "Found the other player, connecting" : "The networks block a direct connection. Wi-Fi instead of mobile data often helps"; return link.Since < 12 ? "Looking for the game" : link.Online ? "No answer yet. Is the code right and the other game open?" : "No internet connection";
        }

        void OnlineLobby()
        {
            inLobby = true; bool h = Hosting; var r = new List<Row>(); Row Set(string n, Func<string> v, Action<int> step, string help = "") => new Row(n, v, h ? d => { step(d); Settle(); } : null, h ? help : OtherName + " chooses this");
            if (h) r.Add(new Row("Start the match", StartOnline, "", true)); r.Add(new Row("Player", () => Wished == Profile.Mine ? "My own" : Wished + 1 + " of 4", Swap, "Your own player, or one of the four")); r.Add(new Row("Look", () => { inLobby = false; entry = false; editing = Wished; Page2(0); }, "Hair, beard, skin and outfit")); r.Add(new Row("Name", () => room.Names[MyCast], d => RenameMe(), "Select to edit, up to 12 letters") { Go = RenameMe });
            r.Add(Set("Mode", () => RoomModes[room.Mode], d => room.Mode = (room.Mode + d + 3) % 3, "Against each other with computer partners, one on one, or together")); r.Add(Set("Court", () => Venue.Names[room.Venue], d => room.Venue = (room.Venue + d + 3) % 3)); r.Add(Set("Speed", () => Profile.SpeedNames[room.Speed], d => room.Speed = (room.Speed + d + 3) % 3)); r.Add(Set("Length", () => LengthNames[room.Length], d => room.Length = (room.Length + d + 3) % 3)); r.Add(Set("Computer players", () => LevelNames[room.Level], d => room.Level = (room.Level + d + 3) % 3)); r.Add(new Row("Leave", LeaveOnline));
            Stand(1, MyCast, OtherCast); Page("Online match", " ", null, 0, null, r.ToArray()); menu.Under(Line()); roomKey = "";
        }
        static readonly string[] RoomModes = { "Against each other", "One on one", "Together" };
        string Line() => link.Silence > 2 ? "Connection lost, trying again" : $"With {OtherName},  {Mathf.Max(1, Mathf.RoundToInt(link.Trip))} ms over {link.Route}" + (Hosting ? "" : $".  {OtherName} starts the match");
        /// <summary>The own player, or the next of the four that the other person has not taken.</summary>
        // what this side asked for: a guest knows it before the answer of the host is back
        bool Gone(int k) => k < Profile.Mine && k == OtherCast;
        int Wished => Gone(Profile.Player) ? Mathf.Min(MyCast, Profile.Mine) : Profile.Player;
        void Swap(int d) { int i = Wished; do i = (i + d + Profile.All) % Profile.All; while (Gone(i)); Profile.Player = i; Profile.Save(); if (Hosting) Settle(); }
        void RenameMe() { int i = Wished; menu.Edit("Your name", room.Names[Known(i)], s => { Profile.Name(i, s); if (Hosting) Settle(); }); }

        /// <summary>The host puts the match together: both people as they wish, the computer players from whoever is left.</summary>
        static float Dye(int kit) => kit == 0 ? Profile.KitFrom[Profile.Mine] : Profile.KitHue[kit];
        void Settle()
        {
            const int his1 = Profile.Mine + 1; int a = Profile.Player, b = seat.Wish == Profile.Mine ? his1 : seat.Wish; bool moved = b == a; if (moved) b = (a + 1) % 4; int c = Profile.Partner; while (c == a || c == b) c = (c + 1) % 4; int d = 0; while (d == a || d == b || d == c) d++; var t = room.Versus ? new[] { a, c, b, d } : new[] { a, b, c, d };
            for (int i = 0; i < 6; i++) { if (i < 4) room.Cast[i] = t[i]; bool his = i == b && !moved; room.Names[i] = his && seat.Name.Length > 0 ? seat.Name : i == his1 ? "Guest" : i == Profile.Mine && Profile.GivenName(i).Length == 0 ? "Host" : Profile.OwnName(i); room.Kits[i] = his ? seat.Kit : i == his1 ? 0 : Profile.OwnKit(i); }
            if (a == Profile.Mine && b == his1 && Mathf.Abs(Dye(room.Kits[a]) - Dye(room.Kits[b])) < .08f) room.Kits[b] = room.Kits[a] == 1 ? 4 : 1;   // two own players never wear the same shirt
            for (int k = 0; k < 4; k++) { room.Worn[0][k] = Profile.OwnLook(k); room.Worn[1][k] = seat.Worn[k]; }
            if (room.Names[a] == room.Names[b]) room.Names[b] = room.Names[b].Substring(0, Mathf.Min(10, room.Names[b].Length)) + " 2"; Shared(room);
        }

        static void Shared(Room r) { Profile.Names = r?.Names; Profile.Kits = r?.Kits; Profile.Worn = r?.Worn; }

        // ---------------------------------------------------------------- the line, every frame and on every page
        void NetStep(float dt)
        {
            if (link == null) { Invited(dt); return; } link.Poll(Time.realtimeSinceStartupAsDouble); if (link.Left) { if (!busy) Gone(); return; }
            if (link.At != Link.Stage.Open && joined == 0) { if (menu.IsOpen && !menu.Editing && !inLobby) menu.Under(Progress()); return; }
            if ((netSend -= dt) <= 0) { netSend = .2f; packet.Write(); if (Hosting) { Settle(); room.Sync(packet); link.Send(Link.Room, packet); } else { seat.Wish = Profile.Player; seat.Kit = Profile.OwnKit(seat.Wish); seat.Name = Profile.GivenName(seat.Wish); seat.Worn = Profile.OwnLook(); seat.Sync(packet); link.Send(Link.Seat, packet); } }
            if (busy) return; if (link.Joined != joined && roomKnown) { joined = link.Joined; room.Match = Hosting ? 0 : room.Match; sfx.Click(2); if (playing == 0 && mode == Mode.Menu) OnlineLobby(); else if (Hosting) Regroup(); }
            if (!Hosting && joined > 0 && room.Match != playing) { if (room.Match == 0) Regroup(); else LaunchOnline(); return; }
            if (inLobby && menu.IsOpen && !menu.Editing) { menu.Under(Line()); string k = string.Join(",", room.Names) + string.Join(",", room.Kits) + string.Join("", room.Cast) + string.Join("", room.Worn[0]) + string.Join("", room.Worn[1]) + room.Mode + room.Venue + room.Speed + room.Length + room.Level; if (k != roomKey) { bool dress = roomKey.Length > 0; roomKey = k; menu.Refresh(); if (dress) standKey = ""; Stand(1, MyCast, OtherCast); FreshFaces(); if (venue.Now != room.Venue) venue.Set(room.Venue); } }
        }
        void Parcel(int kind, byte[] b, int start, int count)
        {
            if (kind == Link.Play) { if (duel != null) duel.Receive(b, start, count); return; } parcel.Read(b, start, count);
            if (kind == Link.Room && !Hosting) { var r = new Room(); r.Sync(parcel); if (parcel.Bad) return; room = r; Shared(r); roomKnown = true; } else if (kind == Link.Seat && Hosting) { var s = new Seat(); s.Sync(parcel); if (parcel.Bad) return; seat = s; Settle(); roomKnown = true; }
        }

        // ---------------------------------------------------------------- the match
        void StartOnline() { if (busy || link == null || link.At != Link.Stage.Open) return; Settle(); room.Match = ++matches; LaunchOnline(); }
        void LaunchOnline()
        {
            Go(() =>
            {
                if (link == null) return; FreshFaces(); playing = room.Match; inLobby = lost = false; menu.Close(); saved = null; lesson = -1; cupMatch = champion = cheering = false; bool far = !Hosting && room.Versus; venue.Set(room.Venue); venue.Turn(far);
                duel = new Duel(Hosting, room.Versus, (uint)Environment.TickCount * 2654435761u, room.Length == 0, room.Length == 2 ? 2 : 1, Skills[room.Level], Kindness[room.Level], Help[room.Level], room.Solo) { Id = (byte)playing, Rate = Profile.Speeds[room.Speed], Send = w => link?.Send(Link.Play, w) };
                var c = room.Cast; demo = false; sim = duel.Show; Team(sim.Players[0], Hosting ? (int[])c.Clone() : far ? new[] { c[2], c[3], c[0], c[1] } : new[] { c[1], c[0], c[2], c[3] }); for (int k = 0; k < 9; k++) { duel.Core.ContactOffset[k] = sim.ContactOffset[k]; duel.Core.ShoulderOffset[k] = sim.ShoulderOffset[k]; }
                ran = false; idle = 0; ClearStand(); fx.Stop(); venue.Focus(0); mode = Mode.Intro; introAge = 0; hud.ShowPlay(false); hud.Intro(true, Venue.Names[venue.Now], room.Versus ? $"{room.Names[MyCast]} against {OtherName}" : $"{room.Names[MyCast]} and {OtherName}"); sfx.Music(0); sfx.Sting(0); crowd.React(.5f); sfx.React(.6f);
            });
        }
        /// <summary>One frame of the match on both computers. It only moves while both can play.</summary>
        void DuelStep(float dt)
        {
            if (link == null) return; duel.Ready = mode == Mode.Play && !busy; duel.Paused = paused; duel.Silence = link.Silence; duel.Advance(dt); if (mode != Mode.Play || busy || paused) { idle = 0; return; }
            if (link.Silence > 7 && !lost) { lost = true; hud.Veil(true); menu.Open("Connection lost", $"The match goes on when {OtherName} is back", new List<Row> { new Row("Leave the match", LeaveOnline) }, null); } else if (lost && link.Silence < 1) { lost = false; hud.Veil(false); menu.Close(); }
            idle = duel.Running ? 0 : idle + dt; if (idle > .7f && !lost) hud.Say(link.Silence > .8f ? "Connection interrupted" : duel.OtherPaused ? OtherName + " paused the game" : "Waiting for " + OtherName, "", .3f);
        }
        /// <summary>Both back to the page with the settings.</summary>
        void Regroup() { if (Hosting) room.Match = 0; Go(() => { if (link == null) return; playing = 0; lost = false; Clean(); venue.Set(room.Venue); OnlineLobby(); }); }

        // ---------------------------------------------------------------- the end
        void Hangup() { if (link == null) return; link.Bye(); link.Dispose(); link = null; inLobby = false; Shared(null); }
        void LeaveOnline() { if (busy) return; Hangup(); Home(MainPage); }
        void Gone() { string who = roomKnown ? OtherName : "The other player"; Hangup(); lost = false; Home(() => { Stand(1, Profile.Player, Profile.Partner); Page(who + " left", "The online match is over", MainPage, 0, null, new Row("Play online again", OnlinePage, "", true), new Row("Main menu", MainPage)); }); }
        void OnApplicationQuit() => Hangup();
    }
}
