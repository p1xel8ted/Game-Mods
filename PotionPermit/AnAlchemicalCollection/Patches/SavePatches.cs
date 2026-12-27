namespace AnAlchemicalCollection;

[Harmony]
[SuppressMessage("ReSharper", "InconsistentNaming")]
public static class SavePatches
{
    private static bool ReturningToMainMenu { get; set; }
    public static bool SkipAutoLoad { get; set; }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(MainMenu), nameof(MainMenu.ReturnToMainMenu))]
    public static void MainMenu_ReturnToMainMenu()
    {
        ReturningToMainMenu = true;
    }
    
    [HarmonyPostfix]
    [HarmonyPatch(typeof(MainMenu), nameof(MainMenu.InitChemistCustomUI))]
    public static void MainMenu_InitChemistCustomUI(ref MainMenu __instance)
    {
        if (ReturningToMainMenu) return;

        if (Plugin.AutoLoadSave.Value && !SkipAutoLoad)
        {
            var slot = Plugin.AutoLoadSaveSlot.Value;
            var saveObject = SaveSystemManager.LOAD(slot);
            if (saveObject.Result is {isEmptyData: false})
            {
                __instance.selectedSaveObject = saveObject.Result;
                __instance.selectedSlotIndex = slot;
                var menu = __instance;
                UIManager.TRANSITION.MainMenuLoadingScreen(() => UIManager.TRANSITION.StartCoroutine(LoadWhenMenuIsReady(menu)));
            }
        }

        ReturningToMainMenu = false;
    }

    //the menu shows its button hints when its intro ends, so loading before then leaves them on screen in game
    private static IEnumerator LoadWhenMenuIsReady(MainMenu menu)
    {
        yield return new WaitUntil(() => menu.mainMenuState == MainMenu.MainMenuState.MAIN_MENU);
        menu.LoadGameScene();
    }
}