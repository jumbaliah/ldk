import AsyncStorage from '@react-native-async-storage/async-storage';
import { LinearGradient } from 'expo-linear-gradient';
import { StatusBar } from 'expo-status-bar';
import { adGateway, shouldOfferInterstitial } from './src/ads/adPolicy';
import React, { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import {
  Alert, Animated, Easing, Image, ImageBackground, Linking, Modal, Share, SafeAreaView, ScrollView,
  StyleSheet, Text, TouchableOpacity, useWindowDimensions, View,
} from 'react-native';

// ─── Types ────────────────────────────────────────────────────────────────────
type Screen = 'splash'|'home'|'play'|'results'|'upgrades'|'worlds'|'locker'|'store'|'settings'|'about'|'friends'|'challenges';
type UpgradeKey = 'power'|'bounce'|'control'|'spin'|'roll'|'wind'|'earnings';

type Upgrade = { key: UpgradeKey; label: string; desc: string; level: number; max: number; baseCost: number; color: string };
type World = {
  id: string; name: string; subtitle: string; unlockDist: number; traits: string[]; accent: string;
  skyTop: string; skyBot: string; fairwayA: string; fairwayB: string;
  windMult: number; rollMult: number; carryMult: number; riskReward: number; emoji: string; description: string;
};
type LockerItem = {
  id: string; type: 'Driver'|'Ball'|'Trail'|'Impact'; name: string; rarity: 'common'|'rare'|'epic'|'legendary';
  cost: number; birdies?: number; premium?: boolean; powerBonus?: number; rollBonus?: number; accuracyBonus?: number; reactive?: boolean;
};
type ShotResult = {
  dist: number; carry: number; roll: number; coins: number;
  strikeLabel: string; kind: 'perfect'|'good'|'hook'|'slice'|'solid';
  isRecord: boolean; bonuses: { text: string; coins: number; color: string }[]; worldName: string;
};
type FlightState = {
  active: boolean; kind: ShotResult['kind']; curve: number;
  carry: number; roll: number; dist: number;
};
type DailyChallengeState = { date: string; yardsDriven: number; perfectStrikes: number; shotsPlayed: number; prizeCollected: boolean };
type RecentShot = { id: string; date: string; dist: number; carry: number; roll: number; kind: ShotResult['kind']; worldName: string; coins: number };
type FriendEntry = { id: string; name: string; bestDist: number; emoji: string };
type GameState = {
  coins: number; birdies: number; bestDist: number; shots: number; selectedWorld: number; totalYards: number; adCheckpointShots: number;
  upgrades: Record<UpgradeKey, number>; unlockedLocker: string[];
  equipped: Record<'Driver'|'Ball'|'Trail'|'Impact', string>;
  stats: { perfects: number; greenHits: number; cupDrops: number; cartBoosts: number };
  dailyGiftLastClaimed: number; dailyChallenge: DailyChallengeState; friends: FriendEntry[]; recentShots: RecentShot[];
};

// ─── Tokens ───────────────────────────────────────────────────────────────────
const C = {
  bgDeep:'#091A32', bgPanel:'#112B47', bgCard:'#173755', bgElev:'#1A4060', bgElev2:'#22516E',
  border:'rgba(255,255,255,0.10)', borderSt:'rgba(255,255,255,0.22)',
  accent:'#4DE57A', accent2:'#27CB6C', gold:'#FFD256', gold2:'#E7B83E',
  danger:'#FF745B', orange:'#FFA64D', blue:'#6BCCFF', magenta:'#BA8BFF', birdie:'#D49AFF',
  text:'#FFFFFF', muted:'#D4E5F3', dim:'#92B5CE',
};

const RARITY_BORDER: Record<string,string> = { common:'rgba(255,255,255,0.08)', rare:'#4DA3FF', epic:'#B96CFF', legendary:'#FFC857' };
const money = (n:number) => n.toLocaleString('en-US');
const clamp = (n:number,lo:number,hi:number) => Math.max(lo,Math.min(hi,n));
const todayStr = () => { const d=new Date(); return `${d.getFullYear()}-${String(d.getMonth()+1).padStart(2,'0')}-${String(d.getDate()).padStart(2,'0')}`; };
const GIFT_MS = 8*3600*1000;
const DAILY_YARD_GOAL = 1500; const DAILY_SHOTS_GOAL = 5; const DAILY_PERFECTS_GOAL = 3;
const STORAGE_KEY = 'ldk-v16-state'; // Retain key to preserve prior installs' saves.
const BUILD_VERSION = '1.9.1-sdk57-flight-pass';
const SUPPORT_EMAIL = process.env.EXPO_PUBLIC_SUPPORT_EMAIL || 'support@golfdock.app';
const PRIVACY_URL = process.env.EXPO_PUBLIC_PRIVACY_URL || 'https://golfdock.app/privacy';
const TERMS_URL = process.env.EXPO_PUBLIC_TERMS_URL || 'https://golfdock.app/terms';
const openLink = (url:string) => Linking.openURL(url).catch(()=>Alert.alert('Cannot open link',url));
const sendFeedback = () => {
  const s = encodeURIComponent('Long Drive King App Store RC Feedback');
  const b = encodeURIComponent('What did you like?\n\nWhat felt off?\n\nWhat would bring you back?\n\nDevice notes:');
  openLink(`mailto:${SUPPORT_EMAIL}?subject=${s}&body=${b}`);
};
const showLaunchLocked = (label:string) => Alert.alert('Coming after launch', `${label} is disabled in this App Store build. No real-money purchases are active yet.`);

// ─── Static Data ──────────────────────────────────────────────────────────────
const WORLDS: World[] = [
  { id:'backyard', name:'SUNNY LINKS',      subtitle:'World 1 · tee it high',  unlockDist:0,    traits:['Low wind','Balanced carry','Friendly rollout','First world'], accent:C.accent,  skyTop:'#72C4FF', skyBot:'#B8E4FF', fairwayA:'#5EC472', fairwayB:'#71E080', windMult:0.4, rollMult:1.0, carryMult:1.0, riskReward:1.0, emoji:'☀️', description:'The new main World 1 look — bright fairways, dramatic hills, and a clean behind-the-player tee view built for Long Drive King.' },
  { id:'muni',     name:'MUNI MEADOWS',     subtitle:'Public-course chaos',   unlockDist:1200,  traits:['Some rough','Light wind','Cart paths everywhere'],           accent:'#75E37B', skyTop:'#7BC7FF', skyBot:'#C9EFFF', fairwayA:'#5EC472', fairwayB:'#71E080', windMult:0.7, rollMult:1.1, carryMult:1.0, riskReward:1.1, emoji:'⛳', description:'Busy public course. Cart paths bounce your ball anywhere and light wind keeps things interesting.' },
  { id:'desert',   name:'DESERT CANYON',    subtitle:'Hardpan rollouts',      unlockDist:6000,  traits:['Hardpan boost','Dry bounce','Big roll','Dusty air'],         accent:C.gold,    skyTop:'#F97B3A', skyBot:'#FFCE88', fairwayA:'#C4935A', fairwayB:'#D4A870', windMult:0.9, rollMult:1.7, carryMult:0.95,riskReward:1.3, emoji:'🌵', description:'Bone-dry hardpan sends your ball rolling forever. Big strikes earn the longest desert rollouts.' },
  { id:'rocky',    name:'ROCKY PEAK RANGE', subtitle:'Altitude bombs',        unlockDist:16000, traits:['Altitude boost','Thin air carry','Strong crosswind','Pines'], accent:C.blue,    skyTop:'#7FA9D6', skyBot:'#A3C1DA', fairwayA:'#4A8C55', fairwayB:'#5EA867', windMult:1.4, rollMult:0.85,carryMult:1.22,riskReward:1.4, emoji:'⛰️', description:'Thin mountain air lets you carry massive distances. Unpredictable crosswinds demand accuracy.' },
  { id:'cypress',  name:'CYPRESS COAST',    subtitle:'Cliffs & ocean wind',   unlockDist:32000, traits:['Ocean wind','Carry boost','Coastal views'],            accent:'#5BC4F5', skyTop:'#6BB8FF', skyBot:'#BFE3FF', fairwayA:'#4A9A56', fairwayB:'#5DC268', windMult:1.6, rollMult:1.0, carryMult:1.08,riskReward:1.5, emoji:'🌊', description:'Dramatic cliffside holes. Coastal winds change launch distance in a bright seaside setting.' },
  { id:'island',   name:'ISLAND GREENS',    subtitle:'Water everywhere',      unlockDist:56000, traits:['Island winds','Soft roll','Tropical views'],         accent:C.accent,  skyTop:'#FFB07A', skyBot:'#FFE0C2', fairwayA:'#3DA852', fairwayB:'#52C96B', windMult:1.2, rollMult:0.7, carryMult:1.05,riskReward:1.8, emoji:'🏝️', description:'Tropical scenery and slower landings emphasize powerful carry.' },
  { id:'georgia',  name:'GEORGIA PINES',    subtitle:'Major-style pressure',  unlockDist:82000, traits:['Tall pines','Soft fairways','Fast greens','Major pressure'],  accent:C.gold,    skyTop:'#9ED7FF', skyBot:'#C8EEFF', fairwayA:'#3C9448', fairwayB:'#50B85C', windMult:0.8, rollMult:1.1, carryMult:1.0, riskReward:1.6, emoji:'🌲', description:'Tall pines frame a course with softened landings and strong reward for precision.' },
  { id:'links',    name:'OLD LINKS',        subtitle:'Classic seaside golf',  unlockDist:120000, traits:['Heavy wind','Rolling fairways','Deep bunkers','Hard run-out'], accent:C.muted,   skyTop:'#A3B7C9', skyBot:'#C2D4E0', fairwayA:'#7EA87A', fairwayB:'#94C290', windMult:2.0, rollMult:1.4, carryMult:0.88,riskReward:1.7, emoji:'🏴󠁧󠁢󠁳󠁣󠁴󠁿', description:'Howling sea winds and hard fairways change the carry-roll tradeoff.' },
  { id:'moon',     name:'MOON RANGE',       subtitle:'Zero-gravity drives',   unlockDist:175000, traits:['Low gravity','Crater bounce','No wind','Max carry'],          accent:C.magenta, skyTop:'#0D1230', skyBot:'#222950', fairwayA:'#2E6E55', fairwayB:'#3B8A6B', windMult:0.1, rollMult:2.5, carryMult:1.8, riskReward:2.0, emoji:'🌙', description:'Low lunar gravity = insane carry. Craters create wild bounces. No wind — pure physics.' },
];

const UPGRADE_INFO: Omit<Upgrade,'level'>[] = [
  { key:'power',    label:'POWER',    desc:'Carry distance per shot',    max:15, baseCost:50,  color:C.orange  },
  { key:'bounce',   label:'BOUNCE',   desc:'Cart path & hard surface',   max:15, baseCost:45,  color:C.blue    },
  { key:'control',  label:'CONTROL',  desc:'Perfect zone width',         max:15, baseCost:55,  color:C.accent  },
  { key:'spin',     label:'SPIN',     desc:'Green grab & recovery',      max:15, baseCost:48,  color:C.magenta },
  { key:'roll',     label:'ROLL',     desc:'Fairway roll distance',      max:15, baseCost:42,  color:'#5CE8FF' },
  { key:'wind',     label:'WIND',     desc:'Wind resistance & stability',max:15, baseCost:58,  color:'#A3C4FF' },
  { key:'earnings', label:'EARNINGS', desc:'Coins per yard driven',      max:15, baseCost:60,  color:C.gold    },
];
// Casual-friendly upgrade curve; prices are deterministic and never depend on ad state.
const upgCost = (u:Omit<Upgrade,'level'>, lvl:number) => Math.round(u.baseCost * Math.pow(1.43, lvl-1));

const LOCKER_ITEMS: LockerItem[] = [
  // Drivers
  { id:'starter-driver', type:'Driver', name:'Range Starter',   rarity:'common',    cost:0 },
  { id:'titan-driver',   type:'Driver', name:'Titan Forged',    rarity:'rare',      cost:800,  powerBonus:8 },
  { id:'king-driver',    type:'Driver', name:'Kingmaker',       rarity:'epic',      cost:2800, powerBonus:18, accuracyBonus:5 },
  { id:'volt-driver',    type:'Driver', name:'Volt Strike',     rarity:'legendary', cost:0, birdies:280, powerBonus:28, accuracyBonus:8, reactive:true },
  { id:'founder-driver', type:'Driver', name:'Founder Driver',  rarity:'legendary', cost:0, premium:true, powerBonus:22 },
  // Balls
  { id:'white-ball',   type:'Ball', name:'Classic Pearl',         rarity:'common',    cost:0 },
  { id:'neon-ball',    type:'Ball', name:'Neon Glow',      rarity:'rare',      cost:500,  rollBonus:10 },
  { id:'gold-ball',    type:'Ball', name:'Gold Foil',      rarity:'epic',      cost:1800, rollBonus:18, powerBonus:5 },
  { id:'plasma-ball',  type:'Ball', name:'Plasma Core',    rarity:'legendary', cost:0, birdies:180, rollBonus:28, reactive:true },
  { id:'skull-ball',   type:'Ball', name:'Skull Bomb',     rarity:'epic',      cost:0, birdies:120, powerBonus:12 },
  // Trails
  { id:'green-trail',   type:'Trail', name:'Electric Green',  rarity:'common',    cost:0 },
  { id:'gold-trail',    type:'Trail', name:'Gold Comet',      rarity:'epic',      cost:1500 },
  { id:'rainbow-trail', type:'Trail', name:'Spectrum Blast',  rarity:'legendary', cost:0, birdies:350, reactive:true },
  { id:'inferno-trail', type:'Trail', name:'Inferno',         rarity:'epic',      cost:0, birdies:200, reactive:true },
  { id:'void-trail',    type:'Trail', name:'Dark Void',       rarity:'legendary', cost:0, birdies:420, reactive:true },
  // Impacts
  { id:'clean-impact',   type:'Impact', name:'Clean Burst',     rarity:'common',    cost:0 },
  { id:'thunder-impact', type:'Impact', name:'Thunder Strike',  rarity:'rare',      cost:1200 },
  { id:'nuke-impact',    type:'Impact', name:'Nuke Blast',      rarity:'legendary', cost:0, birdies:300, reactive:true },
  { id:'crystal-impact', type:'Impact', name:'Crystal Shatter', rarity:'epic',      cost:0, birdies:150, reactive:true },
];

const lockerName = (id:string) => LOCKER_ITEMS.find(i=>i.id===id)?.name || 'Stock';
const getTrailColor = (id:string, kind?:ShotResult['kind']) => {
  if (id==='gold-trail') return 'rgba(245,200,66,0.86)';
  if (id==='rainbow-trail') return 'rgba(185,108,255,0.88)';
  if (id==='inferno-trail') return 'rgba(255,156,58,0.88)';
  if (id==='void-trail') return 'rgba(170,180,255,0.76)';
  if (kind==='perfect') return 'rgba(78,224,115,0.86)';
  if (kind==='hook'||kind==='slice') return 'rgba(255,156,58,0.76)';
  return 'rgba(245,241,232,0.64)';
};
const getBallColor = (id:string) => {
  if (id==='neon-ball') return '#9BFF74';
  if (id==='gold-ball') return C.gold;
  if (id==='plasma-ball') return '#D06CFF';
  if (id==='skull-ball') return '#F5F1E8';
  return C.text;
};
const getImpactColor = (id:string) => {
  if (id==='thunder-impact') return C.blue;
  if (id==='nuke-impact') return C.gold;
  if (id==='crystal-impact') return '#9CEBFF';
  return C.accent;
};
const upgradeImpact = (key:UpgradeKey, level:number) => {
  const next = level + 1;
  const copy:Record<UpgradeKey,string> = {
    power:`+22 base carry at Lv ${next}`,
    bounce:`+12 bounce power at Lv ${next}`,
    control:`wider rip zone at Lv ${next}`,
    spin:`+3 carry and better greens at Lv ${next}`,
    roll:`+18 fairway roll at Lv ${next}`,
    wind:`less side drift at Lv ${next}`,
    earnings:`+8% coin multiplier at Lv ${next}`,
  };
  return copy[key];
};

const DEFAULT_FRIENDS: FriendEntry[] = [
  { id:'b1', name:'DriveLord99',  bestDist:487, emoji:'😤' },
  { id:'b2', name:'GolfPunk',     bestDist:412, emoji:'🤙' },
  { id:'b3', name:'BigSwing',     bestDist:356, emoji:'🏌️' },
  { id:'b4', name:'FairwayKing',  bestDist:298, emoji:'👑' },
];

const DEFAULT: GameState = {
  coins:320, birdies:0, bestDist:0, shots:0, selectedWorld:0, totalYards:0, adCheckpointShots:0,
  upgrades:{ power:1, bounce:1, control:1, spin:1, roll:1, wind:1, earnings:1 },
  unlockedLocker:['starter-driver','white-ball','green-trail','clean-impact'],
  equipped:{ Driver:'starter-driver', Ball:'white-ball', Trail:'green-trail', Impact:'clean-impact' },
  stats:{ perfects:0, greenHits:0, cupDrops:0, cartBoosts:0 },
  dailyGiftLastClaimed:0,
  dailyChallenge:{ date:todayStr(), yardsDriven:0, perfectStrikes:0, shotsPlayed:0, prizeCollected:false },
  friends: DEFAULT_FRIENDS,
  recentShots: [],
};

// Both scoring and the semicircular meter assets use this exact hit-window formula.
const perfectMissLimit = (control:number) => 0.05+control*0.009;
const goodMissLimit = (control:number) => 0.15+control*0.012;
const currentWind = (state:GameState) => {
  const w=WORLDS[state.selectedWorld];
  const mph=Math.round(4+((state.shots*7+state.selectedWorld*11)%15)*w.windMult);
  const side= ((state.shots+state.selectedWorld)%2?1:-1);
  return {mph,side,label:`${side>0?'↗':'↖'} ${mph} MPH`};
};
function evaluateShot(state:GameState, needle:number): ShotResult {
  const world = WORLDS[state.selectedWorld]; const up=state.upgrades;
  const miss=(needle-50)/50;
  const perfect=Math.abs(miss)<=perfectMissLimit(up.control);
  const good=Math.abs(miss)<=goodMissLimit(up.control);
  const wind=currentWind(state);
  const driver=LOCKER_ITEMS.find(i=>i.id===state.equipped.Driver);
  const ball=LOCKER_ITEMS.find(i=>i.id===state.equipped.Ball);
  const gearPower=(driver?.powerBonus||0)+(ball?.powerBonus||0);
  const gearRoll=ball?.rollBonus||0;
  const effectiveMiss=miss * clamp(1-up.control*0.012-(driver?.accuracyBonus||0)*0.005,0.45,1);
  const accuracy=clamp(1-Math.abs(effectiveMiss),0,1);
  const effectiveWind=wind.mph*(1-up.wind*0.028)*world.windMult;
  const windCarryMod=clamp(1+(wind.side*effectiveWind*(0.006+effectiveMiss*0.004)),0.55,1.25);
  let carry=(175+up.power*22+up.spin*3+gearPower*1.5)*world.carryMult;
  carry*= (0.46+accuracy*0.58)*(perfect?1.32:good?1.12:1)*windCarryMod;
  let roll=(39+up.roll*18+up.bounce*12+gearRoll+up.spin*3)*world.rollMult;
  roll*=0.60+accuracy*0.58;
  const bonuses:ShotResult['bonuses']=[];
  if(perfect) bonuses.push({text:'PERFECT STRIKE!',coins:120,color:C.accent});
  else if(good) bonuses.push({text:'PURE CONTACT',coins:35,color:C.accent});
  if(Math.abs(effectiveMiss)>0.55) bonuses.push({text:effectiveMiss<0?'HEAVY HOOK':'BIG SLICE',coins:0,color:C.orange});
  // Explicit world physics only; no invisible obstacles can silently shorten a shot.
  if(world.id==='desert'&&roll>100) {
    const bonus=Math.round((14+up.bounce*2)*clamp(accuracy,.3,1));
    roll+=bonus;bonuses.push({text:'HARDPAN BOUNCE',coins:30,color:C.gold});
  }
  if(world.id==='rocky'&&perfect) bonuses.push({text:'ALTITUDE BOMB',coins:70,color:C.blue});
  if(world.id==='moon') {roll+=Math.round(30+up.bounce*4);bonuses.push({text:'LUNAR BOUNCE',coins:85,color:C.magenta});}
  if(world.id==='links'&&effectiveWind>15) bonuses.push({text:'WIND SURVIVOR',coins:35,color:C.blue});
  if(accuracy>0.83) bonuses.push({text:'FAIRWAY FINDER',coins:25,color:C.accent});
  // Normalize carry and roll independently; total always equals their sum.
  const carryY=Math.max(35,Math.round(carry));
  const rollY=Math.max(0,Math.round(roll));
  const dist=carryY+rollY;
  const coins=Math.max(1,Math.round((dist/12+bonuses.reduce((a,b)=>a+b.coins,0))*(1+up.earnings*0.08)));
  const kind:ShotResult['kind']=perfect?'perfect':good?'good':effectiveMiss<-0.14?'hook':effectiveMiss>0.14?'slice':'solid';
  return {dist,carry:carryY,roll:rollY,coins,
    strikeLabel:perfect?'PERFECT!':good?'GREAT HIT!':kind==='hook'?'HOOK!':kind==='slice'?'SLICE!':'SOLID DRIVE!',kind,
    isRecord:dist>state.bestDist,bonuses,worldName:world.name};
}

// ─── Confirm Modal ────────────────────────────────────────────────────────────
function ConfirmModal({ visible,title,message,cost,currency,onConfirm,onCancel }:{
  visible:boolean;title:string;message:string;cost:string;
  currency:'coins'|'birdies';onConfirm:()=>void;onCancel:()=>void;
}) {
  const icon = currency==='birdies'?'🪶':'🪙';
  const col  = currency==='birdies'?C.birdie:C.gold;
  return (
    <Modal visible={visible} transparent animationType="fade">
      <View style={MS.overlay}>
        <View style={MS.sheet}>
          <Text style={MS.title}>{title}</Text>
          <Text style={MS.message}>{message}</Text>
          <View style={[MS.costRow,{borderColor:col+'55'}]}>
            <Text style={[MS.costTxt,{color:col}]}>{icon} {cost}</Text>
          </View>
          <TouchableOpacity onPress={onConfirm} activeOpacity={0.88}>
            <LinearGradient colors={[col,col+'CC']} style={MS.confirmBtn}>
              <Text style={MS.confirmTxt}>CONFIRM</Text>
            </LinearGradient>
          </TouchableOpacity>
          <TouchableOpacity onPress={onCancel} style={MS.cancelBtn}>
            <Text style={MS.cancelTxt}>CANCEL</Text>
          </TouchableOpacity>
        </View>
      </View>
    </Modal>
  );
}
const MS = StyleSheet.create({
  overlay:{flex:1,backgroundColor:'rgba(0,0,0,0.72)',alignItems:'center',justifyContent:'center'},
  sheet:{width:'82%',backgroundColor:C.bgPanel,borderRadius:28,padding:26,borderWidth:1,borderColor:C.borderSt},
  title:{fontSize:20,fontWeight:'900',color:C.text,textAlign:'center',marginBottom:8},
  message:{fontSize:13,color:C.muted,textAlign:'center',lineHeight:19,marginBottom:18},
  costRow:{borderWidth:1,borderRadius:14,paddingVertical:12,alignItems:'center',marginBottom:18},
  costTxt:{fontSize:22,fontWeight:'900'},
  confirmBtn:{borderRadius:18,paddingVertical:16,alignItems:'center',marginBottom:10},
  confirmTxt:{fontSize:16,fontWeight:'900',color:'#07100C'},
  cancelBtn:{paddingVertical:13,alignItems:'center'},
  cancelTxt:{fontSize:14,color:C.muted,fontWeight:'700'},
});

// ─── App Root ─────────────────────────────────────────────────────────────────
export default function App() {
  const [screen,setScreen]     = useState<Screen>('splash');
  const [state,setState]       = useState<GameState>(DEFAULT);
  const [lastShot,setLastShot] = useState<ShotResult|null>(null);
  const [hydrated,setHydrated] = useState(false);
  const [saveError,setSaveError] = useState(false);
  const [pending,setPending]   = useState<{title:string;message:string;cost:string;currency:'coins'|'birdies';onConfirm:()=>void}|null>(null);

  useEffect(()=>{
    AsyncStorage.getItem(STORAGE_KEY).then(raw=>{
      if (raw) {
        try {
          const p=JSON.parse(raw); const today=todayStr();
          const dc = p.dailyChallenge?.date===today ? p.dailyChallenge
            : { date:today, yardsDriven:0, perfectStrikes:0, shotsPlayed:0, prizeCollected:false };
          setState({ ...DEFAULT,...p, upgrades:{...DEFAULT.upgrades,...p.upgrades},
            stats:{...DEFAULT.stats,...p.stats}, equipped:{...DEFAULT.equipped,...p.equipped},
            dailyChallenge:dc, friends:p.friends||DEFAULT_FRIENDS, recentShots:p.recentShots||[],
            totalYards:Math.max(0,p.totalYards||0,p.bestDist||0,(p.recentShots||[]).reduce((n:number,r:RecentShot)=>n+(r.dist||0),0)),
            adCheckpointShots:Math.max(0,p.adCheckpointShots??(p.shots||0)),
            selectedWorld:clamp(p.selectedWorld||0,0,WORLDS.length-1) });
        } catch { setState(DEFAULT); }
      }
      setHydrated(true);
    }).catch(()=>{setSaveError(true);setHydrated(true);});
  },[]);
  const writeQueue=useRef(Promise.resolve());
  useEffect(()=>{ if(hydrated) {
    const payload=JSON.stringify(state);
    writeQueue.current=writeQueue.current.catch(()=>{}).then(()=>AsyncStorage.setItem(STORAGE_KEY,payload));
    writeQueue.current.catch(()=>setSaveError(true));
  } },[hydrated,state]);

  const upgrades = useMemo(()=>UPGRADE_INFO.map(u=>({...u,level:state.upgrades[u.key]})),[state.upgrades]);
  const go = useCallback((s:Screen)=>setScreen(s),[]);
  const adGateRef=useRef(false);
  const beginDrive=useCallback(async()=>{
    if(adGateRef.current)return;
    adGateRef.current=true;
    try {
      if(shouldOfferInterstitial(state.shots,state.adCheckpointShots)) {
        // No SDK supplied in this source. The no-op gateway never fakes an impression.
        try { await adGateway.tryShowInterstitial(); } catch { /* unavailable network never blocks the next drive */ }
        setState(s=>({...s,adCheckpointShots:s.shots}));
      }
      setScreen('play');
    } finally {adGateRef.current=false;}
  },[state.shots,state.adCheckpointShots]);

  const confirm = useCallback((title:string,message:string,cost:string,currency:'coins'|'birdies',onConfirm:()=>void)=>
    setPending({title,message,cost,currency,onConfirm}),[]);

  const applyShot = useCallback((shot:ShotResult)=>{
    setLastShot(shot);
    setState(s=>{
      const today=todayStr();
      const dc=s.dailyChallenge.date===today ? s.dailyChallenge
        : { date:today, yardsDriven:0, perfectStrikes:0, shotsPlayed:0, prizeCollected:false };
      return { ...s, coins:s.coins+shot.coins, bestDist:Math.max(s.bestDist,shot.dist), shots:s.shots+1, totalYards:s.totalYards+shot.dist,
        stats:{ perfects:s.stats.perfects+(shot.kind==='perfect'?1:0),
          greenHits:s.stats.greenHits+(shot.bonuses.some(b=>b.text==='Green Hit')?1:0),
          cupDrops:s.stats.cupDrops+(shot.bonuses.some(b=>b.text==='Cup Drop!')?1:0),
          cartBoosts:s.stats.cartBoosts+(shot.bonuses.some(b=>b.text==='Cart Path Boost')?1:0) },
        dailyChallenge:{ ...dc, yardsDriven:dc.yardsDriven+shot.dist,
          perfectStrikes:dc.perfectStrikes+(shot.kind==='perfect'?1:0), shotsPlayed:dc.shotsPlayed+1 },
        recentShots:[{ id:`${Date.now()}-${shot.dist}`, date:new Date().toISOString(), dist:shot.dist, carry:shot.carry, roll:shot.roll, kind:shot.kind, worldName:shot.worldName, coins:shot.coins }, ...(s.recentShots||[])].slice(0,12) };
    });
    setScreen('results');
  },[]);

  const buyUpgrade = useCallback((key:UpgradeKey)=>{
    const info=UPGRADE_INFO.find(u=>u.key===key)!; const lvl=state.upgrades[key];
    if(lvl>=info.max) return;
    const cost=upgCost(info,lvl);
    if(state.coins<cost) return void Alert.alert('Need more coins','Hit more drives to earn coins.');
    confirm(`Upgrade ${info.label}`,`Upgrade ${info.label} to Level ${lvl+1}?`,`${money(cost)} coins`,'coins',
      ()=>setState(s=>{const active=s.upgrades[key]; const due=upgCost(info,active);return active>=info.max||s.coins<due?s:{...s,coins:s.coins-due,upgrades:{...s.upgrades,[key]:active+1}};}));
  },[state,confirm]);

  const selectWorld = useCallback((idx:number)=>{
    const w=WORLDS[idx];
    if(state.totalYards<w.unlockDist) return void Alert.alert('Locked',`Drive ${money(w.unlockDist)} lifetime yards to unlock ${w.name}.`);
    setState(s=>({...s,selectedWorld:idx})); setScreen('home');
  },[state.totalYards]);

  const buyOrEquip = useCallback((item:LockerItem)=>{
    if(item.premium) return void showLaunchLocked(item.name);
    const has=state.unlockedLocker.includes(item.id);
    if(!has) {
      if(item.birdies) {
        if(state.birdies<item.birdies) return void Alert.alert('Need Birdies',`Earn Birdies from free gifts and daily challenges to unlock ${item.name}.`);
        confirm(`Unlock ${item.name}`,`Unlock ${item.name} with earned Birdies?`,`${money(item.birdies)} Birdies`,'birdies',
          ()=>setState(s=>s.unlockedLocker.includes(item.id)||s.birdies<(item.birdies||0)?s:{...s,birdies:s.birdies-(item.birdies||0),unlockedLocker:[...s.unlockedLocker,item.id],equipped:{...s.equipped,[item.type]:item.id}}));
      } else {
        if(state.coins<(item.cost||0)) return void Alert.alert('Need more coins','Earn coins from drives.');
        confirm(`Unlock ${item.name}`,`Buy ${item.name}?`,`${money(item.cost||0)} coins`,'coins',
          ()=>setState(s=>s.unlockedLocker.includes(item.id)||s.coins<item.cost?s:{...s,coins:s.coins-item.cost,unlockedLocker:[...s.unlockedLocker,item.id],equipped:{...s.equipped,[item.type]:item.id}}));
      }
    } else { setState(s=>({...s,equipped:{...s.equipped,[item.type]:item.id}})); }
  },[state,confirm]);

  const claimGift = useCallback(()=>{
    const now=Date.now(); const elapsed=now-state.dailyGiftLastClaimed;
    if(elapsed<GIFT_MS) return void Alert.alert('Not yet!',`Next gift in ${Math.ceil((GIFT_MS-elapsed)/3600000)} hours.`);
    const gifts=[{coins:80,birdies:0,label:'80 Coins'},{coins:0,birdies:15,label:'15 Birdies'},{coins:120,birdies:0,label:'120 Coins'},{coins:50,birdies:5,label:'50 Coins + 5 Birdies'}];
    const gift=gifts[Math.floor(Math.random()*gifts.length)];
    setState(s=>now-s.dailyGiftLastClaimed<GIFT_MS?s:{...s,coins:s.coins+gift.coins,birdies:s.birdies+gift.birdies,dailyGiftLastClaimed:now});
    Alert.alert('🎁 Daily Gift!',`You received ${gift.label}!`);
  },[state.dailyGiftLastClaimed]);

  const claimDailyPrize = useCallback(()=>{
    setState(s=>{const dc=s.dailyChallenge;return dc.date!==todayStr()||dc.prizeCollected||dc.yardsDriven<DAILY_YARD_GOAL||dc.shotsPlayed<DAILY_SHOTS_GOAL||dc.perfectStrikes<DAILY_PERFECTS_GOAL?s:{...s,coins:s.coins+300,birdies:s.birdies+20,dailyChallenge:{...dc,prizeCollected:true}};});
    Alert.alert('🏆 Daily Prize!','You earned 300 Coins + 20 Birdies!');
  },[]);

  const resetSave = ()=>Alert.alert('Reset save?','Clears all progress.',[
    {text:'Cancel',style:'cancel'},{text:'Reset',style:'destructive',onPress:()=>setState(DEFAULT)}]);

  const showNav = !['splash','play','results','about'].includes(screen);

  return (
    <SafeAreaView style={S.safe}>
      <StatusBar style="light"/>
      {(!hydrated||screen==='splash') && <SplashScreen key={hydrated?'ready':'loading'} onDone={()=>{if(hydrated) go('home');}}/>}
      {hydrated && screen==='home'       && <HomeScreen state={state} upgrades={upgrades} onPlay={beginDrive} onGo={go} onClaimGift={claimGift}/>}
      {hydrated && screen==='play'       && <PlayScreen state={state} onHome={()=>go('home')} onShot={applyShot}/>}
      {hydrated && screen==='results'    && lastShot && <ResultScreen shot={lastShot} state={state} onAgain={beginDrive} onUpgrade={()=>go('upgrades')} onHome={()=>go('home')}/>}
      {screen==='upgrades'   && <UpgradesScreen state={state} upgrades={upgrades} onBuy={buyUpgrade} onPlay={beginDrive}/>}
      {screen==='worlds'     && <WorldsScreen state={state} onSelect={selectWorld}/>}
      {screen==='locker'     && <LockerScreen state={state} onUse={buyOrEquip}/>}
      {screen==='store'      && <StoreScreen/>}
      {screen==='friends'    && <FriendsScreen state={state}/>}
      {screen==='challenges' && <ChallengesScreen state={state} onClaimPrize={claimDailyPrize}/>}
      {screen==='settings'   && <SettingsScreen onBack={()=>go('home')} onAbout={()=>go('about')} onReset={resetSave}/>}
      {screen==='about'      && <AboutScreen onBack={()=>go('settings')}/>}
      {hydrated && showNav && <BottomNav active={screen} onGo={go}/>}
      {saveError && hydrated && <TouchableOpacity onPress={()=>{setSaveError(false);AsyncStorage.setItem(STORAGE_KEY,JSON.stringify(state)).catch(()=>setSaveError(true));}} style={{position:'absolute',top:6,right:10,backgroundColor:'#8C293D',paddingHorizontal:13,paddingVertical:8,borderRadius:12,zIndex:999}}><Text style={{color:'white',fontSize:11,fontWeight:'900'}}>SAVE ISSUE · TAP TO RETRY</Text></TouchableOpacity>}
      {pending && <ConfirmModal visible={true} title={pending.title} message={pending.message} cost={pending.cost} currency={pending.currency}
        onConfirm={()=>{pending.onConfirm();setPending(null);}} onCancel={()=>setPending(null)}/>}
    </SafeAreaView>
  );
}

// LDK concept-art crops were generated for this game; no third-party game artwork is included.
const ARCADE_TEE = require('./assets/arcade/tee_coast.jpg');
// Static promotional artwork may remain on the RESULTS card, never in live flight.
const ARCADE_FLIGHT = require('./assets/arcade/flight_coast.jpg');
const ARCADE_WORLDS = [
  require('./assets/arcade/resort.jpg'),require('./assets/arcade/resort.jpg'),
  require('./assets/arcade/desert.jpg'),require('./assets/arcade/mountain.jpg'),
  require('./assets/arcade/resort.jpg'),require('./assets/arcade/islands.jpg'),
  require('./assets/arcade/resort.jpg'),require('./assets/arcade/mountain.jpg'),
  require('./assets/arcade/mountain.jpg'),
];
const ARC_METERS = [
  require('./assets/arcade/meters/meter_01.png'),
  require('./assets/arcade/meters/meter_02.png'),
  require('./assets/arcade/meters/meter_03.png'),
  require('./assets/arcade/meters/meter_04.png'),
  require('./assets/arcade/meters/meter_05.png'),
  require('./assets/arcade/meters/meter_06.png'),
  require('./assets/arcade/meters/meter_07.png'),
  require('./assets/arcade/meters/meter_08.png'),
  require('./assets/arcade/meters/meter_09.png'),
  require('./assets/arcade/meters/meter_10.png'),
  require('./assets/arcade/meters/meter_11.png'),
  require('./assets/arcade/meters/meter_12.png'),
  require('./assets/arcade/meters/meter_13.png'),
  require('./assets/arcade/meters/meter_14.png'),
  require('./assets/arcade/meters/meter_15.png')
];

// ─── Splash ───────────────────────────────────────────────────────────────────
function SplashScreen({onDone}:{onDone:()=>void}) {
  const pulse=useRef(new Animated.Value(0.6)).current;
  useEffect(()=>{
    Animated.loop(Animated.sequence([
      Animated.timing(pulse,{toValue:1,duration:800,useNativeDriver:true}),
      Animated.timing(pulse,{toValue:0.6,duration:800,useNativeDriver:true}),
    ])).start();
    const t=setTimeout(onDone,650); return ()=>clearTimeout(t);
  },[]);
  return (
    <LinearGradient colors={['#127BDE','#061C43']} style={S.fill}>
      <View style={S.center}>
        <Animated.View style={{opacity:pulse,marginBottom:28}}>
          <LinearGradient colors={[C.accent,C.accent2]} style={S.splashLogo}>
            <Text style={S.splashLogoText}>👑</Text>
          </LinearGradient>
        </Animated.View>
        <Text style={S.splashTitle}>{'LONG\nDRIVE KING'}</Text>
        <Text style={S.splashSub}>SWING · SOAR · REPEAT</Text>
        <Text style={S.splashBuilt}>AN ORIGINAL ARCADE GOLF GAME</Text>
      </View>
    </LinearGradient>
  );
}

// ─── Home — single dominant play action; arcade cards for progression ─────────
function HomeScreen({state,upgrades,onPlay,onGo,onClaimGift}:{
  state:GameState;upgrades:Upgrade[];onPlay:()=>void;onGo:(s:Screen)=>void;onClaimGift:()=>void;
}) {
  const world=WORLDS[state.selectedWorld];
  const next=WORLDS.find(w=>state.totalYards<w.unlockDist);
  const available=UPGRADE_INFO.map(u=>({...u,level:state.upgrades[u.key]})).filter(u=>u.level<u.max&&state.coins>=upgCost(u,state.upgrades[u.key]));
  const giftReady=Date.now()-state.dailyGiftLastClaimed>=GIFT_MS;
  const dc=state.dailyChallenge.date===todayStr()?state.dailyChallenge:DEFAULT.dailyChallenge;
  return (
    <ScrollView style={S.page} contentContainerStyle={{padding:14,paddingBottom:110}} showsVerticalScrollIndicator={false}>
      <View style={S.rowBetween}>
        <View><Text style={[S.kicker,{color:C.gold}]}>LONG DRIVE KING</Text><Text style={{fontSize:23,fontWeight:'900',color:C.text}}>SWING. SOAR. REPEAT.</Text></View>
        <TouchableOpacity accessibilityLabel="Settings" onPress={()=>onGo('settings')} style={S.gameIconBtn}><Text style={{fontSize:22,color:C.text}}>⚙</Text></TouchableOpacity>
      </View>
      <View style={[S.rowBetween,{marginVertical:12}]}>
        <View style={S.gameCoinPill}><Text style={S.gameCoinTxt}>🪙 {money(state.coins)}</Text></View>
        <View style={S.gameCoinPill}><Text style={[S.gameCoinTxt,{color:C.birdie}]}>✦ {money(state.birdies)}</Text></View>
        <View style={S.gameCoinPill}><Text style={[S.gameCoinTxt,{color:C.gold}]}>🏆 {money(state.bestDist)} yd</Text></View>
      </View>
      <View style={{height:370,borderRadius:28,overflow:'hidden',borderWidth:2,borderColor:'rgba(255,255,255,.26)',backgroundColor:C.bgCard}}>
        <ImageBackground source={ARCADE_TEE} resizeMode="cover" style={{flex:1}}>
          <LinearGradient colors={['rgba(9,26,50,0.35)','transparent','rgba(7,28,49,0.15)','rgba(5,25,51,0.93)']} style={StyleSheet.absoluteFill}/>
          <View style={{padding:16,flex:1,justifyContent:'space-between'}}>
            <View style={{alignSelf:'flex-start',backgroundColor:'#09284DC9',paddingHorizontal:14,paddingVertical:9,borderRadius:14,borderWidth:1,borderColor:'#A5D4F7'}}><Text style={{color:'#FFFFFF',fontWeight:'900',letterSpacing:1}}>{world.emoji} {world.name}</Text></View>
            <View>
              <Text style={{fontSize:35,color:'white',fontWeight:'900',lineHeight:39,textShadowColor:'#053352',textShadowRadius:12}}>HIT MASSIVE{'\n'}DRIVES!</Text>
              <TouchableOpacity onPress={onPlay} activeOpacity={0.9} style={{marginTop:12}}><LinearGradient colors={[C.accent,'#22C966']} style={{paddingVertical:16,borderRadius:17,alignItems:'center',borderWidth:1,borderColor:'#AEFFB9'}}><Text style={{fontSize:23,fontWeight:'900',color:'#072E23'}}>⛳ TEE OFF</Text><Text style={{fontSize:10,color:'#18583B',fontWeight:'900',letterSpacing:2}}>TAP TO SWING · CHASE RECORDS</Text></LinearGradient></TouchableOpacity>
            </View>
          </View>
        </ImageBackground>
      </View>
      <View style={{flexDirection:'row',gap:10,marginTop:12}}>
        {[{v:money(state.bestDist),l:'BEST DRIVE',c:C.gold},{v:money(state.totalYards),l:'TOTAL YARDS',c:C.accent},{v:String(state.shots),l:'SWINGS',c:C.blue}].map(x=><View key={x.l} style={{flex:1,padding:12,borderRadius:16,backgroundColor:C.bgPanel,alignItems:'center',borderWidth:1,borderColor:C.borderSt}}><Text style={{fontSize:20,fontWeight:'900',color:x.c}}>{x.v}</Text><Text style={{fontSize:9,fontWeight:'800',color:C.muted,marginTop:4}}>{x.l}</Text></View>)}
      </View>
      {next && <TouchableOpacity onPress={()=>onGo('worlds')} style={{backgroundColor:C.bgPanel,borderRadius:17,padding:13,marginTop:11,borderWidth:1,borderColor:C.borderSt}}><View style={S.rowBetween}><Text style={{color:C.text,fontWeight:'900'}}>🔓 NEXT: {next.name}</Text><Text style={{color:C.gold,fontWeight:'900',fontSize:11}}>{money(state.totalYards)}/{money(next.unlockDist)} yd</Text></View><View style={{marginTop:10}}><ProgressBar value={state.totalYards/next.unlockDist}/></View></TouchableOpacity>}
      <View style={{flexDirection:'row',gap:9,marginTop:10}}>
        <GameModeButton title="UPGRADES" sub={available.length?`${available.length} affordable`:'Get stronger'} icon="⚡" color={C.orange} onPress={()=>onGo('upgrades')}/>
        <GameModeButton title="WORLDS" sub="Explore & unlock" icon="🗺️" color={C.blue} onPress={()=>onGo('worlds')}/>
      </View>
      <View style={{flexDirection:'row',gap:9,marginTop:9}}>
        <GameModeButton title="LOCKER" sub="Clubs & balls" icon="🏌️" color={C.magenta} onPress={()=>onGo('locker')}/>
        <GameModeButton title="GOALS" sub={`${Math.round(Math.min(1,dc.yardsDriven/DAILY_YARD_GOAL)*100)}% today`} icon="🏆" color={C.gold} onPress={()=>onGo('challenges')}/>
      </View>
      <TouchableOpacity onPress={onClaimGift} style={{backgroundColor:'#244762',borderRadius:16,padding:16,marginTop:11,borderWidth:1,borderColor:C.gold+'88'}}><Text style={{color:C.text,fontWeight:'900',fontSize:15}}>🎁 {giftReady?'CLAIM YOUR FREE GIFT':'GIFT RECHARGING'} <Text style={{color:C.gold}}>›</Text></Text><Text style={{color:C.muted,marginTop:3,fontSize:11}}>Earn extra coins and Birdies by playing.</Text></TouchableOpacity>
    </ScrollView>
  );
}

function GameModeButton({title,sub,icon,color,onPress}:{title:string;sub:string;icon:string;color:string;onPress:()=>void}) {
  return (
    <TouchableOpacity onPress={onPress} activeOpacity={0.88} style={[S.gameModeButton,{borderColor:color+'55'}]}>
      <View style={[S.gameModeIcon,{backgroundColor:color+'22'}]}><Text style={{fontSize:20}}>{icon}</Text></View>
      <Text style={[S.gameModeTitle,{color}]}>{title}</Text>
      <Text style={S.gameModeSub}>{sub}</Text>
    </TouchableOpacity>
  );
}


// ─── Play: two taps, cinematic background zoom and actual-scored flight ───────
function PlayScreen({state,onHome,onShot}:{state:GameState;onHome:()=>void;onShot:(s:ShotResult)=>void}) {
  const {width,height}=useWindowDimensions();
  const world=WORLDS[state.selectedWorld];
  const [phase,setPhase]=useState<'ready'|'meter'|'animating'>('ready');
  const [needle,setNeedle]=useState(50);
  const needleRef=useRef(50),dirRef=useRef(1),meterRaf=useRef(0),distanceRaf=useRef(0);
  const [liveD,setLiveD]=useState(0),[shotLabel,setShotLabel]=useState('TAP TO START');
  const [impactFlash,setImpactFlash]=useState(false);
  const [flight,setFlight]=useState<FlightState|null>(null);
  const [flightCaption,setFlightCaption]=useState('');
  const flightAnim=useRef(new Animated.Value(0)).current;
  const sceneAnim=useRef(new Animated.Value(0)).current;
  const teeExit=useRef(new Animated.Value(0)).current;
  const timeouts=useRef<ReturnType<typeof setTimeout>[]>([]);
  const pendingShot=useRef<ShotResult|null>(null);
  const committed=useRef(false);
  const wind=useMemo(()=>currentWind(state).label,[state.selectedWorld,state.shots]);
  const perfectZone=perfectMissLimit(state.upgrades.control);
  const clearTimers=useCallback(()=>{
    timeouts.current.forEach(clearTimeout);timeouts.current=[];
    cancelAnimationFrame(meterRaf.current);cancelAnimationFrame(distanceRaf.current);
    flightAnim.stopAnimation();sceneAnim.stopAnimation();teeExit.stopAnimation();
  },[flightAnim,sceneAnim,teeExit]);
  const finishPending=useCallback(()=>{
    if(pendingShot.current&&!committed.current){committed.current=true;onShot(pendingShot.current);}
  },[onShot]);
  useEffect(()=>()=>{clearTimers();finishPending();},[clearTimers,finishPending]);
  useEffect(()=>{
    if(phase!=='meter')return;
    let last=0;
    const tick=(now:number)=>{
      if(!last)last=now;
      const elapsed=Math.min(50,now-last);last=now;
      const perSecond=135+state.selectedWorld*9;
      let next=needleRef.current+dirRef.current*perSecond*(elapsed/1000);
      // Reflect overflow to preserve continuous rate on 60/90/120Hz devices.
      while(next>100||next<0){if(next>100){next=200-next;dirRef.current=-1;}else{next=-next;dirRef.current=1;}}
      needleRef.current=next;setNeedle(next);meterRaf.current=requestAnimationFrame(tick);
    };
    meterRaf.current=requestAnimationFrame(tick);
    return()=>cancelAnimationFrame(meterRaf.current);
  },[phase,state.selectedWorld]);
  // The UI counter runs at ~20 Hz; the scene/ball transforms run on native Animated.
  // This avoids re-rendering an expensive full-screen scene every display frame.
  const animateDistance=useCallback((carry:number,roll:number,duration:number)=>{
    cancelAnimationFrame(distanceRaf.current);
    const started=performance.now();let lastPaint=-100;
    const tick=(now:number)=>{
      const q=clamp((now-started)/duration,0,1);
      if(now-lastPaint>=48||q===1){
        const carryRatio=clamp(q/0.72,0,1);
        const rollRatio=clamp((q-0.72)/0.28,0,1);
        const airborne=carry*(1-Math.pow(1-carryRatio,1.45));
        const grounded=roll*(1-Math.pow(1-rollRatio,2));
        setLiveD(Math.round(airborne+grounded));lastPaint=now;
      }
      if(q<1)distanceRaf.current=requestAnimationFrame(tick);
    };
    distanceRaf.current=requestAnimationFrame(tick);
  },[]);
  const schedule=(ms:number,fn:()=>void)=>{timeouts.current.push(setTimeout(fn,ms));};
  const act=()=>{
    if(phase==='ready'){
      committed.current=false;pendingShot.current=null;
      needleRef.current=0;dirRef.current=1;setNeedle(0);setPhase('meter');setShotLabel('TAP TO STRIKE');return;
    }
    if(phase!=='meter')return;
    cancelAnimationFrame(meterRaf.current);
    const result=evaluateShot(state,needleRef.current);
    pendingShot.current=result;committed.current=false;
    setPhase('animating');setShotLabel(result.strikeLabel);setImpactFlash(false);
    setFlightCaption(result.strikeLabel);setLiveD(0);
    // Flight length depends gently on distance, with a bounded presentation time.
    // Both animation and the distance counter consume this same shot result.
    const duration=Math.round(clamp(2650+Math.log2(1+result.dist/180)*330,2800,3850));
    teeExit.setValue(0);
    Animated.timing(teeExit,{toValue:1,duration:300,easing:Easing.in(Easing.cubic),useNativeDriver:true}).start();
    schedule(300,()=>{
      setImpactFlash(true);
      const miss=(needleRef.current-50)/50;
      const curve=result.kind==='perfect'?miss*.1:result.kind==='good'?miss*.36:miss;
      setFlight({active:true,kind:result.kind,curve,carry:result.carry,roll:result.roll,dist:result.dist});
      flightAnim.setValue(0);sceneAnim.setValue(0);
      Animated.parallel([
        Animated.timing(flightAnim,{toValue:1,duration,easing:Easing.linear,useNativeDriver:true}),
        Animated.timing(sceneAnim,{toValue:1,duration,easing:Easing.linear,useNativeDriver:true}),
      ]).start();
      animateDistance(result.carry,result.roll,duration);
    });
    schedule(450,()=>setImpactFlash(false));
    schedule(300+Math.round(duration*.72),()=>setFlightCaption(`LANDED · ${money(result.carry)} YD CARRY`));
    schedule(300+Math.round(duration*.87),()=>setFlightCaption(`ROLLING · +${money(result.roll)} YD`));
    schedule(300+duration+350,finishPending);
  };
  const bgSource=state.selectedWorld<2?ARCADE_TEE:ARCADE_WORLDS[state.selectedWorld];
  const tint=world.id==='moon'?'rgba(56,21,110,0.20)':world.id==='desert'?'rgba(230,113,36,0.12)':world.id==='rocky'?'rgba(34,104,193,0.10)':'transparent';
  return (
    <View style={{flex:1,backgroundColor:C.bgDeep,overflow:'hidden'}}>
      {phase==='animating'&&<FlightTerrain world={world} progress={sceneAnim} worldImage={ARCADE_WORLDS[state.selectedWorld]}/>}
      <Animated.View pointerEvents="none" style={[StyleSheet.absoluteFill,{opacity:phase==='animating'?teeExit.interpolate({inputRange:[0,.95,1],outputRange:[1,0,0]}):1,
        transform:[{translateX:teeExit.interpolate({inputRange:[0,1],outputRange:[0,-22]})},{scale:teeExit.interpolate({inputRange:[0,1],outputRange:[1,1.10]})}]}]}>
        <ImageBackground source={bgSource} resizeMode="cover" style={{flex:1}}>
          <View style={[StyleSheet.absoluteFill,{backgroundColor:tint}]}/>
          <LinearGradient colors={['rgba(0,27,65,.33)','transparent','transparent','rgba(3,22,45,.66)']} style={StyleSheet.absoluteFill}/>
        </ImageBackground>
      </Animated.View>
      {impactFlash&&<View pointerEvents="none" style={[StyleSheet.absoluteFill,{backgroundColor:'rgba(255,243,187,0.28)'}]}/>}
      <BallFlightOverlay flight={flight} progress={flightAnim} caption={flightCaption} equipped={state.equipped}/>
      <SafeAreaView style={{flex:1}}>
        <View style={{paddingHorizontal:13,paddingTop:7}}>
          <View style={S.rowBetween}>
            <View style={{backgroundColor:'#09243DD9',padding:10,borderRadius:15,borderWidth:1,borderColor:C.borderSt}}><Text style={{color:C.text,fontWeight:'900',fontSize:12}}>{world.emoji} {world.name}</Text></View>
            <TouchableOpacity onPress={()=>{finishPending();onHome();}} accessibilityLabel="Leave play" style={{backgroundColor:'#09243DD9',paddingHorizontal:13,paddingVertical:9,borderRadius:15,borderWidth:1,borderColor:C.borderSt}}><Text style={{color:'white',fontWeight:'900',fontSize:18}}>×</Text></TouchableOpacity>
          </View>
          <View style={[S.rowBetween,{marginTop:10}]}>
            <View style={S.gameCoinPill}><Text style={[S.gameCoinTxt,{color:C.gold}]}>🏆 {money(state.bestDist)} yd</Text></View>
            <View style={S.gameCoinPill}><Text style={S.gameCoinTxt}>🪙 {money(state.coins)}</Text></View>
            <View style={S.gameCoinPill}><Text style={[S.gameCoinTxt,{color:C.blue}]}>{wind}</Text></View>
          </View>
          {phase==='animating'&&<View style={{alignItems:'center',marginTop:40}}><Text style={{fontSize:48,fontWeight:'900',color:C.text,textShadowColor:'#153A65',textShadowRadius:14}}>{money(liveD)}<Text style={{fontSize:22}}> yd</Text></Text><Text style={{color:C.gold,fontWeight:'900',letterSpacing:2}}>{shotLabel}</Text></View>}
        </View>
        <View style={{flex:1}} />
        {phase!=='animating' ? <View style={{alignItems:'center',paddingHorizontal:14,paddingBottom:Math.max(10,height*.015)}}>
          <View style={{width:'100%',maxWidth:380,backgroundColor:'#092341EC',borderRadius:24,paddingHorizontal:14,paddingTop:10,paddingBottom:12,borderWidth:2,borderColor:'#6E9CC988'}}>
            <View style={S.rowBetween}><Text style={{color:C.gold,fontWeight:'900',fontSize:12,letterSpacing:1}}>SWING METER</Text><Text style={{color:C.accent,fontWeight:'900',fontSize:12}}>{phase==='meter'?'TIME YOUR HIT':'PERFECT ZONE'}</Text></View>
            <View style={{height:158,alignItems:'center',justifyContent:'flex-end',overflow:'hidden',marginTop:3}}>
              <Image source={ARC_METERS[clamp(state.upgrades.control,1,15)-1]} style={{width:Math.min(width-57,340),height:169}} resizeMode="stretch" />
              <View pointerEvents="none" style={{position:'absolute',bottom:9,left:'50%',height:120,width:3,backgroundColor:'white',borderRadius:4,transform:[{translateY:58},{rotate:`${(needle-50)*1.8}deg`},{translateY:-58}],shadowColor:'white',shadowOpacity:.8,shadowRadius:7}} />
              <View style={{position:'absolute',bottom:0,left:'48%',width:16,height:16,borderRadius:8,backgroundColor:C.gold,borderWidth:3,borderColor:'white'}}/>
            </View>
            <TouchableOpacity onPress={act} activeOpacity={0.88}><LinearGradient colors={[C.accent,'#24C762']} style={{paddingVertical:15,alignItems:'center',borderRadius:17,borderWidth:1,borderColor:'#B4FFC8'}}><Text style={{fontSize:22,fontWeight:'900',color:'#072B25'}}>{phase==='meter'?'TAP TO STRIKE':'TAP TO SWING'}</Text><Text style={{color:'#225538',fontWeight:'800',fontSize:10,marginTop:3}}>ONE TAP TO START · ONE TAP TO HIT</Text></LinearGradient></TouchableOpacity>
          </View>
        </View> : <View style={{paddingBottom:25,alignItems:'center'}}><View style={{paddingVertical:10,paddingHorizontal:20,borderRadius:99,backgroundColor:'#0B2A4BD9'}}><Text style={{color:'white',fontWeight:'900'}}>WATCH IT FLY! ✨</Text></View></View>}
      </SafeAreaView>
    </View>
  );
}

// Parallax terrain replaces the earlier static flight screenshot, which contained
// a PRE-DRAWN ball and trajectory. All moving elements here are actual animation
// layers. This is deliberately a lightweight Expo-Go-compatible 2.5D renderer.
const FlightTerrain=React.memo(function FlightTerrain({world,progress,worldImage}:{world:World;progress:Animated.Value;worldImage:any}) {
  const {width,height}=useWindowDimensions();
  const ground=world.id==='desert'?'#AB915D':world.id==='moon'?'#38566C':world.id==='island'?'#4CAD77':'#4AAB55';
  const stripe=world.id==='desert'?'#D3B779':world.id==='moon'?'#568C88':'#78C978';
  const center=world.id==='desert'?'#E1C98A':world.id==='moon'?'#72A79F':'#8BEA87';
  const skyDrift=progress.interpolate({inputRange:[0,.72,1],outputRange:[0,-height*.20,-height*.20]});
  const skyScale=progress.interpolate({inputRange:[0,.72,1],outputRange:[1.08,1.57,1.57]});
  const forward=progress.interpolate({inputRange:[0,.72,1],outputRange:[-height*.10,height*.47,height*.47]});
  const groundScale=progress.interpolate({inputRange:[0,.72,1],outputRange:[.82,2.05,2.05]});
  const fastOpacity=progress.interpolate({inputRange:[0,.08,.56,.73,1],outputRange:[0,.70,.75,0,0]});
  return (
    <View pointerEvents="none" style={[StyleSheet.absoluteFill,{overflow:'hidden',backgroundColor:world.skyTop}]}>
      <LinearGradient colors={[world.skyTop,world.skyBot,world.fairwayA]} locations={[0,.44,1]} style={StyleSheet.absoluteFill}/>
      <Animated.Image source={worldImage} resizeMode="cover" blurRadius={1}
        style={{position:'absolute',top:-height*.20,left:-width*.40,width:width*1.8,height:height*.85,
          opacity:.72,transform:[{translateY:skyDrift},{scale:skyScale}]}} />
      <Animated.View style={{position:'absolute',left:-width*.25,top:height*.39,width:width*1.5,height:height*.90,
        backgroundColor:ground,transform:[{translateY:forward},{scale:groundScale},{perspective:850}]}}>
        <View style={{position:'absolute',left:'15%',right:'15%',top:0,bottom:0,backgroundColor:stripe,
          transform:[{skewX:'-3deg'}]}} />
        <View style={{position:'absolute',left:'31%',right:'31%',top:0,bottom:0,backgroundColor:center,
          transform:[{skewX:'2deg'}]}} />
        {Array.from({length:10},(_,i)=><View key={'turf-'+i} style={{position:'absolute',top:height*.88*(i/9),left:0,right:0,height:3,
          backgroundColor:i%2?'rgba(255,255,255,.24)':'rgba(21,75,31,.22)',transform:[{scaleX:.48+i*.09}]}}/>)}
      </Animated.View>
      {Array.from({length:10},(_,i)=>{
        const side=i%2===0?1:-1;
        const top=height*(.31+((i*7)%9)*.042);
        const x=width*(side===1?.77:.16)+(i%3)*7;
        const scale=progress.interpolate({inputRange:[0,.72,1],outputRange:[.35+i*.05,1.5+i*.14,1.5+i*.14]});
        const drift=progress.interpolate({inputRange:[0,.72,1],outputRange:[0,height*(.32+i*.012),height*(.32+i*.012)]});
        return <Animated.View key={'tree-'+i} style={{position:'absolute',left:x,top,width:17,height:36,
          opacity:i>6?.45:.72,transform:[{translateY:drift},{scale}]}}>
          <View style={{position:'absolute',bottom:0,left:7,width:4,height:13,backgroundColor:'#6E5C34'}}/>
          <View style={{position:'absolute',top:0,left:0,width:18,height:23,borderRadius:15,backgroundColor:world.id==='desert'?'#63835B':'#277C4B'}}/>
        </Animated.View>;
      })}
      {Array.from({length:8},(_,i)=>{
        const x=width*(.12+(i%4)*.25);
        const forwardLine=progress.interpolate({inputRange:[0,.15,.72,1],outputRange:[height*.35,height*.43,height*1.2,height*1.2]});
        return <Animated.View key={'speed-'+i} style={{position:'absolute',left:x,top:-height*.18,width:2+i%2,height:height*.26,
          borderRadius:5,backgroundColor:'rgba(255,255,255,.7)',opacity:fastOpacity,
          transform:[{translateY:forwardLine},{rotate:(i%2?11:-13)+'deg'}]}}/>;
      })}
      <LinearGradient colors={['rgba(7,29,55,.35)','transparent','transparent','rgba(3,22,45,.48)']} style={StyleSheet.absoluteFill}/>
    </View>
  );
});

const BallFlightOverlay=React.memo(function BallFlightOverlay({flight,progress,caption,equipped}:{flight:FlightState|null;progress:Animated.Value;caption:string;equipped:GameState['equipped']}) {
  const {width,height}=useWindowDimensions();
  if (!flight?.active) return null;
  const curve=clamp(flight.curve,-1,1);
  const trailColor=getTrailColor(equipped.Trail,flight.kind);
  const ballColor=getBallColor(equipped.Ball);
  const impactColor=getImpactColor(equipped.Impact);
  const endX=width*(.5+curve*.25);
  const values=[0,.06,.18,.34,.52,.66,.72,.78,.83,.88,.94,1];
  const xs=[width*.48,width*.50,width*(.5+curve*.025),width*(.5+curve*.07),width*(.5+curve*.115),width*(.5+curve*.16),width*(.5+curve*.19),width*(.5+curve*.21),width*(.5+curve*.23),endX,endX+curve*7,endX+curve*9];
  const ys=[height*.67,height*.49,height*.31,height*.265,height*.29,height*.45,height*.675,height*.565,height*.68,height*.625,height*.705,height*.72];
  const movingX=(lag:number)=>progress.interpolate({inputRange:values.map(v=>Math.min(1,v+lag)).filter((v,i,a)=>i===0||v>a[i-1]),
    outputRange:xs.slice(0,values.map(v=>Math.min(1,v+lag)).filter((v,i,a)=>i===0||v>a[i-1]).length),extrapolate:'clamp'});
  const movingY=(lag:number)=>progress.interpolate({inputRange:values.map(v=>Math.min(1,v+lag)).filter((v,i,a)=>i===0||v>a[i-1]),
    outputRange:ys.slice(0,values.map(v=>Math.min(1,v+lag)).filter((v,i,a)=>i===0||v>a[i-1]).length),extrapolate:'clamp'});
  const scale=progress.interpolate({inputRange:[0,.10,.34,.65,.72,.83,.94,1],outputRange:[.75,1.1,1.18,1.13,1.25,1.42,1.75,1.5]});
  const shadowOpacity=progress.interpolate({inputRange:[0,.13,.5,.69,.72,.76,.83,.88,1],outputRange:[.8,.2,.06,.16,.8,.13,.85,.7,.96]});
  const ringOpacity=progress.interpolate({inputRange:[0,.70,.72,.78,.83,.9,1],outputRange:[0,0,.85,.12,.80,.05,0]});
  const ballOpacity=progress.interpolate({inputRange:[0,.025,.98,1],outputRange:[0,1,1,1]});
  return (
    <View pointerEvents="none" style={StyleSheet.absoluteFill}>
      {Array.from({length:12},(_,i)=>{
        const lag=(i+1)*.017;
        const opacity=progress.interpolate({inputRange:[0,lag+.025,.45,.71,.73,1],outputRange:[0,.80-i*.04,.68-i*.035,.34,0,0]});
        const sz=Math.max(3,11-i*.60);
        return <Animated.View key={'tail-'+i} style={{position:'absolute',left:0,top:0,width:sz,height:sz,
          borderRadius:99,backgroundColor:trailColor,shadowColor:trailColor,shadowOpacity:.35,shadowRadius:5,
          opacity,transform:[{translateX:movingX(lag)},{translateY:movingY(lag)},{scale:progress.interpolate({inputRange:[0,.72,1],outputRange:[.75,1.20,.8]})}]}}/>;
      })}
      <Animated.View style={{position:'absolute',left:0,top:0,width:40,height:12,borderRadius:99,
        backgroundColor:'rgba(0,0,0,.3)',opacity:shadowOpacity,
        transform:[{translateX:progress.interpolate({inputRange:[0,1],outputRange:[width*.48-20,endX-18]})},
          {translateY:progress.interpolate({inputRange:[0,.72,.83,1],outputRange:[height*.69,height*.72,height*.72,height*.735]})},
          {scale:progress.interpolate({inputRange:[0,.5,1],outputRange:[.4,.7,1.4]})}]}}/>
      <Animated.View style={{position:'absolute',left:0,top:0,width:72,height:25,borderRadius:99,
        borderColor:impactColor,borderWidth:2,opacity:ringOpacity,
        transform:[{translateX:progress.interpolate({inputRange:[0,1],outputRange:[width*.48-32,endX-32]})},
          {translateY:height*.72},{scale:progress.interpolate({inputRange:[0,.72,.83,1],outputRange:[.2,.6,1.2,1.5]})}]}}/>
      <Animated.View style={{position:'absolute',left:0,top:0,width:18,height:18,
        backgroundColor:ballColor,borderRadius:99,borderWidth:2,borderColor:'rgba(255,255,255,.92)',
        shadowColor:trailColor,shadowOpacity:.98,shadowRadius:10,elevation:6,opacity:ballOpacity,
        transform:[{translateX:movingX(0)},{translateY:movingY(0)},{scale}]}}/>
      {flight.kind==='perfect'&&<Animated.View style={{position:'absolute',top:height*.61,left:width*.48-33,width:76,height:76,
        borderRadius:99,borderWidth:3,borderColor:C.gold,
        opacity:progress.interpolate({inputRange:[0,.035,.09,.2,1],outputRange:[0,.95,.55,0,0]}),
        transform:[{scale:progress.interpolate({inputRange:[0,.12,1],outputRange:[.3,2.4,2.4]})}]}}/>}
      <Animated.View style={{position:'absolute',top:height*.19,left:12,right:12,alignItems:'center',
        opacity:progress.interpolate({inputRange:[0,.07,.87,1],outputRange:[0,1,1,.1]})}}>
        <View style={{paddingHorizontal:16,paddingVertical:9,borderRadius:99,
          backgroundColor:'rgba(5,25,41,.82)',borderWidth:1,borderColor:'rgba(255,255,255,.25)'}}>
          <Text style={{color:flight.kind==='perfect'?C.gold:'#FFF',fontSize:12,fontWeight:'900',letterSpacing:.8}}>{caption}</Text>
        </View>
      </Animated.View>
    </View>
  );
});


// ─── Results — quick reward reveal, no fake online ranking ──────────────────
function ResultScreen({shot,state,onAgain,onUpgrade,onHome}:{shot:ShotResult;state:GameState;onAgain:()=>void;onUpgrade:()=>void;onHome:()=>void}) {
  const color=shot.kind==='perfect'?C.accent:shot.kind==='hook'||shot.kind==='slice'?C.orange:C.gold;
  const share=()=>Share.share({message:`I sent a ${money(shot.dist)}-yard drive in Long Drive King. Can you top it?`}).catch(()=>{});
  return (
    <ScrollView style={S.page} contentContainerStyle={{padding:13,paddingBottom:45}} showsVerticalScrollIndicator={false}>
      <View style={{minHeight:310,borderRadius:25,overflow:'hidden',borderWidth:2,borderColor:shot.isRecord?C.gold:C.borderSt}}>
        <ImageBackground source={ARCADE_FLIGHT} style={{flex:1,minHeight:310}} resizeMode="cover">
          <LinearGradient colors={['rgba(5,29,65,.70)','rgba(9,35,63,.22)','rgba(5,27,50,.96)']} style={StyleSheet.absoluteFill}/>
          <View style={{padding:19,alignItems:'center',justifyContent:'center',flex:1}}>
            <Text style={{fontSize:14,fontWeight:'900',color:shot.isRecord?C.gold:C.accent,letterSpacing:2}}>{shot.isRecord?'👑 NEW PERSONAL BEST!':'DRIVE COMPLETE!'}</Text>
            <Text style={{color:'white',fontSize:72,fontWeight:'900',letterSpacing:-3,textShadowColor:'#0D3854',textShadowRadius:15,marginTop:10}}>{money(shot.dist)}<Text style={{fontSize:22}}> yd</Text></Text>
            <Text style={{color:color,fontSize:19,fontWeight:'900',letterSpacing:1}}>{shot.strikeLabel}</Text>
            <View style={{marginTop:18,backgroundColor:'#092B4ABF',borderRadius:20,paddingHorizontal:18,paddingVertical:10}}><Text style={{fontSize:22,fontWeight:'900',color:C.gold}}>🪙 +{money(shot.coins)} COINS</Text></View>
          </View>
        </ImageBackground>
      </View>
      <View style={{flexDirection:'row',gap:9,marginTop:10}}>
        {[{label:'CARRY',v:`${money(shot.carry)} yd`,c:C.blue},{label:'ROLL',v:`${money(shot.roll)} yd`,c:C.accent},{label:'BEST',v:`${money(state.bestDist)} yd`,c:C.gold}].map(x=><View key={x.label} style={{flex:1,padding:12,backgroundColor:C.bgPanel,borderRadius:16,borderWidth:1,borderColor:C.borderSt,alignItems:'center'}}><Text style={{fontWeight:'900',color:x.c,fontSize:16}}>{x.v}</Text><Text style={{color:C.muted,fontSize:9,fontWeight:'900',marginTop:4}}>{x.label}</Text></View>)}
      </View>
      {shot.bonuses.length>0&&<View style={{marginTop:10,padding:12,backgroundColor:C.bgPanel,borderRadius:18,borderWidth:1,borderColor:C.borderSt}}><Text style={{color:C.text,fontWeight:'900',fontSize:12,marginBottom:5}}>DRIVE HIGHLIGHTS</Text>{shot.bonuses.map((b,i)=><View key={i} style={S.rowBetween}><Text style={{color:b.color,fontWeight:'900',paddingVertical:3}}>{b.text}</Text><Text style={{color:C.gold,fontWeight:'900'}}>{b.coins?`+${b.coins} 🪙`:''}</Text></View>)}</View>}
      <TouchableOpacity onPress={onAgain} activeOpacity={0.85} style={{marginTop:12}}><LinearGradient colors={[C.accent,'#22C968']} style={{alignItems:'center',borderRadius:20,paddingVertical:18,borderWidth:2,borderColor:'#B0FFD0'}}><Text style={{fontSize:26,fontWeight:'900',color:'#063326'}}>⛳ SWING AGAIN!</Text><Text style={{fontSize:11,fontWeight:'800',color:'#17603F',marginTop:3}}>BEAT YOUR BEST DRIVE</Text></LinearGradient></TouchableOpacity>
      <View style={{flexDirection:'row',gap:8,marginTop:9}}>
        <TouchableOpacity onPress={onUpgrade} style={S.secondaryGameBtn}><Text style={[S.secondaryGameTxt,{color:C.gold}]}>⚡ UPGRADES</Text></TouchableOpacity>
        <TouchableOpacity onPress={share} style={S.secondaryGameBtn}><Text style={S.secondaryGameTxt}>↗ SHARE</Text></TouchableOpacity>
        <TouchableOpacity onPress={onHome} style={S.secondaryGameBtn}><Text style={S.secondaryGameTxt}>HOME</Text></TouchableOpacity>
      </View>
    </ScrollView>
  );
}

// ─── Garage: bold arcade power cards and direct return to a shot ─────────────
function UpgradesScreen({state,upgrades,onBuy,onPlay}:{state:GameState;upgrades:Upgrade[];onBuy:(k:UpgradeKey)=>void;onPlay:()=>void}) {
  const icons:Record<UpgradeKey,string>={power:'💪',bounce:'🏀',control:'🎯',spin:'🌀',roll:'⚡',wind:'💨',earnings:'🪙'};
  return (
    <ScrollView style={S.page} contentContainerStyle={{padding:14,paddingBottom:112}} showsVerticalScrollIndicator={false}>
      <View style={S.rowBetween}><View><Text style={[S.kicker,{color:C.gold}]}>BUILD THE BIGGEST DRIVE</Text><Text style={{color:'white',fontSize:32,fontWeight:'900'}}>UPGRADES</Text></View><View style={S.gameCoinPill}><Text style={[S.gameCoinTxt,{color:C.gold}]}>🪙 {money(state.coins)}</Text></View></View>
      <TouchableOpacity onPress={onPlay} style={{borderRadius:18,overflow:'hidden',marginVertical:12}}><LinearGradient colors={[C.accent,'#29CF6A']} style={{padding:14,alignItems:'center'}}><Text style={{color:'#053923',fontWeight:'900',fontSize:18}}>⛳ TEE OFF AGAIN</Text></LinearGradient></TouchableOpacity>
      {upgrades.map(u=>{
        const maxed=u.level>=u.max;const cost=upgCost(u,u.level);const affordable=state.coins>=cost;
        return <View key={u.key} style={{backgroundColor:C.bgPanel,padding:13,borderRadius:20,marginBottom:9,borderWidth:1,borderColor:affordable&&!maxed?u.color+'77':C.borderSt}}>
          <View style={{flexDirection:'row',alignItems:'center',gap:12}}>
            <View style={{width:54,height:54,borderRadius:16,alignItems:'center',justifyContent:'center',backgroundColor:u.color+'25',borderWidth:1,borderColor:u.color+'88'}}><Text style={{fontSize:30}}>{icons[u.key]}</Text></View>
            <View style={{flex:1}}><Text style={{color:C.text,fontWeight:'900',fontSize:18}}>{u.label} <Text style={{fontSize:12,color:u.color}}>LV {u.level}</Text></Text><Text numberOfLines={1} style={{color:C.muted,fontSize:11,marginTop:2}}>{u.desc}</Text><View style={{flexDirection:'row',gap:3,marginTop:9}}>{Array.from({length:15}).map((_,i)=><View key={i} style={{flex:1,height:7,borderRadius:3,backgroundColor:i<u.level?u.color:'#31526B'}}/>)}</View></View>
            <TouchableOpacity onPress={()=>onBuy(u.key)} disabled={maxed||!affordable} style={{minWidth:79,alignItems:'center',justifyContent:'center',paddingHorizontal:8,paddingVertical:13,borderRadius:13,backgroundColor:!maxed&&affordable?C.accent:'#31526B'}}><Text style={{fontWeight:'900',fontSize:12,color:!maxed&&affordable?'#073B27':'#B3C9DB'}}>{maxed?'MAX':`🪙 ${money(cost)}`}</Text></TouchableOpacity>
          </View>
          {!maxed&&<Text style={{color:u.color,fontWeight:'800',fontSize:10,marginTop:7}}>NEXT: {upgradeImpact(u.key,u.level)}</Text>}
        </View>;
      })}
      <Text style={{textAlign:'center',fontSize:11,color:C.muted,marginTop:4}}>Upgrade with coins earned from drives. No real-money purchase required.</Text>
    </ScrollView>
  );
}

// ─── Worlds — visual destinations with cumulative distance thresholds ─────────
function WorldsScreen({state,onSelect}:{state:GameState;onSelect:(i:number)=>void}) {
  return (
    <ScrollView style={S.page} contentContainerStyle={{padding:14,paddingBottom:108}} showsVerticalScrollIndicator={false}>
      <View><Text style={[S.kicker,{color:C.gold}]}>ARCADE DESTINATIONS</Text><Text style={{fontSize:29,fontWeight:'900',color:C.text}}>EXPLORE WORLDS!</Text><Text style={{color:C.muted,fontSize:12,marginBottom:14}}>Earn lifetime yards to unlock a new world. {money(state.totalYards)} yd driven.</Text></View>
      {WORLDS.map((w,idx)=>{
        const unlocked=state.totalYards>=w.unlockDist;const selected=state.selectedWorld===idx;
        return <TouchableOpacity key={w.id} onPress={()=>onSelect(idx)} activeOpacity={0.9} style={{height:162,marginBottom:12,backgroundColor:C.bgCard,borderRadius:22,overflow:'hidden',borderWidth:selected?3:2,borderColor:selected?C.accent:C.borderSt}}>
          <ImageBackground source={ARCADE_WORLDS[idx]} resizeMode="cover" style={{flex:1}}>
            <LinearGradient colors={['rgba(9,25,52,.67)','rgba(9,27,48,.05)','rgba(6,24,47,.8)']} style={StyleSheet.absoluteFill}/>
            <View style={{padding:13,flex:1,justifyContent:'space-between'}}>
              <View style={S.rowBetween}><Text style={{fontSize:19,fontWeight:'900',color:'white',textShadowColor:'#082F4C',textShadowRadius:9}}>{w.emoji} {w.name}</Text><Text style={{backgroundColor:selected?C.accent:'#12344AC9',color:selected?'#073A26':'white',paddingHorizontal:12,paddingVertical:6,borderRadius:12,fontWeight:'900',fontSize:11}}>{selected?'ACTIVE':unlocked?'PLAY':'🔒 LOCKED'}</Text></View>
              <View><Text style={{color:'#EDF9FF',fontWeight:'800',fontSize:11,marginBottom:5}}>{w.traits.slice(0,2).join(' · ')}</Text>{!unlocked?<><ProgressBar value={state.totalYards/w.unlockDist} color={C.gold}/><Text style={{color:C.gold,fontWeight:'900',marginTop:5,fontSize:11}}>DRIVE {money(w.unlockDist-state.totalYards)} MORE TOTAL YARDS</Text></>:<Text style={{color:C.accent,fontWeight:'900',fontSize:12}}>CARRY ×{w.carryMult.toFixed(2)}  ·  ROLL ×{w.rollMult.toFixed(2)}</Text>}</View>
            </View>
          </ImageBackground>
        </TouchableOpacity>;
      })}
    </ScrollView>
  );
}

// ─── Locker ───────────────────────────────────────────────────────────────────
function LockerScreen({state,onUse}:{state:GameState;onUse:(item:LockerItem)=>void}) {
  const [tab,setTab]=useState<'Driver'|'Ball'|'Trail'|'Impact'>('Driver');
  const types:Array<'Driver'|'Ball'|'Trail'|'Impact'>=['Driver','Ball','Trail','Impact'];
  const tabEmoji:Record<string,string>={Driver:'🏌️',Ball:'⛳',Trail:'✨',Impact:'💥'};
  return (
    <ScrollView style={S.page} contentContainerStyle={S.pageContent} showsVerticalScrollIndicator={false}>
      <PageHeader title="LOCKER" sub="Gear that actually changes how you play" right={`🪶 ${money(state.birdies)}`}/>
      <View style={{flexDirection:'row',gap:8,marginBottom:12}}>
        <View style={{flexDirection:'row',alignItems:'center',gap:5,backgroundColor:C.bgCard,borderRadius:12,paddingHorizontal:10,paddingVertical:6}}>
          <Text style={{fontSize:14}}>🪙</Text><Text style={{fontSize:11,color:C.muted,fontWeight:'700'}}>Coins (free)</Text>
        </View>
        <View style={{flexDirection:'row',alignItems:'center',gap:5,backgroundColor:'rgba(201,123,255,0.12)',borderRadius:12,paddingHorizontal:10,paddingVertical:6,borderWidth:1,borderColor:C.birdie+'44'}}>
          <Text style={{fontSize:14}}>🪶</Text><Text style={{fontSize:11,color:C.birdie,fontWeight:'700'}}>Birdies (earned)</Text>
        </View>
      </View>
      <View style={S.tabBar}>
        {types.map(t=>(
          <TouchableOpacity key={t} style={[S.tabItem,tab===t&&S.tabItemActive]} onPress={()=>setTab(t)}>
            <Text style={{fontSize:tab===t?14:12}}>{tabEmoji[t]}</Text>
            <Text style={[S.tabTxt,tab===t&&S.tabTxtActive]}>{t.toUpperCase()}</Text>
          </TouchableOpacity>
        ))}
      </View>
      <View style={S.lockerGrid}>
        {LOCKER_ITEMS.filter(i=>i.type===tab).map(item=>{
          const owned=state.unlockedLocker.includes(item.id); const equipped=state.equipped[item.type]===item.id;
          const isPremium=!!item.birdies;
          const costLabel=equipped?'EQUIPPED':owned?'OWNED':item.premium?'FUTURE REWARD':isPremium?`🪶 ${money(item.birdies!)}`:`🪙 ${money(item.cost||0)}`;
          const costColor=equipped?C.accent:owned?C.muted:item.premium?C.gold:isPremium?C.birdie:C.text;
          const bonusTxt=[(item.powerBonus?`+${item.powerBonus} PWR`:''),(item.rollBonus?`+${item.rollBonus} ROLL`:''),(item.accuracyBonus?`+${item.accuracyBonus} ACC`:'')].filter(Boolean).join(' ');
          return (
            <TouchableOpacity key={item.id} style={[S.lockerItem,{borderColor:equipped?C.accent:isPremium?C.birdie+'88':RARITY_BORDER[item.rarity]}]} onPress={()=>onUse(item)}>
              <View style={S.rowBetween}>
                <Text style={[S.rarityBadge,{color:isPremium?C.birdie:RARITY_BORDER[item.rarity]}]}>{item.rarity.toUpperCase()}</Text>
                <View style={{flexDirection:'row',gap:3}}>{item.reactive&&<Text style={[S.rarityBadge,{color:C.gold}]}>REACTIVE</Text>}{equipped&&<Text style={[S.rarityBadge,{color:C.accent}]}>ON</Text>}</View>
              </View>
              <View style={S.lockerIconArea}>
                <Text style={{fontSize:34}}>{item.type==='Driver'?'🏌️':item.type==='Ball'?'⛳':item.type==='Trail'?'✨':'💥'}</Text>
                {item.reactive&&<View style={{position:'absolute',right:6,top:6,width:8,height:8,borderRadius:4,backgroundColor:C.gold}}/>}
              </View>
              <Text style={S.lockerItemName}>{item.name}</Text>
              {bonusTxt!==''&&<Text style={{fontSize:9,color:C.accent,fontWeight:'700',marginTop:2}}>{bonusTxt}</Text>}
              <Text style={[S.cardSub,{marginTop:3,fontSize:10,fontWeight:'700',color:costColor}]}>{costLabel}</Text>
            </TouchableOpacity>
          );
        })}
      </View>
    </ScrollView>
  );
}

// ─── Challenges ───────────────────────────────────────────────────────────────
function ChallengesScreen({state,onClaimPrize}:{state:GameState;onClaimPrize:()=>void}) {
  const today=todayStr();
  const dc=state.dailyChallenge.date===today?state.dailyChallenge:{yardsDriven:0,perfectStrikes:0,shotsPlayed:0,prizeCollected:false};
  const yPct=Math.min(1,dc.yardsDriven/DAILY_YARD_GOAL);
  const pPct=Math.min(1,dc.perfectStrikes/DAILY_PERFECTS_GOAL);
  const sPct=Math.min(1,dc.shotsPlayed/DAILY_SHOTS_GOAL);
  const allDone=yPct>=1&&pPct>=1&&sPct>=1;
  return (
    <ScrollView style={S.page} contentContainerStyle={S.pageContent} showsVerticalScrollIndicator={false}>
      <PageHeader title="CHALLENGES" sub="Daily goals and lifetime milestones"/>
      <View style={[S.card,{marginBottom:12}]}>
        <Text style={[S.kicker,{color:C.accent}]}>TODAY'S CHALLENGES</Text>
        <Text style={[S.cardTitle,{fontSize:20,marginBottom:12}]}>Daily Drive Gauntlet</Text>
        <ChalBar label={`Drive ${money(DAILY_YARD_GOAL)} total yards`} icon="🏌️" current={dc.yardsDriven} goal={DAILY_YARD_GOAL} unit="yds" color={C.accent}/>
        <ChalBar label={`${DAILY_PERFECTS_GOAL} perfect strikes`} icon="🎯" current={dc.perfectStrikes} goal={DAILY_PERFECTS_GOAL} unit="" color={C.orange}/>
        <ChalBar label={`${DAILY_SHOTS_GOAL} drives played`} icon="🔥" current={dc.shotsPlayed} goal={DAILY_SHOTS_GOAL} unit="" color={C.blue}/>
        {allDone&&!dc.prizeCollected?(
          <TouchableOpacity onPress={onClaimPrize} activeOpacity={0.88} style={{marginTop:14}}>
            <LinearGradient colors={[C.gold,C.gold2]} style={{borderRadius:18,paddingVertical:16,alignItems:'center'}}>
              <Text style={{fontWeight:'900',fontSize:18,color:'#1A1100'}}>🏆 CLAIM DAILY PRIZE</Text>
              <Text style={{fontWeight:'700',fontSize:12,color:'#1A1100',opacity:0.8,marginTop:2}}>300 Coins + 20 Birdies</Text>
            </LinearGradient>
          </TouchableOpacity>
        ):dc.prizeCollected?(
          <View style={{marginTop:14,padding:14,borderRadius:18,backgroundColor:C.bgElev,alignItems:'center'}}>
            <Text style={{color:C.accent,fontWeight:'900',fontSize:15}}>✓ Prize Collected — Come Back Tomorrow</Text>
          </View>
        ):(
          <View style={{marginTop:14,padding:14,borderRadius:18,backgroundColor:C.bgElev,alignItems:'center'}}>
            <Text style={{color:C.muted,fontWeight:'700',fontSize:13}}>Prize: 300 Coins + 20 Birdies</Text>
          </View>
        )}
      </View>
      <View style={[S.card,{marginBottom:12,borderColor:C.blue+'55'}]}>
        <Text style={[S.kicker,{color:C.blue}]}>WEEKLY CHALLENGE</Text>
        <Text style={[S.cardTitle,{fontSize:18,marginBottom:4}]}>20-Drive Distance Sprint</Text>
        <Text style={S.cardSub}>Lifetime milestones: play 20 drives and accumulate 7,500 yards across your shots.</Text>
        <ChalBar label="20 drives this sprint" icon="🏁" current={Math.min(state.shots,20)} goal={20} unit="" color={C.blue}/>
        <ChalBar label="7,500 total lifetime yards" icon="📈" current={state.totalYards} goal={7500} unit="yds" color={C.accent}/>
      </View>
      <View style={[S.card,{borderColor:C.magenta+'55'}]}>
        <Text style={[S.kicker,{color:C.magenta}]}>SEASON TRACK</Text>
        <Text style={[S.cardTitle,{fontSize:18,marginBottom:4}]}>King Meter</Text>
        <Text style={S.cardSub}>A local season score that rewards personal bests, perfect strikes, and consistency until online accounts are added.</Text>
        <View style={{marginTop:10,padding:12,borderRadius:14,backgroundColor:C.bgElev,alignItems:'center'}}>
          <Text style={{color:C.magenta,fontWeight:'900',fontSize:22}}>{money(state.bestDist*3 + state.stats.perfects*250 + state.shots*20)}</Text>
          <Text style={[S.kicker,{marginBottom:0,marginTop:2}]}>KING METER SCORE</Text>
        </View>
      </View>
    </ScrollView>
  );
}
function ChalBar({label,icon,current,goal,unit,color}:{label:string;icon:string;current:number;goal:number;unit:string;color:string}) {
  const pct=Math.min(1,current/goal); const done=pct>=1;
  return (
    <View style={{marginBottom:12}}>
      <View style={{flexDirection:'row',justifyContent:'space-between',alignItems:'center',marginBottom:5}}>
        <View style={{flexDirection:'row',alignItems:'center',gap:6}}>
          <Text style={{fontSize:15}}>{done?'✅':icon}</Text>
          <Text style={[S.cardSub,{fontSize:12,color:done?color:C.muted}]}>{label}</Text>
        </View>
        <Text style={{fontSize:11,fontWeight:'800',color}}>{unit?`${money(current)}/${money(goal)} ${unit}`:`${current}/${goal}`}</Text>
      </View>
      <ProgressBar value={pct} color={color}/>
    </View>
  );
}

// ─── Friends Hub ──────────────────────────────────────────────────────────────
function FriendsScreen({state}:{state:GameState}) {
  const [tab,setTab]=useState<'leaderboard'|'challenge'|'add'>('leaderboard');
  const lb=[{id:'you',name:'YOU',bestDist:state.bestDist,emoji:'🏌️'},...state.friends].sort((a,b)=>b.bestDist-a.bestDist);
  const shareInvite=()=>Share.share({message:'Play Long Drive King with me! Can you beat my drive? 🏌️'}).catch(()=>{});
  const shareDuel=(f:FriendEntry)=>Share.share({message:`I’m taking on ${f.name}'s ${money(f.bestDist)}y drive in Long Drive King. Can you beat both of us? 🏌️`}).catch(()=>{});
  return (
    <ScrollView style={S.page} contentContainerStyle={S.pageContent} showsVerticalScrollIndicator={false}>
      <PageHeader title="RIVALS" sub="Practice rivals (fictional) · not online rankings"/>
      <View style={[S.tabBar,{marginBottom:14}]}>
        {(['leaderboard','challenge','add'] as const).map(t=>(
          <TouchableOpacity key={t} style={[S.tabItem,tab===t&&S.tabItemActive]} onPress={()=>setTab(t)}>
            <Text style={[S.tabTxt,tab===t&&S.tabTxtActive]}>{t==='leaderboard'?'🏆 BOARD':t==='challenge'?'⚔️ DUEL':'➕ ADD'}</Text>
          </TouchableOpacity>
        ))}
      </View>
      {tab==='leaderboard' && (
        <>
          <Text style={[S.kicker,{marginBottom:10}]}>FICTIONAL PRACTICE RIVALS · OFFLINE</Text>
          {lb.map((f,i)=>{
            const isYou=f.id==='you';
            return (
              <View key={f.id} style={[S.card,{flexDirection:'row',alignItems:'center',gap:12,marginBottom:9,borderColor:isYou?C.accent+'66':C.border}]}>
                <Text style={{fontSize:20,fontWeight:'900',color:i===0?C.gold:C.muted,width:28,textAlign:'center'}}>{i===0?'🥇':i===1?'🥈':i===2?'🥉':`${i+1}`}</Text>
                <Text style={{fontSize:24}}>{f.emoji}</Text>
                <View style={{flex:1}}><Text style={[S.cardTitle,{color:isYou?C.accent:C.text}]}>{f.name}</Text><Text style={S.cardSub}>Best drive</Text></View>
                <Text style={{fontWeight:'900',fontSize:19,color:isYou?C.accent:C.text}}>{money(f.bestDist)}<Text style={{fontSize:10,color:C.muted}}> yds</Text></Text>
              </View>
            );
          })}
        </>
      )}
      {tab==='challenge' && (
        <>
          <Text style={[S.kicker,{marginBottom:10}]}>CHALLENGE A FRIEND</Text>
          {state.friends.map(f=>(
            <View key={f.id} style={[S.card,{flexDirection:'row',alignItems:'center',gap:12,marginBottom:9}]}>
              <Text style={{fontSize:24}}>{f.emoji}</Text>
              <View style={{flex:1}}><Text style={S.cardTitle}>{f.name}</Text><Text style={S.cardSub}>Best: {money(f.bestDist)} yds</Text></View>
              <TouchableOpacity onPress={()=>shareDuel(f)} style={{backgroundColor:C.blue+'22',borderWidth:1,borderColor:C.blue+'88',borderRadius:12,paddingHorizontal:14,paddingVertical:9}}>
                <Text style={{color:C.blue,fontWeight:'900',fontSize:12}}>DUEL</Text>
              </TouchableOpacity>
            </View>
          ))}
          <View style={{marginTop:8,padding:14,borderRadius:18,backgroundColor:C.bgCard,borderWidth:1,borderColor:C.border,alignItems:'center'}}>
            <Text style={{color:C.muted,fontSize:12,fontWeight:'700',textAlign:'center',lineHeight:18}}>This build uses shareable duel cards and local rivals. Real-time accounts can be added later without changing the core game loop.</Text>
          </View>
        </>
      )}
      {tab==='add' && (
        <>
          <Text style={[S.kicker,{marginBottom:10}]}>INVITE FRIENDS</Text>
          <View style={[S.card,{alignItems:'center',padding:24,marginBottom:12}]}>
            <Text style={{fontSize:46,marginBottom:12}}>🔗</Text>
            <Text style={[S.cardTitle,{textAlign:'center',fontSize:20,marginBottom:8}]}>Share Invite Link</Text>
            <Text style={[S.cardSub,{textAlign:'center',lineHeight:20,marginBottom:18}]}>Invite friends to compare screenshots of personal drives. Live leaderboards are not enabled yet.</Text>
            <TouchableOpacity onPress={shareInvite} activeOpacity={0.88} style={{width:'100%'}}>
              <LinearGradient colors={[C.blue,'#2E7CE0']} style={{borderRadius:18,paddingVertical:16,alignItems:'center'}}>
                <Text style={{fontWeight:'900',fontSize:17,color:C.text}}>📣 SEND INVITE</Text>
              </LinearGradient>
            </TouchableOpacity>
          </View>
          <View style={[S.card,{borderColor:C.muted+'33'}]}>
            <Text style={[S.kicker,{color:C.muted}]}>ACCOUNT ROADMAP</Text>
            <Text style={[S.cardTitle,{marginBottom:6}]}>Friend Codes & Real-Time Duels</Text>
            <Text style={S.cardSub}>For this free launch build, invites use sharing and rival scores. Account-based friend codes can be added after the gameplay loop proves retention.</Text>
          </View>
        </>
      )}
    </ScrollView>
  );
}

// ─── Store ────────────────────────────────────────────────────────────────────
function StoreScreen() {
  return (
    <ScrollView style={S.page} contentContainerStyle={S.pageContent} showsVerticalScrollIndicator={false}>
      <PageHeader title="REWARDS" sub="Everything is earned by playing" right="FREE"/>

      <LinearGradient colors={['rgba(78,224,115,0.18)','rgba(78,224,115,0.04)']} style={S.founderCard}>
        <Text style={[S.kicker,{color:C.accent}]}>YOUR GAME, YOUR PROGRESS</Text>
        <Text style={S.founderTitle}>EVERY DRIVE COUNTS</Text>
        <Text style={S.cardSub}>Earn coins, unlock clubs, and chase big records. Free rewards are available as you play.</Text>
      </LinearGradient>

      <Text style={[S.kicker,{marginBottom:10,color:C.gold}]}>FREE REWARD LOOP</Text>
      <View style={[S.storeCard,{borderColor:C.gold+'55'}]}>
        <View style={[S.storeIcon,{backgroundColor:C.gold+'22'}]}><Text style={{fontSize:22}}>🎁</Text></View>
        <View style={{flex:1}}><Text style={S.cardTitle}>Daily Gift</Text><Text style={S.cardSub}>Claim a free reward every 8 hours from the home screen.</Text></View>
      </View>
      <View style={[S.storeCard,{borderColor:C.accent+'55'}]}>
        <View style={[S.storeIcon,{backgroundColor:C.accent+'22'}]}><Text style={{fontSize:22}}>🎯</Text></View>
        <View style={{flex:1}}><Text style={S.cardTitle}>Daily Challenge Prize</Text><Text style={S.cardSub}>Earn 300 Coins + 20 Birdies after completing the daily distance goal.</Text></View>
      </View>
      <View style={[S.storeCard,{borderColor:C.birdie+'55'}]}>
        <View style={[S.storeIcon,{backgroundColor:C.birdie+'22'}]}><Text style={{fontSize:22}}>🔒</Text></View>
        <View style={{flex:1}}><Text style={S.cardTitle}>Launch Locker</Text><Text style={S.cardSub}>Unlock cosmetics with earned Coins and Birdies. Future rewards are hidden from purchase flow in this build.</Text></View>
      </View>

    </ScrollView>
  );
}

// ─── Settings / About ─────────────────────────────────────────────────────────
function SettingsScreen({onBack,onAbout,onReset}:{onBack:()=>void;onAbout:()=>void;onReset:()=>void}) {
  return (
    <ScrollView style={S.page} contentContainerStyle={S.pageContent} showsVerticalScrollIndicator={false}>
      <View style={S.settingsHeader}>
        <TouchableOpacity style={S.backBtn} onPress={onBack}><Text style={S.backBtnTxt}>‹</Text></TouchableOpacity>
        <Text style={S.pageTitle}>SETTINGS</Text>
        <View style={{width:40}}/>
      </View>
      <SGroup label="GAME"><SRow label="Send Feedback" detail={SUPPORT_EMAIL} chevron onPress={sendFeedback}/><SRow label="Build Version" detail={BUILD_VERSION}/><SRow label="In-App Purchases" detail="Disabled" last/></SGroup>
      <SGroup label="ABOUT"><SRow label="Built by GolfDock" chevron onPress={onAbout}/><SRow label="Privacy Policy" chevron onPress={()=>openLink(PRIVACY_URL)}/><SRow label="Terms of Service" chevron onPress={()=>openLink(TERMS_URL)}/><SRow label="Contact Support" detail={SUPPORT_EMAIL} chevron onPress={sendFeedback} last/></SGroup>
      <SGroup label="LOCAL DATA"><SRow label="Progress saves on this device" detail="Local"/><SRow label="Reset local save" danger onPress={onReset} last/></SGroup>
    </ScrollView>
  );
}
function SGroup({label,children}:{label:string;children:React.ReactNode}) {
  return (<View style={{marginBottom:18}}><Text style={[S.kicker,{marginBottom:8}]}>{label}</Text><View style={S.settingsGroup}>{children}</View></View>);
}
function SRow({label,detail,chevron,onPress,danger,last}:{label:string;detail?:string;chevron?:boolean;onPress?:()=>void;danger?:boolean;last?:boolean}) {
  return (<TouchableOpacity style={[S.settingsRow,!last&&{borderBottomWidth:1,borderBottomColor:C.border}]} onPress={onPress} activeOpacity={0.7}><Text style={[S.settingsRowLabel,danger&&{color:C.danger}]}>{label}</Text>{detail&&<Text style={S.settingsDetail}>{detail}</Text>}{chevron&&<Text style={{color:C.muted}}>›</Text>}</TouchableOpacity>);
}
function AboutScreen({onBack}:{onBack:()=>void}) {
  return (
    <ScrollView style={S.page} contentContainerStyle={[S.pageContent,{paddingBottom:60}]} showsVerticalScrollIndicator={false}>
      <View style={S.settingsHeader}>
        <TouchableOpacity style={S.backBtn} onPress={onBack}><Text style={S.backBtnTxt}>‹</Text></TouchableOpacity>
        <Text style={S.pageTitle}>ABOUT</Text><View style={{width:40}}/>
      </View>
      <View style={{alignItems:'center',marginBottom:22}}>
        <LinearGradient colors={[C.accent,C.accent2]} style={S.aboutLogo}><Text style={{fontSize:36}}>⛳</Text></LinearGradient>
      </View>
      <Text style={[S.homeTitle,{textAlign:'center',fontSize:26,marginBottom:12}]}>BUILT BY GOLFDOCK</Text>
      <Text style={[S.cardSub,{textAlign:'center',fontSize:14,lineHeight:22,marginBottom:24}]}>Long Drive King is a game from <Text style={{color:C.accent,fontWeight:'700'}}>GolfDock</Text> — a platform for real golfers, leagues, skins, and group play.</Text>
      <TouchableOpacity onPress={sendFeedback}><LinearGradient colors={[C.accent,C.accent2]} style={S.playBtn}><Text style={S.playBtnText}>SEND FEEDBACK</Text></LinearGradient></TouchableOpacity>
    </ScrollView>
  );
}

// ─── Bottom Nav ───────────────────────────────────────────────────────────────
function BottomNav({active,onGo}:{active:Screen;onGo:(s:Screen)=>void}) {
  const tabs:[Screen,string,string][]=[
    ['home','HOME','🏠'],['upgrades','UPGRADES','⚡'],['worlds','WORLDS','🗺️'],
    ['locker','LOCKER','🏌️'],['challenges','GOALS','🏆'],
  ];
  return (
    <View style={S.navWrap}>
      <View style={S.navBar}>
        {tabs.map(([key,label,icon])=>{
          const isActive=active===key;
          return (
            <TouchableOpacity key={key} style={[S.navItem,isActive&&S.navItemActive]} onPress={()=>onGo(key)}>
              <Text style={{fontSize:14}}>{icon}</Text>
              <Text style={[S.navLabel,isActive&&S.navLabelActive]}>{label}</Text>
            </TouchableOpacity>
          );
        })}
      </View>
    </View>
  );
}

// ─── Shared UI ────────────────────────────────────────────────────────────────
function PageHeader({title,sub,right}:{title:string;sub?:string;right?:string}) {
  return (
    <View style={{flexDirection:'row',alignItems:'flex-start',marginBottom:12,gap:10}}>
      <View style={{flex:1}}><Text style={S.kicker}>LONG DRIVE KING</Text><Text style={S.pageTitle}>{title}</Text>{sub&&<Text style={S.cardSub}>{sub}</Text>}</View>
      {right&&<Text style={[S.cardSub,{color:C.gold,fontWeight:'800',fontSize:12,marginTop:8}]}>{right}</Text>}
    </View>
  );
}
function ProgressBar({value,color=C.accent}:{value:number;color?:string}) {
  return (<View style={S.progressTrack}><View style={[S.progressFill,{width:`${clamp(value,0,1)*100}%` as any,backgroundColor:color}]}/></View>);
}
// ─── Styles ───────────────────────────────────────────────────────────────────
const S = StyleSheet.create({
  safe:{flex:1,backgroundColor:C.bgDeep}, fill:{flex:1}, center:{flex:1,alignItems:'center',justifyContent:'center'},
  page:{flex:1,backgroundColor:C.bgDeep}, pageContent:{padding:14,paddingBottom:106},
  row:{flexDirection:'row',gap:10}, rowBetween:{flexDirection:'row',alignItems:'center',justifyContent:'space-between',gap:8},

  splashLogo:{width:88,height:88,borderRadius:26,alignItems:'center',justifyContent:'center',shadowColor:C.accent,shadowRadius:28,shadowOpacity:0.55},
  splashLogoText:{fontSize:26,fontWeight:'900',color:'#051A0E',letterSpacing:-1},
  splashTitle:{fontSize:52,fontWeight:'900',color:C.text,textAlign:'center',letterSpacing:0.5,lineHeight:54,marginBottom:14},
  splashSub:{fontSize:14,color:C.muted,fontWeight:'600',letterSpacing:1},
  splashBuilt:{marginTop:60,fontSize:11,color:C.dim,fontWeight:'800',letterSpacing:2},

  kicker:{fontSize:10,fontWeight:'900',color:C.muted,letterSpacing:1.5,textTransform:'uppercase',marginBottom:4},
  card:{backgroundColor:C.bgPanel,borderWidth:1,borderColor:C.border,borderRadius:20,padding:15},
  cardTitle:{fontSize:15,fontWeight:'800',color:C.text,letterSpacing:-0.2},
  cardSub:{fontSize:12,color:C.muted,fontWeight:'600',lineHeight:17,marginTop:2},
  displayNum:{fontSize:44,fontWeight:'900',color:C.text,letterSpacing:-1.5,lineHeight:46},
  progressTrack:{height:5,backgroundColor:C.bgElev,borderRadius:99,overflow:'hidden',marginTop:6},
  progressFill:{height:'100%',borderRadius:99},
  pageTitle:{fontSize:23,fontWeight:'900',color:C.text,letterSpacing:0.4},
  homeTitle:{fontSize:44,fontWeight:'900',color:C.text,letterSpacing:-1.5,lineHeight:46,marginBottom:16},

  gameTopBar:{flexDirection:'row',alignItems:'center',justifyContent:'space-between',paddingTop:6,marginBottom:10},
  gameCoinPill:{backgroundColor:'rgba(255,200,87,0.12)',borderWidth:1,borderColor:C.gold+'55',borderRadius:999,paddingHorizontal:13,paddingVertical:8},
  gameCoinTxt:{color:C.gold,fontWeight:'900',fontSize:14},
  gameIconBtn:{width:40,height:40,borderRadius:14,backgroundColor:C.bgCard,borderWidth:1,borderColor:C.borderSt,alignItems:'center',justifyContent:'center'},

  arcadeHeroWrap:{height:336,borderRadius:30,overflow:'hidden',borderWidth:1,borderColor:'rgba(255,255,255,0.10)',backgroundColor:C.bgPanel,position:'relative'},
  heroLiveBug:{position:'absolute',top:12,left:12,backgroundColor:C.danger,borderRadius:999,paddingHorizontal:10,paddingVertical:6,shadowColor:C.danger,shadowOpacity:0.36,shadowRadius:10},
  heroLiveBugTxt:{color:C.text,fontWeight:'900',fontSize:9,letterSpacing:1.1},
  heroPlayerCard:{position:'absolute',left:14,right:14,bottom:14,borderRadius:24,padding:14,backgroundColor:'rgba(5,10,18,0.76)',borderWidth:1,borderColor:'rgba(255,255,255,0.14)'},
  heroEyebrow:{color:C.accent,fontWeight:'900',fontSize:11,letterSpacing:1.8,marginBottom:4},
  heroTitle:{color:C.text,fontWeight:'900',fontSize:32,lineHeight:33,letterSpacing:-1.6},
  heroPlayBtn:{height:60,borderRadius:22,alignItems:'center',justifyContent:'center',shadowColor:C.accent,shadowOpacity:0.45,shadowRadius:16},
  heroPlayTxt:{color:'#051A0E',fontWeight:'900',fontSize:22,letterSpacing:1.8,lineHeight:26},
  heroPlaySub:{color:'#051A0E',opacity:0.74,fontWeight:'900',fontSize:9,letterSpacing:1.2},

  arcadeStatsStrip:{marginTop:10,flexDirection:'row',gap:8},
  arcadeStat:{flex:1,borderRadius:20,backgroundColor:C.bgPanel,borderWidth:1,borderColor:C.border,paddingVertical:12,alignItems:'center'},
  arcadeStatVal:{color:C.text,fontWeight:'900',fontSize:18,letterSpacing:-0.8},
  arcadeStatLbl:{color:C.dim,fontWeight:'900',fontSize:8,letterSpacing:1.0,marginTop:2},

  compactCard:{borderRadius:20,backgroundColor:C.bgPanel,borderWidth:1,padding:12,alignItems:'center'},
  compactCardVal:{fontSize:14,fontWeight:'900',marginTop:2},

  gameModeButton:{flex:1,minHeight:98,borderRadius:22,backgroundColor:C.bgPanel,borderWidth:1.3,padding:11,justifyContent:'space-between'},
  gameModeIcon:{width:38,height:38,borderRadius:13,alignItems:'center',justifyContent:'center',marginBottom:5},
  gameModeTitle:{fontWeight:'900',fontSize:16,letterSpacing:-0.5},
  gameModeSub:{color:C.muted,fontWeight:'700',fontSize:10,marginTop:2},

  unlockCardGame:{marginTop:10,padding:13,borderRadius:22,backgroundColor:C.bgPanel,borderWidth:1,borderColor:C.borderSt,flexDirection:'row',alignItems:'center',gap:10},
  upgradeReadyGame:{marginTop:10,padding:12,borderRadius:22,backgroundColor:C.bgPanel,borderWidth:1,borderColor:C.borderSt,flexDirection:'row',alignItems:'center',gap:10},
  storeTeaseGame:{marginTop:10,padding:12,borderRadius:22,backgroundColor:'rgba(255,200,87,0.08)',borderWidth:1,borderColor:C.gold+'55',flexDirection:'row',alignItems:'center',gap:10},
  recentCardGame:{marginTop:10,padding:12,borderRadius:22,backgroundColor:'rgba(78,224,115,0.06)',borderWidth:1,borderColor:C.accent+'38'},
  recentMini:{flex:1,borderRadius:15,backgroundColor:'rgba(255,255,255,0.045)',borderWidth:1,borderColor:'rgba(255,255,255,0.08)',paddingVertical:10,alignItems:'center'},
  smallBuyBtn:{paddingHorizontal:11,paddingVertical:8,borderRadius:12,minWidth:74,alignItems:'center'},
  smallBuyTxt:{fontSize:11,fontWeight:'800',color:'#070B14'},
  playBtn:{borderRadius:20,alignItems:'center',justifyContent:'center',paddingVertical:20},
  playBtnText:{fontSize:22,fontWeight:'900',color:'#051A0E',letterSpacing:1.5},

  ballFlight:{position:'absolute',backgroundColor:C.text,shadowColor:C.text,shadowOpacity:0.72,shadowRadius:10,elevation:8},
  bonusToast:{backgroundColor:'rgba(7,11,20,0.92)',borderWidth:1.5,borderRadius:999,paddingHorizontal:13,paddingVertical:7,marginBottom:3},
  bonusToastTxt:{fontWeight:'800',fontSize:12,letterSpacing:0.8},
  swingHint:{fontSize:9,fontWeight:'800',letterSpacing:1.2,color:C.muted},
  meterTrack:{height:20,borderRadius:10,overflow:'hidden',position:'relative',backgroundColor:C.danger,marginVertical:6},
  meterZone:{position:'absolute',top:0,bottom:0,backgroundColor:'rgba(255,255,255,0.22)',borderLeftWidth:2,borderRightWidth:2,borderColor:'rgba(255,255,255,0.75)'},
  meterNeedle:{position:'absolute',top:-3,bottom:-3,width:3,marginLeft:-1.5,backgroundColor:C.text,borderRadius:2,shadowColor:C.text,shadowOpacity:0.9,shadowRadius:6},
  meterLabel:{fontSize:8,fontWeight:'900',letterSpacing:1},
  gameHudShell:{flexDirection:'row',alignItems:'center',gap:8,backgroundColor:'rgba(4,8,15,0.62)',borderRadius:20,borderWidth:1,borderColor:'rgba(255,255,255,0.15)',padding:8},
  liveBadge:{backgroundColor:C.danger,paddingHorizontal:9,paddingVertical:7,borderRadius:14},
  liveBadgeTxt:{color:C.text,fontWeight:'900',fontSize:9,letterSpacing:1.1},
  gameHudTitle:{color:C.text,fontWeight:'900',fontSize:13,letterSpacing:-0.2},
  gameHudSub:{color:C.muted,fontWeight:'800',fontSize:9,letterSpacing:0.5,marginTop:1},
  rankBubble:{width:50,height:40,borderRadius:14,backgroundColor:'rgba(43,255,136,0.16)',borderWidth:1,borderColor:C.accent+'66',alignItems:'center',justifyContent:'center'},
  rankBubbleTxt:{color:C.accent,fontWeight:'900',fontSize:15,letterSpacing:-0.5},
  distancePlate:{marginTop:8,alignSelf:'center',minWidth:176,borderRadius:24,backgroundColor:'rgba(5,10,18,0.76)',borderWidth:1,borderColor:'rgba(255,255,255,0.16)',paddingHorizontal:18,paddingVertical:9,alignItems:'center'},
  distancePlateLabel:{color:C.accent,fontWeight:'900',fontSize:9,letterSpacing:1.4},
  distancePlateNum:{color:C.text,fontWeight:'900',fontSize:40,lineHeight:44,letterSpacing:-1.8},
  distancePlateUnit:{color:C.muted,fontWeight:'900',fontSize:11,letterSpacing:0.8},
  distancePlateTiny:{color:C.dim,fontWeight:'800',fontSize:9,marginTop:-2},
  arcadeSwingPanel:{position:'absolute',backgroundColor:'rgba(5,10,18,0.90)',borderWidth:1,borderRadius:18,padding:10,zIndex:40},
  playCloseBtn:{position:'absolute',top:52,right:12,width:36,height:36,borderRadius:18,backgroundColor:'rgba(5,10,18,0.70)',borderWidth:1,borderColor:'rgba(255,255,255,0.20)',alignItems:'center',justifyContent:'center',zIndex:60},
  fullScreenTapLayer:{position:'absolute',left:0,right:0,top:0,bottom:0,zIndex:6},

  recordBadge:{flexDirection:'row',alignItems:'center',backgroundColor:C.gold,paddingVertical:6,paddingHorizontal:14,borderRadius:999,marginBottom:10,shadowColor:C.gold,shadowOpacity:0.35,shadowRadius:12},
  recordBadgeTxt:{fontSize:12,fontWeight:'800',color:'#1A1100',letterSpacing:1.2},
  resultHeroGame:{minHeight:280,borderRadius:32,borderWidth:1,borderColor:'rgba(255,255,255,0.12)',padding:18,paddingTop:24,alignItems:'center',justifyContent:'center',overflow:'hidden',marginBottom:10},
  resultDistGame:{fontSize:92,fontWeight:'900',color:C.text,letterSpacing:-5,lineHeight:94},
  resultActionRow:{flexDirection:'row',gap:8,marginBottom:10},
  resultMiniGame:{flex:1,borderRadius:20,backgroundColor:C.bgPanel,borderWidth:1,borderColor:C.border,paddingVertical:12,alignItems:'center'},
  resultMiniVal:{color:C.text,fontWeight:'900',fontSize:17,letterSpacing:-0.7},
  resultMiniLbl:{color:C.dim,fontWeight:'900',fontSize:8,letterSpacing:1,marginTop:2},
  challengeCardGame:{padding:13,borderRadius:22,backgroundColor:'rgba(43,255,136,0.09)',borderWidth:1,borderColor:C.accent+'55',flexDirection:'row',alignItems:'center',gap:10,marginBottom:10},
  resultReplayCard:{backgroundColor:C.bgPanel,borderWidth:1,borderColor:C.borderSt,borderRadius:22,padding:14,marginBottom:10},
  hitAgainGameBtn:{borderRadius:26,height:70,alignItems:'center',justifyContent:'center',shadowColor:C.accent,shadowOpacity:0.45,shadowRadius:18},
  hitAgainGameTxt:{fontSize:26,fontWeight:'900',color:'#051A0E',letterSpacing:1.4,lineHeight:28},
  hitAgainGameSub:{color:'#051A0E',opacity:0.72,fontWeight:'900',fontSize:9,letterSpacing:1.3},
  secondaryGameBtn:{flex:1,borderRadius:20,backgroundColor:C.bgPanel,borderWidth:1,borderColor:C.borderSt,alignItems:'center',paddingVertical:15},
  secondaryGameTxt:{color:C.text,fontWeight:'900',fontSize:13,letterSpacing:1},

  upgradeCard:{backgroundColor:C.bgPanel,borderWidth:1,borderColor:C.border,borderRadius:18,padding:13,marginBottom:9,flexDirection:'row',alignItems:'center',gap:11},
  upgradeIcon:{width:46,height:46,borderRadius:15,alignItems:'center',justifyContent:'center',borderWidth:1},
  levelBadge:{paddingHorizontal:8,paddingVertical:2,borderRadius:6},
  levelBadgeTxt:{fontSize:11,fontWeight:'700'},
  buyBtn:{minWidth:80,paddingHorizontal:9,paddingVertical:11,borderRadius:12,alignItems:'center'},
  buyBtnTxt:{fontSize:11,fontWeight:'800'},

  worldRow:{flexDirection:'row',backgroundColor:C.bgPanel,borderWidth:1,borderColor:C.border,borderRadius:18,overflow:'hidden',marginBottom:10,alignItems:'center'},
  worldRowSel:{borderColor:C.accent+'A0',borderWidth:2,shadowColor:C.accent,shadowOpacity:0.2,shadowRadius:12},
  worldThumb:{width:88,height:88,flexShrink:0},
  playingBadge:{flexDirection:'row',alignSelf:'flex-start',backgroundColor:C.accent,paddingVertical:2,paddingHorizontal:7,borderRadius:999,marginBottom:3},
  playingBadgeTxt:{fontSize:8,fontWeight:'900',color:'#051A0E',letterSpacing:1},
  traitChip:{backgroundColor:'rgba(255,255,255,0.04)',borderRadius:6,paddingHorizontal:6,paddingVertical:2},
  traitChipTxt:{fontSize:9,fontWeight:'700'},
  worldStatus:{fontSize:10,fontWeight:'900',letterSpacing:0.6,padding:10},
  worldMod:{fontSize:8,fontWeight:'900',letterSpacing:0.4,borderWidth:1,borderColor:'rgba(255,255,255,0.08)',borderRadius:6,paddingHorizontal:6,paddingVertical:2,backgroundColor:'rgba(255,255,255,0.045)'},

  tabBar:{flexDirection:'row',gap:3,padding:3,backgroundColor:C.bgPanel,borderRadius:14,borderWidth:1,borderColor:C.border,marginBottom:14},
  tabItem:{flex:1,paddingVertical:8,borderRadius:10,alignItems:'center',gap:2},
  tabItemActive:{backgroundColor:C.accent},
  tabTxt:{fontSize:9,fontWeight:'800',letterSpacing:0.8,color:C.muted},
  tabTxtActive:{color:'#051A0E'},
  lockerGrid:{flexDirection:'row',flexWrap:'wrap',gap:9},
  lockerItem:{width:'47.5%',backgroundColor:C.bgCard,borderWidth:1.5,borderRadius:18,padding:11,justifyContent:'space-between',minHeight:155},
  rarityBadge:{fontSize:8,fontWeight:'800',letterSpacing:1.2,backgroundColor:'rgba(0,0,0,0.4)',paddingHorizontal:5,paddingVertical:2,borderRadius:4},
  lockerIconArea:{flex:1,alignItems:'center',justifyContent:'center',paddingVertical:10},
  lockerItemName:{fontSize:12,fontWeight:'800',color:C.text},

  founderCard:{borderRadius:24,borderWidth:1.5,borderColor:C.accent,padding:18,marginBottom:14,shadowColor:C.accent,shadowOpacity:0.25,shadowRadius:20},
  founderTitle:{fontSize:26,fontWeight:'900',color:C.text,lineHeight:28,marginBottom:6},
  founderPrice:{fontSize:24,fontWeight:'900',color:C.text,marginTop:2},
  founderBtn:{backgroundColor:C.accent,paddingHorizontal:20,paddingVertical:13,borderRadius:14},
  founderBtnTxt:{fontSize:15,fontWeight:'900',color:'#051A0E',letterSpacing:0.5},
  coinPack:{width:116,backgroundColor:C.bgElev,borderWidth:1,borderColor:C.gold+'44',borderRadius:18,padding:11,marginRight:9,alignItems:'center',gap:2,position:'relative',marginTop:8},
  coinPackBonusBadge:{position:'absolute',top:-10,backgroundColor:C.accent,paddingHorizontal:7,paddingVertical:2,borderRadius:999},
  coinPackBonusTxt:{fontSize:9,fontWeight:'900',color:'#051A0E'},
  storeCard:{backgroundColor:C.bgPanel,borderWidth:1,borderRadius:18,padding:13,marginBottom:9,flexDirection:'row',alignItems:'center',gap:11},
  storeIcon:{width:46,height:46,borderRadius:14,alignItems:'center',justifyContent:'center'},
  storePriceBtn:{paddingHorizontal:13,paddingVertical:10,borderRadius:12,borderWidth:1},
  storePriceBtnTxt:{fontSize:13,fontWeight:'800'},
  restoreBtn:{marginTop:14,paddingVertical:13,borderRadius:14,borderWidth:1,borderColor:C.borderSt,alignItems:'center'},
  restoreBtnTxt:{color:C.muted,fontWeight:'700',fontSize:13},

  settingsHeader:{flexDirection:'row',alignItems:'center',justifyContent:'space-between',paddingTop:8,marginBottom:22},
  backBtn:{width:40,height:40,borderRadius:12,backgroundColor:C.bgCard,borderWidth:1,borderColor:C.border,alignItems:'center',justifyContent:'center'},
  backBtnTxt:{fontSize:26,color:C.text,fontWeight:'300',lineHeight:30,marginTop:-2},
  settingsGroup:{backgroundColor:C.bgPanel,borderWidth:1,borderColor:C.border,borderRadius:18,overflow:'hidden'},
  settingsRow:{flexDirection:'row',alignItems:'center',padding:14,gap:12},
  settingsRowLabel:{flex:1,fontSize:14,fontWeight:'600',color:C.text},
  settingsDetail:{fontSize:13,color:C.muted},
  aboutLogo:{width:88,height:88,borderRadius:26,alignItems:'center',justifyContent:'center',shadowColor:C.accent,shadowOpacity:0.45,shadowRadius:22,marginBottom:20},

  navWrap:{position:'absolute',bottom:0,left:0,right:0,paddingBottom:22,paddingTop:6},
  navBar:{marginHorizontal:10,padding:5,borderRadius:22,flexDirection:'row',backgroundColor:'rgba(12,23,16,0.97)',borderWidth:1,borderColor:C.border,shadowColor:'#000',shadowOpacity:0.55,shadowRadius:16},
  navItem:{flex:1,paddingVertical:9,alignItems:'center',borderRadius:16,gap:2},
  navItemActive:{backgroundColor:C.accent,shadowColor:C.accent,shadowOpacity:0.45,shadowRadius:10},
  navLabel:{fontSize:8,fontWeight:'900',color:C.dim,letterSpacing:0.5},
  navLabelActive:{color:'#051A0E'},
});