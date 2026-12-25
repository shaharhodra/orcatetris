# Pirate audio: where each file comes from

| Files | Source | Licence |
| --- | --- | --- |
| `music.ogg` | Original tune written for this game (`nightwatch` in Tools/pirate-audio/calm.py), played with the FluidR3 GM soundfont by Frank Wen | Soundfont: MIT |
| `cannon_*`, `broadside`, `splash`, `bell`, `coins`, `place`, `pick`, `button`, `game_over`, `hint`, `symbol_*` | Synthesized from scratch for this game | No third-party material |
| `level_complete`, `next_level`, `good_news`, `combo_*` | Short tunes written for this game, played with the FluidR3 GM soundfont | Soundfont: MIT |
| `voice_*` | Generated speech from [Kokoro-82M](https://huggingface.co/hexgrad/Kokoro-82M) (voice `bm_lewis`), lowered and roughened | Model: Apache-2.0 |

`PirateAudio.cs` loads the files by name. A missing file falls back to the clip set on SoundManager.
