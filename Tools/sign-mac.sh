#!/bin/bash
set -eu
cd "$(dirname "$0")/.."
app=Builds/Mac/Brassfall.app
: "${MAC_IDENTITY:?Set MAC_IDENTITY to your Developer ID Application identity}"
for lib in "$app"/Contents/Frameworks/*.dylib; do
    codesign --force --timestamp --options runtime --sign "$MAC_IDENTITY" "$lib"
done
codesign --force --options runtime --timestamp --sign "$MAC_IDENTITY" --entitlements Tools/macos.plist "$app"
codesign --verify --deep --strict --verbose=2 "$app"
