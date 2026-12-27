namespace AnAlchemicalCollection;

[HarmonyPatch]
[SuppressMessage("ReSharper", "InconsistentNaming")]
public static class SkipLogos
{
    [HarmonyPrefix]
    [HarmonyPatch(typeof(MainMenu), nameof(MainMenu.PlayMasshiveLogo))]
    public static bool MainMenu_PlayMasshiveLogo(ref MainMenu __instance)
    {
        //a save is already picked when auto load is running
        if (!Plugin.SkipLogos.Value && __instance.selectedSaveObject == null) return true;
        __instance.PlayMainMenuAnim();
        return false;
    }
}