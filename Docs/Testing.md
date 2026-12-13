# Reforge playtest notes · 1.8.0

The tests measure time to a purchase, how long a player might wait for the next one, whether upgrades change play, and whether progress survives an update. A bot can find an empty shop or a stalled run. A human playtest is still needed to judge how satisfying each choice feels.

## Reproduce the checks

From the project root, use Unity 6000.3.29f1. Set `MONO_HOME` and `UNITY` if the editor is outside the default macOS Hub path.

~~~sh
bash Tools/test.sh
bash Tools/test.sh --designs
bash Tools/test.sh --orders
bash Tools/test.sh --perks
node Tools/catalog.cjs --check
bash Tools/proof.sh
~~~

The first five commands run without rendering. The fourth checks all 243 perk combinations. The last builds a macOS test player and writes captures under `Local/Captures`. The complete audio check needs a local [sound bank](Sound.md). The test runner and promotional capture tools compile only with `BRASS_CAPTURE`.

## The first five cubes

Thirty touch profiles played the opening in the Unity test player. They used all three starting choices and all four modes. They followed moving marks with delays and pointing errors, occasionally overcorrected, walked to the counter and returned to their starting positions. Each profile equipped another gun, spent cash and chips, then reloaded its save.

| Metric | Minimum | Median | Maximum |
| --- | ---: | ---: | ---: |
| First purchase, including the walk | 5.4 s | 8.4 s | 12.4 s |
| First five cubes cleared | 42.3 s | 77.0 s | 148.7 s |
| Cash ranks bought | 11 | 14 | 17 |
| Mods fitted | 8 | 9 | 10 |

The first visit was scheduled 5–12 seconds into the run. Return visits were scheduled every 12–30 seconds when something was available. Time in paused menus is excluded. These are simulated inputs, separate from the Android emulator test.

## Time between upgrades

The [simulation](../Tools/Playtest.cs) counts a new opportunity when a chip drops or a rank becomes affordable. Simultaneous opportunities count once. These six strategies trade at the counter coordinates without travel time. Most shop at least 20 seconds apart. The fast Osprey strategy checks every two seconds and also chases supplies.

| Starter → main choice | Mode | First chip | Median gap | 95th percentile | Longest gap | Finish |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| Rook | Blitz | 8.0 s | 11.7 s | 21.1 s | 33.4 s | 84.7 min |
| Jackal | Salvager | 4.0 s | 12.3 s | 22.4 s | 40.0 s | 91.7 min |
| Harrier | Seismic | 3.7 s | 8.9 s | 21.0 s | 32.3 s | 78.1 min |
| Jackal → Mammoth | Blitz | 3.5 s | 9.1 s | 21.0 s | 28.0 s | 76.6 min |
| Harrier → Osprey | Scout | 3.4 s | 8.4 s | 19.7 s | 23.8 s | 55.2 min |
| Harrier → Atlas | Blitz | 3.7 s | 9.1 s | 21.0 s | 37.1 s | 77.7 min |

Every strategy collected all 216 mods, 144 ranks and five perks. The six strategies earned enough for a first rank after 0.6–1.5 seconds. The separate [perk sweep](../Tools/Perks.cs) used accurate aim and aggressive spending. It finished in 50.64–61.37 minutes. Its earliest final cash purchase was at 45.37 minutes. This measures tested paths only. No timer forces a minimum run length.

## Whole runs in Unity

The bot projected marks through the first-person camera, walked the actual floor route, used every gun, bought at the machine and replayed the saved input log at the end. It went to the machine after seven seconds, then revisited once 22 seconds had passed and it had something to buy. It also checked the counter before the last break. The first five cubes took 48.9 seconds. Each run produced 102 breaks, 204 skin changes and a full collection.

| View | Simulated minutes | Visits | Aim projections | Projections off target |
| --- | ---: | ---: | ---: | ---: |
| 1920 × 1080 touch | 72.55 | 189 | 124,055 | 2 |
| 1600 × 900 mouse | 72.84 | 190 | 124,587 | 0 |
| 1600 × 720 left-handed touch | 72.50 | 189 | 123,993 | 0 |

A separate route test reached the vendor from 158 positions at ten cube sizes. The longest sprint took 8.3 seconds. Checks also cover walking away from a counter, trying to spend from outside service range and a committed burst stripping a skin after the fire button was released.

## What moves when you hit the cube

[Watch the first cube at 60 fps with the camera locked](https://nearbycoder.github.io/brassfall/media/impact.mp4?v=1.8.0). The uncut capture recorded 11.0 cm of peak movement and 5.4° of rotation, both skin changes and the larger replacement. To reproduce the frames with the test player, run the following after the proof build.

~~~sh
BRASS_TEST=closeup BRASS_PROOF="$PWD/Local/Closeup" \
  Builds/Proof/Brassfall.app/Contents/MacOS/Brassfall \
  -screen-fullscreen 0 -screen-width 1920 -screen-height 1080
~~~

- A single off-center impact was tested on the left and right of all four faces at 30, 60 and 120 fps. In all 24 trials the block moved inward 7.6–8.4 cm, turned in the expected direction and rebounded. The camera stayed still. After one second the spring was within 2 mm and 0.08° of rest.
- The sustained impact check recorded peaks of 12.5 cm and 5.9°. A miss and the test with world motion switched off produced no hit impulse.
- The projected mark stayed attached through the motion. Particle tests reached the four limits of 640, 1,500, 3,200 and 4,800, then produced an empty particle mesh at zero.
- The player loaded 23 effects and six music tracks and verified playback overlap. The Blender check compared 17 models with 88,928 triangles to the exported meshes.

## Purchases, challenges and saves

- [Designs.cs](../Tools/Designs.cs) buys each mod and compares it with a mod for an unused gun that costs the same. Both receive the same shared power bonus. All 216 showed an additional observable effect. This checks each effect individually, without claiming to cover every possible combination.
- Inventory tests at six points in the run checked stats, active and stored effects, all shelves and perks with a mouse and touch. With 216 fitted, 120 individual effects apply to the current build. All 216 count toward the 86.4% shared bonus.
- Work order runs collected 48 stamps by chasing marks, 60 with supply pickups and all 90 with deliberate collection. Deferring objectives and using overtime also produced 90.
- Replay checks cover versions 1–4 and the current format. Forty additional saves generated with the prior rules covered active, locked, cleared, perk-pending and completed campaigns. A fifth-core save reached cube 014 with Jackal equipped, 47 rounds, $216,622, 25 ranks, 12 stamps and 28 earned chips. Two cash upgrades were affordable immediately.
- Tests reject invalid transitions, modified records, duplicate mod purchases, locked equipment, unearned perks and spending away from the machine. Idling and repeatedly hitting a depleted face with outstanding marks paid nothing. This is an offline game. Local replay checks cannot prevent someone from modifying their own copy.

## Devices and input

An ARM64 Android emulator ran signed 1.7 and 1.8 packages. Updating in place preserved the old save. Touch checks covered a fresh start, firing, changing equipment, walking to the machine, fitting mods and ranks, switching modes, closing the process and checking the loadout on return.

The macOS Unity player covered mouse, keyboard, tablet, ultrawide and mirrored touch layouts. A virtual Unity gamepad navigated settings, movement, the Exchange, Armory and Loadout. Disconnecting paused the game. Browser checks used a standard-mapped virtual controller and a separate keyboard and pointer session. WebGL switched to 3840 × 2160, 2560 × 1440 and back to native. Site checks covered 13 widths from 320 to 1920 pixels, 12 guide chapters, six backdrop videos, both gameplay clips, the live models, all 18 catalog shelves and the Android download link.

The Apple silicon Simulator build reached the title screen. Xcode also built the device project. The public iOS archive targets Simulator only. Windows and Linux were cross-built and their archives checked on macOS. Physical phones, physical controllers and native Windows and Linux play were not tested.
