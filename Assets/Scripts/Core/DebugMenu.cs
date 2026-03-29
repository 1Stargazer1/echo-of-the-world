using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Core;

/// <summary>
/// In-game debug overlay (only active in development builds or when ENABLE_DEBUG_MENU is defined).
/// Toggle with F1. Provides quick buttons for common test scenarios.
/// Remove or disable in release builds.
/// </summary>
#if UNITY_EDITOR || DEVELOPMENT_BUILD || ENABLE_DEBUG_MENU
public class DebugMenu : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject panel;
    [SerializeField] private TextMeshProUGUI statusText;

    [Header("Scene Names")]
    [SerializeField] private string bootScene  = "Scene_Boot";

    private SaveSystem _save;
    private bool _visible;

    private void Start()
    {
        _save = ServiceLocator.Get<SaveSystem>(fallbackToFind: true);
        if (panel) panel.SetActive(false);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.F1))
        {
            _visible = !_visible;
            if (panel) panel.SetActive(_visible);
            if (_visible) RefreshStatus();
        }
    }

    private void RefreshStatus()
    {
        if (statusText == null) return;
        var ph  = ServiceLocator.Get<Player.PlayerHealth>(fallbackToFind: false);
        var ps  = ServiceLocator.Get<Player.PlayerSoul>(fallbackToFind: false);
        var geo = EchoOfTheWorld.Progression.GeoManager.Instance;
        var ess = Endgame.DreamEssenceManager.Instance;

        statusText.text = $"Masks {ph?.CurrentMasks}/{ph?.MaxMasks}  " +
                          $"Soul {ps?.CurrentSoul}  " +
                          $"Geo {geo?.CurrentGeo}  " +
                          $"Essence {ess?.TotalEssence}  " +
                          $"NG+ {Endgame.NewGamePlusManager.Instance?.CurrentCycle}\n" +
                          $"Scene: {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}";
    }

    // ── Buttons wired up in Inspector ─────────────────────────────────────────

    public void Button_FullHeal()
    {
        var ph = ServiceLocator.Get<Player.PlayerHealth>(fallbackToFind: false);
        ph?.Heal(99);
        RefreshStatus();
    }

    public void Button_AddGeo()
    {
        EchoOfTheWorld.Progression.GeoManager.Instance?.AddGeo(1000);
        RefreshStatus();
    }

    public void Button_AddEssence()
    {
        Endgame.DreamEssenceManager.Instance?.AddEssence(200);
        RefreshStatus();
    }

    public void Button_UnlockAll()
    {
        var ab = ServiceLocator.Get<Progression.AbilityManager>(fallbackToFind: true);
        ab?.UnlockAbility(AbilityType.Dash);
        ab?.UnlockAbility(AbilityType.WallJump);
        ab?.UnlockAbility(AbilityType.DoubleJump);
        ab?.UnlockAbility(AbilityType.Swim);
        ab?.UnlockAbility(AbilityType.NailArts);
        ab?.UnlockAbility(AbilityType.DreamNail);
        Debug.Log("[Debug] All abilities unlocked.");
        RefreshStatus();
    }

    public void Button_SaveGame()
    {
        _save?.SaveGame(0);
        Debug.Log("[Debug] Saved slot 0.");
    }

    public void Button_LoadGame()
    {
        _save?.LoadGame(0);
        Debug.Log("[Debug] Loaded slot 0.");
        RefreshStatus();
    }

    public void Button_ValidateSave()
    {
        bool ok = SaveLoadValidator.RunValidation(_save, 0);
        Debug.Log($"[Debug] Validation: {(ok ? "PASS" : "FAIL")}");
    }

    public void Button_KillPlayer()
    {
        var ph = ServiceLocator.Get<Player.PlayerHealth>(fallbackToFind: false);
        ph?.TakeDamage(new DamageInfo { damage = 9999 });
    }
}
#endif
