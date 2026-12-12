#!/bin/bash
set -eu
cd "$(dirname "$0")/.."
test -f Builds/Web/Build/Web.wasm
mkdir -p Builds/Site/play
cp -R site/. Builds/Site/
cp -R Builds/Web/Build Builds/Site/play/
touch Builds/Site/.nojekyll
