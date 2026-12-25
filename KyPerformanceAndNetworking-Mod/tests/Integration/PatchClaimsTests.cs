// PatchClaimsTests.cs - every patch of the built mod belongs to one feature, and no game method has two owners.

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BepInEx.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Tests.Common;
using Mono.Cecil;
using ICustomAttributeProvider = Mono.Cecil.ICustomAttributeProvider;

namespace KyPerformanceAndNetworking.Tests.Integration;

/// <summary>
///     FND-03: one list says which feature owns which game method. In the game the second feature that claims a method
///     would only fail with a warning, so the build has to find it: the features of the built mod are made here, and
///     what they claim is compared with each other and with the attributes of their patch classes.
/// </summary>
public class PatchClaimsTests
{
    private const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    private const string Installer = "KyPerformanceAndNetworking.Bootstrap.ModInstaller";
    private const string Book = "KyPerformanceAndNetworking.Features.Foundation.Infrastructure.FeatureBook";
    private const int ConstructorKind = 3; // HarmonyLib.MethodType.Constructor

    private List<Claim> _claims;
    private string _path;

    [OneTimeSetUp]
    public void MakeTheRealFeatures()
    {
        _path = Path.Combine(TestContext.CurrentContext.WorkDirectory, "patch-claims-test.cfg");
        File.Delete(_path);
        var units = (ICollection)ModAssembly.GetStatic(Book, "Units");
        int before = units.Count;
        Type type = ModAssembly.Type(Installer);
        object installer = Activator.CreateInstance(type, Any, null, new object[] { new ConfigFile(_path, false) },
            null);
        ((IEnumerable)type.GetMethod("CreateFeatures", Any)?.Invoke(installer, null))?.Cast<object>().ToArray();

        // another test may have made its own features before: only those of this one count
        _claims = units.Cast<object>().Skip(before).SelectMany(ClaimsOf).ToList();
    }

    [OneTimeTearDown]
    public void RemoveTheFile()
    {
        File.Delete(_path);
    }

    [Test]
    public void NoGameMethod_HasTwoOwners()
    {
        Assert.That(_claims, Is.Not.Empty, "the features claim nothing: the test looks in the wrong place");
        Assert.That(TwoOwners(_claims), Is.Empty);
    }

    [Test]
    public void EveryMethodDoneTwice_IsOneOfOurs()
    {
        IEnumerable<string> claimed = _claims.SelectMany(claim => claim.Methods);
        Assert.That(RivalRules.DoneTwice.Concat(RivalRules.LeftAlone).Except(claimed), Is.Empty, "a wrong or old " +
            "name makes room for nobody");
    }

    [Test]
    public void EveryPatchClass_BelongsToOneFeature()
    {
        string[] claimed = _claims.Where(claim => claim.PatchClass != null).Select(claim => claim.PatchClass)
            .ToArray();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(PatchedMethods().Keys.Except(claimed), Is.Empty, "patch classes without a feature");
            Assert.That(claimed.GroupBy(name => name).Where(same => same.Count() > 1).Select(same => same.Key),
                Is.Empty, "patch classes in more than one place");
        }
    }

    [Test]
    public void EveryClaim_NamesTheMethodThatIsPatched()
    {
        Dictionary<string, string[]> patched = PatchedMethods();
        IEnumerable<string> wrong = _claims.Where(claim => claim.PatchClass != null)
            .Where(claim => patched.TryGetValue(claim.PatchClass, out string[] methods) && methods.Length > 0 &&
                            !methods.OrderBy(name => name).SequenceEqual(claim.Methods.OrderBy(name => name)))
            .Select(claim => $"{claim.PatchClass} patches {string.Join(", ", patched[claim.PatchClass])}, claimed is " +
                             $"{string.Join(", ", claim.Methods)}");
        Assert.That(wrong, Is.Empty);
    }

    [Test]
    public void TwoOwners_FindsTheMethodAndBothFeatures()
    {
        Claim[] claims =
        {
            new("A-01", "FirstPatch", "ZNet.Update", "ZDO.Load"),
            new("B-02", "SecondPatch", "ZNet.Update"),
            new("A-01", "ThirdPatch", "ZDO.Load")
        };
        Assert.That(TwoOwners(claims), Is.EqualTo(new[] { "ZNet.Update: A-01, B-02" }));
    }

    private static string[] TwoOwners(IEnumerable<Claim> claims)
    {
        return claims.SelectMany(claim => claim.Methods.Select(method => (Method: method, claim.Feature)))
            .Distinct().GroupBy(pair => pair.Method, pair => pair.Feature).Where(owners => owners.Count() > 1)
            .Select(owners => $"{owners.Key}: {string.Join(", ", owners)}").ToArray();
    }

    private static IEnumerable<Claim> ClaimsOf(object unit)
    {
        string id = (string)unit.GetType().GetProperty("Id", Any)?.GetValue(unit);
        object group = unit.GetType().GetField("_group", Any)?.GetValue(unit);
        var parts = (IEnumerable)group?.GetType().GetField("_parts", Any)?.GetValue(group);
        Assert.That(parts, Is.Not.Null, $"{id}: the parts of a feature are kept in another place now");
        return parts.Cast<object>().Select(part => new Claim(id,
            (part.GetType().GetField("_patchClass", Any)?.GetValue(part) as Type)?.Name,
            ((IEnumerable<string>)part.GetType().GetProperty("Methods", Any)?.GetValue(part))?.ToArray()));
    }

    // patch class -> what its attributes name; empty for a class that finds its method in code (TargetMethod)
    private static Dictionary<string, string[]> PatchedMethods()
    {
        using var mod = ModuleDefinition.ReadModule(TestPaths.ModDll);
        return mod.Types.Where(type => Attributes(type).Any()).ToDictionary(type => type.Name, type =>
        {
            string[] own = Attributes(type).Select(NameOf).Where(name => name != null).ToArray();
            string[] inside = type.Methods.SelectMany(Attributes).Select(NameOf).Where(name => name != null).ToArray();
            return own.Concat(inside).Distinct().ToArray();
        });
    }

    private static IEnumerable<CustomAttribute> Attributes(ICustomAttributeProvider owner)
    {
        return owner.CustomAttributes.Where(attribute => attribute.AttributeType.FullName == "HarmonyLib.HarmonyPatch");
    }

    // "Class.Method" as the features write it; null for an attribute that names no method
    private static string NameOf(CustomAttribute attribute)
    {
        string[] texts = attribute.ConstructorArguments.Select(argument => argument.Value).OfType<string>().ToArray();
        string type = attribute.ConstructorArguments.Select(argument => argument.Value).OfType<TypeReference>()
            .FirstOrDefault()?.Name ?? texts.FirstOrDefault();
        bool constructor = attribute.ConstructorArguments.Any(argument =>
            argument.Type.FullName == "HarmonyLib.MethodType" && Convert.ToInt32(argument.Value) == ConstructorKind);
        string method = constructor ? ".ctor" : texts.LastOrDefault();
        return type == null || method == null ? null : $"{type}.{method}";
    }

    private sealed class Claim
    {
        internal Claim(string feature, string patchClass, params string[] methods)
        {
            Feature = feature;
            PatchClass = patchClass;
            Methods = methods;
        }

        internal string Feature { get; }

        internal string PatchClass { get; }

        internal string[] Methods { get; }
    }
}
