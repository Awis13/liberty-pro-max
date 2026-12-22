using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
public sealed partial class Game {
static Game() {
try{
System.Diagnostics.FileVersionInfo fi= System.Diagnostics.FileVersionInfo.GetVersionInfo(pExecutableFile);
pVersion= (GTA.GameVersion)((fi.FileMajorPart<<24)|(fi.FileMinorPart<<16)|(fi.FileBuildPart<<8)|(fi.FilePrivatePart));
}
catch{
pVersion= GTA.GameVersion.UnknownVersion;
}
pGlobals= new value.Globals();
}
private Game() {
}
private static value.Globals pGlobals;
private static String pInstallFolder= System.Windows.Forms.Application.StartupPath;
private static String pExecutableFile= System.Windows.Forms.Application.ExecutablePath;
private static GTA.GameVersion pVersion;
private static void GetMovement(out int x, out int y) {
x= y= 0;
int x2= 0;
int y2= 0;
Nat.GET_POSITION_OF_ANALOGUE_STICKS(0, ref x, ref y, ref x2, ref y2);
if((x== 0)&& (y== 0))Nat.GET_KEYBOARD_MOVE_INPUT(ref x, ref y);
}
internal static bool isRankedMultiplayer {
get {
return Nat.NETWORK_IS_GAME_RANKED();
}
}
internal static bool CanWaitNow {
get {
return false;
}
}
internal static bool isPlayerActive(int PlayerID) {
return Nat.IS_NETWORK_PLAYER_ACTIVE(PlayerID);
}
internal static void Log(String Text) {
GTA.Log.Line(Text);
}
public static String InstallFolder {
get {
return pInstallFolder;
}
}
public static String ExecutableFile {
get {
return pExecutableFile;
}
}
public static GTA.GameVersion Version {
get {
return pVersion;
}
}
public static GTA.GameEpisode CurrentEpisode {
get {
return (GTA.GameEpisode)Nat.GET_CURRENT_EPISODE();
}
}
public static GTA.@base.Console Console {
get {
return GTA.RemoteConsole.Instance;
}
}
public static GTA.@base.Mouse Mouse {
get {
return NetHook.Mouse;
}
}
public static value.Globals Globals {
get {
return pGlobals;
}
}
public static System.Drawing.Size Resolution {
get {
return Bridge.Screen;
}
}
public static bool isFullscreen {
get {
return (Resolution== System.Windows.Forms.SystemInformation.PrimaryMonitorSize);
}
}
public static bool isMultiplayer {
get {
return Nat.NETWORK_IS_SESSION_STARTED();
}
}
public static GTA.NetworkMode NetworkMode {
get {
if(!isMultiplayer)return GTA.NetworkMode.Singleplayer;
if(isRankedMultiplayer)return GTA.NetworkMode.MultiplayerLiveRanked;
if(Nat.IS_IN_LAN_MODE())return GTA.NetworkMode.MultiplayerLAN;
else return GTA.NetworkMode.MultiplayerLive;
}
}
public static GTA.GameMode MultiplayerGameMode {
get {
return (GTA.GameMode)Nat.NETWORK_GET_GAME_MODE();
}
}
public static int PlayerCount {
get {
return (int)Nat.GET_NUMBER_OF_PLAYERS();
}
}
public static int GameTime {
get {
uint g= default;
Nat.GET_GAME_TIMER(ref g);
return (int)g;
}
}
public static float LastFrameTime {
get {
float f= default;
Nat.GET_FRAME_TIME(ref f);
return f;
}
}
public static float FPS {
get {
return (1.0f/LastFrameTime);
}
}
public static GTA.Player LocalPlayer {
get {
return ContentCache.GetPlayer((int)Nat.GET_PLAYER_ID());
}
}
public static GTA.Player[] PlayerList {
get {
if((!isMultiplayer)|| (PlayerCount== 1)){
return new GTA.Player[]{ LocalPlayer };
}
List<GTA.Player> list= new List<GTA.Player>();
for(int i= 0; i<32; i++){
if(isPlayerActive(i)){
list.Add(ContentCache.GetPlayer(i));
}
}
return list.ToArray();
}
}
public static GTA.Camera DefaultCamera {
get {
int cam= default;
Nat.GET_GAME_CAM_CHILD(ref cam);
return ContentCache.GetCamera(cam, false);
}
}
public static GTA.Camera CurrentCamera {
get {
int cam= default;
Nat.GET_ROOT_CAM(ref cam);
return ContentCache.GetCamera(cam, false);
}
}
public static GTA.RadioStation RadioStation {
get {
return (GTA.RadioStation)Nat.GET_PLAYER_RADIO_STATION_INDEX();
}
set {
Nat.RETUNE_RADIO_TO_STATION_INDEX((uint)value);
}
}
public static bool isMinigameInProgress {
get {
return Nat.IS_MINIGAME_IN_PROGRESS();
}
set {
Nat.SET_MINIGAME_IN_PROGRESS(value);
}
}
public static bool AllowEmergencyServices {
set {
Nat.ALLOW_EMERGENCY_SERVICES(value);
}
}
public static bool DisableMaxAmmoLimit {
set {
Nat.ENABLE_MAX_AMMO_CAP(!value);
}
}
public static bool LoadAllPathNodes {
set {
Nat.LOAD_ALL_PATH_NODES(value);
}
}
public static bool MadDrivers {
set {
Nat.SWITCH_MAD_DRIVERS(value);
}
}
public static float RadarZoom {
set {
Nat.SET_RADAR_ZOOM(value);
}
}
public static float TimeScale {
set {
Nat.SET_TIME_SCALE(value);
}
}
public static float WantedMultiplier {
set {
Nat.SET_WANTED_MULTIPLIER(value);
}
}
public static Blip GetWaypoint() {
int bt= 8;
for(int i= 0; i<10; i++){
bt= i;
int b= Nat.GET_FIRST_BLIP_INFO_ID(bt);
while(Nat.DOES_BLIP_EXIST(b)){
if(Nat.GET_BLIP_SPRITE(b)== 8){
return ContentCache.GetBlip(b, false);
}
b= Nat.GET_NEXT_BLIP_INFO_ID(bt);
}
}
return null;
}
public static bool isKeyPressed(System.Windows.Forms.Keys Key) {
return Bridge.KeyDown((int)Key);
}
public static bool isGameKeyPressed(GameKey Key) {
if(((int)(Key))<1000){
return Nat.IS_CONTROL_PRESSED(0, (int)Key);
}
else {
int x= 0;
int y= 0;
GetMovement(out x, out y);
switch(Key){
case GameKey.MoveForward: return (y<-32);
case GameKey.MoveBackward: return (y> 32);
case GameKey.MoveLeft: return (x<-32);
case GameKey.MoveRight: return (x> 32);
}
return false;
}
}
public static GameKeyDirection CurrentGameKeyDirection {
get {
int x= 0;
int y= 0;
GetMovement(out x, out y);
GameKeyDirection dir= GameKeyDirection.None;
if(x<-32)dir= dir|GameKeyDirection.Left;
if(x> 32)dir= dir|GameKeyDirection.Right;
if(y<-32)dir= dir|GameKeyDirection.Forward;
if(y> 32)dir= dir|GameKeyDirection.Backwards;
return dir;
}
}
public static void DisplayText(String Text, int Duration) {
Manager.ShowMessage(Text, Duration);
}
public static void DisplayText(String Text) {
DisplayText(Text, 2000);
}
public static void DoAutoSave() {
Nat.DO_AUTO_SAVE();
}
public static void FadeScreenIn(int time) {
FadeScreenIn(time, false);
}
public static void FadeScreenIn(int time, bool WaitUntilDone) {
Nat.DO_SCREEN_FADE_IN(time);
if(WaitUntilDone)WaitInCurrentScript(time);
}
public static void FadeScreenOut(int time) {
FadeScreenOut(time, false);
}
public static void FadeScreenOut(int time, bool WaitUntilDone) {
Nat.DO_SCREEN_FADE_OUT(time);
if(WaitUntilDone)WaitInCurrentScript(time);
}
public static void PlayAudioEvent(String EventName) {
Nat.PLAY_AUDIO_EVENT(EventName);
}
public static void PlayGameSound(String SoundName) {
Nat.PLAY_SOUND(-1, SoundName);
}
public static void PlayFrontendSound(String SoundName) {
Nat.PLAY_SOUND_FRONTEND(-1, SoundName);
}
public static void PlayPhoneKeypadTone(int KeyNum, bool fast) {
if((KeyNum<0)|| (KeyNum> 11))return ;
uint sid= Nat.GET_SOUND_ID();
if(fast)Nat.PLAY_SOUND_FRONTEND(sid, "PHONE_PRESS_KEY_SPEED");
else Nat.PLAY_SOUND_FRONTEND(sid, "PHONE_PRESS_KEY");
switch(KeyNum){
case 0: Nat.SET_VARIABLE_ON_SOUND(sid, "Number", 10.0f);
break;
case 11: Nat.SET_VARIABLE_ON_SOUND(sid, "Number", 11.0f);
break;
case 1: case 2: case 3: case 4: case 5: case 6: case 7: case 8: case 9: case 10: Nat.SET_VARIABLE_ON_SOUND(sid, "Number", (float)(KeyNum-1));
break;
}
Nat.RELEASE_SOUND_ID(sid);
}
public static void PlayPhoneKeypadTone(int KeyNum) {
PlayPhoneKeypadTone(KeyNum, false);
}
public static void ShowSaveMenu() {
Nat.ACTIVATE_SAVE_MENU();
}
public static void PlayCreditsMusic() {
Nat.START_END_CREDITS_MUSIC();
}
public static void StopCreditsMusic() {
Nat.STOP_END_CREDITS_MUSIC();
}
public static void PreviewRingtone(int RingtoneID) {
Nat.PREVIEW_RINGTONE(RingtoneID);
}
public static void StopRingtonePreview() {
Nat.STOP_PREVIEW_RINGTONE();
}
public static void SendChatMessage(String Text) {
Nat.NETWORK_SEND_TEXT_CHAT((int)Nat.GET_PLAYER_ID(), Text);
}
public static int GetIntegerStatistic(IntegerStatistic stat) {
return unchecked((int)Nat.GET_INT_STAT((int)stat));
}
public static void SetIntegerStatistic(IntegerStatistic stat, int value) {
Nat.SET_INT_STAT((int)stat, value);
}
public static float GetFloatStatistic(FloatStatistic stat) {
return Nat.GET_FLOAT_STAT((int)stat);
}
public static void SetFloatStatistic(FloatStatistic stat, float value) {
Nat.SET_FLOAT_STAT((int)stat, value);
}
public static bool isScriptRunning(String ScriptName) {
if(!Nat.DOES_SCRIPT_EXIST(ScriptName))return false;
if(Nat.GET_NUMBER_OF_INSTANCES_OF_STREAMED_SCRIPT(ScriptName)<=0)return false;
return true;
}
public static Script GetScript(String GUID) {
return GetScript(new Guid(GUID));
}
public static Script GetScript(Guid GUID) {
System.Object obj= Manager.Find(GUID);
if(obj== null)return null;
return (Script)obj;
}
public static bool isScriptRunning(Guid GUID) {
return Manager.IsScriptRunning(GUID);
}
public static void Pause() {
Nat.PAUSE_GAME();
}
public static void Unpause() {
Nat.UNPAUSE_GAME();
}
public static bool Paused {
get {
return Nat.IS_PAUSE_MENU_ACTIVE();
}
set {
if(value)Nat.PAUSE_GAME();
else Nat.UNPAUSE_GAME();
}
}
public static void WaitInCurrentScript(int ms) {
Manager.WaitInScript(ms);
}
public static int GenerateHash(String input) {
return unchecked((int)Nat.GET_HASH_KEY(input));
}
public static GTA.Vector3 HeadingToDirection(float Heading) {
return Helper.HeadingToDirection(Heading);
}
public static bool Exists(@base.Object o) {
if(((object)(o)== null))return false;
return o.Exists();
}
}
}
