// CardCopies.cs - The graphics card itself chooses which copies are in view (REN-22, second way).

using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Bootstrap;
using UnityEngine;
using UnityEngine.Rendering;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     The graphics card itself chooses which copies are in view (REN-22, second way). The places of all equal pieces
///     of a base lie in one buffer on the card, so one order draws all of them, however many blocks they are in. It
///     needs our own shader, whose look has to be compared with the game's.
/// </summary>
internal static class CardCopies
{
    /// <summary>Below so many objects around the player the usual way is cheaper (user, 2026-12-27).</summary>
    private const int LeastObjects = 25000;

    private const string ShaderName = "PieceCopies";
    private const string ChooserName = "ChooseCopies";
    private static readonly Dictionary<(Mesh, int, Material, int), CardGroup> Groups = new();
    private static readonly Plane[] Planes = new Plane[6];
    private static readonly Vector4[] Sides = new Vector4[6];
    private static Shader _shader;
    private static ComputeShader _chooser;
    private static bool _changed;

    /// <summary>Is it switched on, and can this card do it?</summary>
    internal static bool Works { get; private set; }

    /// <summary>A test may begin with fewer objects.</summary>
    internal static int Least { get; set; } = LeastObjects;

    internal static string Text => $"{Groups.Count} model(s) with {Groups.Values.Sum(one => one.Count)} copies on " +
                                   $"the card, works={Works}";

    internal static void Begin()
    {
        _shader = Plugin.Bundle == null ? null : Plugin.Bundle.LoadAsset<Shader>(ShaderName);
        _chooser = Plugin.Bundle == null ? null : Plugin.Bundle.LoadAsset<ComputeShader>(ChooserName);
        bool card = SystemInfo.supportsComputeShaders && SystemInfo.supportsInstancing &&
                    SystemInfo.graphicsDeviceType == GraphicsDeviceType.Direct3D11;
        Works = card && _chooser != null && _shader != null && _shader.isSupported;
        FarBuildings.Forget();
        ModLog.Info($"CardCopies: shader={_shader != null}, chooser={_chooser != null}, works={Works}");
    }

    internal static void End()
    {
        Works = false;
        FarBuildings.Forget();
        ModLog.Verbose($"CardCopies.End: works={Works}");
    }

    internal static void Forget()
    {
        ModLog.Verbose($"CardCopies.Forget: {Text}");
        foreach (CardGroup group in Groups.Values)
        {
            group.Dispose();
        }

        Groups.Clear();
    }

    /// <summary>The copies that are shown are others now.</summary>
    internal static void News()
    {
        _changed = Works;
        RuleLog.Decision("CardCopies.News", _changed);
    }

    /// <summary>Expected outcome: true when the card draws all of these; false = the usual way.</summary>
    internal static bool Draw(ICollection<CopyGroup> shown)
    {
        Camera camera = Utils.GetMainCamera();
        bool draws = Works && camera != null && ZNetScene.instance.NrOfInstances() >= Least;
        if (draws)
        {
            if (_changed)
            {
                _changed = false;
                Sort(shown);
            }

            GeometryUtility.CalculateFrustumPlanes(camera, Planes);
            for (int i = 0; i < Planes.Length; i++)
            {
                Vector3 to = Planes[i].normal;
                Sides[i] = new Vector4(to.x, to.y, to.z, Planes[i].distance);
            }

            foreach (CardGroup group in Groups.Values)
            {
                group.Draw(_chooser, Sides);
            }
        }

        CardCopiesFeature.Card.Counter.Count(draws);
        return RuleLog.Decision("CardCopies.Draw", draws);
    }

    // only the groups whose copies changed get a new buffer
    private static void Sort(IEnumerable<CopyGroup> shown)
    {
        var now = shown.GroupBy(one => (one.Mesh, one.SubMesh, one.Material, one.Layer)).ToList();
        var known = new HashSet<(Mesh, int, Material, int)>(now.Select(one => one.Key));
        foreach ((Mesh, int, Material, int) gone in Groups.Keys.Where(one => !known.Contains(one)).ToList())
        {
            Groups[gone].Dispose();
            Groups.Remove(gone);
        }

        foreach (IGrouping<(Mesh Mesh, int SubMesh, Material Material, int Layer), CopyGroup> one in now)
        {
            if (!Groups.TryGetValue(one.Key, out CardGroup group))
            {
                Groups[one.Key] = group = new CardGroup(one.Key.Mesh, one.Key.SubMesh, one.Key.Material, one.Key.Layer,
                    _shader);
            }

            group.Set(one.ToList());
        }

        RuleLog.Decision("CardCopies.Sort", Groups.Count);
    }
}
