'use strict';
// Zero-dependency source-backed checks. Use global TypeScript for code extraction
// when dependencies are unavailable in a clean-room environment.
const fs=require('node:fs');
const path=require('node:path');
const vm=require('node:vm');
const assert=require('node:assert/strict');
let ts;
try {ts=require('typescript');}
catch {try {ts=require(require('child_process').execFileSync('npm',['root','-g'],{encoding:'utf8'}).trim()+'/typescript');}catch {throw new Error('TypeScript not installed. Run npm install before npm test.');}}
const root=path.resolve(__dirname,'..');
const src=fs.readFileSync(path.join(root,'App.tsx'),'utf8');
const source=ts.createSourceFile('App.tsx',src,ts.ScriptTarget.Latest,true,ts.ScriptKind.TSX);
assert.equal(source.parseDiagnostics.length,0,'App.tsx must parse');
const declared={};
for(const node of source.statements){
 if(ts.isVariableStatement(node))for(const decl of node.declarationList.declarations)if(ts.isIdentifier(decl.name))declared[decl.name.text]=node.getText(source);
 if(ts.isFunctionDeclaration(node)&&node.name)declared[node.name.text]=node.getText(source);
}
const names=['C','WORLDS','LOCKER_ITEMS','clamp','perfectMissLimit','goodMissLimit','currentWind','evaluateShot','UPGRADE_INFO','upgCost'];
for(const name of names)assert.ok(declared[name],`Must exist: ${name}`);
let runtime=names.map(n=>declared[n]).join('\n')+'\nglobalThis.testAPI={C,WORLDS,LOCKER_ITEMS,perfectMissLimit,goodMissLimit,currentWind,evaluateShot,UPGRADE_INFO,upgCost};';
runtime=ts.transpileModule(runtime,{compilerOptions:{target:ts.ScriptTarget.ES2022,module:ts.ModuleKind.None}}).outputText;
const sandbox={Math,Date,console};sandbox.globalThis=sandbox;vm.runInNewContext(runtime,sandbox,{timeout:1000});
const {WORLDS,LOCKER_ITEMS,perfectMissLimit,goodMissLimit,currentWind,evaluateShot,UPGRADE_INFO,upgCost}=sandbox.testAPI;
let assertions=0;
const test=(cond,msg)=>{assert.ok(cond,msg);assertions++};
function game(world,control=1,lv=1,needle=50,shots=5){
 const up=Object.fromEntries(UPGRADE_INFO.map(u=>[u.key,lv]));up.control=control;
 return { selectedWorld:world,shots, bestDist:0, upgrades:up,
  equipped:{Driver:'starter-driver',Ball:'white-ball',Trail:'green-trail',Impact:'clean-impact'}};
}
for(let c=1;c<=15;c++){
 const lim=perfectMissLimit(c);
 test(evaluateShot(game(0,c),50+50*(lim-1e-6)).kind==='perfect',`inside perfect L${c}`);
 test(evaluateShot(game(0,c),50+50*(lim+1e-5)).kind!=='perfect',`outside perfect L${c}`);
 test(goodMissLimit(c)>perfectMissLimit(c),'good wider than perfect');
}
for(let world=0;world<WORLDS.length;world++){
 for(let c of [1,7,15]){
  for(let lv of [1,5,15]){
   for(let meter=0;meter<=100;meter+=1){
    const state=game(world,c,lv,meter,27);
    const r=evaluateShot(state,meter);
    test(r.dist===r.carry+r.roll,`distance math world=${world} meter=${meter}`);
    test(r.coins>0&&Number.isFinite(r.coins),'valid reward');
    test(r.carry>=35&&r.roll>=0,'valid flight and roll');
    test(r.dist===evaluateShot(state,meter).dist,'reproducible score');
    test(r.bonuses.length<=8,'bonus limits');
    test(r.kind==='perfect'||r.kind==='good'||r.kind==='hook'||r.kind==='slice'||r.kind==='solid','valid strike');
   }
  }
 }
}
let last=-1;
for(const world of WORLDS){test(world.unlockDist>last,'world thresholds strictly ascending');last=world.unlockDist;}
let yardage=0,n=0;while(yardage<last&&n<50000){yardage+=evaluateShot(game(0,1,1,50,n),50).dist;n++;}
test(yardage>=last,'all worlds unlock from repeatable base shots');
for(const up of UPGRADE_INFO){for(let i=1;i<15;i++){test(upgCost(up,i+1)>upgCost(up,i),'upgrade price climbs');}}
test(src.includes('elapsed/1000'),'timing is delta-time based');
test(!src.includes('EST. RANK'),'no bogus estimated live ranking');
test(!src.includes("name:'Pro V1'"),'no other golf ball trademark');
test(src.includes('adGateway.tryShowInterstitial()'),'ad policy is connected to next-shot entry');
const ad=fs.readFileSync(path.join(root,'src/ads/adPolicy.ts'),'utf8');
const adjs=ts.transpileModule(ad,{compilerOptions:{module:ts.ModuleKind.CommonJS,target:ts.ScriptTarget.ES2022}}).outputText;
const adsandbox={module:{exports:{}},exports:{}};adsandbox.exports=adsandbox.module.exports;vm.runInNewContext(adjs,adsandbox);
const policy=adsandbox.module.exports;
test(policy.AD_POLICY.completedSwingsPerInterstitial===3,'3 swings per ad opportunity');
test(policy.AD_POLICY.regularSkipGoalSeconds===5,'short skip target');
test(policy.AD_POLICY.highEngagementAdsEnabled===false,'high engagement disabled');
for(const [completed,prior,expected] of [[0,0,false],[1,0,false],[2,0,false],[3,0,true],[6,3,true],[6,5,false]]){
 test(policy.shouldOfferInterstitial(completed,prior)===expected,'ad cadence');
}
(async()=>{
 test((await policy.adGateway.tryShowInterstitial())===false,'no fake advertising impressions');
 test(policy.adGateway.isRewardedReady()===false,'no unverified rewarded upgrades');
 const art=path.join(root,'assets/arcade');
 for(const name of ['tee_coast.jpg','flight_coast.jpg','resort.jpg','desert.jpg','mountain.jpg','islands.jpg'])test(fs.existsSync(path.join(art,name)),'required source artwork '+name);
 for(let n=1;n<=15;n++)test(fs.existsSync(path.join(art,'meters',`meter_${String(n).padStart(2,'0')}.png`)),'meter artwork '+n);
 console.log(`PASS ${assertions} assertions — score, physics consistency, upgrade progression, meter, ads, source assets, TSX parser`);
})().catch(e=>{console.error(e);process.exitCode=1});
