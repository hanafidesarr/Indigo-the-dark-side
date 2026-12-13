using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Penyimpanan flag/status story global yang dapat dipakai lintas script & lintas scene.
/// Contoh penggunaan:
///   GlobalStoryFlags.SetFlag(GlobalStoryFlags.HasTalkedToVillageHead, true);
///   if (GlobalStoryFlags.GetFlag(GlobalStoryFlags.HasTalkedToVillageHead)) { ... }
/// </summary>
public static class GlobalStoryFlags
{
    public const string HasTalkedToVillageHead = "HasTalkedToVillageHead";
    public const string HasTalkedToVillageFarmer = "HasTalkedToVillageFarmer";

    private static readonly Dictionary<string, bool> flags = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

    public static event Action<string, bool> OnFlagChanged;

    public static bool GetFlag(string key)
    {
        if (string.IsNullOrEmpty(key)) return false;
        return flags.TryGetValue(key, out bool val) && val;
    }

    public static void SetFlag(string key, bool value)
    {
        if (string.IsNullOrEmpty(key)) return;
        bool hadPrev = flags.TryGetValue(key, out bool prev);
        flags[key] = value;
        if (!hadPrev || prev != value)
        {
            OnFlagChanged?.Invoke(key, value);
        }
    }

    public static void ClearFlag(string key)
    {
        if (string.IsNullOrEmpty(key)) return;
        if (flags.Remove(key))
        {
            OnFlagChanged?.Invoke(key, false);
        }
    }

    public static void ClearAll()
    {
        flags.Clear();
    }

    public static IReadOnlyDictionary<string, bool> GetAllFlags()
    {
        return flags;
    }
}
