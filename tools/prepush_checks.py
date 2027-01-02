#!/usr/bin/env python3
"""Checks that have cost this project a whole CI run each, run before a push.

1. yield inside a try that has a catch or a finally (CS1626). C# forbids it in an iterator, and
   it is a compile error, so the entire run is wasted: the proof never starts. Cost so far: two
   runs (9381ba5's twokind fix, and run 17's Mixamo proof section).
2. two members of one type sharing a name, whatever their kind - const, field, property, method,
   nested type (CS0102). Cost so far: one run (run 19: FxPool declared const Flash/Ring and also
   methods Flash()/Ring()). Const-versus-method is only the case that happened to bite first.

Usage: python3 tools/prepush_checks.py [root]   (default: Assets/Scripts)
Exit 1 and print file:line for every hit.
"""
import os, re, sys

def strip(src):
    """Blank out comments and string/char literals, keeping line structure."""
    out = []
    i, n = 0, len(src)
    while i < n:
        c = src[i]
        if c == '/' and i + 1 < n and src[i+1] == '/':
            while i < n and src[i] != '\n':
                out.append(' '); i += 1
        elif c == '/' and i + 1 < n and src[i+1] == '*':
            while i < n and not (src[i] == '*' and i + 1 < n and src[i+1] == '/'):
                out.append('\n' if src[i] == '\n' else ' '); i += 1
            out.append('  '); i += 2
        elif c in '"\'':
            q = c
            out.append(' ')
            i += 1
            while i < n:
                if src[i] == '\\':
                    out.append(' '); i += 1
                    if i < n:
                        out.append('\n' if src[i] == '\n' else ' '); i += 1
                    continue
                if src[i] == q:
                    out.append(' '); i += 1; break
                out.append('\n' if src[i] == '\n' else ' '); i += 1
        else:
            out.append(c); i += 1
    return ''.join(out)

def check(path):
    src = strip(open(path, encoding='utf-8', errors='replace').read())
    lines = src.split('\n')
    toks = []                       # (token, line, col)
    for ln, line in enumerate(lines, 1):
        for m in re.finditer(r'\b(try|catch|finally|yield)\b|\{|\}', line):
            toks.append((m.group(0), ln))
    # 1) find every try block and whether its closing brace is followed by catch/finally
    guarded = []                    # (start_line, end_line)
    for i, (t, ln) in enumerate(toks):
        if t != 'try':
            continue
        # the opening brace is the next '{'
        j = i + 1
        while j < len(toks) and toks[j][0] != '{':
            j += 1
        if j >= len(toks):
            continue
        depth = 0
        k = j
        while k < len(toks):
            if toks[k][0] == '{':
                depth += 1
            elif toks[k][0] == '}':
                depth -= 1
                if depth == 0:
                    break
            k += 1
        if k >= len(toks):
            continue
        after = toks[k + 1][0] if k + 1 < len(toks) else ''
        if after in ('catch', 'finally'):
            guarded.append((toks[j][1], toks[k][1]))
    # 2) any yield inside a guarded region is a compile error
    hits = []
    for t, ln in toks:
        if t != 'yield':
            continue
        for a, b in guarded:
            if a <= ln <= b:
                hits.append(ln)
                break
    return hits


def type_bodies(src):
    """Yield (type_name, body_text, line_of_type) for every class/struct/interface body."""
    for m in re.finditer(r'\b(?:class|struct|interface)\s+(\w+)', src):
        brace = src.find('{', m.end())
        if brace < 0:
            continue
        depth = 0
        i = brace
        while i < len(src):
            if src[i] == '{':
                depth += 1
            elif src[i] == '}':
                depth -= 1
                if depth == 0:
                    break
            i += 1
        yield m.group(1), src[brace:i+1], src.count('\n', 0, m.start()) + 1

NOT_A_NAME = {'operator','this','get','set','add','remove','value','if','for','foreach','while',
              'switch','return','new','using','namespace','event','delegate','base','typeof',
              'sizeof','nameof','catch','else','do','lock','fixed','checked','unchecked','throw'}

MODS = r'(?:public|private|protected|internal|static|readonly|const|virtual|override|sealed|' \
       r'abstract|async|extern|new|partial|unsafe|volatile|implicit|explicit)'
TYPE = r'[A-Za-z_][\w<>\[\],.?]*'

# One member per line is this codebase's style, and a line-anchored parse is far more reliable
# than trying to parse C# bodies: every pattern below must start the line, so an expression inside
# a method cannot be mistaken for a declaration.
PATTERNS = [
    ('nested type', re.compile(r'^\s*(?:' + MODS + r'\s+)*(?:class|struct|interface|enum)\s+(\w+)')),
    ('const',       re.compile(r'^\s*(?:' + MODS + r'\s+)*const\s+' + TYPE + r'\s+(\w+)')),
    ('property',    re.compile(r'^\s*(?:' + MODS + r'\s+)*' + TYPE + r'\s+(\w+)\s*\{\s*(?:get|set)')),
    ('method',      re.compile(r'^\s*(?:' + MODS + r'\s+)*' + TYPE + r'\s+(\w+)\s*(?:<[^>]*>)?\s*\(')),
    ('field',       re.compile(r'^\s*(?:' + MODS + r'\s+)*' + TYPE + r'\s+(\w+)\s*(?:=|;)')),
]

def members(body):
    """Member-level declarations, read line by line at depth 1 of the type body."""
    out = []
    depth = 0
    for line in body.split('\n'):
        stripped = line.strip()
        at_member = (depth == 1)
        if at_member and stripped and not stripped.startswith(('//', '#')):
            for kind, rx in PATTERNS:
                m = rx.match(line)
                if m:
                    name = m.group(1)
                    if name and name not in NOT_A_NAME and '.' not in line[:m.start(1)]:
                        out.append((kind, name))
                    break
        depth += line.count('{') - line.count('}')
    return out

def duplicate_members(path):
    """CS0102: no two members of one type may share a name, whatever their kind."""
    src = strip(open(path, encoding='utf-8', errors='replace').read())
    hits = []
    for tname, body, tline in type_bodies(src):
        seen = {}
        for kind, name in members(body):
            if name == tname:
                continue                      # a constructor is not a duplicate member
            if name in seen:
                # two methods with the same name are an overload, which C# allows; any other
                # pair - field/field, field/method, const/method, type/field - is CS0102
                if not (seen[name] == 'method' and kind == 'method'):
                    hits.append((tline, "type '" + tname + "': '" + name + "' is declared twice ("
                                 + seen[name] + " and " + kind + ") - CS0102, compile error"))
            else:
                seen[name] = kind
    return hits


# 3) a member of another class used as if it were local (CS0103). Run 52756039603 lost a whole
#    window to `game.Cam` written inside CavalryHorse, which has no `game`: TestDriver has that
#    shorthand and the class next door does not. The rule is narrow on purpose - it only knows the
#    handful of shorthands that have actually crossed a file boundary - so it cannot cry wolf.
KNOWN_SHORTHANDS = {
    'game': ('GameBootstrap.Instance', 'GameBootstrap game', 'public GameBootstrap game', 'GameBootstrap game;'),
}
def foreign_shorthands(path):
    src = strip(open(path, encoding='utf-8', errors='replace').read())
    hits = []
    for name, decls in KNOWN_SHORTHANDS.items():
        used = [i for i, line in enumerate(src.split('\n'), 1) if re.search(r'(?<![\w.])' + name + r'\s*\.', line)]
        if not used:
            continue
        declared = any(d in src for d in decls) or re.search(r'(?<![\w.])' + name + r'\s*[;=]', src) is not None
        if not declared:
            for ln in used:
                hits.append((ln, "'" + name + "' is used here but never declared in this file - CS0103, "
                                 "compile error (use " + decls[0] + " or pass it in)"))
    return hits


# 4) a Resources path with a doubled segment. "Models/Models/..." is never right: it asks for a
#    folder inside itself and the load silently returns null, which cost two windows today - the dark
#    beast's model in the morning and the horse's LOD2 in the afternoon. A path is built by
#    Models.ResPath now, and any literal that doubles a segment is a bug whether or not it compiles.
DOUBLE_SEGMENT = re.compile(r'"([A-Za-z0-9_]+)/\1/')
def strip_comments(src):
    """Blank comments but KEEP string literals - the rule is about what a string says."""
    out = []
    i, n = 0, len(src)
    while i < n:
        c = src[i]
        if c == '/' and i + 1 < n and src[i+1] == '/':
            while i < n and src[i] != '\n':
                out.append(' '); i += 1
        elif c == '/' and i + 1 < n and src[i+1] == '*':
            while i < n and not (src[i] == '*' and i + 1 < n and src[i+1] == '/'):
                out.append('\n' if src[i] == '\n' else ' '); i += 1
            out.append('  '); i += 2
        elif c in '"\'':
            q = c; out.append(c); i += 1
            while i < n:
                if src[i] == '\\':
                    out.append(src[i]); i += 1
                    if i < n: out.append(src[i]); i += 1
                    continue
                out.append(src[i])
                if src[i] == q: i += 1; break
                i += 1
        else:
            out.append(c); i += 1
    return ''.join(out)

def doubled_paths(path):
    raw = open(path, encoding='utf-8', errors='replace').read()
    src = strip_comments(raw)
    raw_lines = raw.split('\n')          # strip_comments keeps line structure, so indexes line up
    hits = []
    for i, line in enumerate(src.split('\n'), 1):
        if i <= len(raw_lines) and 'prepush:ok' in raw_lines[i-1]:
            continue
        m = DOUBLE_SEGMENT.search(line)
        if m:
            hits.append((i, "path literal repeats a folder ('" + m.group(0) + "') - the load returns null silently"))
    return hits


# 4) a static or readonly modifier on a declaration that sits inside a method (CS0106). Run
#    52781379281 lost a whole build to `static readonly HashSet<string>` written inside a method:
#    C# allows a local function but not a local field with a modifier, and nothing here looked for
#    it. A declaration indented past a method body's own indent is the signal.
LOCAL_MOD = re.compile(r'^(\s{8,})static\s+readonly\s+[A-Za-z_][\w<>\[\],\. ]*\s+[A-Za-z_]\w*\s*(=|;)')

def local_modifiers(path):
    out = []
    lines = open(path, encoding='utf-8', errors='ignore').read().split('\n')
    for i, ln in enumerate(lines, 1):
        if '//' in ln.split('=')[0] and '=' not in ln:
            continue
        m = LOCAL_MOD.match(ln)
        if not m:
            continue
        # only the exact shape that cost the build: `static readonly` written inside a method.
        # A bare `static` or `readonly` field indented this far is normal inside a nested class,
        # and flagging those would make the rule lie twice for every real hit.
        out.append((i, 'static readonly on a declaration inside a method (CS0106 - compile error)'))
    return out

def long_mathf(path):
    """Mathf.Max/Min/Clamp/Abs called with a long literal.

    Unity's Mathf has float and int overloads only, so `Mathf.Max(0L, x)` widens both arguments to
    float and returns float, which cannot be assigned to a long (CS0266). compile_check.sh cannot
    see it: it compiles against stripped assemblies and treats Unity API mismatches as ignorable.
    Cost so far: one run (52833046807, the first build after tonight's upgrade-timer commits), and
    it stopped the build before any proof ran.
    """
    out = []
    src = strip(open(path, encoding='utf-8', errors='ignore').read())
    for m in re.finditer(r'Mathf\s*\.\s*(?:Max|Min|Clamp|Abs)\s*\(', src):
        seg = src[m.end():m.end() + 200]
        depth = 1
        args = ''
        for ch in seg:
            if ch == '(':
                depth += 1
            elif ch == ')':
                depth -= 1
                if depth == 0:
                    break
            args += ch
        if re.search(r'\b\d+L\b', args):
            out.append((src[:m.start()].count('\n') + 1,
                        'Mathf.' + m.group(0).split('.')[1].split('(')[0].strip() +
                        ' with a long literal: no long overload, use System.Math'))
    return out


# Unity 6 marks a few members obsolete-as-error (CS0619). The compile gate cannot see them when the
# stripped player assemblies drop the attribute - which is exactly how run 52996404992 died on
# Object.GetInstanceID() eight minutes into a build. These are named here so the check is a grep and
# not a hope (main, 2026-12-31 18:18 EET: the gate must run what the build runs, and where it cannot,
# it must at least catch the members we already know the build rejects).
OBSOLETE_APIS = [
    ('GetInstanceID(', 'Object.GetInstanceID is obsolete-as-error in Unity 6 (CS0619) - use GetEntityId()'),
]

# A Unity enum member the real assemblies do not have cannot be caught by the compile gate: every
# CS0117 that names a Unity type is filtered out as reference-set noise, and that is exactly how run
# 53016054727 lost its build on HumanBodyBones.RightArm - Unity calls it RightUpperArm. The members
# below are the enum's own, so a name that is not on the list fails here instead of eight minutes
# into CI (main, 2026-12-31 21:05 EET: the gate must catch what the build rejects).
UNITY_ENUM_MEMBERS = {
    'HumanBodyBones': set("""Hips LeftUpperLeg RightUpperLeg LeftLowerLeg RightLowerLeg LeftFoot
        RightFoot Spine Chest Neck Head LeftShoulder RightShoulder LeftUpperArm RightUpperArm
        LeftLowerArm RightLowerArm LeftHand RightHand LeftToes RightToes LeftEye RightEye Jaw
        LeftThumbProximal LeftThumbIntermediate LeftThumbDistal LeftIndexProximal
        LeftIndexIntermediate LeftIndexDistal LeftMiddleProximal LeftMiddleIntermediate
        LeftMiddleDistal LeftRingProximal LeftRingIntermediate LeftRingDistal LeftLittleProximal
        LeftLittleIntermediate LeftLittleDistal RightThumbProximal RightThumbIntermediate
        RightThumbDistal RightIndexProximal RightIndexIntermediate RightIndexDistal
        RightMiddleProximal RightMiddleIntermediate RightMiddleDistal RightRingProximal
        RightRingIntermediate RightRingDistal RightLittleProximal RightLittleIntermediate
        RightLittleDistal LastHumanBone""".split()),
}

def unity_enum_members(path):
    out = []
    for i, line in enumerate(open(path, encoding='utf-8', errors='replace'), 1):
        code = line.split('//')[0]
        for enum, members in UNITY_ENUM_MEMBERS.items():
            idx = 0
            token = enum + '.'
            while True:
                idx = code.find(token, idx)
                if idx < 0:
                    break
                start = idx + len(token)
                end = start
                while end < len(code) and (code[end].isalnum() or code[end] == '_'):
                    end += 1
                member = code[start:end]
                if member and member not in members:
                    out.append((i, f'{enum}.{member} is not a member of the enum (CS0117 - compile error)'))
                idx = end
    return out

def obsolete_api(path):
    out = []
    for i, line in enumerate(open(path, encoding='utf-8', errors='replace'), 1):
        code = line.split('//')[0]
        for token, msg in OBSOLETE_APIS:
            if token in code:
                out.append((i, msg))
    return out

def main():
    root = sys.argv[1] if len(sys.argv) > 1 else 'Assets/Scripts'
    bad = 0
    for dirpath, _, files in os.walk(root):
        for f in sorted(files):
            if not f.endswith('.cs'):
                continue
            p = os.path.join(dirpath, f)
            for ln in check(p):
                print(f'{p}:{ln}: yield inside try/catch or try/finally (CS1626 - compile error)')
                bad += 1
            for ln, msg in duplicate_members(p):
                print(f'{p}:{ln}: {msg}')
                bad += 1
            for ln, msg in foreign_shorthands(p):
                print(f'{p}:{ln}: {msg}')
                bad += 1
            for ln, msg in unity_enum_members(p):
                print(f'{p}:{ln}: {msg}')
                bad += 1
            for ln, msg in obsolete_api(p):
                print(f'{p}:{ln}: {msg}')
                bad += 1
            for ln, msg in doubled_paths(p):
                print(f'{p}:{ln}: {msg}')
                bad += 1
            for ln, msg in local_modifiers(p):
                print(f'{p}:{ln}: {msg}')
                bad += 1
            for ln, msg in long_mathf(p):
                print(f'{p}:{ln}: {msg}')
                bad += 1
    # The unit-height table is generated from the FBX files and read by the bridge, the camera and
    # the proof. A stale table is a wrong reference that looks authoritative, so it is checked here
    # rather than discovered in a run (main, 2027-01-02 02:12 EET).
    import subprocess as _sp
    uh = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'unit_heights.py')
    if os.path.exists(uh):
        r = _sp.run([sys.executable, uh, '--check'], capture_output=True, text=True)
        print(r.stdout.strip())
        if r.returncode != 0:
            bad += 1
    # the real compiler, when this box has one: it is the only check that catches a scope or
    # modifier mistake (CS0103/CS0106) before a run pays for it
    import subprocess
    cc = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'compile_check.sh')
    if os.path.exists(cc):
        r = subprocess.run(['bash', cc], capture_output=True, text=True)
        if r.returncode == 1:
            print(r.stdout.strip())
            bad += 1
        elif r.returncode == 2:
            print(f'compile check skipped: {r.stdout.strip()}')
    if bad:
        print(f'\n{bad} problem(s). See the list above: each one costs a whole run if it reaches CI.')
        return 1
    print('prepush checks: clean')
    return 0

if __name__ == '__main__':
    sys.exit(main())
