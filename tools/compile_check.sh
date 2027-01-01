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
# The rule, from main, 2026-01-01 13:20 EET: a gate that counts only the error codes which have
# already hurt us is always one error behind. It has missed a type error (CS0029, a Vector3 into a
# float) and a typo before it, and each miss cost a run that proved nothing. So the gate is
# INVERTED: every error the compiler reports is counted, and only four families are dropped, each
# with a reason that is a property of this box and not of the code.
#   CS0234, CS0117, CS7069 - the stripped player assemblies have no UnityEngine.Rendering.BlendMode,
#                            no Vector3.Scale, and no matching mscorlib for ReadOnlySpan. The editor
#                            has all three; the player build does not.
#   CS1503                  - MaterialPropertyBlock.SetColor keeps only the int overload there, so a
#                            correct SetColor("_Color", c) reads as "cannot convert string to int".
# Everything else fails the gate, including every family not thought of yet.
# CS0117 is not dropped blindly any more (Instinct, 2026-01-01 14:44 EET): run 53138831245 failed
# in CI on a real CS0117 this gate had dropped - UnitImpactFx.MissingTexture, a member that exists
# on the instance class and not on the static factory. cs0117_real.py keeps the ones where the
# member really is not inside the named type and drops the reference-set artefacts.
NOISE='CS0234|CS7069|CS1503'
CS0117_REAL=$(echo "$OUT" | python3 tools/cs0117_real.py Assets/Scripts)
HITS=$( { echo "$OUT" | grep -E "error CS[0-9]+:" \
       | grep -vE "error ($NOISE):" \
       | grep -vE "error CS0117:" ; echo "$CS0117_REAL"; } \
       | grep -vE '^$' \
       | grep -vE "error CS(1061|0122|0246): [^']*'(UnityEngine|UnityEditor|TMPro|System\.)" \
       | sed -E 's/ \[[^]]*\]$//' | sort -u)
if [ -n "$HITS" ]; then
    echo "$HITS"
    echo
    echo "compile check: FAILED - the errors above are in the code, not the reference set."
    exit 1
fi
# What this gate can and cannot say. It compiles the tree with Roslyn against the STRIPPED player
# assemblies: syntax, scope, and every member of every type of ours are checked. Anything that
# depends on the full Unity API cannot be checked here, because there is no Unity Editor on this
# box - so the green below is NOT a promise that CI will compile. CI is the verdict; this gate only
# stops the mistakes it can see.
echo "compile check: clean for syntax, scope and our own types (CI compile is still the verdict for the Unity API)"
exit 0
