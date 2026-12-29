// NetworkLayersTests.cs - the networking has five layers, and each one uses only itself and the ones below (#711).

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using KyPerformanceAndNetworking.Tests.Common;

namespace KyPerformanceAndNetworking.Tests.Integration;

/// <summary>
///     The networking has five layers, and each one uses only itself and the ones below (#711). A lower layer that has
///     to ask an upper one gets a function from it, like PeerRecords.KeepsBack. A new file is put into a layer here.
/// </summary>
[TestFixture]
public class NetworkLayersTests
{
    // from below
    private static readonly (string Name, string Files)[] Layers =
    {
        // how much the line to a player carries, and our own messages on it
        ("Line",
            "SteamCalls SteamLine SteamServers KnownServers LineEstimate SendWindow UploadRates UploadShare " +
            "LineReport LastData LeaveWait SendRules Agreement MessageGuard Talk WorldClock ClockEase LostTime " +
            "SignsOfLife JoinGrace LineModel SteamPost LaneRules ReceiveShare DirectCalls"),
        // how records and places become bytes
        ("Form",
            "Packing PackingPays PackedRecords CrossplayPacking RecordLine RecordMemory ChangedRecords ChangedBytes " +
            "EncodeOnce EncodedRecords SmallNumbers FastStates FastPlace FastPlaces FastLane NewPlaces SameBytes " +
            "RecordFields"),
        // which records a player needs, and which of them first
        ("Choice",
            "SendClass SendKinds SendLimits SendShares SendOrder NearestFew NearCells ShortList OwedRecords " +
            "IRecordView PeerRecords RecordOrder SendList ClientList ZonesAroundPlayer FarChanges FarPause"),
        // when each player gets his packets
        ("Turns",
            "SendSchedule SendTurns SendTally PathAhead"),
        // what a change or a message is about
        ("Meaning",
            "AwakeInsides QuietInsides QuietMovers QuietRules SlowFires SlowBurn SlowBurnStep GroundSaves KindZones " +
            "KindSearch Echoes HeldEdits ServerEdits Broadcasts BroadcastReach LastPlaces DestroyedNews WhoKnows " +
            "MapMarkers MarkerSlide PlaceNews PlaceReport OpenPortals BagRoom PickRules PickOwners OwnerMessages " +
            "Letter IPost OnlyOnce Postman GamePost Delivery LostItems HitRules LeavingPlayers LeftBehind OneByOne " +
            "OwnershipPass OwnershipZones ZoneShare ZoneSteps RecordMeeting RevisionRules")
    };

    // they only connect the parts with the settings and know all of them
    private static readonly string[] Switches =
    {
        "NetworkingFeature", "LeanPacketsFeature", "SmallLaneFeature", "CheapReceiveFeature", "FastLaneFeature", "Far" +
        "ChangesFeature",
        "SendingUnits",
        "RecordUnits", "EditUnits", "OwnerUnits", "ConnectionUnits", "PlaceUnits"
    };

    private static readonly Regex Comment = new("//.*$", RegexOptions.Multiline);
    private static readonly Regex Text = new(@"""([^""\\]|\\.)*""");

    // only a type that other files can name
    private static readonly Regex Type =
        new(@"^\s*(?:internal|public)\s+(?:(?:static|sealed|abstract|readonly|partial)\s+)*" +
            @"(?:class|struct|interface|enum)\s+([A-Z]\w+)", RegexOptions.Multiline);

    private static readonly Regex Word = new(@"\b[A-Z]\w+\b");

    private static Dictionary<string, int> Levels()
    {
        return Layers.SelectMany((layer, level) => layer.Files.Split(' ').Select(file => (file, level)))
            .ToDictionary(one => one.file, one => one.level);
    }

    private static Dictionary<string, string> Sources()
    {
        string folder = Path.Combine(TestPaths.Src, "Features", "Networking");
        return Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories)
            .ToDictionary(Path.GetFileNameWithoutExtension,
                file => Text.Replace(Comment.Replace(File.ReadAllText(file), ""), "\"\""));
    }

    [Test]
    public void EveryFile_IsInOneLayer()
    {
        Assert.That(Levels().Keys.Concat(Switches), Is.EquivalentTo(Sources().Keys));
    }

    [Test]
    public void NoLayer_UsesOneAbove()
    {
        Dictionary<string, int> levels = Levels();
        Dictionary<string, string> sources = Sources();
        var homes = new Dictionary<string, string>();
        foreach (KeyValuePair<string, string> one in sources)
        {
            foreach (Match type in Type.Matches(one.Value))
            {
                homes[type.Groups[1].Value] = one.Key;
            }
        }

        var upwards = new List<string>();
        foreach (string file in sources.Keys.Where(levels.ContainsKey))
        {
            upwards.AddRange(Word.Matches(sources[file]).Cast<Match>().Select(word => word.Value).Distinct()
                .Where(word => homes.TryGetValue(word, out string home) && levels.TryGetValue(home, out int level) &&
                               level > levels[file])
                .Select(word => $"{file} ({Layers[levels[file]].Name}) uses {word}"));
        }

        Assert.That(upwards, Is.Empty, "give the lower layer a function instead of the name of the upper one");
    }
}
