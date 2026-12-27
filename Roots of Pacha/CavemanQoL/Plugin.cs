namespace CavemanQoL;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
public class Plugin : BaseUnityPlugin
{
    private const string PluginGuid = "p1xel8ted.rootsofpacha.cavemanqol";
    private const string PluginName = "Caveman QoL";
    private const string PluginVersion = "0.0.1";

    internal static ManualLogSource Log { get; private set; }

    // 01. Time
    internal static ConfigEntry<float> DayLengthMultiplier { get; private set; }

    // 02. Stamina & Tools
    internal static ConfigEntry<float> ToolStaminaCostMultiplier { get; private set; }
    internal static ConfigEntry<float> StaminaRecoveryMultiplier { get; private set; }
    internal static ConfigEntry<float> WaterCanCapacityMultiplier { get; private set; }

    // 03. Farming & Animals
    internal static ConfigEntry<float> CropGrowthSpeedMultiplier { get; private set; }
    internal static ConfigEntry<float> AnimalGestationSpeedMultiplier { get; private set; }

    // 04. Crafting & Processing
    internal static ConfigEntry<float> ProcessingSpeedMultiplier { get; private set; }
    internal static ConfigEntry<float> CookingSpeedMultiplier { get; private set; }

    // 05. Dialogue
    internal static ConfigEntry<float> DialogueTextSpeedMultiplier { get; private set; }
    internal static ConfigEntry<bool> AlwaysAllowCutsceneSkip { get; private set; }

    // 06. Quick Save
    internal static ConfigEntry<KeyCode> QuickSaveKey { get; private set; }

    private void Awake()
    {
        Log = Logger;

        // 01. Time
        DayLengthMultiplier = Config.Bind("01. Time", nameof(DayLengthMultiplier), 1f,
            new ConfigDescription("How long each in-game day lasts. 1.0 = default (~15 min), 2.0 = twice as long, 0.5 = half as long. In multiplayer everyone needs the same value.",
                new AcceptableValueRange<float>(0.25f, 4f), new ConfigurationManagerAttributes { Order = 10 }));
        DayLengthMultiplier.SettingChanged += (_, _) => Patches.UpdateDayLength();

        // 02. Stamina & Tools
        ToolStaminaCostMultiplier = Config.Bind("02. Stamina & Tools", nameof(ToolStaminaCostMultiplier), 1f,
            new ConfigDescription("Multiplier for tool stamina cost. 0.5 = tools use half the stamina, 0 = free.",
                new AcceptableValueRange<float>(0f, 2f), new ConfigurationManagerAttributes { Order = 9 }));

        StaminaRecoveryMultiplier = Config.Bind("02. Stamina & Tools", nameof(StaminaRecoveryMultiplier), 1f,
            new ConfigDescription("Multiplier for stamina recovered over time from hot springs, seats and recovery buffs. Food is not affected.",
                new AcceptableValueRange<float>(1f, 10f), new ConfigurationManagerAttributes { Order = 8 }));

        WaterCanCapacityMultiplier = Config.Bind("02. Stamina & Tools", nameof(WaterCanCapacityMultiplier), 1f,
            new ConfigDescription("Multiplier for watering can capacity. 2.0 = holds twice as much water.",
                new AcceptableValueRange<float>(1f, 5f), new ConfigurationManagerAttributes { Order = 7 }));

        // 03. Farming & Animals
        CropGrowthSpeedMultiplier = Config.Bind("03. Farming & Animals", nameof(CropGrowthSpeedMultiplier), 1f,
            new ConfigDescription("Multiplier for crop growth speed. 2.0 = crops grow in half the time. Before removing the mod, set this to 1 and harvest any regrowing crops once.",
                new AcceptableValueRange<float>(1f, 10f), new ConfigurationManagerAttributes { Order = 6 }));

        AnimalGestationSpeedMultiplier = Config.Bind("03. Farming & Animals", nameof(AnimalGestationSpeedMultiplier), 1f,
            new ConfigDescription("Multiplier for animal pregnancy speed. 2.0 = gestation takes half the time.",
                new AcceptableValueRange<float>(1f, 10f), new ConfigurationManagerAttributes { Order = 5 }));

        // 04. Crafting & Processing
        ProcessingSpeedMultiplier = Config.Bind("04. Crafting & Processing", nameof(ProcessingSpeedMultiplier), 1f,
            new ConfigDescription("Multiplier for processing station speed (furnace, etc). 2.0 = twice as fast.",
                new AcceptableValueRange<float>(1f, 10f), new ConfigurationManagerAttributes { Order = 4 }));

        CookingSpeedMultiplier = Config.Bind("04. Crafting & Processing", nameof(CookingSpeedMultiplier), 1f,
            new ConfigDescription("Multiplier for cooking station speed. 2.0 = cooking steps complete twice as fast.",
                new AcceptableValueRange<float>(1f, 10f), new ConfigurationManagerAttributes { Order = 3 }));

        // 05. Dialogue
        DialogueTextSpeedMultiplier = Config.Bind("05. Dialogue", nameof(DialogueTextSpeedMultiplier), 1f,
            new ConfigDescription("Multiplier for how fast dialogue text appears. 2.0 = twice as fast.",
                new AcceptableValueRange<float>(1f, 10f), new ConfigurationManagerAttributes { Order = 2 }));

        AlwaysAllowCutsceneSkip = Config.Bind("05. Dialogue", nameof(AlwaysAllowCutsceneSkip), false,
            new ConfigDescription("When enabled, cutscenes can be skipped even where the game marks them as unskippable. Interactive parts, choices and rewards still have to be played.",
                null, new ConfigurationManagerAttributes { Order = 1 }));

        // 06. Quick Save
        QuickSaveKey = Config.Bind("06. Quick Save", nameof(QuickSaveKey), KeyCode.F5,
            new ConfigDescription("Key to trigger a quick save. Host only, and not after midnight.",
                null, new ConfigurationManagerAttributes { Order = 0 }));

        Harmony.CreateAndPatchAll(Assembly.GetExecutingAssembly(), PluginGuid);
        Log.LogInfo($"Plugin {PluginName} is loaded!");
    }

    private void Update()
    {
        if (Input.GetKeyUp(QuickSaveKey.Value) && CanQuickSave())
        {
            TimeManager.Instance.AttemptSave().Forget();
        }
    }

    // The same limits the game puts on saving from a bed
    private static bool CanQuickSave()
    {
        var session = Session.Instance;
        if (session == null || !Network.IsMaster) return false;
        if (session.StartingOrResumingDay.Value || session.StartingNextDay || session.DayTime.Value >= 24f) return false;
        if (session.Paused.Value || session.HasOverlay.Value || session.InSinglePlayerCutscene.Value || session.InMultiplayerCutscene.Value) return false;
        if (TimeManager.Instance == null || TimeManager.Instance.SavingIntermediate) return false;
        // Walking through a door
        if (SceneTransitionController.Instance == null || !SceneTransitionController.Instance.FullyHidden) return false;

        var player = session.LocalPlayer.Value;
        if (player == null || player.PlayerStateController == null) return false;
        // The game holds the player still between spending items on an unlock and giving the reward
        return !player.PlayerStateController.ForceInactive && player.PlayerStateController.State is PlayerMovingActionState;
    }
}
