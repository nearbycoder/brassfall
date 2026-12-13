#!/bin/bash
set -eu
cd "$(dirname "$0")/.."
test -f Builds/Web/Build/Web.wasm
node Tools/catalog.cjs --check
mkdir -p Builds/Site/play
cp -R site/. Builds/Site/
cp -R Builds/Web/Build Builds/Site/play/
# The inspection viewer reads the same Blender vertex streams as the Unity player.
mkdir -p Builds/Site/media/models
cp Game/Assets/Resources/Meshes/gun[0-5].bytes Builds/Site/media/models/
touch Builds/Site/.nojekyll
