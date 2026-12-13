#!/bin/bash
# Local macOS QA player. Proof commands do not run in shipping builds.
set -eu
cd "$(dirname "$0")/.."
bash Tools/build.sh Proof
player=Builds/Proof/Brassfall.app/Contents/MacOS/Brassfall
root="$PWD/Local/Captures"
function run_camera_test {
    local label="$1" width="$2" height="$3" scenario="$4" expected="$5"
    local output="$root/$label"
    mkdir -p "$output"
    printf 'Testing %s at %sx%s\n' "$label" "$width" "$height"
    BRASS_PROOF="$output" BRASS_TEST="$scenario" BRASS_DIRECT="${6:-0}" BRASS_LEFT="${7:-0}" \
        "$player" -screen-width "$width" -screen-height "$height" -screen-fullscreen 0 \
        -logFile "$output/player.log" >"$output/console.log" 2>&1 || {
            tail -32 "$output/player.log";return 1;
        }
    if grep -E 'PROOF ERROR|Exception:|Shader error|BUDGET NOT REACHED|OFF FAILED' "$output/player.log"; then return 1; fi
    grep -E "$expected" "$output/player.log"
}
run_camera_test mouse 2560 1440 check "PROOF COMPLETE"
run_camera_test tablet 1024 768 check "DIRECT COMPLETE" 1
run_camera_test wide 1366 768 check "DIRECT COMPLETE" 1
run_camera_test ultrawide 1860 768 check "DIRECT COMPLETE" 1
run_camera_test left 1600 720 check "DIRECT COMPLETE" 1 1
run_camera_test impact 1920 1080 impact "IMPACT VERIFIED motion=True"
run_camera_test touch 1600 720 impact "IMPACT VERIFIED motion=True" 1
BRASS_STILL=1 run_camera_test still 1024 768 impact "IMPACT VERIFIED motion=False" 1
run_camera_test recoil 1600 900 rebound "REBOUND VERIFIED 24"
run_camera_test gamepad 1366 768 pad "GAMEPAD VERIFIED"
BRASS_AUDIO=1 run_camera_test mix 1366 768 audio "MIX VERIFIED"
run_camera_test effects 1920 1080 stress "SPALL VERIFIED"
run_camera_test profiles 1600 720 opening "OPENINGS VERIFIED 30" 1
BRASS_SCENES=1 run_camera_test campaign 1920 1080 run "WALK VERIFIED" 1
BRASS_INPUT="$root/campaign" run_camera_test routes 1600 720 route "ROUTES VERIFIED.*cube 102" 1
BRASS_INPUT="$root/campaign" run_camera_test inventory 1920 1080 inventory "INVENTORY VERIFIED"
BRASS_INPUT="$root/campaign" run_camera_test inventoryTouch 1024 768 inventory "INVENTORY VERIFIED" 1
test "$(grep -c 'ROUTES VERIFIED' "$root/routes/player.log")" -eq 10
echo "All yard checks passed."
