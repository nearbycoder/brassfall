#!/bin/bash
set -eu
cd "$(dirname "$0")/.."
mkdir -p Local
M="${MONO_HOME:-/Applications/Unity/Hub/Editor/6000.3.29f1/Unity.app/Contents/Resources/Scripting/MonoBleedingEdge}"
"$M/bin/mono" "$M/lib/mono/4.5/csc.exe" -nologo -optimize+ -out:Local/Check.exe Game/Assets/Scripts/Core/*.cs Tools/Playtest.cs Tools/Check.cs
"$M/bin/mono" Local/Check.exe
if [[ "${1:-}" == --perks ]]; then
    "$M/bin/mono" "$M/lib/mono/4.5/csc.exe" -nologo -optimize+ -out:Local/Perks.exe Game/Assets/Scripts/Core/*.cs Tools/Playtest.cs Tools/Perks.cs
    "$M/bin/mono" Local/Perks.exe
fi
if [[ "${1:-}" == --orders ]]; then
    "$M/bin/mono" "$M/lib/mono/4.5/csc.exe" -nologo -optimize+ -out:Local/Orders.exe Game/Assets/Scripts/Core/*.cs Tools/Playtest.cs Tools/Orders.cs
    "$M/bin/mono" Local/Orders.exe
fi
if [[ "${1:-}" == --designs ]]; then
    "$M/bin/mono" "$M/lib/mono/4.5/csc.exe" -nologo -optimize+ -out:Local/Designs.exe Game/Assets/Scripts/Core/*.cs Tools/Playtest.cs Tools/Designs.cs
    "$M/bin/mono" Local/Designs.exe
fi
