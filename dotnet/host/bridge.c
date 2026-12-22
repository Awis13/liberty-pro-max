// The native part of the .NET script mods' process, a library both the
// starter (lpm-mods) and the managed code use: the turns taken with the game
// (src/dotnet_mods_shm.h), Windows functions mods call directly, and paths
// as mods write them.
#include <dirent.h>
#include <dlfcn.h>
#include <errno.h>
#include <fcntl.h>
#include <limits.h>
#include <poll.h>
#include <pthread.h>
#include <signal.h>
#include <stdarg.h>
#include <stdatomic.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <sys/attr.h>
#include <sys/clonefile.h>
#include <sys/mman.h>
#include <sys/stat.h>
#include <time.h>
#include <unistd.h>

#include "../../src/dotnet_mods_shm.h"

#define EXPORT __attribute__((visibility("default")))

static LpmShared* g_shm;
static int g_sock = -1;
static char g_root[PATH_MAX];
static size_t g_root_len;

static _Atomic uint32_t* A(uint32_t* p) { return (_Atomic uint32_t*)p; }

EXPORT LpmShared* lpm_open(int shm, int sock, const char* root) {
  void* p = mmap(NULL, sizeof(LpmShared), PROT_READ | PROT_WRITE, MAP_SHARED, shm, 0);
  if (p == MAP_FAILED || ((LpmShared*)p)->magic != LPM_DOTNET_MAGIC) return NULL;
  g_shm = p;
  g_sock = sock;
  if (!realpath(root, g_root)) return NULL;
  g_root_len = strlen(g_root);
  signal(SIGPIPE, SIG_IGN);
  return g_shm;
}

EXPORT LpmShared* lpm_shared(void) { return g_shm; }

// Waits for the scripts' turn. The game gone: this process ends too.
EXPORT void lpm_wait_turn(void) {
  // The game's frame waits for this thread: as urgent as the game's own.
  static __thread int t_urgent;
  if (!t_urgent) {
    t_urgent = 1;
    pthread_set_qos_class_self_np(QOS_CLASS_USER_INTERACTIVE, 0);
  }
  for (;;) {
    for (int i = 0; i < 3000; i++) {
      if (atomic_load_explicit(A(&g_shm->turn), memory_order_acquire) == LPM_TURN_SCRIPT) return;
#if defined(__aarch64__)
      __asm__ volatile("yield");
#endif
    }
    atomic_store(A(&g_shm->script_sleeps), 1);
    if (atomic_load(A(&g_shm->turn)) != LPM_TURN_SCRIPT) {
      char buf[64];
      const ssize_t n = read(g_sock, buf, sizeof buf);
      if (n == 0 || (n < 0 && errno != EINTR)) _exit(0);
    }
    atomic_store(A(&g_shm->script_sleeps), 0);
  }
}

// Gives the game the turn with what the scripts ask for (LPM_OP_*).
EXPORT void lpm_give_turn(uint32_t op) {
  g_shm->op = op;
  atomic_store(A(&g_shm->turn), LPM_TURN_GAME);
  if (atomic_load(A(&g_shm->game_sleeps))) {
    const char b = 1;
    if (write(g_sock, &b, 1) == 0) return;
  }
}

EXPORT void lpm_ask(uint32_t op) {
  lpm_give_turn(op);
  lpm_wait_turn();
}

EXPORT void lpm_ready(uint32_t scripts) {
  g_shm->script_count = scripts;
  atomic_store(A(&g_shm->ready), 1);
}

// --- Windows functions mods import from user32.dll, kernel32.dll and
// winmm.dll (Loader/Loader.cs points those names here).
static int Key(int vk) { return g_shm && vk >= 0 && vk < 256 && g_shm->keys[vk]; }
EXPORT short GetAsyncKeyState(int vk) { return Key(vk) ? (short)0x8001 : 0; }
EXPORT short GetKeyState(int vk) { return Key(vk) ? (short)0x8000 : 0; }
EXPORT int GetKeyboardState(uint8_t* out) {
  for (int i = 0; i < 256; i++) out[i] = Key(i) ? 0x80 : 0;
  return 1;
}
EXPORT int GetCursorPos(int32_t* p) {
  p[0] = g_shm->mouse_x;
  p[1] = g_shm->mouse_y;
  return 1;
}
EXPORT uint32_t GetTickCount(void) { return (uint32_t)(clock_gettime_nsec_np(CLOCK_UPTIME_RAW) / 1000000); }
EXPORT uint32_t timeGetTime(void) { return GetTickCount(); }
EXPORT uint64_t GetTickCount64(void) { return clock_gettime_nsec_np(CLOCK_UPTIME_RAW) / 1000000; }
EXPORT int QueryPerformanceCounter(int64_t* v) {
  *v = (int64_t)clock_gettime_nsec_np(CLOCK_UPTIME_RAW);
  return 1;
}
EXPORT int QueryPerformanceFrequency(int64_t* v) {
  *v = 1000000000;
  return 1;
}
EXPORT int64_t GetForegroundWindow(void) { return 1; }

// Settings files. Mods ask for these with char or, some, with 16-bit text;
// which one shows in the file's name, which is never shorter than two.
static int Wide(const void* path) {
  const char* p = path;
  return p && p[0] && !p[1] && p[2];
}

static char* Narrow(const void* text, int wide) {  // to free(); NULL stays
  if (!text) return NULL;
  if (!wide) return strdup(text);
  const uint16_t* w = text;
  size_t n = 0;
  while (w[n]) n++;
  char *out = malloc(3 * n + 1), *o = out;
  for (size_t i = 0; i < n; i++) {
    const uint16_t c = w[i];
    if (c < 0x80) {
      *o++ = (char)c;
    } else if (c < 0x800) {
      *o++ = (char)(0xC0 | c >> 6);
      *o++ = (char)(0x80 | (c & 63));
    } else {
      *o++ = (char)(0xE0 | c >> 12);
      *o++ = (char)(0x80 | (c >> 6 & 63));
      *o++ = (char)(0x80 | (c & 63));
    }
  }
  *o = 0;
  return out;
}

static char* Trim(char* s) {
  while (*s == ' ' || *s == '\t') s++;
  char* e = s + strlen(s);
  while (e > s && strchr(" \t\r\n", e[-1])) *--e = 0;
  return s;
}

static const char* Fix(const char* in, char* out);

// Copies the file to `to` (when there is one) with the entry changed, or
// finds its value. `value` NULL with `to`: the entry goes.
static int Ini(FILE* from, FILE* to, const char* section, const char* key, const char* value, char* found, size_t room) {
  char line[4096], work[4096];
  int inside = 0, done = 0, ended = 1;
  while (from && fgets(line, sizeof line, from)) {
    strcpy(work, line);
    char* t = Trim(work);
    if (!strncmp(t, "\xEF\xBB\xBF", 3)) t = Trim(t + 3);
    char* close = *t == '[' ? strchr(t, ']') : NULL;
    if (close) {
      if (inside && !done && to && value) {
        fprintf(to, "%s=%s\r\n", key, value);
        done = 1;
      }
      *close = 0;
      inside = !strcasecmp(Trim(t + 1), section);
    } else if (inside && !done && *t != ';') {
      char* eq = strchr(t, '=');
      if (eq) {
        *eq = 0;
        if (!strcasecmp(Trim(t), key)) {
          done = 1;
          if (!to) {
            char* v = Trim(eq + 1);
            const size_t n = strlen(v);
            if (n > 1 && (*v == '"' || *v == '\'') && v[n - 1] == *v) {
              v[n - 1] = 0;
              v++;
            }
            strlcpy(found, v, room);
            return 1;
          }
          if (value) fprintf(to, "%s=%s\r\n", key, value);
          continue;
        }
      }
    }
    if (to) fputs(line, to);
    ended = *line && line[strlen(line) - 1] == '\n';
  }
  if (to && value && !done) {
    if (!ended) fputs("\r\n", to);
    if (!inside) fprintf(to, "[%s]\r\n", section);
    fprintf(to, "%s=%s\r\n", key, value);
  }
  return done;
}

static int IniRead(const char* section, const char* key, const char* path, char* out, size_t room) {
  char b[PATH_MAX];
  FILE* f = section && key && path ? fopen(Fix(path, b), "r") : NULL;
  if (!f) return 0;
  const int found = Ini(f, NULL, section, key, NULL, out, room);
  fclose(f);
  return found;
}

EXPORT uint32_t GetPrivateProfileString(const void* section, const void* key, const void* otherwise, void* out,
                                        uint32_t size, const void* path) {
  const int wide = Wide(path);
  char *s = Narrow(section, wide), *k = Narrow(key, wide), *d = Narrow(otherwise, wide), *p = Narrow(path, wide);
  char v[4096] = "";
  if (!IniRead(s, k, p, v, sizeof v)) strlcpy(v, d ? d : "", sizeof v);
  uint32_t n = 0;
  if (size && wide) {
    const unsigned char* i = (const unsigned char*)v;
    while (*i && n + 1 < size) {
      uint16_t c = *i++;
      if (c >= 0xE0 && i[0] && i[1]) {
        c = (uint16_t)(c << 12 | (i[0] & 63) << 6 | (i[1] & 63));
        i += 2;
      } else if (c >= 0xC0 && i[0]) {
        c = (uint16_t)((c & 31) << 6 | (i[0] & 63));
        i++;
      }
      ((uint16_t*)out)[n++] = c;
    }
    ((uint16_t*)out)[n] = 0;
  } else if (size) {
    n = (uint32_t)strlcpy(out, v, size);
    if (n >= size) n = size - 1;
  }
  free(s), free(k), free(d), free(p);
  return n;
}

// Decimal also with a zero before it, as in Windows.
static long Number(const char* v) {
  const char* d = v + (*v == '-' || *v == '+');
  return strtol(v, NULL, d[0] == '0' && (d[1] | 32) == 'x' ? 16 : 10);
}

EXPORT uint32_t GetPrivateProfileInt(const void* section, const void* key, int otherwise, const void* path) {
  const int wide = Wide(path);
  char *s = Narrow(section, wide), *k = Narrow(key, wide), *p = Narrow(path, wide), v[64];
  const uint32_t r = IniRead(s, k, p, v, sizeof v) ? (uint32_t)Number(v) : (uint32_t)otherwise;
  free(s), free(k), free(p);
  return r;
}

EXPORT int WritePrivateProfileString(const void* section, const void* key, const void* value, const void* path) {
  const int wide = Wide(path);
  char *s = Narrow(section, wide), *k = Narrow(key, wide), *v = Narrow(value, wide), *p = Narrow(path, wide);
  char b[PATH_MAX], tmp[PATH_MAX + 8];
  int ok = 0;
  if (s && k && p) {
    const char* at = Fix(p, b);
    snprintf(tmp, sizeof tmp, "%s.new", at);
    FILE* from = fopen(at, "r");
    // One in 16-bit text is left as it is: this writes 8-bit.
    const int first = from ? fgetc(from) : EOF, wide_file = first == 0xFF || first == 0xFE;
    if (from) rewind(from);
    FILE* to = wide_file ? NULL : fopen(tmp, "w");
    if (to) {
      Ini(from, to, s, k, v, NULL, 0);
      ok = fclose(to) == 0 && rename(tmp, at) == 0;
    }
    if (from) fclose(from);
  }
  free(s), free(k), free(v), free(p);
  return ok;
}

// The names a mod may ask for them by.
#define ALSO(ret, name, params, args)     \
  EXPORT ret name##A params { return name args; } \
  EXPORT ret name##W params { return name args; }
ALSO(uint32_t, GetPrivateProfileString,
     (const void* a, const void* b, const void* c, void* d, uint32_t e, const void* f), (a, b, c, d, e, f))
ALSO(uint32_t, GetPrivateProfileInt, (const void* a, const void* b, int c, const void* d), (a, b, c, d))
ALSO(int, WritePrivateProfileString, (const void* a, const void* b, const void* c, const void* d), (a, b, c, d))

// --- Paths. A mod names its files as on Windows, from the game's folder:
// "scripts\Mod.ini", ".\\scripts\\Mod\\x.txt". Here the mods' folder is in
// the game folder's place, and a mod dropped in as it was packed sits one
// folder deeper ("Mod 1.2/scripts/Mod.ini"). So every path below the mods'
// folder that is not there is looked for in each mod's folder too, first in
// that of the mod whose code asks, and without a leading "scripts/".
static __thread char t_mod[NAME_MAX + 1];

EXPORT void lpm_mod_folder(const char* name) { strlcpy(t_mod, name ? name : "", sizeof t_mod); }

static int There(const char* p) {
  struct stat st;
  return fstatat(AT_FDCWD, p, &st, 0) == 0;
}

static int ParentThere(const char* p) {
  char dir[PATH_MAX];
  if (strlcpy(dir, p, sizeof dir) >= sizeof dir) return 0;
  char* s = strrchr(dir, '/');
  if (!s) return 0;
  *s = 0;
  return There(dir);
}

typedef int (*Test)(const char*);

static int Own(const char* rel, Test ok, char* out) {
  return *t_mod && snprintf(out, PATH_MAX, "%s/%s/%s", g_root, t_mod, rel) < PATH_MAX && ok(out);
}

static int Try(const char* rel, Test ok, char* out) {
  if (Own(rel, ok, out)) return 1;
  if (snprintf(out, PATH_MAX, "%s/%s", g_root, rel) < PATH_MAX && ok(out)) return 1;
  DIR* d = opendir(g_root);
  if (!d) return 0;
  int found = 0;
  struct dirent* e;
  while (!found && (e = readdir(d))) {
    if (e->d_name[0] == '.' || e->d_type != DT_DIR) continue;
    found = snprintf(out, PATH_MAX, "%s/%s/%s", g_root, e->d_name, rel) < PATH_MAX && ok(out);
  }
  closedir(d);
  return found;
}

static __thread int t_inside;

// The path to use for `in`: itself, or one written to `out`.
static const char* Fix(const char* in, char* out) {
  if (!in || !g_root_len || t_inside) return in;
  const int saved = errno;
  const char* use = in;
  char path[PATH_MAX];
  if (strlcpy(path, in, sizeof path) >= sizeof path) return in;
  for (char* p = path; *p; p++)
    if (*p == '\\') *p = '/';
  const char* rel = NULL;
  if (path[0] != '/') {
    rel = path;
  } else if (!strncasecmp(path, g_root, g_root_len) && path[g_root_len] == '/') {
    rel = path + g_root_len + 1;
  }
  while (rel && rel[0] == '.' && rel[1] == '/') rel += 2;
  while (rel && rel[0] == '/') rel++;
  if (!rel || !*rel) {
    if (strcmp(path, in)) use = strcpy(out, path);
    return use;
  }
  t_inside = 1;
  char full[PATH_MAX];
  snprintf(full, sizeof full, "%s/%s", g_root, rel);
  const char* bare = !strncasecmp(rel, "scripts/", 8) ? rel + 8 : NULL;
  if (There(full)) {
    use = strcpy(out, full);
  } else {
    if (bare && !*bare) bare = NULL;
    if (Own(rel, There, out) || (bare && Own(bare, There, out)) || Try(rel, There, out) ||
        (bare && Try(bare, There, out)) || Try(rel, ParentThere, out) || (bare && Try(bare, ParentThere, out)))
      use = out;
    else
      use = strcpy(out, full);
  }
  t_inside = 0;
  errno = saved;
  return use;
}

#define INTERPOSE(mine, theirs)                                                     \
  __attribute__((used, section("__DATA,__interpose"))) static const struct {        \
    const void *a, *b;                                                              \
  } interpose_##theirs = {(const void*)(uintptr_t)&mine, (const void*)(uintptr_t)&theirs}

static int my_open(const char* p, int flags, ...) {
  int mode = 0;
  if (flags & O_CREAT) {
    va_list ap;
    va_start(ap, flags);
    mode = va_arg(ap, int);
    va_end(ap);
  }
  char b[PATH_MAX];
  return open(Fix(p, b), flags, mode);
}
INTERPOSE(my_open, open);
// The one .NET opens files with.
int open_nocancel(const char*, int, ...) __asm__("_open$NOCANCEL");
INTERPOSE(my_open, open_nocancel);
static int my_stat(const char* p, struct stat* st) {
  char b[PATH_MAX];
  return stat(Fix(p, b), st);
}
INTERPOSE(my_stat, stat);
static int my_lstat(const char* p, struct stat* st) {
  char b[PATH_MAX];
  return lstat(Fix(p, b), st);
}
INTERPOSE(my_lstat, lstat);
static int my_access(const char* p, int m) {
  char b[PATH_MAX];
  return access(Fix(p, b), m);
}
INTERPOSE(my_access, access);
static int my_mkdir(const char* p, mode_t m) {
  char b[PATH_MAX];
  return mkdir(Fix(p, b), m);
}
INTERPOSE(my_mkdir, mkdir);
static int my_unlink(const char* p) {
  char b[PATH_MAX];
  return unlink(Fix(p, b));
}
INTERPOSE(my_unlink, unlink);
static int my_rmdir(const char* p) {
  char b[PATH_MAX];
  return rmdir(Fix(p, b));
}
INTERPOSE(my_rmdir, rmdir);
static int my_rename(const char* a, const char* z) {
  char b[PATH_MAX], c[PATH_MAX];
  return rename(Fix(a, b), Fix(z, c));
}
INTERPOSE(my_rename, rename);
static DIR* my_opendir(const char* p) {
  char b[PATH_MAX];
  return opendir(Fix(p, b));
}
INTERPOSE(my_opendir, opendir);
static int my_clonefile(const char* a, const char* z, uint32_t flags) {
  char b[PATH_MAX], c[PATH_MAX];
  return clonefile(Fix(a, b), Fix(z, c), flags);
}
INTERPOSE(my_clonefile, clonefile);
static int my_link(const char* a, const char* z) {
  char b[PATH_MAX], c[PATH_MAX];
  return link(Fix(a, b), Fix(z, c));
}
INTERPOSE(my_link, link);
static int my_chmod(const char* p, mode_t m) {
  char b[PATH_MAX];
  return chmod(Fix(p, b), m);
}
INTERPOSE(my_chmod, chmod);
static int my_utimensat(int at, const char* p, const struct timespec* t, int flags) {
  char b[PATH_MAX];
  return utimensat(at, Fix(p, b), t, flags);
}
INTERPOSE(my_utimensat, utimensat);
// .NET sets a file's times with this one.
static int my_setattrlist(const char* p, void* list, void* buf, size_t size, uint32_t options) {
  char b[PATH_MAX];
  return setattrlist(Fix(p, b), list, buf, size, options);
}
INTERPOSE(my_setattrlist, setattrlist);
