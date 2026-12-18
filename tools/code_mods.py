#!/usr/bin/env python3
"""Prepares the player's code mods (.asi files and the DLLs they need) to be
lifted with the game.

Usage: python3 -I tools/code_mods.py GAME_DIR OUT_DIR [--runtime DIR | --provided FILE]
       python3 -I tools/code_mods.py --list-provided [--runtime DIR]

GAME_DIR: the game folder. Its .asi files are taken from the folder itself,
scripts/ and plugins/ (names in any case), as ASI loaders do, with the DLLs
they import that are not the port's own (HLE) DLLs: from the game folder,
else from beside the one that imports them.
OUT_DIR: a new or empty folder. For each mod it gets a folder holding the
prepared DLL and the lifter's inputs for it (functions.tsv, exports.tsv,
jumptables.tsv: recomp_lift --module DLL --symbols FOLDER --base BASE), and
manifest.json lists them: `name` (where the game sees the DLL, below its
folder), `file` (the prepared DLL, below OUT_DIR), `symbols` (its folder),
`base`, `sha256` (of the prepared DLL, which the runtime checks),
`source_sha256` (of the player's file) and `auto_load` (an .asi; the DLLs
they need are loaded by them). `left_out` names those that cannot be
lifted: `code` (a short reason, a key of WHY), `why` (the reason for the
player) and `detail` (what exactly, for the log). From the manifest:
lifted_dlls.inc, the list the game is built with (src/code_mods.cpp), and
modules.tsv, the lifter's arguments for each (tools/lift.sh lifts them with
GTAIV.exe). The same files give the same output, byte for byte. It prints
a line naming the mods prepared ("Code mods: ...", '/' separators) and one
per mod left out ("Left out: NAME \u2014 why"), then a line each with the
detail.
--runtime: x86recomp's source folder (default: vendor/x86recomp): the DLLs
the port provides are those its HLE libraries that the game links
register handlers for.
--list-provided: prints those DLLs, one per line; --provided FILE: takes them
from such a list instead (the Builder's kit, which has no x86recomp
sources).

Each DLL gets a base of its own (its preferred one when free) and is
rebased there with its relocations: lifted code has its addresses compiled
in. The lifter finds the functions by following the code from the entry
point and the exports, which is all functions.tsv and exports.tsv seed; the
switch tables it cannot bound itself come from jumptables.tsv.
"""
import argparse
import hashlib
import json
import os
from pathlib import Path
import re
import struct
import sys

# The guest address space (x86recomp, src/runtime: process.cpp, pe_image.h,
# hle/hle.h) and GTAIV.exe 1.0.8.0's image (symbols/gtaiv/pe_info.txt). A
# DLL's range must lie in [ARENA_LO, ARENA_HI) and miss these.
ARENA_LO = 0x00010000   # the allocator's floor
ARENA_HI = 0x7F000000   # kThunkBase: the HLE thunks, then PEB and TEBs
EXE_RANGE = (0x00400000, 0x00400000 + 0x018B2000)
MODULE_REGION = (0x70000000, 0x70000000 + 0x00200000)  # HLE DLLs' handles
RESERVED = (EXE_RANGE, MODULE_REGION)
GRANULE = 0x10000       # Windows' allocation granularity: DLL bases

# Values of the PE format (Microsoft's PE/COFF specification).
MACHINE_I386 = 0x014C
MACHINE_AMD64 = 0x8664
MAGIC_PE32 = 0x10B
MAGIC_PE32_PLUS = 0x20B
FILE_RELOCS_STRIPPED = 0x0001   # IMAGE_FILE_RELOCS_STRIPPED
FILE_DLL = 0x2000               # IMAGE_FILE_DLL
DIR_EXPORT, DIR_IMPORT, DIR_BASERELOC, DIR_TLS, DIR_CLR = 0, 1, 5, 9, 14
REL_ABSOLUTE = 0                # IMAGE_REL_BASED_ABSOLUTE: padding
REL_HIGHLOW = 3                 # IMAGE_REL_BASED_HIGHLOW: a 32-bit address
SCN_CODE = 0x00000020
SCN_EXECUTE = 0x20000000
SCN_WRITE = 0x80000000
# Caps on the tables read from a file, so that a damaged one cannot make
# the reading run on: more than any real DLL has.
MAX_IMPORT_DLLS = 4096
MAX_IMPORT_SYMBOLS = 65536
MAX_EXPORTS = 65536
MAX_TABLE_RUN = 4096    # a jump table's entries on each side of its address

# Section names of executable packers and protectors.
PACKER_SECTIONS = {
    'upx0', 'upx1', 'upx2', '.upx', '.aspack', '.adata', '.mpress1', '.mpress2',
    '.petite', '.nsp0', '.nsp1', '.nsp2', '.themida', '.winlice', '.vmp0', '.vmp1',
    '.vmp2', '.enigma1', '.enigma2', 'pec1', 'pec2', '.pec', '.packed', '.rlpack',
    '.yp', '.boom', '.ccg', '.neolite', '.perplex', '.spack', '.svkp', '.taz',
}

# Mods that change the game's own code (GTAIV.exe's), which is translated
# ahead of time here, so their changes never reach it. By the lower-case
# file name's part, with what the port does instead.
ENGINE_MODS = (
    ('fusionfix', 'the port has its fixes built in'),
    ('zolikapatch', 'the port has its fixes built in'),
    ('xlivelessaddon', 'the port answers Games for Windows Live itself'),
)
ENGINE_MOD_WHY = 'it changes the game\'s own code, which the port has already translated; %s'

# Why a mod is left out, for the player, by the short code manifest.json
# gives with it (`code`, `why`; the technical `detail` goes to the log).
# Some take the names in braces.
WHY = {
    'damaged': 'its file is damaged or not a Windows DLL',
    'unreadable': 'its file cannot be read',
    'not_dll': 'it is a program, not a DLL',
    '64bit': 'it is a 64-bit DLL, and the game is 32-bit',
    'not_x86': 'it is made for another kind of processor',
    'dotnet': 'it is a .NET mod',
    'packed': 'it is packed or changes its own code',
    'unsupported': 'it is built in a way the port cannot translate',
    'tls_callbacks': 'it needs code run as each thread starts, which the port does not do',
    'engine_mod': None,     # ENGINE_MOD_WHY
    'missing_dll': 'it needs {dll}, which is not in the game folder',
    'needs_left_out': 'it needs {dll}, which is left out',
    'duplicate': 'it has the same file name as {other}',
    'unused': 'no mod that is loaded needs it',
    'unknown_patch': '{by} changes its code while the game runs, and the port does not know '
                     'this version of the pair',
    'cannot_move': 'it cannot be moved out of the game\'s way',
    'bad_base': 'it cannot be moved, and the address it was made for is not one a DLL can have',
    'no_room': 'there is no room left for it in the game\'s memory',
}

# DLLs that rewrite the code of a DLL they are loaded with: the rewrite is
# applied to the prepared file (KNOWN_PATCHES), so the pair must be known.
RUNTIME_PATCHERS = ('scripthookhook.dll',)


class Edit:
    """A dword of the patched DLL's image, at `rva`: `old` and `new` are
    (where, offset): ('self', rva) an address in the patched DLL, ('by', rva)
    one in the DLL that patches it, ('abs', va) a fixed address."""

    def __init__(self, rva, old, new):
        self.rva, self.old, self.new = rva, old, new


class Patch:
    def __init__(self, by, by_sha256, edits, what):
        self.by, self.by_sha256, self.edits, self.what = by, by_sha256, edits, what


# Rewrites another DLL makes to a DLL's code at run time, by the SHA-256 of
# the DLL's file. Lifted code would not see them, so they are made to the
# prepared file.
KNOWN_PATCHES = {
    # Aru's ScriptHook.dll, with ScriptHookHook.dll (imported by it), which
    # ports it to GTA IV 1.0.8.0. ScriptHookHook's DllMain writes the vtable
    # of its own game-version class (ScriptHookHook RVA 0x171E8) over the
    # one ScriptHook stores in a game-version object (the imm32 of
    # `mov dword [0x1004FF2C], 0x1003ECCC` at RVA 0x5139); when that
    # object's eighth method (ScriptHookHook RVA 0x1D70) runs, it writes
    # 1.0.8.0's native table, 0x0190FDD0, over another version's in
    # `push 0x01983328` at RVA 0x561B. 0x01983328 is also at RVA 0x4DD4, in
    # a method of another of ScriptHook's game-version classes, which
    # ScriptHookHook leaves as it is.
    'dad439cbbd621932a04ab107fda40e4a662f2953830494f5c69fcf5b739d4fda': Patch(
        'scripthookhook.dll',
        '14a741e550ccaf50d81ffbcc9a68d8b44cd4fbe44f7927f3a163b399a6414531',
        [Edit(0x513F, ('self', 0x3ECCC), ('by', 0x171E8)),
         Edit(0x561C, ('abs', 0x01983328), ('abs', 0x0190FDD0))],
        'ScriptHookHook.dll\'s changes for GTA IV 1.0.8.0'),
}


class Refused(Exception):
    """A DLL that cannot be lifted: `code` (a key of WHY), `why` (for the
    player) and `detail` (what exactly, for the log)."""

    def __init__(self, code, detail='', **names):
        super().__init__(detail or code)
        self.code, self.detail = code, detail
        self.why = WHY[code].format(**names)


class OutNotEmpty(Exception):
    """OUT_DIR holds files: nothing is prepared over them."""


def ascii_lower(s):
    return ''.join(chr(ord(c) + 32) if 'A' <= c <= 'Z' else c for c in s)


def normalise_dll(name):
    """An import's DLL name as the runtime looks it up (hle::NormaliseDll)."""
    name = ascii_lower(name)
    name = name[max(name.rfind('\\'), name.rfind('/')) + 1:]
    if '.' not in name:
        name += '.dll'
    if name.startswith('api-ms-win-crt-'):
        return 'ucrtbase.dll'
    return name


def align_up(v, a):
    return (v + a - 1) // a * a


class Section:
    def __init__(self, name, va, vsize, raw, rsize, chars):
        self.name, self.va, self.vsize, self.raw, self.rsize, self.chars = \
            name, va, vsize, raw, rsize, chars
        # The bytes the loader copies from the file (PeImage::Load).
        self.n = min(vsize or rsize, rsize)


class Pe:
    """A PE32 i386 DLL, parsed with every offset checked against the file."""

    def __init__(self, data):
        self.d = d = bytes(data)
        if len(d) < 0x40 or d[:2] != b'MZ':
            raise Refused('damaged', 'no MZ header')
        pe = self.u32(0x3C)
        if self.u32(pe) != 0x00004550:
            raise Refused('damaged', 'no PE header')
        fh = pe + 4
        self.machine = self.u16(fh)
        nsec, opt_size, self.characteristics = self.u16(fh + 2), self.u16(fh + 16), self.u16(fh + 18)
        oh = fh + 20
        magic = self.u16(oh)
        if magic == MAGIC_PE32_PLUS or self.machine == MACHINE_AMD64:
            raise Refused('64bit', 'PE32+, machine %#x' % self.machine)
        if self.machine != MACHINE_I386 or magic != MAGIC_PE32:
            raise Refused('not_x86', 'machine %#x, optional header magic %#x' % (self.machine, magic))
        self.entry = self.u32(oh + 16)
        self.base_off = oh + 28
        self.image_base = self.u32(oh + 28)
        self.image_size = self.u32(oh + 56)
        self.headers_size = self.u32(oh + 60)
        ndirs = min(self.u32(oh + 92), 16)
        self.dirs = [(self.u32(oh + 96 + 8 * i), self.u32(oh + 100 + 8 * i)) for i in range(ndirs)]
        self.dirs += [(0, 0)] * (16 - ndirs)
        self.sections = []
        sh = oh + opt_size
        for i in range(nsec):
            o = sh + 40 * i
            name = self.get(o, 8).rstrip(b'\0').decode('latin-1')
            vsize, va, rsize, raw = struct.unpack_from('<IIII', self.get(o + 8, 16))
            s = Section(name, va, vsize, raw, rsize, self.u32(o + 36))
            if s.raw + s.n > len(d):
                raise Refused('damaged', 'section %s runs past the end of the file' % name)
            self.sections.append(s)

    # Reads at file offsets, checked.
    def get(self, off, n):
        if off < 0 or off + n > len(self.d):
            raise Refused('damaged', 'truncated at offset %#x' % off)
        return self.d[off:off + n]

    def u16(self, off):
        return struct.unpack('<H', self.get(off, 2))[0]

    def u32(self, off):
        return struct.unpack('<I', self.get(off, 4))[0]

    # Reads at RVAs: only bytes the file gives the image.
    def off(self, rva, n=1):
        if rva < 0:
            return None
        if rva + n <= self.headers_size and rva + n <= len(self.d):
            return rva
        for s in self.sections:
            if s.va <= rva and rva + n <= s.va + s.n:
                return s.raw + rva - s.va
        return None

    def at(self, rva, n):
        o = self.off(rva, n)
        if o is None:
            raise Refused('damaged', 'RVA %#x is outside its data' % rva)
        return self.d[o:o + n]

    def r32(self, rva):
        return struct.unpack('<I', self.at(rva, 4))[0]

    def r16(self, rva):
        return struct.unpack('<H', self.at(rva, 2))[0]

    def cstr(self, rva, limit=512):
        o = self.off(rva)
        if o is None:
            raise Refused('damaged', 'name at RVA %#x is outside its data' % rva)
        end = self.d.find(b'\0', o, o + limit)
        if end < 0:
            raise Refused('damaged', 'unterminated name at RVA %#x' % rva)
        return self.d[o:end].decode('latin-1')

    def section(self, name):
        found = [s for s in self.sections if s.name == name]
        return found[0] if len(found) == 1 else None

    def in_text(self, rva):
        t = self.section('.text')
        return t is not None and t.va <= rva < t.va + max(t.vsize, t.rsize)

    def imports(self):
        """[(dll, [symbol or '#ordinal'])] in table order."""
        rva, size = self.dirs[DIR_IMPORT]
        out = []
        if not size:
            return out
        for i in range(MAX_IMPORT_DLLS):
            ilt, _, _, name, iat = struct.unpack('<5I', self.at(rva + 20 * i, 20))
            if not name:
                return out
            syms, t = [], ilt or iat
            for j in range(MAX_IMPORT_SYMBOLS):
                v = self.r32(t + 4 * j)
                if not v:
                    break
                syms.append('#%d' % (v & 0xFFFF) if v & 0x80000000 else self.cstr(v + 2))
            out.append((self.cstr(name), syms))
        raise Refused('damaged', 'its import table does not end')

    def exports(self):
        """[(rva, name or None, ordinal)], forwarders left out."""
        rva, size = self.dirs[DIR_EXPORT]
        if not size:
            return []
        ord_base, nfuncs, nnames, funcs, names, ords = struct.unpack('<6I', self.at(rva + 16, 24))
        if nfuncs > MAX_EXPORTS or nnames > MAX_EXPORTS:
            raise Refused('damaged', 'its export table is too large')
        by_index = {}
        for i in range(nnames):
            by_index.setdefault(self.r16(ords + 2 * i), self.cstr(self.r32(names + 4 * i)))
        out = []
        for i in range(nfuncs):
            f = self.r32(funcs + 4 * i)
            if f and not rva <= f < rva + size:
                out.append((f, by_index.get(i), ord_base + i))
        return out

    def relocs(self):
        """[(rva, type, file offset of the entry)] of every base relocation."""
        rva, size = self.dirs[DIR_BASERELOC]
        out = []
        a = rva
        while a + 8 <= rva + size:
            page, n = struct.unpack('<II', self.at(a, 8))
            if n < 8:
                break  # as the runtime: the end
            if a + n > rva + size:
                raise Refused('damaged', 'a relocation block runs past its table')
            o = self.off(a, n)
            if o is None:
                raise Refused('damaged', 'its relocations are outside its data')
            for k in range(8, n - 1, 2):
                e = struct.unpack_from('<H', self.d, o + k)[0]
                out.append((page + (e & 0xFFF), e >> 12, o + k))
            a += n
        return out

    def tls_callbacks(self):
        """The first TLS callback's VA, or 0."""
        rva, size = self.dirs[DIR_TLS]
        if not size:
            return 0
        cb = self.r32(rva + 12)
        return self.r32(cb - self.image_base) if cb else 0

    @property
    def fixed(self):
        """Without relocation information a DLL cannot move: its addresses
        are compiled in with nothing saying where."""
        return not self.dirs[DIR_BASERELOC][1] or bool(self.characteristics & FILE_RELOCS_STRIPPED)


def check(pe):
    """Raises Refused if the DLL cannot be lifted as it is."""
    if not pe.characteristics & FILE_DLL:
        raise Refused('not_dll', 'IMAGE_FILE_DLL is not set')
    if pe.dirs[DIR_CLR][1]:
        raise Refused('dotnet', 'it has a CLR header')
    for s in pe.sections:
        if ascii_lower(s.name) in PACKER_SECTIONS:
            raise Refused('packed', 'section %s: its code only exists once it has unpacked '
                          'itself' % s.name)
    for s in pe.sections:
        if s.chars & SCN_WRITE and s.chars & (SCN_EXECUTE | SCN_CODE):
            raise Refused('packed', 'section %s is both writable and executable' % s.name)
    if not pe.section('.text'):
        raise Refused('unsupported', 'no single .text section')
    for s in pe.sections:
        if s.name != '.text' and s.chars & (SCN_EXECUTE | SCN_CODE):
            raise Refused('unsupported', 'code outside .text, in section %s' % s.name)
    if pe.entry and not pe.in_text(pe.entry):
        raise Refused('unsupported', 'entry point RVA %#x is outside .text' % pe.entry)
    if pe.tls_callbacks():
        raise Refused('tls_callbacks', 'TLS callbacks, which the runtime does not run')
    pe.imports()
    pe.exports()
    table, size = pe.dirs[DIR_BASERELOC]
    for rva, kind, _ in pe.relocs():
        if kind not in (REL_ABSOLUTE, REL_HIGHLOW):
            raise Refused('unsupported', 'a relocation of type %d at RVA %#x' % (kind, rva))
        if kind == REL_HIGHLOW and pe.off(rva, 4) is None:
            raise Refused('damaged', 'a relocation at RVA %#x falls outside the data in '
                          'its file' % rva)
        # Moving the DLL would change the relocation table as it is applied.
        if kind == REL_HIGHLOW and rva < table + size and table < rva + 4:
            raise Refused('damaged', 'a relocation at RVA %#x is inside the relocation '
                          'table' % rva)


def shown(guest):
    """A name below the game folder as the player sees it: '/' separators."""
    return guest.replace('\\', '/')


class Module:
    def __init__(self, guest, path, data, asi):
        self.guest = guest      # below the game folder, '\\' separators
        self.path = path
        self.sha256 = hashlib.sha256(data).hexdigest()
        self.asi = asi
        self.name = normalise_dll(guest)
        self.pe = None
        self.why = None         # left out: why (WHY), its code and the detail
        self.code = None
        self.detail = ''
        self.deps = []          # Modules it imports from
        self.patch = None
        self.base = None

    def key(self):
        return (ascii_lower(self.guest), self.guest)

    def leave_out(self, refused):
        self.why, self.code, self.detail = refused.why, refused.code, refused.detail


def provided_dlls(runtime, port_cmake):
    """The DLLs whose imports the game's HLE answers: those with handlers
    (HLE, HLE64 and HLE_NAMED, for 32-bit games all three) in the sources of
    the runtime libraries the port links to the game (its CMakeLists.txt)
    and of the libraries those link, by x86recomp's CMakeLists.txt."""
    cmake = (Path(runtime) / 'CMakeLists.txt').read_text()
    sources, links = {}, {}
    for lib, body in re.findall(r'add_library\((recomp_\w+)\s+SHARED\s+([^)]*)\)', cmake):
        sources.setdefault(lib, []).extend(re.findall(r'src/\S+\.(?:cpp|mm)', body))
    for lib, body in re.findall(r'target_link_libraries\((recomp_\w+)\s+([^)]*)\)', cmake):
        links.setdefault(lib, set()).update(re.findall(r'\brecomp_\w+', body))
    want = set()
    for body in re.findall(r'target_link_libraries\(gtaiv\s+([^)]*)\)',
                           Path(port_cmake).read_text()):
        want.update(re.findall(r'\brecomp_\w+', body))
    todo = list(want)
    while todo:
        for dep in links.get(todo.pop(), ()):
            if dep not in want:
                want.add(dep)
                todo.append(dep)
    found = set()
    for lib in sorted(want):
        for rel in sources.get(lib, ()):
            text = (Path(runtime) / rel).read_text(errors='replace')
            for m in re.finditer(r'\bHLE(?:64|_NAMED)?\(\s*"([^"]+)"', text):
                found.add(normalise_dll(m.group(1)))
    return found


def listing(folder):
    """The regular files of a folder: {lower-case name: Path}, the first of
    names differing only in case."""
    out = {}
    try:
        entries = sorted(os.listdir(folder))
    except OSError:
        return out
    for n in entries:
        p = Path(folder) / n
        if p.is_file():
            out.setdefault(ascii_lower(n), p)
    return out


def find_asi(game):
    """[(guest name, Path)] of the .asi files ASI loaders load."""
    out = []
    dirs = [('', Path(game))]
    for n in sorted(os.listdir(game)):
        if ascii_lower(n) in ('scripts', 'plugins') and (Path(game) / n).is_dir():
            dirs.append((n + '\\', Path(game) / n))
    for prefix, folder in dirs:
        for lower, p in sorted(listing(folder).items()):
            if lower.endswith('.asi'):
                out.append((prefix + p.name, p))
    return out


def load(guest, path, asi):
    try:
        data = path.read_bytes()
    except OSError as e:
        m = Module(guest, path, b'', asi)
        m.leave_out(Refused('unreadable', e.strerror or str(e)))
        return m
    m = Module(guest, path, data, asi)
    for part, instead in ENGINE_MODS:
        if part in ascii_lower(path.name):
            m.why, m.code = ENGINE_MOD_WHY % instead, 'engine_mod'
            return m
    try:
        m.pe = Pe(data)
        check(m.pe)
    except Refused as e:
        m.leave_out(e)
    return m


def gather(game, provided):
    """Every .asi and the DLLs they need, as Modules, sorted."""
    game = Path(game)
    root = listing(game)
    by_path = {}
    work = []
    for guest, p in find_asi(game):
        m = load(guest, p, True)
        by_path[p] = m
        work.append(m)
    while work:
        m = work.pop(0)
        if m.why:
            continue
        for dll, _ in m.pe.imports():   # read once already by check()
            n = normalise_dll(dll)
            if n in provided:
                continue
            p = root.get(n) or listing(m.path.parent).get(n)
            if p is None:
                m.leave_out(Refused('missing_dll', 'imports %s, which neither the game folder '
                                    'nor the port provides' % dll, dll=dll))
                break
            dep = by_path.get(p)
            if dep is None:
                rel = p.relative_to(game)
                dep = by_path[p] = load('\\'.join(rel.parts), p, False)
                work.append(dep)
            if dep not in m.deps:
                m.deps.append(dep)
    mods = sorted(by_path.values(), key=Module.key)
    settle(mods)
    return mods


def settle(mods):
    """Leaves out every DLL that needs one left out, and the DLLs no mod
    loaded needs, until none changes. Each step that leaves a mod out ends
    with it."""
    changed = True
    while changed:
        changed = False
        for m in mods:
            if m.why:
                continue
            for d in m.deps:
                if d.why:
                    m.leave_out(Refused('needs_left_out', '%s: %s' % (shown(d.guest), d.code),
                                        dll=shown(d.guest)))
                    changed = True
                    break
        for m in mods:
            if m.why or m.asi:
                continue
            if not any(not o.why and m in o.deps for o in mods):
                m.leave_out(Refused('unused'))
                changed = True


def unique_names(mods):
    """The runtime knows a DLL by its file name: one per name."""
    first = {}
    for m in mods:
        if m.why:
            continue
        if m.name in first:
            m.leave_out(Refused('duplicate', 'the runtime knows a DLL by its file name',
                                other=shown(first[m.name].guest)))
        else:
            first[m.name] = m
    settle(mods)


def pick_patches(mods, patches):
    for m in mods:
        if m.why:
            continue
        patch = patches.get(m.sha256)
        if patch:
            by = [d for d in m.deps if d.name == patch.by]
            if by and by[0].sha256 == patch.by_sha256:
                m.patch = (patch, by[0])
                continue
        for d in m.deps:
            if d.name in RUNTIME_PATCHERS:
                m.leave_out(Refused('unknown_patch', 'SHA-256 %s with %s %s' % (
                    m.sha256, d.name, d.sha256), by=shown(d.guest)))
                break
    settle(mods)


def overlaps(lo, hi, ranges):
    for a, b in ranges:
        if lo < b and a < hi:
            return b
    return None


def place(base, span, taken):
    """The end of what [base, base + span) overlaps, or None if it is free."""
    if base % GRANULE or base < ARENA_LO or base + span > ARENA_HI:
        return base + GRANULE
    return overlaps(base, base + span, list(RESERVED) + taken)


def assign_bases(mods):
    """Bases for the modules not left out: those that cannot move first (at
    their preferred base), then the others, each at its preferred base if
    free, else the first free one above it, else below it. Again until
    leaving one out leaves out no other, so that the room of those left out
    goes to the others."""
    while True:
        place_all(mods)
        before = [m.why for m in mods]
        settle(mods)
        if [m.why for m in mods] == before:
            return


def place_all(mods):
    taken = []
    live = [m for m in mods if not m.why]
    fixed = [m for m in live if m.pe.fixed]
    for m in live:
        m.base = None
    for m in fixed:
        span = align_up(m.pe.image_size, GRANULE)
        base = m.pe.image_base
        if base % GRANULE or base < ARENA_LO:
            m.leave_out(Refused('bad_base', 'no relocations, and its base %#010x is not a DLL '
                                'base (64 KiB aligned, from %#x)' % (base, ARENA_LO)))
            continue
        if place(base, span, taken) is not None:
            m.leave_out(Refused('cannot_move', 'no relocations, and its base %#010x is taken by '
                                'the game, the runtime or another mod' % base))
            continue
        m.base = base
        taken.append((base, base + span))
    for m in live:
        if m in fixed or m.why:
            continue
        span = align_up(m.pe.image_size, GRANULE)
        want = m.pe.image_base
        base = None
        for start, stop in ((want, ARENA_HI), (ARENA_LO, want)):
            b = align_up(max(start, ARENA_LO), GRANULE)
            # Bases from `start` up to `stop` (the image may reach past
            # `stop`), as long as the image ends below ARENA_HI.
            while b + span <= min(stop + span, ARENA_HI):
                end = place(b, span, taken)
                if end is None:
                    base = b
                    break
                b = align_up(max(end, b + GRANULE), GRANULE)
            if base is not None:
                break
        if base is None:
            m.leave_out(Refused('no_room', 'no free %#x bytes between %#x and %#x' % (
                span, ARENA_LO, ARENA_HI)))
            continue
        m.base = base
        taken.append((base, base + span))


def rebase(pe, base):
    """The file with its relocations applied for `base` and ImageBase set."""
    out = bytearray(pe.d)
    delta = (base - pe.image_base) & 0xFFFFFFFF
    if delta:
        for rva, kind, _ in pe.relocs():
            if kind == REL_HIGHLOW:
                o = pe.off(rva, 4)
                v = struct.unpack_from('<I', out, o)[0]
                struct.pack_into('<I', out, o, (v + delta) & 0xFFFFFFFF)
    struct.pack_into('<I', out, pe.base_off, base)
    return out


def apply_patch(m, data):
    """Makes the run-time rewrites of m's code (m.patch) in its rebased
    file. Relocations of dwords that no longer hold addresses in m are
    dropped (made IMAGE_REL_BASED_ABSOLUTE)."""
    patch, by = m.patch
    pe = Pe(data)
    relocs = {rva: off for rva, kind, off in pe.relocs() if kind == REL_HIGHLOW}

    def value(where):
        kind, v = where
        return {'self': m.base + v, 'by': by.base + v, 'abs': v}[kind] & 0xFFFFFFFF

    for e in patch.edits:
        o = pe.off(e.rva, 4)
        if o is None or struct.unpack_from('<I', data, o)[0] != value(e.old):
            raise Refused('unknown_patch', 'its code is not what %s expects at RVA %#x'
                          % (patch.what, e.rva), by=shown(by.guest))
        if (e.old[0] == 'self') != (e.rva in relocs):
            raise Refused('unknown_patch', 'its relocations are not what %s expects at RVA %#x'
                          % (patch.what, e.rva), by=shown(by.guest))
        struct.pack_into('<I', data, o, value(e.new))
        if e.rva in relocs and e.new[0] != 'self':
            r = relocs[e.rva]
            struct.pack_into('<H', data, r, struct.unpack_from('<H', data, r)[0] & 0x0FFF)


# The switches through a table of code addresses, `[index*4 + table]` with
# no base register: SIB scale 4, base 101 (disp32), any index but esp.
TABLE_SIB = {0x85 | (i << 3) for i in range(8) if i != 4}
# Where table_jumps' forms may start (a lookahead: they may overlap).
TABLE_JUMP = re.compile(b'(?=(?:\\xff\\x24|\\x8b[%s])[%s])' % (
    b''.join(re.escape(bytes([0x04 | r << 3])) for r in range(8)),
    b''.join(re.escape(bytes([v])) for v in sorted(TABLE_SIB))), re.S)


def table_jumps(raw):
    """[(offset of the jmp, offset of the table's disp32)] in `raw` (code),
    of the two forms compilers give a switch:
      jmp dword ptr [r*4 + table]       FF 24 SIB disp32
      mov r32, dword ptr [i*4 + table]  8B ModRM(00 r32 100) SIB disp32
      jmp r32                           FF E0+r32, right after it."""
    out = []
    for m in TABLE_JUMP.finditer(raw):
        i = m.start()
        if i + 7 > len(raw):
            break
        if raw[i] == 0xFF:
            out.append((i, i + 3))
        elif (raw[i] == 0x8B and raw[i + 1] & 0xC7 == 0x04 and i + 9 <= len(raw)
              and raw[i + 7] == 0xFF and raw[i + 8] == 0xE0 | (raw[i + 1] >> 3 & 7)):
            out.append((i + 7, i + 3))
    return out


def jump_tables(pe):
    """{jmp VA: [target VAs]} of the switch tables (table_jumps). The
    lifter turns a listed table into a switch whose other values are fatal
    (BadJump), so a table must not miss an entry, while one too many is
    only a case never taken.

    An entry is a dword pointing into .text: a relocated one, or in a DLL
    without relocations (fixed at its base), one in .text or .rdata. A
    table address counts when the code's disp32 is relocated, or in a fixed
    DLL when it is in .text or .rdata. The table is the run of entries
    around that address, bounded on each side by the first dword that is
    not one. The run reaches back before the address (memmove indexes its
    tables from their end, negative indexes). When the address itself holds
    no entry, it is the run just before it (an address one past the table's
    end) and the run just after it (`[r*4 + table - 4]`, indexes from 1),
    both when there are both: which one the code reads cannot be told."""
    text = pe.section('.text')
    relocs = {rva for rva, kind, _ in pe.relocs() if kind == REL_HIGHLOW}
    data = [s for s in (text, pe.section('.rdata')) if s is not None]

    def located(rva):
        if pe.fixed:
            return any(s.va <= rva and rva + 4 <= s.va + s.n for s in data)
        return rva in relocs

    def entry(a):
        return located(a) and pe.off(a, 4) is not None and pe.in_text(pe.r32(a) - pe.image_base)

    def run(start, step):
        out = []
        while entry(start) and len(out) < MAX_TABLE_RUN:
            out.append(start)
            start += step
        return out

    raw = pe.d[text.raw:text.raw + text.n]
    out = {}
    for jmp, disp in table_jumps(raw):
        address = struct.unpack_from('<I', raw, disp)[0]
        at = (address - pe.image_base) & 0xFFFFFFFF
        if not pe.fixed and text.va + disp not in relocs:
            continue
        if entry(at):
            run_at = run(at - 4, -4)[::-1] + run(at, 4)
        else:
            run_at = run(at - 4, -4)[::-1] + run(at + 4, 4)
        if not run_at:
            continue
        targets = []
        for a in run_at:
            if pe.r32(a) not in targets:
                targets.append(pe.r32(a))
        out[pe.image_base + text.va + jmp] = targets
    return out


def symbol_name(name, ordinal):
    """A name the lifter can put in a // comment."""
    if not name:
        return '#%d' % ordinal
    return ''.join(c if ' ' <= c <= '~' and c != '\\' else '_' for c in name)


def lifter_inputs(pe):
    """functions.tsv, exports.tsv and jumptables.tsv for the prepared DLL."""
    base = pe.image_base
    funcs = ['entry\tmin\tmax\tchunks\tthunk\tnoreturn\tcallconv\tname']
    if pe.entry:
        va = base + pe.entry
        funcs.append('%08X\t%08X\t%08X\t1\t0\t0\tunknown\tFUN_%08X' % (va, va, va, va))
    exps = ['va\tkind\tmangled\tdemangled']
    for rva, name, ordinal in sorted(pe.exports(), key=lambda e: (e[0], e[2])):
        n = symbol_name(name, ordinal)
        exps.append('%08X\t%s\t%s\t%s' % (base + rva, 'func' if pe.in_text(rva) else 'data', n, n))
    tables = ['jmp\ttargets']
    for jmp, targets in sorted(jump_tables(pe).items()):
        tables.append('%08X\t%s' % (jmp, ','.join('%08X' % t for t in targets)))
    return {name: ('\n'.join(lines) + '\n').encode()
            for name, lines in (('functions.tsv', funcs), ('exports.tsv', exps),
                                ('jumptables.tsv', tables))}


def folder_names(mods):
    """A folder (and lifter module) name per prepared DLL: its file name's
    stem in lower case letters, digits and '_', unique."""
    used, out = set(), {}
    for m in mods:
        stem = re.sub(r'[^a-z0-9]+', '_', ascii_lower(Path(m.guest.split('\\')[-1]).stem))
        stem = stem.strip('_') or 'mod'
        name, n = stem, 2
        while name in used:
            name, n = '%s_%d' % (stem, n), n + 1
        used.add(name)
        out[m] = name
    return out


def c_string(s):
    """s as a C++ string literal of its UTF-8 bytes: printable ASCII as it
    is (a backslash and a quote escaped), every other byte in octal."""
    out = []
    for b in s.encode('utf-8'):
        if chr(b) in '\\"':
            out.append('\\' + chr(b))
        elif 0x20 <= b < 0x7F:
            out.append(chr(b))
        else:
            out.append('\\%03o' % b)
    return '"' + ''.join(out) + '"'


def list_unit(manifest):
    """lifted_dlls.inc: a row of code_mods::Mod (src/code_mods.h) per
    prepared module, in the manifest's order."""
    lines = ['// Generated by tools/code_mods.py from manifest.json. Do not edit.',
             '// The mods lifted with the game, as src/code_mods.cpp lists them.']
    for e in manifest['modules']:
        lines.append('{%s, 0x%08Xu, %s, %s, %s},' % (
            c_string(e['name']), e['base'], c_string(e['file']), c_string(e['sha256']),
            'true' if e['auto_load'] else 'false'))
    return ('\n'.join(lines) + '\n').encode()


def lifter_modules(manifest):
    """modules.tsv: a line per prepared module, `file`, `symbols` and the
    base in hex, tab-separated, for recomp_lift's --module, --symbols and
    --base (tools/lift.sh). Empty when none was prepared."""
    return ''.join('%s\t%s\t%08X\n' % (e['file'], e['symbols'], e['base'])
                   for e in manifest['modules']).encode()


def make_files(mods):
    """{Module: (prepared file, lifter inputs)} for the modules not left
    out, made in memory: one that cannot be made is left out (and those
    that need it) before anything is written."""
    made = {}
    for m in mods:
        if m.why:
            continue
        try:
            data = rebase(m.pe, m.base)
            if m.patch:
                apply_patch(m, data)
            data = bytes(data)
            made[m] = (data, lifter_inputs(Pe(data)))
        except Refused as e:
            m.leave_out(e)
    settle(mods)
    return {m: files for m, files in made.items() if not m.why}


def prepare(game, out, provided, patches=None):
    """Prepares the mods of `game` into `out` (new or empty). Returns the
    manifest."""
    patches = KNOWN_PATCHES if patches is None else patches
    out = Path(out)
    if out.exists() and any(out.iterdir()):
        raise OutNotEmpty('%s is not empty' % out)
    mods = gather(game, provided)
    unique_names(mods)
    pick_patches(mods, patches)
    assign_bases(mods)
    made = make_files(mods)
    live = [m for m in mods if not m.why]
    names = folder_names(live)
    out.mkdir(parents=True, exist_ok=True)
    manifest = {'modules': [], 'left_out': []}
    for m in live:
        folder = out / names[m]
        folder.mkdir()
        file_name = names[m] + ascii_lower(Path(m.guest.split('\\')[-1]).suffix)
        data, inputs = made[m]
        (folder / file_name).write_bytes(data)
        for name, text in inputs.items():
            (folder / name).write_bytes(text)
        manifest['modules'].append({
            'name': m.guest,
            'file': names[m] + '/' + file_name,
            'symbols': names[m],
            'base': m.base,
            'sha256': hashlib.sha256(data).hexdigest(),
            'source_sha256': m.sha256,
            'auto_load': m.asi,
        })
    for m in mods:
        if m.why:
            manifest['left_out'].append({'name': m.guest, 'code': m.code, 'why': m.why,
                                         'detail': m.detail})
    (out / 'manifest.json').write_bytes((json.dumps(manifest, indent=2) + '\n').encode())
    (out / 'lifted_dlls.inc').write_bytes(list_unit(manifest))
    (out / 'modules.tsv').write_bytes(lifter_modules(manifest))
    return manifest


def report(manifest):
    """What the player is told: a line naming the mods prepared (none: no
    line), then a line per mod left out with why."""
    lines = []
    if manifest['modules']:
        lines.append('Code mods: ' + ', '.join(shown(e['name']) for e in manifest['modules']))
    for e in manifest['left_out']:
        lines.append('Left out: %s \u2014 %s' % (shown(e['name']), e['why']))
    return lines


def details(manifest):
    """The log's lines under the report: each module's base, and the code
    and detail of each one left out."""
    lines = ['  %s: at %#010x' % (shown(e['name']), e['base']) for e in manifest['modules']]
    for e in manifest['left_out']:
        lines.append('  %s: %s' % (shown(e['name']), ': '.join(filter(None, (e['code'], e['detail'])))))
    return lines


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__.split('\n\n')[0])
    ap.add_argument('game', nargs='?')
    ap.add_argument('out', nargs='?')
    repo = Path(__file__).resolve().parents[1]
    ap.add_argument('--runtime', default=str(repo / 'vendor' / 'x86recomp'))
    ap.add_argument('--provided')
    ap.add_argument('--list-provided', action='store_true')
    a = ap.parse_args(argv)
    if a.list_provided != (a.game is None or a.out is None) or (a.list_provided and a.provided):
        ap.error('give GAME_DIR and OUT_DIR, or --list-provided alone')
    if a.provided:
        try:
            provided = {normalise_dll(n) for n in Path(a.provided).read_text().split()}
        except (OSError, UnicodeDecodeError) as e:
            raise SystemExit('cannot read the list of the DLLs the port provides, %s: %s'
                             % (a.provided, getattr(e, 'strerror', None) or e))
        if 'kernel32.dll' not in provided:
            raise SystemExit('%s is damaged: it does not list the DLLs the port provides '
                             '(no kernel32.dll)' % a.provided)
    else:
        try:
            provided = provided_dlls(a.runtime, repo / 'CMakeLists.txt')
        except OSError:
            provided = set()
        if 'kernel32.dll' not in provided:
            raise SystemExit('%s does not hold the x86recomp runtime the game is built with '
                             '(no DLL handlers found): the runtime is missing or incomplete'
                             % a.runtime)
    if a.list_provided:
        sys.stdout.write(''.join(n + '\n' for n in sorted(provided)))
        return 0
    try:
        manifest = prepare(a.game, a.out, provided)
    except OutNotEmpty as e:
        raise SystemExit(str(e))
    for line in report(manifest) + details(manifest):
        print(line)
    return 0


if __name__ == '__main__':
    sys.exit(main())
