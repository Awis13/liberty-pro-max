"""Mac build publication and the generated hook checks."""

import importlib.util
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest
from unittest.mock import patch


def tool(name):
    path = Path(__file__).resolve().parents[1] / "tools" / (name + ".py")
    spec = importlib.util.spec_from_file_location(name, path)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


check_hooks = tool("check_lift_hooks").check_hooks
publish = tool("publish_mac").publish


class BuildGuards(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.root = Path(temp.name)

    def test_hook_needs_a_call_in_generated_code(self):
        (self.root / "manifest").mkdir()
        (self.root / "manifest/gtaiv.manifest").write_text(
            "# hook 12345678 ignored\nhook 00407F03 00407F04\n")
        (self.root / "generated").mkdir()
        source = self.root / "generated/gen_000.cpp"
        source.write_text("void hook_00407F03(::recomp::Ctx&);")
        with self.assertRaisesRegex(SystemExit, "00407F03"):
            check_hooks(self.root)
        source.write_text("LIFT_SPILL; hook_00407F03(c); LIFT_RELOAD;")
        check_hooks(self.root)
        (self.root / "generated/gen_005.cpp").write_text("hook_0078CE41(c);")
        with self.assertRaisesRegex(SystemExit, "0078CE41"):
            check_hooks(self.root)

    def test_cannot_publish_over_itself(self):
        app = self.root / "only.app"
        app.mkdir()
        with self.assertRaises(ValueError):
            publish(app, app)
        self.assertTrue(app.exists())

    @patch("subprocess.run")
    def test_signature_failure_preserves_previous_app(self, run):
        staged = self.root / "staged.app"
        staged.mkdir()
        previous = self.root / "last.app"
        previous.mkdir()
        (previous / "game").write_bytes(b"good")
        run.side_effect = subprocess.CalledProcessError(1, "codesign")
        with self.assertRaises(subprocess.CalledProcessError):
            publish(staged, previous)
        self.assertEqual((previous / "game").read_bytes(), b"good")
        self.assertTrue(staged.exists())

    @unittest.skipUnless(sys.platform == "darwin", "Mac app publication")
    @patch("subprocess.run")
    def test_first_publish_and_replace(self, run):
        staged = self.root / "staged.app"
        previous = self.root / "last.app"
        for payload in [b"first", b"second"]:
            staged.mkdir()
            (staged / "game").write_bytes(payload)
            publish(staged, previous)
            run.assert_called_with(["codesign", "--verify", "--deep", "--strict", staged],
                                   check=True)
            self.assertEqual((previous / "game").read_bytes(), payload)
            self.assertFalse(staged.exists())
