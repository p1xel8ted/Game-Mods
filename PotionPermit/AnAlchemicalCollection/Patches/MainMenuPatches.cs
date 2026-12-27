namespace AnAlchemicalCollection;

[HarmonyPatch]
[SuppressMessage("ReSharper", "InconsistentNaming")]
public static class MainMenuPatches
{
    private const string MainMenu = "MAIN_MENU";

    //auto load waits for the intro, so don't make it sit through the whole thing
    private static bool AutoLoading => UIManager.MAIN_MENU != null && UIManager.MAIN_MENU.onMainMenuAnim && UIManager.MAIN_MENU.selectedSaveObject != null;

    //make menu buttons appear instantly
    [HarmonyPrefix]
    [HarmonyPatch(typeof(LeanTween), nameof(LeanTween.value), typeof(float), typeof(float), typeof(float))]
    public static void LeanTween_value(LeanTween __instance, float from, float to, ref float time)
    {
        if (from == 0f && Mathf.Approximately(to,1f) && Mathf.Approximately(time,3f) && (Plugin.SpeedUpMenuIntro.Value || AutoLoading))
        {
            time = 0f;
        }
    } 
    
    [HarmonyPrefix]
    [HarmonyPatch(typeof(LeanTween), nameof(LeanTween.moveLocalY), typeof(GameObject), typeof(float), typeof(float))]
    public static void LeanTween_moveLocalY(LeanTween __instance, GameObject gameObject, float to, ref float time)
    {
        if (gameObject.name == MainMenu && (Plugin.SpeedUpMenuIntro.Value || AutoLoading))
        {
            time = 0f;
        }
    }
}