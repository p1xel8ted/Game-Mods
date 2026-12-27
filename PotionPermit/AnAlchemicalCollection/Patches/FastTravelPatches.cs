namespace AnAlchemicalCollection;

[HarmonyPatch]
[SuppressMessage("ReSharper", "InconsistentNaming")]
public static class FastTravelPatches
{
    private const string McHouse = "MC_HOUSE";
    public static bool DoFastTravel { get; set; }

    [HarmonyPatch(typeof(WorldMapUI), nameof(WorldMapUI.GoToDestination))]
    [HarmonyPrefix]
    public static void WorldMapUI_GoToDestination(ref WorldMapUI __instance)
    {
        if (!DoFastTravel) return;

        DoFastTravel = false;

        var marker = __instance.fastTravelPinList.Find(a => a.GetMarkerID == McHouse);
        if (marker == null) return;

        __instance.currentSelectedPin.Clear();
        __instance.currentSelectedPin.Add(marker);
    }
}