# Changelog

## 1.0.0
- First version, in development. Not tested in game.
- Networking: every player is sent data at a steady pace, his live position is used, and fast connections with a longer delay are filled better. Total upload has a limit.
- Buildings: pieces on unchanged ground need no new support check, checks are spread evenly over a second, and a look is only set when it changed.
- Figures: equipment, hair and animation work is left out for players, creatures and armor stands that did not change.
- Loading: objects are created by time instead of a fixed number.
- Gameplay changes (off by default): building pieces notice a new or missing roof within seconds.
- Every group has its own switch and can be changed while playing.
