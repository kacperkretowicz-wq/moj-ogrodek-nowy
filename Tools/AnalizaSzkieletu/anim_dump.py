"""Read-only: parse Unity .anim YAML and report every binding with sampled min/max/amplitude.
Usage: python3 -I anim_dump.py <file.anim> [...]
Evaluates Unity Hermite keyframe curves (non-weighted) at 600 samples per clip to catch overshoot."""
import sys, re, math, json, os
import yaml


def load_clip(path):
    with open(path, encoding='utf-8') as f:
        txt = f.read()
    # strip Unity tags
    body = re.sub(r'^--- !u!\d+ &-?\d+.*$', '---', txt, flags=re.M)
    body = re.sub(r'^%TAG.*$', '', body, flags=re.M)
    body = re.sub(r'^%YAML.*$', '', body, flags=re.M)
    docs = [d for d in yaml.safe_load_all(body) if d]
    return docs[0]['AnimationClip'], txt


def eval_curve(keys, t):
    """keys: list of (time, value, inSlope, outSlope). Unity hermite; inf slope -> step."""
    if not keys:
        return None
    if t <= keys[0][0]:
        return keys[0][1]
    if t >= keys[-1][0]:
        return keys[-1][1]
    for i in range(len(keys) - 1):
        t0, v0, _, o0 = keys[i]
        t1, v1, i1, _ = keys[i + 1]
        if t0 <= t <= t1:
            dt = t1 - t0
            if dt <= 0:
                return v1
            if math.isinf(o0) or math.isinf(i1):
                return v0
            s = (t - t0) / dt
            h00 = 2 * s ** 3 - 3 * s ** 2 + 1
            h10 = s ** 3 - 2 * s ** 2 + s
            h01 = -2 * s ** 3 + 3 * s ** 2
            h11 = s ** 3 - s ** 2
            return h00 * v0 + h10 * dt * o0 + h01 * v1 + h11 * dt * i1
    return keys[-1][1]


def num(x):
    if isinstance(x, (int, float)):
        return float(x)
    if isinstance(x, str):
        if x.lower() in ('infinity', 'inf'):
            return math.inf
        if x.lower() in ('-infinity', '-inf'):
            return -math.inf
        return float(x)
    return float(x)


def comp_keys(m_curve, comp=None):
    out = []
    weighted = False
    for k in m_curve:
        if comp is None:
            v, i, o = k['value'], k['inSlope'], k['outSlope']
        else:
            v, i, o = k['value'][comp], k['inSlope'][comp], k['outSlope'][comp]
        if k.get('weightedMode', 0):
            weighted = True
        out.append((num(k['time']), num(v), num(i), num(o)))
    return out, weighted


def stats(keys, t0, t1, n=600):
    vals = [eval_curve(keys, t0 + (t1 - t0) * j / n) for j in range(n + 1)]
    kv = [k[1] for k in keys]
    return dict(min=min(vals), max=max(vals), amp=max(vals) - min(vals), kmin=min(kv), kmax=max(kv), nkeys=len(keys),
                first=kv[0], last=kv[-1])


def quat_to_z(x, y, z, w):
    # z rotation in degrees assuming rotation about z only
    return math.degrees(2 * math.atan2(z, w))


def analyze(path):
    clip, txt = load_clip(path)
    st = clip['m_AnimationClipSettings']
    t0, t1 = float(st['m_StartTime']), float(st['m_StopTime'])
    res = dict(file=path, name=clip['m_Name'], start=t0, stop=t1, loop=st['m_LoopTime'], sampleRate=clip.get('m_SampleRate'),
               bindings=[], events=clip.get('m_Events', []), weighted=False)
    for kind, comps in (('m_EulerCurves', 'xyz'), ('m_PositionCurves', 'xyz'), ('m_ScaleCurves', 'xyz')):
        for c in clip.get(kind) or []:
            mc = c['curve']['m_Curve']
            for comp in comps:
                keys, w = comp_keys(mc, comp)
                res['weighted'] |= w
                s = stats(keys, t0, t1)
                res['bindings'].append(dict(kind=kind[2:-6], path=c['path'], attr=comp, **s))
    for c in clip.get('m_RotationCurves') or []:
        mc = c['curve']['m_Curve']
        zs = []
        keysq = {comp: comp_keys(mc, comp)[0] for comp in 'xyzw'}
        n = 600
        for j in range(n + 1):
            t = t0 + (t1 - t0) * j / n
            q = [eval_curve(keysq[comp], t) for comp in 'xyzw']
            zs.append(quat_to_z(*q))
        res['bindings'].append(dict(kind='Rotation(quat->zdeg)', path=c['path'], attr='z', min=min(zs), max=max(zs), amp=max(zs) - min(zs),
                                    nkeys=len(mc), first=zs[0], last=zs[-1], kmin=None, kmax=None))
    if clip.get('m_CompressedRotationCurves'):
        res['bindings'].append(dict(kind='CompressedRotation', path='?', attr='?', note=len(clip['m_CompressedRotationCurves'])))
    for c in clip.get('m_FloatCurves') or []:
        keys, w = comp_keys(c['curve']['m_Curve'])
        res['weighted'] |= w
        s = stats(keys, t0, t1)
        res['bindings'].append(dict(kind='Float', path=c['path'], attr=c['attribute'], classID=c['classID'], **s))
    for c in clip.get('m_PPtrCurves') or []:
        res['bindings'].append(dict(kind='PPtr', path=c['path'], attr=c['attribute'], classID=c['classID'],
                                    keys=[(k['time'], k['value']) for k in c['curve']]))
    # generic bindings summary (typeID 4=Transform, 212=SpriteRenderer, 1=GameObject)
    gb = clip['m_ClipBindingConstant']['genericBindings'] or []
    res['genericBindings'] = [dict(path=g['path'], attribute=g['attribute'], typeID=g['typeID'], isPPtr=g.get('isPPtrCurve'),
                                   script=g.get('script')) for g in gb]
    res['editorCurves'] = [(c['path'], c['attribute'], c['classID']) for c in clip.get('m_EditorCurves') or []]
    return res


def fmt(res):
    out = []
    out.append('=== %s  (name=%s, %.3f..%.3f s, loop=%s, weighted=%s, events=%d)' % (
        os.path.relpath(res['file'], '/home/claude/moj-ogrodek-nowy'), res['name'], res['start'], res['stop'], res['loop'], res['weighted'], len(res['events'] or [])))
    for b in res['bindings']:
        if b['kind'] == 'PPtr':
            out.append('  PPtr  %-60s %-12s cls=%s keys=%s' % (b['path'], b['attr'], b['classID'], b['keys']))
            continue
        if b.get('amp') is None:
            out.append('  %s' % b); continue
        if b['amp'] < 1e-9 and abs(b['min']) < 1e-9 and b['kind'] in ('Euler', 'Position'):
            tag = 'ZERO-CONST'
        elif b['amp'] < 1e-9:
            tag = 'CONST'
        else:
            tag = ''
        out.append('  %-10s %-60s %-14s min=%9.4f max=%9.4f amp=%9.4f keys=%d first=%.4f last=%.4f %s' % (
            b['kind'], b['path'], b['attr'] + ('' if 'classID' not in b else '(cls%s)' % b['classID']), b['min'], b['max'], b['amp'], b['nkeys'], b['first'], b['last'], tag))
    return '\n'.join(out)


if __name__ == '__main__':
    allres = []
    for p in sys.argv[1:]:
        r = analyze(p)
        allres.append(r)
        print(fmt(r))
        print()
    with open(os.path.join(os.path.dirname(__file__), '..', 'clips.json'), 'w') as f:
        json.dump(allres, f, indent=1, default=str)
