/**
 * Ad placement contract — deliberately disabled until a real production SDK,
 * network account, consent/privacy controls, and iOS/Android device validation exist.
 * Never synthesize impressions, reward players without a verified SDK callback,
 * or force users through a fake timer.
 */
export const AD_POLICY = {
  completedSwingsPerInterstitial: 3,
  regularSkipGoalSeconds: 5,
  highEngagementAdsEnabled: false,
  rewardedUpgradeIsOptIn: true,
} as const;

export function shouldOfferInterstitial(completedSwings:number, lastCheckedAtSwings:number):boolean {
  if(!Number.isFinite(completedSwings)||!Number.isFinite(lastCheckedAtSwings))return false;
  return completedSwings-lastCheckedAtSwings>=AD_POLICY.completedSwingsPerInterstitial;
}
export interface AdGateway {
  tryShowInterstitial():Promise<boolean>;
  isRewardedReady():boolean;
  showRewardedUpgrade():Promise<boolean>;
}
// SDK not yet installed: no fake advertisements and no unearned upgrades.
export const adGateway:AdGateway={
  tryShowInterstitial:async()=>false,
  isRewardedReady:()=>false,
  showRewardedUpgrade:async()=>false,
};
