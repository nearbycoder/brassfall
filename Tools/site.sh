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

# Keep the master clips in source. Pages can serve smaller encodes at the same
# resolution and cadence. The 60 fps impact clip was already rate limited.
if [[ "${1:-}" == --streaming ]]; then
    for clip in gameplay yard{0..5}; do
        case "$clip" in
            gameplay) cap=6600; quality=(-preset slow -crf 24) ;;
            yard3) cap=5400; quality=(-preset slower -crf 23 -x264-params aq-mode=3) ;;
            *) cap=3940; quality=(-preset slower -crf 23 -x264-params aq-mode=3) ;;
        esac
        ffmpeg -nostdin -loglevel error -y -i "site/media/$clip.mp4" -map 0:v -map '0:a?' \
            -c:a copy -c:v libx264 -pix_fmt yuv420p "${quality[@]}" -maxrate "${cap}k" \
            -bufsize "$((cap*2))k" -movflags +faststart "Builds/Site/media/$clip.mp4"
    done
fi
