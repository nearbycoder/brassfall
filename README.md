# Brassfall

**[Play now](https://nearbycoder.github.io/brassfall/play/)** · [Website](https://nearbycoder.github.io/brassfall/) · [Download a build](https://github.com/nearbycoder/brassfall/releases/latest) · [Playtest results](Docs/Testing.md)

A single-player incremental FPS built in Unity and Blender. Start at Pine Ridge with a Rook and a 3,900 HP cube. Work through 30 stages in six sectors, earn six guns, and take down the last Citadel at Dead Signal.

**[Watch the 24-second gameplay reel](https://nearbycoder.github.io/brassfall/media/gameplay.mp4)** · [Test your controller](https://nearbycoder.github.io/brassfall/#controls) · [Turn the models](https://nearbycoder.github.io/brassfall/#armory)

## Anvil · 1.7

![Brassfall at Pine Ridge](site/media/title.webp)

Open the illustrated ticket on the title screen to see the six yards. Each shift tracks five cores. The first five Citadels also show the perk you claimed. You can look ahead without moving your save.

Turn the six rebuilt models in the Armory. Their silhouettes appear beside the names, and the inspection lights stay on even in Night Watch. Look for the mill seal on Mammoth and the copper wheel on Atlas.

![The Armory with Harrier on display](site/media/armory.webp)

For fewer labels in combat, set **Settings → HUD → HUD layout** to **Focus**. On phones and tablets, **Settings → Controls → Left-handed touch** moves the stick to the right and the fire, aim and jump controls to the left.

[All 30 Anvil passes and playtest findings](Docs/Anvil.md)

## Spall · 1.6

Watch the plates buckle, vent steam and shower the yard with metal. Each of the six guns leaves a different pattern. A final hit sends a wave through 25 plates. The last second of the [gameplay reel](https://nearbycoder.github.io/brassfall/media/gameplay.mp4) shows the fall of Dead Signal.

The armor gauge has a segment for each layer. Look down for the overdrive dial, ammunition and pinned rank. Open the Workshop to compare the next stat with the current one and see how much cash remains. Each permanent perk has its own printed insignia.

Choose **Settings → Effects** to set a limit of 640 to 4,800 particles or leave it on Automatic. Smoke and metal fragments have separate switches. Turn down Impact particles for a quieter yard.

[30 effects passes, 10 interface passes and test results](Docs/Spall.md)

## Aftershock · 1.5

A single Rook hit kicks a number off the armor. A burst builds a running total. Follow the mark as it jumps, keep your streak alive and watch the last hit hang in the air as the core falls apart.

![A burst hits the mark in Dust Basin](site/media/stage06.webp)

Pause to read the three work orders for your current core. Chase a streak, complete a rotating objective and collect salvage. Each stamp counts toward a new color for critical hits. All 90 are optional. Your current campaign holds the stamps, and starting over clears them.

Choose **Settings → Damage** to try Burst, Compact or Totals. Adjust size, switch labels and particles independently, and select an earned ink. The default follows the newest unlock. You can hide the order tracker under HUD.

[All 30 passes and the playtest findings](Docs/Aftershock.md)

## Your first hour

The Rook starts at 1 base power with 8 rounds and 2 shots per second. Follow the meter above Upgrades. The first $796 buys Impact, raising base power to 1.5. Overclock adds one shot per second to the starter. Buy Capacity to extend a magazine by five rounds. Keep hitting the core to build bonus damage from heat in longer fights. Heat resets on each new core.

There are 144 ranks across eight upgrade tracks. The fastest of the six test strategies bought its final rank 60.8 minutes into the campaign. Play at your own pace. There is no required wait. Loading an earlier campaign preserves its credits, ranks and progress, then applies the new equipment stats.

## Black Iron

[30 iterations and bot results](Docs/BlackIron.md) · [Music and sound](Docs/Sound.md)

Follow the arc between marks. Catch the next mark before the line goes dark three times to send a fault through the armor. Each of the six yards has its own machinery, weather and music.

| First issued | Gun | Firing rhythm |
| ---: | --- | --- |
| 01 | Rook | Hold for steady fire or tap on beat for stronger mark hits. |
| 03 | Jackal | Each press commits a pair. |
| 06 | Harrier | Steer through three hits. The third earns extra damage on a mark. |
| 10 | Mammoth | A five-point fan can earn one mark per blast. |
| 14 | Osprey | Hold to full charge or release early for a partial hit. |
| 19 | Atlas | Continuous fire builds speed. The flywheel coasts briefly on release. |

![The illustrated upgrade work order](site/media/shop.webp)

Open Settings from the title or pause screen. Video offers four presets, antialiasing, frame limits and 720p, 1080p, 1440p and 2160p modes. Choose Apply Video and check the rendering readout. Devices can constrain the actual output. Fullscreen and vertical sync controls are desktop-only. Set individual sound levels under Audio. Controls, HUD and Effects cover aim, crosshair, automatic overdrive, hit feedback, animation and weather.

## The range

Each core grows taller. The first stands 2.1 meters high. The last rises 38.8 meters above the concrete. Track the rings across scorched armor as bright fractures reveal the damage. Move freely through the yard. Walk up to the armor, sprint around a corner or back up until you can see two faces. Each side has its own target ring. All four share the same health bar and mark requirements.

| Core 01 · Pine Ridge | Core 10 · Dust Basin | Core 30 · Dead Signal |
| --- | --- | --- |
| ![First core](site/media/stage01.webp) | ![Second Citadel](site/media/stage10.webp) | ![Final Citadel](site/media/stage30.webp) |

## How to play

- Hold fire on a moving bullseye. It jumps after a few hits. Keep following it to build a streak and charge overdrive.
- Land eight marked hits on a layer to knock loose a green canister. Run to it before the 14-second timer ends or the layer breaks. Each canister pays once.
- Shoot supply drones for credits and a refill. Orange drones also add an airstrike to your next bullseye.
- Open Upgrades, select the part on the left and use Install on the work order. Your eight upgrade tracks carry across the armory. Impact starts pinned. Pin another available rank to track its price and fit it from the yard. You still choose when to spend your credits.
- Each armor layer requires damage and a minimum number of marked hits. When the locks appear, shoot them in order. Lock shots use no ammo.
- Every fifth core has five layers. Pick one of three permanent perks after each of the first five Citadels.

## Controller, keyboard and touch

Press a button or move a stick to take over with a gamepad. Native players use the Unity Input System. The browser accepts standard-mapped pads. The prompts use Xbox button positions. A is the bottom face button, B is right, X is left and Y is top.

| Action | Gamepad | Keyboard and mouse | Touch |
| --- | --- | --- | --- |
| Move | Left stick | WASD or arrow keys | Drag on the left |
| Sprint | Hold left stick click | Hold Shift while moving | Push past the stick ring |
| Jump | A | Space | Jump |
| Look | Right stick | Move mouse | Drag on the right |
| Fire | RT | Left button | Hold or drag Fire |
| Zoom | LT | Hold right button | Toggle Zoom |
| Face nearest panel | Press right stick | F | Find |
| Reload | X | R | Tap ammo counter |
| Workshop | D-pad up or View | Tab or U | Upgrades |
| Fit pinned rank | D-pad down | X | Tap the pin |
| Armory | Y | Q | Armory |
| Switch guns | LB / RB | 1–6 | Equip in Armory |
| Manual overdrive | D-pad right | E | Tap meter |
| Pause | Menu or B | Esc | Pause |

Use the arrow keys to move through menus, Enter to select and Esc to go back. In Settings use Page Up and Page Down to change tabs and Left and Right to adjust values. In the Workshop press X to pin the highlighted upgrade.

Use the D-pad or left stick to navigate, A to select and B to go back. In the Workshop use X to pin a rank and A to install it. In the Armory use the right stick to turn the model. Disconnecting the active controller pauses the yard.

In Settings use LB and RB to switch tabs, up and down to select a row, and left and right to adjust. X resets the current tab. B saves and returns. The Gamepad tab has separate look speed, zoom speed, radial dead zone and vertical inversion.

![Controller tuning](site/media/padSettings.webp)

Desktop and browser play start with mouse look. If your browser asks, click in the game to capture the mouse. Esc pauses and releases it. In Settings → Controls, tune the field of view, look speed and zoom sensitivity. Optional cursor aim lets you point directly at targets and drag with the right button to turn.

Pausing and opening menus preserve your position. Each new stage or newly loaded campaign starts at a safe distance from the core. The game saves locally every 15 seconds of active play, when opening the Workshop or Armory, on purchases, on stage changes and when paused. Pause before closing the app or browser tab to keep your latest hits. Each device or browser keeps its own campaign.

## Get a build

| Platform | Package |
| --- | --- |
| [Windows](https://github.com/nearbycoder/brassfall/releases/latest/download/Brassfall-Windows.zip) | x64. Extract the whole ZIP, then open Brassfall.exe. |
| [macOS](https://github.com/nearbycoder/brassfall/releases/latest/download/Brassfall-Mac.zip) | Intel and Apple silicon. Signed with Developer ID. Gatekeeper may warn because the app has not been notarized. |
| [Linux](https://github.com/nearbycoder/brassfall/releases/latest/download/Brassfall-Linux.tar.gz) | x86-64. Extract the archive, then run ./Brassfall.x86_64. |
| [Android](https://github.com/nearbycoder/brassfall/releases/latest/download/Brassfall-Android.apk) | Signed ARM64 APK. Android 8 or newer. |
| [iOS Simulator](https://github.com/nearbycoder/brassfall/releases/latest/download/Brassfall-iOS-Simulator.zip) | Apple silicon Mac with Xcode. Drag the extracted .app into a booted iOS Simulator. |

On an iPhone or iPad, use the landscape browser game or sign a device build in Xcode. There is no public TestFlight or App Store release.

## Build from source

Use Unity 6000.3.29f1 with the modules for your targets. Open the Game directory in Unity Hub, load Assets/Brassfall.unity and press Play. Session starts the scene at runtime. The Brassfall menu builds players. The shell scripts default to the macOS Hub install and support a custom UNITY executable path.

~~~sh
bash Tools/test.sh
bash Tools/build.sh Mac Windows Linux Android Web IOS Sim
bash Tools/site.sh
~~~

Builds land in Builds/. The last command combines the static site, the six model files used for live inspection and the WebGL build in Builds/Site for deployment. The source branch excludes generated players and signing material. A phone build needs the iOS Unity module and Xcode. Open Builds/iOS/Unity-iPhone.xcodeproj, select a signing team and an available bundle identifier, then run on your device. Sim exports a separate Apple silicon Simulator project. Put the compiled Simulator app in Builds/Simulator/Brassfall.app before using Tools/package.sh.

For your own Android releases, set BRASS_KEYSTORE and BRASS_KEY_PASS for a signing key with alias brassfall. Keep your signing material outside the repository. With no key configured Unity uses debug signing. On macOS, set MAC_IDENTITY to your Developer ID Application identity and run Tools/sign-mac.sh before packaging.

## Change the game

| Path | Contents |
| --- | --- |
| [Range.cs](Game/Assets/Scripts/Core/Range.cs) | Stage rules, damage, motion, events, equipment and economy |
| [Record.cs](Game/Assets/Scripts/Core/Record.cs) | Versioned input log and replay validation |
| [Session.cs](Game/Assets/Scripts/Session.cs) | Input, session flow and persistence |
| [Controller.cs](Game/Assets/Scripts/Controller.cs) | Gamepad input, menus and analog movement |
| [Salvage.cs](Game/Assets/Scripts/Salvage.cs) | Landing sites, canister animation, bearing and collection |
| [Locomotion.cs](Game/Assets/Scripts/Locomotion.cs) | Player movement, collisions, camera controls and touch gestures |
| [Presentation.cs](Game/Assets/Scripts/Presentation.cs) | First-person view, animated equipment and debris |
| [Mix.cs](Game/Assets/Scripts/Mix.cs) | Audio channels and two-player music transitions |
| [Options.cs](Game/Assets/Scripts/Options.cs) | Video, audio, aim, HUD and effects preferences |
| [Orders.cs](Game/Assets/Scripts/Core/Orders.cs) | Optional challenges, overtime and ink milestones |
| [Impacts.cs](Game/Assets/Scripts/Impacts.cs) | Damage totals, typography, layout and burst effects |
| [Interface.cs](Game/Assets/Scripts/Interface.cs) and [Instruments.cs](Game/Assets/Scripts/Instruments.cs) | HUD, menus and controls |
| [Dispatch.cs](Game/Assets/Scripts/Dispatch.cs) | Campaign map, field manual, restart confirmation, opening hints and results |
| [Spall.cs](Game/Assets/Scripts/Spall.cs) and [SpallBatch.cs](Game/Assets/Scripts/SpallBatch.cs) | Particle motion, impact patterns and batched mesh |
| [ReactorVents.cs](Game/Assets/Scripts/ReactorVents.cs) and [Rupture.cs](Game/Assets/Scripts/Rupture.cs) | Worn seams, layer transitions and final collapse |
| [Scenery.cs](Game/Assets/Scripts/Scenery.cs) | Mesh loading and procedural scenery |
| [Art](Art) | Editable Blender scene and generator |
| [site](site) | Website and browser player template |

The ready-to-use meshes are included. Run `blender -b --factory-startup -P Art/forge.py` with Blender 5.3 to regenerate the scene, mesh data and packed wear texture. This overwrites the generated scene, so preserve any hand edits separately.

Open [the Blender library](Art/Brassfall.blend) to see the 16 models together. Run `blender -b Art/Brassfall.blend --python-exit-code 1 -P Tools/check_models.py` to compare triangle counts and check the exported geometry.

Run `node Art/lettering.cjs` with `@resvg/resvg-js` installed to regenerate the distressed wordmark and app icon. The generator uses the copy of Anton in site/fonts. Run `node Art/dial.cjs` with the same dependency to regenerate the menu icons and perk insignias.

Use the same package for `node Art/bench.cjs` to draw the Workshop illustrations and `node Art/yards.cjs` for the six panoramas. After editing the models, run `node Art/lineup.cjs` to rebuild their silhouettes from the mesh exports.

The published games contain the finished score and effects. Source-only builds run silently until you add a local audio bank. See [the sound guide](Docs/Sound.md).

## License

The original code, artwork, models and website assets use the [MIT license](LICENSE). Anton, Barlow and Barlow Condensed use the SIL Open Font License included with the [fonts](Game/Assets/Resources/Type). Unity and its runtime retain their own terms. The ElevenLabs recordings embedded in release builds and the gameplay reel are excluded from the repository’s MIT license.
