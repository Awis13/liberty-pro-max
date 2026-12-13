#!/usr/bin/env python3
"""Build a separate Mac app using Clang profiles of two street scenes.

Run after tools/lift.sh, with GTAIV_GAME_DIR set and a local IV save.
Uses the existing release preset and RECOMP_PGO without changing the
release build. See docs/building.md.
"""

import os
import re
from pathlib import Path
import shutil
import subprocess
import tempfile
import time

ROOT = Path(__file__).resolve().parents[1]
BUILD = ROOT / "out/build/pgo-mac"
APP_NAME = "Liberty Pro Max.app"
PLAYER = Path("gtaiv/drive_c/Documents and Settings/Player/Local Settings/"
              "Application Data/Rockstar Games/GTA IV")


def has_save(player):
    # Match save_paths::IsGameProfileFolder and first_menu::IsSave.
    saves = player / "savegames"
    if not saves.is_dir():
        return False
    for folder in saves.iterdir():
        if folder.name.lower() != "user_ee000000deadc0de" or not folder.is_dir():
            continue
        for slot in folder.iterdir():
            if (re.fullmatch(r"sgta4[0-9]{2}", slot.name.lower())
                    and slot.is_file() and slot.stat().st_size):
                return True
    return False


def build(profile):
    directory = BUILD / "training" if profile == "generate" else BUILD
    subprocess.run(["cmake", "--preset", "release", "-B", directory,
                    f"-DRECOMP_PGO={profile}"], cwd=ROOT, check=True)
    subprocess.run(["cmake", "--build", directory, "--target", "gtaiv",
                    "--parallel", os.getenv("CMAKE_BUILD_PARALLEL_LEVEL", "6")],
                   cwd=ROOT, check=True)
    subprocess.run(["codesign", "--verify", "--deep", "--strict", directory / APP_NAME], check=True)


def train(work, game, player, hour):
    # Give each run a fresh copy of the profile, even if the game autosaves.
    data = work / f"data-{hour}"
    for name in ("Settings", "savegames"):
        if (player / name).is_dir():
            shutil.copytree(player / name, data / PLAYER / name)
    keys = work / f"input-{hour}"
    keys.touch()
    profile = work / f"street-{hour}.profraw"
    log = BUILD / f"train-{hour}.log"
    env = dict(os.environ, LLVM_PROFILE_FILE=str(profile),
               CFFIXED_USER_HOME=str(work / "home"), XDG_DATA_HOME=str(data),
               GTAIV_SAVE_SYNC="0", GTAIV_SKIP_INTRO="1", GTAIV_CONTINUE="1",
               GTAIV_HIDDEN="1", GTAIV_BACKGROUND="1", RECOMP_AUDIO_MUTE="1",
               GTAIV_VSYNC="0", GTAIV_GFX="metal", GTAIV_INPUT_LIVE=str(keys),
               GTAIV_BENCH=f"-421.9,1494,18.9,90,{hour},1")
    for key in ("GTAIV_LOG", "GTAIV_TEST_INPUT", "GTAIV_FPS_LIMIT", "RECOMP_FRAME_LOG"):
        env.pop(key, None)
    print(f"Training at {hour}:00, log in {log}", flush=True)
    command = [BUILD / "training" / APP_NAME / "Contents/MacOS/gtaiv", "--no-launcher", "--game-dir", game,
               "--", "-width", "1920", "-height", "1080"]
    with log.open("wb") as output:
        process = subprocess.Popen(command, cwd=work, env=env, stdout=output,
                                   stderr=subprocess.STDOUT)
        try:
            # A cold shader cache and the execution counters can make
            # even the first load take minutes.
            deadline = time.monotonic() + 600
            while b"bench: player placed" not in log.read_bytes():
                if process.poll() is not None or time.monotonic() >= deadline:
                    raise SystemExit(f"Could not load the training scene. See {log}")
                time.sleep(0.5)
            with keys.open("a") as stream:
                stream.write("key W 18\n")
            try:
                process.wait(timeout=35)
                raise SystemExit(f"Game exited early. See {log}")
            except subprocess.TimeoutExpired:
                pass
        finally:
            # The port handles SIGTERM as a quit request and writes the
            # profile on ExitProcess. Never stop an unrelated game process.
            if process.poll() is None:
                process.terminate()
                try:
                    process.wait(timeout=20)
                except subprocess.TimeoutExpired:
                    process.kill()
                    process.wait()
    if process.returncode or not profile.is_file() or not profile.stat().st_size:
        raise SystemExit(f"No clean profile from training. See {log}")
    return profile


def main():
    game = Path(os.environ.get("GTAIV_GAME_DIR", "")).expanduser().resolve()
    if not (game / "GTAIV.exe").is_file():
        raise SystemExit("Set GTAIV_GAME_DIR to the game folder.")
    if not (ROOT / "generated/gen_000.cpp").is_file():
        raise SystemExit("Run tools/lift.sh first.")
    base = os.getenv("XDG_DATA_HOME") or Path.home() / "Library/Application Support"
    player = Path(base) / PLAYER
    if not has_save(player):
        raise SystemExit("A local GTA IV save is required for training.")
    build("generate")
    with tempfile.TemporaryDirectory(dir=BUILD) as directory:
        work = Path(directory)
        (work / "home").mkdir()
        profiles = [train(work, game, player, hour) for hour in (13, 21)]
        merged = work / "game.profdata"
        subprocess.run(["xcrun", "llvm-profdata", "merge", "-o", merged, *profiles],
                       check=True)
        # A different path on each build makes Ninja recompile all lifted
        # functions even when the only change was the training data.
        profile = BUILD / f"{work.name}.profdata"
        merged.replace(profile)
    build(profile)
    print(f"Profile-guided app: {BUILD / APP_NAME}")


if __name__ == "__main__":
    main()
