#!/bin/bash
# Runs Unity headless on this project (close the Editor first; one job at a time).
#   Tools/unity_batch.sh method BuildWorlds            a builder: PerfumeSetup.<name>
#   Tools/unity_batch.sh test EditMode|PlayMode [filter]
#   Tools/unity_batch.sh review Capture_Bookmarks <folder>   also Measure_World, Record_MojaveGhostVisit,
#                                                    Record_MojaveInteractions, Sample_SessionFile, Preview_Distance
# UNITY = path to the Unity 6000.3.26f1 executable (default: the Mac Hub path). Logs and results go to Logs/batch/.
cd "$(dirname "$0")/.." || exit 1
UNITY="${UNITY:-/Applications/Unity/Hub/6000.3.26f1/Unity.app/Contents/MacOS/Unity}"
OUT="$PWD/Logs/batch"; mkdir -p "$OUT"
COMMON=(-batchmode -projectPath "$PWD" -buildTarget Android)
tests() {
  local platform="$1" filter="$2" name="$3" args
  args=(-runTests -testPlatform "$platform" -testResults "$OUT/$name.xml" -logFile "$OUT/$name.log")
  [ -n "$filter" ] && args+=(-testFilter "$filter")
  "$UNITY" "${COMMON[@]}" "${args[@]}"; code=$?
  echo "$name exit $code (0 = all passed)"
  grep -o '<test-run [^>]*' "$OUT/$name.xml" | grep -oE '(total|passed|failed|skipped)="[0-9]+"' | tr '\n' ' '; echo
  grep -A2 "<failure>" "$OUT/$name.xml" | grep CDATA | grep -v "child tests" | cut -c1-400
}
case "$1" in
  method) "$UNITY" "${COMMON[@]}" -quit -executeMethod "PerfumeSetup.$2" -logFile "$OUT/$2.log"; code=$?; echo "$2 exit $code"
          grep -hE "error CS|\[Perfume\] =====|SCAN FAIL|SCAN RESULT|BUILD |with errors|Mojave (land turn|flora)" "$OUT/$2.log" | sort -u;;
  test) tests "$2" "$3" "$2";;
  review) mkdir -p "$3"; export PERFUME_REVIEW_DIR="$3" PERFUME_PERF_REPORT="$OUT/perf"; tests PlayMode "Performance.Tests.WorldReview.$2" "$2";;
  *) sed -n 2,8p "$0"; exit 2;;
esac
# Files Unity rewrites as a side effect; they are not part of any change.
git checkout -q -- ProjectSettings/ProjectSettings.asset ProjectSettings/QualitySettings.asset "Assets/Perfume/Fonts/Jost SDF.asset" Assets/Perfume/Materials/M_Particle_Dot.mat Docs/stills
exit $code
