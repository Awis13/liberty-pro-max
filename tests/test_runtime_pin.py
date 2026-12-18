"""X86RECOMP: the x86recomp commit the port builds against, and the places
that read it (install.sh, the build steps in README.md and
docs/building.md) getting that commit out of it."""
from pathlib import Path
import re
import subprocess
import unittest

ROOT = Path(__file__).resolve().parents[1]
READERS = ('install.sh', 'README.md', 'docs/building.md')


def pin():
    return (ROOT / 'X86RECOMP').read_bytes().decode('ascii')


class PinTests(unittest.TestCase):
    def test_pin_is_the_branch_and_a_full_commit(self):
        # One line, LF only: the readers hand on whatever follows the space.
        self.assertRegex(pin(), r'\Aliberty [0-9a-f]{40}\n\Z')

    def test_every_reader_gets_the_commit(self):
        commit = pin().split(' ')[1].encode()
        for name in READERS:
            text = (ROOT / name).read_text()
            commands = re.findall(r'\$\((cut [^)]*X86RECOMP)\)', text)
            self.assertTrue(commands, '%s reads X86RECOMP nowhere' % name)
            for command in commands:
                out = subprocess.run(['sh', '-c', command], cwd=ROOT, check=True,
                                     capture_output=True).stdout
                self.assertEqual(out, commit, '%s: %s' % (name, command))


if __name__ == '__main__':
    unittest.main()
