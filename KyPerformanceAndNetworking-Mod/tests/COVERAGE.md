# KyPerformanceAndNetworking - test coverage (spec 12)

Every requirement, and where it is tested. **Automated** = covered by an automated test that ran green; **Manual** = needs a person
(`KyPerformanceAndNetworking-Manual` suite or the release checklist); **Gap** = not covered yet. Never mark an untested behaviour as covered.
Update this file with every feature and every new test.
Checked against all lab results of 24 to 28 December on 2026-12-29. None of these results is from the build of 28 December in the evening (067f544): all
of it runs again before a release.

| Feature / requirement | Unit | Integration | TestLab | Manual | Status |
|---|---|---|---|---|---|
| Loads with its exact KydlCore, no errors | - | ManifestTests, ArchitectureRulesTests | startup-clean (4 green, last 2026-12-27) | - | Automated |
| KY hub page (F6): registered, tabs, opens / closes | - | - | hub-page (4 green, last 2026-12-27) | hub-look (theme, real keys): not done | Automated + Manual |
| Feature switches live (Enable Mod / Enable), no stale tabs | KydlCore.Core FeatureRegistry | - | feature-toggle (5 green, last 2026-12-27) | - | Automated |
| Player config layout (Enable Mod, DebugLog, ranges) | - | SettingsTests | (configOverrides), config-text (4 green) | - | Automated |
| Harmony patch targets still exist in the game | - | PatchTargetsTests | - | - | Automated |
| Every feature has a checkbox that switches it, alone (D-020) | - | SettingSwitchTests | feature-toggle (5 green) | - | Automated |
| Gameplay changes wait for the checkbox above them (D-020) | ConsentRulesTests | SettingSwitchTests | gameplay-consent (4 green, last 2026-12-27) | admin on a dedicated server: not done | Automated + Manual |
| Every setting names its benefits, every gameplay change its side effects | - | SettingSwitchTests | - | - | Automated |
| Results equal those of the game (check mode) | per rule | - | runs with Compare Results With The Game: 13 parts, more than 20 million comparisons; one difference on 2026-12-25 (SIM-06), corrected the same day | - | Automated |
| Persistence (relog) | - | - | scene-save-relog (3 green, last 2026-12-27) | - | Automated |
| World save copies the same bytes (SAV-01) | SaveShareTests | - | testworld-look on a world of 4.2 million objects: 156,546 compared, 0 differ | a save that breaks off: not done | Automated + Manual |
| Base: build, destroy, walk away and back | GroundNumbersTests, StirGridTests | - | scene-base, scene-away-and-back (3 green each), falls (400 pieces) | - | Automated |
| Items: pick up, bag full (OWN-08b) | BelongingsTests | - | scene-pickup (30 green, 2 red before the fix), scene-items (2 green, 1 red before) | - | Automated |
| Mining and mass actions (EXT-01, EXT-02) | MassTurnsTests | - | scene-mine-at-once (2 green) | a mod that breaks whole deposits: not done | Automated + Manual |
| Stations (SIM-17, SIM-18) | StationTests, VisitRulesTests | - | scene-smelters, scene-windmills, scene-mills-and-smelters (1 green each, 2026-12-25) | - | Automated, old: repeat |
| Creatures, herds, far figures | NearestFirstTests, AnimationPaceTests | - | scene-creatures, scene-loxes, scene-far-herd, scene-far-animation (1 green each, 2026-12-25) | - | Automated, old: repeat |
| Fields, signs, mist, plants without light | PlantTimesTests, WaveAndMistTests | - | scene-field (3 green), scene-signs, scene-mist, scene-mushroom-light (1 green each) | ripe at the same time as in the game: not done | Automated, old: repeat |
| Multiplayer (virtual player `peerJoin`) | PostmanTests, HeldEditsTests | - | scene-second-player, scene-second-player-chest (1 green each, 2026-12-25) | real 2-player smoke test: not done | Automated, old: repeat; real players = Gap |
| A repeated warning or error is written once and counted (FND-18) | RepeatedLinesTests | PatchTargetsTests | repeated-errors | - | Lab test not run yet |
| Of many equal loops only the 16 nearest play (SIM-20) | HearingRulesTests | - | equal-sounds | listen beside 100 torches | Lab test not run yet |
| Crowded smoke in the open fades from the start, no fire goes out (SIM-28) | SmokeLimitTests | - | smoke-crowd | look at the pictures | Lab test not run yet |
| Shadows of blocks from simple models (REN-02) | ShadowStepRulesTests | - | simple-shadows | look at the pictures | Lab test not run yet |
| Far particles are left out again after the switch (BIO-03) | PictureShareTests, TurnPaceTests | - | far-particles-return | - | Lab test not run yet |
| New parts beside each other; the command line leaves single ones out (FND-19) | PartChoiceTests | - | new-parts-together | - | Lab test not run yet |
| Far blocks only as a mesh, off (REN-36) | RecordRulesTests | - | far-meshes | look at the pictures | Lab test not run yet |
| F6 menu on every page, pictures | - | UiTextRulesTests | f6-shots | look at the pictures | Lab test not run yet |
| No snow or rain under roofs, haze and rain in houses (REN-27 to REN-29) | RoofGridTests, RainShareTests, RoomHazeTests | - | house-storm passed 2026-12-26, its pictures were not judged | look at the pictures | Gap |
| Joining, leaving and playing with several players (NET, OWN, MOT) | AgreementTests, CreatureOwnerTests, MotionTests | - | to be written, with pretend players | - | Gap |
| Hosting from inside the game with a (pretend) guest: animals, areas, save during a fight, slow upload | - | - | only without a guest | not done | Gap |
| Chests: no item lost or doubled when two players use one right after the other (FIX-33), sorting into many chests, gravestones | - | - | - | not done | Gap |
| Sleeping, map table, ballistas in a raid, hundreds of dropped items with several players | - | - | - | not done | Gap |
| Crossplay (NET-15), cloud saves (SAV-15) | SaveFormatTests | - | - | not done | Gap |
| Two different versions of the mod together (D-031) | AgreementTests | - | - | not done | Gap |
| Each gameplay change does what its text says | GameplayRulesTests, ShieldRulesTests, FarMarkRulesTests | SettingSwitchTests | only Glowing Plants Give No Light | not done | Gap |
| Ashlands and Deep North (BIO-01, SIM-37) | SnowNotesTests | - | - | not done | Gap |
| Weak PCs | - | - | - | not done | Gap |
| KY-Items contributions | - | - | - | - | Not needed: the mod adds no pieces |
| Trees of unvisited land (REN-18b): our replay and the game's own plant loop, both counted | - | - | trees-guessed | not done | Lab test not run yet; replay failed before (63 of 265) |
| Sinking rock writes no error (FIX-36); sign text fades in (REN-14) | - | SettingSwitchTests | faults-and-fixes, scene-signs | sign fade: pictures not judged | Lab test not run yet |
| Chests show all that is saved in them (KyModBenchmark storage check) | - | - | closed-chest-both-ways, scene-second-player-chest, save-ahead, scene-save-relog | not done | Lab test not run yet |
| Same camera view in 27 picture tests (blocks viewSame, viewFree) | - | - | 27 tests | view not seen in game | Lab test not run yet |
| Parts and settings with no lab test of their own: 209 of 239 parts, 75 of 115 settings | - | - | - | list in _agent\TEST-GAPS.md | Gap |
