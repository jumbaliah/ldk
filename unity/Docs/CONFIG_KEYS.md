# Unity config & future keys

Unity does not automatically read Expo's `.env` or use `EXPO_PUBLIC_` variables.

For this new standalone Unity app, **PUBLIC identifiers** are placeholder fields in:

`Assets/Resources/LDKPublicConfig.json`

Fields:
- `adsEnabled`: false (do not change until a real SDK and consent logic exist)
- `rewardedEnabled`: false
- `iosAppId`, `androidAppId`: AdMob application IDs
- `iosInterstitialId`, `androidInterstitialId`: regular placements
- `iosRewardedId`, `androidRewardedId`: opt-in upgrade placements
- `supportEmail`, `privacyUrl`, `termsUrl`: public support/compliance endpoints

**No secrets in Assets/Resources.** Everything in Resources is shipped inside the app. Real API/server secrets must stay on a backend or CI credential store and must not be committed to the Unity project.

Ad placement policy (not operational): 1 opportunity per 3 completed shots, no ad during flight, no stored backlog when offline, no forced artificial delay; optional rewarded upgrades only after the real SDK reward event. Aim for short skippable interstitials when supported by the network; duration cannot be guaranteed or dictated by app code.

For Ads implementation, plan the native AdMob Unity plugin, GDPR/US state consent mechanisms, ATT prompts if applicable, store privacy disclosures and safe test-ad units before enabling production ads. SDK selection/version is intentionally deferred until credentials and provider setup are available, avoiding premature plugin lock-in.

For payments, cloud identity or analytics, add separate adapters. No Supabase or Firebase project required for this offline gameplay prototype.
