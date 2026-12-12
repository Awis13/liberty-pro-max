"""tools/x86n.py: the lifter's output for small synthetic functions.

x86n.py runs at import and disassembles GTAIV_EXE with llvm-objdump, so
it cannot be imported here. Instead a fake objdump (OBJDUMP env) prints a
canned listing and the lifter runs as a subprocess on it: no game files
needed. The cases pin the flag modelling around lahf (TOOLS-07) and adc
after a narrow add (TOOLS-03).
"""
import os
import stat
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
X86N = ROOT / "tools" / "x86n.py"

FAKE_OBJDUMP = "#!/usr/bin/env python3\nimport os,sys\nsys.stdout.write(open(os.environ['X86N_FAKE_LISTING']).read())\n"


def lift(listing):
    with tempfile.TemporaryDirectory() as d:
        fake = Path(d) / "fake-objdump"
        fake.write_text(FAKE_OBJDUMP)
        fake.chmod(fake.stat().st_mode | stat.S_IXUSR)
        listfile = Path(d) / "listing.txt"
        listfile.write_text(listing)
        env = dict(os.environ, OBJDUMP=str(fake), X86N_FAKE_LISTING=str(listfile),
                   GTAIV_EXE="/nonexistent/GTAIV.exe")
        r = subprocess.run([sys.executable, str(X86N), "401000", "401020", "TestFn"],
                           capture_output=True, text=True, env=env, cwd=ROOT)
        if r.returncode != 0:
            raise AssertionError(f"x86n failed: {r.stderr.strip()}")
        return r.stdout


LAHF = """\
  401000: ucomiss xmm0, dword ptr [0x500000]
  401007: lahf
  401008: test ah, 0x44
  40100b: jp 0x40100e
  40100d: ret
  40100e: ret
"""

NARROW_ADD_ADC = """\
  401000: mov al, byte ptr [0x500000]
  401007: add al, cl
  401009: adc al, bl
  40100b: ret
"""

WIDE_ADD_ADC = """\
  401000: add eax, ecx
  401002: adc eax, ebx
  401004: ret
"""

CMP_ADC = """\
  401000: cmp eax, ecx
  401002: adc eax, ebx
  401004: ret
"""


class LahfTest(unittest.TestCase):
    def test_less_sets_sf(self):
        # fa < fb: SF=1, CF=1, the fixed bit 1 -> 0x83 (was 0x03: SF=0).
        out = lift(LAHF)
        self.assertIn("fa < fb ? 0x83u : 0x02u", out)


class AdcCarryTest(unittest.TestCase):
    def test_narrow_add_carry_uses_operand_width(self):
        # The carry out of an 8-bit add is bit 8 of cu+cv, not the stale
        # 32-bit cl/cr from an earlier compare.
        out = lift(NARROW_ADD_ADC)
        self.assertIn("cu = ", out)
        self.assertIn("((cu + cv) >> 8)", out)
        self.assertNotIn("(cl + cr < cl)", out)

    def test_wide_add_carry_unchanged(self):
        out = lift(WIDE_ADD_ADC)
        self.assertIn("(cl + cr < cl)", out)

    def test_cmp_carry_unchanged(self):
        out = lift(CMP_ADC)
        self.assertIn("(cu < cv)", out)


if __name__ == "__main__":
    unittest.main()
