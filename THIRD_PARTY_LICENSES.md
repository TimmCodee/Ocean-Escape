# Ocean Escape soundtrack

| Use | Music and original source | Artist | License |
| --- | --- | --- | --- |
| Main menu | [Beach Party](https://incompetech.com/music/royalty-free/index.html?Search=Search&isrc=USUAN1100613) | Kevin MacLeod | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Game use and redistribution permitted with attribution. |
| Main menu | [Cozy Island Music free demo](https://hiimspaceyyy.itch.io/cozy-island-music) | Spaceyyy | The creator allows personal and commercial games, apps and videos without credit. Redistribution of the music as audio or as an asset pack is prohibited. |
| Level background | [SomeWhatGood: Beach](https://flowerheadmusic.itch.io/somewhat-good-beach) | flowerhead | The creator offers the 11 tracks as royalty-free, loopable video game music. The listing gives no explicit attribution or standalone redistribution terms. Credit flowerhead and keep raw files local. |
| Level background | [Suspense Adventure Loop – Positive Cartoon Music](https://pixabay.com/music/sneaky-suspense-adventure-loop-positive-cartoon-music-249645/) | Cyberwave-Orchestra | Pixabay Content License. Content ID registered. |
| Crab chase | [Hyper Piz – Quirky Chase Loop](https://pixabay.com/music/build-up-scenes-hyper-piz-quirky-chase-loop-268241/) | Sonican | Pixabay Content License. Content ID registered. |
| Crab chase | [Cheerful Toon Chase](https://pixabay.com/music/cartoons-cheerful-toon-chase-588539/) | 51604229 | Pixabay Content License. |
| Extreme chase | [Determined Pursuit](https://opengameart.org/content/determined-pursuit-epic-orchestra-loop) | Emma_MA | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/). Game use and redistribution permitted. Credit optional. |
| Future boss fights | [Cartoon Battle](https://pixabay.com/music/adventure-cartoon-battle-445629/) | Alex_Besss | Pixabay Content License. |
| Future boss fights | [Boss Battle Music](https://opengameart.org/node/55649) | Juhani Junkala (SubspaceAudio) | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/). Game use and redistribution permitted. Credit optional. |

The [Pixabay Content License](https://pixabay.com/service/license-summary/) permits incorporating the tracks into a game without attribution. Standalone redistribution of the raw audio is prohibited.

## Required credit

“Beach Party” by Kevin MacLeod (incompetech.com), licensed under [Creative Commons Attribution 4.0 International](https://creativecommons.org/licenses/by/4.0/). [Original track and ISRC USUAN1100613](https://incompetech.com/music/royalty-free/index.html?Search=Search&isrc=USUAN1100613). Music is looped and crossfaded during playback.

## Manual downloads

Place the files under `Assets/Audio/Music/`, then add the imported clips to the matching list in `Assets/Resources/MusicCatalog.asset`. Menu and level lists rotate on scene entry. Chase lists rotate on encounter start. Gameplay starts the Extreme list on Extreme difficulty and uses Crab Chase as its fallback.

- `Menu/` — Download the free Spaceyyy demo. It contains Beach Day, Beach Day (Calm), and Sunset Shore in OGG. The full pack requires payment.
- `Level/` — Use itch.io's free download option for SomeWhatGood: Beach. The listing includes Dolphin Shores, Castles Made Out Of Sand, LG GB130 Ringtone, Bubble Lagoon, Nostalgic Breeze, Beach Shopping Network, Coastal Catnaps, Shrimp Samba, Penguin Beach, Seahorse Riders, and Bossa Nova Days. Download Suspense Adventure Loop from its Pixabay page.
- `CrabChase/` — Download Hyper Piz and Cheerful Toon Chase from their Pixabay pages.
- `Boss/` — Download Cartoon Battle from its Pixabay page. The Boss list is available to future encounters through `Soundtrack.BeginBossFight()` and `Soundtrack.EndBossFight()`.
