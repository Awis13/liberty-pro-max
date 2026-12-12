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

FAKE_OBJDUMP = (
    "#!/usr/bin/env python3\n"
    "import os,sys\n"
    "assert any(a.startswith('--start-address=') for a in sys.argv), sys.argv\n"
    "sys.stdout.write(open(os.environ['X86N_FAKE_LISTING']).read())\n"
)


def run_lift(listing):
    with tempfile.TemporaryDirectory() as d:
        fake = Path(d) / "fake-objdump"
        fake.write_text(FAKE_OBJDUMP)
        fake.chmod(fake.stat().st_mode | stat.S_IXUSR)
        listfile = Path(d) / "listing.txt"
        listfile.write_text(listing)
        env = dict(os.environ, OBJDUMP=str(fake), X86N_FAKE_LISTING=str(listfile),
                   GTAIV_EXE="/nonexistent/GTAIV.exe")
        return subprocess.run([sys.executable, str(X86N), "401000", "401020", "TestFn"],
                              capture_output=True, text=True, env=env, cwd=ROOT)


def lift(listing):
    r = run_lift(listing)
    if r.returncode != 0:
        raise AssertionError(f"x86n failed: {r.stderr.strip()}")
    return r.stdout


LAHF = """\
TestFn:
  401000: ucomiss xmm0, dword ptr [0x500000] <TestFn>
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

WORD_ADD_ADC = """\
  401000: mov ax, word ptr [0x500000]
  401007: add ax, cx
  401009: adc ax, bx
  40100b: ret
"""

NARROW_CMP_ADC = """\
  401000: cmp al, cl
  401002: adc al, bl
  401004: ret
"""

NEG_ADC = """\
  401000: neg eax
  401002: adc eax, ebx
  401004: ret
"""

NARROW_ADD_SBB = """\
  401000: mov al, byte ptr [0x500000]
  401007: add al, cl
  401009: sbb al, bl
  40100b: ret
"""

MERGE_SAME_WIDTH = """\
  401000: test al, al
  401002: je 0x40100a
  401004: add al, cl
  401006: jmp 0x40100c
  40100a: add al, dl
  40100c: adc al, bl
  40100e: ret
"""

MERGE_MIXED_WIDTH = """\
  401000: test al, al
  401002: je 0x40100a
  401004: add al, cl
  401006: jmp 0x40100e
  40100a: add eax, edx
  40100e: adc al, bl
  401010: ret
"""


class LahfTest(unittest.TestCase):
    def test_less_byte(self):
        # ucomiss clears SF/OF/AF (Intel SDM): fa < fb is ZF=PF=0, CF=1,
        # the fixed bit 1 -> 0x03. (The review's TOOLS-07 claimed 0x83;
        # that is wrong and was reverted.)
        out = lift(LAHF)
        self.assertIn("fa < fb ? 0x03u : 0x02u", out)
        # The lahf; test ah,0x44; jp idiom is emitted from fa/fb directly.
        self.assertIn("!(fa == fb)", out)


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

    def test_word_add_carry(self):
        out = lift(WORD_ADD_ADC)
        self.assertIn("((cu + cv) >> 16)", out)

    def test_narrow_cmp_carry(self):
        out = lift(NARROW_CMP_ADC)
        self.assertIn("(cu < cv)", out)

    def test_neg_carry(self):
        out = lift(NEG_ADC)
        self.assertIn("(res != 0)", out)

    def test_sbb_after_narrow_add(self):
        out = lift(NARROW_ADD_SBB)
        self.assertIn("((cu + cv) >> 8)", out)

    def test_merged_paths_same_width(self):
        out = lift(MERGE_SAME_WIDTH)
        self.assertIn("((cu + cv) >> 8)", out)

    def test_merged_paths_mixed_width_refuses(self):
        # The two paths' flag kinds differ, so the carry is unknown at the
        # merge: refusing to lift beats emitting a stale carry (a counted
        # behavior change: such a function stops lifting until the carry
        # gets its own variable; see the item-4 review).
        r = run_lift(MERGE_MIXED_WIDTH)
        self.assertNotEqual(r.returncode, 0)
        self.assertIn("adc after unknown carry", r.stderr)


if __name__ == "__main__":
    unittest.main()
