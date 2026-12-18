"""PE32 i386 DLLs made to order, for the tests and checks of the code mods
(tools/code_mods.py)."""
import struct

# The DLLs the tests take as the port's own.
PROVIDED = {'kernel32.dll', 'user32.dll', 'd3d9.dll', 'dinput8.dll', 'xlive.dll'}
BASE = 0x10000000
TEXT, RDATA, DATA = 0x1000, 0x4000, 0x8000


def align(v, a):
    return (v + a - 1) // a * a


def build(base=BASE, text=b'\xc3', rdata=b'', data=b'', relocs=(), imports=(), exports=(),
          entry=TEXT, dll=True, reloc_section=True, tls_callback=None, tls=False, clr=False,
          text_name='.text', text_chars=0x60000020, extra=(), reloc_kind=3):
    """A PE32 i386 DLL: .text at RVA 0x1000, .rdata at 0x4000, .data at
    0x8000, `extra` sections [(name, chars, bytes)] after, then .reloc
    (HIGHLOW at `relocs`, RVAs). imports: [(dll, [names])]; exports:
    [(name, rva)]. The import, export, TLS and CLR tables go into .rdata
    after `rdata`."""
    rd = bytearray(rdata)
    rd += b'\0' * (align(len(rd), 16) - len(rd))
    dirs = [(0, 0)] * 16

    def put(blob):
        at = RDATA + len(rd)
        rd.extend(blob)
        rd.extend(b'\0' * (align(len(rd), 4) - len(rd)))
        return at

    if exports:
        names = sorted(exports)
        name_rvas = [put(n.encode() + b'\0') for n, _ in names]
        dll_name = put(b'test.dll\0')
        funcs = put(b''.join(struct.pack('<I', r) for _, r in names))
        name_ptrs = put(b''.join(struct.pack('<I', r) for r in name_rvas))
        ords = put(b''.join(struct.pack('<H', i) for i in range(len(names))) + b'\0\0')
        d = struct.pack('<IIHHIIIIIII', 0, 0, 0, 0, dll_name, 1, len(names), len(names),
                        funcs, name_ptrs, ords)
        dirs[0] = (put(d), 40)
    if imports:
        blocks = []
        for lib, syms in imports:
            hints = [put(b'\0\0' + s.encode() + b'\0') for s in syms]
            ilt = put(b''.join(struct.pack('<I', h) for h in hints) + b'\0' * 4)
            iat = put(b''.join(struct.pack('<I', h) for h in hints) + b'\0' * 4)
            blocks.append((ilt, put(lib.encode() + b'\0'), iat))
        desc = b''.join(struct.pack('<5I', ilt, 0, 0, n, iat) for ilt, n, iat in blocks)
        dirs[1] = (put(desc + b'\0' * 20), 20 * (len(blocks) + 1))
    if tls or tls_callback is not None:
        cbs = put(struct.pack('<II', base + tls_callback if tls_callback is not None else 0, 0))
        index = put(b'\0' * 4)
        d = struct.pack('<6I', base + DATA, base + DATA + 4, base + index, base + cbs, 0, 0)
        dirs[9] = (put(d), 24)
    if clr:
        dirs[14] = (put(struct.pack('<I', 72) + b'\0' * 68), 72)

    sections = [(text_name, TEXT, bytes(text), text_chars),
                ('.rdata', RDATA, bytes(rd), 0x40000040),
                ('.data', DATA, bytes(data) or b'\0' * 16, 0xC0000040)]
    va = 0x9000
    for name, chars, blob in extra:
        sections.append((name, va, blob, chars))
        va += align(len(blob) or 1, 0x1000)
    if reloc_section:
        pages = {}
        for r in sorted(relocs):
            pages.setdefault(r & ~0xFFF, []).append(r & 0xFFF)
        # With no relocation, a block holding only padding: a table, empty.
        blob = b'' if pages else struct.pack('<IIHH', TEXT, 12, 0, 0)
        for page, offs in sorted(pages.items()):
            ents = [(reloc_kind << 12) | o for o in offs]
            if len(ents) % 2:
                ents.append(0)
            blob += struct.pack('<II', page, 8 + 2 * len(ents)) + b''.join(
                struct.pack('<H', e) for e in ents)
        if blob:
            dirs[5] = (va, len(blob))
            sections.append(('.reloc', va, blob, 0x42000040))
            va += align(len(blob), 0x1000)
    image_size = va

    headers = 0x400
    raw = headers
    table = b''
    body = b''
    for name, sva, blob, chars in sections:
        rsize = align(len(blob), 0x200)
        table += struct.pack('<8sIIIIIIHHI', name.encode(), len(blob), sva, rsize, raw,
                             0, 0, 0, 0, chars)
        body += blob + b'\0' * (rsize - len(blob))
        raw += rsize
    fh = struct.pack('<HHIIIHH', 0x14C, len(sections), 0, 0, 0, 224,
                     0x2102 if dll else 0x0102)
    opt = struct.pack('<HBBIIIIIIIIIHHHHHHIIIIHHIIIIII', 0x10B, 14, 0, 0, 0, 0, entry, TEXT,
                      RDATA, base, 0x1000, 0x200, 5, 1, 0, 0, 5, 1, 0, image_size, headers, 0,
                      2, 0x140, 0x100000, 0x1000, 0x100000, 0x1000, 0, 16)
    opt += b''.join(struct.pack('<II', *d) for d in dirs)
    hdr = bytearray(b'MZ' + b'\0' * 0x3A + struct.pack('<I', 0x40))
    hdr += b'PE\0\0' + fh + opt + table
    hdr += b'\0' * (headers - len(hdr))
    return bytes(hdr) + body


def plain_asi(**kw):
    """build(), importing KERNEL32.dll's Sleep unless `imports` says otherwise."""
    kw.setdefault('imports', [('KERNEL32.dll', ['Sleep'])])
    return build(**kw)
