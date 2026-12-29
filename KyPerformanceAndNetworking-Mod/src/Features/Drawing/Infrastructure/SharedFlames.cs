// SharedFlames.cs - Far flames of one kind show the picture of a few that run (REN-14).

using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     Far flames of one kind show the picture of a few that run (REN-14). In a base with hundreds of fires the engine
///     moves and draws every flame by itself; here it moves eight of a kind and draws the others in one go. Light,
///     warmth, smoke and fuel stay with every single fire.
/// </summary>
internal static class SharedFlames
{
    private const int PerFrame = 300;
    private const double RoundSeconds = 2d;
    private const float ChooseSeconds = 0.5f, PictureSeconds = 1f / 65f;

    private static readonly AccessTools.FieldRef<List<Piece>> All =
        AccessTools.StaticFieldRefAccess<List<Piece>>(AccessTools.Field(typeof(Piece), "s_allPieces"));

    private static readonly Dictionary<string, FlameKind> Kinds = new();
    private static readonly HashSet<int> Known = new();
    private static readonly TurnPace Pace = new(RoundSeconds, PerFrame);
    private static readonly Plane[] View = new Plane[6];
    private static int _next;
    private static float _nextChoice;
    private static float _nextPicture;

    internal static void Round(float now)
    {
        Camera camera = Utils.GetMainCamera();
        if (camera != null)
        {
            Find();
            if (now >= _nextChoice)
            {
                _nextChoice = now + ChooseSeconds;
                Choose(camera.transform.position);
            }

            // flames that move 60 times a second look the same at 200 pictures
            if (now >= _nextPicture)
            {
                _nextPicture = now + PictureSeconds;
                GeometryUtility.CalculateFrustumPlanes(camera, View);
                foreach (FlameKind kind in Kinds.Values)
                {
                    kind.Draw(View);
                }
            }
        }

        if (RuleLog.Due("SharedFlames.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SharedFlames.Round", RuleLog.DetailSeconds, $"SharedFlames.Round: {Kinds.Count} kind(s), " +
                                                                       $"{Known.Count} fire(s)");
        }
    }

    /// <summary>Every flame is its own again.</summary>
    internal static void Forget()
    {
        ModLog.Verbose($"SharedFlames.Forget: {Kinds.Count} kind(s), {Known.Count} fire(s)");
        foreach (FlameKind kind in Kinds.Values)
        {
            kind.Forget();
        }

        Kinds.Clear();
        Known.Clear();
        _next = 0;
        _nextChoice = 0f;
        _nextPicture = 0f;
    }

    private static void Choose(Vector3 eye)
    {
        int sharing = 0;
        foreach (FlameKind kind in Kinds.Values)
        {
            kind.Choose(eye);
            sharing += kind.Sharing;
        }

        DrawingFeature.FlamesShared.Counter.Count(sharing > 0);
        if (RuleLog.Due("SharedFlames.Choose", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SharedFlames.Choose", RuleLog.DetailSeconds, $"SharedFlames.Choose: {sharing} flame(s) " +
                                                                        $"share");
        }
    }

    private static void Find()
    {
        List<Piece> all = All();
        int turns = Pace.Turns(all.Count, Time.unscaledDeltaTime);
        for (int i = 0; i < turns; i++)
        {
            _next = _next + 1 < all.Count ? _next + 1 : 0;
            Piece piece = all[_next];

            // ships and carts move, and a new piece that is not placed yet has no record
            bool stands = piece.TryGetComponent(out Fireplace _) && piece.TryGetComponent(out ZNetView view) &&
                          view.IsValid() && piece.GetComponentInParent<Rigidbody>() == null;
            if (stands && Known.Add(piece.GetInstanceID()))
            {
                Add(piece);
            }
        }

        if (RuleLog.Due("SharedFlames.Find", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SharedFlames.Find", RuleLog.DetailSeconds, $"SharedFlames.Find: {turns} of {all.Count} " +
                                                                      $"piece(s)");
        }
    }

    private static void Add(Piece piece)
    {
        ParticleSystem[] parts = piece.GetComponentsInChildren<ParticleSystem>(true);
        int added = 0;
        for (int i = 0; i < parts.Length; i++)
        {
            if (FarFlame.CanShare(parts[i], piece.transform))
            {
                // the same part of the same piece with the same material
                string name = $"{Utils.GetPrefabName(piece.gameObject)} {i} " +
                              parts[i].GetComponent<ParticleSystemRenderer>().sharedMaterial.GetInstanceID();
                if (!Kinds.TryGetValue(name, out FlameKind kind))
                {
                    Kinds[name] = kind = new FlameKind(name);
                }

                kind.Add(new FarFlame(parts[i]));
                added++;
            }
        }

        if (RuleLog.Due("SharedFlames.Add", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SharedFlames.Add", RuleLog.DetailSeconds, $"SharedFlames.Add: {piece.name}, {added} of " +
                                                                     $"{parts.Length} part(s)");
        }
    }
}
