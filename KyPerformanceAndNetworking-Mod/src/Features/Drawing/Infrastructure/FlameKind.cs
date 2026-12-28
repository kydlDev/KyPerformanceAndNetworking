// FlameKind.cs - All flames of one kind, and the one picture that shows most of the far ones (REN-14).

using System;
using System.Collections.Generic;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using UnityEngine;
using Object = UnityEngine.Object;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     All flames of one kind, and the one picture that shows most of the far ones (REN-14). A few flames run as in the
///     game. What they look like is written at the places of all others into one set of particles, which the engine
///     draws in one go and does not have to move.
/// </summary>
internal sealed class FlameKind
{
    // a flame is not larger than this around its place
    private const float Reach = 3f;
    private const int MostInOneFlame = 200, MostTogether = 60000;
    private readonly List<FarFlame> _all = new();
    private readonly int[] _counts = new int[FlameShare.Leaders];
    private readonly List<FarFlame> _far = new();
    private readonly string _name;
    private readonly ParticleSystem.Particle[][] _seen = new ParticleSystem.Particle[FlameShare.Leaders][];
    private bool _facesWind;
    private ParticleSystem _together;
    private ParticleSystem.Particle[] _written = new ParticleSystem.Particle[1024];

    internal FlameKind(string name)
    {
        _name = name;
        ModLog.Verbose($"FlameKind: {name}");
    }

    /// <summary>How many flames show the picture of another one now.</summary>
    internal int Sharing { get; private set; }

    internal void Add(FarFlame flame)
    {
        _all.Add(flame);
        if (RuleLog.Due("FlameKind.Add", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FlameKind.Add", RuleLog.DetailSeconds, $"FlameKind.Add: {_name}, {_all.Count} now");
        }
    }

    /// <summary>Who runs by itself, and who shows the picture of another one?</summary>
    internal void Choose(Vector3 eye)
    {
        _all.RemoveAll(flame => flame.Particles == null);
        _far.Clear();
        foreach (FarFlame flame in _all)
        {
            if (flame.TakesPart(eye))
            {
                _far.Add(flame);
            }
            else
            {
                flame.Lead(false);
                flame.Share(false);
            }
        }

        Sharing = 0;
        for (int i = 0; i < _far.Count; i++)
        {
            bool shares = FlameShare.LeaderOf(i, _far.Count) >= 0;
            _far[i].Lead(!shares && _far.Count >= FlameShare.Least);
            _far[i].Share(shares);
            Sharing += shares ? 1 : 0;
        }

        if (Sharing > 0 && _together == null)
        {
            Prepare(_far[0]);
        }

        if (RuleLog.Due("FlameKind.Choose", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FlameKind.Choose", RuleLog.DetailSeconds, $"FlameKind.Choose: {_name}, {_all.Count} " +
                                                                     $"there, {_far.Count} far, {Sharing} share");
        }
    }

    /// <summary>Writes the picture of this moment at every place that is in view.</summary>
    internal void Draw(Plane[] view)
    {
        int count = 0;
        if (Sharing > 0)
        {
            Read();
            for (int i = FlameShare.Leaders; i < _far.Count; i++)
            {
                int leader = i % FlameShare.Leaders;
                if (count + _counts[leader] <= MostTogether && _far[i].Burns && IsInView(view, _far[i].At))
                {
                    count = Write(leader, _far[i], count);
                }
            }
        }

        if (_together != null)
        {
            _together.SetParticles(_written, count);
        }

        if (RuleLog.Due("FlameKind.Draw", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FlameKind.Draw", RuleLog.DetailSeconds, $"FlameKind.Draw: {_name}, {count} particle(s)");
        }
    }

    /// <summary>Every flame is its own again.</summary>
    internal void Forget()
    {
        foreach (FarFlame flame in _all)
        {
            flame.Lead(false);
            flame.Share(false);
        }

        ModLog.Verbose($"FlameKind.Forget: {_name}, {_all.Count} flame(s) run by themselves");
        _all.Clear();
        _far.Clear();
        Sharing = 0;
        if (_together != null)
        {
            Object.Destroy(_together.gameObject);
            _together = null;
        }
    }

    private static bool IsInView(Plane[] view, Vector3 at)
    {
        bool result = true;
        for (int i = 0; result && i < view.Length; i++)
        {
            result = view[i].GetDistanceToPoint(at) > -Reach;
        }

        return RuleLog.Decision("FlameKind.IsInView", result);
    }

    // a copy of the flame that makes no particles itself: it fades, grows and colours them exactly as the real one
    private void Prepare(FarFlame like)
    {
        var place = new GameObject("KyPAN flames");
        place.SetActive(false);
        GameObject copy = Object.Instantiate(like.Particles.gameObject, place.transform);
        for (int i = copy.transform.childCount - 1; i >= 0; i--)
        {
            Object.DestroyImmediate(copy.transform.GetChild(i).gameObject);
        }

        foreach (MonoBehaviour script in copy.GetComponents<MonoBehaviour>())
        {
            Object.DestroyImmediate(script);
        }

        copy.transform.SetParent(null, false);
        Object.Destroy(place);
        copy.name = $"KyPAN flames {_name}";
        copy.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        copy.transform.localScale = Vector3.one;
        _together = copy.GetComponent<ParticleSystem>();
        _facesWind = _together.externalForces.enabled;
        ParticleSystem.MainModule main = _together.main;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = MostTogether;
        main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
        ParticleSystem.EmissionModule emission = _together.emission;
        emission.enabled = false;
        ParticleSystemRenderer drawn = copy.GetComponent<ParticleSystemRenderer>();
        drawn.enabled = true;
        drawn.forceRenderingOff = false;
        copy.SetActive(true);
        _together.Pause(false);
        ModLog.Verbose($"FlameKind.Prepare: {_name}, wind={_facesWind}");
    }

    // what the running flames look like now, each seen from its own place
    private void Read()
    {
        int all = 0;
        for (int i = 0; i < FlameShare.Leaders; i++)
        {
            FarFlame leader = _far[i];
            _seen[i] ??= new ParticleSystem.Particle[MostInOneFlame];
            _counts[i] = leader.Burns ? leader.Particles.GetParticles(_seen[i], MostInOneFlame) : 0;
            all += _counts[i];
            if (_counts[i] > 0)
            {
                Settle(_seen[i], _counts[i], leader);
            }
        }

        if (RuleLog.Due("FlameKind.Read", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FlameKind.Read", RuleLog.DetailSeconds, $"FlameKind.Read: {_name}, {all} particle(s)");
        }
    }

    private static void Settle(ParticleSystem.Particle[] seen, int count, FarFlame leader)
    {
        bool inWorld = leader.Particles.main.simulationSpace == ParticleSystemSimulationSpace.World;
        float size = leader.Size;
        for (int i = 0; i < count; i++)
        {
            // both ways give the way from the flame's place as if the flame had not been turned
            seen[i].position = inWorld
                ? Quaternion.Inverse(leader.Turn) * (seen[i].position - leader.At)
                : seen[i].position * size;
            seen[i].startSize3D *= size;
        }

        if (RuleLog.Due("FlameKind.Settle", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FlameKind.Settle", RuleLog.DetailSeconds, $"FlameKind.Settle: {count} particle(s), " +
                                                                     $"world={inWorld}, size={size:0.00}");
        }
    }

    private int Write(int leader, FarFlame flame, int from)
    {
        int count = _counts[leader];
        if (from + count > _written.Length)
        {
            Array.Resize(ref _written, Mathf.Max(from + count, _written.Length * Units.Twice));
        }

        // the wind blows the same way everywhere, whatever way a torch is turned
        Quaternion turn = _facesWind ? _far[leader].Turn : flame.Turn;
        ParticleSystem.Particle[] seen = _seen[leader];
        for (int i = 0; i < count; i++)
        {
            _written[from + i] = seen[i];
            _written[from + i].position = flame.At + turn * seen[i].position;
        }

        if (RuleLog.Due("FlameKind.Write", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FlameKind.Write", RuleLog.DetailSeconds, $"FlameKind.Write: returns {from + count}");
        }

        return from + count;
    }
}
