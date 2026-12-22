using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
public partial class Timer : @base.ScriptChild {
private int pStartTime;
private int pStoppedElapsedTime;
private int pLastTick;
private int pInterval;
private bool bRunning;
private bool bHandled;
private int CurrentTime {
get {
return Game.GameTime;
}
}
private void EachTick(System.Object sender, EventArgs e) {
int t= CurrentTime;
if(pLastTick+pInterval<t){
pLastTick= t;
Tick?.Invoke(this, e);
}
}
private void CheckHandler() {
bool newHandled= (bRunning&& (pInterval>=0));
if(newHandled== bHandled)return ;
bHandled= newHandled;
if(newHandled)Parent.EachTick+=new EventHandler(this.EachTick);
else Parent.EachTick-=new EventHandler(this.EachTick);
}
private void InitValues() {
pStartTime= CurrentTime;
pInterval= -1;
pLastTick= 0;
pStoppedElapsedTime= 0;
bRunning= false;
bHandled= false;
}
public Timer(int Interval, bool StartNow) : base(Manager.CurrentScript) {
InitValues();
pInterval= Interval;
if(StartNow)Start();
}
public Timer(int Interval) : base(Manager.CurrentScript) {
InitValues();
pInterval= Interval;
}
public Timer() : base(Manager.CurrentScript) {
InitValues();
}
public event EventHandler Tick;
public int ElapsedTime {
get {
if(bRunning)return (CurrentTime-pStartTime);
else return pStoppedElapsedTime;
}
}
public bool isRunning {
get {
return bRunning;
}
}
public int Interval {
get {
return pInterval;
}
set {
pInterval= value;
CheckHandler();
}
}
public void Start() {
pStartTime= CurrentTime;
pLastTick= pStartTime;
bRunning= true;
CheckHandler();
}
public void Stop() {
if(!bRunning)return ;
bRunning= false;
pStoppedElapsedTime= (CurrentTime-pStartTime);
CheckHandler();
}
protected virtual void OnTick(EventArgs e) {
Tick?.Invoke(this, e);
}
}
}
