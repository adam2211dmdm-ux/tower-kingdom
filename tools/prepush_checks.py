#!/usr/bin/env python3
"""Checks that have cost this project a whole CI run each, run before a push.

1. yield inside a try that has a catch or a finally (CS1626). C# forbids it in an iterator, and
   it is a compile error, so the entire run is wasted: the proof never starts. Cost so far: two
   runs (9381ba5's twokind fix, and run 17's Mixamo proof section).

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
    if bad:
        print(f'\n{bad} problem(s). A yield cannot live inside a try that has a catch or a finally.')
        return 1
    print('prepush checks: clean')
    return 0

if __name__ == '__main__':
    sys.exit(main())
