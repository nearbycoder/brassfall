# Testing Brassfall 1.7

[Read the 30 Anvil passes and model checks](Anvil.md) · [Earlier effects and stress tests](Spall.md)

The bot plays the same 30 Hz simulation as the Unity player. It submits aim coordinates, firing state, overdrive requests and shop choices. It does not set damage, money or levels. The test clock counts simulated play and excludes shopping and menus.

| Policy | Aim interval | Error per axis | First purchase | Last purchase | Completion |
| --- | --- | --- | ---: | ---: | ---: |
| Rush with salvage | 1 tick | 0 | 37.5 s | 60.8 min | 62.0 min |
| Rush | 1 tick | 0 | 41 s | 60.8 min | 62.2 min |
| Perfect tracking | 1 tick | 0 | 42 s | 72.1 min | 73.2 min |
| Fast | 8 ticks | ±20 units | 50 s | 89.7 min | 93.3 min |
| Deliberate | 14 ticks | ±35 units | 60 s | 100.5 min | 102.0 min |
| Slow, no overdrive | 19 ticks | ±43 units | 80 s | 150.5 min | 153.5 min |

A unit is 1/306 of a core face in simulation space. All six policies bought 144 ranks. Rush takes every available supply, taps the Rook, buys every half second when possible, uses the newest unlock and stacks damage perks. The other policies vary purchasing intervals, perk choices and aim. These are reproducible pacing checks. They cannot predict human completion times or measure enjoyment.

The Rook begins at 1 base power, 2 shots per second and 8 rounds. The first Impact upgrade costs $796. Longer fights reward sustained hits. Each hit adds the elapsed ticks since the previous hit to the heat counter, capped per hit for the equipped gun. After 99 seconds of accumulated contact, damage starts rising by one percentage point per nine additional ticks, up to +600%. The next core starts cold. Time spent idle or in a menu never fills the meter on its own.

For the full stage breakdown run `bash Tools/test.sh` from the repository root. The script uses Unity's bundled Mono and C# compiler. MONO_HOME can point to another equivalent Mono installation.

Run `bash Tools/test.sh --perks` to repeat the rush policy with all 243 combinations of five permanent perks. This intentionally gives the bot every canister as soon as it lands, even if the player would have to walk to it. The earliest final purchase came at 60.792 minutes. That route finished at 62.025 minutes. This sweep covers the fixed shopping order used in [Perks.cs](../Tools/Perks.cs).

Run `bash Tools/test.sh --orders` to compare the [five optional objective policies](Aftershock.md). Stamps, ink tiers and the largest single hit are reconstructed from recorded gameplay. The tests compare progress before and after saving, including draft transitions. They also check that a second chance requires three new supplies after the final drop is resolved.

## Checks

- A fresh profile cannot advance, buy ranks on credit or equip the last gun.
- Repeated taps cannot reset the shot cooldown. Tests cover the Rook timing bonus, Jackal follow-up, Harrier volley, Mammoth mark cap, Osprey charge, Atlas spin and fault rewards.
- Versions 1 and 2 replay their historical inputs under the original rules. Version 3 records both changeover points. The tests verify an earlier purchase, credits and damage through migration and subsequent saves. A malformed changeover point fails to load.
- Version 4 records pins and salvage. The tests load a version 3 replay, reject a pin inserted under the old version and check the new commands across saves. They reject locked pins, in-flight, expired and duplicate claims. Buying the pinned rank clears the pin.
- Holding the center for 9,000 ticks cannot clear the first armor layer. Shooting an inactive lock cannot open a gate.
- All six policies complete every stage. The tests fail if the first purchase comes before 30 seconds or the last of 144 purchases comes before an hour of active play. Four tracking policies also check marks, magazine capacity, credits and replay integrity.
- Replaying each tracking log must produce the same time, credits and shot count. A flipped byte and a checksum-valid premature advance are rejected.

The local save records aim, trigger state, overdrive and accepted transactions. The live Unity player checks distance to a canister. Replay validation checks the payout window and single claim. It cannot reconstruct the walk to the canister. A SHA-256 checksum detects accidental changes. On load, the simulation reconstructs progression and rejects illegal commands. The game keeps a previous save for recovery. An offline, open-source client cannot prevent a modified executable, a tool-assisted legal input stream, or replacement with someone else's valid replay. The minimum time is a regression threshold. Players can finish faster.

## Rendered run

Run `bash Tools/proof.sh` on macOS with Unity installed. The QA player builds with BRASS_CAPTURE, saves images and logs to Local/Captures, and disables campaign saves. The movement check walks forward, strafes, sprints backward, checks diagonal speed, jumps, lands and turns through 540°. It pauses facing away, resumes, runs into the perimeter, reorients without moving, checks core collision and aims at all four faces. It also checks the optional cursor mode.

The camera bot walks a square route around each core with detours to collect salvage. It aims at the visible mark or active lock and casts a ray through the crosshair. The 2560 × 1440 player cleared the campaign in 125,512 ticks (69.7 active minutes) with 62,459 shots, 102 pickups, 88 stamps and 245 full laps. Its first purchase came after 66 seconds and its last purchase came at 68.3 minutes. The [30 earlier passes](BlackIron.md) used the four original tracking policies.

The touch bot feeds simultaneous movement and Fire gestures through the finger handlers and aims by supplying drag deltas. For each frame it checks the target projection, the active fire finger and the result of the crosshair ray. An intervening supply drone also counts as a valid hit. This tests the handlers with ideal tracking. It cannot judge how aiming feels on a physical screen.

| Requested player size | Fire side | Checks | Full laps | Blocked centers | Missed projections |
| --- | --- | ---: | ---: | ---: | ---: |
| 1024 × 768 | Right | 126,197 | 344 | 0 | 0 |
| 1366 × 768 | Right | 125,379 | 346 | 0 | 0 |
| 1860 × 768 | Right | 125,742 | 346 | 0 | 0 |
| 1600 × 720 | Left | 125,853 | 346 | 0 | 0 |

![Numbered interlock after a layer breaks](../site/media/locks.webp)

## Controller checks

The macOS QA player queues input on a virtual Unity gamepad. It tests drift below the dead zone, previewing the last yard from the title and returning to the opening core, tuning a slider, switching damage styles, selecting an unlocked ink, resetting the Damage tab, changing the particle limit and smoke switch, moving and aiming together, jumping, zooming, firing, opening the Workshop with a held D-pad direction, pinning a rank, inspecting another model, pausing, resuming and unplugging the pad. A separate test walks to a canister and verifies that standing too far away and returning for a second payout both fail.

The Chrome test supplies a standard pad through the browser Gamepad API. It checked menu navigation, movement, firing, the Workshop, the Armory, pausing and disconnecting without capturing the pointer. Keyboard testing in Chrome changed the pinned rank with the arrows and X and verified pointer capture after closing the Workshop. Previewing the locked sixth yard with the keyboard returned to the first core on starting play. The marketing site showed simultaneous trigger and stick input. Its ten gameplay chapters loaded and the layout fit 13 widths from 320 to 1920 pixels. These were virtual devices. Physical controller compatibility and feel still need hands-on testing.

## Display and sound checks

The macOS QA build can also be run with BRASS_PROOF set to an absolute output directory and either BRASS_HIRES=1 or BRASS_AUDIO=1. The former checked the dimensions of the menu, world and Workshop captures at 2560 × 1440 and 3840 × 2160. The latter loaded six scores and 23 effects, verified playback time advanced and checked that the outgoing and incoming tracks played simultaneously at a loop boundary. A separate Chrome test switched the WebGL canvas from 1280 × 720 to 3840 × 2160 and back. The output readout reports the actual render size, which can differ from the requested mode on constrained hardware.

## Platform coverage

The macOS QA player completed the campaign. Chrome WebGL and an Android 16 ARM64 emulator handled aiming, firing and opening upgrades. The emulator retained the opening credits and mirrored touch layout across an APK update. An earlier Android test also changed the music slider to 36%, closed the process, and verified that it came back at 36%. The Apple silicon Simulator app reached the title on an iPhone 17 simulator. Xcode compiled the device build. Windows and Linux were cross-built on macOS and checked for executable format, compiled shader programs and archive integrity. Physical iOS, physical Android, Windows and Linux play remain unverified.
