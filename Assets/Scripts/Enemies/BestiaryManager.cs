using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tracks which enemy types the player has encountered and killed.
/// Persists data via ISaveable (implemented with a flat dictionary so it can
/// slot into whatever save-system the Core agent provides).
/// </summary>
public class BestiaryManager : MonoBehaviour, ISaveable
{
    // ──────────────────────────────────────────────────────────── Singleton

    public static BestiaryManager Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // ──────────────────────────────────────────────────────────── Data Model

    [Serializable]
    public class BestiaryEntry
    {
        public int  SightCount;
        public int  KillCount;
        public bool IsUnlocked;  // true once sightCount >= 1

        public BestiaryEntry() { }

        public BestiaryEntry(int sightCount, int killCount, bool isUnlocked)
        {
            SightCount  = sightCount;
            KillCount   = killCount;
            IsUnlocked  = isUnlocked;
        }
    }

    private readonly Dictionary<string, BestiaryEntry> entries = new();

    // ──────────────────────────────────────────────────────────── Public API

    /// <summary>
    /// Records that the player has sighted (detected) an enemy of this type.
    /// Unlocks the bestiary entry on first sighting.
    /// </summary>
    public void RegisterSighting(string id)
    {
        if (string.IsNullOrEmpty(id)) return;

        if (!entries.TryGetValue(id, out BestiaryEntry entry))
        {
            entry = new BestiaryEntry();
            entries[id] = entry;
        }

        entry.SightCount++;
        if (!entry.IsUnlocked)
            entry.IsUnlocked = true;
    }

    /// <summary>Records that the player has killed an enemy of this type.</summary>
    public void RegisterKill(string id)
    {
        if (string.IsNullOrEmpty(id)) return;

        if (!entries.TryGetValue(id, out BestiaryEntry entry))
        {
            entry = new BestiaryEntry();
            entries[id] = entry;
        }

        entry.KillCount++;

        // Killing also counts as a sighting if not already registered
        if (!entry.IsUnlocked)
        {
            entry.IsUnlocked = true;
            entry.SightCount++;
        }
    }

    /// <summary>Returns the bestiary entry for <paramref name="id"/>, or null if never encountered.</summary>
    public BestiaryEntry GetEntry(string id)
    {
        entries.TryGetValue(id, out BestiaryEntry entry);
        return entry;
    }

    /// <summary>Returns a read-only snapshot of every entry.</summary>
    public IReadOnlyDictionary<string, BestiaryEntry> GetAllEntries() => entries;

    // ──────────────────────────────────────────────────────────── ISaveable

    public string SaveID => "BestiaryManager";

    public void SaveState(Dictionary<string, object> state)
    {
        var serialized = new Dictionary<string, object>(entries.Count);
        foreach (KeyValuePair<string, BestiaryEntry> kvp in entries)
        {
            serialized[kvp.Key] = new Dictionary<string, object>
            {
                { "sight", kvp.Value.SightCount  },
                { "kills", kvp.Value.KillCount   },
                { "unlocked", kvp.Value.IsUnlocked }
            };
        }
        state["bestiary"] = serialized;
    }

    public void LoadState(Dictionary<string, object> state)
    {
        if (!state.TryGetValue("bestiary", out object raw)) return;
        if (raw is not Dictionary<string, object> serialized) return;

        entries.Clear();
        foreach (KeyValuePair<string, object> kvp in serialized)
        {
            if (kvp.Value is not Dictionary<string, object> d) continue;

            entries[kvp.Key] = new BestiaryEntry
            {
                SightCount = d.TryGetValue("sight",    out object s) ? Convert.ToInt32(s)   : 0,
                KillCount  = d.TryGetValue("kills",    out object k) ? Convert.ToInt32(k)   : 0,
                IsUnlocked = d.TryGetValue("unlocked", out object u) && Convert.ToBoolean(u)
            };
        }
    }
}
