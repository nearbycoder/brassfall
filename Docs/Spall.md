# Spall · 1.6

[Play in the browser](https://nearbycoder.github.io/brassfall/play/) · [Watch the run](https://nearbycoder.github.io/brassfall/media/gameplay.mp4) · [Campaign checks](Testing.md)

## What changed

A starter hit sends bright flecks across the first plate. Watch where they land. Metal skips on concrete, dust rolls up and hot cuts move with the panel. Worn seams keep throwing sparks when the mark moves on. Breaking the core releases the panels in a wave. A Citadel finishes with a burst in the color earned from work orders.

![Dead Signal breaks apart](../site/media/collapse.webp)

The armor gauge now has one segment per layer. The center stays open for the mark, damage and moving targets. The overdrive dial and ammunition gauge sit below the action. In the Workshop, the line on the parts order shows how close you are to paying for the rank. The stat on the right is what you will get.

![Workshop with a partly funded Overclock order](../site/media/shop.webp)

## Playtest notes

The most satisfying moment in the recording is the last hit. The number hangs in place while the armor separates behind it. On the first core, the short trail and ricochets make an individual tap easy to see. A late Atlas streak fills the view quickly. For a quieter read, try Compact under Damage and turn off smoke under Effects.

The first purchase took the walking bot 66 seconds. The 243 perk routes all kept the final rank beyond an hour under the tested rush policy. One remaining question for human players is how many back-to-back layers still feel rewarding in the middle of a run. The bot can measure progress and missed projections. It cannot measure enjoyment.

## How the passes were checked

Each linked revision ran the six pacing policies and a separate macOS Unity campaign with a replay check. That campaign renders samples from the first core, core 19, the final Citadel and a rotating focus core. Unrendered ticks run in the simulation. Peaks count active particles during sampled play, including particles outside the camera. The focus core and input sequence vary. These numbers describe the recorded scenarios and cannot rank the changes by frame rate.

### 30 effects passes

| Pass | Change | Focus core | Peak live particles |
| --- | --- | ---: | ---: |
| [01](https://github.com/nearbycoder/brassfall/commit/9fe3a1068dd604c06eb8b04d8e0e5e50d8f03018) | Send showers of sparks out of the struck face through one streaming mesh | 01 | 1,028 |
| [02](https://github.com/nearbycoder/brassfall/commit/1db805d2c652d78722cd6e328abaff4ff635c2e7) | Taper each spark into a white tip, cooling copper trail and soft halo | 03 | 1,019 |
| [03](https://github.com/nearbycoder/brassfall/commit/4a22dd02e510f69f2df29ce122b5f41f138cbc45) | Replace box debris with rotating, chipped steel flakes that catch the light | 06 | 1,258 |
| [04](https://github.com/nearbycoder/brassfall/commit/966949f62edbe842743a59a3da4a1287de61199f) | Bounce debris on concrete, bleed off speed and fade fragments near the camera | 10 | 1,272 |
| [05](https://github.com/nearbycoder/brassfall/commit/84a8fe8e8d7f5064b98cb161b40d857083cd5f14) | Scatter incandescent flecks between brighter spark trails on daylit armor | 14 | 1,653 |
| [06](https://github.com/nearbycoder/brassfall/commit/3ac98a6cc80c6aaacab061e27d43f6db84a34f37) | Roll two shades of textured metal dust upward from hot strikes | 19 | 1,668 |
| [07](https://github.com/nearbycoder/brassfall/commit/a5c9062632c6ff221252a96b0470d394dd498bf7) | Carry the unlocked critical ink onto the cube with an expanding broken ring | 05 | 1,634 |
| [08](https://github.com/nearbycoder/brassfall/commit/9e3ceda5fd3dccb22f9fef032d61626ce95f98ce) | Skip short-lived sparks across the floor when a heavy flake hits concrete | 10 | 1,669 |
| [09](https://github.com/nearbycoder/brassfall/commit/011e5f7af615e2fd87452bbfe60c0ef8c5f3fb01) | Leak embers and smoky pinhole jets from widening seams as armor wears down | 19 | 1,719 |
| [10](https://github.com/nearbycoder/brassfall/commit/d16d8600dba4c11288818e0f32c6bf6f718f6285) | Kick loose a fastener and a puff of scale when each armor plate starts to lift | 14 | 2,394 |
| [11](https://github.com/nearbycoder/brassfall/commit/29c5e777b66919328ebc1dda7b67793992eac6b2) | Leave glowing cuts on moving armor that drip hot metal after the mark jumps | 19 | 2,461 |
| [12](https://github.com/nearbycoder/brassfall/commit/1a4e7e7bd3828fef57fe9452b855cc170c2da38d) | Run a live fuse between jumping marks and heat it red before a fault | 21 | 2,450 |
| [13](https://github.com/nearbycoder/brassfall/commit/e88da8ca8436c2b00b756a3c876a6cd04b34d5e1) | Crown a perfectly timed Rook critical with four pointed jets of hot metal | 24 | 2,672 |
| [14](https://github.com/nearbycoder/brassfall/commit/e79713252b357059d1596c7374e9aaf7cf5058c0) | Alternate Jackal sprays and step the Harrier burst through three radial spokes | 27 | 2,481 |
| [15](https://github.com/nearbycoder/brassfall/commit/c412f7a0236b6f634b2642b0a2c4dbbff5809749) | Lift a wide rake of sparks from each point of the Mammoth fan | 30 | 2,667 |
| [16](https://github.com/nearbycoder/brassfall/commit/49dc5830596f3433c3b44db8f1f230e41e1b7edc) | Scale an icy blue corona with Osprey charge and double the spokes at full power | 01 | 2,479 |
| [17](https://github.com/nearbycoder/brassfall/commit/c39cd41437dba7b22d76ae45938622f3b672a785) | Spin a pair of ember streams across the armor as Atlas reaches full speed | 06 | 2,548 |
| [18](https://github.com/nearbycoder/brassfall/commit/dfff4b856f8437423e981f584dea644f506b44c8) | Unzip two hot seams from bottom to top as a layer breaks | 11 | 2,555 |
| [19](https://github.com/nearbycoder/brassfall/commit/221c93889c2c878b35f1ccff7491c916980ed7cb) | Vent white steam from both edges of the fresh layer when the last lock releases | 16 | 2,554 |
| [20](https://github.com/nearbycoder/brassfall/commit/92ce303455fe1c9d28120bd5767e765e8ef6ff63) | Give every Citadel a smoking crown that throws more coals as plates fail | 21 | 2,546 |
| [21](https://github.com/nearbycoder/brassfall/commit/706dca813ee89a6e45aaec582bfa6f4d6e9b0fd8) | Set off a staggered chain reaction across all 25 panels on the last hit | 26 | 2,620 |
| [22](https://github.com/nearbycoder/brassfall/commit/b13afd95ab188e3a8def6656da4fe00177aba0ec) | Drive an expanding skirt of dust and hot streaks along the ground at collapse | 05 | 2,719 |
| [23](https://github.com/nearbycoder/brassfall/commit/d45b6adbd82d7f95862ee3daf1d83ae881fb9b5a) | Trail hot crumbs and soot behind the rotating plates and spark on landing | 09 | 2,701 |
| [24](https://github.com/nearbycoder/brassfall/commit/7d7bd358b501f4554cca46a4e08a1a022359c0bb) | Color faults by yard with ash, dust, ice, blue arcs, fire and pale signal fragments | 13 | 2,942 |
| [25](https://github.com/nearbycoder/brassfall/commit/c1155712fcea05087a6e9b94438d6725be87a0dc) | Protect the sight line in both aim modes and cull off-screen particles before upload | 20 | 2,723 |
| [26](https://github.com/nearbycoder/brassfall/commit/45733ef87bf8ed750b54bcf1b1657a05a924607c) | Budget particles by device and quality with a manual 640 to 4,800 limit | 23 | 2,884 |
| [27](https://github.com/nearbycoder/brassfall/commit/b006e1766d51c4eb33c15d1428ffc72e445ed500) | Separate smoke and chip switches and give reduced motion a quieter impact | 27 | 2,784 |
| [28](https://github.com/nearbycoder/brassfall/commit/9cbae8280f3c03f869b202acbc8f42f3d0a34dd2) | Keep nearby drone and lock effects short, then stress each particle limit and zero | 28 | 2,735 |
| [29](https://github.com/nearbycoder/brassfall/commit/516c371d555e29bd35960b4b1589db9ca2fcff11) | Reflect the blast across damp concrete and verify the new controls with a virtual gamepad | 29 | 2,742 |
| [30](https://github.com/nearbycoder/brassfall/commit/3bf07d0259bc2f1185dc98c00a13ff503752930a) | Break the Citadel crown in the earned ink color and restore worn armor cleanly on load | 30 | 2,952 |

### 10 interface passes

| Pass | Change | Focus core | Peak live particles |
| --- | --- | ---: | ---: |
| [01](https://github.com/nearbycoder/brassfall/commit/edc3bf22db0047dd6a5b20b3287f8970e4241528) | Draw 32 custom instrument marks and lead the combat HUD with segmented armor | 01 | 2,696 |
| [02](https://github.com/nearbycoder/brassfall/commit/452dbd26400b46de56bef6f5f6a3ed234b71060b) | Build a ticking overdrive dial and a high-contrast ammunition counter | 03 | 2,702 |
| [03](https://github.com/nearbycoder/brassfall/commit/e9773bbf2c9f5091ea6bc34ab5e2234805b3dc4e) | Move rewards off the sight line and group the pinned rank with its workshop shortcut | 06 | 2,688 |
| [04](https://github.com/nearbycoder/brassfall/commit/44248ae66b3b5e698188282bc4307cd32a4f5127) | Give each settings tab a glyph and redesign switches, faders and soundtrack status | 10 | 2,758 |
| [05](https://github.com/nearbycoder/brassfall/commit/caf7cbfcb2056beba5dd2583921b1304986dec86) | Put rank gauges, price states and a funded parts drawing on each workshop order | 14 | 2,696 |
| [06](https://github.com/nearbycoder/brassfall/commit/cfdf3c37bb0f4810b52ca6a94f5d7a51e51995a6) | Brand campaign entry and pause actions with illustrated shortcuts and saved yard context | 19 | 2,690 |
| [07](https://github.com/nearbycoder/brassfall/commit/056851cc812902bb405fc3f9df92256d0257f7dd) | Build a turntable with registration marks and live stat comparisons against equipped gear | 05 | 2,701 |
| [08](https://github.com/nearbycoder/brassfall/commit/472ac43bf4f38313fd07ff52a85bcb974cda066f) | Issue fifteen unique perk insignias and mark every Citadel on campaign results | 10 | 2,758 |
| [09](https://github.com/nearbycoder/brassfall/commit/03c404d63cab9449b31dc24e59825e96639a7117) | Illustrate touch controls and split the field manual into scannable topics and input hints | 19 | 2,714 |
| [10](https://github.com/nearbycoder/brassfall/commit/d5449823c2fd8fbc0929f6d1bd73a2e21485fa66) | Unify directional menu focus across keyboard, mouse, touch and controller | 14 | 2,687 |

## Particle budgets

Settings → Effects offers an automatic limit and four explicit limits. Automatic selects 640, 1,500, 3,200 or 4,800 in increasing preset order. On mobile and WebGL the automatic ceiling is 1,500. Setting Impact particles to zero clears the batch. Smoke and metal have separate controls.

![Effects settings](../site/media/settings4.webp)

A 1920 × 1080 stress run on the development Mac filled each budget. The table measures CPU time spent updating and submitting the mesh. GPU time and the rest of each frame are outside these measurements.

| Limit | Median | 95th percentile |
| ---: | ---: | ---: |
| 640 | 0.244 ms | 0.294 ms |
| 1,500 | 0.510 ms | 0.558 ms |
| 3,200 | 1.045 ms | 1.093 ms |
| 4,800 | 1.563 ms | 1.604 ms |

### Repeat the checks

Build with `bash Tools/build.sh Proof` on macOS. The QA player uses the same game code with capture functions enabled and campaign saving disabled. The commands below select the final effects scenario, add menu captures and then run the stress test.

```bash
app=Builds/Proof/Brassfall.app/Contents/MacOS/Brassfall
export BRASS_PROOF="$PWD/Local/Captures"
mkdir -p "$BRASS_PROOF"
BRASS_IMPACT=30 BRASS_UI=1 "$app" -screen-width 1366 -screen-height 768 -screen-fullscreen 0 -logFile "$BRASS_PROOF/impact.log"
BRASS_STRESS=1 "$app" -screen-width 1920 -screen-height 1080 -screen-fullscreen 0 -logFile "$BRASS_PROOF/stress.log"
```
