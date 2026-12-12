# Brassfall

**[Play now](https://nearbycoder.github.io/brassfall/play/)** · [Website](https://nearbycoder.github.io/brassfall/) · [Download a build](https://github.com/nearbycoder/brassfall/releases/latest) · [Playtest results](Docs/Testing.md)

A single-player incremental FPS built in Unity and Blender. Start at Pine Ridge with a Rook and a 3,900 HP cube. Work through 30 stages in six sectors, earn six guns, and take down the last Citadel at Dead Signal.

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

Each core grows taller. The first stands 2.1 meters high. The last rises 38.8 meters above the concrete. Track the rings across scorched armor as bright fractures reveal the damage. Mouse look keeps you close to the steel. Touch and cursor aim give you more space as the targets spread out.

| Core 01 · Pine Ridge | Core 10 · Dust Basin | Core 30 · Dead Signal |
| --- | --- | --- |
| ![First core](site/media/stage01.webp) | ![Second Citadel](site/media/stage10.webp) | ![Final Citadel](site/media/stage30.webp) |

## How to play

- Hold fire on a moving bullseye. It jumps after a few hits. Keep following it to build a streak and charge overdrive.
- Shoot supply drones for credits and a refill. Orange drones also add an airstrike to your next bullseye.
- Open Upgrades, select the part on the left and use Install on the work order. Your eight upgrade tracks carry across the armory. Impact is a good first purchase.
- Each armor layer requires damage and a minimum number of marked hits. When the locks appear, shoot them in order. Lock shots use no ammo.
- Every fifth core has five layers. Pick one of three permanent perks after each of the first five Citadels.

| Action | Keyboard and mouse | Touch |
| --- | --- | --- |
| Aim and fire | Move mouse and hold left button | Hold and drag on the target |
| Circle the core | A / D | Left-side arrows |
| Change distance | W / S | Automatic framing |
| Zoom or recenter in mouse-look mode | Right button or F | Use direct aim |
| Reload | R | Tap ammo counter |
| Upgrades | Tab or U | Upgrades |
| Armory | Q or number keys 1–6 | Armory |
| Manual overdrive | Space | Tap meter |
| Settings | Esc | Pause |

The browser starts with cursor aim. Desktop builds start with mouse look. Switch modes from Pause. The game saves locally every 15 seconds of active play, when opening the Workshop or Armory, on purchases, on stage changes and when paused. Pause before closing the app or browser tab to keep your latest hits. Each device or browser keeps its own campaign.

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

Builds land in Builds/. The last command combines the static site with the WebGL build in Builds/Site for deployment. The source branch excludes generated players and signing material. A phone build needs the iOS Unity module and Xcode. Open Builds/iOS/Unity-iPhone.xcodeproj, select a signing team and an available bundle identifier, then run on your device. Sim exports a separate Apple silicon Simulator project. Put the compiled Simulator app in Builds/Simulator/Brassfall.app before using Tools/package.sh.

For your own Android releases, set BRASS_KEYSTORE and BRASS_KEY_PASS for a signing key with alias brassfall. Keep your signing material outside the repository. With no key configured Unity uses debug signing. On macOS, set MAC_IDENTITY to your Developer ID Application identity and run Tools/sign-mac.sh before packaging.

## Change the game

| Path | Contents |
| --- | --- |
| [Range.cs](Game/Assets/Scripts/Core/Range.cs) | Stage rules, damage, motion, events, equipment and economy |
| [Record.cs](Game/Assets/Scripts/Core/Record.cs) | Versioned input log and replay validation |
| [Session.cs](Game/Assets/Scripts/Session.cs) | Input, session flow and persistence |
| [Presentation.cs](Game/Assets/Scripts/Presentation.cs) | First-person view, animated equipment and debris |
| [Mix.cs](Game/Assets/Scripts/Mix.cs) | Audio channels and two-player music transitions |
| [Options.cs](Game/Assets/Scripts/Options.cs) | Video, audio, aim, HUD and effects preferences |
| [Interface.cs](Game/Assets/Scripts/Interface.cs) | HUD, menus and controls |
| [Scenery.cs](Game/Assets/Scripts/Scenery.cs) | Mesh loading and procedural scenery |
| [Art](Art) | Editable Blender scene and generator |
| [site](site) | Website and browser player template |

The ready-to-use meshes are included. Run `blender -b --factory-startup -P Art/forge.py` with Blender 5.3 to regenerate the scene, mesh data and packed wear texture. This overwrites the generated scene, so preserve any hand edits separately.

Run `node Art/lettering.cjs` with `@resvg/resvg-js` installed to regenerate the distressed wordmark and app icon. The generator uses the copy of Anton in site/fonts.

Run `node Art/bench.cjs` with the same package for the workshop illustrations. The published games contain the finished score and effects. Source-only builds run silently until you add a local audio bank. See [the sound guide](Docs/Sound.md).

## License

The original code, artwork, models and website assets use the [MIT license](LICENSE). Anton, Barlow and Barlow Condensed use the SIL Open Font License included with the [fonts](Game/Assets/Resources/Type). Unity and its runtime retain their own terms. The ElevenLabs recordings embedded in release builds are excluded from the repository’s MIT license.
