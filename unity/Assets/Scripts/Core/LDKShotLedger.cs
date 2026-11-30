using System;

namespace LDK
{
    // Applies one finished shot to the save exactly once. LDKGame calls Reset when a swing
    // starts and TryRecord when the shot is done; any further TryRecord for the same shot
    // returns false and changes nothing, so replays, pauses and fast-forward never pay twice.
    // Moved out of LDKGame.FinishShot in v4.2.1 so EditMode tests can pin the rule.
    public sealed class LDKShotLedger
    {
        public bool Recorded { get; private set; }

        public void Reset() { Recorded = false; }

        public bool TryRecord(LDKSave state, int yards, bool boostUsed, bool perfectStrike,
            out int reward, out bool freshBest)
        {
            reward = 0;
            freshBest = false;
            if (Recorded || state == null) return false;
            Recorded = true;
            freshBest = yards > state.bestYards;
            reward = LDKRules.CoinReward(yards, state.upgradeLevels[(int)UpgradeType.Earnings], boostUsed, freshBest);
            state.coins = Math.Min(1000000000L, state.coins + reward);
            state.swings++;
            state.totalYards += yards;
            if (perfectStrike) state.perfects++;
            if (freshBest) state.bestYards = yards;
            return true;
        }
    }
}
