#!/bin/bash
set -eu
cd "$(dirname "$0")/../Builds"
mkdir -p Release
export COPYFILE_DISABLE=1
ditto -ck --keepParent Mac/Brassfall.app Release/Brassfall-Mac.zip
(cd Windows && zip -q -r ../Release/Brassfall-Windows.zip . -x '*.DS_Store' '*DoNotShip*')
tar --exclude='.DS_Store' -czf Release/Brassfall-Linux.tar.gz -C Linux .
cp Android/Brassfall.apk Release/Brassfall-Android.apk
ditto -ck --keepParent Simulator/Brassfall.app Release/Brassfall-iOS-Simulator.zip
(cd Release && shasum -a 256 Brassfall-* > SHA256SUMS.txt)
