namespace AnAlchemicalCollection;

[Harmony]
[SuppressMessage("ReSharper", "InconsistentNaming")]
public static class NpcPatches
{
    [HarmonyPrefix]
    [HarmonyPatch(typeof(NpcInteractionUI), nameof(NpcInteractionUI.Gift))]
    public static void NpcInteractionUI_Gift(ref NpcInteractionUI __instance)
    {
        if (!Plugin.MultipleGiftsPerDay.Value) return;
        __instance.npcData.receiveGift = false;
    }

    [HarmonyTranspiler]
    [HarmonyPatch(typeof(NPCManager), nameof(NPCManager.AddNPCFPPoint))]
    public static IEnumerable<CodeInstruction> NPCManager_AddNPCFPPoint(IEnumerable<CodeInstruction> instructions)
    {
        var talkPoints = AccessTools.Field(typeof(NPCManagerSetting), nameof(NPCManagerSetting.TALK_FP_VALUE));
        var giftPoints = AccessTools.Field(typeof(NPCManagerSetting), nameof(NPCManagerSetting.GIFT_FP_VALUE));
        foreach (var instruction in instructions)
        {
            yield return instruction;
            if (instruction.LoadsField(talkPoints) || instruction.LoadsField(giftPoints))
            {
                yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(NpcPatches), nameof(MultiplyPoints)));
            }
        }
    }

    private static int MultiplyPoints(int points)
    {
        return points * Plugin.FriendshipMultiplier.Value;
    }

    //stop at a full bar, the friendship bar draws wrong past that
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NPCManager), nameof(NPCManager.AddNPCFPPoint))]
    public static void NPCManager_AddNPCFPPoint(NpcID id)
    {
        if (Plugin.FriendshipMultiplier.Value == 1) return;
        var data = NPCManager.GET_NPC_FP_DATA(id);
        var fullBar = data.fpLevel switch
        {
            1 => NPCManager.GET_FP1_THRESHOLD,
            2 => NPCManager.GET_FP2_THRESHOLD,
            3 => NPCManager.GET_FP3_THRESHOLD,
            _ => data.fpPoint
        };
        data.fpPoint = Mathf.Min(data.fpPoint, fullBar);
    }

    //a new game also calls this to start with no trust, but without the notification
    [HarmonyPrefix]
    [HarmonyPatch(typeof(PlayerData), nameof(PlayerData.TrustDown))]
    public static bool PlayerData_TrustDown(bool _notification)
    {
        return !Plugin.DisableTrustLoss.Value || !_notification;
    }
}
