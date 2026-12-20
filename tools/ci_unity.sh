#!/usr/bin/env bash
# GitHub Actions only, inside the unityci/editor container: activate the licence, run one job, hand the licence back.
#
#   tools/ci_unity.sh tests      EditMode then PlayMode, categories in CI_EXCLUDE left out
#   tools/ci_unity.sh release    signed .aab through QuietBlocks.EditorTools.BuildAndroid.Aab
#   tools/ci_unity.sh ios        Xcode project through QuietBlocks.EditorTools.BuildIOS.Xcode
#
# Every trap this script steps around cost a CI round on Hypnotic Rings; see unity/_shared/CI.md.
set -uo pipefail

PROJECT_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
LOG_DIR="$PROJECT_ROOT/.logs"
RESULTS_DIR="$PROJECT_ROOT/.artifacts/tests"
UNITY_BIN="/opt/unity/Editor/Unity"
CI_EXCLUDE="${CI_EXCLUDE:-!Endurance;!Device}"
mkdir -p "$LOG_DIR" "$RESULTS_DIR"
# ArtifactPaths would otherwise write under the container's home, outside the workspace
export QUIETBLOCKS_ARTIFACTS="$PROJECT_ROOT/.artifacts"

say()  { printf '  %s\n' "$*"; }
fail() { printf '  FAIL  %s\n' "$*" >&2; }

job="${1:-}"
case "$job" in
  tests|release|ios) ;;
  *) echo "usage: $0 tests | release | ios" >&2; exit 2 ;;
esac

command -v python3 >/dev/null 2>&1 || { apt-get update -qq >/dev/null && apt-get install -y -qq python3 >/dev/null; }

serial="${UNITY_SERIAL:-}"
if [ -z "$serial" ] && [ -n "${UNITY_LICENSE:-}" ]; then
  serial=$(python3 -c '
import base64, os, re, sys
m = re.search(r"<DeveloperData Value=\"([^\"]+)\"", os.environ["UNITY_LICENSE"])
if not m:
    sys.exit("UNITY_LICENSE has no DeveloperData; it is not a .ulf file")
print(base64.b64decode(m.group(1)).decode("latin-1")[4:])
') || exit 1
fi
[ -n "$serial" ] && echo "::add-mask::$serial"
for v in UNITY_EMAIL UNITY_PASSWORD; do [ -n "${!v:-}" ] || { fail "secret $v is not set"; exit 1; }; done
[ -n "$serial" ] || { fail "neither UNITY_LICENSE nor UNITY_SERIAL is set"; exit 1; }

blank=$(mktemp -d); mkdir -p "$blank/Assets"
licence() {
  "$UNITY_BIN" -batchmode -nographics -quit -logFile "$LOG_DIR/licence.log" -projectPath "$blank" \
    -username "$UNITY_EMAIL" -password "$UNITY_PASSWORD" "$@"
}
activated=0
for attempt in 1 2 3 4 5; do
  if licence -serial "$serial"; then activated=1; break; fi
  say "activation attempt $attempt failed; retrying in $((attempt * 15))s"
  sleep $((attempt * 15))
done
if [ "$activated" -ne 1 ]; then
  fail "Unity licence activation failed"
  grep -E "\[Error\]|fatal error|Aborting" "$LOG_DIR/licence.log" 2>/dev/null | tail -20
  exit 1
fi
say "licence activated"
trap 'licence -returnlicense >/dev/null 2>&1 && say "licence returned"' EXIT

unity() {
  local name="$1"; shift
  "$UNITY_BIN" -batchmode -nographics -projectPath "$PROJECT_ROOT" -logFile "$LOG_DIR/$name.log" "$@"
}

summarise() {
  python3 - "$1" "$2" <<'PY'
import sys, os, xml.etree.ElementTree as ET
platform, path = sys.argv[1], sys.argv[2]
if not os.path.exists(path):
    print(f"  {platform}: no results file; the run never reached the test runner"); sys.exit(1)
root = ET.parse(path).getroot()
total, passed, failed, skipped = (int(root.get(k, 0)) for k in ("total", "passed", "failed", "skipped"))
print(f"  {platform}: {passed}/{total} passed, {failed} failed, {skipped} skipped")
for case in root.iter("test-case"):
    if case.get("result") == "Failed":
        msg = (case.findtext("failure/message") or "").strip().splitlines()
        print(f"    FAILED {case.get('fullname')}: {msg[0] if msg else ''}")
sys.exit(1 if failed or total == 0 else 0)
PY
}

tests() {
  local status=0 platform lower filter=()
  [ -n "$CI_EXCLUDE" ] && filter=(-testCategory "$CI_EXCLUDE")
  say "excluded categories: ${CI_EXCLUDE:-none}"
  for platform in EditMode PlayMode; do
    lower=$(echo "$platform" | tr '[:upper:]' '[:lower:]')
    rm -f "$RESULTS_DIR/$lower.xml"
    unity "tests-$lower" -runTests -testPlatform "$platform" "${filter[@]}" -testResults "$RESULTS_DIR/$lower.xml"
    summarise "$platform" "$RESULTS_DIR/$lower.xml" || status=1
  done
  return "$status"
}

strip_bridge() {
  # The live-editor bridge is a dev package and must not ship (same as EchoLocation)
  if grep -q '"com.unity.pipeline"' "$PROJECT_ROOT/Packages/manifest.json"; then
    python3 - "$PROJECT_ROOT/Packages/manifest.json" <<'PY'
import json, sys
path = sys.argv[1]
with open(path) as f:
    manifest = json.load(f)
manifest["dependencies"].pop("com.unity.pipeline", None)
with open(path, "w") as f:
    json.dump(manifest, f, indent=2)
    f.write("\n")
PY
    grep -q '"com.unity.pipeline"' "$PROJECT_ROOT/Packages/manifest.json" \
      && { fail "the live-editor bridge is still in the manifest"; return 1; }
    say "live-editor bridge (com.unity.pipeline) removed for this build"
  fi
}

release() {
  strip_bridge || return 1

  local ks=/tmp/ci-signing/upload.keystore
  mkdir -p /tmp/ci-signing
  cp "$QUIETBLOCKS_KEYSTORE" "$ks" && chmod 600 "$ks" || { fail "could not copy the upload key"; return 1; }
  export QUIETBLOCKS_KEYSTORE="$ks"

  # BuildAndroid.Aab names the bundle QuietBlocks-<version>-<code>.aab, -UNSIGNED when the key is missing
  unity build-release -buildTarget Android -executeMethod QuietBlocks.EditorTools.BuildAndroid.Aab
  local aab
  aab=$(ls "$QUIETBLOCKS_ARTIFACTS"/builds/QuietBlocks-*.aab 2>/dev/null | grep -v UNSIGNED | head -1)
  if [ -z "$aab" ]; then
    fail "no signed bundle produced"
    grep -E "error CS|Exception|BUILD|Build FAILED|Unable to sign" "$LOG_DIR/build-release.log" | tail -40
    return 1
  fi
  say "built $(basename "$aab"), $(stat -c %s "$aab") bytes"
}

ios() {
  strip_bridge || return 1

  local project="$QUIETBLOCKS_ARTIFACTS/builds/ios"
  if ! unity build-ios -buildTarget iOS -executeMethod QuietBlocks.EditorTools.BuildIOS.Xcode \
      || [ ! -d "$project/Unity-iPhone.xcodeproj" ]; then
    fail "no Xcode project produced"
    # Compile errors come early in the log and asset import lines bury them, so print them first
    grep -E "error CS|Quiet Blocks|Error building|BuildFailedException|executeMethod|compiler errors|Aborting" \
      "$LOG_DIR/build-ios.log" | awk '!seen[$0]++' | head -40
    echo "  --- end of the Unity log ---"
    grep -v "^Importing " "$LOG_DIR/build-ios.log" | tail -60
    return 1
  fi
  say "exported the Xcode project"
}

"$job"
