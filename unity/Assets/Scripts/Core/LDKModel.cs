using System;
using UnityEngine;

namespace LDK
{
    public enum UpgradeType { Power, Bounce, Control, Spin, Roll, Wind, Earnings }
    public enum ShotPhase { Ready, Swinging, Airborne, Bouncing, Rolling, Results }
    public enum TerrainSurface { Fairway, Rough, CartPath, Sand, Hardpan, Water }

    [Serializable]
    public sealed class LDKSave
    {
        public int schema = 3;
        public long coins = 320;
        public int bestYards;
        public long totalYards;
        public int swings;
        public int perfects;
        public int selectedWorld;
        public int interstitialCheckpoint;
        public int[] upgradeLevels = { 1, 1, 1, 1, 1, 1, 1 };
        public bool reducedMotion;
        public bool soundOn = true;
        public bool hapticsOn = true;
    }

    public static class LDKRules
    {
        public const int WorldCount = 9;
        public const int MaxUpgradeLevel = 15;
        public const float YardsPerUnit = 6f;
        public const float Gravity = 3.85f; // baseline arcade flight gravity, per Unity world unit
        public const float StrikeZoneHalfWidth = .0575f;
        public const int SwingsPerInterstitial = 3;
        public static readonly string[] UpgradeLabels = { "POWER", "BOUNCE", "CONTROL", "SPIN", "ROLL", "WIND", "EARNINGS" };
        public static readonly string[] WorldNames = { "SUNNY LINKS", "MEADOW RUN", "DESERT CANYON", "ROCKY RANGE", "CYPRESS COAST", "TROPIC LAUNCH", "SUMMIT SKY", "MOONLIT DUNES", "CRYSTAL KINGDOM" };
        // Total lifetime yards: all worlds can be reached through normal play, not a single impossible hit.
        public static readonly long[] WorldUnlockYards = { 0, 3500, 12000, 28000, 56000, 98000, 155000, 235000, 335000 };
        private static readonly int[] UpgradeBaseCost = { 110, 100, 100, 125, 110, 130, 115 };

        public static float ClampMeter(float progress) { return Mathf.Clamp01(progress); }
        public static float MeterAccuracy(float progress) { return Mathf.Clamp01(1f - Mathf.Abs(ClampMeter(progress) - .5f) * 2f); }
        public static bool Perfect(float progress) { return Mathf.Abs(ClampMeter(progress) - .5f) <= StrikeZoneHalfWidth; }
        public static int UpgradeCost(UpgradeType kind, int currentLevel)
        {
            if (currentLevel >= MaxUpgradeLevel) return 0;
            return Mathf.CeilToInt(UpgradeBaseCost[(int)kind] * Mathf.Pow(1.44f, Mathf.Max(0, currentLevel - 1)));
        }
        public static bool WorldUnlocked(int world, long totalYards)
        {
            return world >= 0 && world < WorldCount && totalYards >= WorldUnlockYards[world];
        }
        public static bool CanOfferInterstitial(int swings, int checkpoint)
        {
            return swings - checkpoint >= SwingsPerInterstitial;
        }
        public static int CoinReward(int yards, int earningsLevel, bool bounceBoost, bool record)
        {
            int basic = Mathf.Max(8, Mathf.RoundToInt(yards / 9f * (1f + .13f * (earningsLevel - 1))));
            return basic + (bounceBoost ? 35 : 0) + (record ? 55 : 0);
        }
        public static float IntendedCarryYards(float accuracy, int power, int spin, int world)
        {
            float worldFactor = 1f + .025f * Mathf.Min(world, 8);
            return (175f + 54f * (power - 1) + 4.2f * (power - 1) * (power - 1)) * (0.50f + .50f * accuracy) *
                   (1f + .017f * (spin - 1)) * worldFactor;
        }
        public static float LaunchLateral(float meterProgress, int control, int wind)
        {
            float miss = (ClampMeter(meterProgress) - .5f) * 2f;
            return miss * (Mathf.Max(.05f, .25f - .012f * (control - 1)) +
                   .025f / (1f + .2f * (wind - 1)));
        }
        public static void Sanitize(LDKSave save)
        {
            save.coins = Math.Max(0L, Math.Min(save.coins, 1000000000L));
            save.bestYards = Mathf.Clamp(save.bestYards, 0, 1000000);
            save.totalYards = Math.Max(0L, Math.Min(save.totalYards, 1000000000L));
            save.swings = Mathf.Clamp(save.swings, 0, 1000000000);
            save.perfects = Mathf.Clamp(save.perfects, 0, save.swings);
            save.selectedWorld = Mathf.Clamp(save.selectedWorld, 0, WorldCount - 1);
            if (!WorldUnlocked(save.selectedWorld, save.totalYards)) save.selectedWorld = 0;
            save.interstitialCheckpoint = Mathf.Clamp(save.interstitialCheckpoint, 0, save.swings);
            if (save.upgradeLevels == null || save.upgradeLevels.Length != UpgradeLabels.Length)
            {
                int[] revised = { 1, 1, 1, 1, 1, 1, 1 };
                if (save.upgradeLevels != null)
                    Array.Copy(save.upgradeLevels, revised, Math.Min(save.upgradeLevels.Length, revised.Length));
                save.upgradeLevels = revised;
            }
            for (int i = 0; i < save.upgradeLevels.Length; i++)
                save.upgradeLevels[i] = Mathf.Clamp(save.upgradeLevels[i], 1, MaxUpgradeLevel);
            save.schema = 3;
        }
    }
}
