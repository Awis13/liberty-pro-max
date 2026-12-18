"""tools/code_mods.py: the player's .asi files and the DLLs they need,
prepared for the lifter, on PE32 DLLs built by the test (tests/pe_fixture.py).

Tests on the player's own files run in the repository's test command too
(`python3 -m unittest discover -s tests`, or ctest) when these are set:
  CODE_MODS_SCRIPTHOOK_DIR  a folder with Aru's ScriptHook.dll and
                            ScriptHookHook.dll for 1.0.8.0: the pair prepared
                            (RealScriptHookTests);
  CODE_MODS_OUT             a new or empty folder to prepare that pair into
                            and keep (otherwise a temporary one);
  GTAIV_GAME_DIR            the game folder, with GTAIV.exe 1.0.8.0:
                            tools/lift.sh run with it and a lifter that
                            writes down its arguments (LiftScriptTests).
"""
import contextlib
import hashlib
import importlib.util
import io
import json
import os
from pathlib import Path
import re
import shutil
import struct
import subprocess
import tempfile
import unittest
import unittest.mock

ROOT = Path(__file__).resolve().parents[1]
spec = importlib.util.spec_from_file_location('code_mods', ROOT / 'tools/code_mods.py')
code_mods = importlib.util.module_from_spec(spec)
spec.loader.exec_module(code_mods)

# The DLLs made to order (tests/pe_fixture.py).
spec = importlib.util.spec_from_file_location('pe_fixture', ROOT / 'tests/pe_fixture.py')
pe_fixture = importlib.util.module_from_spec(spec)
spec.loader.exec_module(pe_fixture)
PROVIDED, BASE, TEXT, RDATA, DATA = (pe_fixture.PROVIDED, pe_fixture.BASE, pe_fixture.TEXT,
                                     pe_fixture.RDATA, pe_fixture.DATA)
align, build, plain_asi = pe_fixture.align, pe_fixture.build, pe_fixture.plain_asi


def dword(blob, off):
    return struct.unpack_from('<I', blob, off)[0]


def folders(out):
    """The folders in an output folder, which has its manifest: those of
    the modules prepared, and no other."""
    assert (out / 'manifest.json').is_file(), out
    return sorted(p.name for p in out.iterdir() if p.is_dir())


def rva_off(blob, rva):
    pe = code_mods.Pe(blob)
    return pe.off(rva, 4)


class Game:
    """A game folder and the output folder, in a temporary folder."""

    def __init__(self, case):
        self.tmp = tempfile.TemporaryDirectory()
        case.addCleanup(self.tmp.cleanup)
        self.dir = Path(self.tmp.name) / 'game'
        self.dir.mkdir()
        self.out = Path(self.tmp.name) / 'out'

    def add(self, rel, blob):
        p = self.dir / rel
        p.parent.mkdir(parents=True, exist_ok=True)
        p.write_bytes(blob)
        return p

    def prepare(self, patches=None, out=None):
        self.last = out or self.out
        m = code_mods.prepare(self.dir, self.last, PROVIDED, patches)
        self.by_name = {e['name']: e for e in m['modules']}
        self.left_out = {e['name']: e['why'] for e in m['left_out']}
        self.codes = {e['name']: e['code'] for e in m['left_out']}
        self.manifest_left_out = {e['name']: e for e in m['left_out']}
        return m

    def file(self, name):
        return (self.last / self.by_name[name]['file']).read_bytes()

    def tsv(self, name, which):
        return (self.last / self.by_name[name]['symbols'] / which).read_text()


class AcceptTests(unittest.TestCase):
    def test_plain_asi_is_prepared_at_its_base_with_seeds(self):
        g = Game(self)
        src = g.add('scripts/Trainer.asi', plain_asi(exports=[('Init', TEXT)]))
        m = g.prepare()
        self.assertEqual(m['left_out'], [])
        e = g.by_name['scripts\\Trainer.asi']
        self.assertEqual((e['base'], e['auto_load'], e['symbols']), (BASE, True, 'trainer'))
        self.assertEqual(e['file'], 'trainer/trainer.asi')
        data = g.file('scripts\\Trainer.asi')
        self.assertEqual(e['sha256'], hashlib.sha256(data).hexdigest())
        self.assertEqual(e['source_sha256'], hashlib.sha256(src.read_bytes()).hexdigest())
        self.assertEqual(g.tsv('scripts\\Trainer.asi', 'functions.tsv').splitlines()[1:],
                         ['10001000\t10001000\t10001000\t1\t0\t0\tunknown\tFUN_10001000'])
        self.assertEqual(g.tsv('scripts\\Trainer.asi', 'exports.tsv').splitlines()[1:],
                         ['10001000\tfunc\tInit\tInit'])

    def test_asi_folders_in_any_case_and_nothing_else(self):
        g = Game(self)
        g.add('a.ASI', plain_asi())
        g.add('Plugins/b.asi', plain_asi())
        g.add('scripts/c.asi', plain_asi())
        g.add('update/d.asi', plain_asi())
        g.add('scripts/deeper/e.asi', plain_asi())
        g.add('f.dll', plain_asi())
        g.prepare()
        self.assertEqual(sorted(g.by_name), ['Plugins\\b.asi', 'a.ASI', 'scripts\\c.asi'])
        self.assertEqual(g.left_out, {})

    def test_dll_beside_it_is_a_dependency_not_loaded_by_itself(self):
        g = Game(self)
        g.add('scripts/x.asi', plain_asi(imports=[('Helper.dll', ['Go']),
                                                  ('KERNEL32.dll', ['Sleep'])]))
        g.add('scripts/helper.dll', plain_asi(exports=[('Go', TEXT)]))
        g.add('scripts/unused.dll', plain_asi())
        g.prepare()
        self.assertEqual(g.left_out, {})
        self.assertEqual(set(g.by_name), {'scripts\\x.asi', 'scripts\\helper.dll'})
        self.assertFalse(g.by_name['scripts\\helper.dll']['auto_load'])
        self.assertTrue(g.by_name['scripts\\x.asi']['auto_load'])

    def test_game_folder_dll_wins_over_one_beside(self):
        g = Game(self)
        g.add('scripts/x.asi', plain_asi(imports=[('helper.dll', ['Go'])]))
        g.add('helper.dll', plain_asi(exports=[('Go', TEXT)]))
        g.add('scripts/helper.dll', plain_asi(exports=[('Go', TEXT)]))
        g.prepare()
        self.assertEqual(set(g.by_name), {'scripts\\x.asi', 'helper.dll'})

    def test_provided_dll_in_the_game_folder_is_not_lifted(self):
        g = Game(self)
        g.add('x.asi', plain_asi(imports=[('d3d9.dll', ['Direct3DCreate9'])]))
        g.add('d3d9.dll', plain_asi())
        g.prepare()
        self.assertEqual(set(g.by_name), {'x.asi'})

    def test_same_stem_gets_folders_of_their_own(self):
        g = Game(self)
        g.add('a.asi', plain_asi(imports=[('A.dll', ['Go'])]))
        g.add('A.dll', plain_asi(exports=[('Go', TEXT)]))
        g.prepare()
        self.assertEqual((g.by_name['A.dll']['symbols'], g.by_name['a.asi']['symbols']),
                         ('a_2', 'a'))
        self.assertEqual(g.by_name['A.dll']['file'], 'a_2/a_2.dll')

    def test_export_names_fit_in_a_line_comment(self):
        g = Game(self)
        g.add('x.asi', plain_asi(exports=[('Get\\Path\x01', TEXT)]))
        g.prepare()
        self.assertEqual(g.tsv('x.asi', 'exports.tsv').splitlines()[1:],
                         ['10001000\tfunc\tGet_Path_\tGet_Path_'])

    def test_tls_without_callbacks_is_fine(self):
        g = Game(self)
        g.add('x.asi', plain_asi(tls=True))
        g.prepare()
        self.assertEqual((set(g.by_name), g.left_out), ({'x.asi'}, {}))


class RebaseTests(unittest.TestCase):
    def two(self, second, name='b.asi'):
        g = Game(self)
        g.add('a.asi', plain_asi())
        g.add(name, second)
        g.prepare()
        return g

    def test_collision_moves_the_later_one_and_applies_its_relocations(self):
        # A relocated dword in .text and one in .data, an unrelocated one that
        # looks like an address, and the entry.
        text = b'\xb8' + struct.pack('<I', BASE + DATA) + b'\xc3' + struct.pack('<I', BASE + TEXT)
        data = struct.pack('<II', BASE + TEXT, 0x12345678)
        src = plain_asi(text=text, data=data, relocs=[TEXT + 1, DATA])
        g = self.two(src)
        self.assertEqual(g.by_name['a.asi']['base'], BASE)
        moved = g.by_name['b.asi']['base']
        self.assertEqual(moved, BASE + 0x10000)
        out = g.file('b.asi')
        pe = code_mods.Pe(out)
        self.assertEqual(pe.image_base, moved)
        self.assertEqual(pe.r32(TEXT + 1), moved + DATA)
        self.assertEqual(pe.r32(DATA), moved + TEXT)
        self.assertEqual(pe.r32(TEXT + 6), BASE + TEXT)      # not relocated: as it was
        self.assertEqual(pe.r32(DATA + 4), 0x12345678)
        self.assertNotIn(struct.pack('<I', BASE + DATA), out[0x400:])  # old address gone
        self.assertEqual(g.tsv('b.asi', 'functions.tsv').splitlines()[1].split('\t')[0],
                         '%08X' % (moved + TEXT))

    def test_no_relocations_and_collision_is_left_out(self):
        g = Game(self)
        g.add('a.asi', plain_asi(reloc_section=False))
        g.add('b.asi', plain_asi(reloc_section=False))
        g.add('c.asi', plain_asi(base=0x00400000, reloc_section=False))   # the EXE's base
        g.add('d.asi', plain_asi(base=0x7F000000, reloc_section=False))   # the thunks'
        g.add('e.asi', plain_asi(base=0x30008000, reloc_section=False))   # not 64 KiB
        g.add('f.asi', plain_asi(base=0x00008000, reloc_section=False))   # below the floor
        g.prepare()
        self.assertEqual(set(g.by_name), {'a.asi'})
        self.assertEqual(g.codes, {'b.asi': 'cannot_move', 'c.asi': 'cannot_move',
                                   'd.asi': 'cannot_move', 'e.asi': 'bad_base',
                                   'f.asi': 'bad_base'})

    def test_one_that_cannot_move_keeps_its_base_and_the_other_moves(self):
        g = Game(self)
        g.add('a.asi', plain_asi())
        g.add('b.asi', plain_asi(reloc_section=False))
        g.prepare()
        self.assertEqual(g.by_name['b.asi']['base'], BASE)
        self.assertEqual(g.by_name['a.asi']['base'], BASE + 0x10000)

    def test_no_relocations_at_a_free_base_stays(self):
        g = self.two(plain_asi(base=0x20000000, reloc_section=False))
        self.assertEqual(g.by_name['b.asi']['base'], 0x20000000)

    @unittest.skipUnless((ROOT / 'vendor/x86recomp/src/runtime').is_dir(), 'no x86recomp')
    def test_bases_miss_the_game_and_each_other(self):
        reserved, floor, ceiling = guest_layout()
        g = Game(self)
        g.add('a.asi', plain_asi(base=0x00400000))           # the EXE's
        g.add('b.asi', plain_asi(base=0x70000000))           # the HLE DLLs' handles
        g.add('c.asi', plain_asi(base=0x7F000000))           # the thunks
        g.add('d.asi', plain_asi(base=0x10000000))
        g.add('e.asi', plain_asi(base=0x10000000))
        g.prepare()
        ranges = []
        for e in g.by_name.values():
            size = code_mods.Pe(g.file(e['name'])).image_size
            ranges.append((e['base'], e['base'] + size))
            self.assertEqual(e['base'] % 0x10000, 0)
            self.assertTrue(floor <= e['base'] and e['base'] + size <= ceiling)
            for lo, hi in reserved:
                self.assertFalse(e['base'] < hi and lo < e['base'] + size, (e, lo))
        ranges.sort()
        for (_, hi), (lo, _) in zip(ranges, ranges[1:]):
            self.assertLessEqual(hi, lo)
        self.assertEqual(len(ranges), 5)

    def test_relocation_outside_the_files_data_is_left_out(self):
        # .data holds 16 bytes; RVA 0x8020 is in its zero fill.
        g = self.two(plain_asi(relocs=[DATA + 0x20]))
        self.assertEqual(g.codes['b.asi'], 'damaged')

    def test_other_relocation_kinds_are_left_out(self):
        g = self.two(plain_asi(relocs=[TEXT], reloc_kind=1))
        self.assertEqual(g.codes['b.asi'], 'unsupported')

    def test_relocation_in_the_relocation_table_leaves_only_that_one_out(self):
        # A HIGHLOW on the size of its own block (.reloc at RVA 0x9000): to
        # move, the DLL would change its relocation table as it applies it.
        # It is left out, the others are prepared, and the output folder
        # holds the manifest and the folders it names, nothing else.
        g = Game(self)
        g.add('a.asi', plain_asi())
        g.add('b.asi', plain_asi(relocs=[0x9004]))
        g.add('c.asi', plain_asi())
        m = g.prepare()
        self.assertEqual(g.codes, {'b.asi': 'damaged'})
        self.assertIn('inside the relocation table', g.manifest_left_out['b.asi']['detail'])
        self.assertEqual(set(g.by_name), {'a.asi', 'c.asi'})
        self.assertEqual(folders(g.out), sorted(e['symbols'] for e in m['modules']))

    def test_a_file_that_cannot_be_made_leaves_out_it_and_those_needing_it(self):
        # Whatever cannot be made of a module (here its lifter inputs) leaves
        # it out before anything is written: the mod needing it too, and the
        # rest goes on.
        g = Game(self)
        g.add('a.asi', plain_asi(imports=[('dep.dll', ['Go'])]))
        g.add('dep.dll', plain_asi(exports=[('Go', TEXT)]))
        g.add('z.asi', plain_asi())
        real = code_mods.lifter_inputs

        def inputs(pe):
            if pe.exports():
                raise code_mods.Refused('damaged', 'the test')
            return real(pe)

        with unittest.mock.patch.object(code_mods, 'lifter_inputs', inputs):
            m = g.prepare()
        self.assertEqual(g.codes, {'dep.dll': 'damaged', 'a.asi': 'needs_left_out'})
        self.assertEqual(set(g.by_name), {'z.asi'})
        self.assertEqual(folders(g.out), ['z'])


class RefuseTests(unittest.TestCase):
    def refused(self, blob, name='x.asi'):
        """The code the DLL is left out with; its why is what WHY says."""
        g = Game(self)
        g.add(name, blob)
        g.prepare()
        self.assertEqual(g.by_name, {})
        return g.codes[name]

    def test_dotnet(self):
        self.assertEqual(self.refused(plain_asi(clr=True)), 'dotnet')

    def test_pe32_plus(self):
        blob = bytearray(plain_asi())
        struct.pack_into('<H', blob, 0x44, 0x8664)       # machine
        struct.pack_into('<H', blob, 0x58, 0x20B)        # optional header magic
        self.assertEqual(self.refused(bytes(blob)), '64bit')

    def test_other_processor(self):
        blob = bytearray(plain_asi())
        struct.pack_into('<H', blob, 0x44, 0x01C0)       # machine: ARM
        self.assertEqual(self.refused(bytes(blob)), 'not_x86')

    def test_tls_callbacks(self):
        self.assertEqual(self.refused(plain_asi(tls_callback=TEXT)), 'tls_callbacks')

    def test_packed_by_section_name(self):
        blob = plain_asi(text_name='UPX1', entry=TEXT)
        self.assertEqual(self.refused(blob), 'packed')

    def test_writable_and_executable(self):
        self.assertEqual(self.refused(plain_asi(text_chars=0xE0000020)), 'packed')

    def test_code_outside_text(self):
        code = self.refused(plain_asi(extra=[('.text2', 0x60000020, b'\xc3')]))
        self.assertEqual(code, 'unsupported')

    def test_entry_outside_text(self):
        self.assertEqual(self.refused(plain_asi(entry=RDATA)), 'unsupported')

    def test_not_a_dll(self):
        self.assertEqual(self.refused(plain_asi(dll=False)), 'not_dll')

    def test_engine_wide_mods_by_name(self):
        for name in ('GTAIV.EFLC.FusionFix.asi', 'ZolikaPatch.asi', 'XLivelessAddon.asi'):
            self.assertEqual(self.refused(plain_asi(), name), 'engine_mod')

    def test_missing_import(self):
        g = Game(self)
        g.add('x.asi', plain_asi(imports=[('ScriptHook.dll', ['x'])]))
        g.prepare()
        self.assertEqual(g.codes, {'x.asi': 'missing_dll'})
        self.assertIn('ScriptHook.dll', g.left_out['x.asi'])

    def test_needing_one_left_out_leaves_it_out_too(self):
        g = Game(self)
        g.add('x.asi', plain_asi(imports=[('helper.dll', ['Go'])]))
        g.add('helper.dll', plain_asi(clr=True))
        g.prepare()
        self.assertEqual(g.by_name, {})
        self.assertEqual(g.codes, {'helper.dll': 'dotnet', 'x.asi': 'needs_left_out'})
        self.assertIn('helper.dll', g.left_out['x.asi'])

    def test_same_file_name_twice(self):
        g = Game(self)
        g.add('plugins/x.asi', plain_asi())
        g.add('scripts/x.asi', plain_asi())
        g.prepare()
        self.assertEqual(set(g.by_name), {'plugins\\x.asi'})
        self.assertEqual(g.codes, {'scripts\\x.asi': 'duplicate'})
        self.assertIn('plugins/x.asi', g.left_out['scripts\\x.asi'])

    def test_section_cut_short_is_left_out(self):
        # Nothing reads the last section, which the loader would copy.
        blob = plain_asi(reloc_section=False, extra=[('.extra', 0x40000040, b'\1' * 0x200)])
        self.assertEqual(self.refused(blob[:-0x100]), 'damaged')

    def test_garbage_and_truncated_files_do_not_stop_the_others(self):
        good = plain_asi(exports=[('Init', TEXT)], imports=[('KERNEL32.dll', ['Sleep'])])
        g = Game(self)
        g.add('good.asi', good)
        g.add('empty.asi', b'')
        g.add('garbage.asi', bytes(range(256)) * 8)
        g.add('mz.asi', b'MZ' + b'\xff' * 0x100)
        cuts = [0x40, 0x100, 0x3FF, len(good) // 2, len(good) - 0x200]
        for n in cuts:
            g.add('cut%d.asi' % n, good[:n])
        g.prepare()
        self.assertEqual(set(g.by_name), {'good.asi'})
        self.assertEqual(len(g.left_out), 3 + len(cuts))
        self.assertEqual(set(g.codes.values()), {'damaged'})

    def test_out_folder_must_be_empty(self):
        g = Game(self)
        g.add('x.asi', plain_asi())
        g.out.mkdir()
        (g.out / 'old').write_bytes(b'')
        with self.assertRaises(code_mods.OutNotEmpty):
            g.prepare()
        self.assertEqual([p.name for p in g.out.iterdir()], ['old'])

    def test_every_reason_reads_as_a_sentence_for_the_player(self):
        # No PE terms in what the player reads: those go to the detail.
        jargon = re.compile(r'PE32|RVA|\.text|0x|section|relocation|machine|CLR|TLS', re.I)
        for code, why in code_mods.WHY.items():
            if why is not None:
                self.assertNotRegex(why, jargon, code)
        self.assertNotRegex(code_mods.ENGINE_MOD_WHY, jargon)


EAX, ECX, EDX, EBX, ESP, EBP, ESI, EDI = range(8)


def table_jump(index, via=None):
    """The code of a switch through a table indexed by `index` (its disp32
    zero) and the jmp's offset in it: `jmp [index*4 + table]`, or with
    `via` a register, `mov via, [index*4 + table]; jmp via`."""
    sib = bytes([0x85 | index << 3])
    if via is None:
        return b'\xff\x24' + sib + b'\0\0\0\0', 0
    return b'\x8b' + bytes([0x04 | via << 3]) + sib + b'\0\0\0\0\xff' + bytes([0xE0 | via]), 7


def switch_text(base, cases, after, index=EAX, via=None):
    """cmp eax, n; ja; the switch (table_jump); ret; the case labels (ret
    each); then the table of `cases` entries and the dwords `after`
    (relocated or not: (value, relocated))."""
    jump, at = table_jump(index, via)
    code = bytearray(b'\x83\xf8' + bytes([cases - 1]) + b'\x77' + bytes([len(jump)]))
    disp = len(code) + 3
    jmp = len(code) + at
    code += jump + b'\xc3'
    labels = []
    for _ in range(cases):
        labels.append(TEXT + len(code))
        code += b'\xc3'
    code += b'\xcc' * (align(len(code), 4) - len(code))
    table = TEXT + len(code)
    struct.pack_into('<I', code, disp, base + table)
    relocs = [TEXT + disp]
    for l in labels:
        relocs.append(TEXT + len(code))
        code += struct.pack('<I', base + l)
    for value, relocated in after:
        if relocated:
            relocs.append(TEXT + len(code))
        code += struct.pack('<I', value)
    return bytes(code), relocs, TEXT + jmp, labels


class JumpTableTests(unittest.TestCase):
    def tables(self, after, cases=3, index=EAX, via=None, fixed=False):
        text, relocs, jmp, labels = switch_text(BASE, cases, after, index, via)
        g = Game(self)
        g.add('x.asi', plain_asi(text=text, relocs=relocs, data=b'\0' * 16,
                                 reloc_section=not fixed))
        g.prepare()
        rows = g.tsv('x.asi', 'jumptables.tsv').splitlines()
        self.assertEqual(rows[0], 'jmp\ttargets')
        return dict(r.split('\t') for r in rows[1:]), jmp, labels

    def expect(self, jmp, labels):
        return {'%08X' % (BASE + jmp): ','.join('%08X' % (BASE + l) for l in labels)}

    def test_stops_at_a_relocated_pointer_out_of_text(self):
        got, jmp, labels = self.tables([(BASE + DATA, True), (BASE + TEXT, True)])
        self.assertEqual(got, self.expect(jmp, labels))

    def test_stops_at_an_unrelocated_dword(self):
        got, jmp, labels = self.tables([(BASE + TEXT, False), (BASE + TEXT, True)])
        self.assertEqual(got, self.expect(jmp, labels))

    def test_tables_indexed_by_any_register(self):
        for index in (EAX, ECX, EDX, EBX, EBP, ESI, EDI):
            with self.subTest(index=index):
                got, jmp, labels = self.tables([], index=index)
                self.assertEqual(got, self.expect(jmp, labels))

    def test_table_read_into_a_register_then_jumped_to(self):
        # mov r32, [i*4 + table]; jmp r32: memcpy's tail tables in the
        # Visual C++ runtime (ScriptHookHook.dll at RVA 0x3515 and 0x16405),
        # listed at the jmp.
        for index, via in ((ECX, EAX), (EDI, EDX), (EAX, ESI)):
            with self.subTest(index=index, via=via):
                got, jmp, labels = self.tables([], index=index, via=via)
                self.assertEqual(got, self.expect(jmp, labels))

    def test_register_read_but_another_jumped_to_is_no_table(self):
        text, relocs, jmp, labels = switch_text(BASE, 3, [], ECX, EAX)
        text = bytearray(text)
        text[jmp - TEXT + 1] = 0xE0 | EDX       # jmp edx after mov eax, [...]
        g = Game(self)
        g.add('x.asi', plain_asi(text=bytes(text), relocs=relocs))
        g.prepare()
        self.assertEqual(g.tsv('x.asi', 'jumptables.tsv'), 'jmp\ttargets\n')

    def test_dll_without_relocations_finds_its_tables_by_address(self):
        # Fixed at its base: no relocation says which dwords are addresses,
        # so the entries are the dwords in .text or .rdata pointing into
        # .text.
        for via in (None, EAX):
            with self.subTest(via=via):
                got, jmp, labels = self.tables([(BASE + DATA, False), (BASE + TEXT, False)],
                                               via=via, fixed=True)
                self.assertEqual(got, self.expect(jmp, labels))

    def test_dll_without_relocations_table_outside_text_and_rdata_is_no_table(self):
        # The table's address in .data: not a place a switch table is.
        code = bytearray(b'\xff\x24\x85' + struct.pack('<I', BASE + DATA) + b'\xc3\xc3')
        data = struct.pack('<II', BASE + TEXT + 7, BASE + TEXT + 8)
        g = Game(self)
        g.add('x.asi', plain_asi(text=bytes(code), data=data, reloc_section=False))
        g.prepare()
        self.assertEqual(g.tsv('x.asi', 'jumptables.tsv'), 'jmp\ttargets\n')

    def custom(self, disp_at, entries, labels_count=4):
        """.text: `jmp [eax*4 + table + disp_at]`, ret labels, then dwords
        `entries`: a label index (a relocated pointer to it) or None (a
        dword 0, not relocated). Returns the table rows, the jmp and the
        label VAs."""
        code = bytearray(table_jump(EAX)[0])
        labels = []
        for _ in range(labels_count):
            labels.append(BASE + TEXT + len(code))
            code += b'\xc3'
        code += b'\xcc' * (align(len(code), 4) - len(code)) + b'\0' * 4
        table = TEXT + len(code)
        relocs = [TEXT + 3]
        for e in entries:
            if e is not None:
                relocs.append(TEXT + len(code))
            code += struct.pack('<I', labels[e] if e is not None else 0)
        struct.pack_into('<I', code, 3, BASE + table + disp_at)
        g = Game(self)
        g.add('x.asi', plain_asi(text=bytes(code), relocs=relocs))
        g.prepare()
        rows = dict(r.split('\t') for r in g.tsv('x.asi', 'jumptables.tsv').splitlines()[1:])
        return rows, '%08X' % (BASE + TEXT), labels

    def row(self, labels, order):
        return ','.join('%08X' % labels[i] for i in order)

    def test_reaches_back_for_tables_indexed_from_their_end(self):
        # memmove's form: the address is the last entry, the index negative.
        rows, jmp, labels = self.custom(8, [3, 2, 1, None])
        self.assertEqual(rows, {jmp: self.row(labels, [3, 2, 1])})

    def test_starts_after_the_address_for_indexes_from_one(self):
        rows, jmp, labels = self.custom(-4, [1, 2, 3, None])
        self.assertEqual(rows, {jmp: self.row(labels, [1, 2, 3])})

    def test_ends_before_an_address_one_past_the_table(self):
        rows, jmp, labels = self.custom(12, [1, 2, 3, None])
        self.assertEqual(rows, {jmp: self.row(labels, [1, 2, 3])})

    def test_one_past_a_table_with_another_after_the_gap_misses_nothing(self):
        # The address holds no entry and has a run on each side: the code
        # may read the one before (one past its end, negative indexes) or
        # the one after (indexes from 1), so both are listed; a case too
        # many is never taken.
        rows, jmp, labels = self.custom(12, [1, 2, 3, None, 0])
        self.assertEqual(rows, {jmp: self.row(labels, [1, 2, 3, 0])})
        # The other way round: a table indexed from 1, another before the gap.
        rows, jmp, labels = self.custom(4, [0, None, 1, 2, 3])
        self.assertEqual(rows, {jmp: self.row(labels, [0, 1, 2, 3])})

    def test_adjacent_tables_read_as_one_miss_nothing(self):
        # Two tables back to back; the jmp names the second: a case too many
        # is never taken, one too few would be fatal.
        rows, jmp, labels = self.custom(8, [0, 1, 2, 3, None])
        self.assertEqual(rows, {jmp: self.row(labels, [0, 1, 2, 3])})

    def test_address_with_no_entry_next_to_it_is_no_table(self):
        rows, jmp, labels = self.custom(-8, [None, None, 1, 2])
        self.assertEqual(rows, {})
        rows, jmp, labels = self.custom(20, [1, 2, None, None, None])
        self.assertEqual(rows, {})

    def test_jmp_bytes_without_a_relocated_table_address_are_no_table(self):
        text, relocs, jmp, labels = switch_text(BASE, 3, [])
        g = Game(self)
        g.add('x.asi', plain_asi(text=text, relocs=relocs[1:]))
        g.prepare()
        self.assertEqual(g.tsv('x.asi', 'jumptables.tsv'), 'jmp\ttargets\n')

    def test_tables_of_a_moved_dll_are_at_its_base(self):
        text, relocs, jmp, labels = switch_text(BASE, 2, [])
        g = Game(self)
        g.add('a.asi', plain_asi())
        g.add('b.asi', plain_asi(text=text, relocs=relocs))
        g.prepare()
        moved = g.by_name['b.asi']['base']
        self.assertNotEqual(moved, BASE)
        rows = g.tsv('b.asi', 'jumptables.tsv').splitlines()[1:]
        self.assertEqual(rows, ['%08X\t%08X,%08X' % (moved + jmp, moved + labels[0],
                                                     moved + labels[1])])


# A synthetic pair shaped like ScriptHook.dll and ScriptHookHook.dll: the
# patched DLL holds `mov dword [own .data], own vtable` and `push imm32`.
OWN_VTABLE = RDATA + 0x10
HOOK_VTABLE = RDATA + 0x20


def patched_dll(push=0x01983328):
    text = (b'\xc7\x05' + struct.pack('<II', BASE + DATA, BASE + OWN_VTABLE) +
            b'\x68' + struct.pack('<I', push) + b'\xc3')
    return plain_asi(text=text, rdata=b'\0' * 0x40, relocs=[TEXT + 2, TEXT + 6],
                     imports=[('ScriptHookHook.dll', ['f']), ('KERNEL32.dll', ['Sleep'])])


def patcher_dll():
    return plain_asi(rdata=b'\0' * 0x40, exports=[('f', TEXT)])


def pair_patches(target, by):
    return {hashlib.sha256(target).hexdigest(): code_mods.Patch(
        'scripthookhook.dll', hashlib.sha256(by).hexdigest(),
        [code_mods.Edit(TEXT + 6, ('self', OWN_VTABLE), ('by', HOOK_VTABLE)),
         code_mods.Edit(TEXT + 11, ('abs', 0x01983328), ('abs', 0x0190FDD0))], 'the test')}


class PatchTests(unittest.TestCase):
    def game(self, target, by):
        g = Game(self)
        g.add('trainer.asi', plain_asi(imports=[('ScriptHook.dll', ['x'])]))
        g.add('ScriptHook.dll', target)
        g.add('ScriptHookHook.dll', by)
        return g

    def test_known_pair_gets_the_rewrites_in_its_own_terms(self):
        target, by = patched_dll(), patcher_dll()
        g = self.game(target, by)
        g.prepare(pair_patches(target, by))
        self.assertEqual(g.left_out, {})
        sh, shh = g.by_name['ScriptHook.dll'], g.by_name['ScriptHookHook.dll']
        self.assertNotEqual(sh['base'], shh['base'])
        out = g.file('ScriptHook.dll')
        pe = code_mods.Pe(out)
        self.assertEqual(pe.r32(TEXT + 6), shh['base'] + HOOK_VTABLE)
        self.assertEqual(pe.r32(TEXT + 11), 0x0190FDD0)
        self.assertNotIn(struct.pack('<I', 0x01983328), out)
        self.assertNotIn(struct.pack('<I', sh['base'] + OWN_VTABLE), out)
        # The rewritten vtable address is the patcher's: no relocation of
        # the patched DLL's may move it; the other one stays.
        relocs = {rva for rva, kind, _ in pe.relocs() if kind == 3}
        self.assertEqual(relocs, {TEXT + 2})
        self.assertEqual(sh['sha256'], hashlib.sha256(out).hexdigest())

    def test_known_patch_follows_the_patcher_when_it_moves(self):
        target, by = patched_dll(), patcher_dll()
        g = self.game(target, by)
        g.add('aaa.asi', plain_asi())   # takes the base both prefer
        g.prepare(pair_patches(target, by))
        shh = g.by_name['ScriptHookHook.dll']['base']
        self.assertNotEqual(shh, BASE)
        self.assertEqual(code_mods.Pe(g.file('ScriptHook.dll')).r32(TEXT + 6), shh + HOOK_VTABLE)

    def test_other_file_without_the_patcher_is_left_as_it_is(self):
        target, by = patched_dll(), patcher_dll()
        other = plain_asi(text=b'\x68' + struct.pack('<I', 0x01983328) + b'\xc3',
                          imports=[('KERNEL32.dll', ['Sleep'])])
        g = Game(self)
        g.add('trainer.asi', plain_asi(imports=[('ScriptHook.dll', ['x'])]))
        g.add('ScriptHook.dll', other)
        g.prepare(pair_patches(target, by))
        out = g.file('ScriptHook.dll')
        self.assertEqual(code_mods.Pe(out).r32(TEXT + 1), 0x01983328)
        self.assertNotIn(struct.pack('<I', 0x0190FDD0), out)

    def test_unknown_pair_is_left_out(self):
        target, by = patched_dll(), patcher_dll()
        for t, b in ((patched_dll(push=0x01983329), by), (target, by + b'\0' * 0x200)):
            g = self.game(t, b)
            g.prepare(pair_patches(target, by))
            self.assertEqual(g.by_name, {})
            self.assertEqual(g.codes, {'ScriptHook.dll': 'unknown_patch',
                                       'trainer.asi': 'needs_left_out',
                                       'ScriptHookHook.dll': 'unused'})
            self.assertIn('ScriptHookHook.dll', g.left_out['ScriptHook.dll'])

    def test_without_the_patcher_it_is_left_out(self):
        target, by = patched_dll(), patcher_dll()
        g = Game(self)
        g.add('trainer.asi', plain_asi(imports=[('ScriptHook.dll', ['x'])]))
        g.add('ScriptHook.dll', target)
        g.prepare(pair_patches(target, by))
        self.assertEqual(g.codes, {'ScriptHook.dll': 'missing_dll', 'trainer.asi': 'needs_left_out'})
        self.assertIn('ScriptHookHook.dll', g.left_out['ScriptHook.dll'])

    def test_code_not_as_expected_is_left_out(self):
        target, by = patched_dll(), patcher_dll()
        patches = pair_patches(target, by)
        patches[hashlib.sha256(target).hexdigest()].edits[1].old = ('abs', 0x01983329)
        g = self.game(target, by)
        g.prepare(patches)
        self.assert_patch_failed(g, 'its code is not what the test expects')

    def assert_patch_failed(self, g, detail):
        # Found only once the files are made: the mod that needs it is left
        # out too, and the patcher, which nothing loaded needs then.
        self.assertEqual(g.by_name, {})
        self.assertEqual(g.codes, {'ScriptHook.dll': 'unknown_patch', 'trainer.asi': 'needs_left_out',
                                   'ScriptHookHook.dll': 'unused'})
        self.assertIn(detail, g.manifest_left_out['ScriptHook.dll']['detail'])
        self.assertEqual(folders(g.out), [])

    def test_relocations_not_as_expected_are_left_out(self):
        target, by = patched_dll(), patcher_dll()
        patches = pair_patches(target, by)
        # The same dword, said to be a fixed address: it has a relocation.
        patches[hashlib.sha256(target).hexdigest()].edits[0].old = ('abs', BASE + OWN_VTABLE)
        g = self.game(target, by)
        g.prepare(patches)
        self.assert_patch_failed(g, 'its relocations are not what the test expects')


class OutputTests(unittest.TestCase):
    def game(self):
        g = Game(self)
        text, relocs, _, _ = switch_text(BASE, 3, [])
        g.add('scripts/Trainer.asi', plain_asi(text=text, relocs=relocs,
                                               imports=[('helper.dll', ['Go'])],
                                               exports=[('Init', TEXT)]))
        g.add('helper.dll', plain_asi(exports=[('Go', TEXT)]))
        g.add('broken.asi', b'MZ')
        return g

    def test_same_input_same_bytes(self):
        g = self.game()
        g.prepare()
        g.prepare(out=g.out.parent / 'again')

        def tree(root):
            return {p.relative_to(root).as_posix(): p.read_bytes()
                    for p in sorted(root.rglob('*')) if p.is_file()}

        first, second = tree(g.out), tree(g.out.parent / 'again')
        self.assertEqual(first, second)
        # manifest.json, lifted_dlls.inc and modules.tsv, then each module's
        # DLL and its three lifter inputs.
        self.assertEqual(len(first), 3 + 2 * 4)
        self.assertIn('lifted_dlls.inc', first)
        self.assertIn('modules.tsv', first)

    def test_manifest_fields(self):
        g = self.game()
        m = g.prepare()
        on_disk = json.loads((g.out / 'manifest.json').read_text())
        self.assertEqual(on_disk, m)
        self.assertEqual([sorted(e) for e in m['modules']],
                         [['auto_load', 'base', 'file', 'name', 'sha256', 'source_sha256',
                           'symbols']] * 2)
        self.assertEqual(m['left_out'], [{'name': 'broken.asi', 'code': 'damaged',
                                          'why': code_mods.WHY['damaged'],
                                          'detail': 'no MZ header'}])
        for e in m['modules']:
            self.assertEqual(hashlib.sha256((g.out / e['file']).read_bytes()).hexdigest(),
                             e['sha256'])


def exe_range():
    """GTAIV.exe 1.0.8.0's image, from symbols/gtaiv/pe_info.txt."""
    info = (ROOT / 'symbols/gtaiv/pe_info.txt').read_text()
    base, size = re.search(r'image_base (0x[0-9a-f]+)\s+image_size (0x[0-9a-f]+)', info).groups()
    return int(base, 16), int(base, 16) + int(size, 16)


def guest_layout():
    """The guest's address space as the repository states it, read here on
    its own: ([the ranges no DLL may take], the allocator's floor, the end
    of the room for DLLs). Taken: GTAIV.exe's image and the HLE DLLs'
    handles (hle/hle.h: kModuleRegion, kModuleRegionSize); from kThunkBase
    (pe_image.h) up are the thunks, PEB and TEBs; the floor is process.cpp's
    p.vm.Init's."""
    rt = ROOT / 'vendor/x86recomp/src/runtime'
    num = lambda pat, f: int(re.search(pat, (rt / f).read_text()).group(1), 16)
    lo = num(r'kModuleRegion = (0x[0-9A-F]+);', 'hle/hle.h')
    size = num(r'kModuleRegionSize = (0x[0-9A-F]+);', 'hle/hle.h')
    floor = num(r'p\.vm\.Init\(&p\.mem, (0x[0-9A-Fa-f]+), kThunkBase\)', 'process.cpp')
    ceiling = num(r'kThunkBase = (0x[0-9A-F]+);', 'pe_image.h')
    return [exe_range(), (lo, lo + size)], floor, ceiling


class ReportTests(unittest.TestCase):
    """What tools/code_mods.py prints: the player's lines, then the log's."""

    @unittest.skipUnless((ROOT / 'vendor/x86recomp/src/runtime').is_dir(), 'no x86recomp')
    def test_lines(self):
        g = Game(self)
        g.add('scripts/Trainer.asi', plain_asi(imports=[('helper.dll', ['Go'])]))
        g.add('scripts/helper.dll', plain_asi(exports=[('Go', TEXT)]))
        g.add('plugins/Managed.asi', plain_asi(clr=True))
        out = io.StringIO()
        with contextlib.redirect_stdout(out):
            self.assertEqual(code_mods.main([str(g.dir), str(g.out)]), 0)
        m = json.loads((g.out / 'manifest.json').read_text())
        base = {e['name']: e['base'] for e in m['modules']}
        self.assertEqual(out.getvalue().splitlines(), [
            'Code mods: scripts/helper.dll, scripts/Trainer.asi',
            'Left out: plugins/Managed.asi \u2014 it is a .NET mod',
            '  scripts/helper.dll: at %#010x' % base['scripts\\helper.dll'],
            '  scripts/Trainer.asi: at %#010x' % base['scripts\\Trainer.asi'],
            '  plugins/Managed.asi: dotnet: it has a CLR header'])

    def test_none_prepared_no_line_for_them(self):
        g = Game(self)
        g.add('FusionFix.asi', plain_asi())
        self.assertEqual(code_mods.report(g.prepare()), [
            'Left out: FusionFix.asi \u2014 it changes the game\'s own code, which the port has '
            'already translated; the port has its fixes built in'])
        self.assertEqual(code_mods.report({'modules': [], 'left_out': []}), [])


class KnownPatchTests(unittest.TestCase):
    """KNOWN_PATCHES as found in the files (RealScriptHookTests checks them
    on the files themselves when it runs)."""

    def test_scripthook_pair_is_pinned(self):
        # Aru's ScriptHook.dll and ScriptHookHook.dll for 1.0.8.0, both at
        # base 0x10000000, by their SHA-256. In ScriptHook.dll:
        #   RVA 0x5139  c7 05 <0x1004FF2C> <0x1003ECCC>  mov dword [m32], imm32:
        #               the imm32 (its own vtable, RVA 0x3ECCC) at 0x5139 + 6;
        #   RVA 0x561B  68 <0x01983328>  push imm32: the imm32 at 0x561B + 1,
        #               another game version's native table.
        # ScriptHookHook.dll puts its own vtable (its RVA 0x171E8) and
        # 1.0.8.0's native table, 0x0190FDD0, there.
        sh = 'dad439cbbd621932a04ab107fda40e4a662f2953830494f5c69fcf5b739d4fda'
        shh = '14a741e550ccaf50d81ffbcc9a68d8b44cd4fbe44f7927f3a163b399a6414531'
        self.assertEqual(list(code_mods.KNOWN_PATCHES), [sh])
        p = code_mods.KNOWN_PATCHES[sh]
        self.assertEqual((p.by, p.by_sha256), ('scripthookhook.dll', shh))
        self.assertIn(p.by, code_mods.RUNTIME_PATCHERS)
        self.assertEqual([(e.rva, e.old, e.new) for e in p.edits], [
            (0x5139 + 6, ('self', 0x1003ECCC - 0x10000000), ('by', 0x171E8)),
            (0x561B + 1, ('abs', 0x01983328), ('abs', 0x0190FDD0))])
        # Both in ScriptHook.dll's .text (RVA 0x1000, 0x3A597 bytes).
        for e in p.edits:
            self.assertTrue(0x1000 <= e.rva and e.rva + 4 <= 0x1000 + 0x3A597)


class RuntimeFactsTests(unittest.TestCase):
    """The tool's picture of the game against the repository's."""

    def test_exe_range_is_the_supported_exe(self):
        self.assertEqual(code_mods.EXE_RANGE, exe_range())

    @unittest.skipUnless((ROOT / 'vendor/x86recomp/src/runtime').is_dir(), 'no x86recomp')
    def test_arena_matches_the_runtime(self):
        reserved, floor, ceiling = guest_layout()
        self.assertEqual(sorted(code_mods.RESERVED), sorted(reserved))
        self.assertEqual((code_mods.ARENA_LO, code_mods.ARENA_HI), (floor, ceiling))

    @unittest.skipUnless((ROOT / 'vendor/x86recomp/src/runtime').is_dir(), 'no x86recomp')
    def test_provided_dlls_are_those_of_the_libraries_the_game_links(self):
        got = code_mods.provided_dlls(ROOT / 'vendor/x86recomp', ROOT / 'CMakeLists.txt')
        # recomp_runtime, the HLE libraries gtaiv links, and mss32.dll, which
        # recomp_bink links.
        for dll in ('kernel32.dll', 'user32.dll', 'gdi32.dll', 'advapi32.dll', 'd3d9.dll',
                    'dinput8.dll', 'xinput1_3.dll', 'dsound.dll', 'xlive.dll', 'binkw32.dll',
                    'mss32.dll', 'dbghelp.dll', 'wmvcore.dll',
                    'ws2_32.dll'):   # HLE64: x64 games too
            self.assertIn(dll, got)
        # Libraries the game does not link.
        for dll in ('ddraw.dll', 'd3d8.dll', 'opengl32.dll', 'ucrtbase.dll', 'msvcp140.dll',
                    'galaxy64.dll', 'sdl2.dll'):
            self.assertNotIn(dll, got)


@unittest.skipUnless((ROOT / 'vendor/x86recomp/src/runtime').is_dir(), 'no x86recomp')
class ProvidedListTests(unittest.TestCase):
    """--list-provided, which builder/make_builder.sh puts in the Builder's
    kit, and --provided, which the Builder prepares the mods with."""

    def run_main(self, *args):
        out = io.StringIO()
        with contextlib.redirect_stdout(out):
            self.assertEqual(code_mods.main([str(a) for a in args]), 0)
        return out.getvalue()

    def listed(self):
        return self.run_main('--list-provided')

    def test_list_is_the_runtimes(self):
        lines = self.listed().splitlines()
        want = code_mods.provided_dlls(ROOT / 'vendor/x86recomp', ROOT / 'CMakeLists.txt')
        self.assertEqual(lines, sorted(want))
        self.assertIn('kernel32.dll', lines)

    def game(self):
        g = Game(self)
        g.add('scripts/x.asi', plain_asi(imports=[('D3D9.dll', ['Direct3DCreate9']), ('helper.dll', ['Go'])]))
        g.add('scripts/helper.dll', plain_asi(exports=[('Go', TEXT)]))
        return g

    def test_prepared_from_the_list_as_from_the_runtime(self):
        g = self.game()
        listing = Path(g.tmp.name) / 'provided.txt'
        listing.write_text(self.listed())
        self.run_main(g.dir, g.out)
        self.run_main(g.dir, Path(g.tmp.name) / 'kit-out', '--provided', listing)
        m = json.loads((g.out / 'manifest.json').read_text())
        self.assertEqual([e['name'] for e in m['modules']], ['scripts\\helper.dll', 'scripts\\x.asi'])
        for f in ('manifest.json', 'modules.tsv', 'lifted_dlls.inc'):
            self.assertEqual((Path(g.tmp.name) / 'kit-out' / f).read_bytes(), (g.out / f).read_bytes(), f)

    def test_the_list_decides_what_is_provided(self):
        g = self.game()
        listing = Path(g.tmp.name) / 'provided.txt'
        listing.write_text(''.join(l + '\n' for l in self.listed().splitlines() if l != 'd3d9.dll'))
        self.run_main(g.dir, g.out, '--provided', listing)
        m = json.loads((g.out / 'manifest.json').read_text())
        self.assertEqual(m['modules'], [])
        self.assertIn('needs D3D9.dll', dict((e['name'], e['why']) for e in m['left_out'])['scripts\\x.asi'])

    def test_a_list_without_the_runtimes_dlls_is_refused(self):
        g = self.game()
        listing = Path(g.tmp.name) / 'provided.txt'
        listing.write_text('d3d9.dll\n')
        with self.assertRaises(SystemExit) as e:
            self.run_main(g.dir, g.out, '--provided', listing)
        self.assertEqual(str(e.exception.code), '%s is damaged: it does not list the DLLs the port '
                         'provides (no kernel32.dll)' % listing)
        with self.assertRaises(SystemExit) as e:
            self.run_main(g.dir, g.out, '--provided', listing.with_name('gone.txt'))
        self.assertIn('cannot read the list of the DLLs the port provides', str(e.exception.code))
        self.assertFalse(g.out.exists())

    def test_a_folder_without_the_runtime_is_refused(self):
        g = self.game()
        with self.assertRaises(SystemExit) as e:
            self.run_main(g.dir, g.out, '--runtime', g.dir)
        self.assertEqual(str(e.exception.code), '%s does not hold the x86recomp runtime the game is '
                         'built with (no DLL handlers found): the runtime is missing or incomplete'
                         % g.dir)
        self.assertFalse(g.out.exists())

    def test_folders_or_the_listing_not_both(self):
        g = self.game()
        for args in ((), (g.dir,), ('--list-provided', g.dir, g.out), ('--list-provided', '--provided', 'x')):
            with self.subTest(args=args), contextlib.redirect_stderr(io.StringIO()):
                with self.assertRaises(SystemExit) as e:
                    code_mods.main([str(a) for a in args])
                self.assertEqual(e.exception.code, 2)
        self.assertFalse(g.out.exists())


CXX = os.environ.get('CXX') or shutil.which('c++') or shutil.which('clang++')

# Lists what src/code_mods.cpp gives the runtime: GameConfig as main.cpp
# fills it (code_mods::Apply over code_mods::BuiltIn), its strings as hex.
HARNESS = r'''
#include <cstdio>
#include <string>
#include "code_mods.h"

static void Hex(const std::string& s) {
  for (unsigned char c : s) std::printf("%02x", c);
}

int main(int argc, char** argv) {
  if (argc != 3) return 2;
  recomp::GameConfig game;
  game.lifted_dll_dir = "unset";
  const auto mods = code_mods::BuiltIn();
  code_mods::Apply(mods, code_mods::Folder(argv[1], argv[2]), &game);
  for (const auto& d : game.lifted_dlls) {
    std::printf("dll\t");
    Hex(d.name);
    std::printf("\t%u\t", d.base);
    Hex(d.file);
    std::printf("\t%s\t%d\n", d.sha256.c_str(), d.auto_load ? 1 : 0);
  }
  std::printf("dir\t");
  Hex(game.lifted_dll_dir);
  std::printf("\nsummary\t");
  Hex(code_mods::Summary(mods));
  std::printf("\nexe_dir\t");
  Hex(code_mods::ExecutableDir());
  std::printf("\n");
  return 0;
}
'''


@unittest.skipUnless(CXX and (ROOT / 'vendor/x86recomp/src/runtime').is_dir(),
                     'no C++ compiler or no x86recomp')
class ListUnitTests(unittest.TestCase):
    """lifted_dlls.inc and modules.tsv from the manifest, and the list as the
    game gets it: src/code_mods.cpp compiled with the generated unit, its
    GameConfig::lifted_dlls against the manifest."""

    def game(self):
        g = Game(self)
        g.gen = Path(g.tmp.name) / 'gen'
        return g

    def built_in(self, g, define=True, resources='/App/Contents/Resources', exe_dir='/bin'):
        """What a game built from g's last prepare gives the runtime:
        {'dlls': [(name, base, file, sha256, auto_load)], 'dir', 'summary',
        'exe_dir', 'harness'}."""
        work = Path(g.tmp.name) / ('cc-%d' % define)
        work.mkdir(exist_ok=True)
        (work / 'harness.cpp').write_text(HARNESS)
        exe = work / 'harness'
        cmd = [CXX, '-std=c++20', '-I', str(ROOT / 'src'), '-I', str(ROOT / 'vendor/x86recomp/src'),
               '-I', str(g.gen)] + (['-DGTAIV_CODE_MODS'] if define else []) + [
               str(ROOT / 'src/code_mods.cpp'), str(work / 'harness.cpp'), '-o', str(exe)]
        cc = subprocess.run(cmd, capture_output=True, text=True)
        self.assertEqual(cc.returncode, 0, cc.stderr)
        run = subprocess.run([str(exe), resources, exe_dir], capture_output=True, text=True, check=True)
        text = lambda h: bytes.fromhex(h).decode('utf-8')
        out = {'dlls': [], 'harness': exe}
        for line in run.stdout.splitlines():
            f = line.split('\t')
            if f[0] == 'dll':
                out['dlls'].append((text(f[1]), int(f[2]), text(f[3]), f[4], f[5] == '1'))
            else:
                out[f[0]] = text(f[1])
        return out

    @staticmethod
    def rows(m):
        return [(e['name'], e['base'], e['file'], e['sha256'], e['auto_load']) for e in m['modules']]

    def test_none_prepared_lists_nothing(self):
        # No .asi, or only those left out: no row, no lifter module; the
        # game built without the list (no GTAIV_CODE_MODS) has none.
        for files in ({}, {'FusionFix.asi': plain_asi()}):
            with self.subTest(files=sorted(files)):
                g = self.game()
                for rel, blob in files.items():
                    g.add(rel, blob)
                m = g.prepare(out=g.gen / 'mods')
                self.assertEqual(m['modules'], [])
                unit = (g.gen / 'mods/lifted_dlls.inc').read_text()
                self.assertFalse([l for l in unit.splitlines() if not l.startswith('//')], unit)
                self.assertEqual((g.gen / 'mods/modules.tsv').read_bytes(), b'')
                got = self.built_in(g, define=False)
                self.assertEqual((got['dlls'], got['dir']), ([], 'unset'))
                self.assertTrue(got['summary'].startswith('0 '), got['summary'])

    def test_one_mod_reaches_game_config(self):
        g = self.game()
        g.add('scripts/Trainer.asi', plain_asi(exports=[('Init', TEXT)]))
        m = g.prepare(out=g.gen / 'mods')
        got = self.built_in(g)
        self.assertEqual(got['dlls'], self.rows(m))
        self.assertEqual(got['dlls'][0][:3], ('scripts\\Trainer.asi', BASE, 'trainer/trainer.asi'))
        self.assertTrue(got['dlls'][0][4])
        self.assertEqual(got['dir'], '/App/Contents/Resources/mods')
        # Outside an app (no resources folder): next to the executable.
        self.assertEqual(self.built_in(g, resources='')['dir'], '/bin/mods')

    def test_two_with_a_dependency_reach_game_config_in_order(self):
        # helper.dll comes first by name and keeps the base both prefer;
        # the .asi is moved, so its rows carry the new base and the rebased
        # file's checksum, not the player's file's.
        g = self.game()
        src = g.add('scripts/x.asi', plain_asi(imports=[('Helper.dll', ['Go'])]))
        g.add('scripts/helper.dll', plain_asi(exports=[('Go', TEXT)]))
        m = g.prepare(out=g.gen / 'mods')
        self.assertEqual(g.left_out, {})
        got = self.built_in(g)
        self.assertEqual(got['dlls'], self.rows(m))
        self.assertEqual([(d[0], d[4]) for d in got['dlls']],
                         [('scripts\\helper.dll', False), ('scripts\\x.asi', True)])
        moved = got['dlls'][1]
        self.assertNotEqual(moved[1], BASE)
        self.assertEqual(moved[1], g.by_name['scripts\\x.asi']['base'])
        player_sha = hashlib.sha256(src.read_bytes()).hexdigest()
        self.assertNotEqual(moved[3], player_sha)
        self.assertNotIn(player_sha, (g.gen / 'mods/lifted_dlls.inc').read_text())
        self.assertEqual(moved[3], hashlib.sha256((g.gen / 'mods' / moved[2]).read_bytes()).hexdigest())

    def test_names_with_quotes_and_other_letters_reach_game_config_as_they_are(self):
        g = self.game()
        g.add('scripts/Qu"o\'te Ünï.asi', plain_asi())
        m = g.prepare(out=g.gen / 'mods')
        got = self.built_in(g)
        self.assertEqual(got['dlls'], self.rows(m))
        self.assertEqual(got['dlls'][0][0], 'scripts\\Qu"o\'te Ünï.asi')

    def test_start_line_counts_and_names_every_mod_in_order(self):
        g = self.game()
        g.add('a.asi', plain_asi(imports=[('dep.dll', ['Go'])]))
        g.add('dep.dll', plain_asi(exports=[('Go', TEXT)]))
        g.add('plugins/b.asi', plain_asi())
        m = g.prepare(out=g.gen / 'mods')
        summary = self.built_in(g)['summary']
        names = [e['name'] for e in m['modules']]
        self.assertEqual(len(names), 3)
        self.assertTrue(summary.startswith('3 '), summary)
        at = [summary.index(n) for n in names]
        self.assertEqual(at, sorted(at), summary)

    def test_executable_dir_is_the_running_programs_folder(self):
        g = self.game()
        g.prepare(out=g.gen / 'mods')
        got = self.built_in(g, define=False)
        self.assertEqual(got['exe_dir'], os.path.realpath(got['harness'].parent))

    def test_lifter_modules_name_each_prepared_file_its_inputs_and_base(self):
        g = self.game()
        g.add('scripts/x.asi', plain_asi(imports=[('Helper.dll', ['Go'])]))
        g.add('scripts/helper.dll', plain_asi(exports=[('Go', TEXT)]))
        m = g.prepare(out=g.gen / 'mods')
        lines = [l.split('\t') for l in (g.gen / 'mods/modules.tsv').read_text().splitlines()]
        self.assertEqual(lines, [[e['file'], e['symbols'], '%08X' % e['base']] for e in m['modules']])
        for file, symbols, base in lines:
            self.assertEqual(code_mods.Pe((g.gen / 'mods' / file).read_bytes()).image_base, int(base, 16))
            self.assertTrue((g.gen / 'mods' / symbols / 'functions.tsv').is_file())


def supported_exe():
    """The player's GTAIV.exe 1.0.8.0 (GTAIV_GAME_DIR), or None."""
    d = os.environ.get('GTAIV_GAME_DIR')
    exe = Path(d) / 'GTAIV.exe' if d else None
    if not exe or not exe.is_file():
        return None
    h = hashlib.sha256(exe.read_bytes()).hexdigest()
    return exe if h == '3d90e7c516fa450ca002e5031e62c0f66b404590f33e6cc9793b0da4fffbfd0f' else None


@unittest.skipUnless(supported_exe() and (ROOT / 'vendor/x86recomp/src/runtime').is_dir(),
                     'GTAIV_GAME_DIR without GTAIV.exe 1.0.8.0, or no x86recomp')
class LiftScriptTests(unittest.TestCase):
    """tools/lift.sh in a copy of the repository's layout, with a game
    folder holding the player's GTAIV.exe (a link) and a lifter that writes
    down its arguments (no hot functions listed)."""

    def setUp(self):
        tmp = Path(tempfile.mkdtemp())
        self.addCleanup(shutil.rmtree, tmp)
        self.repo = repo = tmp / 'repo'
        (repo / 'tools').mkdir(parents=True)
        for f in ('tools/lift.sh', 'tools/code_mods.py', 'CMakeLists.txt'):
            shutil.copy(ROOT / f, repo / f)
        (repo / 'manifest').mkdir()
        (repo / 'manifest/native.list').write_text('')
        (repo / 'manifest/gtaiv.manifest').write_text('')
        (repo / 'symbols/gtaiv').mkdir(parents=True)
        (repo / 'vendor').mkdir()
        os.symlink(ROOT / 'vendor/x86recomp', repo / 'vendor/x86recomp')
        self.game = tmp / 'game'
        self.game.mkdir()
        os.symlink(supported_exe(), self.game / 'GTAIV.exe')
        self.lifter = tmp / 'recomp_lift'
        self.lifter.write_text('#!/bin/sh\nprintf \'%s\\n\' "$@" > "$LIFT_ARGS"\n')
        self.lifter.chmod(0o755)
        self.args = tmp / 'args'
        self.mods = repo / 'generated/mods'

    def run_lift(self, **env):
        e = {k: v for k, v in os.environ.items() if k != 'GTAIV_CODE_MODS'}
        e.update(GTAIV_GAME_DIR=str(self.game), LIFTER=str(self.lifter), LIFT_ARGS=str(self.args), **env)
        return subprocess.run(['bash', str(self.repo / 'tools/lift.sh')], env=e, capture_output=True,
                              text=True)

    def lift(self, **env):
        r = self.run_lift(**env)
        self.assertEqual(r.returncode, 0, r.stdout + r.stderr)
        return self.args.read_text().splitlines()

    def exe_alone(self):
        """The lifter's arguments for GTAIV.exe alone."""
        return ['--exe', 'GTAIV.exe', '--symbols', f'{self.repo}/symbols/gtaiv',
                '--manifest', f'{self.repo}/manifest/gtaiv.manifest', '--out', f'{self.repo}/generated']

    def stale(self):
        """A generated/mods left from an earlier lift with mods."""
        (self.mods / 'old').mkdir(parents=True)
        (self.mods / 'manifest.json').write_text('{"modules": [{"file": "old/old.asi"}]}')

    def test_without_mods_the_exe_is_lifted_alone_and_no_mods_folder_stays(self):
        for files in ({}, {'FusionFix.asi': plain_asi(), 'scripts/broken.asi': b'MZ'}):
            with self.subTest(files=sorted(files)):
                for rel, blob in files.items():
                    (self.game / rel).parent.mkdir(parents=True, exist_ok=True)
                    (self.game / rel).write_bytes(blob)
                self.stale()
                self.assertEqual(self.lift(), self.exe_alone())
                self.assertFalse(self.mods.exists())

    def test_mods_are_lifted_with_the_exe_in_the_same_run(self):
        (self.game / 'scripts').mkdir()
        (self.game / 'scripts/x.asi').write_bytes(plain_asi(imports=[('Helper.dll', ['Go'])]))
        (self.game / 'scripts/helper.dll').write_bytes(plain_asi(exports=[('Go', TEXT)]))
        self.stale()
        args = self.lift()
        m = json.loads((self.mods / 'manifest.json').read_text())
        self.assertEqual(len(m['modules']), 2)
        alone = self.exe_alone()
        want = alone[:6]
        for e in m['modules']:
            want += ['--module', f'{self.mods}/{e["file"]}', '--symbols', f'{self.mods}/{e["symbols"]}',
                     '--base', '%08X' % e['base']]
        self.assertEqual(args, want + alone[6:])
        for e in m['modules']:
            self.assertEqual(hashlib.sha256((self.mods / e['file']).read_bytes()).hexdigest(), e['sha256'])
        self.assertFalse((self.mods / 'old').exists())
        self.assertTrue((self.mods / 'lifted_dlls.inc').is_file())

    def test_switched_off_the_exe_is_lifted_alone(self):
        (self.game / 'x.asi').write_bytes(plain_asi())
        self.stale()
        self.assertEqual(self.lift(GTAIV_CODE_MODS='0'), self.exe_alone())
        self.assertFalse(self.mods.exists())

    def test_a_failed_lift_leaves_no_mods_folder(self):
        # The lifter fails after code_mods.py has prepared the mods: the
        # generated code is not theirs, so the build must not list or copy
        # them. Nor when code_mods.py itself fails.
        (self.game / 'x.asi').write_bytes(plain_asi())
        self.lifter.write_text('#!/bin/sh\nprintf \'%s\\n\' "$@" > "$LIFT_ARGS"\nexit 3\n')
        r = self.run_lift()
        self.assertNotEqual(r.returncode, 0, r.stdout + r.stderr)
        self.assertIn('--module', self.args.read_text().splitlines())
        self.assertFalse(self.mods.exists())
        (self.repo / 'tools/code_mods.py').write_text('raise SystemExit("broken")\n')
        self.args.unlink()
        r = self.run_lift()
        self.assertNotEqual(r.returncode, 0, r.stdout + r.stderr)
        self.assertFalse(self.args.exists())
        self.assertFalse(self.mods.exists())


class SwitchTests(unittest.TestCase):
    def test_launcher_switch_is_the_variable_the_runtime_reads(self):
        # The launcher writes the Code mods switch to its variable (1 or 0,
        # tests/launcher_options_test.mm); the runtime loads no mod when
        # <its game id in capitals>_LOAD_MODS starts with 0.
        opts = (ROOT / 'src/launcher_options.h').read_text()
        env = re.search(r'\{@"CodeMods", "(\w+)"', opts).group(1)
        game_id = re.search(r'game\.id = "(\w+)";', (ROOT / 'src/main.cpp').read_text()).group(1)
        kernel32 = ROOT / 'vendor/x86recomp/src/runtime/hle/kernel32.cpp'
        if kernel32.is_file():
            body = kernel32.read_text().split('void LoadAutoLoadDlls(Ctx& c) {', 1)[1]
            self.assertRegex(body.split('\n}\n', 1)[0], r'Env\("LOAD_MODS"\); e && e\[0\] == \'0\'')
        self.assertEqual(env, game_id.upper() + '_LOAD_MODS')

    def test_start_line_is_the_one_the_docs_name(self):
        # "gtaiv: code mods: N built in (...)" (code_mods::Summary): not the
        # mods folder's files (GTAIV_MODS), which are mods too.
        self.assertIn('"gtaiv: code mods: %s\\n", code_mods::Summary(mods)',
                      (ROOT / 'src/main.cpp').read_text())
        docs = ' '.join((ROOT / 'docs/fixes-and-options.md').read_text().split())
        self.assertIn('`gtaiv: code mods: N built in (...)`', docs)


@unittest.skipUnless(os.environ.get('CODE_MODS_SCRIPTHOOK_DIR'), 'CODE_MODS_SCRIPTHOOK_DIR unset')
class RealScriptHookTests(unittest.TestCase):
    """Aru's ScriptHook.dll and ScriptHookHook.dll, with a test .asi that
    imports ScriptHook.dll."""

    def test_pair_is_prepared_with_the_known_patch(self):
        src = Path(os.environ['CODE_MODS_SCRIPTHOOK_DIR'])
        g = Game(self)
        sh_src = g.add('ScriptHook.dll', (src / 'ScriptHook.dll').read_bytes())
        g.add('ScriptHookHook.dll', (src / 'ScriptHookHook.dll').read_bytes())
        g.add('scripts/test.asi', plain_asi(base=0x20000000, imports=[
            ('ScriptHook.dll', ['?GetScriptHookVersion@ScriptHookManager@@SAIXZ'])]))
        g.prepare(out=Path(os.environ['CODE_MODS_OUT']) if os.environ.get('CODE_MODS_OUT')
                  else None)
        self.assertEqual(g.left_out, {})
        sh, shh = g.by_name['ScriptHook.dll'], g.by_name['ScriptHookHook.dll']
        self.assertEqual(sh['source_sha256'], hashlib.sha256(sh_src.read_bytes()).hexdigest())
        self.assertIn(sh['source_sha256'], code_mods.KNOWN_PATCHES)
        self.assertEqual(sh['base'], 0x10000000)   # first by name; both prefer it
        self.assertEqual(shh['base'], 0x10080000)  # ScriptHook takes 0x7B000
        out = g.file('ScriptHook.dll')
        pe = code_mods.Pe(out)
        self.assertEqual(out[pe.off(0x5139, 2):pe.off(0x5139, 2) + 2], b'\xc7\x05')
        self.assertEqual(pe.r32(0x513F), shh['base'] + 0x171E8)
        self.assertEqual(out[pe.off(0x561B, 1)], 0x68)
        self.assertEqual(pe.r32(0x561C), 0x0190FDD0)
        self.assertNotEqual(pe.r32(0x513F), 0x1003ECCC)
        # The other version's native table is also at RVA 0x4DD4 (`add eax,
        # 0x01983328` in a method of another of ScriptHook's game-version
        # classes), which ScriptHookHook leaves as it is: only the push
        # changes.
        old = struct.pack('<I', 0x01983328)
        self.assertEqual((sh_src.read_bytes().count(old), out.count(old)), (2, 1))
        self.assertEqual(pe.r32(0x4DD4), 0x01983328)
        relocs = {rva for rva, kind, _ in pe.relocs() if kind == 3}
        self.assertNotIn(0x513F, relocs)
        self.assertIn(0x513B, relocs)   # the store's address operand stays relocated
        changed = [i for i, (x, y) in enumerate(zip(sh_src.read_bytes(), out)) if x != y]
        self.assertEqual(len(changed), 7, [hex(i) for i in changed])
        hook = code_mods.Pe(g.file('ScriptHookHook.dll'))
        # The vtable ScriptHookHook's static constructor stores, rebased.
        self.assertEqual(hook.r32(0x13AC), shh['base'] + 0x171E8)
        self.assertGreater(len(g.tsv('ScriptHook.dll', 'exports.tsv').splitlines()), 150)
        # memcpy's tail tables, `mov eax, [ecx*4 + table]; jmp eax`, listed
        # at the jmp.
        tables = dict(r.split('\t') for r in g.tsv('ScriptHookHook.dll', 'jumptables.tsv').splitlines()[1:])
        for rva in (0x3515, 0x16405):
            self.assertIn('%08X' % (shh['base'] + rva), tables)


if __name__ == '__main__':
    unittest.main()
