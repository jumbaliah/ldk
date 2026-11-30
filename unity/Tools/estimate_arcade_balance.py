#!/usr/bin/env python3
"""Independent Python estimate of the no-obstacle arcade flight curve.
NOT the Unity runtime; for tuning/reference only. Run: python Tools/estimate_arcade_balance.py
Unity Editor validation and device playtests remain authoritative.
"""
import math

def height(x,z,world):
 amp=1.20 if world in (2,7) else (1.55 if world in (3,6) else .75)
 # v4.2.1: matches LDKTerrainMath.Height, including the sceneryScale ramp beyond z=105.
 t=min(1.0,max(0.0,(z-105)/370)); t=t*t*(3-2*t)
 scenery=1+.42*t
 return amp*scenery*(.32*math.sin(z*.052+world*.72)+.23*math.sin(z*.015+x*.1)+.11*math.cos(x*.145+world))
def surface(x,z,world):
 absx=abs(x)
 if 18<x<43 and 138<((z+8)%320)<209:return 'Water'
 if absx>15:return 'Rough'
 if 10.6<absx<13.3:return 'CartPath'
 if world in (2,7):return 'Hardpan'
 if 4.5<absx<9.2 and (z+13)%125<18:return 'Sand'
 return 'Fairway' if absx<=10.6 else 'Rough'
def bounce(s):return dict(Fairway=.34,Rough=.24,CartPath=.55,Sand=.10,Hardpan=.49,Water=0)[s]
def roll_drag(s):return dict(Fairway=2.7,Rough=5.8,CartPath=1.15,Sand=11,Hardpan=1.65,Water=100)[s]
def simulate(power=1,spin=1,bounce_level=1,roll_level=1,boost=True,world=0):
 carried=(175+54*(power-1)+4.2*(power-1)**2)*(1+.017*(spin-1))*(1+.025*world)
 grav=max(3,3.85-.045*(spin-1));angle=math.radians(min(51,43+.42*(spin-1)+.28*(world%3)))
 speed=math.sqrt((carried/6)*grav/math.sin(2*angle))
 vx=0;vy=speed*math.sin(angle);vz=speed*math.cos(angle);x=0;z=0;y=height(x,z,world)+.34;last='Fairway'
 dt=1/60;phase='air';bounces=0;boosted=False;arm=False;landing=False;landed=False;max_sec=min(45,max(20,19+carried*.0085));t=0;maxZ=0;carry=0
 while t<=max_sec and z<50000:
  t+=dt
  if phase in ('air','bounce'):
   vy-=grav*dt;x+=vx*dt;y+=vy*dt;z+=vz*dt
   floor=height(x,z,world)+.32;clear=y-floor
   landing=(not boosted and not arm and vy<-.5 and clear>0 and clear<=max(2.9,-vy*.39))
   if boost and landing:arm=True;landing=False
   if clear<=0 and vy<=0:
    y=floor;last=surface(x,z,world)
    if not landed:carry=round(max(0,z)*6);landed=True
    if last=='Water':break
    bounces+=1;r=bounce(last)
    if arm and not boosted:
     boosted=True;vx*=1.05;vy=max(3.9,-vy*r+2.5+bounce_level*.36);vz*=1.16+bounce_level*.013
    else:vx*=.77;vy=-vy*r;vz*=.79
    arm=False
    phase='bounce' if vy>2.2 and bounces<5 else 'roll'
    if phase=='roll':vy=0
  elif phase=='roll':
   last=surface(x,z,world)
   if last=='Water':break
   drag=roll_drag(last)/(1+.065*(roll_level-1));speedH=math.hypot(vx,vz)
   nextSpeed=max(0,speedH-drag*dt)
   if speedH>1e-7:
    vx=vx/speedH*nextSpeed;vz=vz/speedH*nextSpeed
   else:vx=vz=0
   x+=vx*dt;z+=vz*dt;y=height(x,z,world)+.32
   if nextSpeed<.75:break
  maxZ=max(maxZ,z)
 return round(max(maxZ,z)*6),carry,round(t,2),bounces,boosted,round(carried)
if __name__ == "__main__":
    print("level | with bounce: total yd, carry yd, seconds, bounce count")
    for p in [1,2,3,5,7,10,13,15]:
        print(p,simulate(power=p,spin=min(p,15),bounce_level=min(p,15),roll_level=min(p,15)))

