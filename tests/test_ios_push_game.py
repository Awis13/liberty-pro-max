"""Transfer-plan regressions; no Apple device or game installation required."""
import importlib.util
import json
import os
from pathlib import Path
import tempfile
import contextlib
import io
import subprocess
from types import SimpleNamespace
import unittest
from unittest.mock import patch


spec = importlib.util.spec_from_file_location(
    "ios_push_game", Path(__file__).resolve().parents[1] / "tools/ios_push_game.py"
)
upload = importlib.util.module_from_spec(spec)
spec.loader.exec_module(upload)
ROOT = Path(__file__).resolve().parents[1]
spec = importlib.util.spec_from_file_location("code_mods", ROOT / "tools/code_mods.py")
code_mods = importlib.util.module_from_spec(spec)
spec.loader.exec_module(code_mods)
# PE32 DLLs made to order.
spec = importlib.util.spec_from_file_location("pe_fixture", ROOT / "tests/pe_fixture.py")
dlls = importlib.util.module_from_spec(spec)
spec.loader.exec_module(dlls)


class TransferPlanTests(unittest.TestCase):
    def setUp(self):
        self.directory = tempfile.TemporaryDirectory()
        self.addCleanup(self.directory.cleanup)
        self.root = Path(self.directory.name)
        # No mods built in unless a test says so: never the checkout's own
        # generated/mods.
        environment = patch.dict(os.environ, {"MODS_DIR": str(self.root / "no-mods")})
        environment.start()
        self.addCleanup(environment.stop)

    def plan(self, relative):
        return list(upload.plan(self.root, relative))

    def test_empty_directory_is_skipped(self):
        (self.root / "empty").mkdir()
        self.assertEqual(self.plan("empty"), [])

    def test_empty_directory_tree_is_skipped(self):
        (self.root / "empty/nested/leaf").mkdir(parents=True)
        self.assertEqual(self.plan("empty"), [])

    def test_zero_byte_file_is_preserved(self):
        (self.root / "zero").touch()
        self.assertEqual(self.plan("zero"), [("zero", 0)])

    def test_directory_with_zero_byte_file_is_preserved(self):
        (self.root / "data/nested").mkdir(parents=True)
        (self.root / "data/nested/zero").touch()
        self.assertEqual(self.plan("data"), [("data", 0)])

    def test_symlink_to_directory_with_zero_byte_file_is_preserved(self):
        (self.root / "target").mkdir()
        (self.root / "target/zero").touch()
        (self.root / "link").symlink_to(self.root / "target", target_is_directory=True)
        self.assertEqual(self.plan("link"), [("link", 0)])

    @unittest.skipIf(os.geteuid() == 0, "root reads any directory")
    def test_unreadable_directory_is_an_error_not_empty(self):
        locked = self.root / "data/locked"
        locked.mkdir(parents=True)
        (locked / "content").write_bytes(b"game")
        locked.chmod(0)
        self.addCleanup(locked.chmod, 0o700)
        with self.assertRaises(PermissionError):
            self.plan("data")

    @unittest.skipIf(os.geteuid() == 0, "root reads any directory")
    def test_unreadable_directory_beside_files_is_an_error(self):
        (self.root / "data").mkdir()
        (self.root / "data/content").write_bytes(b"game")
        locked = self.root / "data/locked"
        locked.mkdir()
        (locked / "more").write_bytes(b"game")
        locked.chmod(0)
        self.addCleanup(locked.chmod, 0o700)
        with self.assertRaises(PermissionError):
            self.plan("data")
        # A folder over CHUNK is split: still an error, not a raw one in listdir.
        with patch.object(upload, "CHUNK", 2), self.assertRaises(PermissionError):
            self.plan("data")
        with self.assertRaises(PermissionError):
            upload.size_of(self.root / "data")

    def test_chunked_plan_skips_empty_tree_and_preserves_other_files(self):
        (self.root / "pc/data/face/nested").mkdir(parents=True)
        (self.root / "pc/data/zero").touch()
        (self.root / "pc/data/content").write_bytes(b"game")
        with patch.object(upload, "CHUNK", 4):
            self.assertEqual(self.plan("pc"), [
                ("pc/data/content", 4), ("pc/data/zero", 0)
            ])

    def run_transfer(self, fail=False):
        (self.root / "GTAIV.exe").write_bytes(b"game")
        events = []

        def copy(command, **kwargs):
            source = Path(command[command.index("--source") + 1])
            destination = command[command.index("--destination") + 1]
            if destination.endswith("/.gtaiv-transfer-status"):
                events.append(source.read_text().strip())
                return subprocess.CompletedProcess(command, 0, "", "")
            events.append("payload")
            return subprocess.CompletedProcess(command, 1 if fail else 0, "", "copy failed" if fail else "")

        with patch.object(upload.sys, "argv", ["ios_push_game.py", str(self.root), "device", "app"]), \
             patch.dict(os.environ, {"STATE": str(self.root / "state"), "DEST": "Library/Caches/game", "PARALLEL": "1"}), \
             patch.object(upload.shutil, "disk_usage", return_value=SimpleNamespace(free=1 << 40)), \
             patch.object(upload.subprocess, "run", side_effect=copy), \
             contextlib.redirect_stdout(io.StringIO()):
            if fail:
                with self.assertRaises(SystemExit):
                    upload.main()
            else:
                upload.main()
        return events

    def push(self, game, mods=None):
        """Runs main() on `game` (MODS_DIR: `mods`, else the setUp's none);
        the (source, destination) of every copy but the status marker."""
        copies = []

        def copy(command, **kwargs):
            destination = command[command.index("--destination") + 1]
            if not destination.endswith("/.gtaiv-transfer-status"):
                copies.append((command[command.index("--source") + 1], destination))
            return subprocess.CompletedProcess(command, 0, "", "")

        environment = {"STATE": str(self.root / ("state-%d" % len(self.pushes))), "PARALLEL": "1"}
        if mods is not None:
            environment["MODS_DIR"] = str(mods)
        self.pushes.append(copies)
        with patch.object(upload.sys, "argv", ["ios_push_game.py", str(game), "device", "app"]), \
             patch.dict(os.environ, environment), \
             patch.object(upload.shutil, "disk_usage", return_value=SimpleNamespace(free=1 << 40)), \
             patch.object(upload.subprocess, "run", side_effect=copy), \
             contextlib.redirect_stdout(io.StringIO()):
            upload.main()
        return copies

    def mod_game(self):
        """A game folder with code mods, those tools/code_mods.py takes and
        one it leaves out, beside other files."""
        game = self.root / "game"
        asi = dlls.plain_asi
        files = {
            "GTAIV.exe": b"game", "common/data/x.dat": b"common", "pc/audio/y.rpf": b"pc",
            "update/update.rpf": b"update", "lang.ini": b"lang",
            "Root.asi": asi(imports=[("RootDep.dll", ["Go"])]),
            "RootDep.dll": asi(exports=[("Go", dlls.TEXT)]),
            "Root.ini": b"[root]", "RootDep.cfg": b"dep", "Root.exe": b"MZ", "readme.txt": b"a store's",
            "lang.asi": asi(), "dinput8.dll": b"MZ loader", "PlayGTAIV.exe": b"MZ",
            "Scripts/Trainer.asi": asi(imports=[("helper.dll", ["Go"])]),
            "Scripts/helper.dll": asi(exports=[("Go", dlls.TEXT)]), "Scripts/Trainer.ini": b"[keys]",
            "Scripts/Trainer/teleports.xml": b"<t/>", "Scripts/Trainer/empty.txt": b"",
            "Scripts/Trainer/old.exe": b"MZ", "Scripts/.DS_Store": b"finder", "Scripts/.git/HEAD": b"x",
            "Scripts/other.dll.bak": b"bak",
            "plugins/FusionFix.asi": asi(), "plugins/FusionFix.ini": b"[fusion]",
        }
        for rel, blob in files.items():
            (game / rel).parent.mkdir(parents=True, exist_ok=True)
            (game / rel).write_bytes(blob)
        return game

    def test_code_mods_stay_on_the_mac(self):
        # The .asi files and the DLLs they need are built into the app
        # (cmake/code_mods.cmake), so none goes to the device: not those
        # tools/code_mods.py takes (the game folder itself, scripts/ and
        # plugins/ in any case, and the DLLs found beside the game or the
        # .asi), nor any other .asi, .dll or .exe. Their other files go, as
        # the mod looks for them in the game folder, when it is built in.
        self.pushes = []
        game = self.mod_game()
        real = Path(os.path.realpath(game))
        mods = code_mods.gather(game, dlls.PROVIDED)
        self.assertEqual([m.guest for m in mods if not m.why],
                         ["lang.asi", "Root.asi", "RootDep.dll", "Scripts\\helper.dll",
                          "Scripts\\Trainer.asi"])
        self.assertEqual([m.guest for m in mods if m.why], ["plugins\\FusionFix.asi"])
        built = self.root / "mods"
        manifest = code_mods.prepare(game, built, dlls.PROVIDED)
        self.assertEqual([e["name"] for e in manifest["left_out"]], ["plugins\\FusionFix.asi"])

        game_files = ["GTAIV.exe", "common", "lang.ini", "pc", "update"]
        copies = self.push(game, built)
        relative = sorted(Path(source).relative_to(real).as_posix() for source, _ in copies)
        self.assertEqual(relative, sorted(game_files + [
            "Root.ini", "RootDep.cfg", "Scripts/Trainer.ini", "Scripts/Trainer/empty.txt",
            "Scripts/Trainer/teleports.xml", "Scripts/other.dll.bak"]))
        for source, destination in copies:
            self.assertEqual(destination, "Documents/game/" + Path(source).relative_to(real).as_posix())
            if Path(source).relative_to(real).as_posix() not in game_files:
                self.assertNotIn(Path(source).suffix.lower(), (".asi", ".dll", ".exe"))
            for mod in mods:
                path = Path(os.path.realpath(mod.path))
                self.assertFalse(path == Path(source) or Path(source) in path.parents, (source, mod.guest))

        # Built without any, the plan is the game's files and nothing else:
        # no generated/mods (none, or GTAIV_CODE_MODS=0) or a manifest that
        # lists none (all left out).
        none = self.push(game)
        self.assertEqual(sorted(Path(source).relative_to(real).as_posix() for source, _ in none), game_files)
        left_out = self.root / "left-out"
        left_out.mkdir()
        (left_out / "manifest.json").write_text(json.dumps(
            {"modules": [], "left_out": manifest["modules"] + manifest["left_out"]}))
        self.assertEqual(self.push(game, left_out), none)
        # The same game folder without any mod files at all.
        bare = self.root / "bare"
        for rel in ("GTAIV.exe", "common/data/x.dat", "pc/audio/y.rpf", "update/update.rpf", "lang.ini"):
            (bare / rel).parent.mkdir(parents=True, exist_ok=True)
            (bare / rel).write_bytes(b"x")
        self.assertEqual([(Path(s).relative_to(os.path.realpath(bare)), d) for s, d in self.push(bare)],
                         [(Path(s).relative_to(real), d) for s, d in none])

    def test_mod_folder_gone_since_the_build(self):
        # A module's folder that is no longer in the game folder sends
        # nothing of it, and stops nothing.
        game = self.root / "game"
        (game / "plugins").mkdir(parents=True)
        (game / "plugins/Plug.ini").write_bytes(b"[plug]")
        (self.root / "mods").mkdir()
        (self.root / "mods/manifest.json").write_text(json.dumps({"modules": [
            {"name": "scripts\\Gone.asi"}, {"name": "plugins\\Plug.asi"}], "left_out": []}))
        self.assertEqual(upload.mod_files(os.path.realpath(game), self.root / "mods"), ["plugins/Plug.ini"])

    def test_damaged_manifest_stops_with_a_message(self):
        # Not a traceback: what is wrong and what to do, and nothing sent.
        game = self.root / "game"
        (game / "scripts").mkdir(parents=True)
        (game / "GTAIV.exe").write_bytes(b"game")
        mods = self.root / "mods"
        mods.mkdir()
        for text in ('{"modules": [', '{"modules": 5}', '{"modules": [{"file": "x/x.asi"}]}',
                     '[]', '{"modules": [{"name": 7}]}', b"\xff\xfe"):
            with self.subTest(text=text):
                (mods / "manifest.json").write_bytes(text if isinstance(text, bytes) else text.encode())
                calls, out = [], io.StringIO()
                with patch.object(upload.sys, "argv", ["ios_push_game.py", str(game), "device", "app"]), \
                     patch.dict(os.environ, {"STATE": str(self.root / "state"), "MODS_DIR": str(mods)}), \
                     patch.object(upload.subprocess, "run", side_effect=lambda c, **k: calls.append(c)), \
                     contextlib.redirect_stdout(out), self.assertRaises(SystemExit) as e:
                    upload.main()
                self.assertEqual(e.exception.code, 1)
                self.assertEqual(out.getvalue(), "STOP: %s is damaged: build the app again "
                                 "(tools/lift.sh, then the build), then run this again\n"
                                 % (mods / "manifest.json"))
                self.assertEqual(calls, [])

    def test_transfer_marks_ready_only_after_payload(self):
        self.assertEqual(self.run_transfer(), ["copying", "payload", "ready"])

    def test_failed_transfer_leaves_play_blocked(self):
        self.assertEqual(self.run_transfer(fail=True), ["copying", "payload"])


if __name__ == "__main__":
    unittest.main()
