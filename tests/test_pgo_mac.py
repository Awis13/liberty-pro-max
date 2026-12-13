"""Safety checks for the optional Mac profile-guided build."""
import importlib.util
import os
from pathlib import Path
import subprocess
import tempfile
import unittest
from unittest.mock import patch

spec = importlib.util.spec_from_file_location(
    "pgo_mac", Path(__file__).resolve().parents[1] / "tools/pgo_mac.py"
)
pgo = importlib.util.module_from_spec(spec)
spec.loader.exec_module(pgo)


class TrainingTests(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.root = Path(temp.name)
        self.player = self.root / "player"
        self.work = self.root / "training"
        self.work.mkdir()
        self.save = Path("savegames/user_ee000000deadc0de/SGTA400")
        (self.player / self.save).parent.mkdir(parents=True)
        (self.player / self.save).write_bytes(b"original")
        build = patch.object(pgo, "BUILD", self.root)
        build.start()
        self.addCleanup(build.stop)

    @patch("subprocess.Popen")
    def test_run_uses_private_save_and_waits_for_game_exit(self, popen):
        def start(command, *, cwd, env, stdout, stderr):
            self.assertEqual(command[0], self.root / "training" / pgo.APP_NAME / "Contents/MacOS/gtaiv")
            self.assertIn("--no-launcher", command)
            self.assertEqual(env["GTAIV_SAVE_SYNC"], "0")
            self.assertNotIn("GTAIV_TEST_INPUT", env)
            self.assertNotIn("GTAIV_LOG", env)
            self.assertTrue(Path(env["CFFIXED_USER_HOME"]).is_relative_to(self.work))
            copy = Path(env["XDG_DATA_HOME"]) / pgo.PLAYER / self.save
            self.assertTrue(copy.is_relative_to(self.work))
            self.assertEqual(copy.read_bytes(), b"original")
            copy.write_bytes(b"autosave")
            stdout.write(b"bench: player placed\n")
            stdout.flush()
            child = popen.return_value
            child.poll.return_value = None
            child.wait.side_effect = [subprocess.TimeoutExpired(command, 35), 0]
            child.terminate.side_effect = lambda: Path(env["LLVM_PROFILE_FILE"]).write_bytes(b"profile")
            child.returncode = 0
            return child

        popen.side_effect = start
        with patch.dict(os.environ, GTAIV_SAVE_SYNC="1", GTAIV_LOG="ignored", GTAIV_TEST_INPUT="ignored"):
            profile = pgo.train(self.work, self.root, self.player, 13)
        self.assertEqual(profile.read_bytes(), b"profile")
        self.assertEqual((self.player / self.save).read_bytes(), b"original")
        popen.return_value.terminate.assert_called_once()
        popen.return_value.kill.assert_not_called()

    @patch("subprocess.Popen")
    def test_exited_before_scene_is_rejected(self, popen):
        popen.return_value.poll.return_value = 0
        with self.assertRaisesRegex(SystemExit, "Could not load"):
            pgo.train(self.work, self.root, self.player, 21)
        popen.return_value.terminate.assert_not_called()

    def test_only_nonempty_active_profile_saves_count(self):
        slot = self.player / self.save
        self.assertTrue(pgo.has_save(self.player))
        slot.write_bytes(b"")
        slot.with_suffix(".json").write_bytes(b"metadata")
        (slot.parent / "SGTA4AA").write_bytes(b"malformed")
        (slot.parent / "SGTA401").mkdir()
        other = slot.parent.parent / "user_other"
        other.mkdir()
        (other / slot.name).write_bytes(b"other profile")
        self.assertFalse(pgo.has_save(self.player))
        (slot.parent / "sgta414").write_bytes(b"save")
        self.assertTrue(pgo.has_save(self.player))

    @patch("subprocess.run")
    def test_training_and_final_app_use_separate_builds(self, run):
        for profile in ("generate", self.root / "game.profdata"):
            directory = self.work if profile == "generate" else self.root
            pgo.build(profile)
            configure, compile_app, verify = [c.args[0] for c in run.call_args_list]
            self.assertEqual(configure[configure.index("-B") + 1], directory)
            self.assertIn(f"-DRECOMP_PGO={profile}", configure)
            self.assertEqual(compile_app[2], directory)
            self.assertIn("--verify", verify)
            self.assertEqual(verify[-1], directory / pgo.APP_NAME)
            run.reset_mock()
