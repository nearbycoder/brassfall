#!/bin/bash
set -eu
cd "$(dirname "$0")/.."
mkdir -p Local Builds
unity="${UNITY:-/Applications/Unity/Hub/Editor/6000.3.29f1/Unity.app/Contents/MacOS/Unity}"
for item in "$@"; do
    case "$item" in
        Mac|Proof|Prepare) platform=StandaloneOSX ;;
        Windows) platform=StandaloneWindows64 ;;
        Linux) platform=StandaloneLinux64 ;;
        IOS|Sim) platform=iOS ;;
        Web) platform=WebGL ;;
        Android) platform=Android ;;
        *) echo "Unknown target $item" >&2; exit 1 ;;
    esac
    echo "Building $item"
    "$unity" -batchmode -quit -projectPath "$PWD/Game" -buildTarget "$platform" -executeMethod Release."$item" -logFile "$PWD/Local/$item.log" || { tail -50 "Local/$item.log"; exit 1; }
    # Unity can report a successful player build even when a shader failed.
    if grep -i 'shader error in ' "Local/$item.log"; then
        echo "$item has a failed shader. See Local/$item.log." >&2
        exit 1
    fi
    grep 'BRASSFALL BUILT' "Local/$item.log" || true
done
