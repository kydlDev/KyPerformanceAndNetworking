// SettingSwitchTests.cs - the settings and features of the built mod: every feature has a checkbox that works.

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BepInEx.Configuration;
using KyPerformanceAndNetworking.Tests.Common;

namespace KyPerformanceAndNetworking.Tests.Integration;

/// <summary>
///     Binds the settings of the built mod into a file of its own, makes its features, and asks them after every
///     checkbox (user, 2026-12-24): each feature has one of its own, nothing in [Gameplay changes] works before the
///     checkbox above it is on, and every text names benefits and side effects.
/// </summary>
public class SettingSwitchTests
{
    private const string Settings = "KyPerformanceAndNetworking.Configuration.ModSettings";
    private const string Gameplay = "Gameplay changes";
    private const string Understood = "I Understand That These Changes Affect Gameplay";

    // the shared base of all features: changes, frame times, the report; it does nothing by itself
    private const string Base = "foundation";

    // checkboxes that are not the switch of one feature: the whole mod, room for others, a part of the building checks,
    // and the log
    private static readonly string[] NoFeature =
    {
        "Enable Mod", Understood, "Roofs Protect Within Seconds", "Enable", "Compare Results With The Game",
        "Step Aside For Other Mods"
    };

    private Dictionary<string, Func<bool>> _features;

    private ConfigFile _file;
    private string _path;

    private IEnumerable<ConfigEntry<bool>> Checkboxes =>
        _file.Select(pair => pair.Value).OfType<ConfigEntry<bool>>();

    [OneTimeSetUp]
    public void MakeTheRealOnes()
    {
        _path = Path.Combine(TestContext.CurrentContext.WorkDirectory, "setting-switch-test.cfg");
        File.Delete(_path);
        _file = new ConfigFile(_path, false);
        ModAssembly.Call(Settings, "Bind", _file);
        _features = Features(_file);
    }

    [OneTimeTearDown]
    public void RemoveTheFile()
    {
        File.Delete(_path);
    }

    [SetUp]
    public void EverythingOff()
    {
        foreach (ConfigEntry<bool> checkbox in Checkboxes)
        {
            checkbox.Value = checkbox.Definition.Key == "Enable Mod";
        }
    }

    [Test]
    public void EveryFeature_IsOffWhenItsCheckboxIsOff()
    {
        Assert.That(On(), Is.EqualTo(new[] { Base }), "a feature without a checkbox of its own");
    }

    [Test]
    public void EveryCheckbox_SwitchesFeatures_AndEveryFeatureHasExactlyOne()
    {
        Find(Gameplay, Understood).Value = true;
        var switchedBy = new Dictionary<string, List<string>>();
        foreach (ConfigEntry<bool> checkbox in Checkboxes.Where(box => !NoFeature.Contains(box.Definition.Key)))
        {
            checkbox.Value = true;
            string[] on = On().Where(id => id != Base).ToArray();
            checkbox.Value = false;

            Assert.That(on, Is.Not.Empty, $"[{checkbox.Definition}] switches nothing");
            foreach (string id in on)
            {
                switchedBy[id] = switchedBy.TryGetValue(id, out List<string> before) ? before : new List<string>();
                switchedBy[id].Add(checkbox.Definition.Key);
            }
        }

        Assert.That(_features.Keys.Where(id => id != Base && !switchedBy.ContainsKey(id)), Is.Empty,
            "features that no checkbox switches");
        Assert.That(switchedBy.Where(pair => pair.Value.Count != 1).Select(pair => pair.Key), Is.Empty,
            "features with more than one checkbox");
    }

    [Test]
    public void EnableModOff_SwitchesEverythingOff()
    {
        AllOn();
        Assert.That(On(), Has.Length.EqualTo(_features.Count), "all of them are on before");

        Find("General", "Enable Mod").Value = false;

        Assert.That(On(), Is.Empty);
    }

    [Test]
    public void GameplayChanges_WaitForTheCheckboxAboveThem()
    {
        AllOn();
        string[] all = On();
        Find(Gameplay, Understood).Value = false;
        string[] without = On();

        foreach (ConfigEntry<bool> change in GameplayCheckboxes())
        {
            Assert.That((bool)ModAssembly.Call(Settings, "FeatureOn", change), Is.False, change.Definition.Key);
        }

        Find(Gameplay, Understood).Value = true;
        foreach (ConfigEntry<bool> change in GameplayCheckboxes())
        {
            Assert.That((bool)ModAssembly.Call(Settings, "FeatureOn", change), Is.True, change.Definition.Key);
        }

        // the roof protection is a part of the building checks and no feature of its own
        Assert.That(all.Except(without).Count(), Is.EqualTo(GameplayCheckboxes().Count() - 1));
        Assert.That(On(), Is.EqualTo(all), "they are back with the checkbox");
    }

    [Test]
    public void TheCheckboxOfTheCategory_IsItsFirstSettingAndOff()
    {
        ConfigEntryBase first = InBindOrder().First(entry => entry.Definition.Section == Gameplay);
        object order = first.Description.Tags.Select(tag => tag.GetType().GetField("Order")?.GetValue(tag))
            .FirstOrDefault(value => value != null);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(first.Definition.Key, Is.EqualTo(Understood));
            Assert.That(first.DefaultValue, Is.False);
            Assert.That(order, Is.EqualTo(1000), "first in the F1 menu too");
        }
    }

    [Test]
    public void EveryGameplayChange_IsOffByDefault()
    {
        Assert.That(GameplayCheckboxes().Where(change => (bool)change.DefaultValue).Select(c => c.Definition.Key),
            Is.Empty);
    }

    [Test]
    public void EverySetting_TellsItsBenefits()
    {
        Assert.That(InBindOrder().Where(entry => !HasPart(entry, "Benefits: ")).Select(entry => entry.Definition.Key),
            Is.Empty);
    }

    [Test]
    public void EveryGameplayChange_TellsItsSideEffectsAndWhatItNeeds()
    {
        using (Assert.EnterMultipleScope())
        {
            foreach (ConfigEntry<bool> change in GameplayCheckboxes())
            {
                Assert.That(HasPart(change, "Side effects: "), Is.True, change.Definition.Key + ": side effects");
                Assert.That(HasPart(change, "Who decides: "), Is.True, change.Definition.Key + ": who decides");
                Assert.That(change.Description.Description, Does.Contain($"while \"{Understood}\" is off"));
            }
        }
    }

    // a line of its own with a real sentence behind the word
    private static bool HasPart(ConfigEntryBase entry, string part)
    {
        const int sentence = 20;
        return entry.Description.Description.Split('\n')
            .Any(line => line.StartsWith(part, StringComparison.Ordinal) && line.Length > part.Length + sentence);
    }

    private static Dictionary<string, Func<bool>> Features(ConfigFile file)
    {
        const BindingFlags any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        Type installer = ModAssembly.Type("KyPerformanceAndNetworking.Bootstrap.ModInstaller");
        object made = Activator.CreateInstance(installer, any, null, new object[] { file }, null);
        var features = (IEnumerable)installer.GetMethod("CreateFeatures", any).Invoke(made, null);
        return features.Cast<object>().ToDictionary(
            feature => (string)feature.GetType().GetProperty("Id", any).GetValue(feature),
            feature => (Func<bool>)Delegate.CreateDelegate(typeof(Func<bool>), feature,
                feature.GetType().GetMethod("IsEnabled", any)));
    }

    private string[] On()
    {
        return _features.Where(feature => feature.Value()).Select(feature => feature.Key).ToArray();
    }

    private void AllOn()
    {
        foreach (ConfigEntry<bool> checkbox in Checkboxes)
        {
            checkbox.Value = true;
        }
    }

    private ConfigEntry<bool> Find(string section, string key)
    {
        return Checkboxes.Single(box => box.Definition.Section == section && box.Definition.Key == key);
    }

    private IEnumerable<ConfigEntry<bool>> GameplayCheckboxes()
    {
        return Checkboxes.Where(box => box.Definition.Section == Gameplay && box.Definition.Key != Understood);
    }

    // a config file keeps its entries in the order they were bound in, which is also the order of the F6 menu
    private IEnumerable<ConfigEntryBase> InBindOrder()
    {
        return _file.Select(pair => pair.Value);
    }

    [Test]
    public void AValueOfTheOldCategory_IsKept()
    {
        string path = Path.Combine(TestContext.CurrentContext.WorkDirectory, "moved-setting-test.cfg");
        File.WriteAllText(path, "[Drawing]\nShow Less Smoke = false\n\n[General]\nLet Still Animals Rest = true\n");
        var file = new ConfigFile(path, false);
        try
        {
            ModAssembly.Call(Settings, "Bind", file);
            var values = file.Select(pair => pair.Value).OfType<ConfigEntry<bool>>()
                .ToDictionary(entry => $"{entry.Definition.Section}/{entry.Definition.Key}", entry => entry.Value);
            Assert.That(values["Lights And Fires/Show Less Smoke"], Is.False);
            Assert.That(values["General Experiments/Let Still Animals Rest"], Is.True);
        }
        finally
        {
            // the mod keeps its entries in static fields: give them back to the file of the other tests
            ModAssembly.Call(Settings, "Bind", _file);
        }
    }
}
