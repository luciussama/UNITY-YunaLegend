#!/bin/bash
# All writes go to a fresh /tmp directory. No Unity invocation in --dry-run.
set -euo pipefail
exec python3 - "$@" <<'PY'
import argparse, hashlib, os, pathlib, re, shlex, shutil, struct, subprocess, tempfile
p = argparse.ArgumentParser(description='Ticket7: export immutable sources to /tmp, replace bytes preserving metas, optionally build.')
p.add_argument('--repo', required=True, type=pathlib.Path)
p.add_argument('--ref', default='c30119138057980d7e0b0ee40e9b0dd13103c765')
p.add_argument('--fbx', required=True, type=pathlib.Path)
p.add_argument('--png', required=True, type=pathlib.Path)
p.add_argument('--dancer', choices=['yuna', 'azul', 'amarela'], required=True)
p.add_argument('--name', required=True)
p.add_argument('--version', required=True, type=int)
p.add_argument('--target', choices=['android', 'mac', 'both'], default='both')
p.add_argument('--unity', type=pathlib.Path, default=pathlib.Path('/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity'))
p.add_argument('--dry-run', action='store_true')
a = p.parse_args()
def require(ok, message):
    if not ok: p.error(message)
require(re.fullmatch(r'[A-Za-z0-9][A-Za-z0-9_-]*', a.name), 'unsafe build name')
require(0 < a.version < 2100000000, 'invalid version code')
a.repo = a.repo.resolve(strict=True)
a.fbx = a.fbx.resolve(strict=True)
a.png = a.png.resolve(strict=True)
require(a.fbx.is_file() and a.fbx.suffix.lower() == '.fbx', 'FBX required')
require(a.png.is_file() and a.png.suffix.lower() == '.png', 'PNG required')
header = a.png.read_bytes()[:24]
require(header[:8] == b'\x89PNG\r\n\x1a\n' and header[12:16] == b'IHDR' and struct.unpack('>II', header[16:24]) == (2048, 2048), 'PNG must be 2048x2048')
require(a.fbx.stat().st_size > 100, 'empty/invalid FBX')
require(a.unity.is_file() and os.access(a.unity, os.X_OK), 'Unity executable missing')
sha = subprocess.check_output(['git', '-C', str(a.repo), 'rev-parse', '--verify', a.ref + '^{commit}'], text=True).strip()
root = pathlib.Path(tempfile.mkdtemp(prefix='ticket7-', dir='/tmp')).resolve()
require(root.parent == pathlib.Path('/tmp').resolve(), 'workdir must be in /tmp')
project = root / 'project'
project.mkdir()
archive = root / 'source.tar'
with archive.open('wb') as stream:
    subprocess.run(['git', '-C', str(a.repo), 'archive', sha, 'Assets', 'Packages', 'ProjectSettings'], stdout=stream, check=True)
subprocess.run(['tar', '-xf', str(archive), '-C', str(project)], check=True)
archive.unlink()
models = project / 'Assets/Art/Theatre/Resources/TheatreDance/Models'
records = [f'SOURCE_COMMIT={sha}', f'WORKDIR={root}']
for source, dest in [(a.fbx, models / (a.dancer + '-rigada.fbx')), (a.png, models / 'Textures' / (a.dancer + '_albedo.png'))]:
    meta = pathlib.Path(str(dest) + '.meta')
    require(dest.is_file() and meta.is_file() and not dest.is_symlink(), 'missing destination/meta')
    previous = meta.read_bytes()
    shutil.copyfile(source, dest)
    require(meta.read_bytes() == previous, 'meta changed')
    records.append(f'ASSET={dest.relative_to(project)} SHA256={hashlib.sha256(dest.read_bytes()).hexdigest()} META_PRESERVED=yes')
# Keep Gradle/native caches outside the official checkout, including inherited settings.
env = os.environ.copy()
for key in list(env):
    if key.startswith('YUNA_') or key in ('GRADLE_OPTS', 'JAVA_TOOL_OPTIONS', '_JAVA_OPTIONS'):
        env.pop(key)
env['GRADLE_USER_HOME'] = str(root / 'gradle')
env['TMPDIR'] = str(root / 'tmp')
(root / 'tmp').mkdir()
commands = []
for target in (['mac', 'android'] if a.target == 'both' else [a.target]):
    mac = target == 'mac'
    output = project / 'Build' / a.name / ('Mac' if mac else 'Android') / (a.name + ('.app' if mac else '.apk'))
    method = 'YunaLegend.EditorScripts.' + ('MacCiBuild.Build' if mac else 'AndroidCiBuild.Build')
    local = env.copy()
    local['YUNA_MAC_OUTPUT' if mac else 'YUNA_ANDROID_OUTPUT'] = str(output)
    local['YUNA_MAC_BUILD_NUMBER' if mac else 'YUNA_ANDROID_VERSION_CODE'] = str(a.version)
    command = [str(a.unity), '-batchmode', '-nographics', '-quit', '-projectPath', str(project), '-buildTarget', 'StandaloneOSX' if mac else 'Android', '-executeMethod', method, '-logFile', str(root / (target + '.log'))]
    records.append(shlex.join([f'{k}={v}' for k,v in local.items() if k.startswith('YUNA_') or k in ('GRADLE_USER_HOME','TMPDIR')]) + ' ' + shlex.join(command))
    commands.append((command, local))
records.append('DRY_RUN_STOP_BEFORE_UNITY' if a.dry_run else 'EXECUTING_UNITY')
(root / 'route.log').write_text('\n'.join(records) + '\n')
print('\n'.join(records), flush=True)
if not a.dry_run:
    for command, local in commands:
        subprocess.run(command, cwd=project, env=local, check=True)
PY
