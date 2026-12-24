# Changelog

## 1.0.0
- First version, in development. Not tested in game.
- Networking: every player is sent data at a steady pace, his live position is used, and fast connections with a longer delay are filled better. Total upload has a limit.
- Buildings: pieces on unchanged ground need no new support check, checks are spread evenly over a second, and a look is only set when it changed.
- Figures: equipment, hair and animation work is left out for players, creatures and armor stands that did not change.
- Networking: a player who is still loading is not thrown out for being silent, and passengers on a ship move evenly for others.
- Creatures: the nearest enemy is tested first; the choice is the same as in the game.
- Loading: the nearest land is made first, objects are created by time instead of a fixed number, and removed over several frames.
- Networking: the server passes a message about one object only on to players near enough to have it.
- Loading: one look at the scene tells for all zones that were left whether they are still in use.
- Loading: ground the game waits for is built at once, and finished ground is no longer thrown away and built again.
- Networking: the server looks who takes care of what one player after the other instead of all in one frame.
- Saving: what other players changed is always part of the next world save.
- Stations: smelters make up for the time nobody was near in one go; chests, ships and carts are read again only when their content changed.
- Saving (off by default): a world save copies only what it writes, and its copy can no longer change while it is written.
- Fixes: creatures with a broken health value can die again, modded creatures that breed but cannot be tamed write no errors, sleeping takes as long on a slow server as on a fast one, and feasts show what is left after somebody else ate.
- For testing: "Compare Results With The Game" lets the game calculate too and switches off every part with another result.
- Networking: fights, players and creatures come first in every packet, and buildings and scenery always get a share of it, also in a busy place.
- Networking: a busy connection is no longer ended while data still arrives.
- Gameplay changes (off by default): slight slow motion instead of ever slower frames for clients on slow PCs.
- All work that can wait shares one time limit per frame.
- Gameplay changes (off by default): building pieces notice a new or missing roof within seconds.
- Gameplay changes (off by default, the server decides): love potions attract their creature, no fish beyond the world edge, tamed animals forget their old home, and harvested crops go into the inventory.
- Gameplay changes (off by default, every player decides): less smoke and building dust, glowing plants without light, and fewer bees around beehives.
- "Roofs Protect Within Seconds" is decided by the server.
- Every part has its own switch and can be changed while playing.
