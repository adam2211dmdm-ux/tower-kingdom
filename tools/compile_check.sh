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
# CS0619 is "obsolete member used, and it is an ERROR here". Run 52996404992 lost its build to it:
# Object.GetInstanceID() is obsolete-as-error in Unity 6 and this gate passed the code because the
# stripped player assemblies do not mark it. It is never reference-set noise - the member was found
# and it is banned - so it is counted without filtering.
# Type-mismatch families are counted without filtering (2026-01-01 13:19 EET). Two builds were lost
# to `float sc=lg.transform.lossyScale` - a Vector3 into a float - and this gate passed it because
# CS0029 names no type of ours, only UnityEngine.Vector3 and float. A stripped assembly reports a
# missing member as CS0117/CS1061, never as a conversion error, so these cannot be reference noise.
# CS1503/CS1501/CS0019 are deliberately NOT counted: the stripped assemblies keep only the
# int overload of MaterialPropertyBlock.SetColor, so a correct SetColor("_Color",c) call reads
# as "string to int" here. Conversion errors cannot be faked that way; argument errors can.
HITS=$(echo "$OUT" | grep -E 'error (CS0103|CS0106|CS0116|CS0128|CS0136|CS0161|CS0165|CS0201|CS0841|CS0619|CS1002|CS1003|CS1022|CS1513|CS1519|CS1520|CS1525|CS1529|CS1597|CS8803|CS0029|CS0266)' | sort -u)
# CS0122 is "inaccessible due to its protection level". Run 52932556030 lost its build to exactly
# that: the test driver called BattleManager.AcquireTarget, which is private, and this gate passed it
# because CS0122 was not in any family it counted. A stripped Unity assembly can report CS0122 too,
# so the Unity types are filtered out the same way CS0246 is - a call into a private member of OUR
# own type is a real error and fails here.
PROTECTED=$(echo "$OUT" | grep -E "error CS0122" | sort -u | grep -vE "UnityEngine|UnityEditor|TMPro|System\." || true)
if [ -n "$PROTECTED" ]; then HITS=$(printf '%s\n%s' "$HITS" "$PROTECTED"); fi
MISSING=$(echo "$OUT" | grep -E "error CS0246" | sort -u | grep -vE "UnityEngine|UnityEditor|TMPro|System\.|NUnit" || true)
if [ -n "$MISSING" ]; then HITS=$(printf '%s\n%s' "$HITS" "$MISSING"); fi

# Member errors on OUR OWN types are real errors, not reference-set noise.
# Two runs were lost on 2026-12-31 (52920768967, 52921711342) to CS1061 "Entity does not contain a
# definition for 'id'": this gate had been filtering every CS1061 out, because a stripped Unity
# assembly reports the same code for Mathf.PI and BlendMode. The filter is now by RECEIVER, not by
# error code: if the type that is missing the member is one of ours, the compile fails here.
OURTYPES=$(grep -hoE '(class|struct|enum)[[:space:]]+[A-Za-z_][A-Za-z0-9_]*' "$ROOT"/Assets/Scripts/*.cs \
           | awk '{print $2}' | sort -u)
# The rule, from 2026-12-31 11:35 EET (main): do not enumerate error codes. Ask the one question
# that matters - does this error name one of OUR types? Enumerating codes lost three runs in one
# day (CS1061 on Entity.id, CS0619 on GetInstanceID, CS0122 on AcquireTarget), each found only after
# a build had died. A stripped Unity assembly reports the same codes for its own missing members, so
# the receiver decides, and a Unity type in the message means the reference set is talking.
OURPAT=$(printf '%s\n' "$OURTYPES" | paste -sd'|' -)
OURERR=$(echo "$OUT" | grep -E "error CS[0-9]+:" | grep -E "'(${OURPAT})(\.|')" | sort -u || true)
# the members every MonoBehaviour inherits from UnityEngine.Object: a stripped assembly drops them,
# so an error on one of these is the reference set, not our code
OURERR=$(printf '%s\n' "$OURERR" | grep -vE "'(${OURPAT})\.(name|hideFlags|GetInstanceID|GetHashCode|Equals|ToString|GetType|transform|gameObject|enabled|isActiveAndEnabled|tag)'" || true)
if [ -n "$OURERR" ]; then HITS=$(printf '%s\n%s' "$HITS" "$OURERR"); fi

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
