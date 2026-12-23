# Pirate audio: where each file comes from

| Files | Source | Licence |
| --- | --- | --- |
| `music.ogg` | Original tune written for this game, played with the FluidR3 GM soundfont by Frank Wen | Soundfont: MIT |
| `cannon_*`, `broadside`, `splash`, `bell`, `coins`, `place`, `pick`, `button`, `game_over` | Synthesized from scratch for this game | No third-party material |
| `voice_*` | Generated speech from [Kokoro-82M](https://huggingface.co/hexgrad/Kokoro-82M) (voice `am_santa`), lowered and roughened | Model: Apache-2.0 |

`PirateAudio.cs` loads the files by name. A missing file falls back to the clip set on SoundManager.
