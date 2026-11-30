// Lightweight static regression checks for the native-driver flight pipeline.
const fs=require('node:fs');const assert=require('node:assert/strict');
const src=fs.readFileSync(require('node:path').join(__dirname,'../App.tsx'),'utf8');
const play=src.slice(src.indexOf('function PlayScreen('),src.indexOf('const BallFlightOverlay='));
assert.ok(play.includes('function FlightTerrain')||src.includes('const FlightTerrain='));
assert.ok(play.includes('setLiveD(Math.round(airborne+grounded))'));
assert.ok(play.includes('duration=Math.round(clamp('));
assert.ok(play.includes('useNativeDriver:true'));
assert.ok(play.includes('LANDED ·'));
assert.ok(play.includes('ROLLING ·'));
assert.ok(!play.includes('ARCADE_FLIGHT'));
assert.ok(src.includes('React.memo(function BallFlightOverlay'));
assert.ok(src.includes('React.memo(function FlightTerrain'));
console.log('PASS animation pipeline source invariants — native driver, terrain, dynamic distance, phases');
