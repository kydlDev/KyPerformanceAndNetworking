# KyPerformanceAndNetworking

Smoother multiplayer, faster big bases and less stutter while travelling, in one mod.

**In development, not released.** The parts below are in the mod. What was measured has a number; what still waits for its test is listed too.

## What it does
- **Large bases:** buildings are drawn as blocks, what stands behind walls or is too small to see is left out, and support, rain and damage are only checked where something changed.
- **Loading and travelling:** objects appear by time and the nearest first, ground is built by several cores, and a loading screen ends when the place is ready.
- **Multiplayer:** a steady share for every player, only the changed part of each object, fights and players first.
- **Creatures, farms, fires:** large herds, fields and hundreds of fires cost much less.
- **Saving and memory:** a world save stops the game for a much shorter time, and memory is cleaned up in calm moments.

Every part has its own switch and can be changed while playing. World files stay as the game writes them.

## Measured so far
One player on a fast PC, by day, standing still, test version of 28 December 2026:

| Place | FPS without | FPS with the mod |
|---|---|---|
| Base of 25,000 pieces | 72 | 132 |
| Base of 50,000 pieces | 34 | 131 |
| Castle of 25,000 pieces, outside / inside / upstairs | 38 / 39 / 41 | 97 / 86 / 75 |
| Farm with 80 loxes | 136 | 155 |
| 1,000 campfires | 6 | 56 |
| 2,000 torches | 63 | 92 |
| 2,000 glowing mushrooms | 120 | 173 |
| Empty land | 173 | 183 |

Coming back through a portal into a base of 100,000 pieces: the loading screen took 4 to 5.5 seconds instead of 28 to 38. Saving a world with 4.2 million objects stopped the server for 0.07 to 0.36 seconds instead of 0.75 to 1.2.

## Still to be tested
- Several real players, crossplay, and slow or bad connections
- PCs with few cores, 8 GB of memory or a small graphics card
- Large bases in the Ashlands and the Deep North
- Most settings in *Gameplay changes* (all off by default)
- The newest parts: shadows of buildings from simple models, thinner smoke at many fires, equal sounds, and the counting of repeated errors in the log
- Memory: a large base takes 1 to 2 GB more with the mod in the last measurement, and part of it stays in use after you leave

## How to use
- Requires **KydlCore** (installed automatically by the mod manager).

## Configuration
`BepInEx/config/com.kydldev.KyPerformanceAndNetworking.cfg` (or the in-game config manager):

| Section | Setting | Default | What it does |
|---------|---------|---------|--------------|
| General | Enable Mod | true | Switches the whole mod on / off while playing |
| Gameplay changes | I Understand That These Changes Affect Gameplay | false | Nothing in this category works before you switch this on. Everything in it is off by default |
| Multiplayer | Upload Limit In KB Per Second | 4096 | The most the server or host uploads to all players together |
| Drawing | one switch for each part | mostly true | What is drawn less: far, hidden, tiny or foggy things, smoke, glow of plants |
| World saving, Memory, Game start, Server | one switch for each part | see its text | Shorter saves, objects of missing mods, faster start, reports for server owners |
| DebugLog | Enable | false | Detailed lines in the BepInEx log for bug reports |

Every part of the mod has its own checkbox. The text of each setting tells what it does and its benefits; in *Gameplay changes* also its side effects. On a server the admin decides what counts for everybody.

Edits to the file are picked up while the game runs.

## Multiplayer
Made for the server first: install it on the server (or on the PC of the player who hosts), and everybody who plays there benefits. For players it is optional: those without the mod can join, and those who have it also get the parts that only a PC can do, such as more FPS. Only the last number of the version may differ (1.2.0 plays with 1.2.3); after a bigger update (1.3.0) everybody who has the mod needs the new one.

## Bug reports
Turn on `[DebugLog] Enable`, reproduce the problem, and attach `BepInEx/LogOutput.log`.

---

![KydlDev](https://raw.githubusercontent.com/kydlDev/.github/main/branding/KydlDev-banner-960x240.png)

## Get help and stay in touch
Questions, bug reports, ideas or mod requests? Come say hi in the **KydlDev Discord**: **https://discord.gg/tX2CcTNC4W**
Everyone is welcome, and it is the quickest way to reach me. Source code and issues: https://github.com/kydlDev

## License

MIT, see [LICENSE](LICENSE). You are free to use and modify this mod. If you redistribute it or a modified version, keep the copyright notice and credit **kydl-dev** as the original author.
