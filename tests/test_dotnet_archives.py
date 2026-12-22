"""dotnet/ScriptHost/Archives.cs: what is put into the mods folder, unpacked.

Needs the built .NET part (GTAIV_DOTNET_SDK): GTAIV_DOTNET_HOST or
out/build/release/dotnet-mods. Skipped without it."""
import os
from pathlib import Path
import subprocess
import tempfile
import unittest
import zipfile

HOST = Path(os.environ.get("GTAIV_DOTNET_HOST") or
            Path(__file__).resolve().parents[1] / "out/build/release/dotnet-mods")


@unittest.skipUnless((HOST / "lpm-mods").exists(), "the .NET part is not built")
class ArchivesTest(unittest.TestCase):
    def setUp(self):
        t = tempfile.TemporaryDirectory()
        self.addCleanup(t.cleanup)
        self.mods = Path(t.name).resolve()

    def zip(self, name, files):
        with zipfile.ZipFile(self.mods / name, "w") as z:
            for path, text in files.items():
                z.writestr(path, text)

    def unpack(self):
        p = subprocess.run([str(HOST / "lpm-mods"), str(self.mods), "--unpack"],
                           capture_output=True, text=True, timeout=60)
        self.assertEqual(p.returncode, 0, p.stderr)
        return p.stdout

    def read(self, path):
        return (self.mods / path).read_text()

    def test_unpacked_to_a_folder_with_the_mods_name(self):
        self.zip("My Mod-12-1-0-1672282710.zip", {"scripts/My.cs": "1", "scripts/My.ini": "a"})
        self.unpack()
        self.assertEqual(self.read("My Mod/scripts/My.cs"), "1")
        self.assertTrue((self.mods / "Installed archives/My Mod-12-1-0-1672282710.zip").exists())

    def test_update_keeps_settings(self):
        self.zip("M.zip", {"scripts/M.net.dll": "old", "scripts/M.ini": "default"})
        self.unpack()
        (self.mods / "M/scripts/M.ini").write_text("mine")
        self.zip("M v2.zip", {"M.net.dll": "new", "M.ini": "default"})
        self.unpack()
        self.assertEqual(self.read("M/scripts/M.net.dll"), "new")
        self.assertEqual(self.read("M/scripts/M.ini"), "mine")
        self.assertFalse((self.mods / "M v2").exists())

    def test_an_old_version_among_the_installed_archives_is_not_updated(self):
        old = self.mods / "Installed archives/M"
        old.mkdir(parents=True)
        (old / "M.net.dll").write_text("old")
        self.zip("M.zip", {"M.net.dll": "new"})
        self.unpack()
        self.assertEqual(self.read("M/M.net.dll"), "new")
        self.assertEqual((old / "M.net.dll").read_text(), "old")

    def test_nothing_outside_the_folder(self):
        self.zip("bad.zip", {"scripts/M.cs": "1", "../../escaped.cs": "1"})
        self.assertIn("outside", self.unpack())
        self.assertFalse((self.mods.parent / "escaped.cs").exists())
        self.assertTrue((self.mods / "bad.zip").exists())

    def test_windows_code_is_named_as_such(self):
        self.zip("asi.zip", {"Trainer.asi": "1"})
        self.assertIn("Windows code", self.unpack())
        self.assertFalse((self.mods / "asi").exists())


if __name__ == "__main__":
    unittest.main()
