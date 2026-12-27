using NUnit.Framework;

namespace Padel.Tests
{
    /// <summary>Coins, level, bags, rackets, gifts and tasks, without a screen and with a clock that the test sets.</summary>
    public class PurseTests
    {
        const long Now = 1000L * Purse.Day + 5000;
        [Test] public void NobodyGetsStuckWithoutCoins()
        {
            var p = new Purse(3) { Coins = 40 }; Assert.AreEqual(0, p.Fee(0)); Assert.IsTrue(p.Can(0)); Assert.AreEqual(100, p.Pot(0)); Assert.AreEqual(0, p.Best); p.End(true, p.Pot(0), 0, Now); Assert.AreEqual(140, p.Coins); Assert.AreEqual(100, p.Fee(0)); Assert.AreEqual(200, p.Pot(0));
        }
        [Test] public void PlacesOpenWithTheLevelAndUnbuiltOnesNever()
        {
            var p = new Purse(3) { Coins = 900000 }; Assert.IsFalse(p.Open(1)); p.Xp = 200; Assert.IsTrue(p.Open(1)); Assert.IsFalse(p.Open(2)); p.Xp = 99000; Assert.IsTrue(p.Open(2)); for (int i = 3; i < Purse.Places.Length; i++) Assert.IsFalse(p.Open(i)); Assert.AreEqual(2, p.Best);
        }
        [Test] public void AWinPaysAndLevelsUpAndALossOnlyTeaches()
        {
            var p = new Purse(3) { Coins = 0, Xp = 190 }; var z = p.End(true, 200, 0, Now); Assert.AreEqual(30, z.Xp); Assert.AreEqual(Purse.LevelCoins, z.Bonus); Assert.AreEqual(1, z.Opened); Assert.AreEqual(700, p.Coins); Assert.AreEqual(0, z.Bag); Assert.AreEqual(0, p.Left(0, Now), "the first bag opens at once"); Assert.AreEqual(1, p.Streak);
            z = p.End(false, 200, 0, Now); Assert.AreEqual(0, z.Coins); Assert.AreEqual(8, z.Xp); Assert.AreEqual(-1, z.Bag); Assert.AreEqual(0, p.Streak);
        }
        [Test] public void BagsWaitAndFillUpAndCanBeHurried()
        {
            var p = new Purse(3) { Coins = 1000 }; for (int i = 0; i < 4; i++) Assert.IsFalse(p.End(true, 0, 0, Now).Full); Assert.IsTrue(p.End(true, 0, 0, Now).Full); Assert.AreEqual(1, p.BagsReady(Now)); Assert.AreEqual(3600, p.Left(1, Now)); Assert.AreEqual(0, p.Left(1, Now + 3600)); Assert.AreEqual(3600, p.Left(3, Now - 90000), "a clock that was turned back"); int had = p.Coins, ask = p.Hurry(1, Now); Assert.Greater(ask, 0);
            var f = p.Unpack(1, Now); Assert.NotNull(f); Assert.AreEqual(had - ask + f.Coins, p.Coins); Assert.AreEqual(-1, p.Bag(1)); Assert.IsNull(p.Unpack(1, Now)); p.Coins = 0; Assert.IsNull(p.Unpack(2, Now), "not without coins"); Assert.AreEqual(0, p.Bag(2));
        }
        [Test] public void ACupBagBringsANewRacket() { var p = new Purse(3); var z = p.End(true, Purse.CupPrize, -1, Now, 2); Assert.AreEqual(2, z.Bag); var f = p.Unpack(z.Bag >= 0 ? 0 : 0, Now); Assert.GreaterOrEqual(f.New, 1); Assert.IsTrue(p.Has(f.New)); }
        [Test] public void RacketsAreBoughtAndUpgraded()
        {
            var p = new Purse(3) { Coins = 100000 }; Assert.IsFalse(p.BuyRacket(1), "level 2 is needed"); p.Xp = 100; Assert.IsTrue(p.BuyRacket(1)); Assert.AreEqual(1, p.Racket); Assert.IsFalse(p.BuyRacket(1)); Assert.IsFalse(p.Upgrade(1)); int guard = 0; while (!p.Upgradable(1) && guard++ < 200) p.Buy(0); float was = p.Mark(1, 0); Assert.IsTrue(p.Upgrade(1)); Assert.Greater(p.Mark(1, 0), was); Assert.AreEqual(2, p.Grade(1));
            guard = 0; while (p.Grade(1) < Purse.TopLevel && guard++ < 3000) { p.Coins = 99999; p.Buy(1); p.Upgrade(1); } Assert.AreEqual(Purse.TopLevel, p.Grade(1)); Assert.IsFalse(p.Upgradable(1)); Assert.AreEqual(0, p.Need(1));
        }
        [Test] public void EveryRacketStaysFair() { var plain = new Purse(1).Feel; Assert.AreEqual(0, plain.Pace, 1e-4f); Assert.AreEqual(0, plain.Aim, 1e-4f); Assert.AreEqual(0, plain.Ease, 1e-4f); Assert.AreEqual(0, plain.Safe, 1e-4f); var p = new Purse(1) { Coins = 99999999, Xp = 9000 }; for (int k = 1; k < Purse.Rackets.Length; k++) { Assert.IsTrue(p.BuyRacket(k)); var f = p.Feel; Assert.That(f.Pace, Is.InRange(-.02f, .08f)); Assert.That(f.Aim, Is.InRange(-.1f, .15f)); Assert.That(f.Ease, Is.InRange(-.03f, .08f)); Assert.That(f.Safe, Is.InRange(-.25f, .1f)); } }
        [Test] public void GiftsComeOncePerTime() { var p = new Purse(3) { Coins = 0 }; Assert.IsTrue(p.TakeFree(Now)); Assert.IsFalse(p.TakeFree(Now + 100)); Assert.IsTrue(p.TakeFree(Now + Purse.FreeEvery)); Assert.IsTrue(p.CanSpin(5)); int k = p.Spin(5); Assert.AreEqual(500 + Purse.Wheel[k], p.Coins); Assert.IsFalse(p.CanSpin(5)); Assert.AreEqual(-1, p.Spin(5)); Assert.IsTrue(p.CanSpin(6)); }
        [Test] public void TasksChangeEveryDay()
        {
            var p = new Purse(3) { Coins = 0 }; for (int i = 0; i < 3; i++) { var t = Purse.Tasks[p.Task(i, Now)]; Assert.IsFalse(p.Claim(i, Now)); bool told = false; for (int n = 0; n < t.count; n++) told = p.Count(t.deed, 1, Now); Assert.IsTrue(told); Assert.IsFalse(p.Count(t.deed, 1, Now), "told once"); Assert.IsTrue(p.Claim(i, Now)); Assert.IsFalse(p.Claim(i, Now)); }
            Assert.Greater(p.Coins, 0); Assert.AreEqual(0, p.Waiting(Now)); Assert.AreNotEqual(p.Task(0, Now), p.Task(0, Now + Purse.Day)); Assert.AreEqual(0, p.Done(0, Now + Purse.Day));
        }
        [Test] public void KeepsEverythingInOneLine()
        {
            var p = new Purse(9) { Coins = 70000, Xp = 1234 }; p.BuyRacket(1); p.BuyShirt(2); p.BuyTrail(1); p.End(true, 5, 1, Now); p.End(true, 5, 1, Now); p.Spin(7); p.TakeFree(Now); p.Buy(1); string s = p.Save(); var q = Purse.Load(s); Assert.AreEqual(s, q.Save()); Assert.IsTrue(q.HasShirt(2)); Assert.IsFalse(q.HasShirt(0)); Assert.AreEqual(1, q.Trail); Assert.AreEqual(p.Left(1, Now), q.Left(1, Now)); foreach (var bad in new[] { null, "", "x", "1;2;3", "2" + s.Substring(1), s.Replace("70000", "a") }) Assert.DoesNotThrow(() => Purse.Load(bad)); Assert.AreEqual(500, Purse.Load("rubbish").Coins);
        }
        [Test] public void AShortMatchEndsAfterTwoGames() { var s = new Score(true, 1, 2); for (int i = 0; i < 4; i++) s.Win(0); Assert.AreEqual(-1, s.Winner); for (int i = 0; i < 3; i++) s.Win(0); Assert.IsTrue(s.MatchPoint(0)); s.Win(0); Assert.AreEqual(0, s.Winner); }
        [Test] public void NumbersAreShort() { Assert.AreEqual("1,250", Purse.Money(1250)); Assert.AreEqual("250k", Purse.Money(250000)); Assert.AreEqual("1h 05m", Purse.Time(3900)); Assert.AreEqual("0:09", Purse.Time(9)); }
    }
}
