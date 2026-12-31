#!/usr/bin/env bash
# A real C# compile of Assets/Scripts, without Unity and without a push.
#
# Two builds were lost to errors a compiler catches in seconds: CS0106 (static readonly inside a
# method) and CS0103 (a local function called from another method). Neither is visible to a text
# check, so this compiles the scripts with Roslyn against the UnityEngine assemblies taken from a
# player build.
#
# What it proves: the scripts PARSE and RESOLVE - names, scopes, modifiers, missing braces. That is
# the whole class of mistake that has cost runs here.
# What it cannot prove: anything that depends on the real Unity assemblies. The player build ships
# STRIPPED assemblies, so Mathf.PI, Mathf.Deg2Rad and UnityEngine.Rendering.BlendMode read as
# missing. Those errors (CS0117, CS0234, CS1061 on Unity types) are expected and are filtered out;
# the exit status only counts the syntax and scope families below.
#
# Needs, once per box:
#   /home/sandbox/.dotnet                       (dotnet-install.sh --channel 8.0)
#   /tmp/refs/*.dll                             (unzip the linux-player artifact's
#                                                TowerKingdom_Data/Managed/* into it)
set -u
ROOT=$(cd "$(dirname "$0")/.." && pwd)
WORK=/tmp/tkcheck
DOTNET=/home/sandbox/.dotnet/dotnet
[ -x "$DOTNET" ] || { echo "compile check: no dotnet at $DOTNET - install it once with dotnet-install.sh --channel 8.0 --install-dir /home/sandbox/.dotnet --no-path"; exit 2; }
ls /tmp/refs/UnityEngine.CoreModule.dll >/dev/null 2>&1 || { echo "compile check: no Unity assemblies in /tmp/refs - unzip a linux-player artifact's TowerKingdom_Data/Managed/* there"; exit 2; }
mkdir -p "$WORK/src"
rm -f "$WORK/src"/*.cs
cp "$ROOT"/Assets/Scripts/*.cs "$WORK/src"/
# The player assemblies are STRIPPED, so a few members the real Unity assemblies have read as
# missing and stop the compile before it reaches the file that matters. These three are constants
# with fixed values; substituting them in the copy keeps the compile going without touching the tree.
python3 - "$WORK/src" <<'PYSUB'
import glob, sys
for p in glob.glob(sys.argv[1] + '/*.cs'):
    s = open(p).read(); o = s
    for a, b in (('Mathf.PI', '3.14159265f'), ('Mathf.Deg2Rad', '0.0174532925f'), ('Mathf.Rad2Deg', '57.29578f')):
        s = s.replace(a, b)
    if s != o: open(p, 'w').write(s)
PYSUB
[ -f "$WORK/tkcheck.csproj" ] || { echo "compile check: $WORK/tkcheck.csproj is missing"; exit 2; }
OUT=$(cd "$WORK" && DOTNET_CLI_TELEMETRY_OPTOUT=1 "$DOTNET" build -v q --nologo 2>&1)
# the families that mean the code itself is wrong, not the reference set
# CS0246 is "type or namespace not found". A missing Unity type is filtered by the reference set,
# but a missing type of OUR OWN is exactly the error that lost the build on 2026-12-31 01:32 EET
# (Models.LodChild written as LodChild in TestDriver). It is reported, and only a name that is not
# a Unity type fails the check, so a stripped assembly cannot make this cry wolf.
HITS=$(echo "$OUT" | grep -E 'error (CS0103|CS0106|CS0116|CS0128|CS0136|CS0161|CS0165|CS0201|CS1002|CS1003|CS1022|CS1513|CS1519|CS1520|CS1525|CS1529|CS1597|CS8803)' | sort -u)
MISSING=$(echo "$OUT" | grep -E "error CS0246" | sort -u | grep -vE "UnityEngine|UnityEditor|TMPro|System\.|NUnit" || true)
if [ -n "$MISSING" ]; then HITS=$(printf '%s\n%s' "$HITS" "$MISSING"); fi
if [ -n "$HITS" ]; then
    echo "$HITS"
    echo
    echo "compile check: FAILED - the errors above are in the code, not the reference set."
    exit 1
fi
echo "compile check: clean (syntax and scope only; Unity API mismatches from the stripped player assemblies are ignored)"
exit 0
