// LightCopy.cs - A model of a place or a room without the parts the game never uses in its copies (STR-24, STR-26).

using System;
using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Loading.Domain;
using SoftReferenceableAssets;
using UnityEngine;
using Object = UnityEngine.Object;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>
///     A model of a place or a room without the parts the game never uses in its copies (STR-24, STR-26). Chests, doors
///     and creatures of a village are objects of their own; the game switches them off in the model before every copy,
///     and the copies carry them along for ever.
/// </summary>
internal sealed class LightCopy
{
    private readonly List<(Transform From, Transform To)> _pairs = new();
    private readonly SoftReference<GameObject> _source;
    private GameObject _model;

    /// <param name="source">The game's own model. It stays loaded as long as this one is used.</param>
    /// <param name="holder">An inactive object: nothing below it wakes up.</param>
    /// <param name="bare">Only the connections of a room, for one that is thrown away in the same moment.</param>
    internal LightCopy(SoftReference<GameObject> source, Transform holder, bool bare)
    {
        _source = source;
        _source.Load();
        List<Transform> parts = Tree(_source.Asset.transform);
        var unused = new HashSet<GameObject>(Utils.GetEnabledComponentsInChildren<ZNetView>(_source.Asset)
            .Select(view => view.gameObject));
        _model = Object.Instantiate(_source.Asset, holder);
        _model.name = _source.Asset.name;
        List<Transform> own = Tree(_model.transform);
        var numbers = Enumerable.Range(0, own.Count).ToDictionary(i => own[i]);
        int[] above = own.Select((one, i) => i == 0 ? CopyParts.Top : numbers[one.parent]).ToArray();
        bool[] keep = bare
            ? CopyParts.OnlyWanted(above, Numbers(own, one => one.TryGetComponent(out RoomConnection _)))
            : CopyParts.WithoutUnused(above, Numbers(parts, one => unused.Contains(one.gameObject)),
                PartLinks.Of(own, numbers));
        Prune(parts, own, above, keep);
        ModLog.Verbose($"LightCopy: {_model.name}, bare={bare}, {_pairs.Count} of {own.Count} part(s) stay");
    }

    /// <summary>Is it still the model of the game's own one?</summary>
    internal bool IsValid => _model != null && _source.Asset != null && _pairs[0].From != null;

    /// <summary>Parts that stay, of so many.</summary>
    internal int Parts => _pairs.Count;

    /// <summary>
    ///     A copy at this place. The game has just set up its own model for this copy: which parts are there by chance,
    ///     and where the inside of a dungeon is. All of that is taken over.
    /// </summary>
    internal GameObject Make(Vector3 at, Quaternion turned, Transform parent)
    {
        foreach ((Transform from, Transform to) in _pairs)
        {
            if (to.gameObject.activeSelf != from.gameObject.activeSelf)
            {
                to.gameObject.SetActive(from.gameObject.activeSelf);
            }

            to.localPosition = from.localPosition;
            to.localRotation = from.localRotation;
        }

        GameObject copy = Object.Instantiate(_model, at, turned, parent);
        copy.HoldReferenceTo(_source);
        return RuleLog.Decision("LightCopy.Make", copy);
    }

    internal void Forget()
    {
        ModLog.Verbose($"LightCopy.Forget: {_pairs.Count} part(s)");
        if (_model != null)
        {
            Object.Destroy(_model);
            _model = null;
            _source.Release();
        }

        _pairs.Clear();
    }

    // the same order for a model and its copy
    private static List<Transform> Tree(Transform root)
    {
        return RuleLog.Decision("LightCopy.Tree", root.GetComponentsInChildren<Transform>(true).ToList());
    }

    private static HashSet<int> Numbers(IReadOnlyList<Transform> parts, Func<Transform, bool> counts)
    {
        var numbers = new HashSet<int>(Enumerable.Range(0, parts.Count).Where(i => counts(parts[i])));
        return RuleLog.Decision("LightCopy.Numbers", numbers);
    }

    private void Prune(IReadOnlyList<Transform> parts, IReadOnlyList<Transform> own, IReadOnlyList<int> above,
        IReadOnlyList<bool> keep)
    {
        for (int i = 0; i < own.Count; i++)
        {
            if (keep[i])
            {
                _pairs.Add((parts[i], own[i]));
            }
            else if (keep[above[i]])
            {
                // what hangs below it goes with it
                Object.DestroyImmediate(own[i].gameObject);
            }
            else
            {
                // gone already
            }
        }

        ModLog.Verbose($"LightCopy.Prune: {_pairs.Count} of {own.Count} stay");
    }
}
