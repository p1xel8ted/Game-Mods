namespace CultOfQoL.Patches.Player;

[Harmony]
public static class PlayerPatches
{
    [HarmonyPostfix]
    [HarmonyPatch(typeof(PlayerController), nameof(PlayerController.Start))]
    public static void PlayerController_Start(ref PlayerController __instance)
    {
        Plugin.DodgeSpeed.Value = __instance.DodgeSpeed;
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(Health), nameof(Health.DealDamage))]
    public static void Health_DealDamage(ref Health __instance, ref float Damage, ref GameObject Attacker)
    {
        if (__instance is null) return;
        if (__instance.isPlayer) return; // Don't apply to player receiving damage
        if (Attacker == null || Attacker.GetComponent<PlayerFarming>() == null) return; // Only apply to player attacks (works for both Lamb and co-op Goat)

        if (Helpers.IsMultiplierActive(Plugin.BaseDamageMultiplier.Value))
        {
            Damage *= Mathf.Abs(Plugin.BaseDamageMultiplier.Value);
        }
    }

    private static readonly FieldInfo RunSpeedField = AccessTools.Field(typeof(PlayerController), nameof(PlayerController.RunSpeed));
    private static readonly MethodInfo ApplyRunSpeedMultiMethod = AccessTools.Method(typeof(PlayerPatches), nameof(ApplyRunSpeedMulti));

    // Speeds up normal running. The run speed itself is never changed, so the game's own slows and boosts still work.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(PlayerController), nameof(PlayerController.GetPlayerMaxSpeed))]
    public static void PlayerController_GetPlayerMaxSpeed(ref float __result)
    {
        __result = ApplyRunSpeedMulti(__result);
    }

    // Carrying a body, walking in winter and charging a snowball or heavy attack read the run speed directly
    // (RunSpeed * 0.5 or 0.7), so apply the multiplier to those reads too. The walk animation's RunSpeed read is left alone.
    [HarmonyTranspiler]
    [HarmonyPatch(typeof(PlayerController), nameof(PlayerController.Update))]
    public static IEnumerable<CodeInstruction> PlayerController_Update_Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var codes = new List<CodeInstruction>(instructions);
        var matches = new List<int>();

        for (var i = 0; i < codes.Count - 2; i++)
        {
            if (codes[i].LoadsField(RunSpeedField) && codes[i + 1].opcode == OpCodes.Ldc_R4 && codes[i + 2].opcode == OpCodes.Mul)
            {
                matches.Add(i);
            }
        }

        if (matches.Count != 3)
        {
            Plugin.Log.LogWarning($"[Transpiler] PlayerController.Update: expected 3 run speed reads, found {matches.Count}. Run speed multiplier won't apply while carrying, in winter or charging attacks.");
            return codes;
        }

        for (var m = matches.Count - 1; m >= 0; m--)
        {
            codes.Insert(matches[m] + 1, new CodeInstruction(OpCodes.Call, ApplyRunSpeedMultiMethod));
        }

        Plugin.Log.LogInfo("[Transpiler] PlayerController.Update: applied run speed multiplier to 3 run speed reads.");
        return codes;
    }

    public static float ApplyRunSpeedMulti(float runSpeed)
    {
        if (!Helpers.IsMultiplierActive(Plugin.RunSpeedMulti.Value)) return runSpeed;

        if (GameManager.IsDungeon(PlayerFarming.Location))
        {
            if (Plugin.DisableRunSpeedInDungeons.Value) return runSpeed;
            if (Plugin.DisableRunSpeedInCombat.Value && IsInCombat()) return runSpeed;
        }

        return runSpeed * Mathf.Abs(Plugin.RunSpeedMulti.Value);
    }

    // Any live enemy that has noticed the player counts as combat.
    private static bool IsInCombat()
    {
        var enemies = Health.team2;
        for (var i = 0; i < enemies.Count; i++)
        {
            var enemy = enemies[i];
            if (enemy && enemy.isActiveAndEnabled && !enemy.Unaware)
            {
                return true;
            }
        }

        return false;
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(PlayerController), nameof(PlayerController.Lunge), typeof(float), typeof(float))]
    public static void PlayerController_Lunge(ref float lungeSpeed)
    {
        if (Helpers.IsMultiplierActive(Plugin.LungeSpeedMulti.Value))
        {
            lungeSpeed *= Mathf.Abs(Plugin.LungeSpeedMulti.Value);
        }
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(PlayerController), nameof(PlayerController.DoIslandDash), typeof(Vector3))]
    public static void PlayerController_DoIslandDash(ref PlayerController __instance)
    {
        if (Helpers.IsMultiplierActive(Plugin.DodgeSpeedMulti.Value))
        {
            __instance.DodgeSpeed = Plugin.DodgeSpeed.Value * Mathf.Abs(Plugin.DodgeSpeedMulti.Value);
        }
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(PlayerFarming), nameof(PlayerFarming.DodgeRoll))]
    public static void PlayerFarming_DodgeRoll(ref PlayerFarming __instance)
    {
        if (Helpers.IsMultiplierActive(Plugin.DodgeSpeedMulti.Value))
        {
            __instance.playerController.DodgeSpeed = Plugin.DodgeSpeed.Value * Mathf.Abs(Plugin.DodgeSpeedMulti.Value);
        }
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(PlayerWeapon), nameof(PlayerWeapon.DoAttackRoutine))]
    public static void PlayerWeapon_DoAttackRoutine(ref PlayerWeapon __instance)
    {
        if (Helpers.IsMultiplierActive(Plugin.DodgeSpeedMulti.Value))
        {
            __instance.playerController.DodgeSpeed = Plugin.DodgeSpeed.Value * Mathf.Abs(Plugin.DodgeSpeedMulti.Value);
        }
    }
}