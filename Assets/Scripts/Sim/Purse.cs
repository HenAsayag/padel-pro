using System;
using System.Collections.Generic;
using System.Text;

namespace Padel
{
    /// <summary>What a racket changes in the match. The plain one leaves everything as it is.</summary>
    public struct Feel
    {
        /// <summary>Pace: share of ball speed on top. Aim: share of scatter less. Safe: share of unforced errors less. Ease: metres of reach more.</summary>
        public float Pace, Aim, Safe, Ease;
    }

    /// <summary>A place to play for coins.</summary>
    public class Place { public string Name, Note; public int Fee, Level, Games, Court, Strength; public bool Built => Court >= 0; }

    /// <summary>A racket that really exists, with the marks that a test site gave it (0 to 10).</summary>
    public class Racket { public string Key, Brand, Name, Shape, Weight, Who; public float Power, Control, Handling, Sweet; public int Price, Level; public string Full => Brand + " " + Name; }

    public class BagKind { public string Name; public int Price, Minutes, Coins, Parts; }

    /// <summary>What came out of a bag.</summary>
    public class Find { public int Kind, Coins, Racket, Parts, New = -1; }

    /// <summary>What a match brought.</summary>
    public class Prize { public bool Won; public int Coins, Xp, From, To, Bag = -1, Bonus, Opened = -1; public bool Full; }

    /// <summary>Coins, level, rackets, bags, tasks and gifts. Earned by playing only, kept on this device. Knows no screen and no clock: every call that depends on
    /// time gets the seconds since 1970, so it can be tested.</summary>
    public class Purse
    {
        public static readonly Place[] Places =
        {
            new Place { Name = "Beach Club", Note = "Tel Aviv coast", Fee = 100, Level = 1, Games = 2, Court = 2, Strength = 0 },
            new Place { Name = "Tel Aviv Rooftop", Note = "Sunset over the city", Fee = 500, Level = 3, Games = 3, Court = 1, Strength = 1 },
            new Place { Name = "Center Court", Note = "Full stands, night match", Fee = 2500, Level = 6, Games = 3, Court = 0, Strength = 2 },
            new Place { Name = "Barcelona", Note = "Courts above the old town", Fee = 10000, Level = 10, Games = 3, Court = -1 },
            new Place { Name = "Paris", Note = "Under the tower at night", Fee = 25000, Level = 15, Games = 4, Court = -1 },
            new Place { Name = "Dubai Marina", Note = "Court on the water", Fee = 100000, Level = 20, Games = 4, Court = -1 },
            new Place { Name = "World Final", Note = "Madrid, best of the best", Fee = 250000, Level = 30, Games = 6, Court = -1 },
        };
        /// <summary>Marks for power, control, manoeuvrability and sweet spot: padelful.com, read on 26 December 2026.</summary>
        public static readonly Racket[] Rackets =
        {
            new Racket { Key = "raptor", Brand = "StarVie", Name = "Raptor 2026 Plus", Shape = "Round", Weight = "350-365 g", Who = "", Power = 8f, Control = 8.9f, Handling = 8f, Sweet = 9f, Price = 0, Level = 1 },
            new Racket { Key = "neuron", Brand = "Bullpadel", Name = "Neuron 02 2027", Shape = "Teardrop", Weight = "365-375 g", Who = "Fede Chingotto", Power = 8f, Control = 9.4f, Handling = 8.5f, Sweet = 9.2f, Price = 1500, Level = 2 },
            new Racket { Key = "luxury", Brand = "Nox", Name = "AT10 Luxury 18K 2027", Shape = "Teardrop", Weight = "360-375 g", Who = "Agustín Tapia", Power = 7.9f, Control = 8.7f, Handling = 9.6f, Sweet = 9f, Price = 3000, Level = 4 },
            new Racket { Key = "vertex", Brand = "Bullpadel", Name = "Vertex 05 2027", Shape = "Diamond", Weight = "365-375 g", Who = "Juan Tello", Power = 8.6f, Control = 8.9f, Handling = 8.6f, Sweet = 9.2f, Price = 6000, Level = 6 },
            new Racket { Key = "titan", Brand = "StarVie", Name = "Black Titan 2027", Shape = "Teardrop", Weight = "350-365 g", Who = "", Power = 9.8f, Control = 8.8f, Handling = 7.6f, Sweet = 8f, Price = 9000, Level = 8 },
            new Racket { Key = "attack", Brand = "Nox", Name = "AT10 Attack 18K 2026", Shape = "Diamond", Weight = "360-375 g", Who = "", Power = 9.6f, Control = 9.1f, Handling = 8.1f, Sweet = 8.2f, Price = 12000, Level = 9 },
            new Racket { Key = "extreme", Brand = "Head", Name = "Extreme Pro 2027", Shape = "Diamond", Weight = "370 g", Who = "", Power = 9.9f, Control = 9.5f, Handling = 8f, Sweet = 7.9f, Price = 18000, Level = 11 },
            new Racket { Key = "viper", Brand = "Babolat", Name = "Technical Viper 3.1", Shape = "Diamond", Weight = "360-380 g", Who = "Juan Lebrón", Power = 9.8f, Control = 9.5f, Handling = 7.9f, Sweet = 8.5f, Price = 30000, Level = 13 },
            new Racket { Key = "metalbone", Brand = "Adidas", Name = "Metalbone HRD+ 2026", Shape = "Diamond", Weight = "345-360 g", Who = "Ale Galán", Power = 9.9f, Control = 9.4f, Handling = 8f, Sweet = 8.1f, Price = 45000, Level = 15 },
            new Racket { Key = "hack", Brand = "Bullpadel", Name = "Hack 05 2027", Shape = "Diamond", Weight = "365-375 g", Who = "Paquito Navarro", Power = 10f, Control = 9f, Handling = 8.8f, Sweet = 7f, Price = 70000, Level = 18 },
        };
        public static readonly BagKind[] Bags =
        {
            new BagKind { Name = "Club bag", Price = 300, Minutes = 60, Coins = 150, Parts = 3 },
            new BagKind { Name = "Pro bag", Price = 1500, Minutes = 180, Coins = 600, Parts = 6 },
            new BagKind { Name = "Cup bag", Price = 6000, Minutes = 480, Coins = 2000, Parts = 12 },
        };
        public const int BagPlaces = 4, TopLevel = 5, CupFee = 1000, CupPrize = 6000, FreeCoins = 250, FreeEvery = 4 * 3600, LevelXp = 100, LevelCoins = 500, TargetCoins = 10, FriendCoins = 200, Day = 86400;
        static readonly int[] need = { 0, 4, 6, 10, 16 };
        public static readonly int[] Wheel = { 100, 250, 50, 500, 150, 1000, 100, 300 };
        // shirts beyond the free ones, and what follows the ball
        public static readonly string[] Shirts = { "Clay", "Wave", "Night" }; public static readonly int[] ShirtPrice = { 900, 1400, 5000 };
        public static readonly string[] Trails = { "Plain", "Comet", "Ice" }; public static readonly int[] TrailPrice = { 0, 800, 2000 };
        /// <summary>Things to do: what counts, how often, and the coins for it. Three of them every day.</summary>
        public enum Deed { Win, Lob, Soft, Play, Rally, Target, Smash, Special }
        public static readonly (Deed deed, string text, int count, int coins)[] Tasks =
        {
            (Deed.Win, "Win 2 matches", 2, 300), (Deed.Lob, "Hit 10 lobs", 10, 200), (Deed.Rally, "Play a rally of 12 shots", 1, 200), (Deed.Play, "Play 3 matches", 3, 250),
            (Deed.Soft, "Hit 5 soft shots", 5, 200), (Deed.Target, "Hit 8 practice targets", 8, 200), (Deed.Smash, "Win 3 points with a smash", 3, 300), (Deed.Special, "Hit 3 special shots", 3, 300),
        };

        // ---- what is kept
        public int Coins = 500, Xp, Racket, Streak; readonly int[] level = new int[Rackets.Length], parts = new int[Rackets.Length]; int shirts, trails = 1; public int Trail;
        readonly int[] bag = { -1, -1, -1, -1 }; readonly long[] ready = new long[BagPlaces]; long free, spun = -1, tasksOf = -1; readonly int[] done = new int[3]; int claimed, bagsWon; uint luck = 2463534242;
        public Purse() { level[0] = 1; }
        public Purse(uint seed) : this() { luck = seed | 1; }

        int Next(int n) { luck ^= luck << 13; luck ^= luck >> 17; luck ^= luck << 5; return (int)(luck % (uint)n); }

        // ---- level
        public int Level => Xp / LevelXp + 1; public float Progress => Xp % LevelXp / (float)LevelXp;
        /// <summary>Coins are given and taken here only; never below zero.</summary>
        public bool Pay(int n) { if (n < 0 || Coins < n) return false; Coins -= n; return true; }
        public void Get(int n) { Coins = (int)Math.Min(999999999L, Coins + (long)Math.Max(0, n)); }

        // ---- places
        /// <summary>With too few coins for the cheapest place it costs nothing there, and winning brings its price. Nobody is ever stuck.</summary>
        public int Fee(int place) => place == 0 && Coins < Places[0].Fee ? 0 : Places[place].Fee;
        public int Pot(int place) => Fee(place) == 0 ? Places[place].Fee : Places[place].Fee * 2;
        public bool Open(int place) => Places[place].Built && Level >= Places[place].Level;
        public bool Can(int place) => Open(place) && Coins >= Fee(place);
        /// <summary>The best place that is open and can be paid.</summary>
        public int Best { get { int b = 0; for (int i = 0; i < Places.Length; i++) if (Can(i)) b = i; return b; } }

        /// <summary>The end of a match. pot: what the winner gets; place: decides about the bag; -1: without one.</summary>
        public Prize End(bool won, int pot, int place, long now, int cupBag = -1)
        {
            var p = new Prize { Won = won, From = Xp, Xp = won ? 30 + 10 * Math.Max(0, place) : 8, Coins = won ? pot : 0 }; int before = Level; Xp += p.Xp; p.To = Xp; Get(p.Coins); Count(Deed.Play, 1, now); if (won) Count(Deed.Win, 1, now); Streak = won ? Streak + 1 : 0;
            for (int l = before + 1; l <= Level; l++) { p.Bonus += LevelCoins; for (int i = 0; i < Places.Length; i++) if (Places[i].Built && Places[i].Level == l) p.Opened = i; } Get(p.Bonus);
            if (!won) return p; int kind = cupBag >= 0 ? cupBag : place < 0 ? -1 : place == 0 ? 0 : place == 1 ? bagsWon % 3 == 2 ? 1 : 0 : 1; if (kind < 0) return p; int at = Array.IndexOf(bag, -1); if (at < 0) { p.Full = true; return p; }
            bag[at] = kind; ready[at] = bagsWon == 0 ? now : now + Bags[kind].Minutes * 60; bagsWon++; p.Bag = kind; return p;      // the very first bag opens at once
        }

        // ---- bags
        public int Bag(int at) => bag[at]; public int BagsReady(long now) { int n = 0; for (int i = 0; i < BagPlaces; i++) if (bag[i] >= 0 && Left(i, now) == 0) n++; return n; }
        /// <summary>Seconds until a bag opens. A clock that was turned back never makes it longer than it was at the start.</summary>
        public long Left(int at, long now) { if (bag[at] < 0) return 0; long most = Bags[bag[at]].Minutes * 60, l = ready[at] - now; if (l > most) { ready[at] = now + most; l = most; } return Math.Max(0, l); }
        public int Hurry(int at, long now) => (int)((Left(at, now) + 59) / 60) * 2;
        /// <summary>Opens a bag that is ready, or pays for the time that is left.</summary>
        public Find Unpack(int at, long now) { if (bag[at] < 0 || !Pay(Hurry(at, now))) return null; int k = bag[at]; bag[at] = -1; ready[at] = 0; return Fill(k); }
        public Find Buy(int kind) => Pay(Bags[kind].Price) ? Fill(kind) : null;
        Find Fill(int kind)
        {
            var f = new Find { Kind = kind, Coins = Bags[kind].Coins }; Get(f.Coins);
            if (kind == 2) { for (int i = 0; i < Rackets.Length && f.New < 0; i++) if (level[i] == 0 && Rackets[i].Level <= Level + 6) f.New = i; if (f.New >= 0) level[f.New] = 1; else Get(f.Coins); if (f.New < 0) f.Coins *= 2; }
            // parts belong to rackets that are there already or come next
            var pick = new List<int>(); for (int i = 0; i < Rackets.Length; i++) if (level[i] > 0 && level[i] < TopLevel && i != f.New) pick.Add(i); if (pick.Count == 0) { f.Racket = -1; Get(Bags[kind].Parts * 50); f.Coins += Bags[kind].Parts * 50; return f; }
            f.Racket = pick[Next(pick.Count)]; f.Parts = Bags[kind].Parts; parts[f.Racket] += f.Parts; return f;
        }

        // ---- rackets
        public int Grade(int k) => level[k]; public bool Has(int k) => level[k] > 0; public int Parts(int k) => parts[k]; public int Need(int k) => level[k] >= TopLevel ? 0 : need[Math.Max(1, level[k])]; public int UpgradePrice(int k) => level[k] * 600;
        public bool Upgradable(int k) => Has(k) && level[k] < TopLevel && parts[k] >= Need(k); public int Owned { get { int n = 0; foreach (int l in level) if (l > 0) n++; return n; } }
        public bool Take(int k) { if (!Has(k)) return false; Racket = k; return true; }
        public bool BuyRacket(int k) { if (Has(k) || Level < Rackets[k].Level || !Pay(Rackets[k].Price)) return false; level[k] = 1; Racket = k; return true; }
        public bool Upgrade(int k) { if (!Upgradable(k) || !Pay(UpgradePrice(k))) return false; parts[k] -= Need(k); level[k]++; return true; }
        /// <summary>Marks with the upgrades: every step adds a tenth, up to 10. 0 power, 1 control, 2 handling, 3 sweet spot.</summary>
        public float Mark(int k, int what) { var r = Rackets[k]; float m = what == 0 ? r.Power : what == 1 ? r.Control : what == 2 ? r.Handling : r.Sweet; return Math.Min(10, m + .1f * Math.Max(0, level[k] - 1)); }
        public Feel Feel => FeelOf(Mark(Racket, 0), Mark(Racket, 1), Mark(Racket, 2), Mark(Racket, 3));
        /// <summary>Small on purpose: the feet and the timing decide a match. Compared with the racket everybody starts with.</summary>
        public static Feel FeelOf(float power, float control, float handling, float sweet) => new Feel { Pace = (power - 8f) * .03f, Aim = (control - 8.9f) * .12f, Ease = (handling - 8f) * .04f, Safe = (sweet - 9f) * .10f };

        // ---- shop
        public bool HasShirt(int k) => (shirts & 1 << k) != 0; public bool BuyShirt(int k) { if (HasShirt(k) || !Pay(ShirtPrice[k])) return false; shirts |= 1 << k; return true; }
        public bool HasTrail(int k) => (trails & 1 << k) != 0; public bool BuyTrail(int k) { if (HasTrail(k) || !Pay(TrailPrice[k])) return false; trails |= 1 << k; Trail = k; return true; }

        // ---- gifts
        public long FreeLeft(long now) { if (free - now > FreeEvery) free = now + FreeEvery; return Math.Max(0, free - now); } public bool TakeFree(long now) { if (FreeLeft(now) > 0) return false; Get(FreeCoins); free = now + FreeEvery; return true; }
        /// <summary>day: number of the day where the player lives.</summary>
        public bool CanSpin(long day) => spun != day; public int Spin(long day) { if (!CanSpin(day)) return -1; spun = day; int k = Next(Wheel.Length); Get(Wheel[k]); return k; }

        // ---- tasks of the day
        void Renew(long now) { long d = now / Day; if (tasksOf == d) return; tasksOf = d; claimed = 0; for (int i = 0; i < 3; i++) done[i] = 0; }
        public int Task(int i, long now) { Renew(now); return (int)((tasksOf * 3 + i) % Tasks.Length); }
        public int Done(int i, long now) => Math.Min(Tasks[Task(i, now)].count, done[i]); public bool Claimed(int i, long now) { Renew(now); return (claimed & 1 << i) != 0; } public bool Claimable(int i, long now) => !Claimed(i, now) && Done(i, now) >= Tasks[Task(i, now)].count;
        public int Waiting(long now) { int n = 0; for (int i = 0; i < 3; i++) if (Claimable(i, now)) n++; return n; }
        /// <summary>True when a task was finished by this.</summary>
        public bool Count(Deed d, int n, long now) { bool any = false; for (int i = 0; i < 3; i++) { var t = Tasks[Task(i, now)]; if (t.deed != d) continue; bool had = done[i] >= t.count; done[i] = Math.Min(t.count, done[i] + n); any |= !had && done[i] >= t.count; } return any; }
        public bool Claim(int i, long now) { if (!Claimable(i, now)) return false; claimed |= 1 << i; Get(Tasks[Task(i, now)].coins); return true; }

        // ---- to and from one line of text
        public string Save()
        {
            var s = new StringBuilder("1"); void W(long v) => s.Append(';').Append(v); W(Coins); W(Xp); W(Racket); W(Streak); W(shirts); W(trails); W(Trail); W(free); W(spun); W(tasksOf); W(claimed); W(bagsWon); W(luck); foreach (int d in done) W(d); for (int i = 0; i < BagPlaces; i++) { W(bag[i]); W(ready[i]); } for (int i = 0; i < Rackets.Length; i++) { W(level[i]); W(parts[i]); } return s.ToString();
        }
        /// <summary>A line that is damaged or missing gives a new purse; one from a game with fewer rackets is filled up.</summary>
        public static Purse Load(string line)
        {
            var p = new Purse(); if (string.IsNullOrEmpty(line)) return p; var a = line.Split(';'); if (a[0] != "1" || a.Length < 25) return p; int at = 1; bool bad = false; long R(long min, long max) { if (at >= a.Length) return 0; if (!long.TryParse(a[at++], out long v)) { bad = true; return min; } return Math.Max(min, Math.Min(max, v)); }
            p.Coins = (int)R(0, 999999999); p.Xp = (int)R(0, 99999999); p.Racket = (int)R(0, Rackets.Length - 1); p.Streak = (int)R(0, 99999); p.shirts = (int)R(0, 255); p.trails = (int)R(0, 255) | 1; p.Trail = (int)R(0, Trails.Length - 1); p.free = R(0, long.MaxValue); p.spun = R(-1, long.MaxValue); p.tasksOf = R(-1, long.MaxValue); p.claimed = (int)R(0, 7); p.bagsWon = (int)R(0, 9999999); p.luck = (uint)R(1, uint.MaxValue);
            for (int i = 0; i < 3; i++) p.done[i] = (int)R(0, 9999); for (int i = 0; i < BagPlaces; i++) { p.bag[i] = (int)R(-1, Bags.Length - 1); p.ready[i] = R(0, long.MaxValue); } for (int i = 0; i < Rackets.Length; i++) { p.level[i] = (int)R(0, TopLevel); p.parts[i] = (int)R(0, 99999); } p.level[0] = Math.Max(1, p.level[0]); if (!p.Has(p.Racket)) p.Racket = 0; if (!p.HasTrail(p.Trail)) p.Trail = 0; return bad ? new Purse() : p;
        }
        /// <summary>1,250 or 25k: short enough for a button.</summary>
        public static string Money(long n) => n >= 10000000 ? (n / 1000000) + "M" : n >= 100000 ? (n / 1000) + "k" : n.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture);
        public static string Time(long s) => s >= 3600 ? $"{s / 3600}h {s % 3600 / 60:00}m" : $"{s / 60}:{s % 60:00}";
    }
}
