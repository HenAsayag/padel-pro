using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Padel
{
    /// <summary>The pages around the matches: home, places to play, prizes, bags, rackets, shop, tasks and the cup. All of it works without internet; only playing with a friend needs one.</summary>
    public partial class Game
    {
        Purse purse; Purse Club { get { if (purse != null) return purse; purse = Purse.Load(Profile.Club); if (Profile.Club.Length == 0) purse.Xp = Mathf.Min(900, Profile.Wins * 30 + (Profile.Matches - Profile.Wins) * 8); return purse; } }
        void Keep() { Profile.Club = Club.Save(); Profile.Save(); }
        /// <summary>Seconds since 1970 on the clock of the player, so that a new day starts at midnight here.</summary>
        static long Clock => (long)(DateTime.Now - new DateTime(1970, 1, 1)).TotalSeconds; static long Today => Clock / Purse.Day;
        // the match that is played for coins: its place, or -1; what the winner gets
        int placeOf = -1, pot; int Strength => placeOf >= 0 ? Purse.Places[placeOf].Strength : Profile.Level; int Rounds => placeOf >= 0 ? Purse.Places[placeOf].Games : 3;
        static string Money(long n) => Purse.Money(n); const TextAnchor Centre = TextAnchor.MiddleCenter, Right = TextAnchor.MiddleRight;

        // ---------------------------------------------------------------- the frame of every page
        float shown = -1; Text coinText;
        /// <summary>Opens a page whose buttons lie anywhere. dim: how dark the picture behind it gets.</summary>
        void Leaf(string title, Action back, int start, List<Row> rows, Action<RectTransform> draw = null, Action<float> live = null, float dim = .62f, bool bar = true)
        {
            shotAge = 0; coinText = null; if (bar && back != null) rows.Add(Row.Tile("Back", back, Skin.Dark, (w, h) => new Rect(0, 20, 76, 76), p => Pics.Show(p, Pics.Sign(Pics.Back), 18, 18, 40, 40)));
            menu.Open(title, "", rows, back, start, p =>
            {
                float W = menu.SheetWidth; if (dim > 0) Ui.Box(p, "Dim", new Vector2(0, 1), new Vector2(-600, 600), new Vector2(W + 1200, menu.High + 1200), new Color(.045f, .055f, .072f, dim), false);
                if (bar) { if (back != null) Pics.Write(p, title, 44, Color.white, 98, 20, W * .5f, 76, TextAnchor.MiddleLeft, true, true); Pics.Plate(p, W - 420, 28, 230, 60, new Color(.071f, .086f, .11f, .92f), .5f); Pics.Show(p, Pics.Coin, W - 410, 37, 42, 42); coinText = Pics.Write(p, Money(shown < 0 ? Club.Coins : (long)shown), 30, Color.white, W - 358, 28, 158, 60); Pics.Plate(p, W - 176, 28, 176, 60, new Color(.071f, .086f, .11f, .92f), .5f); Pics.Show(p, Pics.StarBall, W - 166, 37, 42, 42); Pics.Write(p, Money(Profile.Points), 30, Color.white, W - 114, 28, 104, 60); }
                draw?.Invoke(p);
            });
            if (shown < 0) shown = Club.Coins; menu.Live = dt => { Count(dt); live?.Invoke(dt); };
        }
        /// <summary>The number of coins runs to its new value.</summary>
        void Count(float dt) { float to = Club.Coins; if (shown == to) return; shown = Mathf.MoveTowards(Mathf.Lerp(shown, to, 1 - Mathf.Exp(-5 * dt)), to, dt * 40); Pics.Put(coinText, Money(Mathf.RoundToInt(shown)), 30); }
        /// <summary>A window in the middle of a darkened page.</summary>
        void Window(string title, Action back, float w, float h, List<Row> rows, Action<RectTransform> draw, Action<float> live = null, int start = 0)
        {
            Vector2 At(float W, float H) => new Vector2((W - w) * .5f, (H - h) * .5f); foreach (var r in rows) { var at = r.At; r.At = (W, H) => { var q = at(w, h); q.position += At(W, H); return q; }; }
            if (back != null) rows.Add(Row.Tile("Close", back, Skin.Red, (W, H) => new Rect(At(W, H) + new Vector2(w - 44, -26), Vector2.one * 70), p => Pics.Show(p, Pics.Sign(Pics.Cross), 18, 18, 34, 34)));
            Leaf(title, back, start, rows, p => { var a = At(menu.SheetWidth, menu.High); var c = Pics.Plate(p, a.x, a.y, w, h, Menu.Hex(0x1c222b), .6f); Pics.Frame(c.transform, w, h, new Color(1, 1, 1, .2f), .6f); draw(c.rectTransform); }, live, .74f, false);
        }

        // ---------------------------------------------------------------- home
        readonly RenderTexture[] tilePics = new RenderTexture[2]; string tileKey = "";
        void MainPage()
        {
            placeOf = -1; Stand(5, Profile.Player); FreshFaces(); var c = Club; long now = Clock; var stamps = new Text[Purse.BagPlaces]; int was = home; for (int k = 0; k < 2; k++) if (!tilePics[k]) { tilePics[k] = new RenderTexture(640, 560, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; tilePics[k].Create(); var old = RenderTexture.active; RenderTexture.active = tilePics[k]; GL.Clear(true, true, Pics.Night); RenderTexture.active = old; }
            float Left(float W) => W * .435f; const float top = 128, foot = 118; float Room(float H) => H - top - 24 - foot - 34; float Big(float H) => Room(H) * .68f;
            Rect Wide(float W, float H, int k) { float x = Left(W), w = (W - x - 18) / 2; return new Rect(x + k * (w + 18), top, w, Big(H)); } Rect Small(float W, float H, int k) { float x = Left(W), w = (W - x - 36) / 3; return new Rect(x + k * (w + 18), top + Big(H) + 24, w, Room(H) - Big(H) - 24); }
            Row Tile(string n, string note, Skin s, int k, Action go) => Row.Tile(n, go, s, (W, H) => Wide(W, H, k), p => { var z = p.sizeDelta; var m = Pics.Photo(p, tilePics[k], 0, 0, z.x, z.y, null, .75f); var col = Menu.Of(s); Pics.Shade(m, z.y * .36f, z.x, z.y * .42f, col); Pics.Plate(m, 0, z.y * .77f, z.x, z.y * .3f, col, 30); Pics.Write(p, n, 48, Color.white, 26, z.y - 112, z.x - 50, 56, TextAnchor.MiddleLeft, true, true); Pics.Write(p, note, 25, Color.white, 26, z.y - 56, z.x - 50, 36, TextAnchor.MiddleLeft, false); Pics.Frame(p, z.x, z.y, new Color(1, 1, 1, .28f)); });
            Row Less(string n, string note, int sign, Color ink, int k, Action go) => Row.Tile(n, go, Skin.Dark, (W, H) => Small(W, H, k), p => { var z = p.sizeDelta; float s = Mathf.Min(62, z.y * .5f); Pics.Show(p, Pics.Sign(sign), 18, (z.y - s) / 2, s, s, ink); Pics.Write(p, n, 31, Color.white, 34 + s, z.y / 2 - 38, z.x - s - 46, 42); Pics.Write(p, note, 23, Pics.Pale, 34 + s, z.y / 2 + 4, z.x - s - 46, 32, TextAnchor.MiddleLeft, false); Pics.Frame(p, z.x, z.y, new Color(1, 1, 1, .12f)); });
            Row Square(string n, int sign, int wait, Func<float, float, Rect> at, Action go) => Row.Tile(n, go, Skin.Dark, at, p => { var z = p.sizeDelta; Pics.Show(p, Pics.Sign(sign), (z.x - 50) / 2, 14, 50, 50); Pics.Write(p, n, 24, Color.white, 4, z.y - 46, z.x - 8, 36, Centre); Pics.Badge(p, z.x, wait); });
            Func<float, float, Rect> Side(int k) => (W, H) => new Rect(0, top + k * 132, 142, 114); Func<float, float, Rect> Nav(int k) => (W, H) => new Rect(W - (4 - k) * 156 + 14, H - 28 - foot, 142, foot);
            Row Go(Row r, int k) { var go = r.Go; r.Go = () => { home = k; go(); }; return r; } int up = 0; for (int i = 0; i < Purse.Rackets.Length; i++) if (c.Upgradable(i) && c.Coins >= c.UpgradePrice(i)) up++; int tasks = c.Waiting(now);
            var rows = new List<Row>
            {
                Tile("1 on 1", "One rival, the winner takes the coins", Skin.Red, 0, () => PlacesPage(true)), Tile("2 on 2", "You and a partner", Skin.Blue, 1, () => PlacesPage(false)),
                Less("Tournament", "Win 3 matches", Pics.Cup, Pics.Gold, 0, CupPage), Less("Friends", "Send a code", Pics.Two, Pics.Sky, 1, OnlinePage), Less("Practice", "Free coins", Pics.Aim, Pics.Ball, 2, PracticePage),
                Square("Daily spin", Pics.Wheel, c.CanSpin(Today) ? 1 : 0, Side(0), SpinPage), Square("Tasks", Pics.List, tasks, Side(1), TasksPage),
            };
            for (int i = 0; i < Purse.BagPlaces; i++)
            {
                int k = i; rows.Add(Row.Tile("Bag " + (k + 1), () => BagPage(k), Skin.Dark, (W, H) => { float w = Mathf.Min(142, (Left(W) - 60) / 4); return new Rect(k * (w + 12), H - 28 - 150, w, 150); }, p =>
                {
                    var z = p.sizeDelta; if (c.Bag(k) < 0) { Pics.Write(p, "Win a\nmatch", 23, Pics.Dim, 8, 0, z.x - 16, z.y, Centre, false); Pics.Frame(p, z.x, z.y, new Color(1, 1, 1, .14f)); return; }
                    bool ready = c.Left(k, Clock) == 0; Pics.Show(p, Pics.BagOf(c.Bag(k)), 4, 4, z.x - 8, z.y - 44); if (ready) Pics.Frame(p, z.x, z.y, Pics.Gold); stamps[k] = Pics.Write(p, "", 24, ready ? Pics.Gold : Color.white, 4, z.y - 42, z.x - 8, 34, Centre);
                }));
            }
            rows.Add(Square("Shop", Pics.Shop, c.FreeLeft(now) == 0 ? 1 : 0, Nav(0), ShopPage)); rows.Add(Square("Rackets", Pics.Racket, up, Nav(1), () => RacketsPage(c.Racket, 0))); rows.Add(Square("Skills", Pics.Star, Affordable ? 1 : 0, Nav(2), SkillsPage)); rows.Add(Square("Ranking", Pics.Rank, 0, Nav(3), RankPage));
            rows.Add(Row.Tile("Profile", ProfilePage, Skin.Dark, (W, H) => new Rect(0, 18, 356, 84), p => { Pics.Round(p, faces[Profile.Player], 4, 4, 76, Color.white); Pics.Write(p, Profile.Name(Profile.Player), 27, Color.white, 94, 6, 180, 38); Pics.Bar(p, 94, 50, 180, 18, c.Progress, Pics.Ball); Pics.Write(p, c.Level.ToString(), 36, Color.white, 284, 6, 62, 70, Centre); }));
            rows.Add(Row.Tile("Coins", ShopPage, Skin.Dark, (W, H) => new Rect(W - 520, 22, 262, 76), p => { Pics.Show(p, Pics.Coin, 12, 15, 46, 46); coinText = Pics.Write(p, Money((long)Mathf.Max(0, shown)), 31, Color.white, 68, 0, 128, 76); Pics.Show(p, TouchPad.Disc, 206, 15, 46, 46, Pics.Green); Pics.Show(p, Pics.Sign(Pics.Plus), 217, 26, 24, 24); }));
            rows.Add(Row.Tile("Stars", SkillsPage, Skin.Dark, (W, H) => new Rect(W - 244, 22, 154, 76), p => { Pics.Show(p, Pics.StarBall, 12, 15, 46, 46); Pics.Write(p, Money(Profile.Points), 31, Color.white, 66, 0, 82, 76); })); rows.Add(Row.Tile("Settings", () => { Stand(0, Profile.Player); SettingsPage(MainPage); }, Skin.Dark, (W, H) => new Rect(W - 76, 22, 76, 76), p => Pics.Show(p, Pics.Sign(Pics.Gear), 15, 15, 46, 46)));
            if (shown < 0) shown = c.Coins; for (int i = 0; i < rows.Count; i++) Go(rows[i], i);
            string Stamp(int k) { long l = c.Left(k, Clock); return l == 0 ? "Open" : Purse.Time(l); } bool[] open = new bool[Purse.BagPlaces]; for (int i = 0; i < open.Length; i++) open[i] = c.Left(i, now) == 0; float look = 0;
            Leaf("PADEL PRO", CanQuit ? QuitPage : (Action)null, was, rows, p => { float H = menu.High, W = menu.SheetWidth; Pics.Shade(p, H - 260, W + 400, 260, new Color(.03f, .035f, .05f, .8f)); var last = p.GetChild(p.childCount - 1); ((RectTransform)last).anchoredPosition += new Vector2(-200, 0); }, dt =>
            {
                if ((look -= dt) > 0) return; look = .5f; for (int k = 0; k < stamps.Length; k++) if (stamps[k]) { Pics.Put(stamps[k], Stamp(k), 24); if (!open[k] && c.Left(k, Clock) == 0) { MainPage(); return; } } string key = TileKey(); if (key != tileKey && !taking && !busy) StartCoroutine(TilePictures());
            }, 0, false);
        }
        void QuitPage() => Window("Quit", MainPage, 640, 270, new List<Row> { Row.Tile("Quit", Application.Quit, Skin.Red, (w, h) => new Rect(330, h - 114, 280, 80)), Row.Tile("Stay", MainPage, Skin.Dark, (w, h) => new Rect(30, h - 114, 280, 80)) }, p => Pics.Write(p, "Leave the game?", 44, Color.white, 30, 40, 580, 60, Centre), null, 1);
        string TileKey() => FaceKey(Profile.Mine) + Profile.Player + Profile.Mate + Profile.Kit(Profile.Player) + Club.Racket;
        /// <summary>The pictures on the two large buttons: the own player on the court, alone and with the partner.</summary>
        System.Collections.IEnumerator TilePictures()
        {
            tileKey = TileKey(); var c = new GameObject("Tile camera").AddComponent<Camera>(); c.CopyFrom(cam); c.enabled = false; UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(c).renderPostProcessing = true; c.nearClipPlane = .3f; var l = Lineup(false);
            for (int k = 0; k < 2; k++)
            {
                var team = new List<CharacterView>(); foreach (int side in k == 0 ? new[] { 0 } : new[] { 0, 1 })
                {
                    var v = Instantiate(characterPrefabs[Profile.Model(l[side])], new Vector3(k == 0 ? 2.1f : side == 0 ? 1.35f : 2.75f, 0, -4.6f + side * .5f), Quaternion.Euler(0, side == 0 ? 205 : 190, 0)).GetComponent<CharacterView>(); v.Dress(l[side], Profile.Kit(l[side]), venue); team.Add(v);
                }
                for (int i = 0; i < 20; i++) foreach (var v in team) v.Pose(.05f, true, v.transform.position + new Vector3(0, v.HeadRest, -3)); c.fieldOfView = 27; c.transform.position = new Vector3(k == 0 ? 2.65f : 2.35f, 1.62f, k == 0 ? -8.0f : -8.7f); c.transform.LookAt(new Vector3(k == 0 ? 2.05f : 2.05f, 1.28f, -4.5f)); yield return null;
                bool on = fill.enabled; var was = (fill.transform.position, fill.intensity, fill.range); fill.enabled = true; fill.transform.position = new Vector3(1, 2.4f, -7.4f); fill.intensity = venue.Now == Venue.Beach ? 1.5f : 5; fill.range = 8; c.targetTexture = tilePics[k]; var others = new List<Renderer>(); foreach (var v in views) if (v) others.AddRange(v.GetComponentsInChildren<Renderer>()); foreach (var v in stand) if (v) others.AddRange(v.GetComponentsInChildren<Renderer>()); others.RemoveAll(q => !q.enabled || q.forceRenderingOff); foreach (var q in others) q.forceRenderingOff = true; for (int i = 0; i < 2; i++) c.Render(); foreach (var q in others) if (q) q.forceRenderingOff = false; c.targetTexture = null; fill.enabled = on; (fill.transform.position, fill.intensity, fill.range) = was; foreach (var v in team) Destroy(v.gameObject); yield return null;
            }
            Destroy(c.gameObject);
        }

        // ---------------------------------------------------------------- where to play
        int pick = -1; float slide; bool aloneNow;
        void PlacesPage(bool alone) { if (Profile.Solo != alone) { Profile.Solo = alone; Profile.Save(); } aloneNow = alone; pick = Club.Best; slide = 0; Empty(); Places(0); }
        static readonly string[] Strong = { "Easy opponents", "Good opponents", "Strong opponents" };
        int Middle(int k) => Mathf.Clamp(k, 1, Purse.Places.Length - 2);
        void Places(int start)
        {
            var c = Club; var o = Purse.Places[pick]; var rows = new List<Row>(); void To(int k) { k = Mathf.Clamp(k, 0, Purse.Places.Length - 1); if (k == pick) return; int from = Middle(pick); pick = k; slide = Middle(k) - from; Places(0); }
            float Cw(float W) => Mathf.Min(330, (W - 72) / 4.2f); float Ch(float H) => Mathf.Min(480, H - 128 - 190); bool can = c.Can(pick), open = c.Open(pick); int fee = c.Fee(pick); float Low(float H) => 128 + Ch(H) + (H - 128 - Ch(H) - 108) * .5f;
            string say = !o.Built ? "Coming later" : !open ? "Opens at level " + o.Level : !can ? "Earn more coins" : fee == 0 ? "Play for free" : "";
            rows.Add(new Row("Play", () => { if (can) PlayPlace(pick); else if (open) PracticePage(() => Places(0)); else sfx.Click(3); }) { Part = Part.Free, Step = d => To(pick + d), Skin = can ? Skin.Red : Skin.Grey, At = (W, H) => new Rect((W - 400) * .5f, Low(H), 400, 104), Paint = p => { if (say.Length > 0) Pics.Write(p, say, 38, can ? Color.white : Pics.Pale, 14, 0, 372, 104, Centre); else Pics.Coins(p, Money(fee), 46, Color.white, 14, 0, 372, 104, null, "Play"); } });
            for (int i = 0; i < Purse.Places.Length; i++)
            {
                int k = i, off = i - Middle(pick); if (Mathf.Abs(off) > 2) continue; bool main = k == pick; var q = Purse.Places[k]; bool mine = c.Open(k);
                rows.Add(Row.Tile(q.Name, () => { if (k == pick) { if (can) PlayPlace(pick); } else To(k); }, Skin.Card, (W, H) => { float w = Cw(W), h = Ch(H), s = main ? 1 : .88f; return new Rect(W * .5f + off * (w * .94f + 22) - w * s * .5f, 122 + h * (1 - s) * .5f, w * s, h * s); }, p =>
                {
                    var z = p.sizeDelta; float ph = z.y * .55f; var m = q.Built ? Pics.Photo(p, views3[q.Court], 0, 0, z.x, z.y, mine ? Color.white : new Color(.62f, .62f, .66f), 1) : Pics.Photo(p, Pics.PlaceOf(k - 3), 0, 0, z.x, ph + 30, new Color(.72f, .72f, .76f));
                    if (q.Built) { var r = m.GetComponentInChildren<RawImage>(); var t = r.texture; r.rectTransform.sizeDelta = new Vector2(z.x, ph + 30); float want = z.x / (ph + 30), has = t.width / (float)t.height; r.uvRect = want > has ? new Rect(0, (1 - has / want) * .5f, 1, has / want) : new Rect((1 - want / has) * .5f, 0, want / has, 1); }
                    Pics.Shade(m, ph - 70, z.x, 74, Menu.Hex(0x1c222b)); Pics.Plate(m, 0, ph + 2, z.x, z.y, Menu.Hex(0x1c222b), 30); Pics.Write(p, q.Name, 33, Color.white, 20, ph - 18, z.x - 40, 42, TextAnchor.MiddleLeft, true, true); Pics.Write(p, q.Note, 23, Pics.Pale, 20, ph + 24, z.x - 40, 32, TextAnchor.MiddleLeft, false);
                    float y = ph + 70, bh = z.y - y - 16; Pics.Plate(p, 14, y, z.x - 28, bh, new Color(0, 0, 0, .42f)); Pics.Write(p, "Entry", 21, Pics.Dim, 28, y + bh * .5f - 36, z.x * .36f, 30, TextAnchor.MiddleLeft, false); Pics.Write(p, c.Fee(k) == 0 ? "Free" : Money(q.Fee), 27, Color.white, 28, y + bh * .5f - 4, z.x * .3f, 36); Pics.Write(p, "Winner gets", 21, Pics.Dim, z.x * .42f, y + bh * .5f - 36, z.x * .5f, 30, TextAnchor.MiddleLeft, false); Pics.Show(p, Pics.Coin, z.x * .42f, y + bh * .5f - 1, 30, 30); Pics.Write(p, Money(c.Pot(k)), 27, Pics.Gold, z.x * .42f + 36, y + bh * .5f - 4, z.x * .52f - 56, 36);
                    if (!mine) { string s = q.Built ? "Level " + q.Level : "Later"; var b = Pics.Plate(p, z.x - 146, 14, 132, 44, new Color(.05f, .06f, .08f, .92f)); Pics.Show(b.transform, Pics.Sign(q.Built ? Pics.Lock : Pics.Clock), 12, 10, 24, 24); Pics.Write(b.transform, s, 23, Color.white, 42, 0, 84, 44); } Pics.Frame(p, z.x, z.y, main ? new Color(1, 1, 1, .85f) : new Color(1, 1, 1, .16f));
                }));
            }
            rows.Add(Row.Tile(aloneNow ? "Opponent" : "Partner", () => { Profile.Mate = Profile.Mate % 4 + 1; Profile.Save(); Places(menu.Index); }, Skin.Dark, (W, H) => new Rect(0, Low(H), Mathf.Min(300, (W - 400) * .5f - 24), 104), p => { Pics.Round(p, faces[Profile.Partner], 12, 12, 80, Color.white); float w = p.sizeDelta.x; Pics.Write(p, aloneNow ? "Opponent" : "Partner", 22, Pics.Dim, 104, 14, w - 150, 32, TextAnchor.MiddleLeft, false); Pics.Write(p, Profile.Name(Profile.Partner), 28, Color.white, 104, 46, w - 150, 42); Pics.Show(p, Pics.Sign(Pics.Next), w - 42, 38, 28, 28, Pics.Dim); }));
            rows.Add(Row.Tile("Mode", () => { aloneNow = !aloneNow; Profile.Solo = aloneNow; Profile.Save(); Places(menu.Index); }, Skin.Dark, (W, H) => { float w = Mathf.Min(300, (W - 400) * .5f - 24); return new Rect(W - w, Low(H) + 8, w, 84); }, p => { float w = p.sizeDelta.x, h = (w - 16) / 2; Pics.Plate(p, aloneNow ? 8 : 8 + h, 8, h, 68, Color.white); Pics.Write(p, "1 on 1", 29, aloneNow ? Pics.Deep : Pics.Pale, 8, 8, h, 68, Centre); Pics.Write(p, "2 on 2", 29, aloneNow ? Pics.Pale : Pics.Deep, 8 + h, 8, h, 68, Centre); }));
            int cards = rows.Count - 3; Leaf("Choose a place", MainPage, start, rows, p => { float W = menu.SheetWidth, H = menu.High; if (o.Built) Pics.Write(p, $"{Strong[o.Strength]}, first to {o.Games} games", 25, Pics.Pale, W * .5f - 300, Low(H) - 42, 600, 34, Centre, false, true); }, dt => { if (slide == 0) return; slide = Mathf.MoveTowards(slide * Mathf.Exp(-9 * dt), 0, dt * .6f); for (int k = 1; k <= cards; k++) menu.Nudge(k, slide * (Cw(menu.SheetWidth) + 22)); });
        }
        void PlayPlace(int k) { if (busy || !Club.Can(k)) return; pot = Club.Pot(k); Club.Pay(Club.Fee(k)); Keep(); placeOf = k; Launch(false); }

        // ---------------------------------------------------------------- the end of a match
        Prize prize;
        void PrizePage(bool won, string under, Prize z, int stars, List<(string name, Action go, string help)> ways, List<(string, string)> facts, Action back, string head)
        {
            const float w = 640; float from = z == null ? 0 : z.From, age = 0; RectTransform bar = null; Text level = null, coins = null; int gain = z == null ? 0 : z.Coins; var rows = new List<Row>(); float X(float W) => W - w; float Y(float H) => H - 30 - 98;
            for (int i = 0; i < ways.Count; i++) { int k = i, n = ways.Count; var way = ways[k]; rows.Add(Row.Tile(way.name, way.go, k == 0 ? Skin.Red : Skin.Dark, (W, H) => { float first = n == 1 ? w : w * (n == 2 ? .60f : .46f), rest = n == 1 ? 0 : (w - first - 16 * (n - 1)) / (n - 1); return new Rect(X(W) + (k == 0 ? 0 : first + 16 + (k - 1) * (rest + 16)), Y(H), k == 0 ? first : rest, 92); }, way.help.Length == 0 ? null : p => Pics.Coins(p, way.help, 36, Color.white, 14, 0, p.sizeDelta.x - 28, 92, null, way.name), k == 0 ? 38 : 30)); }
            if (shown > Club.Coins - gain && gain > 0) shown = Club.Coins - gain;
            Leaf(head, back, 0, rows, p =>
            {
                float W = menu.SheetWidth, H = menu.High, x = X(W), y = 26; var veil = Ui.Box(p, "Veil", new Vector2(0, 1), new Vector2(x - 330, 600), new Vector2(w + 900, H + 1200), new Color(.045f, .055f, .072f, .94f), false); var soft = Ui.Box(veil.transform, "Soft", new Vector2(0, 1), Vector2.zero, new Vector2(330, H + 1200), veil.color, false); soft.sprite = Ui.Fade; soft.rectTransform.localScale = new Vector3(-1, 1, 1); soft.rectTransform.pivot = new Vector2(1, 1); veil.rectTransform.anchoredPosition = new Vector2(x - 40, 600); soft.rectTransform.anchoredPosition = new Vector2(-330, 0);
                Pics.Write(p, head, 74, won ? Color.white : Pics.Pale, x, y, w, 88, Centre, true, true); y += 88; Pics.Write(p, under, 25, Pics.Pale, x, y, w, 36, Centre, false); y += 50;
                if (gain > 0) { var c = Pics.Plate(p, x + w * .5f - 170, y, 340, 92, new Color(0, 0, 0, .4f), .33f); Pics.Frame(c.transform, 340, 92, Pics.Gold, .33f); coins = Pics.Coins(c.transform, Money(gain), 54, Pics.Gold, 10, 0, 320, 92); y += 112; }
                if (z != null && z.Xp > 0)
                {
                    bool up = z.Bonus > 0, bag = z.Bag >= 0 || z.Full; float h = 74 + (up ? 44 : 0) + (z.Opened >= 0 ? 40 : 0) + (bag ? 100 : 0); var c = Pics.Plate(p, x, y, w, h, Menu.Hex(0x1c222b)); Pics.Frame(c.transform, w, h, new Color(1, 1, 1, .14f), .95f); level = Pics.Write(c.transform, "", 36, Color.white, 22, 0, 70, 74); bar = Pics.Bar(c.transform, 96, 28, w - 420, 20, 0, Pics.Ball); Pics.Write(c.transform, $"+{z.Xp} level", 25, Color.white, w - 310, 0, 140, 74); Pics.Show(c.transform, Pics.StarBall, w - 160, 20, 34, 34); Pics.Write(c.transform, "+" + stars, 27, Color.white, w - 118, 0, 100, 74); float q = 72;
                    if (up) { Pics.Coins(c.transform, "+" + Money(z.Bonus), 27, Pics.Gold, 20, q, w - 40, 38, null, "Level up!"); q += 44; } if (z.Opened >= 0) { Pics.Write(c.transform, Purse.Places[z.Opened].Name + " is open now", 26, Pics.Ball, 20, q, w - 40, 34, Centre); q += 40; }
                    if (z.Bag >= 0) { Pics.Show(c.transform, Pics.BagOf(z.Bag), 24, q - 2, 120, 96); Pics.Write(c.transform, Purse.Bags[z.Bag].Name + " won", 29, Color.white, 164, q + 8, w - 180, 40); Pics.Write(c.transform, "It waits on the first page", 23, Pics.Pale, 164, q + 46, w - 180, 32, TextAnchor.MiddleLeft, false); } else if (z.Full) Pics.Write(c.transform, "No room for another bag. Open one first", 25, Pics.Pale, 20, q, w - 40, 84, Centre, false); y += h + 18;
                }
                float room = Y(H) - y - 16, line = Mathf.Min(38, (room - 20) / facts.Count); if (line >= 24) { var f = Pics.Plate(p, x, y, w, facts.Count * line + 20, new Color(0, 0, 0, .34f)); for (int i = 0; i < facts.Count; i++) { Pics.Write(f.transform, facts[i].Item1, 23, Pics.Pale, 22, 10 + i * line, w * .6f, line, TextAnchor.MiddleLeft, false); Pics.Write(f.transform, facts[i].Item2, 23, Color.white, w * .5f, 10 + i * line, w * .5f - 22, line, Right); } }
            }, dt =>
            {
                age += dt; if (z != null && bar) { float at = Mathf.Lerp(z.From, z.To, Mathf.SmoothStep(0, 1, (age - .5f) / 1.1f)); Pics.Fill(bar, w - 420, at % Purse.LevelXp / Purse.LevelXp); Ui.Put(level, ((int)at / Purse.LevelXp + 1).ToString()); } if (coins) Ui.Put(coins, Money((long)(gain * Mathf.SmoothStep(0, 1, age / .8f))));
            }, 0, false);
        }

        // ---------------------------------------------------------------- bags
        void BagPage(int k)
        {
            var c = Club; int kind = c.Bag(k); if (kind < 0) { PlacesPage(Profile.Solo); return; } if (c.Left(k, Clock) == 0) { OpenBag(c.Unpack(k, Clock), MainPage); return; } var b = Purse.Bags[kind]; Text time = null, price = null; int asked = c.Hurry(k, Clock);
            Window(b.Name, MainPage, 760, 430, new List<Row> { Row.Tile("Open now", () => { var f = c.Unpack(k, Clock); if (f == null) { ShopPage(); return; } OpenBag(f, MainPage); }, c.Coins >= asked ? Skin.Gold : Skin.Grey, (w, h) => new Rect(370, h - 122, 350, 88), p => price = Pics.Coins(p, Money(asked), 34, c.Coins >= asked ? Pics.Brown : Pics.Pale, 10, 0, 330, 88, null, "Open now")) }, p =>
            {
                Pics.Show(p, Pics.BagOf(kind), 24, 50, 330, 320); Pics.Write(p, b.Name, 48, Color.white, 370, 34, 350, 60); Pics.Write(p, $"{b.Coins} coins and {b.Parts} racket parts" + (kind == 2 ? ", and a new racket" : ""), 25, Pics.Pale, 370, 96, 350, 70, TextAnchor.UpperLeft, false, false, true); Pics.Show(p, Pics.Sign(Pics.Clock), 370, 208, 44, 44, Pics.Ball); time = Pics.Write(p, "", 44, Color.white, 426, 200, 290, 60);
            }, dt => { long l = c.Left(k, Clock); if (l == 0) { BagPage(k); return; } Pics.Put(time, Purse.Time(l), 44); int now = c.Hurry(k, Clock); if (now != asked) { asked = now; Ui.Put(price, Money(now)); } });
        }
        /// <summary>The bag shakes, opens, and shows what was in it.</summary>
        void OpenBag(Find f, Action next)
        {
            Empty(); if (f == null) { next(); return; } Keep(); if (shown > Club.Coins - f.Coins) shown = Club.Coins - f.Coins; float age = 0; bool burst = false; Image bag = null, glow = null; CanvasGroup all = null; var cards = new List<RectTransform>();
            Leaf(Purse.Bags[f.Kind].Name, next, 0, new List<Row> { Row.Tile("Take it", () => { if (age < 1) { age = 1; return; } next(); }, Skin.Red, (W, H) => new Rect((W - 340) * .5f, H - 140, 340, 96), null, 40) }, p =>
            {
                cards.Clear(); float W = menu.SheetWidth, H = menu.High; glow = Pics.Mid(p, TouchPad.Disc, W * .5f - 230, H * .5f - 290, 460, 460, new Color(1, .84f, .35f, 0)); bag = Pics.Mid(p, Pics.BagOf(f.Kind), W * .5f - 260, H * .5f - 310, 520, 460); all = Ui.Node(p, "Prizes", new Vector2(0, 1), Vector2.zero, new Vector2(W, H)).gameObject.AddComponent<CanvasGroup>(); var list = new List<(Sprite, string, string)> { (Pics.Pile, "+" + Money(f.Coins), "coins") }; if (f.New >= 0) list.Add((Pics.RacketOf(f.New), Purse.Rackets[f.New].Name, "New racket")); if (f.Racket >= 0) list.Add((Pics.RacketOf(f.Racket), "+" + f.Parts + " parts", Purse.Rackets[f.Racket].Name));
                float cw = 280, gap = 24, x = (W - list.Count * cw - (list.Count - 1) * gap) * .5f; foreach (var (pic, a, b) in list) { var c = Pics.Plate(all.transform, x, H - 150 - 330, cw, 300, Menu.Hex(0x1c222b), .72f); Pics.Frame(c.transform, cw, 300, Pics.Gold); Pics.Show(c.transform, pic, 40, 16, 200, 178); Pics.Write(c.transform, a, 34, Color.white, 12, 200, cw - 24, 46, Centre); Pics.Write(c.transform, b, 23, Pics.Pale, 12, 246, cw - 24, 34, Centre, false); cards.Add(c.rectTransform); x += cw + gap; }
            }, dt =>
            {
                age += dt; float shake = Mathf.Clamp01(age / .9f), H = menu.High; if (!burst && age >= .95f) { burst = true; sfx.Sting(1); } float o = Mathf.Clamp01((age - .95f) * 3.4f), e = 1 - Mathf.Pow(1 - o, 3); bag.rectTransform.localRotation = Quaternion.Euler(0, 0, age < .95f ? Mathf.Sin(age * 46) * 7 * shake : 0); bag.rectTransform.localScale = Vector3.one * (age < .95f ? 1 + .06f * shake : Mathf.Lerp(1.18f, .62f, e)); bag.rectTransform.anchoredPosition = new Vector2(menu.SheetWidth * .5f, -(H * .5f - 80) + e * (H * .5f - 80 - 210)); glow.color = new Color(1, .84f, .35f, age < .95f ? .10f * shake : .22f * (1 - o)); glow.rectTransform.localScale = Vector3.one * (1 + e * 2.2f); all.alpha = e; for (int i = 0; i < cards.Count; i++) cards[i].localScale = Vector3.one * Mathf.Clamp01(e * 1.25f - i * .12f);
            });
        }

        // ---------------------------------------------------------------- the wheel of the day
        void SpinPage()
        {
            var c = Club; bool may = c.CanSpin(Today); int won = -1; float age = -1, end = 0; RectTransform wheel = null; Text head = null, note = null;
            Window("Daily spin", MainPage, 940, 560, new List<Row> { Row.Tile("Spin", () => { if (won >= 0) { if (age > 4) MainPage(); else age = Mathf.Max(age, 3.7f); return; } if (!may) { MainPage(); return; } won = c.Spin(Today); Keep(); end = 45 * won - 360 * 6; age = 0; sfx.Click(2); }, may ? Skin.Gold : Skin.Dark, (w, h) => new Rect(560, h - 170, 330, 104), null, 42) }, p =>
            {
                var d = Pics.Mid(p, Pics.Disc, 30, 40, 480, 480); wheel = d.rectTransform; for (int i = 0; i < Purse.Wheel.Length; i++) { var t = Ui.Label(wheel, Money(Purse.Wheel[i]), 32, i == 6 ? Pics.Brown : Color.white, Centre, Vector2.one * .5f, Quaternion.Euler(0, 0, -45 * i) * new Vector3(0, 172), new Vector2(120, 40), true); t.rectTransform.localRotation = Quaternion.Euler(0, 0, -45 * i); } Pics.Show(p, Pics.Pointer, 235, 8, 70, 70);
                head = Pics.Write(p, "Daily spin", 54, Color.white, 560, 90, 350, 66); note = Pics.Write(p, may ? "One free turn every day, up to 1,000 coins" : "You had your turn today. Come back tomorrow", 27, Pics.Pale, 560, 162, 340, 120, TextAnchor.UpperLeft, false, false, true); if (!may) wheel.localRotation = Quaternion.Euler(0, 0, 22);
            }, dt =>
            {
                if (age < 0) return; float was = age; age += dt; float u = Mathf.Clamp01(age / 4), a = end * (1 - Mathf.Pow(1 - u, 3.4f)); int before = Mathf.FloorToInt(-wheel.localEulerAngles.z / 45); wheel.localRotation = Quaternion.Euler(0, 0, a); if (was < 4 && Mathf.FloorToInt(-wheel.localEulerAngles.z / 45) != before && dt < .1f) sfx.Click(0);
                if (was < 4 && age >= 4) { Pics.Put(head, "+" + Money(Purse.Wheel[won]), 54); head.color = Pics.Gold; Ui.Put(note, "The coins are yours"); menu.Rename(0, "Take"); sfx.Sting(1); }
            });
            if (!may) menu.Rename(0, "OK");
        }

        // ---------------------------------------------------------------- tasks of the day
        void TasksPage()
        {
            var c = Club; long now = Clock; var rows = new List<Row>(); int start = 0; for (int i = 0; i < 3; i++)
            {
                int k = i; bool can = c.Claimable(k, now), got = c.Claimed(k, now); if (can) start = i; var t = Purse.Tasks[c.Task(k, now)]; rows.Add(Row.Tile("Take " + t.text, () => { if (c.Claim(k, Clock)) { Keep(); sfx.Click(2); sfx.Sting(0); TasksPage(); } else if (!got) { if (t.deed == Purse.Deed.Target || t.deed == Purse.Deed.Special) PracticePage(); else PlacesPage(Profile.Solo); } }, can ? Skin.Gold : got ? Skin.Grey : Skin.Green, (w, h) => new Rect(w - 264, 146 + k * 126, 226, 82), p => { if (got) Pics.Show(p, Pics.Sign(Pics.Ok), 92, 20, 42, 42, Pics.Pale); else if (can) Pics.Write(p, "Take", 34, Pics.Brown, 0, 0, 226, 82, Centre); else Pics.Write(p, "Go", 34, Color.white, 0, 0, 226, 82, Centre); }));
            }
            Window("Tasks", MainPage, 1000, 560, rows, p =>
            {
                Pics.Write(p, "Tasks for today", 46, Color.white, 38, 26, 700, 60); Pics.Write(p, "Three new ones every day", 25, Pics.Pale, 38, 84, 700, 34, TextAnchor.MiddleLeft, false);
                for (int i = 0; i < 3; i++) { var t = Purse.Tasks[c.Task(i, now)]; float y = 134 + i * 126; Pics.Plate(p, 24, y, 952, 112, new Color(0, 0, 0, .34f)); Pics.Write(p, t.text, 31, Color.white, 46, y + 12, 420, 44); int d = c.Done(i, now); Pics.Bar(p, 46, y + 68, 330, 18, d / (float)t.count, Pics.Ball); Pics.Write(p, $"{d} of {t.count}", 23, Pics.Pale, 392, y + 60, 120, 34, TextAnchor.MiddleLeft, false); Pics.Show(p, Pics.Coin, 530, y + 34, 44, 44); Pics.Write(p, "+" + t.coins, 33, Pics.Gold, 584, y + 30, 130, 52); }
            }, null, start);
        }

        // ---------------------------------------------------------------- rackets
        static readonly string[] Marks = { "Power", "Control", "Handling", "Sweet spot" };
        void RacketsPage(int seen, int start)
        {
            Empty(); var c = Club; var r = Purse.Rackets[seen]; const float side = 400; bool has = c.Has(seen), use = c.Racket == seen, open = c.Level >= r.Level; var rows = new List<Row>(); Rect Low(float H, float x, float w) => new Rect(x, H - 34 - 96, w, 78);
            void After(int n) { Keep(); sfx.Sting(0); tileKey = tileKey + "."; RacketsPage(seen, n); }
            if (!has) rows.Add(Row.Tile("Buy", () => { if (!open) return; if (c.BuyRacket(seen)) After(0); else ShopPage(); }, open && c.Coins >= r.Price ? Skin.Green : Skin.Grey, (W, H) => Low(H, 18, side - 36), p => { if (open) Pics.Coins(p, Money(r.Price), 34, Color.white, 8, 0, side - 52, 78); else Pics.Write(p, "Opens at level " + r.Level, 29, Pics.Pale, 8, 0, side - 52, 78, Centre); }));
            else
            {
                rows.Add(Row.Tile(use ? "In use" : "Use", () => { if (use) return; c.Take(seen); After(0); }, use ? Skin.Grey : Skin.Red, (W, H) => Low(H, 18, 140), null, 29)); int need = c.Need(seen), price = c.UpgradePrice(seen); bool ready = c.Upgradable(seen);
                rows.Add(Row.Tile("Upgrade", () => { if (c.Upgrade(seen)) After(1); else if (ready) ShopPage(); }, ready && c.Coins >= price ? Skin.Gold : Skin.Grey, (W, H) => Low(H, 170, side - 188), p => { if (need == 0) Pics.Write(p, "Best level", 27, Pics.Pale, 8, 0, side - 204, 78, Centre); else if (ready) Pics.Coins(p, Money(price), 29, c.Coins >= price ? Pics.Brown : Pics.Pale, 8, 0, side - 204, 78, null, "Upgrade"); else Pics.Write(p, $"{c.Parts(seen)} of {need} parts", 26, Pics.Pale, 8, 0, side - 204, 78, Centre); }));
            }
            int first = rows.Count; for (int i = 0; i < Purse.Rackets.Length; i++)
            {
                int k = i; rows.Add(Row.Tile(Purse.Rackets[k].Full, () => { if (k == seen && c.Has(k) && c.Racket != k) { c.Take(k); Keep(); tileKey += "."; } RacketsPage(k, 0); }, Skin.Card, (W, H) => { float w = (W - side - 5 * 16) / 5, h = (H - 122 - 34 - 18) / 2; return new Rect(side + 16 + k % 5 * (w + 16), 118 + k / 5 * (h + 18), w, h); }, p =>
                {
                    var z = p.sizeDelta; var q = Purse.Rackets[k]; bool mine = c.Has(k), locked = !mine && c.Level < q.Level; Pics.Show(p, Pics.RacketOf(k), 10, 12, z.x - 20, z.y - 122, locked ? new Color(.42f, .44f, .5f) : Color.white); bool dated = q.Name.EndsWith(" 2026") || q.Name.EndsWith(" 2027"); string year = dated ? q.Name.Substring(q.Name.Length - 5) : ""; Pics.Write(p, q.Brand + year, 21, Pics.Dim, 8, z.y - 112, z.x - 16, 28, Centre, false); Pics.Write(p, dated ? q.Name.Substring(0, q.Name.Length - 5) : q.Name, 26, Color.white, 8, z.y - 86, z.x - 16, 34, Centre);
                    if (mine) { int need = c.Need(k); if (need == 0) Pics.Write(p, "Best level", 21, Pics.Ball, 8, z.y - 48, z.x - 16, 34, Centre); else { Pics.Bar(p, 18, z.y - 44, z.x - 36, 9, c.Parts(k) / (float)need, c.Upgradable(k) ? Pics.Green : Pics.Ball); Pics.Write(p, c.Upgradable(k) ? "Ready to upgrade" : $"{c.Parts(k)} of {need} parts", 20, Pics.Pale, 8, z.y - 34, z.x - 16, 28, Centre, false); } }
                    else if (locked) { Pics.Show(p, Pics.Sign(Pics.Lock), z.x / 2 - 25, z.y * .24f, 50, 50); Pics.Write(p, "Level " + q.Level, 23, Pics.Pale, 8, z.y - 48, z.x - 16, 34, Centre, false); } else Pics.Coins(p, Money(q.Price), 24, Color.white, 8, z.y - 48, z.x - 16, 34);
                    if (c.Racket == k) { var b = Pics.Plate(p, 10, 10, 88, 36, Pics.Red); Pics.Write(b.transform, "In use", 21, Color.white, 0, 0, 88, 36, Centre); } Pics.Frame(p, z.x, z.y, k == seen ? Pics.Ball : new Color(1, 1, 1, .13f));
                }));
            }
            Leaf("Rackets", MainPage, start, rows, p =>
            {
                float H = menu.High, h = H - 118 - 27; var s = Pics.Plate(p, 0, 118, side, h, new Color(.071f, .086f, .11f, .94f), .72f); Pics.Frame(s.transform, side, h, new Color(1, 1, 1, .16f)); var t = s.transform; Pics.Write(t, r.Full, 30, Color.white, 16, 12, side - 32, 42, Centre); Pics.Write(t, (has ? "Level " + c.Grade(seen) + ",  " : "") + r.Shape.ToLower() + ",  " + r.Weight, 21, Pics.Pale, 16, 52, side - 32, 30, Centre, false); float low = h - 92 - 4 * 34 - 52, who = r.Who.Length > 0 ? 28 : 0; Pics.Show(t, Pics.RacketOf(seen), 40, 88, side - 80, low - 92);
                if (who > 0) Pics.Write(t, "Racket of " + r.Who, 21, Pics.Ball, 16, low + 2, side - 32, 30, Centre, false); for (int i = 0; i < 4; i++) { float y = low + 36 + i * 34, m = c.Mark(seen, i); Pics.Write(t, Marks[i], 22, Color.white, 20, y, 120, 32, TextAnchor.MiddleLeft, false); Pics.Bar(t, 142, y + 10, 180, 12, (m - 5) / 5, Pics.Ball); Pics.Write(t, m.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture), 23, Color.white, 330, y, 54, 32, Right); }
            }, null, .72f);
        }

        // ---------------------------------------------------------------- shop
        void ShopPage() => ShopPage(0);
        void ShopPage(int start)
        {
            Empty(); var c = Club; Text left = null; bool free = c.FreeLeft(Clock) == 0; const float side = 290; var rows = new List<Row>(); void Again(int k) { Keep(); sfx.Sting(0); ShopPage(k); } void Poor() { sfx.Click(3); }
            rows.Add(Row.Tile("Free coins", () => { if (c.TakeFree(Clock)) Again(0); }, free ? Skin.Gold : Skin.Card, (W, H) => new Rect(0, 118, side, H - 118 - 34), p =>
            {
                var z = p.sizeDelta; var ink = free ? Pics.Brown : Color.white; Pics.Write(p, "Free coins", 34, ink, 10, 20, z.x - 20, 46, Centre); Pics.Write(p, "Every 4 hours", 24, free ? Pics.Brown : Pics.Pale, 10, 64, z.x - 20, 34, Centre, false); Pics.Show(p, Pics.Pile, 20, z.y * .5f - 130, z.x - 40, 230); Pics.Write(p, "+" + Purse.FreeCoins, 52, free ? Pics.Brown : Pics.Gold, 10, z.y - 190, z.x - 20, 66, Centre); left = Pics.Write(p, free ? "Take" : "", 36, ink, 10, z.y - 104, z.x - 20, 70, Centre); Pics.Frame(p, z.x, z.y, free ? new Color(1, 1, 1, .5f) : new Color(1, 1, 1, .14f));
            }));
            Func<float, float, Rect> Spot(int k) => (W, H) => { float w = (W - side - 4 * 16) / 4, h = (H - 118 - 34 - 18) / 2; return new Rect(side + 16 + k % 4 * (w + 16), 118 + k / 4 * (h + 18), w, h); };
            Row Card(int k, string n, string note, Sprite pic, int price, bool mine, bool on, Action go) => Row.Tile(n, go, Skin.Card, Spot(k), p =>
            {
                var z = p.sizeDelta; Pics.Show(p, pic, 16, 14, z.x - 32, z.y - 176); Pics.Write(p, n, 28, Color.white, 10, z.y - 160, z.x - 20, 38, Centre); Pics.Write(p, note, 21, Pics.Pale, 10, z.y - 122, z.x - 20, 30, Centre, false); bool can = c.Coins >= price; var b = Pics.Plate(p, 16, z.y - 80, z.x - 32, 62, on ? Pics.Red : mine ? Menu.Hex(0x39414d) : can ? Pics.Green : Menu.Hex(0x39414d)); if (mine) Pics.Write(b.transform, on ? "In use" : "Use", 27, Color.white, 6, 0, z.x - 44, 62, Centre); else Pics.Coins(b.transform, Money(price), 29, can ? Color.white : Pics.Pale, 6, 0, z.x - 44, 62); Pics.Frame(p, z.x, z.y, new Color(1, 1, 1, .13f));
            });
            string[] inside = { "3 racket parts", "6 racket parts", "12 parts, 1 new racket" }; for (int i = 0; i < 3; i++) { int k = i; rows.Add(Card(k, Purse.Bags[k].Name, inside[k], Pics.BagOf(k), Purse.Bags[k].Price, false, false, () => { var f = c.Buy(k); if (f == null) Poor(); else OpenBag(f, () => ShopPage(1 + k)); })); }
            for (int i = 1; i < 3; i++) { int k = i; bool mine = c.HasTrail(k), on = c.Trail == k; rows.Add(Card(k == 1 ? 3 : 7, Purse.Trails[k] + " trail", "Behind your ball", Pics.Trail(k), Purse.TrailPrice[k], mine, on, () => { if (mine) c.Trail = on ? 0 : k; else if (!c.BuyTrail(k)) { Poor(); return; } Again(k == 1 ? 4 : 5); })); }
            for (int i = 0; i < 3; i++) { int k = i, kit = Profile.FreeKits + k; bool mine = c.HasShirt(k), on = Profile.OwnKit(Profile.Player) == kit; rows.Add(Card(4 + k, Purse.Shirts[k] + " outfit", "Shirt and shorts", Pics.Shirt(k), Purse.ShirtPrice[k], mine, on, () => { if (!mine && !c.BuyShirt(k)) { Poor(); return; } Profile.Kit(Profile.Player, on ? 0 : kit); Again(6 + k); })); }
            Leaf("Shop", MainPage, start, rows, null, dt => { if (free || !left) return; long l = c.FreeLeft(Clock); if (l == 0) ShopPage(0); else Pics.Put(left, Purse.Time(l), 36); }, .72f);
        }

        // ---------------------------------------------------------------- the cup
        static readonly string[] Rivals = { "Smash Tal", "NetNinja", "Bandeja Bo", "Mia Volley", "Coach Leo", "LobKing", "Vibora" };
        void CupPage()
        {
            Empty(); var c = Club; int st = Mathf.Max(0, Profile.Cup); bool on = Profile.Cup >= 0, can = on || c.Coins >= Purse.CupFee; const float side = 360; Profile.Solo = false;
            var rows = new List<Row> { Row.Tile("Play", () => { if (busy) return; if (!on) { if (!c.Pay(Purse.CupFee)) { ShopPage(); return; } Profile.Cup = 0; Keep(); } placeOf = -1; pot = 0; Launch(true); }, can ? Skin.Red : Skin.Grey, (W, H) => new Rect(W - side + 20, H - 34 - 112, side - 40, 92), p => { if (on) Pics.Write(p, "Play the " + Profile.Stages[st].ToLower(), 31, Color.white, 8, 0, side - 56, 92, Centre); else Pics.Coins(p, Money(Purse.CupFee), 38, can ? Color.white : Pics.Pale, 8, 0, side - 56, 92, null, "Enter"); }), Row.Tile("Partner", () => { Profile.Mate = Profile.Mate % 4 + 1; Profile.Save(); CupPage(); }, Skin.Dark, (W, H) => new Rect(W - side + 20, H - 34 - 112 - 100, side - 40, 80), p => { Pics.Round(p, faces[Profile.Partner], 8, 8, 64, Color.white); Pics.Write(p, "Partner", 20, Pics.Dim, 84, 8, 180, 28, TextAnchor.MiddleLeft, false); Pics.Write(p, Profile.Name(Profile.Partner), 26, Color.white, 84, 34, 190, 38); Pics.Show(p, Pics.Sign(Pics.Next), side - 74, 28, 24, 24, Pics.Dim); }) };
            if (on && st > 0) rows.Add(Row.Tile("Give up", () => Window("Give up?", CupPage, 700, 300, new List<Row> { Row.Tile("Keep playing", CupPage, Skin.Dark, (w, h) => new Rect(30, h - 120, 310, 84), null, 32), Row.Tile("Give up", () => { Profile.Cup = -1; Profile.Save(); CupPage(); }, Skin.Red, (w, h) => new Rect(360, h - 120, 310, 84), null, 32) }, p => { Pics.Write(p, "Give up this cup?", 44, Color.white, 30, 34, 640, 56, Centre); Pics.Write(p, "The entry is not paid back", 26, Pics.Pale, 30, 96, 640, 40, Centre, false); }), Skin.Dark, (W, H) => new Rect(0, H - 34 - 70, 190, 70), null, 26));
            Leaf("Weekend cup", MainPage, 0, rows, p =>
            {
                float W = menu.SheetWidth, H = menu.High, h = H - 118 - 27; var s = Pics.Plate(p, W - side, 118, side, h, new Color(.071f, .086f, .11f, .95f), .72f); Pics.Frame(s.transform, side, h, new Color(1, 1, 1, .16f)); float big = Mathf.Min(190, h - 440); Pics.Show(s.transform, Pics.Sign(Pics.Cup), (side - big) / 2, 26, big, big, Pics.Gold); float y = 26 + big + 14; Pics.Write(s.transform, "The winner gets", 24, Pics.Pale, 10, y, side - 20, 34, Centre, false); Pics.Coins(s.transform, Money(Purse.CupPrize), 48, Pics.Gold, 10, y + 34, side - 20, 60); Pics.Write(s.transform, "and a Cup bag", 24, Pics.Pale, 10, y + 94, side - 20, 34, Centre, false); Pics.Write(s.transform, $"Cups won: {Profile.Titles}", 23, Color.white, 10, y + 130, side - 20, 34, Centre);
                // eight pairs, three rounds; the upper half is the own way
                float bw = Mathf.Min(290, (W - side - 40 - 2 * 46) / 3), bh = 54, top = 140, step = Mathf.Min(74, (H - top - 120) / 8); string me = Profile.Name(Profile.Player); int[][] tree = { new[] { -1, 0, 1, 2, 3, 4, 5, 6 }, new[] { -1, 1, 4, 6 }, new[] { -1, 4 } }; float Y(int round, int i) { float span = step * (1 << round); return top + span * (i + .5f) - bh * .5f + (round == 0 ? (i % 2 == 0 ? 5 : -5) : 0); }
                for (int r = 0; r < 3; r++) for (int i = 0; i < tree[r].Length; i++)
                {
                    float x = r * (bw + 46), yy = Y(r, i); bool known = r <= st, mine = i == 0 && known, lost = known && r < st && Array.IndexOf(tree[r + 1], tree[r][i]) < 0; if (r < 2) { float to = Y(r + 1, i / 2) + bh * .5f, m = yy + bh * .5f; var line = new Color(1, 1, 1, .4f); Pics.Plate(p, x + bw, m - 1.5f, 24, 3, line, 9); Pics.Plate(p, x + bw + 22, Mathf.Min(m, to) - 1.5f, 3, Mathf.Abs(to - m) + 3, line, 9); if (i % 2 == 0) Pics.Plate(p, x + bw + 22, to - 1.5f, 24, 3, line, 9); }
                    var b = Pics.Plate(p, x, yy, bw, bh, mine ? Pics.Red : new Color(.05f, .06f, .08f, .94f)); if (mine) Pics.Round(b.transform, faces[Profile.Player], 6, 6, 42, Color.white); else if (known) { Pics.Show(b.transform, TouchPad.Disc, 6, 6, 42, 42, Color.HSVToRGB(tree[r][i] * .137f % 1, .45f, lost ? .3f : .62f)); Pics.Write(b.transform, Rivals[tree[r][i]].Substring(0, 1), 25, Color.white, 6, 6, 42, 42, Centre); }
                    Pics.Write(b.transform, mine ? me : known ? Rivals[tree[r][i]] : "Winner", 25, lost ? Pics.Dim : known ? Color.white : Pics.Dim, known ? 58 : 18, 0, bw - 70, bh);
                }
            }, null, .5f);
        }

        // ---------------------------------------------------------------- ranking, profile
        static readonly (string name, int xp)[] Ladder = { ("Vibora", 5200), ("LobKing", 3900), ("Coach Leo", 2900), ("Mia Volley", 2100), ("NetNinja", 1400), ("Smash Tal", 800), ("Bandeja Bo", 400), ("Rookie Ron", 150) }; static string League(int level) => level < 5 ? "Bronze league" : level < 12 ? "Silver league" : level < 25 ? "Gold league" : "Champions league";
        void RankPage()
        {
            var c = Club; Stand(5, Profile.Player); var l = new List<(string name, int xp, bool me)>(); foreach (var (n, x) in Ladder) l.Add((n, x, false)); l.Add((Profile.Name(Profile.Player), c.Xp, true)); l.Sort((a, b) => b.xp != a.xp ? b.xp.CompareTo(a.xp) : a.me ? -1 : 1);
            Leaf("Ranking", MainPage, 0, new List<Row> { Row.Tile("Play a match", () => PlacesPage(Profile.Solo), Skin.Red, (W, H) => new Rect(W * .16f - 60, H - 34 - 104, 330, 92), null, 34) }, p =>
            {
                float W = menu.SheetWidth, H = menu.High, x = W * .46f, w = W - x, h = Mathf.Min(74, (H - 118 - 34 - 66) / l.Count); Pics.Write(p, League(c.Level), 38, Pics.Gold, x, 112, w * .6f, 50); Pics.Write(p, "The others are computer players", 22, Pics.Pale, x + w * .4f, 112, w * .6f, 50, Right, false);
                for (int i = 0; i < l.Count; i++) { var (n, xp, me) = l[i]; float y = 170 + i * h; var b = Pics.Plate(p, x, y, w, h - 8, me ? Pics.Red : new Color(.071f, .086f, .11f, .92f)); float s = h - 20; Pics.Write(b.transform, (i + 1).ToString(), 28, i == 0 ? Pics.Gold : Color.white, 10, 0, 54, h - 8, Centre); if (me) Pics.Round(b.transform, faces[Profile.Player], 72, 6, s, Color.white); else { Pics.Show(b.transform, TouchPad.Disc, 72, 6, s, s, Color.HSVToRGB(xp * .00137f % 1, .45f, .62f)); Pics.Write(b.transform, n.Substring(0, 1), 26, Color.white, 72, 6, s, s, Centre); } Pics.Write(b.transform, n, 27, Color.white, 88 + s, 0, w - s - 330, h - 8); Pics.Write(b.transform, "Level " + (xp / Purse.LevelXp + 1), 24, me ? Color.white : Pics.Pale, w - 330, 0, 150, h - 8, Right, false); Pics.Write(b.transform, Money(xp), 26, Color.white, w - 160, 0, 140, h - 8, Right); }
            }, null, .5f);
        }
        void ProfilePage()
        {
            var c = Club; Stand(5, Profile.Player); int m = Profile.Matches; Row B(string n, int sign, int k, Action go, Skin s) => Row.Tile(n, go, s, (W, H) => { float x = W * .46f, w = (W - x - 32) / 3; return new Rect(x + k * (w + 16), H - 34 - 104, w, 92); }, p => { var z = p.sizeDelta; Pics.Show(p, Pics.Sign(sign), 18, 28, 36, 36); Pics.Write(p, n, 27, Color.white, 64, 0, z.x - 74, 92); });
            Leaf("Profile", MainPage, 0, new List<Row> { B("Change player", Pics.One, 0, PlayersPage, Skin.Red), B("How to play", Pics.Tip, 1, HowPage, Skin.Dark), B("Credits", Pics.List, 2, CreditsPage, Skin.Dark) }, p =>
            {
                float W = menu.SheetWidth, H = menu.High, x = W * .46f, w = W - x; var a = Pics.Plate(p, x, 118, w, 150, new Color(.071f, .086f, .11f, .94f), .72f); Pics.Frame(a.transform, w, 150, new Color(1, 1, 1, .16f)); Pics.Round(a.transform, faces[Profile.Player], 18, 17, 116, Color.white); Pics.Write(a.transform, Profile.Name(Profile.Player), 40, Color.white, 156, 18, w - 180, 50); Pics.Write(a.transform, $"Level {c.Level},  {League(c.Level)}", 25, Pics.Gold, 156, 66, w - 180, 34); Pics.Bar(a.transform, 156, 108, w - 340, 18, c.Progress, Pics.Ball); Pics.Write(a.transform, $"{c.Xp % Purse.LevelXp} of {Purse.LevelXp}", 22, Pics.Pale, w - 170, 98, 150, 36, Right, false);
                var facts = new List<(string, string)> { ("Matches", m.ToString()), ("Wins", m > 0 ? $"{Profile.Wins} ({Mathf.RoundToInt(Profile.Wins * 100f / m)}%)" : "0"), ("Cups", Profile.Titles.ToString()), ("Longest rally", Profile.LongestRally + " shots"), ("Fastest shot", Profile.Fastest + " km/h"), ("Target challenge", Profile.BestTargets + " points"), ("Rackets", $"{c.Owned} of {Purse.Rackets.Length}"), ("Wins in a row", c.Streak.ToString()) }; float cw = (w - 16) / 2, ch = Mathf.Min(96, (H - 34 - 104 - 20 - 286) / 4 - 12);
                for (int i = 0; i < facts.Count; i++) { var b = Pics.Plate(p, x + i % 2 * (cw + 16), 286 + i / 2 * (ch + 12), cw, ch, new Color(.071f, .086f, .11f, .92f)); Pics.Write(b.transform, facts[i].Item1, 24, Pics.Pale, 20, 0, cw * .55f, ch, TextAnchor.MiddleLeft, false); Pics.Write(b.transform, facts[i].Item2, 28, Color.white, cw * .4f, 0, cw * .6f - 20, ch, Right); }
            }, null, .5f);
        }

        // ---------------------------------------------------------------- practice, skills, friends
        void PracticeTiles(Action back)
        {
            Empty(); Row D(int k, string n, string note, int sign, Skin s, Action go) => Row.Tile(n, go, s, (W, H) => { float w = (W - 48) / 4, h = (H - 118 - 34 - 18) / 2; return new Rect(k % 4 * (w + 16), 118 + k / 4 * (h + 18), w, h); }, p => { var z = p.sizeDelta; float g = Mathf.Min(150, z.y - 170); Ui.Sign(p, sign, new Vector2(.5f, 1), new Vector2(0, -26), g, Color.white); Pics.Write(p, n, 32, Color.white, 12, z.y - 118, z.x - 24, 44, Centre); Pics.Write(p, note, 22, s == Skin.Dark ? Pics.Pale : Color.white, 12, z.y - 72, z.x - 24, 32, Centre, false); Pics.Frame(p, z.x, z.y, new Color(1, 1, 1, .14f)); });
            Row Ball(int k, string n, Drill d, string note, int sign, Skin s = Skin.Dark) => D(k, n, note, sign, s, () => { lesson = -1; Enter(() => StartDrill(d)); });
            Leaf("Practice", back, Profile.Taught ? 1 : 0, new List<Row> { D(0, "Tutorial", "Six short steps", Ui.StartSign, Profile.Taught ? Skin.Dark : Skin.Red, () => Enter(() => { lesson = 0; Lesson(); })), Ball(1, "Target challenge", Drill.Targets, $"{Purse.TargetCoins} coins for every target", Ui.TargetSign, Profile.Taught ? Skin.Red : Skin.Dark), Ball(2, "Groundstrokes", Drill.Ground, "An easy ball after the bounce", Ui.HitSign), Ball(3, "Smash", Drill.Smash, "A high ball near the net", Ui.SmashSign), Ball(4, "Bandeja", Drill.Bandeja, "An overhead, and you stay", Ui.BandejaSign), Ball(5, "Bajada", Drill.Bajada, "Attack a ball off the glass", Ui.BajadaSign), Ball(6, "Por tres", Drill.Por3, "Smash it over the side wall", Ui.Por3Sign), mode == Mode.Play ? D(7, "Special shots", "Spin, wall and legs", Ui.StarSign, Skin.Dark, () => SkillsPage(() => PracticeTiles(back), 0)) : D(7, "Friendly match", "Any court, no coins", Ui.RacketSign, Skin.Dark, FriendlyPage) }, null, null, .66f);
        }
        void SkillTiles(Action back, int at)
        {
            Empty(); var rows = new List<Row>(); for (int i = 0; i < 3; i++)
            {
                int k = i, s = Profile.Skill(k), price = Profile.SkillPrice[k]; bool can = Profile.Points >= price; rows.Add(Row.Tile(SkillNames[k], () => SkillPage(k, back), Skin.Card, (W, H) => { float w = (W - 36) / 3; return new Rect(k * (w + 18), 118, w, H - 118 - 34 - 98); }, p =>
                {
                    var z = p.sizeDelta; float g = Mathf.Min(230, z.y - 330); Ui.Sign(p, Ui.SpinSign + k, new Vector2(.5f, 1), new Vector2(0, -24), g, s == Learned ? Pics.Ball : Color.white); float y = g + 40; Pics.Write(p, SkillNames[k], 36, Color.white, 16, y, z.x - 32, 48, Centre); Pics.Write(p, SkillWhat[k], 24, Pics.Pale, 24, y + 52, z.x - 48, 96, TextAnchor.UpperCenter, false, false, true); var b = Pics.Plate(p, 20, z.y - 88, z.x - 40, 66, s == Learned ? Menu.Hex(0x39414d) : s == Got ? Pics.Red : can ? Pics.Green : Menu.Hex(0x39414d)); if (s == Learned) Pics.Write(b.transform, "Learned, it comes by itself", 24, Color.white, 6, 0, z.x - 52, 66, Centre); else if (s == Got) Pics.Write(b.transform, "Learn the technique", 27, Color.white, 6, 0, z.x - 52, 66, Centre); else Pics.Coins(b.transform, can ? price.ToString() : $"{Profile.Points} of {price}", 29, can ? Color.white : Pics.Pale, 6, 0, z.x - 52, 66, Pics.StarBall); Pics.Frame(p, z.x, z.y, new Color(1, 1, 1, .14f));
                }));
            }
            rows.Add(Row.Tile("Earn stars", () => PracticePage(() => SkillsPage(back, 3)), Skin.Dark, (W, H) => new Rect(W - 330, H - 34 - 78, 330, 78), null, 30)); Leaf("Skills", back, at, rows, p => Pics.Write(p, "Every point you win brings a star, a match 5, the tutorial 10", 25, Pics.Pale, 0, menu.High - 34 - 78, menu.SheetWidth - 350, 78, TextAnchor.MiddleLeft, false, true), null, .68f);
        }
        void OnlinePage()
        {
            Stand(5, Profile.Player); Row Big(string n, string note, int sign, Skin s, int k, Action go) => Row.Tile(n, go, s, (W, H) => { float x = W * .44f, w = (W - x - 18) / 2; return new Rect(x + k * (w + 18), 128, w, Mathf.Min(400, H - 128 - 270)); }, p => { var z = p.sizeDelta; float g = Mathf.Min(150, z.y - 160); Pics.Show(p, Pics.Sign(sign), (z.x - g) / 2, 34, g, g); Pics.Write(p, n, 38, Color.white, 12, z.y - 122, z.x - 24, 50, Centre); Pics.Write(p, note, 23, Color.white, 12, z.y - 72, z.x - 24, 34, Centre, false); Pics.Frame(p, z.x, z.y, new Color(1, 1, 1, .28f)); });
            Leaf("Friends", MainPage, 0, new List<Row> { Big("Create a game", "Send a link or a code", Pics.Plus, Skin.Red, 0, () => Connect(true, Link.NewCode())), Big("Join with a code", "Type the code you got", Pics.Ok, Skin.Blue, 1, EnterCode) }, p =>
            {
                float W = menu.SheetWidth, H = menu.High, x = W * .44f, w = W - x, y = 128 + Mathf.Min(400, H - 398) + 30; var a = Pics.Plate(p, x, y, w, 196, new Color(.071f, .086f, .11f, .94f), .72f); Pics.Frame(a.transform, w, 196, new Color(1, 1, 1, .14f)); int i = 0; foreach (var (sign, s) in new[] { (Pics.Copy, "One of you creates a game and sends the link or the code"), (Pics.Two, "The winner of a match gets " + Purse.FriendCoins + " coins"), (Pics.Home, "Computer, phone and browser play together, from anywhere") }) { float yy = 18 + i++ * 54; Pics.Show(a.transform, Pics.Sign(sign), 24, yy + 8, 36, 36, Pics.Ball); Pics.Write(a.transform, s, 25, Color.white, 78, yy, w - 100, 52, TextAnchor.MiddleLeft, false); }
            }, null, .45f);
        }
    }
}
