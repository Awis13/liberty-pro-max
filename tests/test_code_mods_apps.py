"""The code mods in the apps: cmake/code_mods.cmake (the list's define and the
prepared files copied after the game is built) for the Mac, iPad/iPhone and
Apple TV builds, and tools/ios_bundle.sh carrying them into the signed app.

The builds are CMake projects of the test's own: the game's target is a
stand-in whose compile step writes down the definitions it would compile
with and whose link step makes an empty file, so no compiler or SDK for the
device is needed; the iPad and Apple TV builds take the Mac's SDK under the
device SDK's name, which is what makes CMake lay their app out flat. The
prepared mods are tools/code_mods.py's output for DLLs made by
tests/pe_fixture.py.
"""
import importlib.util
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile
import unittest

ROOT = Path(__file__).resolve().parents[1]
spec = importlib.util.spec_from_file_location('test_code_mods_helpers', ROOT / 'tests/test_code_mods.py')
helpers = importlib.util.module_from_spec(spec)
spec.loader.exec_module(helpers)
spec = importlib.util.spec_from_file_location('pe_fixture', ROOT / 'tests/pe_fixture.py')
dlls = importlib.util.module_from_spec(spec)
spec.loader.exec_module(dlls)

CMAKE = shutil.which('cmake')
NINJA = shutil.which('ninja')
MAC_SDK = (subprocess.run(['xcrun', '--show-sdk-path'], capture_output=True, text=True).stdout.strip()
           if shutil.which('xcrun') else '')

PROJECT = '''cmake_minimum_required(VERSION 3.25)
project(stand_in CXX)
# For an object, the definitions it would be compiled with; an empty file
# for the executable.
set(CMAKE_CXX_COMPILE_OBJECT "<CMAKE_COMMAND> -E echo x <DEFINES> > <OBJECT>")
set(CMAKE_CXX_LINK_EXECUTABLE "<CMAKE_COMMAND> -E touch <TARGET>")
include("{root}/cmake/code_mods.cmake")
add_executable(gtaiv main.cpp code_mods.cpp)
if(CALL)
  gtaiv_code_mods(gtaiv code_mods.cpp "${{MODS_DIR}}" "${{CMAKE_BINARY_DIR}}/Liberty Pro Max.app")
endif()
# (After the call, as in CMakeLists.txt.)
if(CMAKE_SYSTEM_NAME MATCHES "^(iOS|tvOS)$")
  set_target_properties(gtaiv PROPERTIES MACOSX_BUNDLE ON
                        MACOSX_BUNDLE_INFO_PLIST "{root}/port/ios/Info.plist")
endif()
'''

# The device SDK's directory name for each system CMake builds for.
DEVICE_SDK = {'iOS': 'iPhoneOS.sdk', 'tvOS': 'AppleTVOS.sdk'}


def tree(root):
    """{relative path: bytes} of the files below root ({} if it is not there)."""
    root = Path(root)
    return {p.relative_to(root).as_posix(): p.read_bytes()
            for p in sorted(root.rglob('*')) if p.is_file()} if root.is_dir() else {}


@unittest.skipUnless(CMAKE and NINJA, 'no cmake or ninja')
class CMakeCopyTests(unittest.TestCase):
    def setUp(self):
        self.tmp = Path(tempfile.mkdtemp())
        self.addCleanup(shutil.rmtree, self.tmp)
        self.src = self.tmp / 'src'
        self.src.mkdir()
        (self.src / 'CMakeLists.txt').write_text(PROJECT.format(root=ROOT.as_posix()))
        (self.src / 'main.cpp').write_text('')
        (self.src / 'code_mods.cpp').write_text('')
        self.mods = self.tmp / 'generated/mods'

    def prepare(self, with_mods):
        """generated/mods as tools/lift.sh leaves it: tools/code_mods.py's
        output for an .asi needing a DLL beside it (two modules in
        scripts/), or for a game folder whose only .asi is left out (no
        module, so lift.sh would remove it; kept here to show a manifest
        without modules copies nothing)."""
        g = helpers.Game(self)
        if with_mods:
            g.add('scripts/Trainer.asi', dlls.plain_asi(imports=[('helper.dll', ['Go'])]))
            g.add('scripts/helper.dll', dlls.plain_asi(exports=[('Go', dlls.TEXT)]))
        else:
            g.add('FusionFix.asi', dlls.plain_asi())
        if self.mods.exists():
            shutil.rmtree(self.mods)
        m = g.prepare(out=self.mods)
        self.assertEqual(len(m['modules']), 2 if with_mods else 0)
        return m

    def build(self, system, name, call=True):
        """Configures and builds the stand-in for `system` (None: the Mac)
        in build-<name>; returns its folder."""
        b = self.tmp / ('build-' + name)
        args = [CMAKE, '-S', str(self.src), '-B', str(b), '-G', 'Ninja', '-DCMAKE_CXX_COMPILER_WORKS=ON',
                '-DCALL=%s' % ('ON' if call else 'OFF'), '-DMODS_DIR=' + str(self.mods)]
        if system:
            sdk = self.tmp / 'sdk' / DEVICE_SDK[system]
            if not sdk.exists():
                sdk.parent.mkdir(exist_ok=True)
                sdk.symlink_to(MAC_SDK, target_is_directory=True)
            args += ['-DCMAKE_SYSTEM_NAME=' + system, '-DCMAKE_OSX_SYSROOT=' + str(sdk),
                     '-DCMAKE_OSX_ARCHITECTURES=arm64']
        for cmd in (args, [CMAKE, '--build', str(b)]):
            r = subprocess.run(cmd, capture_output=True, text=True)
            self.assertEqual(r.returncode, 0, r.stdout + r.stderr)
        return b

    def defined(self, b):
        """Whether code_mods.cpp is compiled with GTAIV_CODE_MODS in build b
        (its object holds the definitions); main.cpp never is."""
        objects = {p.name: p.read_text().split() for p in b.rglob('*.cpp.o')}
        self.assertEqual(sorted(objects), ['code_mods.cpp.o', 'main.cpp.o'])
        self.assertNotIn('-DGTAIV_CODE_MODS', objects['main.cpp.o'])
        return '-DGTAIV_CODE_MODS' in objects['code_mods.cpp.o']

    def expected(self, m):
        return {e['file']: (self.mods / e['file']).read_bytes() for e in m['modules']}

    def check_device(self, system):
        m = self.prepare(True)
        b = self.build(system, system)
        app = b / 'gtaiv.app'
        # The app is flat: the executable in its own folder, which is the
        # resources folder main.cpp gives code_mods::Folder.
        self.assertTrue((app / 'gtaiv').is_file())
        self.assertEqual(tree(app / 'mods'), self.expected(m))
        self.assertTrue(self.defined(b))
        # Nowhere else: no Mac app, no Contents folder in the device's app.
        self.assertFalse((b / 'Liberty Pro Max.app').exists())
        self.assertFalse((app / 'Contents').exists())
        # Built again without any: the folder goes, and the define.
        self.prepare(False)
        subprocess.run([CMAKE, '--build', str(b)], capture_output=True, check=True)
        self.assertFalse((app / 'mods').exists())
        self.assertFalse(self.defined(b))
        # From scratch without any, the app is what it was before code
        # mods were built into it: the same files, byte for byte, as with
        # gtaiv_code_mods not called at all.
        shutil.rmtree(self.mods)
        without = self.build(system, system + '-without')
        before = self.build(system, system + '-before', call=False)
        self.assertEqual(tree(without / 'gtaiv.app'), tree(before / 'gtaiv.app'))
        self.assertEqual(sorted(tree(without / 'gtaiv.app')), ['Info.plist', 'gtaiv'])
        return app

    @unittest.skipUnless(MAC_SDK, 'no macOS SDK (xcrun)')
    def test_ipad_and_iphone_app_carries_them_in_its_own_folder(self):
        self.check_device('iOS')

    @unittest.skipUnless(MAC_SDK, 'no macOS SDK (xcrun)')
    def test_apple_tv_app_carries_them_in_its_own_folder(self):
        self.check_device('tvOS')

    @unittest.skipUnless(sys.platform == 'darwin', 'the Mac build')
    def test_mac_gets_them_next_to_the_executable_and_in_the_app(self):
        m = self.prepare(True)
        b = self.build(None, 'mac')
        want = self.expected(m)
        self.assertEqual(tree(b / 'mods'), want)
        self.assertEqual(tree(b / 'Liberty Pro Max.app/Contents/Resources/mods'), want)
        self.assertTrue(self.defined(b))
        self.prepare(False)
        subprocess.run([CMAKE, '--build', str(b)], capture_output=True, check=True)
        self.assertFalse((b / 'mods').exists())
        self.assertFalse((b / 'Liberty Pro Max.app/Contents/Resources/mods').exists())
        self.assertFalse(self.defined(b))


STUBS = {
    # The profile's entitlements (no iCloud), as `security cms -D` prints them.
    'security': '''#!/bin/sh
cat <<'EOF'
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict><key>Entitlements</key><dict>
<key>application-identifier</key><string>TEAM123456.io.example.lpm</string>
<key>com.apple.developer.team-identifier</key><string>TEAM123456</string>
</dict></dict></plist>
EOF
''',
    'vtool': '#!/bin/sh\necho "platform $STUB_PLATFORM"\n',
    # Writes down what was signed and, for the app, the files it held then.
    'codesign': '''#!/bin/sh
for a; do last=$a; done
case " $* " in *" --verify "*) exit 0 ;; esac
echo "sign $last" >> "$STUB_LOG"
case $last in *.app) (cd "$last" && find . -type f | sort) > "$STUB_LOG.sealed" ;; esac
''',
    'xcrun': '#!/bin/sh\necho "xcrun $*" >> "$STUB_LOG"\nexit 1\n',
}


class BundleTests(unittest.TestCase):
    """tools/ios_bundle.sh in a copy of the repository's layout, on a build
    folder holding gtaiv.app as the iPad build makes it, with the signing
    tools stubbed (no icons, no device: nothing is installed)."""

    def setUp(self):
        self.tmp = Path(tempfile.mkdtemp())
        self.addCleanup(shutil.rmtree, self.tmp)
        repo = self.tmp / 'repo'
        (repo / 'tools').mkdir(parents=True)
        shutil.copy(ROOT / 'tools/ios_bundle.sh', repo / 'tools/ios_bundle.sh')
        shutil.copytree(ROOT / 'port/ios', repo / 'port/ios')
        self.script = repo / 'tools/ios_bundle.sh'
        stubs = self.tmp / 'stubs'
        stubs.mkdir()
        for name, text in STUBS.items():
            (stubs / name).write_text(text)
            (stubs / name).chmod(0o755)
        self.log = self.tmp / 'log'
        self.build_dir = self.tmp / 'build'
        (self.build_dir / 'x86recomp').mkdir(parents=True)
        (self.build_dir / 'x86recomp/librecomp_runtime.dylib').write_bytes(b'runtime')
        (self.tmp / 'prefix/lib').mkdir(parents=True)
        (self.tmp / 'prefix/lib/libSDL3.0.dylib').write_bytes(b'sdl')
        (self.tmp / 'profile.mobileprovision').write_bytes(b'profile')
        (self.tmp / 'icons').mkdir()
        self.env = {'PATH': '%s:/usr/bin:/bin:/usr/sbin:/sbin' % stubs, 'HOME': str(self.tmp),
                    'BUILD': str(self.build_dir), 'PREFIX': str(self.tmp / 'prefix'),
                    'OUT': str(self.tmp / 'out'), 'PROFILE': str(self.tmp / 'profile.mobileprovision'),
                    'ICONS': str(self.tmp / 'icons'), 'SIGN_ID': 'ABCDEF', 'STUB_PLATFORM': 'IOS',
                    'STUB_LOG': str(self.log)}
        self.app = self.tmp / 'out/LibertyProMax.app'

    def game_app(self, mods):
        """$BUILD/gtaiv.app: the executable, Info.plist and, given
        {path: bytes}, mods/ (what cmake/code_mods.cmake copies there)."""
        app = self.build_dir / 'gtaiv.app'
        if app.exists():
            shutil.rmtree(app)
        app.mkdir()
        (app / 'gtaiv').write_bytes(b'game')
        shutil.copy(ROOT / 'port/ios/Info.plist', app / 'Info.plist')
        for rel, blob in mods.items():
            (app / 'mods' / rel).parent.mkdir(parents=True, exist_ok=True)
            (app / 'mods' / rel).write_bytes(blob)

    def bundle(self):
        if self.log.exists():
            self.log.unlink()
        r = subprocess.run(['/bin/zsh', str(self.script)], env=self.env, capture_output=True, text=True)
        self.assertEqual(r.returncode, 0, r.stdout + r.stderr)
        self.assertIn('sign %s' % self.app, self.log.read_text().splitlines())
        return self.log.with_name('log.sealed').read_text().split()

    def test_signed_app_carries_the_mods_and_drops_them_when_built_without(self):
        mods = {'Trainer/Trainer.asi': b'MZ trainer', 'helper/helper.dll': b'MZ helper'}
        self.game_app(mods)
        sealed = self.bundle()
        self.assertEqual(tree(self.app / 'mods'), mods)
        # In the app when it was signed, so its signature covers them.
        self.assertIn('./mods/Trainer/Trainer.asi', sealed)
        self.assertIn('./mods/helper/helper.dll', sealed)
        # The same app made again from a build without any: none left.
        self.game_app({})
        sealed = self.bundle()
        self.assertFalse((self.app / 'mods').exists())
        self.assertFalse([f for f in sealed if f.startswith('./mods/')])
        self.assertIn('./gtaiv', sealed)


if __name__ == '__main__':
    unittest.main()
