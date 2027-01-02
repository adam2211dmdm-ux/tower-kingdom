import struct, sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from fbxinfo import parse


def nodes(path):
    b = open(path, 'rb').read()
    out = []
    parse(b, 27, len(b), 0, out)
    return out


def s(p):
    return p[1].decode('latin1', 'ignore').split('\x00')[0]


def model_table(out):
    """id -> dict(name, t, r, s, pre, pivot, geom_ids)"""
    models = {}
    geoms = {}
    cur = None
    for name, d, props in out:
        if name == 'Model':
            mid = None
            nm = None
            for p in props:
                if isinstance(p, int) and mid is None:
                    mid = p
                elif isinstance(p, tuple) and p[0] == 'str' and nm is None:
                    nm = s(p)
            models[mid] = dict(id=mid, name=nm, t=[0, 0, 0], r=[0, 0, 0], s=[1, 1, 1],
                               pre=[0, 0, 0], pivot=[0, 0, 0], geoms=[], parent=None)
            cur = models[mid]
        elif name == 'Geometry':
            gid = None
            for p in props:
                if isinstance(p, int):
                    gid = p
                    break
            geoms[gid] = None
            cur = ('G', gid)
        elif name == 'P' and props:
            key = props[0][1].decode('latin1', 'ignore') if isinstance(props[0], tuple) else None
            vals = [v for v in props[4:] if isinstance(v, (int, float))]
            if isinstance(cur, dict):
                if key == 'Lcl Translation' and len(vals) == 3: cur['t'] = vals
                if key == 'Lcl Rotation' and len(vals) == 3: cur['r'] = vals
                if key == 'Lcl Scaling' and len(vals) == 3: cur['s'] = vals
                if key == 'PreRotation' and len(vals) == 3: cur['pre'] = vals
                if key == 'RotationPivot' and len(vals) == 3: cur['pivot'] = vals
    # connections: OO child -> parent, Model - Geometry links
    for name, d, props in out:
        if name != 'C' or not props:
            continue
        vals = [p[1] for p in props if isinstance(p, tuple) and p[0] == 'str']
        kind = s(props[0]) if isinstance(props[0], tuple) else None
        longs = [p for p in props if isinstance(p, int)]
        if len(longs) < 2:
            continue
        child, parent = longs[0], longs[1]
        if child in models:
            models[child]['parent'] = parent
        if child in geoms:
            for m in models.values():
                if m['id'] == parent:
                    m['geoms'].append(child)
    return models, geoms


def mm3(a, b):
    return [[sum(a[i][k] * b[k][j] for k in range(3)) for j in range(3)] for i in range(3)]


def mat_mul(a, b):
    return [[sum(a[i][k] * b[k][j] for k in range(4)) for j in range(4)] for i in range(4)]


def local_matrix(t, r, s, pre, pivot):
    rx, ry, rz = [math.radians(v) for v in r]
    px, py, pz = [math.radians(v) for v in pre]
    cx, sx = math.cos(rx), math.sin(rx)
    cy, sy = math.cos(ry), math.sin(ry)
    cz, sz = math.cos(rz), math.sin(rz)
    Rx = [[1, 0, 0], [0, cx, -sx], [0, sx, cx]]
    Ry = [[cy, 0, sy], [0, 1, 0], [-sy, 0, cy]]
    Rz = [[cz, -sz, 0], [sz, cz, 0], [0, 0, 1]]
    Rm = mm3(mm3(Rx, Ry), Rz)
    if any(pre):
        cxp, sxp = math.cos(px), math.sin(px)
        cyp, syp = math.cos(py), math.sin(py)
        czp, szp = math.cos(pz), math.sin(pz)
        Px = [[1, 0, 0], [0, cxp, -sxp], [0, sxp, cxp]]
        Py = [[cyp, 0, syp], [0, 1, 0], [-syp, 0, cyp]]
        Pz = [[czp, -szp, 0], [szp, czp, 0], [0, 0, 1]]
        Rm = mm3(mm3(Px, Py), Pz)
    M = [[Rm[0][0] * s[0], Rm[0][1] * s[1], Rm[0][2] * s[2], t[0]],
         [Rm[1][0] * s[0], Rm[1][1] * s[1], Rm[1][2] * s[2], t[1]],
         [Rm[2][0] * s[0], Rm[2][1] * s[1], Rm[2][2] * s[2], t[2]],
         [0, 0, 0, 1]]
    return M


def world(models, m, depth=0):
    if depth > 32 or m is None:
        return [[1, 0, 0, 0], [0, 1, 0, 0], [0, 0, 1, 0], [0, 0, 0, 1]]
    L = local_matrix(m['t'], m['r'], m['s'], m['pre'], m['pivot'])
    p = models.get(m['parent'])
    if p is None or p is m:
        return L
    return mat_mul(world(models, p, depth + 1), L)


def geoms_verts(out):
    res = {}
    order = []
    for name, d, props in out:
        if name == 'Geometry':
            gid = None
            for p in props:
                if isinstance(p, int):
                    gid = p
                    break
            order.append(gid)
    idx = 0
    for name, d, props in out:
        if name == 'Vertices' and props and isinstance(props[0], tuple) and props[0][0] == 'arr':
            raw = props[0][1]
            fmt = 'd' if props[0][2] == 'd' else 'f'
            n = len(raw) // (8 if fmt == 'd' else 4)
            data = struct.unpack_from('<%d%s' % (n, fmt), raw, 0)
            res[order[idx]] = [(data[i], data[i + 1], data[i + 2]) for i in range(0, n - 2, 3)]
            idx += 1
    return res


def report(path, scale_to_m=0.01, axis_up=1):
    out = nodes(path)
    models, geoms = model_table(out)
    gv = geoms_verts(out)
    rows = []
    lo = [1e9] * 3
    hi = [-1e9] * 3
    for m in models.values():
        if not m['geoms']:
            continue
        W = world(models, m)
        l = [1e9] * 3
        h = [-1e9] * 3
        for gid in m['geoms']:
            for v in gv.get(gid, []):
                w = [sum(W[i][k] * v[k] for k in range(3)) + W[i][3] for i in range(3)]
                for k in range(3):
                    l[k] = min(l[k], w[k])
                    h[k] = max(h[k], w[k])
        rows.append((m['name'], [x * scale_to_m for x in l], [x * scale_to_m for x in h]))
        for k in range(3):
            lo[k] = min(lo[k], l[k] * scale_to_m)
            hi[k] = max(hi[k], h[k] * scale_to_m)
    rows.sort(key=lambda r: -r[2][1])
    print('== %s  world bbox y %.2f..%.2f  x %.2f..%.2f  z %.2f..%.2f' % (
        os.path.basename(path), lo[1], hi[1], lo[0], hi[0], lo[2], hi[2]))
    for nm, l, h in rows:
        print('  %-34s y %7.2f..%7.2f  x %7.2f..%7.2f  z %7.2f..%7.2f' % (nm, l[1], h[1], l[0], h[0], l[2], h[2]))




def world_bbox(path, scale_to_m=0.01):
    """(lo, hi) of the file's geometry in metres, from its own node transforms.

    The same walk report() prints, returned instead of printed: the unit-height table is built
    from this, so the table and the survey tool cannot disagree about what a file measures.
    """
    out = nodes(path)
    models, geoms = model_table(out)
    gv = geoms_verts(out)
    lo = [1e9] * 3
    hi = [-1e9] * 3
    for m in models.values():
        if not m['geoms']:
            continue
        W = world(models, m)
        for gid in m['geoms']:
            for v in gv.get(gid, []):
                for i in range(3):
                    w = sum(W[i][k] * v[k] for k in range(3)) + W[i][3]
                    lo[i] = min(lo[i], w * scale_to_m)
                    hi[i] = max(hi[i], w * scale_to_m)
    return lo, hi


if __name__ == '__main__':
    for p in sys.argv[1:]:
        report(p)
