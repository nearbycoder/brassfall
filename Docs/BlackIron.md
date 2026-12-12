# Black Iron iteration log

Each change below was committed separately. For each commit the bot completed the 30-core campaign in a macOS Unity capture player. The simulation tests also finished all 30 cores under four input policies. The mouse run uses the aiming camera. Its tick count can vary with camera timing. The other four runs are deterministic.

| Pass | Change | Unity ticks | Simulated minutes across four policies |
| ---: | --- | ---: | --- |
| [01](https://github.com/nearbycoder/brassfall/commit/4336b1fea8ffbeb41fd682d1731fd34f49ec3622) | Reward deliberate Rook taps and preserve legacy input replays | 33,269 | 16.0 / 24.6 / 32.5 / 75.7 |
| [02](https://github.com/nearbycoder/brassfall/commit/058d3dd4a51b3819324a520db5a83732b12c5a6a) | Give Jackal a committed two-hit echo per tap | 32,584 | 16.0 / 24.6 / 37.0 / 71.9 |
| [03](https://github.com/nearbycoder/brassfall/commit/dc665cc04d2316318d7e0bea20dc159333e9a334) | Let Harrier steer three-hit volleys with a finishing bonus | 32,090 | 15.9 / 22.7 / 36.3 / 75.6 |
| [04](https://github.com/nearbycoder/brassfall/commit/a2addf9747f176585116fb717d800e4761d4d32e) | Turn Mammoth into a five-point fan with one mark per blast | 32,501 | 16.2 / 23.7 / 31.2 / 68.4 |
| [05](https://github.com/nearbycoder/brassfall/commit/9d17389632958f426f8b47a31b466c4ffb4bfba0) | Charge Osprey on hold and release early for partial power | 35,080 | 18.8 / 25.1 / 34.2 / 66.0 |
| [06](https://github.com/nearbycoder/brassfall/commit/20a64a8cac3c72ad946877287d9dbb3726fcc211) | Build Atlas momentum and let it coast between targets | 30,422 | 18.8 / 22.1 / 35.1 / 65.6 |
| [07](https://github.com/nearbycoder/brassfall/commit/4ff72bd90d9be570a77029216abdbeb98c361941) | Show fire patterns and charge state on the sights and in the armory | 30,564 | 18.8 / 22.1 / 35.1 / 65.6 |
| [08](https://github.com/nearbycoder/brassfall/commit/20e7f1d3ea7767f947a976bf0fc7a258fb86d7d4) | Trace distinct shot paths with echo trails and five impact points | 30,414 | 18.8 / 22.1 / 35.1 / 65.6 |
| [09](https://github.com/nearbycoder/brassfall/commit/8b3674df34cc56e3e76792cd2df5000e67481932) | Animate distinct recoil, charge glow and rotary motion | 30,422 | 18.8 / 22.1 / 35.1 / 65.6 |
| [10](https://github.com/nearbycoder/brassfall/commit/f2ecf2cf5f8ec0dea4f455eafeee4e9e5303710f) | Link three consecutive mark jumps to discharge a fault through the armor | 25,409 | 15.7 / 17.5 / 30.9 / 60.1 |
| [11](https://github.com/nearbycoder/brassfall/commit/e46a24421fe0d52f87ce4c4f170cc6ec25630b86) | Burn a moving fault line between marks and telegraph its timer | 25,409 | 15.7 / 17.5 / 30.9 / 60.1 |
| [12](https://github.com/nearbycoder/brassfall/commit/0c675bf5c6f462330de4cebf8477925390a7c89b) | Wire the numbered locks together and expose a live progress ring | 25,409 | 15.7 / 17.5 / 30.9 / 60.1 |
| [13](https://github.com/nearbycoder/brassfall/commit/444959f1ed276c6ac6298772004c9d74361eddb1) | Strip paint down to oxidized steel and bake oil and weld stains into the slabs | 25,409 | 15.7 / 17.5 / 30.9 / 60.1 |
| [14](https://github.com/nearbycoder/brassfall/commit/623fe8e6008c423a3fd94f626c9cb55ed41d142e) | Forge a segmented kiln iris and rework all six Blender skins | 25,409 | 15.7 / 17.5 / 30.9 / 60.1 |
| [15](https://github.com/nearbycoder/brassfall/commit/ee502c943e462fbc9d7d97434498e124dd32d53c) | Reduce repeated bevels and upload the new armor and equipment meshes once | 25,409 | 15.7 / 17.5 / 30.9 / 60.1 |
| [16](https://github.com/nearbycoder/brassfall/commit/be12ca5ea9d88d7cb7f86dfa67f1debca5c571da) | Give all six yards shifting weather with ash, grit, sleet, rain, embers and green fallout | 25,409 | 15.7 / 17.5 / 30.9 / 60.1 |
| [17](https://github.com/nearbycoder/brassfall/commit/c04f0a2c4c7a38f5b6dc7114cd11b2890de02ba2) | Build six skyline silhouettes from rusted headframes to the broken signal array | 25,409 | 15.7 / 17.5 / 30.9 / 60.1 |
| [18](https://github.com/nearbycoder/brassfall/commit/2563808f532b26112891c55c54cfcc9665dcbba0) | Pull the outer skin apart into spinning slabs on every core collapse | 25,113 | 15.7 / 17.5 / 30.9 / 60.1 |
| [19](https://github.com/nearbycoder/brassfall/commit/c0747f8d5712a7653788a6ce39ce5114d5937d61) | Replace rectangular menu chrome with stamped steel, die-cut controls and workshop illustrations | 25,409 | 15.7 / 17.5 / 30.9 / 60.1 |
| [20](https://github.com/nearbycoder/brassfall/commit/5c3e1c611f7a49c34bbc2fc03b54be2f573fd995) | Make the workshop a parts catalog with illustrated work orders and exact before-and-after stats | 24,888 | 15.7 / 17.5 / 30.9 / 60.1 |
| [21](https://github.com/nearbycoder/brassfall/commit/fb96b01dc1f8217a1ac362369af64dd9c9036d06) | Rasterize labels at output resolution and animate the work order without hiding prices | 25,409 | 15.7 / 17.5 / 30.9 / 60.1 |
| [22](https://github.com/nearbycoder/brassfall/commit/b09ee3190c8e424e23e01567b6be62e8b2f68c67) | Replace the armory grid with a draggable high-resolution equipment turntable | 25,409 | 15.7 / 17.5 / 30.9 / 60.1 |
| [23](https://github.com/nearbycoder/brassfall/commit/7c7f948381d2f79d91e6592ad74f5bc9a2c3c097) | Turn the title and pause screens into an animated shift log with a campaign route | 25,409 | 15.7 / 17.5 / 30.9 / 60.1 |
| [24](https://github.com/nearbycoder/brassfall/commit/f992854f0ddf89765820136c67d4cdc6529efce8) | Fit a four-channel mixing desk with draggable faders, quick mute and saved levels | 24,886 | 15.7 / 17.5 / 30.9 / 60.1 |
| [25](https://github.com/nearbycoder/brassfall/commit/e805e21155f96c3bd60e0713afdd0a4f10fc35b6) | Support genuine 1440p and 2160p rendering with saved video presets and live output readout | 25,409 | 15.7 / 17.5 / 30.9 / 60.1 |
| [26](https://github.com/nearbycoder/brassfall/commit/c2d977d43686534a001fa07e98c8abfc6352d8c9) | Add saved aim, feedback, reduced motion, particle and HUD preferences | 24,886 | 15.7 / 17.5 / 30.9 / 60.1 |
| [27](https://github.com/nearbycoder/brassfall/commit/45a7ce8c29d170bb3164e08a1300f89bb56f4758) | Throw hot sparks, vent expanding impact smoke and animate the combat readouts | 25,409 | 15.7 / 17.5 / 30.9 / 60.1 |
| [28](https://github.com/nearbycoder/brassfall/commit/475aaf602fb5669fc6745360baa3084aa745617d) | Deal illustrated perk tickets and record each victory on an animated shift report | 25,409 | 15.7 / 17.5 / 30.9 / 60.1 |
| [29](https://github.com/nearbycoder/brassfall/commit/cd41abb59b563d9ef30a75decb0d2d96da74cf4c) | Wire six distinct shot voices and separate effects, room tone and interface buses | 24,888 | 15.7 / 17.5 / 30.9 / 60.1 |
| [30](https://github.com/nearbycoder/brassfall/commit/ba76c087d8bbbc5c1c8891ef6ea8407d7f5a2d47) | Crossfade six yard scores, loop with an overlap and duck music for menus | 25,409 | 15.7 / 17.5 / 30.9 / 60.1 |

The single audio generation batch followed pass 30. The release check also corrected turntable framing for short models, checked each equipment preview, and verified the audio crossfade with the finished bank. The final run is documented in [Testing](Testing.md).
