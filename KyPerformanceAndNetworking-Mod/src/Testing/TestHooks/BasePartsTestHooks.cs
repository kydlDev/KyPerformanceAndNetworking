// BasePartsTestHooks.cs - the DrakesTestLab hook that switches one part of a big base off, to see what it costs.

using System;
using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Drawing.Infrastructure;
using UnityEngine;
using Object = UnityEngine.Object;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hook that switches one part of a big base off, to see what it costs. In a base of 50,000 pieces
///     the game reaches 35 frames a second on a fast PC while the graphics card is nearly idle (2026-12-25).
/// </summary>
internal static class BasePartsTestHooks
{
    private static readonly List<Action> Undo = new();

    private static readonly Dictionary<string, Func<int>> Ways = new()
    {
        ["nothing"] = () => 0,
        ["drawing"] = () => Off(Renderers()),
        ["shadows"] = () => NoShadows(),
        ["blocks"] = () => Off(Blocks()),
        ["details"] = () => Off(Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)
            .Where(one => one.enabled).ToList(), (one, on) => one.enabled = on),
        ["wear"] = () => Off(All<WearNTearUpdater>()),
        ["objects"] = () => Off(All<ZNetScene>()),
        ["records"] = () => Off(All<ZNet>()),
        ["camera"] = () => Off(All<Camera>()),
        ["physics"] = () => NoPhysics(),
        ["all"] = () => Gone(),
        ["lights"] = () => Off(All<Light>()),
        ["particles"] = () => Off(Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None)
            .Where(one => one.isPlaying).ToList(), Run),
        ["weather"] = () => Off(Weather()),
        ["drawn particles"] = () => Off(Object.FindObjectsByType<ParticleSystemRenderer>(FindObjectsSortMode.None)
            .Where(one => one.enabled).ToList<Renderer>()),
        ["grass"] = () => Off(All<InstanceRenderer>()),
        ["pieces"] = () => Off(DrawnIn<WearNTear>()),
        ["plants"] = () => Off(DrawnIn<Pickable>()),
        ["sounds"] = () => Off(All<AudioSource>()),
        ["far pieces 64"] = () => Asleep(64f),
        ["far pieces 32"] = () => Asleep(32f)
    };

    /// Switches one part off and everything else on again. "nothing" switches all of it on. Returns what was changed.
    [TestHook("KyPerformanceAndNetworking.baseWithout")]
    private static string BaseWithout(string part)
    {
        Undo.ForEach(step => step());
        Undo.Clear();
        int changed = part.StartsWith("weather ", StringComparison.Ordinal)
            ? Off(Layer(int.Parse(part.Substring(8))))
            : Way(part)();
        ModLog.Info($"BasePartsTestHooks.BaseWithout: {part}, {changed} changed");
        return $"without {part}: {changed}";
    }

    private static Func<int> Way(string part)
    {
        return Ways.TryGetValue(part, out Func<int> way) ? way : throw new ArgumentException($"unknown part {part}");
    }

    private static void Run(ParticleSystem one, bool on)
    {
        if (on)
        {
            one.Play(false);
        }
        else
        {
            one.Pause(false);
        }
    }

    private static List<Renderer> DrawnIn<T>() where T : Behaviour
    {
        return All<T>().SelectMany(one => one.GetComponentsInChildren<Renderer>()).Where(one => one.enabled).ToList();
    }

    // the rain, snow and drifting clouds of the weather that is on now
    internal static List<Renderer> Weather()
    {
        return EnvMan.instance.GetCurrentEnvironment().m_psystems.Where(one => one != null)
            .SelectMany(one => one.GetComponentsInChildren<Renderer>()).Where(one => one.enabled).ToList();
    }

    private static List<Renderer> Layer(int number)
    {
        return Weather().Skip(number).Take(1).ToList();
    }

    private static List<T> All<T>() where T : Behaviour
    {
        return Object.FindObjectsByType<T>(FindObjectsSortMode.None).Where(one => one.enabled).ToList();
    }

    private static List<Renderer> Renderers()
    {
        return BigBaseTestHooks.Objects().SelectMany(one => one.GetComponentsInChildren<Renderer>())
            .Where(one => one.enabled).ToList();
    }

    // the joined models of far buildings
    private static List<Renderer> Blocks()
    {
        return Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)
            .Where(one => one.enabled && one.name.StartsWith("KyPAN ")).ToList();
    }

    private static int Off<T>(List<T> parts) where T : Behaviour
    {
        return Off(parts, (one, on) => one.enabled = on);
    }

    private static int Off(List<Renderer> parts)
    {
        return Off(parts, (one, on) => one.enabled = on);
    }

    private static int Off<T>(List<T> parts, Action<T, bool> set) where T : Component
    {
        parts.ForEach(one => set(one, false));
        Undo.Add(() => parts.Where(one => one != null).ToList().ForEach(one => set(one, true)));
        return parts.Count;
    }

    // no light throws a shadow
    private static int NoShadows()
    {
        ShadowQuality before = QualitySettings.shadows;
        QualitySettings.shadows = ShadowQuality.Disable;
        Undo.Add(() => QualitySettings.shadows = before);
        return 1;
    }

    private static int NoPhysics()
    {
        SimulationMode before = Physics.simulationMode;
        Physics.simulationMode = SimulationMode.Script;
        Undo.Add(() => Physics.simulationMode = before);
        return 1;
    }

    // walls, floors and roofs that a block draws do not exist beyond so many metres
    private static int Asleep(float metres)
    {
        Vector3 eye = Player.m_localPlayer.transform.position;
        var far = WearNTear.GetAllInstances().Where(one =>
                one != null && Vector3.Distance(one.transform.position, eye) > metres && PieceKinds.IsPlain(one) &&
                one.GetComponentsInChildren<MeshRenderer>().All(part => !part.enabled))
            .Select(one => one.gameObject).ToList();
        PieceParts.AsleepToo = true;
        far.ForEach(one => one.SetActive(false));
        Undo.Add(() => PieceParts.AsleepToo = false);
        Undo.Add(() => far.Where(one => one != null).ToList().ForEach(one => one.SetActive(true)));
        return far.Count;
    }

    private static int Gone()
    {
        List<GameObject> pieces = BigBaseTestHooks.Objects();
        pieces.ForEach(one => one.SetActive(false));
        Undo.Add(() => pieces.Where(one => one != null).ToList().ForEach(one => one.SetActive(true)));
        return pieces.Count;
    }
}
