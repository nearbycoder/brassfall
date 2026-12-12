# Testing Brassfall 1.0

The bot plays the same 30 Hz simulation as the Unity player. It submits aim coordinates, firing state, overdrive requests and shop choices. It does not set damage, money or levels. The test clock counts simulated play and excludes shopping and menus.

| Policy | Aim update | Aim error on each axis | Overdrive | Active minutes |
| --- | --- | --- | --- | ---: |
| Perfect tracking | 1 tick | 0 | Auto | 16.0 |
| Fast | 8 ticks | ±20 units | Auto | 24.6 |
| Deliberate | 14 ticks | ±35 units | Auto | 32.5 |
| Slow, no overdrive | 19 ticks | ±43 units | Off | 75.7 |

A unit is 1/720 of screen height at the reference plane. Policies also vary their perk choices and purchasing intervals. These four deterministic runs demonstrate possible pacing. They cannot predict an average human completion time or tell us whether people enjoyed playing. The long fourth run is why automatic overdrive is enabled by default.

For the full stage breakdown run `bash Tools/test.sh` from the repository root. The script uses Unity's bundled Mono and C# compiler. MONO_HOME can point to another equivalent Mono installation.

## Checks

- A fresh profile cannot advance, buy ranks on credit or equip the last gun.
- Repeated taps cannot reset the shot cooldown.
- Holding the center for 9,000 ticks cannot clear the first armor layer. Shooting an inactive lock cannot open a gate.
- All four policies complete every stage, meet the mark minimum, keep a nonnegative balance and stay within magazine capacity. A campaign finishing in under 12 simulated minutes fails this regression test.
- Replaying every completed log must produce the same time, credits and shot count. A flipped byte and a checksum-valid premature advance are rejected.

The local save records inputs and accepted transactions. A SHA-256 checksum detects accidental changes. On load, the simulation reconstructs progression and rejects illegal commands. The game keeps a previous save for recovery. An offline, open-source client cannot prevent a modified executable, a tool-assisted legal input stream, or replacement with someone else's valid replay. The test threshold is a pacing check, not an enforced timer.

## Rendered run

`bash Tools/build.sh Proof` makes a separate macOS capture build. Set BRASS_PROOF to an existing absolute output directory and run Builds/Proof/Brassfall.app/Contents/MacOS/Brassfall. The capture bot plays at accelerated speed and checks camera projection on selected frames. Its input policy differs from the standalone test. One complete Unity run recorded 32,049 ticks and 21,304 shots, or 17 minutes 48 seconds of simulated play. Only the capture build defines BRASS_CAPTURE.

![Numbered interlock after a layer breaks](../site/media/locks.webp)

## Platform coverage

The macOS QA player completed the campaign. Chrome WebGL and an Android 16 ARM64 emulator handled aiming, firing and opening upgrades. Android also restored a save after relaunch. The Apple silicon Simulator app reached the title on an iPhone 17 simulator. Xcode compiled the device build. Windows and Linux were cross-built on macOS and checked for executable format, compiled shader programs and archive integrity. Physical iOS, physical Android, Windows and Linux play remain unverified.
