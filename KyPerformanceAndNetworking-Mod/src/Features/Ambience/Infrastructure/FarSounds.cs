// FarSounds.cs - Sounds that go on and on pause while nobody can hear them (SIM-20).

using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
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

    // the game looks at its equal sounds every 16 frames; so often those that pause are asked whether it wants them
    private const int WakeFrames = 4;

    private static readonly AccessTools.FieldRef<ZSFX, bool> TurnedDown =
        AccessTools.FieldRefAccess<ZSFX, bool>("m_disabledFromConcurrency");

    private static readonly AccessTools.FieldRef<ZSFX, float> LeftVolume =
        AccessTools.FieldRefAccess<ZSFX, float>("m_concurrencyVolumeModifier");

    private static readonly HashSet<ZSFX> Paused = new();
    private static readonly HashSet<ZSFX> Silenced = new();
    private static readonly Dictionary<ZSFX, (AudioSource Source, bool Loops, bool Fits)> Sources = new();
    private static readonly List<ZSFX> Waking = new();
    private static int _next;

    /// <summary>What the game has turned down to nothing rests, unless a test wants the old way.</summary>
    internal static bool SilentRest { get; set; } = true;

    /// <summary>Once a frame: a part of all sounds.</summary>
    internal static void Look(float now)
    {
        List<IMonoUpdater> all = ZSFX.Instances;
        AudioListener ear = AudioMan.instance != null ? AudioMan.instance.GetActiveAudioListener() : null;
        int share = ear == null
            ? 0
            : Mathf.Min(all.Count, Mathf.CeilToInt(all.Count * Time.unscaledDeltaTime / RoundSeconds));
        if (ear != null)
        {
            if (EqualSounds.IsDue(now))
            {
                EqualSounds.Round(Sources.Where(one => one.Value.Loops).Select(one => one.Key), ear.transform.position);
            }

            Wake(ear.transform.position);
        }

        for (int i = 0; i < share; i++)
        {
            _next = _next + 1 < all.Count ? _next + 1 : 0;
            LookAt(all[_next] as ZSFX, ear.transform.position);
        }

        if (RuleLog.Due("FarSounds.Look", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarSounds.Look", RuleLog.DetailSeconds, $"FarSounds.Look: at {now:0}s, {share} of " +
                                                                   $"{all.Count}, {Paused.Count} pause, " +
                                                                   $"{Silenced.Count} of them were silent, " +
                                                                   $"{EqualSounds.Count} too many of a kind");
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
        Silenced.Clear();
        Sources.Clear();
        EqualSounds.Forget();
        _next = 0;
    }

    /// <summary>How many sounds pause now, and why; for the tests.</summary>
    internal static string Text()
    {
        string text = $"{Sources.Count(one => one.Value.Loops)} loops, {Paused.Count} pause, {Silenced.Count} " +
                      $"silent, {EqualSounds.Count} too many";
        ModLog.Verbose($"FarSounds.Text: returns {text}");
        return text;
    }

    // what the game turned down begins again as soon as the game wants it, so its fade in is heard from the start
    private static void Wake(Vector3 ear)
    {
        if (Time.frameCount % WakeFrames == 0)
        {
            Waking.Clear();
            Waking.AddRange(Silenced.Where(sound => sound != null && !TurnedDown(sound)));
            Waking.ForEach(sound => LookAt(sound, ear));
        }

        if (RuleLog.Due("FarSounds.Wake", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarSounds.Wake", RuleLog.DetailSeconds, $"FarSounds.Wake: {Waking.Count} asked again");
        }
    }

    private static void Pause(ZSFX sound, AudioSource source, bool pauses)
    {
        if (pauses)
        {
            source.Pause();
            Paused.Add(sound);
        }
        else
        {
            source.UnPause();
            Paused.Remove(sound);
        }

        if (RuleLog.Due("FarSounds.Pause", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarSounds.Pause", RuleLog.DetailSeconds, $"FarSounds.Pause: {sound.name}, pauses={pauses}");
        }
    }

    private static void Note(ZSFX sound, bool silenced)
    {
        if (silenced)
        {
            Silenced.Add(sound);
        }
        else
        {
            Silenced.Remove(sound);
        }

        if (RuleLog.Due("FarSounds.Note", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarSounds.Note", RuleLog.DetailSeconds, $"FarSounds.Note: {sound.name}, " +
                                                                   $"silenced={silenced}");
        }
    }

    private static bool Runs(AudioSource source, bool loops, bool paused)
    {
        return RuleLog.Decision("FarSounds.Runs", loops && (paused || source.isPlaying));
    }

    private static bool IsFar(ZSFX sound, AudioSource source, Vector3 ear, bool paused)
    {
        float metres = Vector3.Distance(sound.transform.position, ear);
        return RuleLog.Decision("FarSounds.IsFar", HearingRules.Pauses(metres, source.maxDistance, paused));
    }

    private static bool IsSilenced(ZSFX sound, bool loops)
    {
        return RuleLog.Decision("FarSounds.IsSilenced",
            loops && SilentRest && HearingRules.IsSilenced(TurnedDown(sound), LeftVolume(sound)));
    }

    private static void LookAt(ZSFX sound, Vector3 ear)
    {
        (AudioSource source, bool loops, bool fits) = Known(sound);
        bool paused = Paused.Contains(sound) && !source.isPlaying;
        bool silenced = IsSilenced(sound, loops);
        bool far = fits && IsFar(sound, source, ear, paused);
        bool pauses = Runs(source, loops, paused) && (silenced || far || EqualSounds.Has(sound));
        Note(sound, pauses && silenced);
        if (pauses != paused)
        {
            Pause(sound, source, pauses);
        }

        AmbienceFeature.Sounds.Counter.Count(pauses);
        if (RuleLog.Due("FarSounds.LookAt", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarSounds.LookAt", RuleLog.DetailSeconds, $"FarSounds.LookAt: {sound.name}, fits={fits}, " +
                                                                     $"silenced={silenced}, far={far}, paused " +
                                                                     $"{paused} -> {pauses}");
        }
    }

    // only one that is really silent at its largest distance; some can be heard everywhere
    private static (AudioSource Source, bool Loops, bool Fits) Known(ZSFX sound)
    {
        if (!Sources.TryGetValue(sound, out (AudioSource Source, bool Loops, bool Fits) known))
        {
            Clean();
            AudioSource source = sound.GetComponent<AudioSource>();
            bool loops = source != null && source.loop && source.spatialBlend >= FullyInTheRoom;
            known = (source, loops, loops && EndsSilent(source));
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
            Silenced.Remove(sound);
            EqualSounds.Lost(sound);
        });
        ModLog.Verbose($"FarSounds.Clean: {gone.Count} gone, {Sources.Count} known");
    }
}
