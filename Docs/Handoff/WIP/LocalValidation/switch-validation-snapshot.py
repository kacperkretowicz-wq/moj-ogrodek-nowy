from pathlib import Path
import hashlib
import json
import subprocess
import sys

if len(sys.argv) not in (2, 3):
    raise SystemExit('Usage: switch-validation-snapshot.py <local-commit-ref> [backup-tag]')
base = Path(__file__).parent
repo = base / 'moj-ogrodek-baseline'
tag = sys.argv[2] if len(sys.argv) == 3 else 'baseline-import-backup'
if Path(tag).name != tag or tag in ('.', '..'):
    raise ValueError(tag)
backup = base / 'unity-validation' / tag
manifest = json.loads((backup / 'manifest.json').read_text(encoding='utf-8'))

def git(*args):
    return subprocess.check_output(['git', '-C', str(repo), *args])

target = git('rev-parse', '--verify', sys.argv[1] + '^{commit}').decode().strip()
if git('rev-parse', 'HEAD').decode().strip() != manifest['head']:
    raise SystemExit('Baseline HEAD changed since backup; inspect before switching.')
current_changed = {p for p in git('diff', '--name-only', '-z').decode().split('\0') if p}
current_untracked = {p for p in git('ls-files', '--others', '--exclude-standard', '-z').decode().split('\0') if p}
tracked = [f['path'] for f in manifest['files'] if f['state'] != 'untracked']
untracked = [f['path'] for f in manifest['files'] if f['state'] == 'untracked']
if current_changed != set(tracked) or current_untracked != set(untracked):
    raise SystemExit('Files changed since backup; inspect before switching.')
for entry in manifest['files']:
    path = (repo / entry['path']).resolve()
    if not path.is_relative_to(repo.resolve()):
        raise ValueError(entry['path'])
    if entry['state'] != 'deleted' and hashlib.sha256(path.read_bytes()).hexdigest() != entry['sha256']:
        raise SystemExit('File contents changed since backup: ' + entry['path'])

pathspec = backup / 'tracked-paths.nul'
pathspec.write_bytes(b'\0'.join(p.encode('utf-8') for p in tracked) + b'\0')
git('restore', '--source=HEAD', '--worktree', '--pathspec-from-file=' + str(pathspec), '--pathspec-file-nul')
for relative in untracked:
    (repo / relative).unlink()
git('checkout', '--detach', target)
git('diff', '--exit-code')
print(json.dumps({'head': git('rev-parse', 'HEAD').decode().strip(), 'target': target, 'repo': str(repo)}))
