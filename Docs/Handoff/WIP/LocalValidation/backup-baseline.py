from pathlib import Path
import hashlib
import json
import shutil
import subprocess
import sys

repo = Path(__file__).parent / 'moj-ogrodek-baseline'
tag = sys.argv[1] if len(sys.argv) > 1 else 'baseline-import-backup'
if Path(tag).name != tag or tag in ('.', '..'):
    raise ValueError(tag)
backup = Path(__file__).parent / 'unity-validation' / tag
if (backup / 'manifest.json').exists():
    raise SystemExit('Backup already exists; choose a new tag: ' + tag)
backup.mkdir(parents=True, exist_ok=True)

def git(*args):
    return subprocess.check_output(['git', '-C', str(repo), *args])

changed = [p for p in git('diff', '--name-only', '-z').decode().split('\0') if p]
untracked = [p for p in git('ls-files', '--others', '--exclude-standard', '-z').decode().split('\0') if p]
(backup / 'generated-files.patch').write_bytes(git('diff', '--binary'))
files = []
for relative in changed + untracked:
    source = (repo / relative).resolve()
    if not source.is_relative_to(repo.resolve()):
        raise ValueError(relative)
    exists = source.is_file()
    category = 'untracked' if relative in untracked else ('modified' if exists else 'deleted')
    target = backup / ('files' if exists else 'deleted-originals') / relative
    target.parent.mkdir(parents=True, exist_ok=True)
    if exists:
        shutil.copy2(source, target)
    else:
        target.write_bytes(git('show', 'HEAD:' + relative))
    files.append({'path': relative, 'state': category, 'sha256': hashlib.sha256(target.read_bytes()).hexdigest()})

manifest = {'repo': str(repo), 'head': git('rev-parse', 'HEAD').decode().strip(), 'files': files}
(backup / 'manifest.json').write_text(json.dumps(manifest, indent=2), encoding='utf-8')
print(json.dumps({'tracked': len(changed), 'untracked': len(untracked), 'backup': str(backup)}))
