# KyPerformanceAndNetworking

Smoother multiplayer, faster big bases and less stutter while travelling, in one mod.

**In development.** Nothing has been released yet, and there is no gain to use so far: the groundwork is being built and tested first. This page will list a feature only once it is in the mod and was measured.

## Planned
- Networking: fair sending to every player, less data, smooth motion of other players
- Streaming: no freeze when crossing zones, arriving at a base or finding a new place
- Simulation and drawing: large bases, farms and tame herds cost less
- Saving and memory: no save freeze, level memory in long sessions

Each part gets its own switch. World files stay as the game writes them.

## How to use
- Requires **KydlCore** (installed automatically by the mod manager).

## Configuration
`BepInEx/config/com.kydldev.KyPerformanceAndNetworking.cfg` (or the in-game config manager):

| Section | Setting | Default | What it does |
|---------|---------|---------|--------------|
| General | Enable Mod | true | Switches the whole mod on / off while playing |
| Gameplay changes | I Understand That These Changes Affect Gameplay | false | Nothing in this category works before you switch this on. Everything in it is off by default |
| DebugLog | Enable | false | Detailed lines in the BepInEx log for bug reports |

Every part of the mod has its own checkbox. The text of each setting tells what it does and its benefits; in *Gameplay changes* also its side effects. On a server the admin decides what counts for everybody.

Edits to the file are picked up while the game runs.

## Multiplayer
Made for the server first: install it on the server (or on the PC of the player who hosts), and everybody who plays there benefits. For players it is optional: those without the mod can join, and those who have it also get the parts that only a PC can do, such as more FPS. Versions with the same first number play together (1.2.0 with 1.5.3); after a change of the first number everybody who has the mod needs the new one.

## Bug reports
Turn on `[DebugLog] Enable`, reproduce the problem, and attach `BepInEx/LogOutput.log`.

---

![KydlDev](https://raw.githubusercontent.com/kydlDev/.github/main/branding/KydlDev-banner-960x240.png)

## Get help and stay in touch
Questions, bug reports, ideas or mod requests? Come say hi in the **KydlDev Discord**: **https://discord.gg/tX2CcTNC4W**
Everyone is welcome, and it is the quickest way to reach me. Source code and issues: https://github.com/kydlDev
