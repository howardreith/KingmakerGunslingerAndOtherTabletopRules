"""Adversarial replay of analyze_s6.py on synthetic variants of the real round-two extracts."""
import copy, json, os, subprocess, sys, tempfile
root = sys.argv[1]
an = os.path.join(root, 'analyze_s6.py')
L = lambda p: json.load(open(os.path.join(root, p), encoding='utf-8-sig'))
base = {k: L('runs/%s.extract.json' % k) for k in ('cost2-b-a4', 'cost2-b-extra', 'cost2-c', 'cost2-b2')}

def routes(ext):
    for launch in ext['launches']:
        for p in launch['probes'].values():
            if p.get('mode') == 'route':
                yield p

def normalize(ext):
    ext = copy.deepcopy(ext)
    for r in routes(ext):
        r['cameraChanges'] = []
        for k in ('displayAtStart', 'displayAtEnd'):
            r[k]['cameraFov'] = 22.0
    return ext

good = {k: normalize(v) for k, v in base.items()}
tmp = tempfile.mkdtemp()

def run(case, b, extra, c, b2, mutate_thresholds=None):
    files = {}
    for name, ext in (('b', b), ('x', extra), ('c', c), ('b2', b2)):
        files[name] = os.path.join(tmp, case + '-' + name + '.json')
        json.dump(ext, open(files[name], 'w'))
    th = os.path.join(tmp, case + '-th.json'); out = os.path.join(tmp, case + '-j.json')
    subprocess.run([sys.executable, '-I', '-B', an, 'thresholds', th, files['b'], files['x']], check=True)
    t = json.load(open(th))
    if mutate_thresholds:
        mutate_thresholds(t); json.dump(t, open(th, 'w'))
    try:
        subprocess.run([sys.executable, '-I', '-B', an, 'judge', th, files['b'], files['c'], files['b2'], out], check=True, capture_output=True)
        j = json.load(open(out))
        floor = {k: v.get('minimumLifetimeAtMove') for k, v in (j.get('exact') or {}).items()}
        return 'usable=%s outcome=%s issues=%s%s' % (t.get('usable'), j['outcome'], (j['issues'] or [''])[0][:110], (' minLifetime=%s' % floor) if floor else '')
    except subprocess.CalledProcessError as e:
        return 'CRASH ' + e.stderr.decode()[-200:]

def mut(ext, f):
    ext = copy.deepcopy(ext)
    for r in routes(ext):
        f(r)
    return ext

def cyc(ext, f):
    ext = copy.deepcopy(ext)
    for launch in ext['launches']:
        for p in launch['probes'].values():
            if p.get('mode') == 'cycles':
                for c in p['cycles']:
                    f(c)
    return ext

def first_cycle(ext, f):
    ext = copy.deepcopy(ext)
    for launch in ext['launches']:
        for p in launch['probes'].values():
            if p.get('mode') == 'cycles':
                f(p['cycles'][0])
                return ext
    return ext

def first(ext, f):
    ext = copy.deepcopy(ext)
    f(next(routes(ext)))
    return ext

g = good
cases = [
    ('all good (expect pass)', g['cost2-b-a4'], g['cost2-b-extra'], g['cost2-c'], g['cost2-b2'], None),
    ('extra baseline is a trail build', g['cost2-b-a4'], g['cost2-c'], g['cost2-c'], g['cost2-b2'], None),
    ('B2 trail record missing', g['cost2-b-a4'], g['cost2-b-extra'], g['cost2-c'], mut(g['cost2-b2'], lambda r: r.pop('trail')), None),
    ('C trailBuild string', g['cost2-b-a4'], g['cost2-b-extra'], mut(g['cost2-c'], lambda r: r['trail'].__setitem__('trailBuild', 'false')), g['cost2-b2'], None),
    ('thresholds display removed', g['cost2-b-a4'], g['cost2-b-extra'], g['cost2-c'], g['cost2-b2'], lambda t: t.pop('display', None)),
    ('empty camera vectors everywhere', *[mut(g[k], lambda r: [r[d].__setitem__('cameraPosition', []) for d in ('displayAtStart', 'displayAtEnd')]) for k in ('cost2-b-a4', 'cost2-b-extra', 'cost2-c', 'cost2-b2')], None),
    ('nested camera list in C', g['cost2-b-a4'], g['cost2-b-extra'], mut(g['cost2-c'], lambda r: [r[d].__setitem__('cameraPosition', [[1, 2], 3, 4]) for d in ('displayAtStart', 'displayAtEnd')]), g['cost2-b2'], None),
    ('camera change recorded in one C launch', g['cost2-b-a4'], g['cost2-b-extra'], first(g['cost2-c'], lambda r: r.__setitem__('cameraChanges', ['repeat 0 leg 1: 12 frame(s) differed'])), g['cost2-b2'], None),
    ('cameraChanges missing in B', mut(g['cost2-b-a4'], lambda r: r.pop('cameraChanges')), g['cost2-b-extra'], g['cost2-c'], g['cost2-b2'], None),
    ('C at different fov', g['cost2-b-a4'], g['cost2-b-extra'], mut(g['cost2-c'], lambda r: [r[d].__setitem__('cameraFov', 10.0) for d in ('displayAtStart', 'displayAtEnd')]), g['cost2-b2'], None),
    ('nested threshold camera vector', g['cost2-b-a4'], g['cost2-b-extra'], g['cost2-c'], g['cost2-b2'], lambda t: t['display'].__setitem__(4, [[34.32], 27.66, 19.09])),
    ('threshold Euler component false', g['cost2-b-a4'], g['cost2-b-extra'], g['cost2-c'], g['cost2-b2'], lambda t: t['display'].__setitem__(5, [43.0, 225.0, False])),
    ('infinite coordinate everywhere', *[mut(g[k], lambda r: [r[d].__setitem__('cameraPosition', [float('inf'), 27.66, 19.09]) for d in ('displayAtStart', 'displayAtEnd')]) for k in ('cost2-b-a4', 'cost2-b-extra', 'cost2-c', 'cost2-b2')], None),
    ('C camera change plus probe failure', g['cost2-b-a4'], g['cost2-b-extra'], first(g['cost2-c'], lambda r: (r.__setitem__('cameraChanges', ['leg: 3 frame(s) differed']), r.__setitem__('problems', ['route: a command did not finish']))), g['cost2-b2'], None),
    ('B2 camera change plus probe failure', g['cost2-b-a4'], g['cost2-b-extra'], g['cost2-c'], first(g['cost2-b2'], lambda r: (r.__setitem__('cameraChanges', ['leg: 3 frame(s) differed']), r.__setitem__('problems', ['route: a command did not finish']))), None),
    ('C probe failure alone (expect fail)', g['cost2-b-a4'], g['cost2-b-extra'], first(g['cost2-c'], lambda r: r.__setitem__('problems', ['route: a command did not finish'])), g['cost2-b2'], None),
    ('C frame caps changed (vSync 1, target 90)', g['cost2-b-a4'], g['cost2-b-extra'], mut(g['cost2-c'], lambda r: [r[d].update(vSyncCount=1, targetFrameRate=90) for d in ('displayAtStart', 'displayAtEnd')]), g['cost2-b2'], None),
    ('all nine launches capped at 60 fps', *[mut(g[k], lambda r: [r[d].update(targetFrameRate=60) for d in ('displayAtStart', 'displayAtEnd')]) for k in ('cost2-b-a4', 'cost2-b-extra', 'cost2-c', 'cost2-b2')], None),
    ('C end vSyncCount false', g['cost2-b-a4'], g['cost2-b-extra'], mut(g['cost2-c'], lambda r: r['displayAtEnd'].__setitem__('vSyncCount', False)), g['cost2-b2'], None),
    ('thresholds managed limit 401-digit int', g['cost2-b-a4'], g['cost2-b-extra'], g['cost2-c'], g['cost2-b2'], lambda t: t['growth']['managed'].__setitem__('limit', 10 ** 400)),
    ('C one cycle with 4 s lifetimes', g['cost2-b-a4'], g['cost2-b-extra'], first_cycle(g['cost2-c'], lambda c: c.__setitem__('lifetimes', [4.0, 4.0, 4.0])), g['cost2-b2'], None),
    ('C cycle lifetimes all 4 s', g['cost2-b-a4'], g['cost2-b-extra'], cyc(g['cost2-c'], lambda c: c.__setitem__('lifetimes', [4.0, 4.0, 4.0])), g['cost2-b2'], None),
    ('thresholds managed rule removed', g['cost2-b-a4'], g['cost2-b-extra'], g['cost2-c'], g['cost2-b2'], lambda t: t['growth'].pop('managed')),
    ('thresholds managed limit infinite', g['cost2-b-a4'], g['cost2-b-extra'], g['cost2-c'], g['cost2-b2'], lambda t: t['growth']['managed'].__setitem__('limit', float('inf'))),
    ('real unmodified round two', base['cost2-b-a4'], base['cost2-b-extra'], base['cost2-c'], base['cost2-b2'], None),
]
for i, (name, b, x, c, b2, mt) in enumerate(cases):
    print('%-40s %s' % (name, run('case%d' % i, b, x, c, b2, mt)))
