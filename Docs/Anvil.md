# Anvil · 1.7

[Play Brassfall](https://nearbycoder.github.io/brassfall/play/) · [Watch the run](https://nearbycoder.github.io/brassfall/media/gameplay.mp4) · [Campaign checks](Testing.md)

## A shift in the yard

Select the ticket on the title screen to open the campaign map. Each illustration shows a different yard, from the sawtooth hills of Pine Ridge to the long shadows of Night Watch. Browse ahead to see the next Citadel or look back at the perks you picked. The map leaves your save alone.

![Night Watch with five cleared cores and the Hot Streak perk](../site/media/map.webp)

The Workshop shows your current rank, the next stat and the remaining cost on the same order. A temporary rank cap now tells you when the next rank opens. The Armory shows the outline of every model. Use the turntable to compare their finishes under the same lights.

![A partially funded Overclock order](../site/media/shop.webp)

Perk cards carry a different ink for each family. The debrief shows the yard you cleared, your biggest hit and any newly issued equipment. Pausing puts your three orders together on a shift sheet.

![The first choice of permanent perks](../site/media/draft.webp)

## What the runs showed

The clearest early reward is seeing the first Impact order fill, then watching base power rise from 1 to 1.5. The walking bot reached it after 66 seconds. The last rank stayed beyond an hour on all 243 perk paths under the tested rush policy. The campaign map preview was tested with a new save. Looking at Dead Signal and choosing Start Campaign still began at Pine Ridge.

Night Watch is the hardest scene to read in the recordings. Rain, critical hits and a supply drone compete with the orange mark. Focus keeps the gauges at the edges and hides secondary labels. For a quieter view, try Focus with Compact damage numbers and smoke off. Whether the middle of a run stays fun for a full hour still needs human playtesting.

![Focus layout during a rainy shift](../site/media/focus.webp)

## Model and display checks

The 16 Blender objects and Unity exports each total 81,736 triangles. The geometry test checks each model's count, finite coordinates, unit normals and nonzero triangle areas. It caught thin bevels that collapsed in the exported data. Run `blender -b Art/Brassfall.blend --python-exit-code 1 -P Tools/check_models.py` to repeat the check.

The first mobile builds exposed an error in the shared material shader. It now keeps vertex colors and the fragment output at full precision. The build script stops on shader errors even if Unity reports player success. New Android emulator, iPhone simulator and browser captures showed the textured models.

A separate particle test filled all four budgets and cleared the mesh at zero. At 4,800 particles, updating and batching took 1.51 ms at the median and 1.56 ms at the 95th percentile on the test Mac. These timings cover the particle CPU work only. GPU rendering time and phone performance can differ.

## Thirty passes

Each linked revision had a macOS Unity QA build, a 30-core campaign and replay check, and six pacing policies. The player rendered menu captures and selected gameplay windows at 1366 × 768. It simulated the intervening ticks without drawing every frame. The focus core received additional sampling. The campaign column measures simulated active play, excluding menus and time spent inspecting the art.

For each pass, the replay had to match the completion state, stamps, best hit, shot count and cash. The bot had to buy all 144 ranks and reach the last purchase after at least 60 active minutes. See [Testing](Testing.md) for the separate walking, touch and controller tests.

| Pass | Change | Focus core | Campaign |
| --- | --- | ---: | ---: |
| [01](https://github.com/nearbycoder/brassfall/commit/b12c969e6b23ba9989c0a90e22c0f6afb4a78155) | Bake the actual bevels into the Blender collection and retain painted cylinder walls | 01 | 70.0 min |
| [02](https://github.com/nearbycoder/brassfall/commit/8e0c301693b160ed9a697608b26bec949f826ba1) | Give Rook a checkered ochre spine, castle stamp and sculpted leather panels | 03 | 70.1 min |
| [03](https://github.com/nearbycoder/brassfall/commit/49df3b80c24171180dd37e69ad9fbae8105197a5) | Reshape Jackal with a forked turquoise mask, enamel fangs and a swept tail | 06 | 70.1 min |
| [04](https://github.com/nearbycoder/brassfall/commit/3e868e2a2a978bf9b0874589ad933bbf0d8c11f3) | Layer an olive fairing, swept feathers and turquoise glass onto Harrier | 10 | 70.0 min |
| [05](https://github.com/nearbycoder/brassfall/commit/9ffe6385023230bffb255e59d3ddc9586a2ae209) | Sculpt Mammoth in furnace red with a mill seal, raised ridges and bone tusks | 14 | 70.0 min |
| [06](https://github.com/nearbycoder/brassfall/commit/0bb8f3a9aa38dcfd8136a6367fc4502ac31bc565) | Shape Osprey around a blue keel, layered feather tail and graduated glass | 19 | 70.1 min |
| [07](https://github.com/nearbycoder/brassfall/commit/9123cdc8d325ad0a8b1054583e831c19c01f6788) | Cast Atlas in dark iron with a copper sunwheel and split red crest | 05 | 69.9 min |
| [08](https://github.com/nearbycoder/brassfall/commit/cf3b05d228bf8eb13535e3f2f38ff8cf068b76f5) | Model two stitched field gloves and shade the fine canvas weave separately from steel | 10 | 70.0 min |
| [09](https://github.com/nearbycoder/brassfall/commit/b70cbf2d89a2ca9806da4be3128b70f3a9946f5e) | Press octagonal frames, vents and yard-specific enamel codes into the cube plates | 19 | 70.1 min |
| [10](https://github.com/nearbycoder/brassfall/commit/05261e397f322bba702cf7baaa6bc6060fad011b) | Cast new Citadel crowns and illuminate them above reinforced warning corners | 14 | 70.0 min |
| [11](https://github.com/nearbycoder/brassfall/commit/56003609467a6440d918ae8b3384be32d0951915) | Separate the ceramic iris from a diamond interlock with a clear number well | 19 | 70.1 min |
| [12](https://github.com/nearbycoder/brassfall/commit/3332368e977248cd1e2caba350db39666ff0f2b3) | Give the supply drone illuminated skids and counter-rotating fan models | 21 | 70.3 min |
| [13](https://github.com/nearbycoder/brassfall/commit/76b31e6f9bdcb05d290fcc58ce265aa23b7127b7) | Bring a banded salvage canister out of Blender and couple it to a rotating recovery signal | 24 | 70.3 min |
| [14](https://github.com/nearbycoder/brassfall/commit/e8c00bb54b5c3e99e3c7327877a88aab96decf83) | Finish the yard cranes with traveling hooks, windowed cabs and lit service gates | 27 | 70.1 min |
| [15](https://github.com/nearbycoder/brassfall/commit/63111b731f8a8b39a78192973ee327553066dbd4) | Relight rotating exhibits and pull the cropped Rook into the studio frame | 30 | 70.7 min |
| [16](https://github.com/nearbycoder/brassfall/commit/140af9cdd9041fe9b95699d9e749af05d9484450) | Print six original yard panoramas on the title screen campaign ticket | 01 | 70.0 min |
| [17](https://github.com/nearbycoder/brassfall/commit/8953f20735b03f4962e659e4fbc6de314527b783) | Browse all six shifts and their earned perks on a campaign map without skipping cores | 06 | 70.1 min |
| [18](https://github.com/nearbycoder/brassfall/commit/23b8349898fa3f0483038656ef68ad17582373ef) | File completed orders on a clipped shift sheet and show the exact save before restarting | 11 | 70.0 min |
| [19](https://github.com/nearbycoder/brassfall/commit/84b4d2dc525a49203b73409e4d17cce3b87b70a6) | Make the field manual browsable with topic tabs and a device-aware key chart | 16 | 70.1 min |
| [20](https://github.com/nearbycoder/brassfall/commit/afad80a7a9c1cd7585b80133c0c9be13fcf5abbb) | Show real track progress, jacket art and live controller dead zones in settings | 21 | 70.3 min |
| [21](https://github.com/nearbycoder/brassfall/commit/ab11b5fa9d7ce703b0f239167ddf6db72b2859c6) | Add a saved Focus HUD with compact gauges, fewer callouts and a sight-color preview | 26 | 69.9 min |
| [22](https://github.com/nearbycoder/brassfall/commit/287bb6de653cec77cbcc7d33938ea60c53fbeef8) | Distinguish rank caps from completion and stamp accurate funding on each parts order | 05 | 69.9 min |
| [23](https://github.com/nearbycoder/brassfall/commit/6a8f08d755e29dfd3bfdd2ad0912872d481acc4e) | Project the six Blender silhouettes onto the Armory rail and add turn and reset controls | 09 | 70.2 min |
| [24](https://github.com/nearbycoder/brassfall/commit/6961108b514fe90803b87049787eebec2420a359) | Color-code permanent perks and show the five earned insignia slots during each draft | 13 | 70.0 min |
| [25](https://github.com/nearbycoder/brassfall/commit/c45663d09d760a2de416707864aa868212f042fb) | Print a yard postcard for every cleared core and preview newly issued equipment | 20 | 70.0 min |
| [26](https://github.com/nearbycoder/brassfall/commit/e4f94a9638c30883e892d374e44ac45565937941) | Teach movement, aiming and timed hits in short context-sensitive prompts | 23 | 70.3 min |
| [27](https://github.com/nearbycoder/brassfall/commit/10c636eba3ad0657ca2b1a26e8ee7bd14c7151dc) | Make lock progress, drone lifetimes and offscreen bearings easier to track in combat | 27 | 70.0 min |
| [28](https://github.com/nearbycoder/brassfall/commit/16bcda941d7565ad8f7f247dd862417a91e4b45c) | Mirror phone move, aim and action zones and keep them clear of either display cutout | 28 | 70.0 min |
| [29](https://github.com/nearbycoder/brassfall/commit/9e5817002925b5b12b4f2bb7d49356b8bc4d1bbf) | Give every menu action an illustrated key, explicit save language and press feedback | 29 | 70.0 min |
| [30](https://github.com/nearbycoder/brassfall/commit/037cfee3ed5dcab533c649a9cec167c11dba0f39) | Resume in the saved yard with the equipped model and honor reduced motion on the title and iris | 30 | 70.7 min |
