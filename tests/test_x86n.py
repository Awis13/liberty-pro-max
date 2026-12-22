"""tools/x86n.py and a tool that fails: a broken objdump or a broken run for a
callee stops the translation, instead of giving code made from what was left.
A callee the translator does not model is no failure."""
import os
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest

X86N = Path(__file__).resolve().parents[1] / 'tools/x86n.py'
CALLEE, CALLEE_END = 0x00401020, 0x00401052  # a function of symbols/gtaiv/functions.tsv

# An objdump that prints a small caller and its callee. Asked for the callee's
# own extent (the run that looks for its x87 result) it does what CASE says.
OBJDUMP = f'''#!{sys.executable}
import os, sys
arg = dict(a.split('=') for a in sys.argv if a.startswith('--') and '=' in a)
start, stop = int(arg['--start-address']), int(arg['--stop-address'])
case = os.environ['CASE']
if start != {CALLEE}:
    print('  300000: call 0x{CALLEE:x}')
    print('  300005: ret')
elif stop == {CALLEE_END} and case == 'unmodelled':
    print('  {CALLEE:x}: fsin')
    print('  {CALLEE + 2:x}: ret')
else:
    print('  {CALLEE:x}: ret')
    if stop == {CALLEE_END} and case == 'callee':
        sys.exit('objdump: cannot read the callee')
if start != {CALLEE} and case == 'caller':
    sys.exit('objdump: cannot read the file')
'''


class ToolFailureTests(unittest.TestCase):
    def translate(self, case):
        with tempfile.TemporaryDirectory() as folder:
            objdump = Path(folder) / 'objdump'
            objdump.write_text(OBJDUMP)
            objdump.chmod(0o755)
            env = dict(os.environ, OBJDUMP=str(objdump), GTAIV_EXE='unused', CASE=case)
            return subprocess.run([sys.executable, '-B', str(X86N), '00300000', '00300006', 'Native_test'],
                                  env=env, capture_output=True, text=True)

    def test_a_working_objdump_translates(self):
        result = self.translate('none')
        self.assertEqual(result.returncode, 0, result.stderr)
        self.assertIn('Native_test', result.stdout)

    def test_objdump_failing_stops_the_translation(self):
        result = self.translate('caller')
        self.assertNotEqual(result.returncode, 0)
        self.assertIn('cannot read the file', result.stderr)
        self.assertEqual(result.stdout, '')

    def test_objdump_failing_for_a_callee_stops_the_translation(self):
        result = self.translate('callee')
        self.assertNotEqual(result.returncode, 0)
        self.assertIn('cannot read the callee', result.stderr)
        self.assertEqual(result.stdout, '')

    def test_a_callee_that_is_not_modelled_does_not(self):
        result = self.translate('unmodelled')
        self.assertEqual(result.returncode, 0, result.stderr)


if __name__ == '__main__':
    unittest.main()
