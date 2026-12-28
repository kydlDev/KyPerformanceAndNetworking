# KyPerformanceAndNetworking - test coverage (spec 12)

Every requirement, and where it is tested. **Automated** = covered by an automated test that ran green; **Manual** = needs a person
(`KyPerformanceAndNetworking-Manual` suite or the release checklist); **Gap** = not covered yet. Never mark an untested behaviour as covered.
Update this file with every feature and every new test.

| Feature / requirement | Unit | Integration | TestLab | Manual | Status |
|---|---|---|---|---|---|
| Loads with its exact KydlCore, no errors | - | ManifestTests, ArchitectureRulesTests | startup-clean | - | Automated |
| KY hub page (F6): registered, tabs, opens / closes | - | - | hub-page | hub-look (theme, real keys) | Automated + Manual |
| Feature switches live (Enable Mod / Enable), no stale tabs | KydlCore.Core FeatureRegistry | - | feature-toggle | - | Automated |
| Player config layout (Enable Mod, DebugLog, ranges) | - | SettingsTests | (configOverrides) | - | Automated |
| Harmony patch targets still exist in the game | - | PatchTargetsTests | - | - | Automated |
| Every feature has a checkbox that switches it, alone (D-020) | - | SettingSwitchTests | feature-toggle | - | Lab test not run yet |
| Gameplay changes wait for the checkbox above them (D-020) | ConsentRulesTests | SettingSwitchTests | gameplay-consent | admin on a dedicated server | Lab test not run yet |
| A repeated warning or error is written once and counted (FND-18) | RepeatedLinesTests | PatchTargetsTests | repeated-errors | - | Lab test not run yet |
| Of many equal loops only the 16 nearest play (SIM-20) | HearingRulesTests | - | equal-sounds | listen beside 100 torches | Lab test not run yet |
| Crowded smoke in the open fades from the start, no fire goes out (SIM-28) | SmokeLimitTests | - | smoke-crowd | look at the pictures | Lab test not run yet |
| Shadows of blocks from simple models (REN-02) | ShadowStepRulesTests | - | simple-shadows | look at the pictures | Lab test not run yet |
| Far particles are left out again after the switch (BIO-03) | PictureShareTests, TurnPaceTests | - | far-particles-return | - | Lab test not run yet |
| New parts beside each other; the command line leaves single ones out (FND-19) | PartChoiceTests | - | new-parts-together | - | Lab test not run yet |
| Far blocks only as a mesh, off (REN-36) | RecordRulesTests | - | far-meshes | look at the pictures | Lab test not run yet |
| Every setting names its benefits, every gameplay change its side effects | - | SettingSwitchTests | - | - | Automated |
| Persistence (relog) | | | | | Gap |
| Multiplayer (virtual player `peerJoin`) | | | | real 2-player smoke test | Gap |
| KY-Items contributions | | | | | Gap |
