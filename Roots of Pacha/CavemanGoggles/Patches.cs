namespace CavemanGoggles;

[Harmony]
public static class Patches
{
    internal static void UpdateScale(Transform transform, float scaleValue)
    {
        if (scaleValue <= 0) return;
        transform.localScale = new Vector3(scaleValue, scaleValue, 1);
    }

    internal static void UpdateMasterCanvasScale()
    {
        if (Plugin.CanvasScalerInstance == null)
        {
            if (CanvasContainer.Instance == null || CanvasContainer.Instance.MainCanvas == null) return;
            Plugin.CanvasScalerInstance = CanvasContainer.Instance.MainCanvas.GetComponent<PixelCanvasScaler>();
        }

        if (Plugin.CanvasScalerInstance != null && Plugin.MasterCanvasScale.Value > 0)
        {
            Plugin.CanvasScalerInstance.ZoomInput = Plugin.MasterCanvasScale.Value;
        }
    }

    private static void OnEnablePatchHelper(Component instance, float scaleValue)
    {
        UpdateMasterCanvasScale();
        UpdateScale(instance.transform, scaleValue);
    }

    // The containers switch on before the game has stored the canvas, so apply saved scales once it has
    [HarmonyPostfix]
    [HarmonyPatch(typeof(CanvasContainer), nameof(CanvasContainer.Awake))]
    public static void CanvasContainer_Awake(CanvasContainer __instance)
    {
        if (__instance.Canvas == null) return;
        UpdateMasterCanvasScale();
        Overlays.ApplySavedScales(__instance.Canvas);
    }

    // The main menu and the map have their own canvases
    [HarmonyPostfix]
    [HarmonyPatch(typeof(MainMenuOverlay), nameof(MainMenuOverlay.Awake))]
    public static void MainMenuOverlay_Awake(MainMenuOverlay __instance)
    {
        Overlays.ApplySavedScales(__instance.transform.root.gameObject);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(MinimapOverlay), nameof(MinimapOverlay.Awake))]
    public static void MinimapOverlay_Awake(MinimapOverlay __instance)
    {
        Overlays.ApplySavedScales(__instance.transform.root.gameObject);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(QuickslotsContainer), nameof(QuickslotsContainer.OnEnable))]
    public static void QuickslotsContainer_OnEnable(ref QuickslotsContainer __instance)
    {
        Plugin.QuickslotsContainerInstance = __instance;
        OnEnablePatchHelper(__instance, Plugin.QuickslotsContainerScale.Value);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(ActionHintsContainer), nameof(ActionHintsContainer.OnEnable))]
    public static void ActionHintsContainer_OnEnable(ref ActionHintsContainer __instance)
    {
        Plugin.ActionHintsContainerInstance = __instance;
        OnEnablePatchHelper(__instance, Plugin.ActionHintsContainerScale.Value);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(ClockContainer), nameof(ClockContainer.OnEnable))]
    public static void ClockContainer_OnEnable(ref ClockContainer __instance)
    {
        Plugin.ClockContainerInstance = __instance;
        OnEnablePatchHelper(__instance, Plugin.ClockContainerScale.Value);
    }
}
