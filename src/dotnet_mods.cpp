// .NET script mods (GTAIV_DOTNET_MODS, on by default, but nothing of it runs
// without such a mod in the mods folder; the Mac only).
//
// Mods written for ScriptHookDotNet (.net.dll, .cs, .vb) are .NET code that
// asks the game for things through its script commands (natives). Their code
// is not x86, so it can run here: in a process of its own (dotnet/host, in
// the app's Resources/dotnet-mods), which has Microsoft's .NET and a rebuilt
// ScriptHookDotNet. The game gives that process one turn a frame, from a
// script's WAIT as the trainer does (trainer.cpp says why there), and runs
// the natives it asks for meanwhile. A mod that crashes takes its process
// down, not the game.
//
// The mods are in the mods folder, DataDir()/drive_c/mods, beside those that
// replace the game's files (mods.cpp). Archives there (.zip, .7z, .rar), of
// either kind, are unpacked by the same process, before mods.cpp reads the
// folder (GtaivScriptModsInit).

#include <TargetConditionals.h>

#if TARGET_OS_OSX

#include <dirent.h>
#include <errno.h>
#include <fcntl.h>
#include <mach-o/dyld.h>
#include <poll.h>
#include <signal.h>
#include <spawn.h>
#include <strings.h>
#include <sys/mman.h>
#include <sys/socket.h>
#include <sys/stat.h>
#include <sys/wait.h>
#include <unistd.h>

#include <algorithm>
#include <atomic>
#include <cctype>
#include <chrono>
#include <cstdlib>
#include <cstring>
#include <mutex>
#include <string>
#include <unordered_map>
#include <unordered_set>
#include <vector>

#include "dotnet_mods_draw.h"
#include "dotnet_mods_shm.h"
#include "hook_util.h"
#include "option.h"
#include "runtime/hle/input_state.h"
#include "runtime/lifted.h"
#include "runtime/log.h"
#include "runtime/runtime.h"
#include "script_natives.h"

extern char** environ;

namespace recomp::gen {

void f_005B4B70_lifted(Ctx& c);

namespace {

using Clock = std::chrono::steady_clock;

constexpr gaddr kCurrentThread = 0x01794FB4;  // the script thread running now
// The game's lists of peds, vehicles and objects (what DOES_CHAR_EXIST,
// DOES_VEHICLE_EXIST and DOES_OBJECT_EXIST look a handle up in): +00 the
// objects, +04 a byte for each (0x80: free), +08 how many.
constexpr gaddr kPools[3] = {0x018CB03C, 0x01252CD0, 0x01252B48};

// How long the game waits for the scripts in one frame. After that it goes
// on without them and looks again the next frame.
constexpr auto kPatience = std::chrono::milliseconds(250);

LpmShared* g_shm = nullptr;
int g_sock = -1;
pid_t g_pid = 0;
bool g_dead = false;
uint32_t g_main_frame = 0, g_ran_frame = ~0u;

bool On() {
  static const bool on = OptionOn("GTAIV_DOTNET_MODS_ACTIVE", false);  // set by GtaivScriptModsInit
  return on;
}

std::atomic<uint32_t>& Atomic(uint32_t& v) { return reinterpret_cast<std::atomic<uint32_t>&>(v); }

std::string Folder() { return DataDir() + "/drive_c/mods"; }

// Contents/Resources/dotnet-mods of the app, or GTAIV_DOTNET_HOST.
std::string HostDir() {
  if (const char* e = std::getenv("GTAIV_DOTNET_HOST"); e && *e) return e;
  char path[4096];
  uint32_t size = sizeof path;
  if (_NSGetExecutablePath(path, &size)) return {};
  std::string p = path;
  p.erase(p.rfind('/'));
  return p + "/../Resources/dotnet-mods";
}

void Stop(const char* why) {
  if (g_dead) return;
  g_dead = true;
  WarnF("gtaiv: .NET mods: stopped (%s); the game goes on without them\n", why);
  GtaivDotnetSetDraw(nullptr, 0, 0, 0);
  if (g_sock >= 0) close(g_sock);
  g_sock = -1;
}

void Start() {
  const std::string folder = Folder(), host = HostDir(), exe = host + "/lpm-mods";
  MakeDirs(folder);
  if (access(exe.c_str(), X_OK) != 0) return Stop("this app has no .NET part");
  int fds[2];
  if (socketpair(AF_UNIX, SOCK_STREAM, 0, fds)) return Stop("no socket");
  char name[64];
  std::snprintf(name, sizeof name, "/lpm-mods-%d", int(getpid()));
  const int shm = shm_open(name, O_RDWR | O_CREAT | O_EXCL, 0600);
  if (shm < 0) return Stop("no shared memory");
  shm_unlink(name);
  void* map = MAP_FAILED;
  if (ftruncate(shm, sizeof(LpmShared)) == 0)
    map = mmap(nullptr, sizeof(LpmShared), PROT_READ | PROT_WRITE, MAP_SHARED, shm, 0);
  if (map == MAP_FAILED) return Stop("no shared memory");
  g_shm = static_cast<LpmShared*>(map);
  g_shm->magic = LPM_DOTNET_MAGIC;
  g_sock = fds[0];
  fcntl(g_sock, F_SETFL, O_NONBLOCK);
  int yes = 1;
  setsockopt(g_sock, SOL_SOCKET, SO_NOSIGPIPE, &yes, sizeof yes);

  posix_spawn_file_actions_t fa;
  posix_spawn_file_actions_init(&fa);
  posix_spawn_file_actions_addinherit_np(&fa, 1);
  posix_spawn_file_actions_addinherit_np(&fa, 2);
  posix_spawn_file_actions_addopen(&fa, 0, "/dev/null", O_RDONLY, 0);
  posix_spawn_file_actions_adddup2(&fa, shm, 3);
  posix_spawn_file_actions_adddup2(&fa, fds[1], 4);
  posix_spawnattr_t attr;
  posix_spawnattr_init(&attr);
  // Only the descriptors named above, and no signal the game blocks.
  sigset_t none, all;
  sigemptyset(&none);
  sigfillset(&all);
  posix_spawnattr_setsigmask(&attr, &none);
  posix_spawnattr_setsigdefault(&attr, &all);
  posix_spawnattr_setflags(&attr,
                           POSIX_SPAWN_CLOEXEC_DEFAULT | POSIX_SPAWN_SETSIGMASK | POSIX_SPAWN_SETSIGDEF);
  const char* argv[] = {exe.c_str(), folder.c_str(), nullptr};
  const int err = posix_spawn(&g_pid, exe.c_str(), &fa, &attr, const_cast<char**>(argv), environ);
  posix_spawn_file_actions_destroy(&fa);
  posix_spawnattr_destroy(&attr);
  close(shm);
  close(fds[1]);
  if (err) return Stop(std::strerror(err));
  WarnF("gtaiv: .NET mods: on, from %s\n", folder.c_str());
}

// --- Taking turns.
void GiveTurn() {
  Atomic(g_shm->turn).store(LPM_TURN_SCRIPT);
  if (Atomic(g_shm->script_sleeps).load()) {
    const char b = 1;
    (void)!write(g_sock, &b, 1);
  }
}

bool OurTurn() { return Atomic(g_shm->turn).load(std::memory_order_acquire) == LPM_TURN_GAME; }

// Waits until the scripts give the turn back; false when they did not by
// `until`, or are gone.
bool WaitTurn(Clock::time_point until) {
  for (;;) {
    for (int i = 0; i < 4000; i++) {
      if (OurTurn()) return true;
#if defined(__aarch64__)
      __asm__ volatile("yield");
#endif
    }
    const auto left = std::chrono::duration_cast<std::chrono::milliseconds>(until - Clock::now()).count();
    if (left <= 0) return false;
    Atomic(g_shm->game_sleeps).store(1);
    if (!OurTurn()) {
      pollfd p{g_sock, POLLIN, 0};
      poll(&p, 1, int(left));
    }
    Atomic(g_shm->game_sleeps).store(0);
    char buf[64];
    const ssize_t n = read(g_sock, buf, sizeof buf);
    if (n == 0) {
      int status = 0;
      waitpid(g_pid, &status, WNOHANG);
      Stop("the mods' process ended");
      return false;
    }
  }
}

// --- What the scripts ask for.
// Guest memory the natives' arguments live in, used round and round: a
// native may keep a string's address until the frame is drawn.
constexpr uint32_t kRing = 0x80000, kCallRoom = 0x6000;
uint32_t g_ring = 0, g_ring_at = 0;

bool Ring() {
  if (g_ring) return true;
  const uint64_t b = g_proc->vm.Reserve(0, kRing);
  if (!b || !g_proc->vm.Commit(b, kRing, Prot::RW)) return false;
  g_ring = uint32_t(b);
  return true;
}

// Commands that take a model and which argument it is. With one the game
// does not have (a mod for an added car, a mistyped name) most of them read
// through a null pointer and the game crashes.
int ModelArgument(uint32_t hash) {
  switch (hash) {
    case 0x502B5185:  // REQUEST_MODEL
    case 0x4E61480A:  // HAS_MODEL_LOADED
    case 0x00FA0E33:  // MARK_MODEL_AS_NO_LONGER_NEEDED
    case 0x66E93537:  // REQUEST_COLLISION_FOR_MODEL
    case 0x7C3939E7:  // HAS_COLLISION_FOR_MODEL_LOADED
    case 0x191B7021:  // GET_MODEL_DIMENSIONS
    case 0x4342350C:  // GET_MODEL_NAME_FOR_DEBUG
    case 0x57F46B33:  // IS_THIS_MODEL_A_BIKE
    case 0x43CC0913:  // IS_THIS_MODEL_A_BOAT
    case 0x6EA92FD5:  // IS_THIS_MODEL_A_CAR
    case 0x62EA75E0:  // IS_THIS_MODEL_A_HELI
    case 0x0E2438E5:  // IS_THIS_MODEL_A_PED
    case 0x176F4D4C:  // IS_THIS_MODEL_A_PLANE
    case 0x7B8537F7:  // IS_THIS_MODEL_A_TRAIN
    case 0x62BC0AEE:  // IS_THIS_MODEL_A_VEHICLE
    case 0x404E0056:  // GET_DISPLAY_NAME_FROM_VEHICLE_MODEL
    case 0x60F720F6:  // GET_VEHICLE_TYPE_OF_MODEL
    case 0x2F1D6843:  // CREATE_CAR
    case 0x4DE152A0:  // CREATE_OBJECT
    case 0x75C51A26:  // CREATE_OBJECT_NO_OFFSET
    case 0x7E2868D4:  // CREATE_PICKUP
    case 0x675E5940:  // CREATE_PICKUP_ROTATE
    case 0x768B3AC7:  // CREATE_EMERGENCY_SERVICES_CAR
    case 0x68251A95:  // CREATE_EMERGENCY_SERVICES_CAR_RETURN_DRIVER
    case 0x4A3D6D97:  // CREATE_EMERGENCY_SERVICES_CAR_THEN_WALK
    case 0x768F640F:  // SUPPRESS_CAR_MODEL
    case 0x0348074B:  // DONT_SUPPRESS_CAR_MODEL
      return 0;
    case 0x4A673763:  // CREATE_CHAR
    case 0x232F1A85:  // CHANGE_PLAYER_MODEL
    case 0x7F2A71FD:  // CHANGE_PLAYER_PHONE_MODEL
    case 0x44AA71F9:  // GIVE_PED_AMBIENT_OBJECT
      return 1;
    case 0x442B1C1D:  // CREATE_CHAR_AS_PASSENGER
    case 0x2702274D:  // CREATE_CHAR_INSIDE_CAR
      return 2;
    default: return -1;
  }
}

// When mods ask for the mouse wheel (GtaivDotnetUsesWheel).
uint32_t g_wheel_frame = 0;       // the last frame one did, 0 never
Clock::time_point g_wheel_since;  // asked for ever since, but for short gaps

void WheelAsked() {
  if (!g_wheel_frame || g_main_frame - g_wheel_frame > 60) g_wheel_since = Clock::now();
  g_wheel_frame = g_main_frame;
}

// The mouse buttons the game goes by, a bit each: now and the frame before.
constexpr gaddr kMouseButtons = 0x017945CC, kMouseButtonsBefore = 0x017945C4;
// While a mod's menu is open the game does not get them (f_005B4B70); these
// are the real ones, for the mods.
bool g_clicks_kept = false;
uint32_t g_buttons = 0, g_buttons_before = 0;

void CallNative(Ctx& c) {
  LpmShared& s = *g_shm;
  static std::unordered_map<uint32_t, uint32_t> handlers;
  s.status = 0;
  std::memset(s.result, 0, sizeof s.result);
  // Read once: the other process can write there at any time.
  const uint32_t argc = s.argc;
  if (argc > LPM_MAX_ARGS || !Ring()) return;
  switch (s.hash) {
    case 0x51870C68: WheelAsked(); break;  // GET_MOUSE_WHEEL
    case 0x0D8A1BCF:  // GET_SCREEN_RESOLUTION
    case 0x3CD830D0:  // GET_PHYSICAL_SCREEN_RESOLUTION
      // The game may render smaller than the screen; mods draw in the
      // screen's own pixels and place things by this.
      if (argc < 2) break;
      s.slots[0][0] = s.screen_w;
      s.slots[1][0] = s.screen_h;
      s.status = 1;
      return;
    default: break;
  }
  uint32_t& fn = handlers[s.hash];
  if (!fn) fn = uint32_t(natives::Find(c, s.hash));
  if (!fn) return;

  if (g_ring_at + kCallRoom > kRing) g_ring_at = 0;
  // The context (script_natives.h), the arguments and results, what
  // pointer arguments point to, the strings.
  const uint32_t ctx = g_ring + g_ring_at, stack = ctx + 0xC0, slots = stack + 0x100;
  const uint32_t strings = slots + sizeof s.slots;
  std::memset(GPtr(ctx), 0, 0x1C0);
  uint32_t used = 0, words[LPM_MAX_ARGS];
  for (uint32_t i = 0; i < argc; i++) {
    uint32_t v = s.args[i].value;
    if (s.args[i].kind == LPM_ARG_STRING) {
      if (v >= LPM_STRINGS) return;
      const uint32_t n = uint32_t(strnlen(s.strings + v, LPM_STRINGS - v));
      if (strings + used + n + 1 > ctx + kCallRoom) return;
      std::memcpy(GPtr(strings + used), s.strings + v, n);
      Wr8(strings + used + n, 0);
      v = strings + used;
      used += n + 1;
    } else if (s.args[i].kind == LPM_ARG_POINTER) {
      v = slots + i * LPM_SLOT_WORDS * 4;
      std::memcpy(GPtr(v), s.slots[i], sizeof s.slots[i]);
    }
    words[i] = v;
    Wr32(stack + 4 * i, v);
  }
  g_ring_at += (strings - ctx + used + 0x1F) & ~0xFu;
  if (const int at = ModelArgument(s.hash); at >= 0 && uint32_t(at) < argc) {
    constexpr uint32_t IS_MODEL_IN_CDIMAGE = 0x771C2838;
    static const uint32_t known = uint32_t(natives::Find(c, IS_MODEL_IN_CDIMAGE));
    if (known && !(natives::Call(c, ctx, known, {s.args[at].value}) & 0xFF)) {
      static std::unordered_set<uint32_t> said;
      if (said.insert(s.args[at].value).second)
        WarnF("gtaiv: .NET mods: a mod asked for model %08X, which this game does not have\n", s.args[at].value);
      s.status = 1;
      return;
    }
    // The call above used the same room.
    std::memset(GPtr(ctx), 0, 0xC0);
    std::memset(GPtr(stack), 0, 0x40);
    for (uint32_t i = 0; i < argc; i++) Wr32(stack + 4 * i, words[i]);
  }
  Wr32(ctx + 0x00, stack);
  Wr32(ctx + 0x04, argc);
  Wr32(ctx + 0x08, stack);
  // IS_MOUSE_BUTTON_PRESSED, IS_MOUSE_BUTTON_JUST_PRESSED
  const bool real = g_clicks_kept && (s.hash == 0x39E600D0 || s.hash == 0x27323E51);
  if (real) {
    Wr32(kMouseButtons, g_buttons);
    Wr32(kMouseButtonsBefore, g_buttons_before);
  }
  CallGuest(c, fn, {ctx});
  if (real) {
    Wr32(kMouseButtons, 0);
    Wr32(kMouseButtonsBefore, 0);
  }
  // Vectors a command gives through a pointer stay in the context, for the
  // caller to copy: +0C how many (at most 4), +10 to where, +20 the vectors.
  for (uint32_t i = 0; i < std::min(Rd32(ctx + 0x0C), 4u); i++)
    if (const uint32_t to = Rd32(ctx + 0x10 + 4 * i); to >= slots && to < strings)
      std::memcpy(GPtr(to), GPtr(ctx + 0x20 + 16 * i), 12);
  for (uint32_t i = 0; i < 4; i++) s.result[i] = Rd32(stack + 4 * i);
  for (uint32_t i = 0; i < argc; i++)
    if (s.args[i].kind == LPM_ARG_POINTER)
      std::memcpy(s.slots[i], GPtr(slots + i * LPM_SLOT_WORDS * 4), sizeof s.slots[i]);
  if (s.want_string) {
    uint32_t n = 0;
    const uint32_t at = s.result[0];
    if (at >= 0x10000)
      while (n < 1024 && g_proc->mem.IsCommitted(at + n)) {
        const char ch = char(Rd8(at + n));
        if (!ch) break;
        s.strings[n++] = ch;
      }
    s.strings[n] = 0;
  }
  s.status = 1;
}

void ListPool() {
  LpmShared& s = *g_shm;
  s.pool_count = 0;
  const uint32_t kind = s.pool_kind;  // read once, as in CallNative
  if (kind > 2) return;
  const uint32_t pool = Rd32(kPools[kind]);
  if (!pool) return;
  const uint32_t flags = Rd32(pool + 4), count = std::min<uint32_t>(Rd32(pool + 8), LPM_POOL);
  if (!Rd32(pool) || !flags) return;
  uint32_t n = 0;
  for (uint32_t i = 0; i < count; i++) {
    const uint8_t f = Rd8(flags + i);
    if (!(f & 0x80)) s.pool[n++] = (i << 8) | f;
  }
  s.pool_count = n;
}

void Input() {
  for (int i = 0; i < 256; i++) g_shm->keys[i] = g_key_down[i].load(std::memory_order_relaxed) != 0;
  g_shm->screen_w = uint32_t(g_display_w);
  g_shm->screen_h = uint32_t(g_display_h);
}

void RunScripts(Ctx& c) {
  static bool overdue = false;  // the scripts still have last frame's turn
  const auto until = Clock::now() + (overdue ? std::chrono::milliseconds(0) : kPatience);
  if (!overdue) {
    if (!Atomic(g_shm->ready).load(std::memory_order_acquire)) return;
    Input();
    g_shm->frame++;
    g_shm->op = LPM_OP_NONE;
    GiveTurn();
  }
  for (;;) {
    if (!WaitTurn(until)) {
      if (!overdue && !g_dead)
        WarnF("gtaiv: .NET mods: a mod took over %d ms, not waiting for it\n", int(kPatience.count()));
      overdue = true;
      return;
    }
    switch (g_shm->op) {
      case LPM_OP_CALL: CallNative(c); break;
      case LPM_OP_POOL: ListPool(); break;
      case LPM_OP_DONE:
        overdue = false;
        GtaivDotnetSetDraw(g_shm->draw, std::min<uint32_t>(g_shm->draw_bytes, LPM_DRAW), g_shm->screen_w,
                           g_shm->screen_h);
        return;
      default: return Stop("the mods' process asked for something unknown");
    }
    GiveTurn();
  }
}

}  // namespace

// Whether a mod's menu uses the mouse wheel now: one asked for it in this
// frame or just before. One that asks all the time has no menu open; the
// wheel is the game's again after a while.
bool GtaivDotnetUsesWheel() {
  return g_wheel_frame && g_main_frame - g_wheel_frame <= 2 &&
         Clock::now() - g_wheel_since < std::chrono::seconds(60);
}

// The game reads the mouse (cdecl: a byte, whether to clear it instead).
// Clicks in a mod's menu are for the mod: the game would shoot, or break the
// car's window. Also after the menu closed, until the buttons are let go.
void f_005B4B70(Ctx& c) {
  f_005B4B70_lifted(c);
  if (!On()) return;
  const uint32_t buttons = Rd32(kMouseButtons);
  const bool keep = GtaivDotnetUsesWheel() || (g_clicks_kept && buttons);
  g_buttons_before = g_clicks_kept ? g_buttons : Rd32(kMouseButtonsBefore);
  g_buttons = buttons;
  g_clicks_kept = keep;
  if (!keep) return;
  Wr32(kMouseButtons, 0);
  Wr32(kMouseButtonsBefore, 0);
}

// Once a frame from the main loop (bench.cpp).
void GtaivDotnetFrame() {
  if (!On() || g_dead) return;
  if (++g_main_frame == 1) Start();
  // No drawing left over while no script runs (menus, loading).
  if (g_main_frame - g_ran_frame == 3) GtaivDotnetSetDraw(nullptr, 0, 0, 0);
}

// After a script's WAIT (trainer.cpp): the first of each frame.
void GtaivDotnetFromWait(Ctx& c) {
  if (!On() || g_dead || !g_shm || g_ran_frame == g_main_frame || !Rd32(kCurrentThread)) return;
  g_ran_frame = g_main_frame;
  hook::KeepRegs keep(c);
  if (!CallGuest(c, natives::kFindPlayerPed, {})) return;
  c.esp = (c.esp - 0x100) & ~0xFu;
  RunScripts(c);
  c.esp = keep.saved.esp;
}

}  // namespace recomp::gen

namespace {

// The names of the script mods below `dir` (ScriptHost.cs, IsScript).
void Scripts(const std::string& dir, std::vector<std::string>& out) {
  DIR* d = opendir(dir.c_str());
  if (!d) return;
  while (dirent* e = readdir(d)) {
    if (e->d_name[0] == '.' || !std::strcmp(e->d_name, "Installed archives")) continue;
    if (e->d_type == DT_DIR) {
      Scripts(dir + "/" + e->d_name, out);
      continue;
    }
    std::string name = e->d_name;
    for (char& ch : name) ch = char(std::tolower(uint8_t(ch)));
    for (const char* end : {".net.dll", ".net", ".cs", ".vb"})
      if (name.size() > std::strlen(end) && name.ends_with(end)) {
        out.push_back(name);
        break;
      }
  }
  closedir(d);
}

bool HasArchive(const std::string& folder) {
  DIR* d = opendir(folder.c_str());
  if (!d) return false;
  bool any = false;
  while (dirent* e = readdir(d)) {
    const char* dot = std::strrchr(e->d_name, '.');
    any |= dot && e->d_name[0] != '.' &&
           (!strcasecmp(dot, ".zip") || !strcasecmp(dot, ".7z") || !strcasecmp(dot, ".rar"));
  }
  closedir(d);
  return any;
}

// Unpacks the archives in the mods folder and puts two versions of a mod
// together (Archives.cs).
void Install(const std::string& folder) {
  const std::string exe = recomp::gen::HostDir() + "/lpm-mods";
  const char* argv[] = {exe.c_str(), folder.c_str(), "--unpack", nullptr};
  pid_t pid;
  int status = 0;
  if (posix_spawn(&pid, exe.c_str(), nullptr, nullptr, const_cast<char**>(argv), environ) != 0) return;
  while (waitpid(pid, &status, 0) < 0 && errno == EINTR) {
  }
  if (status) std::fprintf(stderr, "mods: unpacking ended with %d\n", status);
}

}  // namespace

// Called by mods.cpp at the start with the mods folder, before it reads it.
// Sets GTAIV_DOTNET_MODS_ACTIVE: on only when the option is and there are
// script mods to run (the achievements go by it).
void GtaivScriptModsInit(const std::string& folder, bool mods_on) {
  std::vector<std::string> scripts;
  // An app built without the .NET part (CMakeLists.txt) runs none.
  if (mods_on && access((recomp::gen::HostDir() + "/lpm-mods").c_str(), X_OK) == 0) {
    Scripts(folder, scripts);
    std::sort(scripts.begin(), scripts.end());
    if (HasArchive(folder) || std::adjacent_find(scripts.begin(), scripts.end()) != scripts.end()) {
      Install(folder);
      scripts.clear();
      Scripts(folder, scripts);
    }
  }
  const bool on = !scripts.empty() && OptionOn("GTAIV_DOTNET_MODS", true);
  setenv("GTAIV_DOTNET_MODS_ACTIVE", on ? "1" : "0", 1);
}

#else

#include <string>

void GtaivScriptModsInit(const std::string&, bool) {}

namespace recomp {
struct Ctx;
}
namespace recomp::gen {
void f_005B4B70_lifted(Ctx& c);
void f_005B4B70(Ctx& c) { f_005B4B70_lifted(c); }
void GtaivDotnetFrame() {}
void GtaivDotnetFromWait(Ctx&) {}
bool GtaivDotnetUsesWheel() { return false; }
}  // namespace recomp::gen

#endif
