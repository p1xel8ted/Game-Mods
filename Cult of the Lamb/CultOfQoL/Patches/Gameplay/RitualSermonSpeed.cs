using CultOfQoL.Core;

namespace CultOfQoL.Patches.Gameplay;

[Harmony]
[HarmonyWrapSafe]
public static class RitualSermonSpeed
{
    internal static bool RitualRunning { get; set; }

    private static bool _owned;
    private static float _lastWritten;
    private static float _restoreScale = 1f;

    private static float SpeedMultiplier => ConfigCache.GetCachedValue(
        ConfigCache.Keys.RitualSermonSpeedMultiplier,
        () => Plugin.RitualSermonSpeedMultiplier.Value);

    [HarmonyPrefix]
    [HarmonyPatch(typeof(Interaction_TempleAltar), nameof(Interaction_TempleAltar.DoRitual))] // rituals
    [HarmonyPatch(typeof(SermonController), nameof(SermonController.Play))] // sermons
    private static void Interaction_TempleAltar_Do()
    {
        if (Plugin.FastRitualSermons.Value)
        {
            RitualRunning = true;
        }
    }

    [HarmonyPrefix]
    [HarmonyPriority(1)]
    [HarmonyPatch(typeof(Interaction_TempleAltar), nameof(Interaction_TempleAltar.OpenPlayerUpgradeRoutine))]
    [HarmonyPatch(typeof(Interaction_TempleAltar), nameof(Interaction_TempleAltar.OpenPlayerUpgradeMenu))]
    private static void Interaction_TempleAltar_OpenPlayerUpgradeMenu()
    {
        RitualRunning = false;
        Release();
    }


    [HarmonyPostfix]
    [HarmonyPatch(typeof(Follower), nameof(Follower.UseUnscaledTime), MethodType.Getter)]
    private static void Follower_UseUnscaledTime_Get(ref bool __result)
    {
        if (!RitualRunning) return;
        __result = false;
    }


    [HarmonyPrefix]
    [HarmonyPatch(typeof(Follower), nameof(Follower.UseUnscaledTime), MethodType.Setter)]
    private static void Follower_UseUnscaledTime_Set(ref bool value)
    {
        if (!RitualRunning) return;
        value = false;
    }


    [HarmonyPrefix]
    [HarmonyPatch(typeof(Interaction_TempleAltar), nameof(Interaction_TempleAltar.RitualOnEnd))]
    [HarmonyPatch(typeof(Interaction_TempleAltar), nameof(Interaction_TempleAltar.DoCancel))]
    [HarmonyPatch(typeof(Interaction_TempleAltar), nameof(Interaction_TempleAltar.Close))]
    [HarmonyPatch(typeof(Interaction_TempleAltar), nameof(Interaction_TempleAltar.CloseAndSpeak))]
    private static void Interaction_TempleAltar_End()
    {
        RitualRunning = false;
        Release();
    }

    /// <summary>
    /// Preventative fix: Forces visual effects to reset when fast rituals end.
    /// Some users reported chromatic aberration getting "stuck" after resurrection ritual
    /// with fast rituals enabled. This ensures effects are always reset to defaults.
    /// </summary>
    [HarmonyPostfix]
    [HarmonyPatch(typeof(Interaction_TempleAltar), nameof(Interaction_TempleAltar.RitualOnEnd))]
    [HarmonyPatch(typeof(Interaction_TempleAltar), nameof(Interaction_TempleAltar.DoCancel))]
    [HarmonyPatch(typeof(Interaction_TempleAltar), nameof(Interaction_TempleAltar.Close))]
    [HarmonyPatch(typeof(Interaction_TempleAltar), nameof(Interaction_TempleAltar.CloseAndSpeak))]
    private static void Interaction_TempleAltar_End_ResetVisualEffects()
    {
        if (!Plugin.FastRitualSermons.Value) return;

        // Preventative: Force reset chromatic aberration to default value
        if (BiomeConstants.Instance != null && BiomeConstants.Instance.chromaticAbberration != null)
        {
            BiomeConstants.Instance.chromaticAbberration.intensity.value = BiomeConstants.Instance.ChromaticAberrationDefaultValue;
        }
    }


    [HarmonyPostfix]
    [HarmonyPatch(typeof(GameManager), nameof(GameManager.Update))]
    private static void GameManager_Update()
    {
        if (RitualRunning && Plugin.FastRitualSermons.Value && !MenuOpen())
        {
            Apply();
        }
        else
        {
            Release();
        }
    }

    // Menus normally pause the game, so rituals play at normal speed while one is open.
    private static bool MenuOpen()
    {
        if (UIMenuBase.ActiveMenus.Count > 0) return true;

        var uiManager = MonoSingleton<UIManager>.Instance;
        return uiManager && uiManager._currentInstance;
    }

    private static void Apply()
    {
        if (!_owned)
        {
            // Remember the speed from before the ritual so it can be put back. Never put back a paused game.
            _restoreScale = Time.timeScale > 0 ? Time.timeScale : 1f;
            _owned = true;
        }

        var multiplier = SpeedMultiplier;
        GameManager.SetTimeScale(multiplier);
        _lastWritten = multiplier;
    }

    // Undo the ritual speed-up, unless the game has already set its own speed (like a menu pausing it).
    internal static void Release()
    {
        if (!_owned) return;

        if (Mathf.Approximately(Time.timeScale, _lastWritten))
        {
            GameManager.SetTimeScale(_restoreScale);
        }

        _owned = false;
    }
}