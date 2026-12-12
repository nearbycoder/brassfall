#!/bin/bash
# Run the Unity camera tests in a separate macOS player. No campaign saves are written.
set -eu
cd "$(dirname "$0")/.."
bash Tools/build.sh Proof
player=Builds/Proof/Brassfall.app/Contents/MacOS/Brassfall
function run_camera_test {
    local label="$1" width="$2" height="$3" direct="$4"
    local output="$PWD/Local/Captures/$label"
    mkdir -p "$output"
    BRASS_PROOF="$output" BRASS_DIRECT="$direct" "$player" -screen-width "$width" -screen-height "$height" \
        -screen-fullscreen 0 -logFile "$output/player.log" >"$output/console.log" 2>&1
    grep -E 'PROOF COMPLETE|DIRECT COMPLETE' "$output/player.log"
}
run_camera_test mouse 1600 900 0
run_camera_test tablet 1024 768 1
run_camera_test wide 1366 768 1
run_camera_test ultrawide 1860 768 1
