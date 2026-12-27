namespace AnAlchemicalCollection;

[Harmony]
[SuppressMessage("ReSharper", "InconsistentNaming")]
public static class SleepPatches
{
    private static bool DayTransitionPlaying { get; set; }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NextDayInfo), nameof(NextDayInfo.Call))]
    public static void NextDayInfo_Call()
    {
        DayTransitionPlaying = Plugin.FastSleepTransition.Value;
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(TimeManager), nameof(TimeManager.StartANewDay))]
    public static void TimeManager_StartANewDay()
    {
        DayTransitionPlaying = false;
    }

    //the waits between each step of the day transition
    [HarmonyPrefix]
    [HarmonyPatch(typeof(LeanTween), nameof(LeanTween.value), typeof(float), typeof(float), typeof(float))]
    public static void LeanTween_value(ref float time)
    {
        if (DayTransitionPlaying)
        {
            time *= 0.25f;
        }
    }
}
