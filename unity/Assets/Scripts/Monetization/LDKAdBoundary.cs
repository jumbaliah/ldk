using UnityEngine;

namespace LDK
{
    // AdMob/consent SDK is intentionally NOT installed. These are public config fields, not secrets.
    // A live ad gateway must be supplied and receipt/callback-verified before ads or rewards are enabled.
    [System.Serializable]
    public sealed class LDKPublicConfig
    {
        public bool adsEnabled = false;
        public bool rewardedEnabled = false;
        public string iosAppId = "";
        public string androidAppId = "";
        public string iosInterstitialId = "";
        public string androidInterstitialId = "";
        public string iosRewardedId = "";
        public string androidRewardedId = "";
        public string supportEmail = "";
        public string privacyUrl = "";
        public string termsUrl = "";
    }
    public sealed class LDKAdBoundary
    {
        public readonly LDKPublicConfig Config;
        public LDKAdBoundary()
        {
            TextAsset asset = Resources.Load<TextAsset>("LDKPublicConfig");
            Config = asset != null ? JsonUtility.FromJson<LDKPublicConfig>(asset.text) : new LDKPublicConfig();
        }
        public bool TryShowInterstitial()
        {
            // SDK absent; no false impressions. Return false and continue game immediately.
            return false;
        }
        public bool CanShowRewardedUpgrade() { return false; }
        public bool TryShowRewardedUpgrade() { return false; }
    }
}
