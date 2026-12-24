// SaveFormat.cs - Features that touch saves stay off when the game writes them in another way than known (FND-16).

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Saving.Domain;

namespace KyPerformanceAndNetworking.Features.Saving.Infrastructure;

/// <summary>
///     Features that touch saves stay off when the game writes them in another way than known (FND-16). Looks at the
///     game's own code once, before the first of them starts. The list is only changed after the new version of the
///     game was read by hand.
/// </summary>
internal static class SaveFormat
{
    // from Valheim 1.0.32
    private static readonly Dictionary<string, string> Known = new()
    {
        ["Version+World"] = "c86a10238c0b476c",
        ["Version+Player"] = "60ebb9e7473d602e",
        ["Version+Map"] = "49faaf9610952aaa",
        ["ZDO+ExtraDataFlags"] = "2046da36af816343",
        ["ZDO.Save"] = "0091d399ec850730",
        ["ZDO.Load"] = "9110f3c338345971",
        ["ZDO.Serialize"] = "c702bdf638d58b96",
        ["ZDO.Deserialize"] = "c0bcd094c89633dc",
        ["ZDODataHelper.WriteToDisk"] = "70137e6b8094c17d",
        ["ZDODataHelper.ReadFromDisk"] = "6ac098123f34f601",
        ["ZDODataHelper.WriteData"] = "70137e6b8094c17d",
        ["ZDODataHelper.ReadData"] = "6ac098123f34f601",
        ["ZDOMan.SaveChunk"] = "a99a635317127dfb",
        ["ZDOMan.LoadChunks"] = "cf89a87433453386",
        ["ZDOMan.Load"] = "628c7127cf46fd53",
        ["ChunkSaveMapping.Save"] = "8271929e99d3b799",
        ["ChunkSaveMapping.Load"] = "c5e5720eb6a4b61f",
        ["ZoneSystem.Save"] = "37b94a888aaeff20",
        ["ZoneSystem.Load"] = "909010dcf7ecc48e",
        ["RandEventSystem.Save"] = "2912c93bb2f1df78",
        ["RandEventSystem.Load"] = "117a5f390142f06a",
        ["PersistentEventSystem.Save"] = "0aef496232d2ca9f",
        ["PersistentEventSystem.Load"] = "c0f42dac3c906663",
        ["ZNet.SaveWorldThread"] = "c2d5a61352b06b0e",
        ["ZNet.LoadWorld"] = "0fa3e932ba7de2f3",
        ["World.SaveWorldFWLData"] = "f4a1c5a725a52087",
        ["World.LoadWorld"] = "8e917b8fff504a7c",
        ["PlayerProfile.SavePlayerToDisk"] = "f29b08a7b91f78d7",
        ["PlayerProfile.LoadPlayerFromDisk"] = "2fb0aac2b9dc04ea",
        ["Minimap.GetMapData"] = "79d3670a6ece4db9",
        ["Minimap.SetMapData"] = "7dcc32dd2d233f06"
    };

    private static readonly string[] Carriers = { "ZPackage", "BinaryWriter", "BinaryReader", "ZDODataHelper" };
    private static bool? _fits;

    /// <summary>Expected outcome: true when every method is as it was; otherwise one warning.</summary>
    internal static bool Fits()
    {
        if (_fits == null)
        {
            IReadOnlyList<string> changed = FormatRules.Changed(Known, PrintOf);
            _fits = changed.Count == 0;
            if (changed.Count > 0)
            {
                ModLog.Warn($"This version of the game writes its saves in another way than this mod knows " +
                            $"({string.Join(", ", changed)}). Everything of this mod that touches saves stays off " +
                            $"until there is a new version of it; the game saves as it always does.");
            }
        }

        ModLog.Verbose($"SaveFormat.Fits: {Known.Count} method(s), returns {_fits}");
        return _fits.Value;
    }

    /// <summary>For the check outside the game: every name with its number now.</summary>
    internal static IReadOnlyList<string> Lines()
    {
        string[] lines = Known.Keys.Select(name => $"{name} {Known[name]} {PrintOf(name)}").ToArray();
        ModLog.Verbose($"SaveFormat.Lines: returns {lines.Length} line(s)");
        return lines;
    }

    // null when it is gone or cannot be read
    private static string PrintOf(string name)
    {
        string print = null;
        try
        {
            string[] parts = name.Split('.');
            Type type = TypeOf(parts[0]);
            print = FormatRules.PrintOf(type.IsEnum ? ValuesOf(type) : StepsOf(type, parts[1]));
        }
        catch (Exception ex)
        {
            ModLog.Warn($"SaveFormat.PrintOf: {name} - {ex.GetType().FullName}: {ex.Message}");
        }

        ModLog.Verbose($"SaveFormat.PrintOf: {name}, returns {print}");
        return print;
    }

    // AccessTools looks through every class of every mod for each name, which took half a second at the start
    private static Type TypeOf(string name)
    {
        Type type = typeof(ZNet).Assembly.GetType(name) ?? AccessTools.TypeByName(name);
        ModLog.Verbose($"SaveFormat.TypeOf: {name}, returns {type?.AssemblyQualifiedName}");
        return type;
    }

    private static IEnumerable<string> ValuesOf(Type type)
    {
        if (RuleLog.Due("SaveFormat.ValuesOf", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SaveFormat.ValuesOf", RuleLog.DetailSeconds, $"SaveFormat.ValuesOf: {type.Name}");
        }

        return Enum.GetNames(type).Select(one => $"{one}={Convert.ToInt64(Enum.Parse(type, one))}")
            .OrderBy(one => one, StringComparer.Ordinal);
    }

    private static IEnumerable<string> StepsOf(Type type, string method)
    {
        MethodInfo[] all = AccessTools.GetDeclaredMethods(type).Where(one => one.Name == method)
            .OrderBy(one => one.ToString(), StringComparer.Ordinal).Select(Concrete).ToArray();
        if (all.Length == 0)
        {
            throw new MissingMethodException(type.Name, method);
        }

        ModLog.Verbose($"SaveFormat.StepsOf: {type.Name}.{method}, returns the steps of {all.Length} method(s)");
        return all.SelectMany(StepsOf);
    }

    // a method for any type can only be read for a certain one
    private static MethodInfo Concrete(MethodInfo method)
    {
        MethodInfo result = method.IsGenericMethodDefinition
            ? method.MakeGenericMethod(method.GetGenericArguments().Select(_ => typeof(int)).ToArray())
            : method;
        return RuleLog.Decision("SaveFormat.Concrete", result);
    }

    // what is called on a save, in its order; small methods inside a method are followed
    private static IEnumerable<string> StepsOf(MethodBase method)
    {
        var steps = new List<string>();
        foreach (KeyValuePair<OpCode, object> line in PatchProcessor.ReadMethodBody(method))
        {
            if (line.Value is MethodInfo called)
            {
                bool inside = line.Key == OpCodes.Ldftn && called.Name.StartsWith("<");
                steps.AddRange(inside ? StepsOf(called) : StepOf(called));
            }
        }

        ModLog.Verbose($"SaveFormat.StepsOf: {method.Name}, returns {steps.Count} step(s)");
        return steps;
    }

    private static IEnumerable<string> StepOf(MethodInfo called)
    {
        bool counts = Carriers.Contains(called.DeclaringType?.Name);
        ModLog.Verbose($"SaveFormat.StepOf: {called.Name}, returns it: {counts}");
        return counts
            ? new[]
            {
                $"{called.DeclaringType?.Name}.{called.Name}(" +
                $"{string.Join(",", called.GetParameters().Select(one => one.ParameterType.Name))})"
            }
            : Array.Empty<string>();
    }
}
