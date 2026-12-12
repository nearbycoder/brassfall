# Black Iron score

The browser game and release builds include a six-track instrumental score and 23 effects. The game plays local recordings without contacting an audio service. All source recordings for this release were generated with ElevenLabs in one batch. Each track has a four-second overlap at its loop point and when changing yards. The settings menu shows the current track.

| Yard | Track | Duration |
| --- | --- | ---: |
| Pine Ridge | Dead Weight | 1m 52s |
| Dust Basin | Kiln Road | 1m 52s |
| Cold Snap | Below Zero | 2m 08s |
| Night Watch | Night Relay | 2m 08s |
| Afterburn | Firebreak | 2m 08s |
| Dead Signal | Last Transmission | 2m 08s |

## Building with your own sound

The standalone recordings are excluded from the source repository. To create a new bank, use the names from [the manifest](../Art/audio.json). Write the music as Shift0 through Shift5 in track order. The effects use the exact names in the effects object. Put the resulting WAV files under Game/Assets/Resources/Sound. Unity imports them on the next build. An unpopulated bank leaves its channels silent. The game never creates a synthetic fallback.

For MP3 inputs, the optional [mastering script](../Tools/mix.py) uses Python 3, NumPy and FFmpeg. It takes a folder of the 29 named input files and writes a local WAV bank. It normalizes level, trims delays, layers transients and adds a shared wind bed for the transitions. Keep your originals outside the output folder.

~~~sh
python3 Tools/mix.py /path/to/local/mp3s
~~~

The script works offline and makes no paid requests. The release's source prompts asked for 128-second instrumentals with a shared D minor motif and a 120 BPM pulse. Actual performances vary in timing. The shorter opening tracks retain their generated endings. The mixer uses equal-power fades to smooth those differences. To reproduce the requests externally, see the [music API](https://elevenlabs.io/docs/api-reference/music/compose) and [sound effect API](https://elevenlabs.io/docs/api-reference/text-to-sound-effects/convert).
