// FullTextures.cs - Materials that look for holes in a texture without any are drawn as solid (REN-24).

using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Execution;
using UnityEngine;
using UnityEngine.Rendering;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     Materials that look for holes in a texture without any are drawn as solid (REN-24). The graphics card can then
///     leave out what is hidden before it works on it. One texture after the other is read back from the card and
///     looked through on another core. When a mod gives a material another picture, it is asked again.
/// </summary>
internal static class FullTextures
{
    private const string Holes = "_ALPHATEST_ON";
    private const string Limit = "_Cutoff";
    private const string Colour = "_Color";
    private const int ThingsPerFrame = 10;
    private const int LargestSide = 2048;
    private const float LookSeconds = 5f;
    private static readonly string[] Shaders = { "Custom/Piece", "Standard" };
    private static readonly HashSet<Material> Seen = new();
    private static readonly Queue<GameObject> Things = new();
    private static readonly Queue<Material> Waiting = new();
    private static readonly Dictionary<Material, (Texture Picture, uint Version, int Queue)> Ours = new();
    private static Look _look;
    private static float _next;
    private static bool _listed;

    /// <summary>How many materials were looked at, and how many are drawn as solid now.</summary>
    internal static string Text => $"{Seen.Count} material(s) look for holes, {Ours.Count} have none and are solid";

    internal static void Round(float now)
    {
        if (!_listed && ZNetScene.instance != null)
        {
            _listed = true;
            ZNetScene.instance.m_prefabs.ForEach(Things.Enqueue);
        }

        for (int i = 0; i < ThingsPerFrame && Things.Count > 0; i++)
        {
            Collect(Things.Dequeue());
        }

        Answer();
        if (now >= _next || now < _next - LookSeconds)
        {
            _next = now + LookSeconds;
            CheckOurs();
        }

        if (RuleLog.Due("FullTextures.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FullTextures.Round", RuleLog.DetailSeconds,
                $"FullTextures.Round: {Text}, {Things.Count} thing(s) and {Waiting.Count} material(s) left");
        }
    }

    internal static void Forget()
    {
        ModLog.Info($"FullTextures.Forget: {Text}; all as in the game again");
        Ours.Keys.Where(one => one != null).ToList().ForEach(Undo);
        Ours.Clear();
        Seen.Clear();
        Things.Clear();
        Waiting.Clear();
        _look = null;
        _listed = false;
        PieceMaterials.Forget();
    }

    private static void Collect(GameObject thing)
    {
        int before = Waiting.Count;
        if (thing != null)
        {
            foreach (Material one in thing.GetComponentsInChildren<MeshRenderer>(true)
                         .SelectMany(x => x.sharedMaterials))
            {
                if (one != null && one.IsKeywordEnabled(Holes) && Shaders.Contains(one.shader.name) && Seen.Add(one))
                {
                    Waiting.Enqueue(one);
                }
            }
        }

        if (RuleLog.Due("FullTextures.Collect", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FullTextures.Collect", RuleLog.DetailSeconds,
                $"FullTextures.Collect: {Waiting.Count - before} new material(s)");
        }
    }

    // one texture at a time: the last one is judged, then the next one is asked for
    private static void Answer()
    {
        bool ready = _look is { Done: true };
        if (ready)
        {
            Judge(_look);
            _look = null;
        }

        if (_look == null && Waiting.Count > 0)
        {
            _look = Ask(Waiting.Dequeue());
        }

        if (RuleLog.Due("FullTextures.Answer", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FullTextures.Answer", RuleLog.DetailSeconds, $"FullTextures.Answer: ready={ready}");
        }
    }

    private static Look Ask(Material material)
    {
        Look look = null;
        bool can = material != null && material.mainTexture is Texture2D && SystemInfo.supportsAsyncGPUReadback &&
                   Mathf.Max(material.mainTexture.width, material.mainTexture.height) <= LargestSide;
        if (can)
        {
            Texture picture = material.mainTexture;
            look = new Look(material, picture);
            var copy = RenderTexture.GetTemporary(picture.width, picture.height, 0,
                RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            Graphics.Blit(picture, copy);
            Look asked = look;
            AsyncGPUReadback.Request(copy, 0, TextureFormat.RGBA32, answer => Read(asked, copy, answer));
        }

        return RuleLog.Decision("FullTextures.Ask", look);
    }

    private static void Read(Look look, RenderTexture copy, AsyncGPUReadbackRequest answer)
    {
        RenderTexture.ReleaseTemporary(copy);
        if (answer.hasError)
        {
            look.Tell(0);
        }
        else
        {
            byte[] points = answer.GetData<byte>().ToArray();
            Workers.All.Run(() => look.Tell(SolidRules.Lowest(points)));
        }

        RuleLog.Verbose($"FullTextures.Read: {look}, error={answer.hasError}");
    }

    private static void Judge(Look look)
    {
        Material one = look.Material;
        bool full = one != null && one.mainTexture == look.Picture && one.HasProperty(Limit) &&
                    SolidRules.IsFull(look.Lowest, one.HasProperty(Colour) ? one.GetColor(Colour).a : 1f,
                        one.GetFloat(Limit));
        if (full)
        {
            Ours[one] = (look.Picture, look.Picture.updateCount, one.renderQueue);
            one.DisableKeyword(Holes);
            one.renderQueue = (int)RenderQueue.Geometry;
            PieceMaterials.Forget();
        }

        RuleLog.Verbose($"FullTextures.Judge: {look}, solid={full}");
        FullTexturesFeature.Solid.Counter.Count(full);
    }

    // seasons and packs of textures change the picture of a material while the game runs
    private static void CheckOurs()
    {
        var other = Ours.Where(one => one.Key == null || one.Key.mainTexture != one.Value.Picture ||
                                      one.Value.Picture.updateCount != one.Value.Version)
            .Select(one => one.Key).ToList();
        foreach (Material one in other)
        {
            if (one != null)
            {
                Undo(one);
                Waiting.Enqueue(one);
            }

            Ours.Remove(one);
        }

        if (RuleLog.Due("FullTextures.CheckOurs", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FullTextures.CheckOurs", RuleLog.DetailSeconds,
                $"FullTextures.CheckOurs: {other.Count} with another picture");
        }
    }

    private static void Undo(Material one)
    {
        one.EnableKeyword(Holes);
        one.renderQueue = Ours[one].Queue;
        PieceMaterials.Forget();
        RuleLog.Verbose($"FullTextures.Undo: {one.name}");
    }

    /// <summary>One texture that is being looked through.</summary>
    private sealed class Look
    {
        private volatile bool _done;

        internal Look(Material material, Texture picture)
        {
            Material = material;
            Picture = picture;
            RuleLog.Verbose($"FullTextures.Look: {picture.width} x {picture.height}");
        }

        internal Material Material { get; }

        internal Texture Picture { get; }

        internal byte Lowest { get; private set; }

        internal bool Done => _done;

        // called on another core; the mark is written last
        internal void Tell(byte lowest)
        {
            Lowest = lowest;
            _done = true;
        }

        public override string ToString()
        {
            return $"{(Material == null ? "gone" : Material.name)}, lowest={Lowest}";
        }
    }
}
