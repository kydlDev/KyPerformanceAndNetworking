# Changelog

## 1.0.0

First version, in development, not released. What was measured and what still waits for its test stands in the readme.

### Gameplay changes
All of them are off by default, and nothing in this category works before "I Understand That These Changes Affect Gameplay" is switched on.

- "Fair Blocks And Dodges With Delay". Blows of creatures are judged for the moment they struck, not for the moment their message arrives.
- "Faster Ships".
- Optional: corrects saved objects that are wrongly marked as visible from afar and load much too early (off, the server decides, "Correct Objects Loaded From Too Far Away"). **Warning:** it changes the saved world and cannot be undone by switching it off; such objects then appear only when you come closer.
- Optional: magic shields lose only what would hurt you, and the caster gets the skill when a shield on a friend breaks (off, the server decides, "Fair Magic Shields").
- Equal items that lie together become one stack.
- Slight slow motion instead of ever slower frames for clients on slow PCs.
- Building pieces notice a new or missing roof within seconds.
- Love potions attract their creature, no fish beyond the world edge, tamed animals forget their old home, harvested crops go into the inventory, and ground that was raised or dug farther than 8 meters keeps its shape. (The server decides.)
- Raids end on time and stay in their area. (The server decides.)
- Less smoke and building dust, glowing plants without light, and fewer bees around beehives. (Every player decides.)
- "Roofs Protect Within Seconds" is decided by the server.
- Nothing in this category works before "I Understand That These Changes Affect Gameplay" at its top is switched on. On a server the admin decides that for what the server decides, every player for his own PC.

### Networking
- That something is gone is only told to players who had it.
- How an animal leans on uneven ground is only sent when somebody could see the difference; a herd sent it hundreds of times a second.
- Birds and fish that are far from every other player are sent a few times a second.
- Best Player Runs Each Creature: a server also knows whom a creature hunts when its owner does not have the mod.
- An animal or enemy no other player can see is sent four times a second instead of twenty; your upload shrinks most when you are alone with a herd.
- The idle sounds of animals stay on your PC. In the game every player near an animal makes them and sends them to all others, so they were heard several times.
- Every player is sent data at a steady pace, his live position is used, and fast connections with a longer delay are filled better. Total upload has a limit.
- A player who is still loading is not thrown out for being silent, and passengers on a ship move evenly for others.
- The server passes a message about one object (an animation, a hit) only on to players near enough to have it, 512 m at most.
- The server looks who takes care of what one player after the other instead of all in one frame.
- A server sends a very large base faster: first its ground, then the nearest things.
- Joining a server you were on before no longer waits for the question whether it is a crossplay server.
- What is inside a dungeon is only sent when somebody comes near its entrance. Works for players without the mod too, when the server has it.
- Leaving a big base no longer sends and saves the support of every single piece twice.
- A server or host no longer looks at every object of a city for each packet while a player is still receiving it.
- In a city, the server looks who takes care of what zone by zone instead of in one long frame.
- Server: a player who leaves no longer stops the server for a tenth of a second.
- With the mod on the server and on your PC, your PC now knows of the server's mod too; before, the parts that need both sides worked in one direction only.
- Up to 2 MB can be on their way to one player (the game: 10 KB), and a server uploads up to 4096 KB per second instead of 1024 unless you set it lower.
- Crossplay: messages are packed beside the game; the game waited for that whenever it sent something.
- Between two sides with the mod only the changed bytes of an object go over the line, not the whole object. The other side puts the message together again byte for byte and checks it.
- What changed long ago and still waits goes to the front, whatever it is. Records go packed between two sides that both have the mod.
- The markers of other players on the map move evenly and never slide across the map when somebody leaves.
- No freeze on the server when a player leaves.
- What the server changes on an object that a player takes care of is not overwritten by the player's next message, and a late message does not give an object back to its former owner.
- The world's time no longer falls behind on a slow server, and small corrections no longer make waves and ships jump.
- A second join message on the same connection is ignored.
- Who leaves a server sends his last data first and waits until it has arrived, 5 seconds at most.
- A ship runs on the PC of its helmsman, a following tame on that of its leader, and a bush on that of the player in front of it. Items that do not fit into the bag are not asked for.
- What a player who left took care of, and what lies in a new zone, finds an owner at once.
- Two sides that both have the mod tell each other what they can do. Players and servers without the mod notice nothing.
- Fights, players and creatures come first in every packet, and buildings and scenery always get a share of it, also in a busy place.
- A busy connection is no longer ended while data still arrives.
- A player with a fast line gets several packets in one turn, a player with nothing new is asked less often, and a new owner or an opened chest is told at once.
- The window of a line grows while it is the limit and shrinks when data waits, the delay rises or data is lost.
- The upload is shared by need, and the total goes down by itself when the server's own line is full.
- The server no longer goes through every object around every player for each packet, only through what changed. A slow check in the background proves that nothing is missed.
- The server turns an object into bytes once and sends them to every player who needs it.
- Less is sent at all: floating items five times a second, a creature that only trembles on the spot not at all, a burning fire every half minute, and ground that is changed several times in one frame once.
- Hits, picked plants, and ore, fuel or food put into a station reach the PC that takes care of the object, also while that changes. In the game they can get lost.
- What a full fermenter, cooking station or fire cannot take falls to the ground instead of being lost.
- A hit counts also when the attacker is too far away to be seen by the PC of the creature.
- A player with a good connection can get more than the 150 KB per second the game allows, up to the upload limit in the settings.
- For somebody who sails or rides fast, the land ahead of him is sent first.
- A dedicated server no longer counts as "loading", so its frames stay short.
- After a portal the server hears at once where you are, so the new place arrives up to two seconds earlier.
- Ground and content that did not change is not sent and saved again.
- Servers: hundreds of open portals cost almost nothing while they wait for a partner.

### Networking, off until proven
- New and off by default until it is proven: "Fresh Chests For Other Mods". Mods that take items from closed chests or stock items into them see what is in a chest now, so what another player just did in it is not undone. The log names a mod that stores old content all the same.
Every one has a switch of its own.

- "Server Runs Calm Creatures" for dedicated servers, with "Try Extra Areas On The Server" to see what a server can carry.
- "Packets Without Extra Copies", "Small Messages First" and "Cheaper Receiving" for Steam connections.
- "Ground From The Server".
- "Show Only The Nearest Names". In a crowd only the nearest players show their name.
- "Follow The Ground Between Messages". Figures of others follow the ground.
- "Skip Places That Are Easy To Guess". Less traffic for players who run straight on.
- "Group Changes Of Far Buildings".
- Creature owners (off by default): the player a creature hunts runs it when his PC and line are good enough, so his blocks and dodges count without delay.
- Optional: where players and creatures are is also sent on a fast lane that never waits for lost data (off, "Fast Lane For Movement"); made for bad connections.
- Optional: other players and the creatures they run move evenly in every frame (off, "Even Movement Of Other Players").
- The other side of a portal is prepared while you stand in front of it.
- Each creature runs on the PC of the player with whom all others near it see it best. It changes hands rarely, never in the middle of a blow, and keeps its target.

### Large bases and drawing
- Buildings: pieces on unchanged ground need no new support check, checks are spread evenly over a second, and a look is only set when it changed.
- Large bases: what you look at and where you run to is created first, the rest beside the game.
- Equal trees, rocks and bushes are drawn in one go ("Draw Equal Trees And Rocks Together").
- Deep North: snow that settles on buildings is stored and sent in steps of 2 % instead of every second for every piece.
- Far things of a point or two on the screen are not drawn, and particles that are only a small spot far away rest (both "Skip Things Too Small To See" and "Fewer Particles Far Away"); made for large view distances, the Ashlands and the Deep North.
- Drawing: blocks of buildings from 80 m on are made of the simpler models the game shows from there and need half the memory; that helps graphics cards with 8 GB or less.
- Buildings: when the stability of a piece changes, only the pieces that can touch it are checked again.
- Buildings: bases of more than 100,000 pieces no longer check their finished pieces again and again.
- Drawing: blocks of buildings take half the memory of the graphics card and are joined by another core, so very large bases fit into them; stone of the Ashlands is joined too.
- Fires: the smoke of very many fires no longer freezes the game. At most 200 puffs are there at a time, and with much smoke the fading ones no longer push the others; no fire goes out because of it.
- Drawing: snowstorms no longer blow through walls and roofs. No snow, rain or ash is drawn below a roof or an upper floor ("No Snow Or Rain Under Roofs").
- Water below the ground is not drawn, and lamps high above water no longer light it.
- Drawing: furniture, lamps and fires behind walls are not drawn ("Skip Things Behind Walls").
- Drawing: the white haze of a storm no longer fills your rooms ("Less Haze In Houses").
- Drawing: a storm draws fewer clouds of white haze, each a little denser ("Fewer Clouds Of Storm Haze", 30 %; set it up to 100 % for the storm of the game).
- Drawing: in thick fog and storms, buildings, trees and things on the ground are only drawn as far as something of them can be seen ("Skip What Fog Hides").
- Drawing: in a house only 20 % of the falling rain and snow is drawn ("Less Rain And Snow In Houses"; 0 to 100 % as you like).
- Finished buildings are checked far less often: a piece sleeps until something near it is built, falls or changes, and for five seconds at the most.
- Fires and lamps more than 12 meters away keep their main flame and glow but no sparks and small puffs, and spots of glow cost no work any more ("Fewer Particles Far Away").
- Fires: with more smoke than there is room for, new puffs in the open fade from the start, so the smoke of hundreds of fires stays low as in the game. Smoke under a roof or between walls stays as it was.
- Of many equal sounds that go on and on, such as those of torches and fires, only the 16 nearest play, and what the game has turned down to nothing rests.
- Lamps more than 15 meters away flicker 8 to 15 times a second instead of in every picture.
- You see less smoke, but all of it is still there and does the same as before ("Show Less Smoke", "Visible Smoke In Percent").
- The next frame starts while the last picture is still being drawn, where that is faster ("Start The Next Frame Earlier").
- Shadows of buildings are made of the simple models the game has for far away: the same shadow with a small part of the triangles.
- A block of buildings throws one shadow instead of one for each material, and in very large bases the blocks around you come first when the memory for them is full.
- The looks at far things and at blocks of buildings go by time and no longer by frame, so they cost less where the game runs fast.
- Mist is made by time, so it looks the same at every frame rate ("Even Mist At Any Frame Rate").
- Mistlands: making mist asks for the places of all mist sources and wisp lights once and not for every single cloud.
- Reflections in water and metal are drawn again only when you moved, the weather changed or nine seconds passed, and spread over several frames.
- The text of signs fades in from 55 meters on and is fully there from 35 meters on ("No Text On Far Signs").
- Glowing plants glow much less and light up only what is near them and you ("Dim Glowing Plants", "Glow Of Plants In Percent").
- Buildings: digging in one place no longer makes every building in sight check its support again.
- Buildings: in a huge base the checks of all pieces are spread over up to five seconds instead of one (the game needs longer), which saves time in every frame.
- Small things far away cast no shadow, and a frame rate of your choice is kept by taking a little of the far picture away step by step (both in the category Drawing).
- Buildings are drawn as blocks instead of single pieces ("Draw Buildings As Blocks").
- Menus and build mode: windows are filled again when something in them changes, and ten times a second, instead of in every frame. Snapping looks at every near piece once.
- Buildings: loading and leaving a town makes far less garbage, because the ground keeps its pieces as one group.
- Buildings: a piece that is held from above or from the side is only checked again when something near it changed, and a piece in the open looks for a roof only when something was built.
- Buildings: pieces no longer break because the part of the house that carries them is still loading.
- Lights: a torch whose light cannot reach the picture does not flicker.
- Sounds: fires, torches and other sounds that go on and on pause while nobody can hear them.
- Lights: places with thousands of lamps make far less garbage when they load or are left.

### Loading and travelling
- Portals whose color is settled cost less in every frame.
- Loading: the nearest land is made first, objects are created by time instead of a fixed number, and removed over several frames.
- Loading: one look at the scene tells for all zones that were left whether they are still in use.
- Loading: behind a loading screen the walls, roofs and houses you will see are made before what is hidden inside of them.
- Loading: ground the game waits for is built at once, and finished ground is no longer thrown away and built again.
- Portals and login: the loading screen ends when everything near you is there; far buildings of a very large base follow while you can already walk.
- Arriving at a very large base: the nearest 20,000 objects come first and fast, the rest beside the game, and its blocks are joined as soon as they are complete.
- Loading: the loading screen of a portal or a login ends when the place is ready, not after a fixed eight seconds. It gives up on an object that cannot be created, and it does not forget your bed when it appears a moment late.
- Loading: undamaged ore deposits of the same kind share one shape instead of building the same one again each time.
- Loading: on PCs with more than four cores, up to three more of them help to build the ground while you travel.
- Loading: the look of each stone of the Ashlands is set once instead of five times.
- Loading: leaving a very large base no longer takes most of the FPS until all of it is gone.
- Loading: travelling fast no longer keeps old land behind you for twelve seconds, which cost FPS.
- Loading: a very large base no longer appears in portions of a hundredth in one frame but by time, and only the nearest objects are sorted.
- Arriving at a big base: animals, chests and stations near you appear right after the floors around you, not after the last wall of the base.
- An object that vanished without a word no longer keeps a loading screen up.
- Loading screens: pictures and models go to the graphics card at full speed while the screen is black.
- Loading: what is missing right around you comes in small parts in every frame, so the first seconds after a loading screen stay smooth.
- Loading screens: animals near you wait only for the floors under them, not for all walls around them.
- Loading screens: in a very large base the screen waits for the nearest 20,000 objects at most; the rest appears afterwards, nearest first.
- Loading screens: a server with the mod sends to a player behind a loading screen with 100 KB at once from the first moment, ten times as much as the game.
- Loading screens: the way through a portal begins as soon as the picture is black, and the world is hardly drawn behind it, so its time goes into loading.
- Ground: built again only when its heights changed, far changes are drawn over several frames, and the far land is prepared piece by piece instead of all in one frame every 256 m. A server without a screen draws no ground.
- Ground changes: when an area has two records with changes, both are joined. The game could delete changes, also those of another area.
- Grass: when ground changes, new grass is made over several frames, the nearest first, and the old stays until then.
- Loading: the picture of the world map is calculated on several cores.
- Login and hosting: the lakes, rivers and streams of a world are looked for on several cores, so the game no longer stands still for several seconds. They are the same as before.
- Loading: a dungeon you come back to is put together over several frames instead of one.
- Loading: the game no longer looks at every object around you thirty times a second while nothing changed.
- Loading: buildings, trees and rocks stay for 12 seconds after you walked away from them, so walking along a border does not load them again and again.
- Loading: a ripe field grows up over many frames instead of a few.
- Loading: walking over the border of a zone in a very large base no longer freezes the game several times in a row.
- Map: uncovering new land sends only the changed part of the map to the graphics card.

### Creatures, farms and stations
- Figures: equipment, hair and animation work is left out for players, creatures and armor stands that did not change.
- Creatures: the nearest enemy is tested first; the choice is the same as in the game.
- Stations: smelters make up for the time nobody was near in one go; chests, ships and carts are read again only when their content changed.
- Doors that stand still are no longer animated in every frame.
- Farms: every plant is checked every ten seconds, as the game means to do, and not in every round.
- Creatures: tight herds make far less garbage, because touching bodies no longer need a new list in every physics step.
- Far creatures and players of a crowd are animated less often ("Animate Far Creatures Less Often"). Made for weaker PCs: on a powerful one it is hardly noticeable.
- Mass actions: when a mod or a player hits, harvests, removes or repairs very much in the same moment (a whole deposit, field, wood or building), only the first of it happens in that frame and the rest over the next ones, with the same result and drops. Works with every mod; fights are never delayed.
- Creatures: when a herd changes its goal, at most four of them look for a new way in one frame; the others follow their old way for a moment. Bosses never wait.
- Ships: the cloth of a sail is set up again when the sail moves, not 50 times a second for every ship in the harbour.
- Creatures: path maps are built again only where something changed, and once a minute, instead of every five seconds.
- Creatures: a group that appears together, as in a raid, is made one after the other instead of in one frame.
- Effects: damage numbers that have faded are removed at once, and only players near enough are sent them.
- Mining: a large deposit that falls apart does so over several frames, and its shape is built once instead of once per part. The same parts break and give the same ore.
- Movement: things of other players that stand still, trees and rocks on unchanged ground, the ground below creatures and the waves between two physics steps are no longer calculated again and again.
- Stations: empty smelters, ovens, beehives and sap collectors no longer write their record all the time, so they are not sent to every player each second.
- Creatures: all kinds are counted in one go when new ones may appear, and the places of the players are read once per step.
- Movement: creatures and items that other players take care of are reported to the physics engine once per step, not one by one. This helps where another player runs a large herd.

### Saving, memory and game start
- Memory: the cleanup of a loading screen is done while the game waits in the dark, so the screen goes away up to half a second earlier.
- Game start: while the mods start, the game no longer stops again and again to clean up memory; that waits for the main menu. The settings file of every mod is written once instead of once per setting ("Write Settings Files Once", on).
- Saving: what other players changed is always part of the next world save.
- Memory: nothing is kept any more of buildings you have left; before, every walk away from a large base and back made the cleanups longer.
- Saving: a world save copies only what it writes, so everybody on a server waits much shorter, and its copy can no longer change while it is written. The first save is made by the game alone and compared with ours; that is remembered until the game, this mod or your list of mods changes.
- Memory: on PCs with enough free memory the program cleans up rarely and in small parts, also in normal play.
- Saving: a world or character in the cloud no longer takes a block of 100 MB for every file it writes.
- Saving: when a new version of the game writes its saves in another way, everything of this mod that touches saves stays off by itself and says so.
- Saving: the automatic save of a host waits for a calm moment, three minutes at most, and the map in the character file is packed quicker, only when it changed.
- Memory: shapes and materials that were made for one object go away together with it.
- Memory: the hourly cleanup waits for a loading screen, the menu or an empty server, memory is tidied up behind the loading screen, and a world that was left gives its memory back. Off by default: a reserve that makes cleanups rarer.
- Saving: objects of a mod that is missing are kept instead of deleted, until the mod is back.

### Performance, off until proven
Every one has a switch of its own.

- "Soften Many Fires". With more than ten fires around you each shines a little weaker, and far ones fade away; only the wood is left from 150 m on.
- "Let Still Animals Rest", for large herds.
- "Prepare The World Save Ahead". The copy for the automatic save is made a little at a time in the 20 seconds before it.
- "Renew Rain Shelter When Needed". The game draws everything around you from above once a second, also when nothing changed.
- "Lighter Villages And Dungeons". Copies of places leave out the hidden chests, doors and creatures the game never uses, and their files are read a minute ahead.
- "Faster First Visit Of A New World". The spots of villages, ruins and caves are found with less work, at exactly the same places.
- "Keep Building Blocks On The Disk". Joined blocks of buildings are read on the next visit instead of being joined again; the log tells what each way takes on your PC.
- "Share The Material Of Equal Water". Tiles of the sea that look the same share one material.
- "Draw Textures Without Holes As Solid". Materials that look for holes in textures without any are drawn as solid.
- "Take Mist Heights From The Map". The mist looks up the ground in the map of the land instead of sending rays.
- "Far Buildings As Meshes Only". Pieces of far buildings are drawn, but only created when somebody comes near.
- "Draw Heavy Equal Pieces As Copies". Heavy building pieces are drawn as copies of one model.
- "Show Single Pieces While Building". With a building tool in hand everything near you is drawn piece by piece.
- "Write The Log On Another Core".
- "Draw Far Figures From Ready Poses". Far players and creatures are drawn from poses that they share.
- "Small Shadows Only From Near Lamps". Lamps further away throw no shadows of small things.
- "Show Far Trees And Buildings". Trees and buildings are seen from much further away.
- "Keep World Map Pictures". The map of a known world is read from the disk.
- "Read Changed Objects Faster". Pieces with values of their own are read faster.
- "Check Lamps Only When You Move". Lamps ask how far away you are only when you move.
- "Let The Graphics Card Choose Pieces". The graphics card finds out by itself which building pieces are in view.
- "Very Far Players Without An Object". Very far players are only drawn.
- "Show Dug And Raised Ground From Afar". Raised and dug ground is seen in the far land.
- "Check Settings Files Less Often". Settings files of mods are looked at every five seconds.
- "Smaller Lists Of Grass". Lists of grass take less memory.
- "Show Trees Of Unvisited Land". Woods of land that nobody has visited are seen from afar.
- "Draw Far Fights From Ready Poses". Far fights are drawn from ready poses.
- "Even Ground At Tile Borders". No ridge at the border of two pieces of land.
- "Rest Far Graves And Bodies". Far graves and bodies cost less.
- "Simpler Models From Afar". Things of nature are simpler from afar.
- "Make New Land Step By Step". Trees, bushes and stones of land nobody has been to come over several frames instead of one.
- Optional: with very many fires, far flames of the same kind share the picture of eight running ones ("Far Flames Burn Alike", off).

### Bugs of the game
- A sinking rock (leviathan) writes no error while your character is dead, coming back or not there.
- A saved world that holds an object twice opens again; the later one is kept and the log says how many there were.
- Fix, not tried in the game yet: berries near the middle of the world can be picked on a dedicated server.
- Fix, not tried in the game yet: letters that a font does not have come from another font of the game instead of being shown as boxes.
- Game bug: where very many creatures of different kinds are, the engine can run out of links between pieces of the path map, and creatures stop at invisible borders. Unused pieces go sooner then.
- Game bug: empty entries that a broken mod left in the lists of recipes, build pieces, creatures or raids no longer stop the whole list. The log names them.
- Game bug: a chest reads its content in the moment you open it, take everything or stack into it, so what another player did just before is not overwritten.
- Fix: boats no longer take damage on calm water when the frame rate is low or the server corrects the clock.
- Fixed: looking at a workbench extension restarted a timer in every frame.
- Fixes: items, carts and tombstones on floors below the ground are no longer lifted through the floor, nobody stays wet from water that is gone, fires forget creatures that died beside them, and serpents move the same at any frame rate.
- Fixes: one broken plant no longer stops all others from growing, a missing effect of a mod no longer stops the action, a new area that fails is not filled twice, fires that are lit again keep their sound, standing on ice no longer fills the log, and every chest opens at its first row.
- Fixes: creatures with a broken health value can die again, modded creatures that breed but cannot be tamed write no errors, sleeping takes as long on a slow server as on a fast one, and feasts show what is left after somebody else ate.

### Settings, reports and other mods
- Drawing: when the graphics driver failed in the last session, one session goes without the drawing of this mod, and the log says so.
- For makers of other mods: `PerformanceApi` with `LeaveAlone(prefabName)` and `IsAreaReady(place)`.
- Servers with mods that search the world for one kind of object again and again: the answer comes from a list, with the same objects in the same order.
- A warning or error of the game or of any mod that comes again and again is written in full once and then counted; once a minute the log says how often it came ("Write Repeated Errors Once").
- Optional: the log names the mod that makes a slow frame, and every ten minutes the mods that cost the most ("Find Out What Makes Slow Frames", off).
- When another performance mod changes the same part of the game, its part is out of the way while this mod works; saving and everything that could damage a world is left to the other mod. Optional: "Step Aside For Other Mods" leaves all such parts to it.
- Optional: when another mod has an error while the world starts, only its broken step is left out instead of everything after it, and the log names the mod (off, "Keep Loading When A Mod Fails").
- Status and log: once a minute the log also says which part of the PC sets the frame rate and how much memory is used.
- Report: the log line of each minute tells the usual and the worst frames, and the console command kyperf report writes the last half hour into a file, with numbers only.
- For testing: "Compare Results With The Game" lets the game calculate too and switches off every part with another result.
- All work that can wait shares one time limit per frame.
- Every setting tells its benefits, and every gameplay change also its side effects.
- Every part has its own switch and can be changed while playing.
