using LDK;
using NUnit.Framework;

namespace LDK.Tests
{
    public class LDKShotLedgerTests
    {
        [Test]
        public void FinishedShot_IsPaidExactlyOnce()
        {
            LDKSave save = new LDKSave { coins = 100, bestYards = 500 };
            LDKShotLedger ledger = new LDKShotLedger();
            int reward; bool best;

            Assert.IsTrue(ledger.TryRecord(save, 380, false, false, out reward, out best));
            Assert.IsFalse(best);
            Assert.AreEqual(LDKRules.CoinReward(380, 1, false, false), reward);
            Assert.AreEqual(100L + reward, save.coins);
            Assert.AreEqual(1, save.swings);
            Assert.AreEqual(380L, save.totalYards);
            Assert.IsTrue(ledger.Recorded);

            long coinsAfter = save.coins;
            Assert.IsFalse(ledger.TryRecord(save, 380, false, false, out reward, out best), "second call for the same shot");
            Assert.AreEqual(0, reward);
            Assert.AreEqual(coinsAfter, save.coins, "no second payout");
            Assert.AreEqual(1, save.swings);
            Assert.AreEqual(380L, save.totalYards);
        }

        [Test]
        public void Reset_AllowsTheNextShot()
        {
            LDKSave save = new LDKSave();
            LDKShotLedger ledger = new LDKShotLedger();
            int reward; bool best;
            ledger.TryRecord(save, 200, false, false, out reward, out best);
            ledger.Reset();
            Assert.IsFalse(ledger.Recorded);
            Assert.IsTrue(ledger.TryRecord(save, 250, false, false, out reward, out best));
            Assert.AreEqual(2, save.swings);
            Assert.AreEqual(450L, save.totalYards);
        }

        [Test]
        public void NewBest_UpdatesRecordAndPaysBonus()
        {
            LDKSave save = new LDKSave { bestYards = 300 };
            LDKShotLedger ledger = new LDKShotLedger();
            int reward; bool best;
            ledger.TryRecord(save, 301, true, true, out reward, out best);
            Assert.IsTrue(best);
            Assert.AreEqual(301, save.bestYards);
            Assert.AreEqual(1, save.perfects);
            Assert.AreEqual(LDKRules.CoinReward(301, 1, true, true), reward);

            ledger.Reset();
            ledger.TryRecord(save, 301, false, false, out reward, out best);
            Assert.IsFalse(best, "equalling the record is not a new best");
            Assert.AreEqual(1, save.perfects, "only perfect strikes count");
        }

        [Test]
        public void Coins_AreCappedAtOneBillion()
        {
            LDKSave save = new LDKSave { coins = 999999990L };
            LDKShotLedger ledger = new LDKShotLedger();
            int reward; bool best;
            ledger.TryRecord(save, 5000, true, true, out reward, out best);
            Assert.AreEqual(1000000000L, save.coins);
        }
    }
}
