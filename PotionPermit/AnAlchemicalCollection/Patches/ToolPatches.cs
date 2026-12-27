namespace AnAlchemicalCollection;

[HarmonyPatch]
[SuppressMessage("ReSharper", "InconsistentNaming")]
public static class ToolPatches
{
    private static List<ToolsData> ToolsDataList { get; set; }
    private static ToolsHUDUI ToolsHud { get; set; }
    private static int StaminaUsageCounter { get; set; }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(CharacterStatus), nameof(CharacterStatus.SetStatus))]
    public static void CharacterStatus_SetStatus(CharacterType charType)
    {
        if (!Plugin.HalveToolStaminaUsage.Value || charType != CharacterType.PLAYER) return;

        StaminaUsageCounter = 0;
        Plugin.L("ResetStatus Called. Resetting _hitCounter to 0.", true);
    }


    private static void SetTool(WeaponTypeEnum type)
    {
        var tool = ToolsDataList.Find(a => a.WeaponType == type);
        if (tool == null) return;
        PlayerCharacter.Instance.SetSelectedTools(tool);
        ToolsHud.toolIcon.SetSprite(tool.IconName);
        ToolsHud.ToolsHUDUpdate();
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(CharacterCollider), nameof(CharacterCollider.OnTriggerEnter2D))]
    public static void CharacterCollider_OnTriggerEnter2D(Collider2D col)
    {
        if (!Plugin.AutoChangeTool.Value) return;

        var resource = col.gameObject.GetComponent<ResourcesObject>();
        if (resource == null) return;

        switch (resource.SelectedResourcesType)
        {
            case ResourcesType.PLANT:
                SetTool(WeaponTypeEnum.SICKLE);
                break;
            case ResourcesType.TREE:
                SetTool(WeaponTypeEnum.AXE);
                break;
            case ResourcesType.ROCK:
                SetTool(WeaponTypeEnum.HAMMER);
                break;
        }
    }

    [HarmonyTranspiler]
    [HarmonyPatch(typeof(ResourcesObject), nameof(ResourcesObject.HitAndApplyDamage))]
    public static IEnumerable<CodeInstruction> ResourcesObject_HitAndApplyDamage(IEnumerable<CodeInstruction> instructions)
    {
        var level = AccessTools.Field(typeof(ResourcesData), nameof(ResourcesData.level));
        foreach (var instruction in instructions)
        {
            yield return instruction;
            if (instruction.LoadsField(level))
            {
                yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(ToolPatches), nameof(GetResourceLevel)));
            }
        }
    }

    private static int GetResourceLevel(int level)
    {
        return Plugin.RemoveToolLevelPenalty.Value ? 0 : level;
    }


    [HarmonyPostfix]
    [HarmonyPatch(typeof(ToolsHUDUI), nameof(ToolsHUDUI.Init))]
    public static void ToolsHUDUI_Init(ref ToolsHUDUI __instance)
    {
        ToolsDataList = __instance.toolsDataList;
        ToolsHud = __instance;
    }

    //half energy use if greater than 1
    [HarmonyPrefix]
    [HarmonyPatch(typeof(CharacterStatus), nameof(CharacterStatus.UseTools))]
    public static bool CharacterStatus_UseTools_Prefix(ref CharacterStatus __instance)
    {
        return !Plugin.HalveToolStaminaUsage.Value;
    }
    
    [HarmonyPostfix]
    [HarmonyPatch(typeof(CharacterStatus), nameof(CharacterStatus.UseTools))]
    public static void CharacterStatus_UseTools_Postfix(ref CharacterStatus __instance)
    {
        if (!Plugin.HalveToolStaminaUsage.Value) return;
        StaminaUsageCounter++;
        if (StaminaUsageCounter != 2) return;
        StaminaUsageCounter = 0;
        Plugin.L($"Take Energy! Counter: {StaminaUsageCounter}");
        var staminaLoss = -__instance.GetStatusTools().Stamina;
        var newStamina = __instance.currentstatus.Stamina + staminaLoss;
        
        if (newStamina > __instance.GetBaseStatus.Stamina)
        {
            var excess = newStamina - __instance.GetBaseStatus.Stamina;
            staminaLoss = staminaLoss < 0 ? staminaLoss + excess : staminaLoss - excess;
            newStamina = __instance.GetBaseStatus.Stamina;
        }
        
        __instance.currentstatus.Stamina = newStamina;
        __instance.player.EnergySpeed = 100f;
        if (__instance.GetStaminaPercent <= 20f)
        {
            UIManager.TUTORIAL_UI.Call(TutorialID.STAMINA_SYSTEM);
        }
        
        if (UIManager.GAME_HUD != null)
        {
            UIManager.GAME_HUD.GetStaminaBarHUD.OnValueChange(staminaLoss);
        }
    }

}