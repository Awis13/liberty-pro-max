# Neo Bench — S1 on macOS

This measures **rendering** in one hidden, muted street scene on the release
build. A Present in this mode skips presentation to a display. The Metal
backend emits `s 0`. Do not infer refresh cadence, displayed fps, Game Mode,
latency, fullscreen performance or frame generation from this test.

New Metal logs also include a display callback record (`d`) keyed by the
source Present serial. The reader keeps the older `s` records separate.
`frames.display` reports hidden, unavailable, empty-window, dropped and
shown counts, missing callbacks, the p99 and longest display intervals
and p95 time from Present to display. In hidden runs all results must
be hidden and the interval and latency fields stay null. The timing
starts at Present, after the game has already sampled input.

## Run

Use the [manual release build](building.md) with the lifted sources already
in `generated/`. Run from the port repository. The scripts need macOS, the
command line developer tools, Python 3.10+, a sibling `../GTAIV` clone with
the game files, installed launcher preferences and a local save. Connect AC
power, turn off Low Power Mode, keep the same displays and close the game.

```sh
cmake --preset release
cmake --build --preset release
python3 -m unittest discover -s tools/neo_bench -b
tools/neo_bench/run prime
tools/neo_bench/run
```

The last command alone runs S1. Prime the private shader cache first for
comparisons. The daily cache persists under `../results/YYYY-MM-DD-neo-state/`.
Check the recorded runtime and Metal file counts and byte sizes, especially
after a new build or a date change. The runner never clears a cache.

| Command after `tools/neo_bench/run` | Configuration | Measurement |
|---|---|---|
| `prime` | b | 10 s to populate the cache, discard for comparisons |
| `cold` (default) | b | 30 s from a cooled Mac |
| `pilot` | b | 30 s after at least 45 s of cooling |
| `pilot --drive day` or `pilot --drive night` | b | 5 s of unassisted driving with vehicle, movement, time and weather checks |
| `cold --lean` | b | same, with just the common fps reports and system probes |
| `warm` | b | 30 s after GPU time stabilizes |
| `validate` | b | 10 s with the Metal debug layer and NSLog error mode |
| `user` | a | 30 s using the copied launcher and in-game settings |

For short comparisons, use `pilot --temporal full` and vary one switch
at a time. The report includes p95 GPU time and p99 render interval. The
night drive requires rain. Pilot results do not establish sustained speed.

* `--cascade-tile 1536` (Balanced) and `--cascade-tile 1024` (Performance)
  limit the 2048-pixel sun shadow tiles. Smaller requests and explicit
  FusionFix high-resolution cascades are preserved. The benchmark rejects
  a requested limit if no matching allocation was logged.
* `--skip-cleared-depth` allows a full initial depth clear to initialize
  the scaled proxy. The launcher enables this together with either limit.
  Configuration b clears both overrides before applying the explicit
  switches. Configuration a retains the saved settings.

**Configuration a** uses the stored launcher options. The headless helper
reads an export via stdin, registers defaults and applies the same
`ApplyOptions`, `ApplyLauncherLanguage` and `ApplyBloomOwner` as the Mac
launcher using a volatile domain. The game loads the copied SETTINGS.CFG.
**Configuration b** overrides the upscaler with SMAA and spatial MetalFX,
render scale 0.88, 1920×1200 output, vsync off and a 60 fps ceiling. A
lower user cap would hide changes in throughput. Both use the game's
`--no-launcher` path. Its log records the final command line including the
defaults, commandline.txt and explicit arguments in that order. The last
back buffer and scaler lines verify the actual dimensions. The fps limit
comes from the final environment.

## Temporal motion experiments

The experiment uses the matching local `neo/temporal-motion` branches in
the port and `vendor/x86recomp`. The engine commit in `X86RECOMP` is local.
A fresh checkout needs that commit before following the manual build.
After building the port and its pinned engine, run
`tools/neo_bench/run validate --temporal full` to check the temporal path.
These modes replace configuration b's upscaler and scale with
`RECOMP_UPSCALER=metalfx` and `RECOMP_RENDER_SCALE=0.67`. At 1920×1200
the input is 1286×804. The user preset is left alone.

| Argument to `--temporal` | Experimental switches set to 1 |
|---|---|
| `baseline` | None |
| `mask` | `GTAIV_MFX_REACTIVE` |
| `objects` | `GTAIV_OBJECT_MOTION` |
| `both` | `GTAIV_MFX_REACTIVE` and `GTAIV_OBJECT_MOTION` |
| `full` | Both plus `GTAIV_MFX_SAMPLING` |

All three switches default to off. They require the MetalFX temporal
upscaler. No ray tracing is needed. The mask requires macOS 14.4 or newer.
The sampling switch adjusts the Halton cycle to the nearest integer to
8 divided by the squared render scale and adds log2(render scale) to the
LOD bias of mipmapped material textures. It leaves render targets alone.

The renderer captures the clip positions **after vertex animation and before
jitter** for eligible depth-writing draws. With object capture active
the original vertex shader, capture variant and replay all use safe
floating-point math. Their depth values must agree exactly. Relaxing the
equality test can let a hidden object override a closer surface. The two
math modes have separate shader and pipeline cache keys. With either
switch on, the port names the entity behind each draw ([`motion_owner.cpp`](../src/motion_owner.cpp)):
it notes which draw-list commands each vehicle, pedestrian or cutscene object
adds and makes the render thread run those commands under that owner
(`gfx::SetDrawOwner`). A named draw can pair only with the same owner's
draws in the preceding frame. IDs include the pool, slot address, generation
and model, so replacing an entity in its slot breaks the old history. Pool
layout and globals follow the public IV-SDK [CPool](https://github.com/Zolika1351/iv-sdk/blob/main/include/CPool.h)
and [CPools](https://github.com/Zolika1351/iv-sdk/blob/main/include/CPools.h)
for 1.0.8.0. An unverified slot receives a temporary ID for that submission
and cannot reuse previous motion. Vehicles, pedestrians and cutscene objects
can also be captured without a material tag. Set `GTAIV_MOTION_OWNERS=0`,
or pass `--no-owners` to the runner, to disable owner matching and that
additional capture. Material tags in
[`motion_tokens.h`](../src/motion_tokens.h) include vehicles and pedestrians
drawn before lighting. The engine also considers skinned draws. It matches
meshes across consecutive frames by buffer identity, versions and topology.
For up to eight identical instances of one owner (or of draws without one),
the renderer minimizes total squared travel, with a six-unit limit per pair.
It rejects unequal counts and partial groups at the capture limit. Near ties
are rejected unless one named owner's submission order is within the cost
tolerance. That shortcut assumes stable order for indistinguishable parts.
A cut, skipped frame, streaming change or ambiguous match leaves camera
motion in place.
The optional mask starts with changes in depth since deferred lighting.
It marks unmatched captures and invalid previous positions, even at
unchanged depth. Valid depth-tested replay writes previous minus current UV.
An off-screen previous point keeps that motion and sets the mask. Motion
of half the image or more on either axis and points behind the camera
keep camera motion and set the mask. In mask-only mode the engine still
matches geometry but retains camera motion and marks deviations exceeding
half an input pixel as well as invalid history.

In diagnostic runs, the engine samples visibility every 120 frames with
replays. `motion_samples` in the summary totals depth-test passes **after**
the player has been placed. Group 1 covers vehicle materials, group 2
character materials, group 0 other skinned meshes. The mask count covers
unmatched replays, excluding the separate depth comparison. Draws may
overlap. These figures measure coverage. They cannot establish unique pixel
or object counts, motion magnitude or the amount of ghosting. Traffic varies by run.
The `m` records in the frame log account for captures, vertices, matches,
unmatched draws (including ambiguous groups), budget drops, allocation
failures, availability of lighting depth, CPU recording time and, from
engines with draw owners, the captures that had an owner (`owned`).
`frames.motion` contains totals and mean CPU times over the measured
window. The timed `metalfx motion` pass excludes vertex capture in scene
draws. Object runs require both vehicle and character visibility samples.

### Three-frame image checks

`tools/neo_bench/run shots --scene drive` uses a nearby streamed vehicle,
places it on the road and gives it forward speed. The car can change
between runs. `tools/neo_bench/run shots --scene sprint` places the
character on the plaza and uses a virtual pad to move sideways while
turning the camera. These are short visual checks, separate from the
timed S1 benchmark. Both use the full temporal switches, disable in-game
motion blur and depth of field, and cap rendering at 30 fps. Readback
stalls rendering. Keep the system on AC power.

The runner checks three consecutive presents, a constant actor handle,
player motion, the scaler, the mask and Metal validation. Each BMP has a
`.motion` companion with a little-endian header of four uint32 values
(width, height, mask present, reset), a column-major 4×4 float camera
matrix, RG16Float motion, Depth32Float depth and an R8Unorm mask. Planes
have no padding. Compare the current colour to the preceding BMP at UV
plus the motion vector. Occlusion, postprocessing, UI and lighting can
change the colour even for correct vectors. A stable gameplay handle
alone does not identify a particular mesh in the render queue.

The runner also sets `GTAIV_SHOT_SCENE=1` with `GTAIV_SHOT_MOTION=1`.
This optional diagnostic copies the resolved back buffer after sharpening
and fog, before subsequent HUD draws. Each `.bmp.motion.scene` contains
a little-endian `<4IQ20f` header and tightly packed BGRA8 pixels in
output resolution. The fields are version (1), width, height, reversed
depth, device serial, jitter X/Y in input pixels, near and far planes
(both zero if unknown), then 16 floats of the original world-to-clip
matrix in row order. The runner requires a valid projection and increasing
serials. Readbacks can consume extra device serials between presents.
Compare the scene to the final BMP to locate overlays. The split relies
on detecting the game's full-screen composite and cannot separate UI
already drawn earlier.

### Side view of two cars

`tools/neo_bench/run shots --scene crossing` records 15 consecutive
presents (about 365 MiB) with the same settings. In the isolated test
only, the player is hidden and two already moving cars of the same model
are placed in opposing lanes. The far car has its heading constrained.
The runner checks both handles and the model throughout, a change in
longitudinal order, separate lanes and significant rotation of the two
camera-facing wheels of the near car. Traffic can invalidate a run.

The summary records world coordinates in `lanes` and foreground wheel
angles in radians in `wheel_angles`, indexed by wheel then shot. Use
wrapped differences between successive angles. See the IV-SDK
[vehicle layout](https://github.com/Zolika1351/iv-sdk/blob/main/include/CVehicle.h)
and [native identifiers](https://github.com/Zolika1351/iv-sdk/blob/main/include/Scripting/NativeHashes.h).
For image checks, multiply the UV vectors by the input width and height.
A near car moving right has negative horizontal backward motion on its
body. Expect the opposite on visible parts of the far car. Compare local
rotation at each rim to the foreground wheel angles. Camera perspective,
steering and occlusion limit a 2D fit. For this camera, reversed depth and the 1286×804 input,
`scene_inputs[i].body_motion` reports samples for the near and far car
in that order. Lane positions and depth select two regions eroded by
two pixels. The report counts opposite horizontal vectors above one
input pixel, masked pixels and unmasked motion shorter than one pixel.
`largest_patch` is the area of the largest eight-connected group of
those low-motion samples in the frame. Empty regions give zero samples.
These are diagnostic regions. Other traffic, disocclusion and model shape
can affect the result. Inspect the scene before attributing a patch to
a particular surface.

Native references for the scenes include
[vehicle lookup](https://happinessmp.net/natives/GET_CLOSEST_CAR/),
[vehicle placement](https://happinessmp.net/natives/SET_CAR_COORDINATES/),
[initial speed](https://happinessmp.net/natives/SET_CAR_FORWARD_SPEED/) and
[clothing](https://happinessmp.net/natives/SET_CHAR_COMPONENT_VARIATION/).

The feature skips instanced draws, frequently rewritten or unidentified
buffers, nonstandard viewports, clipped or biased geometry and effects
without depth writes. The two GPU position buffers occupy 8 MiB together.
Each frame is limited to 262144 vertices, 393216 triangles and 2048 draws.
The renderer keeps the normal camera field for geometry outside that limit.
The scene still reaches MetalFX after the game's post-processing. The
motion pass can supply a future interpolation pass, but these switches
do not create intermediate frames.

### Image diagnostics before interpolation

Use the same isolated runner for each capture. Only the offline step
needs extra packages. The following commands run from the project root.

```sh
python3 -m venv out/quality
out/quality/bin/python -m pip install -r tools/neo_bench/requirements-quality.txt
out/quality/bin/python -m unittest discover -s tools/neo_bench
tools/neo_bench/run shots --scene static
out/quality/bin/python tools/neo_bench/quality.py /path/to/printed/run/directory
```

The analyzer accepts several directories. It rechecks logs, simulation
steps, presents, serials, headers and finite input data before writing
`quality.json` and a self-contained `quality.html` in each directory.
A review result returns exit code 1. Keep the captures and illustrated
reports local. At 1920×1200 the complete set needs about 2 GiB.

| Scene | Presents | What the check covers |
| --- | ---: | --- |
| `static` | 19 | A stationary view, 18 jitter phases and wrap. Motion p95 below 0.1 input pixel and temporal luma variation. |
| `camera` | 16 | +12° FOV and return, abrupt turn, a single coincident reset, then usable history. Exclude the cut itself from pair scores. |
| `follow` | 9 | Compare rear body reprojection with the camera-only field while driving. |
| `animation` | 9 | Sprint with moving camera. Estimate head, upper body and leg bands on the largest nearby silhouette after removing the ground. These are image regions without joint IDs. |
| `occlusion` | 15 | Opposing lanes as in crossing. Check revealed depth and look for foreground motion on distant scenery. Compare near-lane slow samples with background depth at the same location in other frames. Keep all raw warnings. |
| `hud` | 12 | Toggle radar and HUD on, off and back on. Check final pixels against the pre-overlay scene, including a correlation check against an off frame. Phone, subtitles and menus need their own scenes. |
| `reference` | 3 | Fixed 1/60 s simulation interval, moving vehicle, independent midpoint history. |

Only the reference capture sets `GTAIV_SHOT_REFERENCE=1` and a 60 fps
cap. Simulation time comes from the game clock. Other captures may have
uneven time steps because of readback stalls. Two temporal scalers see
the same warmup through A. Only the second sees B. The first resumes
at C with the previous camera and object buffers from A. B and C use
the same next jitter phase. The analyzer compares the camera transform
against both candidate anchors. The renderer test also changes topology
at B to catch accidental reuse. This isolates the renderer histories
under test. The game itself advances through all three frames.

The reference report compares holding A against the real B as a control.
`endpoints.json` lists A, C and the C → A motion/depth file. For a future
external midpoint image, run `quality.py DIRECTORY --candidate IMAGE.png`
with an 8-bit RGB image at output resolution without UI. This writes
`candidate.json` and `candidate.html` separately. The comparison reports
RGB PSNR, luma SSIM and LDR FLIP with pixels per degree. Identical images
have null PSNR and an explicit flag. No interpolation runs in this suite.

All thresholds are local diagnostics at 1286×804 with reversed depth.
Motion is in input pixels. The camera check reconstructs the mapping
from the two recorded view projections. RGB MAE uses the same unmasked,
in-bounds samples for both motion fields on downsampled pre-HUD images.
The three highest local errors use a 48×48 window with at least 10%
valid pixels. Revealed surfaces may have no previous correspondence.
Feature-track EPE uses forward/backward Lucas–Kanade consistency and is
only an estimate. A large value can also indicate a tracking failure.
The controlled `temporal_motion` GPU test compares deformed triangles to
a separate CPU projection and requires p95 EPE below 0.5 pixel in both
depth modes. A passing capture does not establish output quality or
display pacing.

### Additional scene probes

These use the same capture and analysis commands. Keep the computer on
AC and allow the runner to enforce cooling and player-data isolation.
The capture status covers the readback. Inspect the checks and notes in
the offline report to see which scene conditions were actually observed.

| Scene | Samples | Evidence |
| --- | ---: | --- |
| `interface` | 10 + 4 | The game draws and clears a known subtitle. Scripted keys then request the phone, its dismissal, the pause map and the return to gameplay. These last four screenshots may span a simulation pause. |
| `joints` | 10 | Project 21 named skeletal points with the recorded view projections and compare backward travel to local surface motion and a camera-only estimate. |
| `night` | 10 | Check time, weather and rain strength while driving. Report RGB residuals on two areas beside the car where unmasked motion leads to consistent depth in the previous view. |
| `glass` | 12 | Compare a stationary car before and after removing the side windows. Require a change in both the native window state and the image. Report changed pixels at similar depth with no reactive mask. |
| `lod` | 24 | Move one frozen vehicle away from the camera in 3.5 m steps. Check for replacement geometry, history rejection and recovery. |

For the interface probe, the ten subtitle frames are consecutive. The
additional images are named `phone.bmp`, `closed.bmp`, `map.bmp` and
`resumed.bmp`. A successful screenshot request does not prove that the UI
opened. Check both the final colour and the scene before UI, as well as
the map thumbnail. No score spans the pause. A resumed screenshot taken
after settling cannot establish the exact reset on the first frame back.

The skeleton test samples a 7×7 neighbourhood, requiring at least 15
unmasked pixels within 0.24 m of projected joint depth in both frames.
The reported difference is in render pixels. A centre inside a limb can
move differently from its surface. Partial visibility, skinning, pose
timing and local rotation can all affect this comparison. The controlled
GPU test remains the source of exact endpoint error.

`GTAIV_SHOT_OWNERS=1` adds per-owner mesh counts for the vehicle probes
only. The analyzer joins GPU scene serials and live vehicle identities.
A drop of more than 25% in captured triangles with new mesh keys is a
candidate LOD change. This signal can also reflect culling. Incomplete
or overlarge groups are omitted. Missing coverage, absent changes and
unconfirmed UI actions must not be interpreted as clean renderer results.
The glass probe covers side windows only. Rain, glare and reflections
can change colour without changing the geometric motion field.

The probes use public [native signatures](https://github.com/Zolika1351/iv-sdk/blob/main/include/Scripting/BaseScripting.h),
[weather fields](https://github.com/Zolika1351/iv-sdk/blob/main/include/CWeather.h)
and the [GTA IV bone identifiers](https://github.com/sannybuilder/library/blob/master/gta_iv/enums.json).

## Isolation and checks

* Every launch starts from the release `gtaiv`, **all** current
  `x86recomp/*.dylib` products and `macos/Info.plist`. The app in the build
  directory may contain stale libraries. The runner compares SHA-256
  before edits, sets the name to Liberty Neo Bench and the identifier to
  `io.github.wroblewski476.neo.bench`, localizes rpaths, hashes the signing
  inputs, signs ad hoc and verifies the signature and final file list.
  It checks `otool -L`, `LC_RPATH` and dyld's actual library loads. System
  and Homebrew dependencies use absolute paths.
* A fresh data copy goes under XDG_DATA_HOME. HOME and CFFIXED_USER_HOME
  point at the private home. The game receives an explicit environment
  assembled from clean helper output, fixed system paths and overrides.
  GTAIV_SAVE_SYNC is forced to 0 even if the launcher enables it.
  GTAIV_LOG is private. Darwin's STDBUF2=L keeps stderr line buffered after
  freopen, including in lean mode. Intro skipping and continue are forced on.
  GTAIV_HIDDEN, GTAIV_BACKGROUND and RECOMP_AUDIO_MUTE are 1.
  GTAIV_FULLSCREEN is always window. The runner has no onscreen mode.
* Another gtaiv blocks startup. If one appears mid-run the runner stops
  only its own child. Normal completion also uses SIGTERM after a margin
  for frame log flushing. The temporary app and data copy are then removed.
* Check `isolation.json` even for rejections. The runner compares file lists,
  nanosecond mtimes, sizes, inodes and link targets for the installed app,
  its /Applications link, player data, shared runtime cache, gtaiv*.log and
  preference files. It also compares hashes of the exported preferences.
  Changes reject the run, regardless of who made them. These snapshots
  cannot detect transient writes that leave identical metadata.
* The private result folders include local paths and game logs. Keep them
  local. Stop on any isolation failure and investigate the difference.

## Timing and interpretation

The game places the player once via GTAIV_BENCH at
`-421.9,1494,18.9,90,13,1`. Allow 15 seconds for streaming and check
subsequent play log samples for position, heading, time, on-foot status and
exterior. Missing natives or failed checks reject the run. The current port
does not read back the weather or camera for this test.

Cold refers to **hardware**, with at least 360 s since the previous bench
process and a nominal thermal state. Warm runs also wait at least 360 s before
starting their own warm-up. Prime, validation and user runs wait at least
45 s between processes. For warm measurements, compute median GPU busy time over successive
non-overlapping 30 s windows after settling. Both relative changes across
the last three medians must be below 3%. Three minutes of cooling on a fanless M1
proved insufficient even after a return to nominal. These are pilot parameters. Check
the medians and the subsequent measurement for drift. A short plateau does
not establish sustained performance.

Each run writes `../results/YYYY-MM-DD-HHMMSS-s1-*/summary.md` and
`summary.json` with its status, machine and Git revisions. Review
`launcher.json` (before overrides), `env.txt` (exact child environment),
`launch.json`, `manifest.txt`, `startup.log`, `game.log` and, with diagnostics,
`frames.log`. Use accepted runs with comparable power, cache, save hashes
and display information.

* Join p, c, g, q and r by serial. An intermediate readback can skip a
  serial. Compare p timestamps with intervals and check missing partners,
  duplicates, drops and pass IDs. Missing trailing completions outside
  the window are counted separately. Unknown event types are skipped.
* Frame fps counts Present timestamps in the half-open measurement window
  divided by its duration. Check continuity including both boundaries.
  Intervals count toward the low where they end. For each low
  use the reciprocal of the mean of the slowest floor(N × fraction)
  intervals, with at least five tail observations (500 or 5000 intervals).
  A short run usually gives null for 0.1% low. Slot wait and render-thread
  record time come from c. Hitch events above 50 ms, PERF and loading
  messages are diagnostic clues only.
* GPU busy time is g. Sum repeated q pass names within each frame. Raw
  pass times use the stage counters. Normalized times multiply each
  frame's passes by g / sum(q) before averaging. This apportions busy time
  and does not measure isolated costs. Both columns use frames with g and
  a positive q sum, including zeros for absent passes. Check pass_frames.
  A GPU without stage counters produces null pass data.
* The 95% percentile bootstrap resamples complete five-second fps blocks
  (5000 draws, fixed seed). For matched runs use `frames.bootstrap(a, b)`
  on paired run metrics in matched order. Its result is for B minus A.
  Use an ABBA or BAAB order. A small pilot interval describes these
  samples only. It cannot establish equivalence.
* For diagnostic overhead compare `common_fps` from six complete five-second
  reports after the next report boundary in both modes. This window can
  start a few seconds later than the exact 30 s frame window. Lean omits
  frame logging, pass timing, HITCH, PERF and LOAD_LOG. Both modes retain
  GTAIV_FPS_REPORT=5, the scene checks and the system samplers.
* `system.jsonl` samples thermal state, power source, Low Power Mode,
  process physical footprint and system swap once per second. A serious or
  critical thermal sample or loss of AC power invalidates the run.
  `counters.jsonl` is optional, following a separate unprivileged IOReport
  probe. GPU MHz on M1 uses GPUPH active-state residencies and the local
  pmgr frequency table. Energy integrates the corresponding system-wide
  CPU or GPU Energy Model power over measured time, clipping boundary
  intervals. It excludes other components and is not per-process energy.
  Unsupported readings or less than 95% coverage give null.
