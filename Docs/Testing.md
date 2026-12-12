# Testing Brassfall 1.2

The bot plays the same 30 Hz simulation as the Unity player. It submits aim coordinates, firing state, overdrive requests and shop choices. It does not set damage, money or levels. The test clock counts simulated play and excludes shopping and menus.

| Policy | Aim update | Aim error on each axis | Overdrive | Active minutes |
| --- | --- | --- | --- | ---: |
| Perfect tracking | 1 tick | 0 | Auto | 15.7 |
| Fast | 8 ticks | ±20 units | Auto | 17.5 |
| Deliberate | 14 ticks | ±35 units | Auto | 30.9 |
| Slow, no overdrive | 19 ticks | ±43 units | Off | 60.1 |

A unit is 1/306 of a core face in simulation space. The camera projects the face into the viewport at its current size and angle. Policies also vary their perk choices and purchasing intervals. These four deterministic runs demonstrate possible pacing. They cannot predict an average human completion time or tell us whether people enjoyed playing. The long fourth run is why automatic overdrive is enabled by default.

For the full stage breakdown run `bash Tools/test.sh` from the repository root. The script uses Unity's bundled Mono and C# compiler. MONO_HOME can point to another equivalent Mono installation.

## Checks

- A fresh profile cannot advance, buy ranks on credit or equip the last gun.
- Repeated taps cannot reset the shot cooldown. Tests cover the Rook timing bonus, Jackal follow-up, Harrier volley, Mammoth mark cap, Osprey charge, Atlas spin and fault rewards.
- A version 1 replay uses its original damage rules before the switch to the new controls. The mixed save must replay identically.
- Holding the center for 9,000 ticks cannot clear the first armor layer. Shooting an inactive lock cannot open a gate.
- All four policies complete every stage, meet the mark minimum, keep a nonnegative balance and stay within magazine capacity. A campaign finishing in under 12 simulated minutes fails this regression test.
- Replaying every completed log must produce the same time, credits and shot count. A flipped byte and a checksum-valid premature advance are rejected.

The local save records inputs and accepted transactions. A SHA-256 checksum detects accidental changes. On load, the simulation reconstructs progression and rejects illegal commands. The game keeps a previous save for recovery. An offline, open-source client cannot prevent a modified executable, a tool-assisted legal input stream, or replacement with someone else's valid replay. The minimum time is a regression threshold. Players can finish faster.

## Rendered run

Run `bash Tools/proof.sh` on macOS with Unity installed. The QA player builds with BRASS_CAPTURE, saves images and logs to Local/Captures, and disables campaign saves. The mouse bot turns the camera within the player’s look limits and casts a ray from the crosshair every tick. The release check recorded 25,655 projections and 11,664 shots in 14 minutes and 15 seconds of simulated play. Each of the [30 earlier passes](BlackIron.md) also ran the four policies in the table.

For direct aim the bot circles the core, alternates between the closest and farthest camera settings and projects the current bullseye or active lock onto the screen. It checks the target center against the viewport and control regions, then raycasts from the projected location. If a supply drone overlaps the target, hitting the drone counts as a valid projection. These tests cover sampled trajectories. They cannot tell how comfortable a target feels to hit with a finger.

| Requested player size | Checks | Blocked centers | Missed projections |
| --- | ---: | ---: | ---: |
| 1024 × 768 | 24,909 | 0 | 0 |
| 1366 × 768 | 25,241 | 0 | 0 |
| 1860 × 768 | 25,052 | 0 | 0 |

![Numbered interlock after a layer breaks](../site/media/locks.webp)

## Display and sound checks

The macOS QA build can also be run with BRASS_PROOF set to an absolute output directory and either BRASS_HIRES=1 or BRASS_AUDIO=1. The former checked the dimensions of the menu, world and Workshop captures at 2560 × 1440 and 3840 × 2160. The latter loaded six scores and 23 effects, verified playback time advanced and checked that the outgoing and incoming tracks played simultaneously at a loop boundary. A separate Chrome test switched the WebGL canvas from 1280 × 720 to 3840 × 2160 and back. The output readout reports the actual render size, which can differ from the requested mode on constrained hardware.

## Platform coverage

The macOS QA player completed the campaign. Chrome WebGL and an Android 16 ARM64 emulator handled aiming, firing and opening upgrades. The Android test also changed the music slider to 36%, closed the process, and verified that it came back at 36%. The Apple silicon Simulator app reached the title on an iPhone 17 simulator. Xcode compiled the device build. Windows and Linux were cross-built on macOS and checked for executable format, compiled shader programs and archive integrity. Physical iOS, physical Android, Windows and Linux play remain unverified.
