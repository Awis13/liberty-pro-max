"""Private, reproducible S1 launch on macOS. No installation or Launch Services."""
import hashlib
import json
import os
from pathlib import Path
import plistlib
import pwd
import re
import shutil
import stat
import subprocess as sp

HERE = Path(__file__).resolve().parent
REPO = HERE.parents[1]
BUILD = REPO / 'out/build/release'
RESULTS = REPO.parent / 'results'
GAME = REPO.parent / 'GTAIV'
HOME = Path(pwd.getpwuid(os.getuid()).pw_dir)
LIB = HOME / 'Library'
SAVES = LIB / 'Application Support/gtaiv'
DOMAIN = 'io.github.awis13.liberty-pro-max'
BENCH = 'io.github.wroblewski476.neo.bench'
NAME = 'Liberty Neo Bench'
SHOT_COUNTS = dict(drive=3, sprint=3, crossing=15, static=19, follow=9, occlusion=15,
                   camera=16, animation=9, hud=12, reference=3, night=10, joints=10,
                   glass=12, lod=24, interface=10)
SAFE = {'GTAIV_HIDDEN': '1', 'GTAIV_BACKGROUND': '1', 'GTAIV_FULLSCREEN': 'window',
        'RECOMP_AUDIO_MUTE': '1', 'GTAIV_SAVE_SYNC': '0'}
BASE = {'PATH': '/usr/bin:/bin:/usr/sbin:/sbin', 'LC_ALL': 'C'}


def require(ok, message):
    if not ok:
        raise RuntimeError(message)


def command(*args, **kw):
    return sp.check_output(args, **kw).decode().strip()


def write_json(path, data):
    path.write_text(json.dumps(data, indent=2, allow_nan=False, sort_keys=True) + '\n')


def sha(path):
    h = hashlib.sha256()
    with path.open('rb') as f:
        for chunk in iter(lambda: f.read(1024 ** 2), b''):
            h.update(chunk)
    return h.hexdigest()


def check_games(ours=None):
    # Reject every gtaiv other than the exact live child we own (even
    # another benchmark, including one run from a different checkout).
    result = sp.run(['/usr/bin/pgrep', '-x', 'gtaiv'], stdout=sp.PIPE, text=True)
    require(result.returncode in (0, 1), 'cannot check for gtaiv')
    other = {int(p) for p in result.stdout.split()} - {ours}
    require(not other, f'another gtaiv is running: {sorted(other)}')


def preferences():
    raw = sp.check_output(['/usr/bin/defaults', 'export', DOMAIN, '-'], env=BASE)
    return plistlib.dumps(plistlib.loads(raw), sort_keys=True)


def snapshot():
    """lstat the complete protected trees, never follow a link during recursion."""
    data = {}
    def visit(path):
        st = path.lstat()
        data[str(path)] = [st.st_mtime_ns, st.st_size, st.st_ino,
                           os.readlink(path) if stat.S_ISLNK(st.st_mode) else None]
        if stat.S_ISDIR(st.st_mode):
            for entry in path.iterdir():
                visit(entry)

    for path in (HOME / 'Applications/Liberty Pro Max.app', Path('/Applications/Liberty Pro Max.app'),
                 SAVES, LIB / 'Caches/x86recomp'):
        if os.path.lexists(path):
            visit(path)
        else:
            data[str(path)] = None
    for directory, pattern in ((LIB / 'Logs', r'gtaiv.*\.log'),
                               (LIB / 'Preferences', re.escape(DOMAIN) + r'.*'),
                               (LIB / 'Preferences/ByHost', re.escape(DOMAIN) + r'.*')):
        if directory.is_dir():
            for path in directory.iterdir():
                if re.fullmatch(pattern, path.name):
                    visit(path)
    data['defaults_sha256'] = hashlib.sha256(preferences()).hexdigest()
    return data


def verify_snapshot(folder, before):
    after = snapshot()
    write_json(folder / 'after.json', after)
    changed = sorted(k for k in before.keys() | after.keys()
                     if k not in before or k not in after or before[k] != after[k])
    result = dict(unchanged=not changed, entries=len(before), changes=changed)
    write_json(folder / 'isolation.json', result)
    print(f'Protected entries checked: {len(before)}, changed: {len(changed)}', flush=True)
    require(not changed, f'protected paths changed: {changed[:5]}')
    return result


def copy_data(dest):
    require(GAME.resolve() == GAME and (GAME / 'GTAIV.exe').is_file(), 'need sibling GTAIV clone')
    require(SAVES.is_dir() and not SAVES.is_symlink(), 'need local saves')
    require(not any(p.is_symlink() for p in SAVES.rglob('*')), 'refusing links in save data')
    target = dest / 'gtaiv'
    shutil.copytree(SAVES, target, ignore=shutil.ignore_patterns('hangs'))
    hashes = {str(p.relative_to(target)): sha(p) for p in target.rglob('*')
              if p.is_file() and (p.name.startswith('SGTA4') or p.name == 'SETTINGS.CFG')}
    require(any('SGTA4' in k for k in hashes), 'no copied save')
    return hashes


def rpaths(binary):
    return re.findall(r'cmd LC_RPATH\s+cmdsize \d+\s+path (.+?) \(offset', command('otool', '-l', binary))


def check_links(binary, libraries, exe, log):
    paths = rpaths(binary)
    deps = command('otool', '-L', binary)
    print(deps, 'LC_RPATH', *paths, sep='\n', file=log)
    local = '@executable_path/../Frameworks' if binary == exe else '@loader_path'
    require(all(p == local for p in paths), f'unexpected rpath: {paths}')
    for line in deps.splitlines()[1:]:
        dep = line.strip().split(' (compatibility')[0]
        name = Path(dep).name
        if name in libraries or name.startswith('librecomp_'):
            require(name in libraries and dep == '@rpath/' + name, f'non-local dependency: {dep}')
            # The first line of a dylib is its own install name.
            if name != binary.name:
                require(paths and paths[0] == local, f'non-local lookup in {binary}')
        else:
            require(dep.startswith(('/System/Library/', '/usr/lib/', '/opt/homebrew/')),
                    f'unexpected dependency: {dep}')


def bundle(folder, work):
    app = work / (NAME + '.app')
    root = app / 'Contents'
    exe = root / 'MacOS/gtaiv'
    fw = root / 'Frameworks'
    exe.parent.mkdir(parents=True)
    fw.mkdir()
    plist = root / 'Info.plist'
    libs = sorted((BUILD / 'x86recomp').glob('*.dylib'))
    require(libs and (BUILD / 'gtaiv').is_file(), 'build the release preset first')
    copies = [(BUILD / 'gtaiv', exe), (REPO / 'macos/Info.plist', plist)]
    copies += [(lib, fw / lib.name) for lib in libs]
    binaries = [fw / lib.name for lib in libs] + [exe]
    with (folder / 'manifest.txt').open('w') as log:
        print('SHA256 build product == fresh copy (before rewriting plist and rpaths)', file=log)
        for src, dst in copies:
            shutil.copy2(src, dst)
            digest = sha(src)
            require(digest == sha(dst), f'mismatched build copy: {src}')
            print(digest, src, '==', dst.relative_to(app), file=log)
        info = plistlib.loads(plist.read_bytes())
        require(info['CFBundleExecutable'] == 'gtaiv' and info['CFBundleIdentifier'] == DOMAIN,
                'unexpected source plist')
        info.update(CFBundleIdentifier=BENCH, CFBundleName=NAME, CFBundleDisplayName=NAME)
        plist.write_bytes(plistlib.dumps(info))
        for binary in binaries:
            old = str(BUILD / 'x86recomp')
            paths = rpaths(binary)
            # External imports are absolute. Homebrew can otherwise precede
            # @loader_path (notably in librecomp_gfx).
            flags = ['-delete_rpath', '/opt/homebrew/lib'] if '/opt/homebrew/lib' in paths else []
            if old in paths:
                flags += ['-delete_rpath', old] if binary == exe else ['-rpath', old, '@loader_path']
            if flags:
                sp.run(['install_name_tool', *flags, binary], check=True, stderr=log)
        print('\nSHA256 unsigned inputs after isolation edits', file=log)
        for path in [plist, *binaries]:
            print(sha(path), path.relative_to(app), file=log)
        sp.run(['codesign', '--force', '--sign', '-', *binaries[:-1]], check=True, stderr=log)
        sp.run(['codesign', '--force', '--sign', '-', app], check=True, stderr=log)
        sp.run(['codesign', '--verify', '--deep', '--strict', app], check=True, stderr=log)
        identity = command('codesign', '-dv', app, stderr=sp.STDOUT)
        require('Identifier=' + BENCH in identity.splitlines(), 'wrong signature identity')
        print(identity, '\nSHA256 signed bundle', file=log)
        for path in sorted(app.rglob('*')):
            if path.is_file():
                print(sha(path), path.relative_to(app), file=log)
        for binary in binaries:
            check_links(binary, {p.name for p in libs}, exe, log)
    return exe


def prepare_env(host, folder, home, work, config, diagnostic, validation, temporal=None, shots=None,
                owners=True, cascade_tile=None, skip_cleared_depth=False, drive=None):
    data = work / 'data'
    tmp = work / 'tmp'
    tmp.mkdir()
    base = dict(BASE, HOME=str(home), CFFIXED_USER_HOME=str(home), XDG_DATA_HOME=str(data),
                TMPDIR=str(tmp) + '/')
    options = json.loads(command(host, 'options', input=preferences(), env=base))
    require(options.get('GTAIV_GFX') == 'metal', 'launcher export failed')
    write_json(folder / 'launcher.json', options)
    # This is the entire allowlist: a clean helper's ApplyOptions output,
    # explicit infrastructure and the benchmark overrides. No caller env.
    # On macOS freopen(GTAIV_LOG) can make stderr fully buffered. The
    # lean run then sees no scene readbacks until exit. Buffer by line
    # in both modes so the same report boundaries are visible live.
    env = {**options, **base, **SAFE, 'STDBUF2': 'L', 'GTAIV_LOG': str(folder / 'game.log'),
           'GTAIV_BENCH': '-421.9,1494,18.9,90,13,1', 'GTAIV_FPS_REPORT': '5',
           'GTAIV_CONTINUE': '1', 'GTAIV_SKIP_INTRO': '1', 'DYLD_PRINT_LIBRARIES': '1'}
    args = ['--no-launcher', '--game-dir', str(GAME)]
    if config == 'b':
        # Keep a saved performance preset out of the control arm.
        env.pop('GTAIV_CASCADE_TILE_LIMIT', None)
        env.pop('GTAIV_SKIP_CLEARED_DEPTH_COPY', None)
        env.update(RECOMP_UPSCALER='metalfx-spatial', RECOMP_RENDER_SCALE='0.88',
                   GTAIV_FPS_LIMIT='60', GTAIV_VSYNC='0')
        args.extend(['--', '-width', '1920', '-height', '1200'])
    if temporal:
        env.update(RECOMP_UPSCALER='metalfx', RECOMP_RENDER_SCALE='0.67',
                   GTAIV_MFX_REACTIVE='1' if temporal in ('mask', 'both', 'full') else '0',
                   GTAIV_OBJECT_MOTION='1' if temporal in ('objects', 'both', 'full') else '0',
                   GTAIV_MFX_SAMPLING='1' if temporal == 'full' else '0')
        if not owners:
            env.update(GTAIV_MOTION_OWNERS='0')
    if drive:
        require(drive in ('day', 'night') and config == 'b' and diagnostic and not validation and not shots,
                'invalid driving configuration')
        env['GTAIV_BENCH_MOTION'] = 'coast'
        if drive == 'night':
            env['GTAIV_BENCH'] = '-421.9,1494,18.9,90,23,4'
    if cascade_tile is not None:
        require(config == 'b' and cascade_tile in (1024, 1536), 'invalid cascade tile limit')
        env['GTAIV_CASCADE_TILE_LIMIT'] = str(cascade_tile)
    if skip_cleared_depth:
        require(config == 'b', 'cannot override user configuration')
        env['GTAIV_SKIP_CLEARED_DEPTH_COPY'] = '1'
    if diagnostic:
        env.update(RECOMP_FRAME_LOG=str(folder / 'frames.log'), GTAIV_HITCH='50',
                   GTAIV_PERF='1', GTAIV_LOAD_LOG='1')
    if validation:
        env.update(MTL_DEBUG_LAYER='1', MTL_DEBUG_LAYER_ERROR_MODE='nslog')
    if shots:
        require(shots in SHOT_COUNTS and not diagnostic and validation and temporal == 'full',
                'invalid screenshot configuration')
        env.update(GTAIV_BENCH_MOTION=shots, GTAIV_SHOT_MOTION='1', GTAIV_SHOT_SCENE='1', GTAIV_FPS_LIMIT='30',
                   GTAIV_FPS_REPORT='0', GTAIV_MOTION_BLUR='0', GTAIV_DEPTH_OF_FIELD='0')
        if shots == 'reference':
            env.update(GTAIV_SHOT_REFERENCE='1', GTAIV_FPS_LIMIT='60')
        if shots in ('crossing', 'occlusion', 'static', 'hud', 'camera', 'glass', 'interface'):
            env.update(GTAIV_BENCH='-421.9,1492.8,18.9,0,13,1')
        if shots == 'night':
            env.update(GTAIV_BENCH='-421.9,1494,18.9,90,23,4')
        if shots == 'interface':
            env.update(GTAIV_INPUT_LIVE=str(folder / 'pad.txt'))
        if shots in ('lod', 'glass'):
            env.update(GTAIV_SHOT_OWNERS='1')
        if shots in ('sprint', 'animation', 'joints'):
            env.update(GTAIV_BENCH='557.1,293.4,8.9,157,14,0', GTAIV_TEST_PAD='1', GTAIV_ALWAYS_RUN='1',
                       GTAIV_INPUT_LIVE=str(folder / 'pad.txt'))
    (folder / 'env.txt').write_text(''.join(f'{k}={env[k]}\n' for k in sorted(env)))
    return env, args


def guard(exe, work, folder, home, env):
    app = work / (NAME + '.app')
    info = plistlib.loads((app / 'Contents/Info.plist').read_bytes())
    require(info['CFBundleIdentifier'] == BENCH and exe.resolve() == app / 'Contents/MacOS/gtaiv'
            and work.is_relative_to(folder) and folder.parent == RESULTS
            and RESULTS.resolve() == RESULTS and home.is_relative_to(RESULTS)
            and home.resolve() == home, 'unsafe app or working directory')
    expected = dict(SAFE, GTAIV_LOG=str(folder / 'game.log'), HOME=str(home),
                    CFFIXED_USER_HOME=str(home), XDG_DATA_HOME=str(work / 'data'))
    require(expected.items() <= env.items(), 'isolation override missing')
    check_games()
