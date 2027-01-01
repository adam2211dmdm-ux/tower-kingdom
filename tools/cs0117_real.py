#!/usr/bin/env python3
"""Decide which CS0117 errors are real.

Why this exists (Instinct, 2026-01-01 14:44 EET): the compile gate dropped the
whole CS0117 family because the stripped player assemblies produce false ones
(Vector3.Scale and friends are missing from the reference set this box compiles
against). Run 53138831245 then failed in CI on a real CS0117 the gate had
dropped - 'UnitImpactFx does not contain a definition for MissingTexture', a
member that exists on the instance class, not on the static factory. A dropped
family is always one real error behind, which is the same lesson the inverted
gate was built on.

The test: for an error "'T' does not contain a definition for 'M'", find the
declaration of T in our own sources and look for M inside that type's brace
block. If M is not in T's block, the error is real and is printed. If M is
there, the error is a reference-set artefact and is dropped.

Reads the compiler output on stdin, prints the real CS0117 lines on stdout.
"""
import re
import sys
import os

ROOT = sys.argv[1] if len(sys.argv) > 1 else "Assets/Scripts"

ERR = re.compile(r"^(?P<file>[^(]+)\((?P<line>\d+),(?P<col>\d+)\): error CS0117: "
                 r"'(?P<type>[^']+)' does not contain a definition for '(?P<member>[^']+)'")

sources = {}
for dirpath, _dirnames, filenames in os.walk(ROOT):
    for fn in filenames:
        if fn.endswith(".cs"):
            p = os.path.join(dirpath, fn)
            try:
                sources[p] = open(p, encoding="utf-8", errors="replace").read()
            except OSError:
                pass


def block_of(text, typename):
    """The brace block of `class typename`, or None."""
    short = typename.split(".")[-1]
    m = re.search(r"\b(?:class|struct|interface|enum)\s+" + re.escape(short) + r"\b", text)
    if not m:
        return None
    i = text.find("{", m.end())
    if i < 0:
        return None
    depth = 0
    for j in range(i, len(text)):
        c = text[j]
        if c == "{":
            depth += 1
        elif c == "}":
            depth -= 1
            if depth == 0:
                return text[i:j + 1]
    return text[i:]


def type_declared(typename):
    """True when one of our files declares this type at all."""
    short = typename.split(".")[-1]
    pat = re.compile(r"\b(?:class|struct|interface|enum)\s+" + re.escape(short) + r"\b")
    return any(pat.search(t) for t in sources.values())


def member_in_type(typename, member):
    """True when `member` is declared inside the type `typename` in our sources."""
    # A type we do not declare is a Unity or framework type: the reference set on this
    # box is stripped, so its errors are the artefacts the family was dropped for.
    if not type_declared(typename):
        return True
    for text in sources.values():
        if typename.split(".")[-1] not in text:
            continue
        blk = block_of(text, typename)
        if blk is None:
            continue
        # Comments are stripped first: a member named in a comment is not a member, and
        # run 53138831245's real error was hidden by exactly that - "missingTexture" appears
        # in a comment inside UnitImpactFx while the member lives on the instance class.
        code = re.sub(r"/\*.*?\*/", " ", blk, flags=re.S)
        code = re.sub(r"//[^\n]*", " ", code)
        # A DECLARATION, not a use: "int MissingTexture { get; private set; }" is a member,
        # "fx.MissingTexture" is a call site. Requiring a type token and a space before the name,
        # and a ; = { or ( after it, is what tells the two apart.
        decl = (r"(?<![.\w])[A-Za-z_][\w<>,\[\]\.]*\s+" + re.escape(member)
                + r"\s*(?:[;={]|\()")
        if re.search(decl, code):
            return True
    return False


seen = set()
for raw in sys.stdin:
    line = raw.rstrip("\n")
    m = ERR.search(line)
    if not m:
        continue
    typename, member = m.group("type"), m.group("member")
    # A Unity or framework type we do not own: leave the family dropped, that is
    # the reason the family was dropped in the first place.
    if typename.split(".")[0] in ("UnityEngine", "UnityEditor", "TMPro", "System", "TMPro_Private"):
        continue
    if member_in_type(typename, member):
        continue
    key = (typename, member)
    if key in seen:
        continue
    seen.add(key)
    print(line)
