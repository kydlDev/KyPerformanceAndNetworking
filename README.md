# KyPerformanceAndNetworking

Smoother multiplayer, faster big bases and less stutter while travelling, in one mod.

**In development, not released.** This page says for every part whether it was measured, only ran, or was never tried in a game.

## Contents
1. [At a glance](#at-a-glance)
2. [Performance](#performance)
3. [Network](#network)
4. [Saving, memory and game start](#saving-memory-and-game-start)
5. [Bugs of the game](#bugs-of-the-game)
6. [Gameplay changes](#gameplay-changes)
7. [For makers of other mods](#for-makers-of-other-mods)
8. [Who needs the mod](#who-needs-the-mod)
9. [Known limits](#known-limits)
10. [Settings and bug reports](#settings-and-bug-reports)

## At a glance
- **Performance:** large bases are drawn as blocks, hidden and tiny things are left out, and herds, farms, fires and storms cost less.
- **Network:** a steady share for every player, only the changed part of each object, fights and players first.
- **Saving and memory:** a world save stops the game for a much shorter time, and memory is cleaned up in calm moments.
- **Your choice:** every part has its own switch and can be changed while playing. World files stay as the game writes them.

How many parts were tested, one row for each area:

| Area | Measured | Runs, gain not measured | No clear result or no gain | Not tried in a game yet |
|---|---|---|---|---|
| Performance | 18 | 49 | 7 | 43 |
| Network | 8 | 18 | 0 | 35 |
| Saving, memory, start | 2 | 4 | 2 | 7 |
| Bugs of the game | 0 | 5 | 0 | 17 |
| Gameplay changes | 1 | 0 | 0 | 15 |
| Foundation and reports | 6 | 2 | 0 | 7 |

"Measured" = there is a number for it, or its results were compared with those of the game and were equal. "Runs" = it worked in a game without an error, but nobody measured what it brings.

## Performance
### Measured
One player on a fast PC, by day, standing still, the whole mod on, test version of 28 December 2026:

| Place | FPS without | FPS with the mod |
|---|---|---|
| Base of 25,000 pieces | 72 | 132 |
| Base of 50,000 pieces | 34 | 131 |
| Castle of 25,000 pieces, outside | 38 | 97 |
| Castle of 25,000 pieces, inside | 39 | 86 |
| Castle of 25,000 pieces, upstairs | 41 | 75 |
| Farm with 80 loxes | 136 | 155 |
| 1,000 campfires | 6 | 56 |
| 2,000 torches | 63 | 92 |
| 2,000 glowing mushrooms | 120 | 173 |
| Empty land | 173 | 183 |

Coming back through a portal into a base of 100,000 pieces: the loading screen took 4 to 5.5 seconds instead of 28 to 38.

### Switched on
| Setting | What you get | Tested |
|---|---|---|
| Enable Smoother Area Loading | The land nearest to you appears first, objects appear as fast as your PC can handle, and what you leave behind is removed bit by bit. | 15 parts: 5 measured, 8 run without an error, 2 not tried yet |
| Enable Lighter Building Checks | Pieces where nothing changed are no longer checked for support, rain and damage all the time. | 12 parts: 3 measured, 7 run without an error, 2 not tried yet |
| Enable Lighter Creature Targeting | A creature looks at its nearest enemies first and stops at the first one it notices, and large groups look for their way one after the other. | 6 parts: 3 measured, 3 run without an error |
| Enable Lighter Equipment And Animation | Gear, hair and animations of players, creatures, armor stands and doors are only updated when something changed. | 4 parts: 3 run without an error, 1 not tried yet |
| Enable Lighter Movement And Water | Leaves out work for things that stand still: items and creatures of other players that do not move, trees and rocks on unchanged ground, creatures on ground that cannot hurt them, and waves between two physics steps. | 7 parts: 1 measured, 4 run without an error, 2 not tried yet |
| Enable Lighter Mining | The parts of a large ore deposit break over several frames, and its shape is built once instead of once per part. | 4 parts: 4 run without an error |
| Enable Smoother Mass Actions | When very much is hit, harvested or removed at once, the work is spread over the next frames. | runs, gain not measured |
| Enable Lighter Menus And Build Mode | The build window, crafting window, item texts, status icons and the text under the crosshair are filled again when something in them changes, and ten times a second, instead of in every frame. | 7 parts: 5 run without an error, 2 not tried yet |
| Enable Lighter Smelters And Chests | Smelters make up for the time you were away in one go, chests are read again only when something in them changed, and empty stations are no longer sent to every player each second. | 4 parts: 1 measured, 3 run without an error |
| Enable Lighter Lights And Sounds | What you cannot hear or see from where you stand is not calculated, and of many equal sounds the 16 nearest play. | 10 parts: 6 run without an error, 3 not tried yet, 1 no gain seen |
| Draw Buildings As Blocks | Walls, floors, beams and roofs are drawn as blocks of 16 m instead of one by one. | measured |
| No Shadows Of Small Far Things | Dropped items, crops, berries and other things under two metres cast no shadow from 60 m on. | runs, gain not measured |
| Draw Equal Trees And Rocks Together | Trees, rocks and bushes of the same kind are drawn in one go instead of one by one, where the game does not do that yet. | no clear result yet |
| Skip Things Too Small To See | Far things that would be only a point or two on your screen are not drawn, also each single stone of a ruin. | no clear result yet |
| Even Mist At Any Frame Rate | The mist of the Mistlands is made by time, so it costs and looks the same at every frame rate. | runs, gain not measured |
| Animate Far Creatures Less Often | In a crowd, creatures and players more than 20 meters away are animated 10 to 20 times a second instead of in every step. | measured |
| No Text On Far Signs | The text of signs fades in from 55 meters on and is fully there from 35 meters on. | runs, gain not measured |
| Dim Glowing Plants | Thistles, yellow mushrooms and other glowing plants glow much less, near and far. | measured |
| Glow Of Plants In Percent | How much of their glow the plants keep with Dim Glowing Plants (0-100). | belongs to the line above |
| Fewer Particles Far Away | Embers, smoke, sparks and drifting snow of far objects rest while they are only a small spot on your screen. | no clear result yet |
| Skip Things Behind Walls | Furniture, lamps and fires that are completely behind walls, floors or roofs are not drawn. | measured |
| Show Less Smoke | You see only a part of the smoke; all of it is still there and does the same. | no clear result yet |
| Visible Smoke In Percent | How much of the smoke you see with Show Less Smoke (0-100). | belongs to the line above |
| No Snow Or Rain Under Roofs | No snow, rain or ash is drawn below a roof or an upper floor. | no clear result yet |
| Less Haze In Houses | The white haze of a storm no longer fills your rooms. | runs, gain not measured |
| Less Rain And Snow In Houses | While you are in a house, only a part of the falling rain and snow is drawn. | runs, gain not measured |
| Rain And Snow In Houses In Percent | How much of the rain and snow you see from inside a house with Less Rain And Snow In Houses (0-100). | belongs to the line above |
| Fewer Clouds Of Storm Haze | A storm draws fewer of its very large clouds, each a little denser. | measured |
| Storm Haze In Percent | How many of the clouds are drawn with Fewer Clouds Of Storm Haze (10-100). | belongs to the line above |
| Skip What Fog Hides | In thick fog and storms, what lies behind the white is not drawn. | measured |
| Keep A Steady Frame Rate | While the frame rate stays below the one you want, a little of the far picture is taken away, one step at a time: shadows, lights, grass, details. | runs, gain not measured |
| Frame Rate To Keep | The frames per second that Keep A Steady Frame Rate tries to hold (30-240). | belongs to the line above |

### Off until tested
Try them if you like, one at a time.

| Setting | What you get | Tested |
|---|---|---|
| Make New Land Step By Step | Trees, bushes and stones of land nobody has been to come over several frames instead of one. | not tried yet |
| Faster First Visit Of A New World | The spots of villages, ruins and caves of a new world are found with less work, at the same places. | not tried yet |
| Lighter Villages And Dungeons | Villages, ruins and dungeon rooms leave out hidden copies that the game never uses, and their files are read ahead. | not tried yet |
| Read Changed Objects Faster | Pieces with values of their own, for example from building tools, are read faster. | not tried yet |
| Check Lamps Only When You Move | Lamps and fires ask how far away you are only after you moved, not every second. | not tried yet |
| Even Ground At Tile Borders | Hoe and pickaxe leave no ridge in snow at the border of two pieces of land. | not tried yet |
| Fresh Chests For Other Mods | Mods that craft from chests or stock into them use a chest without opening it, and what they see can be a second old. | not tried yet |
| Let Still Animals Rest | With 20 or more creatures around you, those that have stood still for three seconds are looked after 12 instead of 50 times a second. | not tried yet |
| Keep Building Blocks On The Disk | The joined blocks of large buildings are kept in a cache folder, at most 1 GB, and read on your next visit instead of being joined again. | not tried yet |
| Share The Material Of Equal Water | Tiles of water that look exactly the same use one material together, so the graphics card is told less and the time of the waves is set once instead of once for each tile. | not tried yet |
| Draw Textures Without Holes As Solid | Materials of buildings whose texture has no holes are drawn as solid. | not tried yet |
| Take Mist Heights From The Map | The mist looks up the ground in the map of the land instead of sending 200 rays a second. | not tried yet |
| Far Buildings As Meshes Only | Building pieces further away than 40 m are drawn, but not created as objects. | not tried yet |
| Draw Heavy Equal Pieces As Copies | Heavy building pieces, such as stones of the Ashlands, lie in the memory of your graphics card once, and every block of a building draws copies of them. | not tried yet |
| Show Single Pieces While Building | While you hold a building tool, everything within 24 m is drawn piece by piece as in the game, and as blocks again when you put it away. | not tried yet |
| Draw Far Figures From Ready Poses | Players and creatures further away than about 45 m that stand, walk or run are drawn from ready poses that all figures with the same look share. | not tried yet |
| Small Shadows Only From Near Lamps | Only the three lamps or fires nearest to you throw shadows of small things. | not tried yet |
| Show Far Trees And Buildings | Trees and buildings are seen up to about 500 m away, drawn as simple copies without shadows. | not tried yet |
| Let The Graphics Card Choose Pieces | The graphics card finds out by itself which heavy pieces are in view. Needs DirectX 11 and Draw Heavy Equal Pieces As Copies. | not tried yet |
| Very Far Players Without An Object | Players further away than about 130 m are only drawn. Needs Draw Far Figures From Ready Poses. | not tried yet |
| Show Dug And Raised Ground From Afar | Hills, walls of earth and pits that somebody made are seen in the far land, too, as far as this PC knows them: a host knows the whole visited world, a guest what he has seen since he joined. | not tried yet |
| Show Trees Of Unvisited Land | Woods that nobody has entered yet are seen from afar as well: the number of the world says where the trees will stand. | not tried yet |
| Draw Far Fights From Ready Poses | Players and creatures that fight more than 45 m away are drawn from ready poses too: blows, stumbling and falling. | not tried yet |
| Rest Far Graves And Bodies | Graves of others have no shadow from 25 m and no sparks from 15 m on, and only the nearest 12 show a name. | not tried yet |
| Show Only The Nearest Names | Only the 12 players nearest to you have their name above their head. | not tried yet |
| Simpler Models From Afar | Rocks, plants and other things of nature that the game always draws in full get two simpler models for far away. | not tried yet |
| Soften Many Fires | With more than ten fires, torches and lamps around you each of them shines a little weaker, the more there are; the nearest ones keep most of their light. | not tried yet |
| Far Flames Burn Alike | With more than 24 fires, torches or lamps of the same kind, eight of them burn as in the game, and the others more than 12 m away show the same flames at their own places. | not tried yet |
| Renew Rain Shelter When Needed | The picture from above that tells where rain falls is made after a change, not once a second. | not tried yet |
| Start The Next Frame Earlier | The game already works on the next frame while the last picture is still being drawn, instead of waiting for it. | no gain seen |

## Network
### Measured
- A base of 100,000 pieces was sent completely after 30 seconds instead of 60.
- After arriving there, a PC sent 7 to 35 KB per second instead of 108 to 124.
- The insides of a dungeon: nothing sent from 192 m away, all 123 objects there at the door.

All of it with one real player. Several real players, crossplay and bad connections were not tested yet.

### Switched on
| Setting | What you get | Tested |
|---|---|---|
| Enable Smoother Multiplayer | Everybody gets updates at a steady pace, the most important ones first, and fast connections are used fully. | 44 parts: 7 measured, 17 run without an error, 20 not tried yet |
| Upload Limit In KB Per Second | The most this PC uploads to all other players together, in kilobytes per second (128-20480). | belongs to the line above |

What is inside *Enable Smoother Multiplayer*:

- **Measured:** the window of a line grows and shrinks; the server only goes through what changed, short list for a city; both sides tell each other what they can do; what is inside a dungeon is sent near its entrance; a PC sorts its waiting changes once; items that do not fit are not asked for; what a leaving player had finds an owner at once.
- **Ran without an error, gain not measured:** a late message does not give an object back; every player gets data at a steady pace, live position, the way ahead first; upload shared by need, limit for the total; fights, players and creatures first in every packet; trembling and floating things are told less often; a burning fire stores its fuel every half minute; changed ground is stored once per frame; an object is turned into bytes once for all players; only the changed bytes go over the line; records go packed; a message about one object goes only to players near it; the time of the world on a slow server; after a portal the server hears at once where you are; open portals cost almost nothing; equal content is not sent again; who takes care of what, one player after the other, zone by zone; hits, picked plants and station content reach the right PC.
- **Not tried in a game yet:** passengers on a ship move evenly; the time of sending goes with the own player; map markers of others move evenly; a creature nobody else can see is sent four times a second; crossplay messages are packed beside the game; who leaves sends his last data first; a player who still loads is not thrown out; a second join message is ignored; changes of the server are not overwritten; no freeze when a player leaves; a known server is joined without the crossplay question; all objects of one kind come from a list; a destroyed object is only told to who had it; how an animal leans is only sent when somebody could see it; birds and fish far from others are sent rarely; idle sounds of animals stay on their PC; hits also count when the attacker is far away; what a full station cannot take falls to the ground; ships, tames and bushes run on the PC of who uses them; the server says what it runs.

### Off until tested
| Setting | What you get | Tested |
|---|---|---|
| Follow The Ground Between Messages | Players and creatures of others that are told about rarely go over hills and through valleys instead of in a straight line. | not tried yet |
| Skip Places That Are Easy To Guess | Who runs straight on is told about four times a second instead of twenty, and at once when he turns or stops. | not tried yet |
| Best Player Runs Each Creature | A creature runs on the PC with the best line and frame rate for all players near it, not on that of the first to come. | not tried yet |
| Ground From The Server | The server builds the land ahead of a travelling player and sends it to him. | not tried yet |
| Server Runs Calm Creatures | A dedicated server calculates wild creatures that hunt nobody. | not tried yet |
| Try Extra Areas On The Server | A trial for Server Runs Calm Creatures (0-10). | not tried yet |
| Packets Without Extra Copies | Packets go to Steam and come from it without a copy in between. Only for Steam connections. | not tried yet |
| Small Messages First | Signs of life and small reports never wait behind large data. Only for Steam connections. | not tried yet |
| Cheaper Receiving | Messages from others are handed on directly, and a flood of them is spread over frames. | not tried yet |
| Even Movement Of Other Players | Other players and the creatures they run move evenly in every frame, instead of being pulled towards a guessed place. | not tried yet |
| Fast Lane For Movement | Where players and creatures are is also sent in small messages that never wait for a lost one. | not tried yet |
| Group Changes Of Far Buildings | Changes of buildings, chests, doors and fires more than 80 metres from a player wait up to 0.4 seconds, so several of them go to him in one message. | not tried yet |
| Prepare The Other Side Of Portals | While you stand at a connected portal, your PC prepares the ground of the other side, and a server with this on sends its objects as long as nothing around you is waiting. | not tried yet |

## Saving, memory and game start
Measured: saving a world with 4.2 million objects stopped the server for 0.07 to 0.36 seconds instead of 0.75 to 1.2, and all 156,546 compared objects were equal.

### Switched on
| Setting | What you get | Tested |
|---|---|---|
| Enable Calmer Memory Cleanup | The game's hourly cleanup waits for a loading screen, the menu or an empty server, and memory is tidied up behind the loading screen instead of in play or in a fight. | 5 parts: 2 run without an error, 2 not tried yet, 1 no clear result yet |
| Write Settings Files Once | While the game starts, the settings file of every mod is written once and not once for every setting. | no clear result yet |
| Always Save Changes Of Other Players | What another player changed, for example in a chest, is always part of the next world save. | runs, gain not measured |
| Shorter Freeze During World Save | When the world is saved, only the areas that changed are copied, not the whole world. | measured |
| Save At A Calm Moment | For the player who hosts: the automatic save waits until you stand still, sit, or have a menu or the map open, three minutes at most and never in a fight. | runs, gain not measured |
| Keep Objects Of Missing Mods | What was built with a mod that is missing is kept until the mod is back, not deleted. | not tried yet |

### Off until tested
| Setting | What you get | Tested |
|---|---|---|
| Keep World Map Pictures | The picture of the world map stays in a cache folder, about 50 MB for each world and 512 MB at most, and is read on your next visit instead of being calculated again. | not tried yet |
| Check Settings Files Less Often | Folders with settings files that mods watch are looked at every five seconds, not more than once a second. | not tried yet |
| Smaller Lists Of Grass | The lists of grass begin small and grow when needed, which saves memory. | not tried yet |
| Write The Log On Another Core | Ordinary lines of LogOutput.log are written every two seconds by another processor core instead of at once by the game. | not tried yet |
| Step Aside For Other Mods | When another performance mod changes the same part of the game, the part of this mod rests instead of the other one. | not tried yet |
| Keep Loading When A Mod Fails | When another mod has an error while the world starts, only its broken step is left out, and the log names the mod. | not tried yet |
| Reserve Memory For Fewer Cleanups | Memory is kept in reserve, so the game cleans up less often. | not tried yet |
| Prepare The World Save Ahead | The automatic save of the world is prepared during the 20 seconds before it, with a millisecond or two of each frame. | not tried yet |

## Bugs of the game
One switch, *Enable Game Bug Fixes*, on by default. The faults are rare, so many of these fixes still wait for their fault.

**Worked in a game:** items, carts and tombstones on low floors; nobody stays wet from water that is gone; fires forget dead creatures; fires keep their sound; boats take no damage on calm water.

**Not seen acting yet:** broken health value; creatures that cannot be tamed write no errors; one broken plant does not stop all others; missing effect of a mod; a zone that fails is not filled twice; sleep on a slow server; facing on ice; feasts show what is left; a chest opens at its first row; serpents at every frame rate; line of a workbench extension; letters that a font does not have come from another font; a chest reads its content when it is opened; Fresh Chests For Other Mods; a saved world that holds an object twice opens again; berries that a server owns can be picked; no ridge in snow at the border of two pieces of land (a switch of its own, off).

## Gameplay changes
These change how the game plays, so they stand apart from everything above. All are off, and nothing here works before *I Understand That These Changes Affect Gameplay* is switched on. On a server the admin decides about most of them. The text of each setting names its side effects.

| Setting | What you get | Tested |
|---|---|---|
| Roofs Protect Within Seconds | A new roof protects the pieces below it from rain within seconds, and a removed roof stops protecting them just as fast. | not tried yet |
| Slow Motion Instead Of Freezes | For slow PCs that join other players: when the game stays below 20 FPS for a moment, movement and physics on your PC run in slight slow motion until it has recovered. | not tried yet |
| Love Potion Attracts Creatures | While a player's love potion works, the creature it is made for appears more often around him, as the potion's own values say. | not tried yet |
| No Fish Beyond The World Edge | No new fish appear at the very edge of the world, where they would swim out of it. | not tried yet |
| Tamed Animals Forget Their Old Home | An animal you tame forgets the place it guarded in the wild. | not tried yet |
| Harvested Crops Go Into Inventory | Crops you harvest go straight into your inventory. | not tried yet |
| Raids End On Time | A raid ends when its time is over, also when all players ran away. | not tried yet |
| Merge Dropped Items | Equal items that lie within 4 meters of each other become one stack. | not tried yet |
| Fair Blocks And Dodges With Delay | Blocks and dodges are judged for the moment the blow struck, not for the moment its message arrives. | not tried yet |
| Fair Magic Shields | Magic shields, such as that of the Staff of Protection, lose only what would hurt you. | not tried yet |
| Keep High And Deep Ground | Ground can be raised or dug farther than the game's 8 meters, and ground that was changed that far with another mod keeps its shape. | not tried yet |
| Correct Objects Loaded From Too Far Away | Corrects saved objects that load much too early. **Warning:** this changes your saved world and cannot be undone. | not tried yet |
| Less Smoke And Building Dust | Fires in the open make a third of the smoke, and building or breaking pieces makes a third of the dust. | not tried yet |
| Glowing Plants Give No Light | Glowing plants, mushrooms and saplings still glow, but they no longer light up the ground around them. | measured |
| Faster Ships | Sails pull one and a half times as strong. | not tried yet |
| Fewer Bees Around Beehives | Shows only a quarter of the bees around a beehive. | not tried yet |

## For makers of other mods
Use `KyPerformanceAndNetworking.Integrations.PerformanceApi` with a soft dependency. `Version` is 1 and rises with everything new; names and meanings stay the same.

| Member | What it does | When to call it |
|---|---|---|
| `static int Version` | The number of this interface | Any time |
| `void LeaveAlone(string prefabName)` | Leaves every object of this kind to the game: a creature keeps its owner and is never at rest, a piece is not joined with others | Before a world is loaded, for example when you register your prefab |
| `bool IsAreaReady(Vector3 place)` | Tells whether everything that belongs around this place is there, so that a player can stand there | In a world |

```csharp
[BepInDependency("com.kydldev.KyPerformanceAndNetworking", BepInDependency.DependencyFlags.SoftDependency)]

// in a method of its own, called only when Chainloader.PluginInfos has the mod
PerformanceApi.LeaveAlone("MyMod_Golem");
```

When another performance mod changes the same part of the game, this mod works and keeps the other one out of the way there; saving, and everything that could damage a world, is left to the other mod. *Step Aside For Other Mods* turns that around.

## Who needs the mod
| Where it is installed | What you get |
|---|---|
| Only on the server or the hosting PC | Shorter saves, a fair share of the line for everybody, less traffic; players without the mod can join |
| Only on your PC | More FPS, shorter loading screens, bug fixes on your side |
| On both | Everything, also what needs both sides, such as sending only the changed bytes |

Only the last number of the version may differ (1.2.0 plays with 1.2.3). After a bigger update (1.3.0) everybody who has the mod needs the new one.

## Known limits
- **Memory:** a large base took 1 to 2 GB more with the mod in the last measurement, and part of it stays in use after you leave.
- **Castle:** below 120 FPS in a castle of 25,000 pieces, see the table above.
- **First seconds:** after arriving in a base of 100,000 pieces, 9 to 28 % of the frames of the first 40 seconds were longer than 16.7 ms.
- **Not tested yet:** several real players, crossplay, bad connections, PCs with few cores, 8 GB of memory or a small graphics card, large bases in the Ashlands and the Deep North.

## Settings and bug reports
Requires **KydlCore** (installed automatically by the mod manager).

All settings are in the in-game menu and in `BepInEx/config/com.kydldev.KyPerformanceAndNetworking.cfg`; changes in the file are picked up while the game runs. *Enable Mod* switches everything off at once. On a server the admin decides what counts for everybody.

| For reports | What it does | Tested |
|---|---|---|
| Find Out What Makes Slow Frames | The log names what made a frame of 80 milliseconds or longer: a mod, a cleanup of the memory, or saving the world, and every ten minutes the mods that cost the most. | not tried yet |
| Enable | Writes detailed lines about everything the mod does to the BepInEx log. | in daily use |
| Write Repeated Errors Once | A warning or error of the game or of a mod that comes again and again is written in full the first time. | not tried yet |
| Compare Results With The Game | For testing: several parts of the mod calculate a result and let the game calculate it too. | measured |

To report a bug, turn on `[DebugLog] Enable`, reproduce the problem, and attach `BepInEx/LogOutput.log`.

---

![KydlDev](https://raw.githubusercontent.com/kydlDev/.github/main/branding/KydlDev-banner-960x240.png)

## Get help and stay in touch
Questions, bug reports, ideas or mod requests? Come say hi in the **KydlDev Discord**: **https://discord.gg/tX2CcTNC4W**
Everyone is welcome, and it is the quickest way to reach me. Source code and issues: https://github.com/kydlDev
