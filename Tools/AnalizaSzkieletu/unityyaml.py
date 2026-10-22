"""Minimal Unity YAML document splitter / helpers (read-only)."""
import re

HDR = re.compile(r'^--- !u!(\d+) &(-?\d+)( stripped)?\s*$')


def load_docs(path):
    docs = {}
    order = []
    cur = None
    buf = []
    lineno = 0
    start = 0
    with open(path, encoding='utf-8', errors='replace') as f:
        for line in f:
            lineno += 1
            m = HDR.match(line)
            if m:
                if cur is not None:
                    docs[cur[1]] = dict(cls=cur[0], fid=cur[1], text=''.join(buf), line=start, stripped=cur[2])
                    order.append(cur[1])
                cur = (int(m.group(1)), m.group(2), bool(m.group(3)))
                buf = []
                start = lineno
            elif cur is not None:
                buf.append(line)
    if cur is not None:
        docs[cur[1]] = dict(cls=cur[0], fid=cur[1], text=''.join(buf), line=start, stripped=cur[2])
        order.append(cur[1])
    return docs, order


def field(text, name):
    m = re.search(r'^\s*' + re.escape(name) + r':\s*(.*)$', text, re.M)
    return m.group(1).strip() if m else None


def ref(text, name):
    m = re.search(r'^\s*' + re.escape(name) + r':\s*\{fileID:\s*(-?\d+)(?:,\s*guid:\s*([0-9a-f]+))?', text, re.M)
    if not m:
        return None
    return (m.group(1), m.group(2))


def decode_name(s):
    if s is None:
        return None
    s = s.strip()
    if s.startswith('"') and s.endswith('"'):
        inner = s[1:-1]
        # unity escapes: \uXXXX, \xNN
        def rep(m):
            g = m.group(0)
            if g.startswith('\\u'):
                return chr(int(g[2:], 16))
            if g.startswith('\\x'):
                return chr(int(g[2:], 16))
            return g
        return re.sub(r'\\u[0-9A-Fa-f]{4}|\\x[0-9A-Fa-f]{2}', rep, inner)
    return s
