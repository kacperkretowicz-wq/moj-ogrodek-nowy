"""Minimalny klient GitHub API dla repo moj-ogrodek-nowy (bez gh CLI). Token z `git credential fill`, nigdy wypisywany.

  python gh.py lista                                   # 20 ostatnio zmienianych PR-ów
  python gh.py pr <nr>                                 # opis PR, liczby commitów i plików, mergeable
  python gh.py utworz <head> <base> "<tytuł>" <opis.md> # nowy PR (opis z pliku UTF-8)
  python gh.py komentarz <nr> <plik.md>                # komentarz pod PR
  python gh.py ci <gałąź>                              # ostatnie przebiegi GitHub Actions
"""
import json
import subprocess
import sys
import urllib.request
from pathlib import Path

REPO = 'kacperkretowicz-wq/moj-ogrodek-nowy'
API = 'https://api.github.com/repos/' + REPO


def token():
    out = subprocess.run(['git', 'credential', 'fill'], input='protocol=https\nhost=github.com\n\n',
                         capture_output=True, text=True, check=True).stdout
    for line in out.splitlines():
        if line.startswith('password='):
            return line[len('password='):]
    sys.exit('Brak tokenu w Git Credential Manager (git credential fill).')


def wywolaj(metoda, sciezka, dane=None):
    req = urllib.request.Request(API + sciezka, method=metoda, data=json.dumps(dane).encode() if dane is not None else None,
                                 headers={'Authorization': 'Bearer ' + token(), 'Accept': 'application/vnd.github+json',
                                          'Content-Type': 'application/json', 'User-Agent': 'moj-ogrodek-agent'})
    with urllib.request.urlopen(req) as r:
        return json.loads(r.read().decode() or 'null')


def main(a):
    sys.stdout.reconfigure(encoding='utf-8')
    if not a or a[0] == 'lista':
        for p in wywolaj('GET', '/pulls?state=all&per_page=20&sort=updated&direction=desc'):
            print(p['number'], p['state'], 'merged' if p['merged_at'] else '', p['updated_at'], p['head']['ref'], '->', p['base']['ref'], '|', p['title'])
    elif a[0] == 'pr':
        p = wywolaj('GET', '/pulls/' + a[1])
        print(p['title'], '|', p['head']['ref'], '->', p['base']['ref'], '| commits', p['commits'], 'files', p['changed_files'], 'mergeable', p.get('mergeable'))
        print(p['body'])
    elif a[0] == 'utworz':
        head, base, tytul, opis = a[1:5]
        p = wywolaj('POST', '/pulls', {'title': tytul, 'head': head, 'base': base, 'body': Path(opis).read_text(encoding='utf-8')})
        print(p['number'], p['html_url'])
    elif a[0] == 'komentarz':
        c = wywolaj('POST', f'/issues/{a[1]}/comments', {'body': Path(a[2]).read_text(encoding='utf-8')})
        print(c['html_url'])
    elif a[0] == 'ci':
        for r in wywolaj('GET', f'/actions/runs?branch={a[1]}&per_page=5')['workflow_runs']:
            print(r['id'], r['status'], r['conclusion'], r['created_at'], r['name'], r['head_sha'][:7])
    else:
        print(__doc__)


if __name__ == '__main__':
    main(sys.argv[1:])
