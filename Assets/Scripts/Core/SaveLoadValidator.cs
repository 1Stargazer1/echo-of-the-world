using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Core;
using World;
using EchoOfTheWorld.Progression;

/// <summary>
/// Save/load round-trip smoke test. Call from unit test or a debug menu button.
/// Saves the current state, immediately loads it back, and compares key values.
/// </summary>
public static class SaveLoadValidator
{
    public static bool RunValidation(SaveSystem save, int slot = 0)
    {
        if (save == null) { Debug.LogError("[Validator] SaveSystem is null."); return false; }

        bool passed = true;

        // Capture pre-save values
        int  preMasks  = ServiceLocator.Get<Player.PlayerHealth>(fallbackToFind: false)?.CurrentMasks ?? -1;
        int  preSoul   = ServiceLocator.Get<Player.PlayerSoul>(fallbackToFind: false)?.CurrentSoul   ?? -1;
        int  preGeo    = GeoManager.Instance?.CurrentGeo ?? -1;

        // Save
        save.SaveGame(slot);
        Debug.Log($"[Validator] Saved. Masks={preMasks} Soul={preSoul} Geo={preGeo}");

        // Load back immediately
        bool loaded = save.LoadGame(slot);
        if (!loaded) { Debug.LogError("[Validator] LoadGame returned false."); return false; }

        // Compare post-load values
        int  postMasks = ServiceLocator.Get<Player.PlayerHealth>(fallbackToFind: false)?.CurrentMasks ?? -1;
        int  postSoul  = ServiceLocator.Get<Player.PlayerSoul>(fallbackToFind: false)?.CurrentSoul   ?? -1;
        int  postGeo   = GeoManager.Instance?.CurrentGeo ?? -1;

        void Check(string label, int pre, int post)
        {
            if (pre != post)
            {
                Debug.LogError($"[Validator] FAIL {label}: pre={pre} post={post}");
                passed = false;
            }
            else
            {
                Debug.Log($"[Validator] OK   {label}: {pre}");
            }
        }

        Check("Masks", preMasks, postMasks);
        Check("Soul",  preSoul,  postSoul);
        Check("Geo",   preGeo,   postGeo);

        Debug.Log(passed ? "[Validator] Save/Load PASSED." : "[Validator] Save/Load FAILED.");
        return passed;
    }
}
