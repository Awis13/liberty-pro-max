// Optional FusionFix menu rows. The launcher chooses who may change them.
#include <atomic>
#include <cstdio>
#include <cstdlib>
#include <cstring>
#include <filesystem>
#include <fstream>
#include <iterator>
#include <map>
#include <mutex>
#include <string>
#include <string_view>
#include <strings.h>
#include <unistd.h>

#if defined(__APPLE__)
#include <TargetConditionals.h>
#endif

#include "hook_util.h"
#include "option.h"
#include "runtime/hle/kernel32_state.h"
#include "runtime/log.h"

namespace recomp::gen {
namespace {
namespace fs = std::filesystem;

struct ToggleSpec {
  uint32_t id;
  const char* key;
  const char* label;
  const char* owner;
  const char* file;
  const char* menu;
};

constexpr ToggleSpec kBloom{0xA5, "PREF_BLOOM", "Bloom", "GTAIV_BLOOM_OWNER", "bloom", "Display menu"};
constexpr ToggleSpec kDialogue{0xC1, "PREF_ALTDIALOGUE", "Alt. Dialogues", "GTAIV_ALT_DIALOGUE_OWNER",
                               "alternative-dialogues", "Audio menu"};

bool MenuOwns(const ToggleSpec& spec) {
#if TARGET_OS_OSX
  const char* owner = std::getenv(spec.owner);
  return owner && std::strcmp(owner, "menu") == 0;
#else
  (void)spec;
  return false;
#endif
}

bool LogTimecycle() {
  const char* log = std::getenv("GTAIV_LOAD_LOG");
  return log && *log && *log != '0';
}

struct ToggleSetting {
  const ToggleSpec& spec;
  const bool menu_owned;
  fs::path path;
  std::atomic<bool> enabled;

  ToggleSetting(const ToggleSpec& spec, bool initial)
      : spec(spec), menu_owned(MenuOwns(spec)), enabled(initial) {
    if (menu_owned) {
      path = fs::path(DataDir()) / "menu-settings" / spec.file;
      std::ifstream input(path);
      std::string value, extra;
      if (input >> value && (value == "0" || value == "1") && !(input >> extra))
        enabled.store(value == "1", std::memory_order_relaxed);
    }
    if (LogTimecycle())
      WarnF("gtaiv: %s %s from %s\n", spec.label, enabled.load() ? "on" : "off",
            menu_owned ? spec.menu : "launcher");
  }

  bool Save(bool value) const {
    std::error_code ec;
    fs::create_directories(path.parent_path(), ec);
    if (ec) return false;
    std::string temporary = path.string() + ".XXXXXX";
    const int fd = mkstemp(temporary.data());
    if (fd < 0) return false;
    const bool wrote = write(fd, value ? "1\n" : "0\n", 2) == 2;
    const bool closed = close(fd) == 0;
    if (wrote && closed && std::rename(temporary.c_str(), path.c_str()) == 0) return true;
    std::remove(temporary.c_str());
    return false;
  }

  bool Set(bool value) {
    if (!menu_owned || enabled.load(std::memory_order_relaxed) == value) return false;
    if (!Save(value)) {
      WarnF("gtaiv: could not save %s from the %s\n", spec.label, spec.menu);
      return false;
    }
    enabled.store(value, std::memory_order_relaxed);
    return true;
  }
};

ToggleSetting& Bloom() {
  static ToggleSetting setting{kBloom, OptionOn("GTAIV_BLOOM", true)};
  return setting;
}

ToggleSetting& AlternativeDialogues() {
  static ToggleSetting setting{kDialogue, OptionOn("GTAIV_ALT_DIALOGUE", false)};
  return setting;
}

ToggleSetting* CustomSetting(uint32_t id) {
  if (id == kBloom.id) return &Bloom();
  if (id == kDialogue.id) return &AlternativeDialogues();
  return nullptr;
}

std::atomic<bool> g_reload_bloom{false};
constexpr uint32_t kPreferences = 0x010FC0B8;
constexpr uint32_t kScalers = 0x010FC3A8;

uint32_t ReadPreference(uint32_t id) {
  if (const auto* setting = CustomSetting(id))
    return setting->enabled.load(std::memory_order_relaxed);
  return Rd32(kPreferences + id * 4);
}
void WritePreference(uint32_t id, uint32_t value) {
  if (auto* setting = CustomSetting(id)) {
    if (setting->Set(value != 0) && id == kBloom.id)
      g_reload_bloom.store(true, std::memory_order_release);
    return;
  }
  Wr32(kPreferences + id * 4, value);
}
void WriteScaler(uint32_t id, uint32_t value) {
  if (!CustomSetting(id)) Wr32(kScalers + id * 4, value);
}

struct FrontendFiles {
  std::map<std::string, std::string> paths;
  fs::path directory;
  ~FrontendFiles() {
    if (directory.empty()) return;
    std::error_code ec;
    fs::remove_all(directory, ec);
  }
};

// Keep each game's own layout. Only insert before the end marker of the two
// menu pages. A custom layout that already supplies the row stays intact.
bool InsertToggleRow(std::string& xml, std::string_view page, const ToggleSpec& spec) {
  const std::string selector = "enum=\"" + std::string(page) + "\"";
  const size_t start = xml.find(selector);
  if (start == std::string::npos) return false;
  const size_t next = xml.find("</menu", start);
  const size_t end = xml.find("action=\"END_OF_MENU_OPTIONS\"", start);
  if (next == std::string::npos || end >= next) return false;
  const std::string value = std::string("value=\"") + spec.key + "\"";
  const size_t row = xml.find(value, start);
  if (row < next) return false;
  xml.insert(xml.rfind('<', end),
             std::string("<optionspc action=\"MENUOPT_ADJUST\" label=\"") + spec.label + "\" " + value +
             " scaler=\"2\" displayValue=\"MENU_DISPLAY_ON_OFF\"/>\n");
  return true;
}
}  // namespace

bool GtaivBloomEnabled() { return Bloom().enabled.load(std::memory_order_relaxed); }
bool GtaivAlternativeDialogues() { return AlternativeDialogues().enabled.load(std::memory_order_relaxed); }

std::string SettingsMenuRedirect(const std::string& guest_path, const std::string& redirected) {
  static thread_local bool resolving = false;
  if (resolving) return {};
  constexpr std::string_view suffix = "\\common\\data\\frontend_menus.xml";
  if (guest_path.size() < suffix.size() ||
      strcasecmp(guest_path.c_str() + guest_path.size() - suffix.size(), suffix.data()) != 0)
    return {};
  const bool bloom = Bloom().menu_owned, dialogue = AlternativeDialogues().menu_owned;
  if (!bloom && !dialogue) return {};
  // Resolve the real source through the normal install/overlay logic. The
  // nested redirect must not enter this function again.
  resolving = true;
  const auto source = HostPath(redirected.empty() ? guest_path : redirected);
  resolving = false;
  static std::mutex mutex;
  const std::lock_guard lock(mutex);
  static FrontendFiles files;
  auto [it, added] = files.paths.try_emplace(source);
  if (!added) return it->second;

  std::ifstream in(source, std::ios::binary);
  if (!in) return {};
  std::string xml((std::istreambuf_iterator<char>(in)), {});
  bool changed = false;
  if (bloom) {
    changed |= InsertToggleRow(xml, "SCR_DISPLAY", kBloom);
    changed |= InsertToggleRow(xml, "SCR_TDISPLAY", kBloom);
  }
  if (dialogue) {
    changed |= InsertToggleRow(xml, "SCR_AUDIO", kDialogue);
    changed |= InsertToggleRow(xml, "SCR_TAUDIO", kDialogue);
  }
  if (!changed) return {};

  if (files.directory.empty()) {
    const auto drive = fs::path(DataDir()) / "drive_c";
    std::error_code ec;
    fs::create_directories(drive, ec);
    if (ec) return {};
    std::string directory = (drive / ".liberty-menu-XXXXXX").string();
    if (!mkdtemp(directory.data())) return {};
    files.directory = directory;
  }
  const std::string name = std::to_string(files.paths.size()) + ".xml";
  std::ofstream out(files.directory / name, std::ios::binary);
  out << xml;
  out.close();
  if (!out) return {};
  it->second = "C:\\" + files.directory.filename().string() + "\\" + name;
  return it->second;
}

void GtaivBloomSettingsFrame(Ctx& c) {
  if (!g_reload_bloom.load(std::memory_order_acquire) ||
      !Rd32(0x00F488EC) || Rd8(0x018CB06C)) return;
  if (!g_reload_bloom.exchange(false, std::memory_order_acq_rel)) return;
  hook::KeepRegs keep(c);
  CallGuest(c, 0x00A3B450, {});  // reload the active episode's timecycle
  if (LogTimecycle())
    WarnF("gtaiv: Bloom %s; reloaded timecycle\n", GtaivBloomEnabled() ? "on" : "off");
}

void f_0049BD90_lifted(Ctx& c);
void f_0049BD90(Ctx& c) {
  if (c.edi) {
    const auto* key = reinterpret_cast<const char*>(GPtr(c.edi));
    for (const auto* setting : {&Bloom(), &AlternativeDialogues()}) {
      if (setting->menu_owned && strcasecmp(key, setting->spec.key) == 0) {
        c.eax = setting->spec.id;
        c.esp += 4;
        return;
      }
    }
  }
  f_0049BD90_lifted(c);
}

void hook_0048DB56(Ctx& c) { WriteScaler(c.ecx, c.edx); }
void hook_0048E4B7(Ctx& c) { WriteScaler(c.ebp, c.edi); }
void hook_0049BD38(Ctx& c) { WriteScaler(c.ecx, c.eax); }
void hook_007BEF34(Ctx& c) { c.eax = CustomSetting(c.eax) ? 2 : Rd32(kScalers + c.eax * 4); }
void hook_007C3F0F(Ctx& c) { c.ecx = ReadPreference(c.ecx); }
void hook_007C4785(Ctx& c) { hook::SetLane0(c.xmm[1], float(int32_t(ReadPreference(c.eax)))); }
void hook_007C9CE4(Ctx& c) { c.ebx = ReadPreference(c.ecx); }
void hook_007C9DDB(Ctx& c) { hook::CmpFlags<4>(c, ReadPreference(c.edx), 0); }
void hook_007C9E47(Ctx& c) { WritePreference(c.ecx, c.ebx); }
void hook_007CA193(Ctx& c) { hook::CmpFlags<4>(c, c.edx, ReadPreference(c.edi)); }
void hook_007CA1A0(Ctx& c) { WritePreference(c.edi, c.edx); }
}  // namespace recomp::gen
