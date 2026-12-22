// What the game and its .NET script host (dotnet/host) share: one block of
// memory both map. Exactly one side runs at a time, the one `turn` names;
// the other waits (spinning a little, then on the socket between them).
// Plain C, used by src/dotnet_mods.cpp and dotnet/host/bridge.c; the managed
// side (dotnet/ScriptHookDotNet/Bridge.cs) reads the same offsets.
#pragma once

#include <stdint.h>

#define LPM_DOTNET_MAGIC 0x344D504Cu /* "LPM4" */

enum { LPM_TURN_GAME = 0, LPM_TURN_SCRIPT = 1 };

// What the script side asks for when it gives the turn to the game.
enum {
  LPM_OP_NONE = 0,
  LPM_OP_CALL = 1,  // run the native `hash`
  LPM_OP_DONE = 2,  // the scripts are done with this frame
  LPM_OP_POOL = 3,  // handles of all peds (0), vehicles (1), objects (2)
};

enum { LPM_ARG_VALUE = 0, LPM_ARG_STRING = 1, LPM_ARG_POINTER = 2 };

enum { LPM_MAX_ARGS = 32, LPM_SLOT_WORDS = 16, LPM_STRINGS = 16384, LPM_POOL = 4096, LPM_DRAW = 1 << 18 };

typedef struct {
  uint32_t kind;   // LPM_ARG_*
  uint32_t value;  // the value; an offset in `strings`; or nothing (its slot is the argument's)
} LpmArg;

typedef struct {
  uint32_t magic;            // 0
  uint32_t turn;             // 4   LPM_TURN_*, atomic
  uint32_t game_sleeps;      // 8   atomic
  uint32_t script_sleeps;    // 12  atomic
  uint32_t ready;            // 16  the scripts are compiled and can run, atomic
  uint32_t op;               // 20
  uint32_t frame;            // 24
  uint32_t screen_w;         // 28
  uint32_t screen_h;         // 32
  int32_t mouse_x;           // 36  kept by the scripts' side
  int32_t mouse_y;           // 40
  uint32_t script_count;     // 44  scripts running, for the log
  uint32_t reserved[4];      // 48
  uint8_t keys[256];         // 64  Windows virtual keys, 1 down
  uint32_t hash;             // 320
  uint32_t argc;             // 324
  uint32_t want_string;      // 328 the result is a string: put it in `strings`
  uint32_t status;           // 332 1 done, 0 no such native
  uint32_t result[4];        // 336
  LpmArg args[LPM_MAX_ARGS];                      // 352
  uint32_t slots[LPM_MAX_ARGS][LPM_SLOT_WORDS];   // 608   what pointer arguments point to, in and out
  char strings[LPM_STRINGS];                      // 2656
  uint32_t pool_kind;                             // 19040
  uint32_t pool_count;                            // 19044
  uint32_t pool[LPM_POOL];                        // 19048
  uint32_t draw_bytes;                            // 35432 this frame's drawing, taken at LPM_OP_DONE
  uint32_t draw_pad;                              // 35436
  uint8_t draw[LPM_DRAW];                         // 35440
} LpmShared;

#ifdef __cplusplus
#include <cstddef>
static_assert(offsetof(LpmShared, keys) == 64 && offsetof(LpmShared, hash) == 320 && offsetof(LpmShared, args) == 352 &&
              offsetof(LpmShared, slots) == 608 && offsetof(LpmShared, strings) == 2656 &&
              offsetof(LpmShared, pool) == 19048 && offsetof(LpmShared, draw) == 35440);
#endif
