using LDK;
using NUnit.Framework;

namespace LDK.Tests
{
    // Pins the v4.2.x flight so the pass 2 retune (scale, 8-20 s flights, 150 -> 7,500+ yd)
    // shows up here as a deliberate change. Values match the independent Python model in the audit.
    public class LDKFlightTests
    {
        private const float Dt = 1f / 60f;
        private const int MaxSteps = 6000; // 100 s at 60 Hz, far beyond the 45 s safety cap

        private static LDKFlight Fly(int level, float accuracy, bool boost, int world, out int steps)
        {
            float carry = LDKRules.IntendedCarryYards(accuracy, level, level, world);
            LDKFlight flight = new LDKFlight(carry, 0f, world, level, level, level);
            steps = 0;
            while (!flight.Done && steps < MaxSteps)
            {
                if (boost && flight.LandingWindow) flight.TryArmBounce();
                flight.Step(Dt);
                steps++;
            }
            return flight;
        }

        [TestCase(1, 1f, true, 0, 380, 173, 8.87f)]
        [TestCase(1, 1f, false, 0, 244, 173, 6.47f)]
        [TestCase(1, .5f, false, 0, 160, 129, 4.90f)]
        [TestCase(5, 1f, true, 0, 1133, 490, 16.77f)]
        [TestCase(10, 1f, true, 0, 2750, 1154, 28.40f)]
        [TestCase(15, 1f, true, 0, 5195, 2172, 37.47f)]
        [TestCase(15, 1f, true, 8, 6112, 2603, 41.17f)]
        public void Shot_MatchesPinnedDistanceCarryAndTime(int level, float accuracy, bool boost, int world,
            int distance, int carry, float seconds)
        {
            int steps;
            LDKFlight flight = Fly(level, accuracy, boost, world, out steps);
            Assert.IsTrue(flight.Done, "shot finished");
            Assert.That(flight.DistanceYards, Is.EqualTo(distance).Within(1).Percent);
            Assert.That(flight.CarryYards, Is.EqualTo(carry).Within(1).Percent);
            Assert.That(flight.Seconds, Is.EqualTo(seconds).Within(.1f));
        }

        // Audit finding 5: from about level 12 the shot is still rolling when the safety
        // timeout ends it. Pass 2 must make every shot stop on its own and then flip this test.
        [Test]
        public void TopEndShot_CurrentlyEndsOnSafetyTimeout_Pass2MustChangeThis()
        {
            int steps;
            LDKFlight flight = Fly(15, 1f, true, 0, out steps);
            Assert.IsTrue(flight.Done);
            Assert.Greater(flight.Velocity.magnitude, .75f, "still moving when the timeout fired");
        }

        [Test]
        public void EveryShot_FinishesWithConsistentDistances()
        {
            for (int world = 0; world < LDKRules.WorldCount; world++)
            for (int level = 1; level <= LDKRules.MaxUpgradeLevel; level += 2)
            for (int boostOn = 0; boostOn < 2; boostOn++)
            {
                string label = "world " + world + " level " + level + " boost " + boostOn;
                float carry = LDKRules.IntendedCarryYards(.8f, level, level, world);
                LDKFlight flight = new LDKFlight(carry, 0f, world, level, level, level);
                int prior = 0, arms = 0;
                for (int step = 0; step < MaxSteps && !flight.Done; step++)
                {
                    if (boostOn == 1 && flight.LandingWindow && flight.TryArmBounce()) arms++;
                    flight.Step(Dt);
                    Assert.GreaterOrEqual(flight.DistanceYards, prior, "distance never goes backwards, " + label);
                    prior = flight.DistanceYards;
                }
                Assert.IsTrue(flight.Done, "finished, " + label);
                Assert.LessOrEqual(flight.Seconds, 45f + Dt, "inside the safety cap, " + label);
                Assert.GreaterOrEqual(flight.DistanceYards, flight.CarryYards, "total includes carry, " + label);
                Assert.AreEqual(flight.DistanceYards - flight.CarryYards, flight.RollYards, "roll = total - carry, " + label);
                Assert.LessOrEqual(arms, 1, "one boost per shot, " + label);
                Assert.AreEqual(arms == 1, flight.BoostUsed, "boost used only when armed, " + label);
                Assert.IsFalse(flight.TryArmBounce(), "no boost after the shot, " + label);
            }
        }

        [Test]
        public void SameInputs_GiveTheSameShot()
        {
            int a, b;
            LDKFlight first = Fly(7, .9f, true, 3, out a);
            LDKFlight second = Fly(7, .9f, true, 3, out b);
            Assert.AreEqual(a, b);
            Assert.AreEqual(first.DistanceYards, second.DistanceYards);
            Assert.AreEqual(first.CarryYards, second.CarryYards);
            Assert.AreEqual(first.Position.x, second.Position.x);
            Assert.AreEqual(first.Position.z, second.Position.z);
        }

        [Test]
        public void Terrain_IsFiniteRepeatableAndHasTheWaterBand()
        {
            for (int world = 0; world < LDKRules.WorldCount; world++)
                for (int i = 0; i < 200; i++)
                {
                    float x = (i - 100) * .37f, z = i * 41.5f;
                    float h = LDKTerrainMath.Height(x, z, world);
                    Assert.IsFalse(float.IsNaN(h) || float.IsInfinity(h));
                    Assert.AreEqual(h, LDKTerrainMath.Height(x, z, world));
                }
            Assert.AreEqual(TerrainSurface.Water, LDKTerrainMath.Surface(30f, 160f, 0));
            Assert.AreNotEqual(TerrainSurface.Water, LDKTerrainMath.Surface(0f, 160f, 0));
            Assert.AreEqual(TerrainSurface.Hardpan, LDKTerrainMath.Surface(0f, 50f, 2));
        }
    }
}
