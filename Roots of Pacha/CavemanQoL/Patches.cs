using System.Reflection.Emit;
using System.Runtime.CompilerServices;

namespace CavemanQoL;

[Harmony]
public static class Patches
{
    private const int MinimumCookingDurationMs = 100;
    private const int ThirdActionId = 81;
    private const string ThirdButtonName = "CavemanQoL_ButtonThree";

    // The day length picked in the game's own options
    private static int _gameDayLength;

    // --- 01. Time ---

    [HarmonyTranspiler]
    [HarmonyPatch(typeof(Session), nameof(Session.SetDayAndTimeLocal))]
    public static IEnumerable<CodeInstruction> Session_SetDayAndTimeLocal(IEnumerable<CodeInstruction> instructions)
    {
        var getDayLength = AccessTools.Method(typeof(DayLengthSetting), nameof(DayLengthSetting.IDToDuration));
        foreach (var instruction in instructions)
        {
            yield return instruction;
            if (instruction.Calls(getDayLength))
            {
                yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Patches), nameof(ScaleDayLength)));
            }
        }
    }

    private static int ScaleDayLength(int dayLength)
    {
        _gameDayLength = dayLength;
        return (int)(dayLength * Plugin.DayLengthMultiplier.Value);
    }

    // Keeps the clock at the same time of day when the length changes
    internal static void UpdateDayLength()
    {
        var session = Session.Instance;
        if (session == null || _gameDayLength == 0) return;

        var time = session.DayTime.Value;
        session.DayCycleTime.Value = ScaleDayLength(_gameDayLength);
        session.HourDurationInGame.Value = session.DayCycleTime.Value / session.DayLength;
        session.OffsetTime = session.OffsetToBeAtTime(time);
    }

    // --- 02. Stamina & Tools ---

    [HarmonyPostfix]
    [HarmonyPatch(typeof(ToolItem), nameof(ToolItem.StaminaUsed))]
    public static void ToolItem_StaminaUsed(ref float __result)
    {
        __result *= Plugin.ToolStaminaCostMultiplier.Value;
    }

    [HarmonyTranspiler]
    [HarmonyPatch(typeof(ToolItem), nameof(ToolItem.CanUse))]
    public static IEnumerable<CodeInstruction> ToolItem_CanUse(IEnumerable<CodeInstruction> instructions)
    {
        var staminaUsed = AccessTools.Field(typeof(ToolItem), nameof(ToolItem.staminaUsed));
        foreach (var instruction in instructions)
        {
            yield return instruction;
            if (instruction.LoadsField(staminaUsed))
            {
                yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Patches), nameof(ScaleToolStamina)));
            }
        }
    }

    private static float ScaleToolStamina(float stamina)
    {
        return stamina * Plugin.ToolStaminaCostMultiplier.Value;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(PlayerStats), nameof(PlayerStats.MaxStaminaRecovery), MethodType.Getter)]
    public static void PlayerStats_MaxStaminaRecovery(ref int __result)
    {
        __result = (int)(__result * Plugin.StaminaRecoveryMultiplier.Value);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(WaterToolItem), nameof(WaterToolItem.MaxLevel), MethodType.Getter)]
    public static void WaterToolItem_MaxLevel(ref byte __result)
    {
        __result = (byte)Math.Min(255, (int)(__result * Plugin.WaterCanCapacityMultiplier.Value));
    }

    // --- 03. Farming & Animals ---

    [HarmonyPostfix]
    [HarmonyPatch(typeof(PlantEntity), nameof(PlantEntity.CurrentSpeedModifier), MethodType.Getter)]
    public static void PlantEntity_CurrentSpeedModifier(PlantEntity __instance, ref float __result)
    {
        if (!__instance.WildInWilderness)
        {
            // Plants grow by 1 plus this each day
            __result = (1f + __result) * Plugin.CropGrowthSpeedMultiplier.Value - 1f;
        }
    }

    // Regrowing crops are only ripe on the exact day, so don't let them grow past it
    [HarmonyPostfix]
    [HarmonyPatch(typeof(PlantEntity), nameof(PlantEntity.NextDay))]
    public static void PlantEntity_NextDay(PlantEntity __instance, StateChange stateChange)
    {
        if (!__instance.IsRepeating || stateChange.Entities.Count == 0) return;

        if (stateChange.Entities[stateChange.Entities.Count - 1] is PlantData data && data.ID == __instance.Entity.ID && data.Stage > __instance.Plant.RepeatsEvery)
        {
            data.Stage = __instance.Plant.RepeatsEvery;
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(PlantEntity), nameof(PlantEntity.DaysToHarvest), MethodType.Getter)]
    public static void PlantEntity_DaysToHarvest(PlantEntity __instance, ref int __result)
    {
        if (__instance.IsRepeating)
        {
            __result = Mathf.CeilToInt((__instance.Plant.RepeatsEvery - __instance.Age) / Plugin.CropGrowthSpeedMultiplier.Value);
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(Animal), nameof(Animal.GestationDays), MethodType.Getter)]
    public static void Animal_GestationDays(ref int __result)
    {
        if (Plugin.AnimalGestationSpeedMultiplier.Value > 1f)
        {
            __result = Math.Max(1, (int)(__result / Plugin.AnimalGestationSpeedMultiplier.Value));
        }
    }

    // --- 04. Crafting & Processing ---

    [HarmonyPostfix]
    [HarmonyPatch(typeof(AutoProducerConvertFromTo), nameof(AutoProducerConvertFromTo.Time), MethodType.Getter)]
    public static void AutoProducerConvertFromTo_Time(ref float __result)
    {
        if (Plugin.ProcessingSpeedMultiplier.Value > 1f)
        {
            __result /= Plugin.ProcessingSpeedMultiplier.Value;
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(CookingOvenController), nameof(CookingOvenController.CookingTime), MethodType.Getter)]
    public static void CookingOvenController_CookingTime(ref int __result)
    {
        __result = ScaleCookingDuration(__result);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(CookingFirePitController), nameof(CookingFirePitController.CookingTime), MethodType.Getter)]
    public static void CookingFirePitController_CookingTime(ref int __result)
    {
        __result = ScaleCookingDuration(__result);
    }

    [Harmony]
    private static class GrindAndCutDelays
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AsyncBody(AccessTools.Method(typeof(CookingGrinderController), nameof(CookingGrinderController.ExecuteStep)));
            yield return AsyncBody(AccessTools.Method(typeof(CookingCuttingController), nameof(CookingCuttingController.ExecuteStep)));
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            foreach (var instruction in instructions)
            {
                yield return instruction;
                // Grinding takes 2600ms, cutting 2200ms
                if (instruction.LoadsConstant(2600) || instruction.LoadsConstant(2200))
                {
                    yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Patches), nameof(ScaleCookingDuration)));
                }
            }
        }
    }

    // --- 05. Dialogue ---

    [Harmony]
    private static class DialogueTextSpeed
    {
        private static MethodBase TargetMethod()
        {
            return AsyncBody(AccessTools.Method(typeof(DialogueOverlayTextController), nameof(DialogueOverlayTextController.TypeSentence)));
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var charactersPerMinute = AccessTools.Field(typeof(DialogueOverlayTextController), nameof(DialogueOverlayTextController.charactersPerMinute));
            foreach (var instruction in instructions)
            {
                yield return instruction;
                if (instruction.LoadsField(charactersPerMinute))
                {
                    yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(DialogueTextSpeed), nameof(Scale)));
                }
            }
        }

        private static int Scale(int charactersPerMinute)
        {
            return (int)(charactersPerMinute * Plugin.DialogueTextSpeedMultiplier.Value);
        }
    }

    // Skipping these would lose a race, a choice or a reward
    private static readonly string[] UnskippableScenes = { "Jelrod10Flowers", "RiteOfPassageYear1", "GlyptodonFamilyChallenge", "BearEscapeRoomChallenge" };

    [HarmonyPostfix]
    [HarmonyPatch(typeof(CutsceneStep), nameof(CutsceneStep.CanSkip), MethodType.Getter)]
    public static void CutsceneStep_CanSkip(CutsceneStep __instance, ref bool __result)
    {
        if (Plugin.AlwaysAllowCutsceneSkip.Value && Array.IndexOf(UnskippableScenes, __instance.gameObject.scene.name) < 0)
        {
            __result = true;
        }
    }

    // Async methods keep their real code in a generated MoveNext
    private static MethodBase AsyncBody(MethodInfo method)
    {
        var stateMachine = method.GetCustomAttribute<AsyncStateMachineAttribute>().StateMachineType;
        return AccessTools.Method(stateMachine, nameof(IAsyncStateMachine.MoveNext));
    }

    // --- Bug Fix: Animal sort menu routes "Status" to SortByShed ---

    [HarmonyPostfix]
    [HarmonyPatch(typeof(AnimalSubcategoryContent), nameof(AnimalSubcategoryContent.DoInitialize))]
    public static void AnimalSubcategoryContent_DoInitialize(AnimalSubcategoryContent __instance)
    {
        __instance.SortOptions.Add(new OptionsItemData(5)
        {
            Label = __instance.SortByShedLabel
        });
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(AnimalSubcategoryContent), nameof(AnimalSubcategoryContent.Sort))]
    public static bool AnimalSubcategoryContent_Sort(AnimalSubcategoryContent __instance, int sortType, ref IEnumerable<IAnimalEntityOrOffspring> __result)
    {
        switch (sortType)
        {
            case 4:
                __result = __instance.SortByStatus();
                return false;
            case 5:
                __result = __instance.SortByShed();
                return false;
            default:
                return true;
        }
    }

    // --- Bug Fix: Missing third action button in request/smoke signal details ---

    [HarmonyPostfix]
    [HarmonyPatch(typeof(RequestDetailContainer), nameof(RequestDetailContainer.ChangeSelectedMessage))]
    public static void RequestDetailContainer_ChangeSelectedMessage(RequestDetailContainer __instance)
    {
        var actions = BuildRequestActions(__instance);
        HandleThirdButton(__instance, actions, __instance.ButtonOne, __instance.ButtonTwo, __instance.ButtonsContainer);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(RequestDetailContainer), nameof(RequestDetailContainer.DoActivate))]
    public static void RequestDetailContainer_DoActivate(RequestDetailContainer __instance)
    {
        RegisterThirdButton(__instance, __instance.ButtonsContainer);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(RequestDetailContainer), nameof(RequestDetailContainer.DoDeactivate))]
    public static void RequestDetailContainer_DoDeactivate(RequestDetailContainer __instance)
    {
        DeregisterThirdButton(__instance, __instance.ButtonsContainer);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(RequestDetailContainer), nameof(RequestDetailContainer.OnRefreshActions))]
    public static void RequestDetailContainer_OnRefreshActions(RequestDetailContainer __instance, List<ActionEntry> actions)
    {
        CollectThirdButtonActions(__instance.ButtonsContainer, actions);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(SmokeSignalMessageDetailContainer), nameof(SmokeSignalMessageDetailContainer.ChangeSelectedMessage))]
    public static void SmokeSignalMessageDetailContainer_ChangeSelectedMessage(SmokeSignalMessageDetailContainer __instance)
    {
        var actions = BuildSmokeSignalActions(__instance);
        HandleThirdButton(__instance, actions, __instance.ButtonOne, __instance.ButtonTwo, __instance.ButtonsContainer);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(SmokeSignalMessageDetailContainer), nameof(SmokeSignalMessageDetailContainer.DoActivate))]
    public static void SmokeSignalMessageDetailContainer_DoActivate(SmokeSignalMessageDetailContainer __instance)
    {
        RegisterThirdButton(__instance, __instance.ButtonsContainer);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(SmokeSignalMessageDetailContainer), nameof(SmokeSignalMessageDetailContainer.DoDeactivate))]
    public static void SmokeSignalMessageDetailContainer_DoDeactivate(SmokeSignalMessageDetailContainer __instance)
    {
        DeregisterThirdButton(__instance, __instance.ButtonsContainer);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(SmokeSignalMessageDetailContainer), nameof(SmokeSignalMessageDetailContainer.OnRefreshActions))]
    public static void SmokeSignalMessageDetailContainer_OnRefreshActions(SmokeSignalMessageDetailContainer __instance, List<ActionEntry> actions)
    {
        CollectThirdButtonActions(__instance.ButtonsContainer, actions);
    }

    private static List<(string label, HoverableElement.ExecuteDelegate handler)> BuildRequestActions(RequestDetailContainer c)
    {
        var list = new List<(string, HoverableElement.ExecuteDelegate)>();
        if (c.NPC != null && !c.SelectedRequest.Quest.DontShowLocateNPC && !c.InMultiplayerCutscene)
            list.Add((c.HighlightNPCLocale, c.HighlightNPCInMap));
        if (c.GetIdeaForQuest(c.SelectedRequest) != null)
            list.Add((c.ViewIdeaLocale, c.GoToIdea));
        if (c.SelectedRequest.Quest.Pins != null && c.SelectedRequest.Quest.Pins.Length != 0 && !c.InMultiplayerCutscene)
            list.Add((c.HighlightPinsInMapLocale(c.SelectedRequest.Quest.Pins.Length), c.HighlightPinsInMap));
        return list;
    }

    private static List<(string label, HoverableElement.ExecuteDelegate handler)> BuildSmokeSignalActions(SmokeSignalMessageDetailContainer c)
    {
        var list = new List<(string, HoverableElement.ExecuteDelegate)>();
        if (c.NPC != null && !c.SelectedMessage.Quest.DontShowLocateNPC && !c.InMultiplayerCutscene)
            list.Add((c.HighlightNPCLocale, c.HighlightNPCInMap));
        if (c.GetIdeaForQuest(c.SelectedMessage) != null)
            list.Add((c.ViewIdeaLocale, c.GoToIdea));
        if (c.SelectedMessage.Pins != null && c.SelectedMessage.Pins.Count > 0 && !c.InMultiplayerCutscene)
            list.Add((c.HighlightPinsInMapLocale(c.SelectedMessage.Pins.Count), c.HighlightPinsInMap));
        return list;
    }

    private static int ScaleCookingDuration(int durationMs)
    {
        if (Plugin.CookingSpeedMultiplier.Value <= 1f)
        {
            return durationMs;
        }

        return Math.Max(MinimumCookingDurationMs, (int)(durationMs / Plugin.CookingSpeedMultiplier.Value));
    }

    private static void HandleThirdButton(
        Container container,
        List<(string label, HoverableElement.ExecuteDelegate handler)> actions,
        ActionButtonElement buttonOne,
        ActionButtonElement buttonTwo,
        RectTransform buttonsContainer)
    {
        var buttonThree = GetOrCreateThirdButton(buttonTwo, buttonsContainer);

        if (actions.Count <= 2)
        {
            DisableThirdButton(container, buttonThree);
            return;
        }

        buttonThree.gameObject.SetActive(true);
        buttonThree.SetData(actions[2].label, actions[2].label, ThirdActionId, actions[2].handler);
        buttonThree.SetEnabled(true);
        RegisterThirdButton(container, buttonsContainer);
        RelayoutButtons(buttonsContainer, buttonOne, buttonTwo, buttonThree);

        if (container.Active && !container.Deactivating)
        {
            container.RefreshActions();
        }
    }

    private static ActionButtonElement GetOrCreateThirdButton(ActionButtonElement buttonTwo, RectTransform buttonsContainer)
    {
        var buttonThree = GetThirdButton(buttonsContainer);
        if (buttonThree != null)
        {
            return buttonThree;
        }

        var cloned = UnityEngine.Object.Instantiate(buttonTwo.gameObject, buttonsContainer);
        cloned.name = ThirdButtonName;
        return cloned.GetComponent<ActionButtonElement>();
    }

    private static ActionButtonElement GetThirdButton(RectTransform buttonsContainer)
    {
        var buttonThreeTransform = buttonsContainer.Find(ThirdButtonName);
        return buttonThreeTransform != null ? buttonThreeTransform.GetComponent<ActionButtonElement>() : null;
    }

    private static void RegisterThirdButton(Container container, RectTransform buttonsContainer)
    {
        var buttonThree = GetThirdButton(buttonsContainer);
        if (buttonThree == null || !buttonThree.IsEnabled)
        {
            return;
        }

        container.DeregisterChildHoverable(buttonThree);
        container.RegisterChildHoverable(buttonThree);
    }

    private static void DeregisterThirdButton(Container container, RectTransform buttonsContainer)
    {
        var buttonThree = GetThirdButton(buttonsContainer);
        if (buttonThree == null)
        {
            return;
        }

        container.DeregisterChildHoverable(buttonThree);
    }

    private static void DisableThirdButton(Container container, ActionButtonElement buttonThree)
    {
        if (buttonThree == null)
        {
            return;
        }

        container.DeregisterChildHoverable(buttonThree);
        buttonThree.gameObject.SetActive(false);
        buttonThree.SetEnabled(false);

        if (container.Active && !container.Deactivating)
        {
            container.RefreshActions();
        }
    }

    private static void CollectThirdButtonActions(RectTransform buttonsContainer, List<ActionEntry> actions)
    {
        var buttonThree = GetThirdButton(buttonsContainer);
        if (buttonThree == null || !buttonThree.IsEnabled)
        {
            return;
        }

        buttonThree.CollectActions(actions);
    }

    private static void RelayoutButtons(
        RectTransform buttonsContainer,
        ActionButtonElement buttonOne,
        ActionButtonElement buttonTwo,
        ActionButtonElement buttonThree)
    {
        var hasVisibleButtons = buttonOne.IsEnabled || buttonTwo.IsEnabled || buttonThree.IsEnabled;
        buttonsContainer.gameObject.SetActive(hasVisibleButtons);
        if (!hasVisibleButtons)
        {
            return;
        }

        var xPos = 0;
        StackButton(buttonOne, ref xPos);
        StackButton(buttonTwo, ref xPos);
        StackButton(buttonThree, ref xPos);
        buttonsContainer.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, xPos);
        buttonsContainer.CenterOnParentRect(vertical: false);
    }

    private static void StackButton(ActionButtonElement button, ref int xPos)
    {
        if (!button.IsEnabled)
        {
            return;
        }

        if (xPos > 0)
        {
            xPos += 8;
        }

        button.GetComponent<RectTransform>().StackHorizontal(ref xPos);
    }
}
