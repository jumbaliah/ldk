using LDK;
using NUnit.Framework;

namespace LDK.Tests
{
    // Pins the v4.2.x rules so later passes change them on purpose, never by accident.
    public class LDKRulesTests
    {
        [Test]
        public void PerfectZone_IsCentredAndNarrow()
        {
            Assert.IsTrue(LDKRules.Perfect(.5f));
            Assert.IsTrue(LDKRules.Perfect(.5f + LDKRules.StrikeZoneHalfWidth * .99f));
            Assert.IsTrue(LDKRules.Perfect(.5f - LDKRules.StrikeZoneHalfWidth * .99f));
            Assert.IsFalse(LDKRules.Perfect(.6f));
            Assert.IsFalse(LDKRules.Perfect(.4f));
        }

        [Test]
        public void MeterAccuracy_PeaksAtCentreAndFallsToZeroAtEnds()
        {
            Assert.That(LDKRules.MeterAccuracy(.5f), Is.EqualTo(1f).Within(1e-5f));
            Assert.That(LDKRules.MeterAccuracy(0f), Is.EqualTo(0f).Within(1e-5f));
            Assert.That(LDKRules.MeterAccuracy(1f), Is.EqualTo(0f).Within(1e-5f));
            Assert.Greater(LDKRules.MeterAccuracy(.45f), LDKRules.MeterAccuracy(.3f));
            Assert.That(LDKRules.MeterAccuracy(-3f), Is.EqualTo(0f).Within(1e-5f), "meter input is clamped");
        }

        [Test]
        public void PerfectStrike_LaunchesStraight()
        {
            Assert.That(LDKRules.LaunchLateral(.5f, 1, 1), Is.EqualTo(0f).Within(1e-5f));
            Assert.Greater(LDKRules.LaunchLateral(1f, 1, 1), 0f);
            Assert.Less(LDKRules.LaunchLateral(0f, 1, 1), 0f);
        }

        [TestCase(UpgradeType.Power, 110, 159, 12593)]
        [TestCase(UpgradeType.Bounce, 100, 144, 11448)]
        [TestCase(UpgradeType.Control, 100, 144, 11448)]
        [TestCase(UpgradeType.Spin, 125, 180, 14310)]
        [TestCase(UpgradeType.Roll, 110, 159, 12593)]
        [TestCase(UpgradeType.Wind, 130, 188, 14882)]
        [TestCase(UpgradeType.Earnings, 115, 166, 13165)]
        public void UpgradeCost_FollowsTheCurve(UpgradeType kind, int level1, int level2, int level14)
        {
            Assert.That(LDKRules.UpgradeCost(kind, 1), Is.EqualTo(level1).Within(1));
            Assert.That(LDKRules.UpgradeCost(kind, 2), Is.EqualTo(level2).Within(1));
            Assert.That(LDKRules.UpgradeCost(kind, 14), Is.EqualTo(level14).Within(1));
            Assert.AreEqual(0, LDKRules.UpgradeCost(kind, LDKRules.MaxUpgradeLevel), "max level costs nothing");
            int last = 0;
            for (int level = 1; level < LDKRules.MaxUpgradeLevel; level++)
            {
                int cost = LDKRules.UpgradeCost(kind, level);
                Assert.GreaterOrEqual(cost, last, "costs never fall");
                last = cost;
            }
        }

        [Test]
        public void MaxingEveryUpgrade_CostsAbout294kCoins()
        {
            long total = 0;
            for (int kind = 0; kind < LDKRules.UpgradeLabels.Length; kind++)
                for (int level = 1; level < LDKRules.MaxUpgradeLevel; level++)
                    total += LDKRules.UpgradeCost((UpgradeType)kind, level);
            Assert.That(total, Is.EqualTo(294218L).Within(20L));
        }

        [Test]
        public void CoinReward_HasFloorAndBonuses()
        {
            Assert.AreEqual(8, LDKRules.CoinReward(0, 1, false, false), "minimum payout");
            int plain = LDKRules.CoinReward(380, 1, false, false);
            Assert.AreEqual(plain + 35, LDKRules.CoinReward(380, 1, true, false), "boosted bounce bonus");
            Assert.AreEqual(plain + 55, LDKRules.CoinReward(380, 1, false, true), "record bonus");
            Assert.AreEqual(132, LDKRules.CoinReward(380, 1, true, true));
            Assert.Greater(LDKRules.CoinReward(1000, 5, false, false), LDKRules.CoinReward(1000, 1, false, false));
        }

        [Test]
        public void IntendedCarry_StarterAndCeiling()
        {
            Assert.That(LDKRules.IntendedCarryYards(1f, 1, 1, 0), Is.EqualTo(175f).Within(.01f));
            Assert.That(LDKRules.IntendedCarryYards(.5f, 1, 1, 0), Is.EqualTo(131.25f).Within(.01f));
            Assert.That(LDKRules.IntendedCarryYards(1f, 15, 15, 8), Is.EqualTo(2606.04f).Within(.5f));
        }

        [Test]
        public void Worlds_UnlockExactlyAtTheirLifetimeYards()
        {
            for (int w = 0; w < LDKRules.WorldCount; w++)
            {
                Assert.IsTrue(LDKRules.WorldUnlocked(w, LDKRules.WorldUnlockYards[w]), "unlocks at threshold " + w);
                if (w > 0) Assert.IsFalse(LDKRules.WorldUnlocked(w, LDKRules.WorldUnlockYards[w] - 1), "locked below " + w);
            }
            Assert.IsFalse(LDKRules.WorldUnlocked(-1, long.MaxValue));
            Assert.IsFalse(LDKRules.WorldUnlocked(LDKRules.WorldCount, long.MaxValue));
        }

        // The old 3-swing cadence is still the rule in v4.2.x. Pass 4 replaces it with the new
        // ad policy; update this test then, deliberately.
        [Test]
        public void Interstitial_CurrentThreeSwingRule_NeverStacks()
        {
            Assert.IsFalse(LDKRules.CanOfferInterstitial(2, 0));
            Assert.IsTrue(LDKRules.CanOfferInterstitial(3, 0));
            Assert.IsFalse(LDKRules.CanOfferInterstitial(4, 3));
            Assert.IsTrue(LDKRules.CanOfferInterstitial(100, 0), "missed opportunities do not stack: one offer, then the checkpoint moves");
        }

        [Test]
        public void Sanitize_ClampsTamperedOrDamagedSaves()
        {
            LDKSave save = new LDKSave
            {
                schema = 7,
                coins = -50,
                bestYards = -1,
                totalYards = 10,
                swings = 3,
                perfects = 9,
                selectedWorld = 5,
                interstitialCheckpoint = 99,
                upgradeLevels = new[] { 0, 99, 4 }
            };
            LDKRules.Sanitize(save);
            Assert.AreEqual(3, save.schema);
            Assert.AreEqual(0L, save.coins, "never negative coins");
            Assert.AreEqual(0, save.bestYards);
            Assert.AreEqual(3, save.perfects, "perfects never exceed swings");
            Assert.AreEqual(0, save.selectedWorld, "a locked world falls back to the first");
            Assert.AreEqual(3, save.interstitialCheckpoint, "checkpoint never ahead of swings");
            Assert.AreEqual(LDKRules.UpgradeLabels.Length, save.upgradeLevels.Length, "array repaired to 7 upgrades");
            Assert.AreEqual(1, save.upgradeLevels[0]);
            Assert.AreEqual(LDKRules.MaxUpgradeLevel, save.upgradeLevels[1]);
            Assert.AreEqual(4, save.upgradeLevels[2], "existing levels kept");
            Assert.AreEqual(1, save.upgradeLevels[6]);

            LDKSave rich = new LDKSave { coins = 5000000000L, totalYards = 5000000000L };
            LDKRules.Sanitize(rich);
            Assert.AreEqual(1000000000L, rich.coins);
            Assert.AreEqual(1000000000L, rich.totalYards);
        }
    }
}
