// DrawingSettings.cs - the player config entries of the category Drawing.

using BepInEx.Configuration;
using KydlCore.Common;

namespace KyPerformanceAndNetworking.Configuration;

/// <summary>
///     The settings of the category Drawing. What does not change the gameplay is on by default (user, 2026-12-25).
/// </summary>
internal static class DrawingSettings
{
    private const int UsualPlantGlow = 10;
    private const int UsualSmoke = 20;
    private const int UsualHouseRain = 20;
    private const int UsualStormHaze = 20;
    private const int UsualFrameRate = 60;
    internal static ConfigEntry<bool> FarBuildingsAsBlocks { get; private set; }

    internal static ConfigEntry<bool> NoSmallFarShadows { get; private set; }

    internal static ConfigEntry<bool> EqualThingsTogether { get; private set; }

    internal static ConfigEntry<bool> SkipTinyThings { get; private set; }

    internal static ConfigEntry<bool> EvenMist { get; private set; }

    internal static ConfigEntry<bool> CalmFarFigures { get; private set; }

    internal static ConfigEntry<bool> NoFarSignText { get; private set; }

    internal static ConfigEntry<bool> FarPlantsGiveNoLight { get; private set; }

    internal static ConfigEntry<int> PlantGlowPercent { get; private set; }

    internal static ConfigEntry<bool> SoftenManyFires { get; private set; }
    internal static ConfigEntry<bool> ShareWaterMaterial { get; private set; }
    internal static ConfigEntry<bool> DrawFullTexturesSolid { get; private set; }
    internal static ConfigEntry<bool> MistHeightsFromMap { get; private set; }
    internal static ConfigEntry<bool> FarPiecesAsMeshes { get; private set; }
    internal static ConfigEntry<bool> DrawEqualPiecesTogether { get; private set; }
    internal static ConfigEntry<bool> SinglePiecesWhileBuilding { get; private set; }
    internal static ConfigEntry<bool> FarFiguresFromPoses { get; private set; }
    internal static ConfigEntry<bool> FewerSmallLampShadows { get; private set; }
    internal static ConfigEntry<bool> FarTreesAndBuildings { get; private set; }
    internal static ConfigEntry<bool> CardChoosesPieces { get; private set; }
    internal static ConfigEntry<bool> DistantPlayersDrawnOnly { get; private set; }
    internal static ConfigEntry<bool> FarChangedGround { get; private set; }
    internal static ConfigEntry<bool> TreesOfUnvisitedLand { get; private set; }
    internal static ConfigEntry<bool> FarFightsFromPoses { get; private set; }
    internal static ConfigEntry<bool> RestGravesAndBodies { get; private set; }
    internal static ConfigEntry<bool> NearestNamesOnly { get; private set; }
    internal static ConfigEntry<bool> SimplerModelsFromAfar { get; private set; }
    internal static ConfigEntry<bool> KeepBlocksOnDisk { get; private set; }

    internal static ConfigEntry<bool> FewerFarParticles { get; private set; }

    internal static ConfigEntry<bool> ShareFarFlames { get; private set; }

    internal static ConfigEntry<bool> SkipHiddenThings { get; private set; }

    internal static ConfigEntry<bool> ThinSmoke { get; private set; }

    internal static ConfigEntry<int> SmokePercent { get; private set; }

    internal static ConfigEntry<bool> NoWeatherUnderRoofs { get; private set; }

    internal static ConfigEntry<bool> LessHazeInHouses { get; private set; }

    internal static ConfigEntry<bool> LessRainInHouses { get; private set; }

    internal static ConfigEntry<int> HouseRainPercent { get; private set; }

    internal static ConfigEntry<bool> ThinStormHaze { get; private set; }

    internal static ConfigEntry<int> StormHazePercent { get; private set; }

    internal static ConfigEntry<bool> ShelterWhenNeeded { get; private set; }

    internal static ConfigEntry<bool> SkipBehindFog { get; private set; }

    internal static ConfigEntry<bool> StartFramesEarly { get; private set; }

    internal static ConfigEntry<bool> KeepsFrameRate { get; private set; }

    internal static ConfigEntry<int> KeepFrameRate { get; private set; }

    /// <summary>Binds every setting of the category. Expected outcome: all entries are there.</summary>
    internal static void Bind(ConfigFile c)
    {
        FarBuildingsAsBlocks = c.Bind("Drawing", "Draw Buildings As Blocks", true, SettingText.Of(
            "Walls, floors, beams and roofs are drawn as blocks of 16 m instead of one by one. Uses up to an eighth " +
            "of the graphics card's memory, 2 GB at the most. Doors, fires, chests, furniture and the pieces around " +
            "one you point at with the hammer are drawn by the game. New: compare how it looks with it on and off.",
            "more FPS in large bases, because the processor has much less to draw."));
        NoSmallFarShadows = c.Bind("Drawing", "No Shadows Of Small Far Things", true, SettingText.Of(
            "Dropped items, crops, berries and other things under two metres cast no shadow from 60 m on. Buildings, " +
            "trees, creatures and players keep theirs. Compare how it looks.",
            "more FPS near fields and camps."));
        EqualThingsTogether = c.Bind("Drawing", "Draw Equal Trees And Rocks Together", true, SettingText.Of(
            "Trees, rocks and bushes of the same kind are drawn in one go instead of one by one, where the game does " +
            "not do that yet. Everything should look the same: compare it with this on and off.",
            "more FPS in woods, because the processor has less to draw."));
        SkipTinyThings = c.Bind("Drawing", "Skip Things Too Small To See", true, SettingText.Of(
            "Far things that would be only a point or two on your screen are not drawn, also each single stone of a " +
            "ruin. Creatures and players are always drawn.",
            "more FPS with a large view distance and where very much lies around, such as the Ashlands and the Deep " +
            "North."));
        EvenMist = c.Bind("Drawing", "Even Mist At Any Frame Rate", true, SettingText.Of(
            "The mist of the Mistlands is made by time. In the game a PC with more FPS makes more of it, so there it " +
            "gets a little thinner with this.",
            "more FPS in the mist on fast PCs, and the mist looks the same for everybody."));
        CalmFarFigures = c.Bind("Drawing", "Animate Far Creatures Less Often", true, SettingText.Of(
            "In a crowd, creatures and players more than 20 meters away are animated 10 to 20 times a second instead " +
            "of in every step. They walk just as fast. The nearest ones, bosses and everyone who fights stay as they " +
            "are.",
            "a little more FPS near large herds of tame animals on weaker PCs. On a powerful PC you will hardly " +
            "notice it. It might also help on servers with 10 or more players in one place."));
        NoFarSignText = c.Bind("Drawing", "No Text On Far Signs", true, SettingText.Of(
            "The text of a sign is not drawn from 55 meters on. On the way to it it fades in, and from 35 meters on " +
            "it is fully there.",
            "more FPS in bases with many signs."));
        BindLights(c);
        BindWeather(c);
        BindFrames(c);
        ModLog.Verbose($"DrawingSettings.Bind: {c.Count} setting(s) bound so far");
    }

    private static void BindLights(ConfigFile c)
    {
        FarPlantsGiveNoLight = c.Bind("Lights And Fires", "Dim Glowing Plants", true, SettingText.Of(
            "Thistles, yellow mushrooms and other glowing plants glow much less, near and far. Their light on the " +
            "ground fades from 6 meters on and is off from 10 meters on.",
            "much more FPS in farms and gardens with hundreds of glowing plants, and no blinding fields."));
        PlantGlowPercent = c.Bind(
            "Lights And Fires", "Glow Of Plants In Percent", UsualPlantGlow, new ConfigDescription(SettingText.Of(
                    "How much of their glow the plants keep with Dim Glowing Plants (0-100). 100 is the glow of the " +
                    "game.",
                    "you choose how your garden looks."),
                new AcceptableValueRange<int>(0, 100)));
        ModLog.Verbose($"DrawingSettings.BindLights: {c.Count} setting(s) bound so far");
        BindBlockTrials(c);
    }

    private static void BindBlockTrials(ConfigFile c)
    {
        KeepBlocksOnDisk = c.Bind("Drawing Experiments", "Keep Building Blocks On The Disk", false, SettingText.Of(
            "The joined blocks of large buildings are kept in a cache folder, at most 1 GB, and read on your next " +
            "visit instead of being joined again. Whether that is faster depends on your disk and your processor: " +
            "the log tells both times when you leave a world. Deleting the folder is always safe. Not proven yet.",
            "large buildings may be drawn as blocks a little sooner after a loading screen."));
        ShareWaterMaterial = c.Bind("Drawing Experiments", "Share The Material Of Equal Water", false, SettingText.Of(
            "Tiles of water that look exactly the same use one material together, so the graphics card is told less " +
            "and the time of the waves is set once instead of once for each tile. The water looks the same. Not " +
            "proven yet.",
            "a little less work for the processor on the open sea and at the coast."));
        DrawFullTexturesSolid = c.Bind("Drawing Experiments", "Draw Textures Without Holes As " +
                                                              "Solid", false, SettingText.Of(
            "Some materials of buildings look for holes in their texture, although it has none. They are drawn as " +
            "solid, so the graphics card skips what stands behind other things. Every texture is checked first, and " +
            "again when another mod changes it. Nothing should look different. Not proven yet.",
            "less work for the graphics card in large wooden bases."));
        MistHeightsFromMap = c.Bind("Drawing Experiments", "Take Mist Heights From The Map", false, SettingText.Of(
            "In the Mistlands the game sends 200 rays a second from the sky to find the lowest ground around you. " +
            "The heights are looked up in the map of the land instead. The mist stays where it is. Not proven yet.",
            "a little less work for the processor in the Mistlands."));
        FarPiecesAsMeshes = c.Bind("Drawing Experiments", "Far Buildings As Meshes Only", false, SettingText.Of(
            "Building pieces further away than 40 m are drawn, but not created as objects. They become real when " +
            "you, a creature or a hit comes near. For guests, and for hosts who play alone. In the only trial with a " +
            "large base the frames did not get faster while standing; it is meant for loading and memory. Not proven " +
            "yet.",
            "large bases may load sooner and need less memory."));
        DrawEqualPiecesTogether = c.Bind("Drawing Experiments", "Draw Heavy Equal Pieces As " +
                                                                "Copies", false, SettingText.Of(
            "Heavy building pieces, such as stones of the Ashlands, lie in the memory of your graphics card once, " +
            "and every block of a building draws copies of them. Without this each stone is joined into the model of " +
            "its block and takes memory again. The look stays the same. Not proven yet.",
            "large stone bases need less memory of the graphics card, so more of them is drawn as blocks."));
        SinglePiecesWhileBuilding = c.Bind("Drawing Experiments", "Show Single Pieces While " +
                                                                  "Building", false, SettingText.Of(
            "While you hold a building tool, everything within 24 m is drawn piece by piece as in the game, and as " +
            "blocks again when you put it away. Without this only the block you point at changes. Costs frames while " +
            "you build. Not proven yet.",
            "smoother aiming and colours while you build in a large base."));
        ModLog.Verbose($"DrawingSettings.BindBlockTrials: {c.Count} setting(s) bound so far");
        BindFarTrials(c);
    }

    private static void BindFarTrials(ConfigFile c)
    {
        FarFiguresFromPoses = c.Bind("Drawing Experiments", "Draw Far Figures From Ready Poses", false, SettingText.Of(
            "Players and creatures further away than about 45 m that stand, walk or run are drawn from ready poses " +
            "that all figures with the same look share. Whoever fights, swims or sits is drawn as in the game. Only " +
            "the picture changes: hits, hunger and breeding stay the same. Not proven yet, and nobody has looked at " +
            "it yet.",
            "more FPS with many players or large herds far away."));
        FewerSmallLampShadows = c.Bind("Drawing Experiments", "Small Shadows Only From Near " +
                                                              "Lamps", false, SettingText.Of(
            "Only the three lamps or fires nearest to you throw shadows of small things. Walls, players and " +
            "creatures throw their shadows from every lamp as before. Not proven yet, and nobody has looked at it yet.",
            "more FPS in houses with many lamps."));
        FarTreesAndBuildings = c.Bind("Drawing Experiments", "Show Far Trees And Buildings", false, SettingText.Of(
            "Trees and buildings are seen up to about 500 m away, drawn as simple copies without shadows. A host " +
            "sees the whole visited world, a guest what he has seen since he joined. Costs frames. Not proven yet, " +
            "and nobody has looked at it yet.",
            "woods and towns no longer appear out of nothing."));
        CardChoosesPieces = c.Bind("Drawing Experiments", "Let The Graphics Card Choose Pieces", false, SettingText.Of(
            "Only together with Draw Heavy Equal Pieces As Copies, with DirectX 11 and from 25,000 objects around " +
            "you on. The places of all equal pieces lie on the graphics card, which finds out by itself which of " +
            "them you see. It uses a shader of this mod, so pieces can look a little different. Not proven yet, and " +
            "nobody has looked at it.",
            "more FPS in very large bases, most of all with a slow processor."));
        DistantPlayersDrawnOnly = c.Bind("Drawing Experiments", "Very Far Players Without An " +
                                                                "Object", false, SettingText.Of(
            "Only together with Draw Far Figures From Ready Poses. Players further away than about 130 m are only " +
            "drawn; the game does not make an object for them. How somebody looks is learned while he is nearer. " +
            "Everything that counts players looks at most 100 m far and stays right. Not proven yet, and nobody has " +
            "looked at it yet.",
            "more FPS in very large groups that are spread over the land."));
        FarChangedGround = c.Bind("Drawing Experiments", "Show Dug And Raised Ground From Afar", false, SettingText.Of(
            "Hills, walls of earth and pits that somebody made are seen in the far land, too, as far as this PC " +
            "knows them: a host knows the whole visited world, a guest what he has seen since he joined. Not proven " +
            "yet, and nobody has looked at it yet.",
            "raised ground no longer appears out of nothing."));
        TreesOfUnvisitedLand = c.Bind("Drawing Experiments", "Show Trees Of Unvisited Land", false, SettingText.Of(
            "Woods that nobody has entered yet are seen from afar as well: the number of the world says where the " +
            "trees will stand. Only for the host and with Show Far Trees And Buildings. A few trees will stand " +
            "elsewhere when you get there. Not proven yet, and nobody has looked at it yet.",
            "a new world looks like a world from the first hill on."));
        FarFightsFromPoses = c.Bind("Drawing Experiments", "Draw Far Fights From Ready Poses", false, SettingText.Of(
            "Players and creatures that fight more than 45 m away are drawn from ready poses too: blows, stumbling " +
            "and falling. Only with the setting for far figures. Hits, damage and loot are as in the game. Not " +
            "proven yet, and nobody has looked at it yet.",
            "more frames when a raid comes from afar."));
        RestGravesAndBodies = c.Bind("Drawing Experiments", "Rest Far Graves And Bodies", false, SettingText.Of(
            "Graves of others have no shadow from 25 m and no sparks from 15 m on, and only the nearest 12 show a " +
            "name. Only the nearest 10 bodies of fallen creatures and players are drawn. Loot and your own grave are " +
            "as in the game. Not proven yet, and nobody has looked at it yet.",
            "more frames after a raid or a large fight."));
        NearestNamesOnly = c.Bind("Drawing Experiments", "Show Only The Nearest Names", false, SettingText.Of(
            "Only the 12 players nearest to you have their name above their head. The map shows everybody as before. " +
            "Not proven yet, and nobody has looked at it yet.",
            "more frames in a crowd of players."));
        SimplerModelsFromAfar = c.Bind("Drawing Experiments", "Simpler Models From Afar", false, SettingText.Of(
            "Rocks, plants and other things of nature that the game always draws in full get two simpler models for " +
            "far away. Not proven yet, and nobody has looked at it yet.",
            "more frames in wild land."));
        ModLog.Verbose($"DrawingSettings.BindFarTrials: {c.Count} setting(s) bound so far");
        BindFires(c);
    }

    private static void BindFires(ConfigFile c)
    {
        SoftenManyFires = c.Bind("Lights And Fires", "Soften Many Fires", false, SettingText.Of(
            "With more than ten fires, torches and lamps around you each of them shines a little weaker, the more " +
            "there are; the nearest ones keep most of their light. From 40 m on their glow fades, and from 150 m on " +
            "only the wood is left. Warmth, fuel and smoke stay the same. New: compare how it looks with it on and " +
            "off.",
            "no white picture in bases with very many fires, and more FPS there."));
        FewerFarParticles = c.Bind("Lights And Fires", "Fewer Particles Far Away", true, SettingText.Of(
            "Embers, smoke, sparks and drifting snow of far objects rest while they are only a small spot on your " +
            "screen. Fires, torches and lamps more than 12 m away keep their main flame and their glow, but not the " +
            "small extras. All of it goes on when you come closer. Weather and everything near you stay the same.",
            "more FPS in bases with many fires and lamps, and with a large view distance in the Ashlands and the " +
            "Deep North."));
        ShareFarFlames = c.Bind("Lights And Fires", "Far Flames Burn Alike", false, SettingText.Of(
            "With more than 24 fires, torches or lamps of the same kind, eight of them burn as in the game, and the " +
            "others more than 12 m away show the same flames at their own places. Light, warmth, smoke and fuel stay " +
            "with every single one. New: compare how it looks with it on and off.",
            "more FPS in bases with very many fires and torches."));
        SkipHiddenThings = c.Bind("Drawing", "Skip Things Behind Walls", true, SettingText.Of(
            "Furniture, lamps and fires that are completely behind walls, floors or roofs are not drawn. Their light " +
            "stays on. Walls and buildings themselves are always drawn. New: when something appears too late around " +
            "a corner, switch it off and tell us.",
            "much more FPS in and around large furnished bases."));
        ThinSmoke = c.Bind("Lights And Fires", "Show Less Smoke", true, SettingText.Of(
            "You see only a part of the smoke. All of it is still there: it gathers under a roof, puts fires out and " +
            "hurts just as in the game, so a chimney matters as before.",
            "a clearer view in bases with many fires, and a little more FPS."));
        SmokePercent = c.Bind("Lights And Fires", "Visible Smoke In " +
                                                  "Percent", UsualSmoke, new ConfigDescription(SettingText.Of(
                "How much of the smoke you see with Show Less Smoke (0-100). 100 is the smoke of the game. New smoke " +
                "follows a change at once.",
                "you choose how smoky your base looks."),
            new AcceptableValueRange<int>(0, 100)));
        ModLog.Verbose($"DrawingSettings.BindFires: {c.Count} setting(s) bound so far");
    }

    private static void BindWeather(ConfigFile c)
    {
        NoWeatherUnderRoofs = c.Bind("Weather", "No Snow Or Rain Under Roofs", true, SettingText.Of(
            "In the game a snowstorm blows through walls and roofs into your rooms. With this on, no snow, rain or " +
            "ash is drawn below a roof or an upper floor. Through doors and windows you still see the weather " +
            "outside. What gets wet or cold stays the same, and mist is never changed.",
            "clear rooms in a storm, and a little more FPS there."));
        LessHazeInHouses = c.Bind("Weather", "Less Haze In Houses", true, SettingText.Of(
            "In the game the white haze of a storm fills your rooms too. With this on, the air clears within two " +
            "seconds when you are in a house, and comes back when you go out. While you are inside, the view through " +
            "doors and windows is clearer as well. Dungeons and the mist of the Mistlands stay as they are.",
            "clear rooms in every storm."));
        LessRainInHouses = c.Bind("Weather", "Less Rain And Snow In Houses", true, SettingText.Of(
            "While you are in a house, only a part of the falling rain and snow is drawn. Outside you see all of it. " +
            "What gets wet stays the same, and mist is never changed.",
            "more FPS at home in bad weather, above all with a weaker graphics card."));
        HouseRainPercent = c.Bind(
            "Weather", "Rain And Snow In Houses In Percent", UsualHouseRain, new ConfigDescription(
                SettingText.Of(
                    "How much of the rain and snow you see from inside a house with Less Rain And Snow In Houses " +
                    "(0-100). 0 shows none, 100 is the weather of the game.",
                    "you choose what you see through doors and windows."),
                new AcceptableValueRange<int>(0, 100)));
        ThinStormHaze = c.Bind("Weather", "Fewer Clouds Of Storm Haze", true, SettingText.Of(
            "The white haze of a storm is made of very large clouds that lie over each other, and each of them is " +
            "drawn over the whole screen. With this on, there are fewer of them, each a little denser. Snowflakes, " +
            "rain, wind, cold and mist stay as they are.",
            "much more FPS outside in a snowstorm, above all with a weaker graphics card or a large screen."));
        StormHazePercent = c.Bind("Weather", "Storm Haze In Percent", UsualStormHaze, new ConfigDescription(
            SettingText.Of(
                "How many of the clouds are drawn with Fewer Clouds Of Storm Haze (10-100). 100 is the storm of the " +
                "game.",
                "you choose between more FPS and the exact look of the game."),
            new AcceptableValueRange<int>(10, 100)));
        ShelterWhenNeeded = c.Bind("Weather", "Renew Rain Shelter When Needed", false, SettingText.Of(
            "To know where rain and snow fall, the game draws everything around you from above once a second. With " +
            "this on it does so when you have walked six metres, when a part of a building came or went, and every " +
            "ten seconds. Not proven yet: look for rain under a new roof.",
            "fewer long frames in large bases while you stand or work in one place."));
        SkipBehindFog = c.Bind("Drawing", "Skip What Fog Hides", true, SettingText.Of(
            "In thick fog and in storms the game draws every wall and tree that is far behind the white. With this " +
            "on, buildings, trees, rocks and things on the ground are only drawn as far as something of them can be " +
            "seen. Ground, water, sky and creatures stay as they are.",
            "more FPS in storms and thick fog, above all near large bases."));
        ModLog.Verbose($"DrawingSettings.BindWeather: {c.Count} setting(s) bound so far");
    }

    private static void BindFrames(ConfigFile c)
    {
        StartFramesEarly = c.Bind("Drawing", "Start The Next Frame Earlier", false, SettingText.Of(
            "The game already works on the next frame while the last picture is still being drawn, instead of " +
            "waiting for it. Every minute both ways are tried for a moment, and the faster one is used. Your mouse " +
            "and keys can show on the screen up to one frame later.",
            "more FPS where the processor is the limit, such as in large bases. With a slow graphics card it " +
            "switches itself off."));
        KeepsFrameRate = c.Bind("Drawing", "Keep A Steady Frame Rate", true, SettingText.Of(
            "While the frame rate stays below the one you want, a little of the far picture is taken away, one step " +
            "at a time: shadows, lights, grass, details. It comes back when there is time again. Nothing near you " +
            "changes, and your graphics settings are not touched.",
            "a steadier frame rate in heavy places without changing your settings each time."));
        KeepFrameRate = c.Bind("Drawing", "Frame Rate To Keep", UsualFrameRate, new ConfigDescription(SettingText.Of(
                "The frames per second that Keep A Steady Frame Rate tries to hold (30-240).",
                "you choose what matters more to you: a higher number for more FPS, a lower one for a fuller far " +
                "picture."),
            new AcceptableValueRange<int>(30, 240)));
        ModLog.Verbose($"DrawingSettings.BindFrames: {c.Count} setting(s) bound so far");
    }
}
