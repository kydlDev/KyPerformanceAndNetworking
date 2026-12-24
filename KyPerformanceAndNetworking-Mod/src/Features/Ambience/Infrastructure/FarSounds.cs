// FarSounds.cs - Sounds that go on and on pause while nobody can hear them (SIM-20).

using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Ambience.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Ambience.Infrastructure;

/// <summary>
///     Sounds that go on and on pause while nobody can hear them, and go on where they were (SIM-20). A base has
///     hundreds of fires, and the game works on the volume, pitch and echo of each one in every frame.
/// </summary>
internal static class FarSounds
{
    // everybody gets a look at least this often, in seconds
    private const float RoundSeconds = 0.5f;
    private const float Silence = 0.001f;
    private const float FullyInTheRoom = 0.999f;

    private static readonly HashSet<ZSFX> Paused = new();
    private static readonly Dictionary<ZSFX, (AudioSource Source, bool Fits)> Sources = new();
    private static int _next;

    /// <summary>Once a frame: a part of all sounds.</summary>
    internal static void Look(float now)
    {
        List<IMonoUpdater> all = ZSFX.Instances;
        AudioListener ear = AudioMan.instance != null ? AudioMan.instance.GetActiveAudioListener() : null;
        int share = ear == null
            ? 0
            : Mathf.Min(all.Count, Mathf.CeilToInt(all.Count * Time.unscaledDeltaTime / RoundSeconds));
        for (int i = 0; i < share; i++)
        {
            _next = _next + 1 < all.Count ? _next + 1 : 0;
            LookAt(all[_next] as ZSFX, ear.transform.position);
        }

        if (RuleLog.Due("FarSounds.Look", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarSounds.Look", RuleLog.DetailSeconds, $"FarSounds.Look: at {now:0}s, {share} of " +
                                                                   $"{all.Count}, {Paused.Count} pause");
        }
    }

    /// <summary>The feature is switched off, or the world ends.</summary>
    internal static void Forget()
    {
        ModLog.Verbose($"FarSounds.Forget: {Paused.Count} pause");
        foreach (ZSFX sound in Paused.Where(sound => sound != null))
        {
            Sources[sound].Source.UnPause();
        }

        Paused.Clear();
        Sources.Clear();
        _next = 0;
    }

    private static void LookAt(ZSFX sound, Vector3 ear)
    {
        (AudioSource source, bool fits) = Known(sound);
        bool paused = Paused.Contains(sound);
        bool pauses = fits && (paused || source.isPlaying) &&
                      HearingRules.Pauses(Vector3.Distance(sound.transform.position, ear), source.maxDistance, paused);
        if (pauses && !paused)
        {
            source.Pause();
            Paused.Add(sound);
        }
        else if (paused && !pauses)
        {
            source.UnPause();
            Paused.Remove(sound);
        }
        else
        {
            // it stays as it is
        }

        AmbienceFeature.Sounds.Counter.Count(pauses);
        if (RuleLog.Due("FarSounds.LookAt", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarSounds.LookAt", RuleLog.DetailSeconds, $"FarSounds.LookAt: {sound.name}, fits={fits}, " +
                                                                     $"paused {paused} -> {pauses}");
        }
    }

    // only one that is really silent at its largest distance; some can be heard everywhere
    private static (AudioSource Source, bool Fits) Known(ZSFX sound)
    {
        if (!Sources.TryGetValue(sound, out (AudioSource Source, bool Fits) known))
        {
            Clean();
            AudioSource source = sound.GetComponent<AudioSource>();
            bool fits = source != null && source.loop && source.spatialBlend >= FullyInTheRoom && EndsSilent(source);
            known = (source, fits);
            Sources[sound] = known;
        }

        if (RuleLog.Due("FarSounds.Known", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarSounds.Known", RuleLog.DetailSeconds, $"FarSounds.Known: {Sources.Count} known, " +
                                                                    $"fits={known.Fits}");
        }

        return known;
    }

    private static bool EndsSilent(AudioSource source)
    {
        bool silent = source.rolloffMode == AudioRolloffMode.Linear ||
                      (source.rolloffMode == AudioRolloffMode.Custom &&
                       source.GetCustomCurve(AudioSourceCurveType.CustomRolloff).Evaluate(1f) <= Silence);
        ModLog.Verbose($"FarSounds.EndsSilent: {source.name}, {source.rolloffMode}, returns {silent}");
        return silent;
    }

    // destroyed ones are still in the list; looked for when a new one comes, and only when many are known
    private static void Clean()
    {
        List<ZSFX> gone = Sources.Count > 2 * ZSFX.Instances.Count + 100
            ? Sources.Keys.Where(sound => sound == null).ToList()
            : new List<ZSFX>();
        gone.ForEach(sound =>
        {
            Sources.Remove(sound);
            Paused.Remove(sound);
        });
        ModLog.Verbose($"FarSounds.Clean: {gone.Count} gone, {Sources.Count} known");
    }
}
