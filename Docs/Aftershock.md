# Aftershock · 30 playtest passes

[Play Brassfall](https://nearbycoder.github.io/brassfall/play/) · [Watch the reel](https://nearbycoder.github.io/brassfall/media/gameplay.mp4) · [Full test coverage](Testing.md)

## What changed the feel

The strongest moment is the change from the first few one-point hits to a chain of critical hits. A good tap gets its own label. The numbers travel away from the sight. A rapid volley adds to a moving total. The last hit stays on screen as the armor comes apart.

On pass 30 the bot landed 61,750 damaging hits. The old rule would have submitted 16,313 of them for display. The new rule sends every damaging hit into a readout when numbers are on. Multiple hits can share a total. The renderer limits visible groups to four on desktop, three on mobile, or two in Totals mode. It can omit a label when no clear space remains.

![Critical hit settings](../site/media/settings5.webp)

The optional work orders give players a reason to break off the mark and run for a canister. Originally the orders bot had already finished all three goals before the midpoint on 25 cores. Moving salvage targets to later layers brought that down to seven. The first stamp came 4.5 seconds in, well before the first upgrade at 66 seconds. One missing canister can be made up by catching three drones after resolving the last drop. This files the order without granting the lost salvage payout.

![Live work orders and progress toward the next ink](../site/media/orders.webp)

The weakest stretch is the late campaign. The order-seeking bot went as long as 172 seconds between shopping visits. A slower tracker went 252 seconds. The changing goals help, but the same sequence of mark, armor and lock repeats, especially once the last gun arrives on core 19. Human playtests should check whether players want to start another core after the fifth Citadel. These runs measure pacing and choices. They cannot measure enjoyment or retention.

## Five approaches to the same yard

| Strategy | Stamps | Full sheets | Full before halfway | Last upgrade | Finish |
| --- | ---: | ---: | ---: | ---: | ---: |
| Track marks exclusively | 48 | 0 | 0 | 69.2 min | 70.47 min |
| Take every supply drone | 60 | 0 | 0 | 65.8 min | 67.34 min |
| Chase orders | 90 | 30 | 7 | 68.5 min | 70.16 min |
| Chase orders with delayed, imprecise aim | 90 | 30 | 3 | 94.1 min | 95.61 min |
| Skip the first canister after core 1 and use overtime | 90 | 30 | 1 | 68.7 min | 70.12 min |

Run `bash Tools/test.sh --orders` to reproduce the comparison. [The simulation study](../Tools/Orders.cs) uses the same purchasing priority and first perk option each time. Collection takes place at the first eligible tick, so travel time is excluded. The separate camera bot walks to its pickups. It collected 102 canisters, earned 88 stamps and finished in 69.7 active minutes. In the rush test across 243 perk paths, the earliest last purchase took 60.792 minutes. Neither the stamps nor the inks increase damage or pay credits.

## Pass log

Each row links to its commit. Each pass ran the six standard campaigns plus a separate Unity QA campaign. The latter renders selected combat windows, plays the rest at simulation speed, buys all 144 ranks, and replays the saved input stream through completion. The focus core changes between passes. Times are active simulation minutes, excluding menus and load times.

To repeat a pass, build the macOS QA player from its commit with `bash Tools/build.sh Proof`. Create a capture folder, set `BRASS_PROOF` to its absolute path and `BRASS_IMPACT` to the pass number, then launch `Builds/Proof/Brassfall.app/Contents/MacOS/Brassfall` at 1366 × 768. This capture mode is excluded from the public player.

| Pass | Change | Focus core | Last rank | Finish |
| --- | --- | ---: | ---: | ---: |
| [01](https://github.com/nearbycoder/brassfall/commit/6bdad40239fbc2ca79e2ef2e9175ad3883b9e100) | Show every damaging hit and add fast volleys into a single total | 1 | 68.90 | 70.04 |
| [02](https://github.com/nearbycoder/brassfall/commit/a2a2d01a53a038f79eb2398794f7459be78935aa) | Launch the readout from the impact in a pair of outward arcs | 3 | 68.80 | 69.94 |
| [03](https://github.com/nearbycoder/brassfall/commit/73f4e71b1018784c4119f43197da26a62ec8463c) | Give criticals a hot underprint and high-contrast outlined type | 6 | 68.90 | 70.00 |
| [04](https://github.com/nearbycoder/brassfall/commit/ef8f0c2186f178f86c06513529ad221da350ac1b) | Burst hot flecks around crits with particle and motion controls | 10 | 68.90 | 70.04 |
| [05](https://github.com/nearbycoder/brassfall/commit/b4f776f2570934db20665e4cf3dba8aab36aa275) | Give taps, doublets, volleys, fans, full charges and spin different hit signatures | 14 | 68.80 | 70.04 |
| [06](https://github.com/nearbycoder/brassfall/commit/452d9e32eeae75d853cd37ecd4109b77d3b90c87) | Attach fault and airstrike callouts to their actual damage instead of stacking labels | 19 | 68.90 | 70.04 |
| [07](https://github.com/nearbycoder/brassfall/commit/219cee6b428115965fcf71f8fe81ffac924075e5) | Keep the final damage ticket visible through armor breaks and the core collapse | 5 | 68.60 | 69.90 |
| [08](https://github.com/nearbycoder/brassfall/commit/4789fae7e4f6a35bf949620d5a7d26d77dafc20a) | Separate overlapping totals and reserve the reticle and HUD margins | 10 | 68.90 | 70.04 |
| [09](https://github.com/nearbycoder/brassfall/commit/8a4423dab45f93bf5ac5ca7a8346a718b0744fbc) | Give damage its own settings page with live preview, scale, labels and three styles | 19 | 68.90 | 70.04 |
| [10](https://github.com/nearbycoder/brassfall/commit/18c134065fe0c2e95c1bae0a26d38291242c79fd) | Bound on-screen clutter and stamp priority hits against bright skies | 14 | 68.80 | 70.04 |
| [11](https://github.com/nearbycoder/brassfall/commit/a9f286594e7ab59b5a330c16db5dec90f8d762f7) | Reveal the real streak multiplier, cap and remaining grace time | 19 | 68.90 | 70.04 |
| [12](https://github.com/nearbycoder/brassfall/commit/73b03d30fa88d92a594075adc43be67c70b285af) | Telegraph the last hit before a jump and send the fault pulse toward the next mark | 21 | 68.90 | 70.05 |
| [13](https://github.com/nearbycoder/brassfall/commit/934e9a6dbb09bb47a0b7cd602bed47ab9248858e) | Put the Rook tap rhythm and reload progress under the sight | 24 | 69.30 | 70.51 |
| [14](https://github.com/nearbycoder/brassfall/commit/11a79c02ff31e42a7e861022efce23db07331c08) | Distinguish early charge release and full flywheel speed with green cues | 27 | 68.90 | 70.01 |
| [15](https://github.com/nearbycoder/brassfall/commit/a1a3ed879cb5eef7accdf8b28ebfdf3b36a917e5) | Give supply and airstrike drones a visible expiry fuse and a last-chance warning | 30 | 68.90 | 70.04 |
| [16](https://github.com/nearbycoder/brassfall/commit/1fbbe9f08d22dce6e95ec5d371aa9f81f7ffd2d4) | Chain numbered locks with a next-hop trail and a bank of completion lights | 1 | 68.90 | 70.04 |
| [17](https://github.com/nearbycoder/brassfall/commit/b3decfbcc30f7b7732d0e4bfd7211a2207405769) | Raise the pitch of a sustained streak and show the active overdrive multiplier | 6 | 68.90 | 70.00 |
| [18](https://github.com/nearbycoder/brassfall/commit/77fd20d182ffb984fafd9b5a8c91075e34aa5982) | Record the biggest single hit of each core and the whole campaign, excluding overkill | 11 | 68.90 | 70.04 |
| [19](https://github.com/nearbycoder/brassfall/commit/461e2687df08f457b28894005e593ffcdbfeb53e) | Award 90 optional stamps for streaks, rotating yard objectives and salvage | 16 | 68.70 | 70.00 |
| [20](https://github.com/nearbycoder/brassfall/commit/f7a83e96d0dd21b4742aa79c44b3b9466285f50a) | Put a live, illustrated work order sheet in the pause menu | 21 | 68.90 | 70.05 |
| [21](https://github.com/nearbycoder/brassfall/commit/fa4fb5421369b29f6ca21be229ca896293648000) | Track the next unfinished order in the yard and punch a slip as it clears | 26 | 68.60 | 69.90 |
| [22](https://github.com/nearbycoder/brassfall/commit/e3e822bff1fa8a365fad69ba9e3da8953f95b63e) | Unlock seven new critical inks and let players pin a favorite or follow the newest | 5 | 68.60 | 69.90 |
| [23](https://github.com/nearbycoder/brassfall/commit/fc65526e399dfc2b37123e39de0b172437be25a7) | Celebrate a new ink on the punched slip and the end-of-core report | 9 | 68.90 | 70.04 |
| [24](https://github.com/nearbycoder/brassfall/commit/e3f131313e8e9a004cf73dc1af069be566e00e70) | Pace salvage orders across later armor layers and compare four play styles | 13 | 68.90 | 70.04 |
| [25](https://github.com/nearbycoder/brassfall/commit/bf67bf7a29ad84df745e7cd0cd9ce14547db7401) | Offer three overtime drones to rescue a single missed salvage order on the last layer | 20 | 68.90 | 70.03 |
| [26](https://github.com/nearbycoder/brassfall/commit/9ca6ee0c8ffaad3e90e6b409c06ef524b2823d77) | Show the fifth-hit air support rhythm and mark assisted totals with paired chevrons | 23 | 69.00 | 70.11 |
| [27](https://github.com/nearbycoder/brassfall/commit/ba484e81f7d83b658bcb96f334ae6a2e3745d5b0) | Kick a ring of colored shards out of armor breaks and punch in the last hit at collapse | 27 | 68.90 | 70.01 |
| [28](https://github.com/nearbycoder/brassfall/commit/d9d28444f5630847c3ccccfb57c7fe80222a32c7) | Protect labels against backlight and keep support and work orders clear at maximum size | 28 | 68.90 | 70.01 |
| [29](https://github.com/nearbycoder/brassfall/commit/d75415b9c217761927d759e3af07350133fa1cce) | Separate the order tracker from tutorial hints and verify style and ink controls on gamepad | 29 | 69.50 | 70.45 |
| [30](https://github.com/nearbycoder/brassfall/commit/fa3e3854a2087702133c0644d79695377ccb6645) | Show the earned palette on the campaign report and title, protect supply labels and fit the preview | 30 | 68.90 | 70.04 |
