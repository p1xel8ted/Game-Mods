namespace CavemanGoggles;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
public class Plugin : BaseUnityPlugin
{
    private const string PluginGuid = "p1xel8ted.rootsofpacha.cavemangoggles";
    private const string PluginName = "CavemanGoggles";
    private const string PluginVersion = "0.0.1";

    internal static ConfigEntry<float> QuickslotsContainerScale { get; private set; }
    internal static ConfigEntry<float> ActionHintsContainerScale { get; private set; }
    internal static ConfigEntry<float> ClockContainerScale { get; private set; }
    internal static ConfigEntry<float> MasterCanvasScale { get; private set; }
    internal static QuickslotsContainer QuickslotsContainerInstance { get; set; }
    internal static ActionHintsContainer ActionHintsContainerInstance { get; set; }
    internal static ClockContainer ClockContainerInstance { get; set; }
    internal static PixelCanvasScaler CanvasScalerInstance { get; set; }
    internal static ManualLogSource Log { get; private set; }
    internal static ConfigFile ConfigFileRef { get; private set; }

    private const string MainScale = "Main Scale";

    private void Awake()
    {
        Log = Logger;
        ConfigFileRef = Config;

        MasterCanvasScale = Config.Bind(MainScale, nameof(MasterCanvasScale), 1f,
            new ConfigDescription(
                "Overall UI zoom level. The game normally calculates this from your screen resolution. 1.0 = default.",
                new AcceptableValueRange<float>(0.5f, 4f), new ConfigurationManagerAttributes {Order = 4}));
        MasterCanvasScale.SettingChanged += OnScaleChanged;

        QuickslotsContainerScale = Config.Bind(MainScale, nameof(QuickslotsContainerScale), 1f,
            new ConfigDescription(
                "The scale of the actionbar/quickslots at the bottom left of the screen.",
                new AcceptableValueRange<float>(0.1f, 10f), new ConfigurationManagerAttributes {Order = 3}));
        QuickslotsContainerScale.SettingChanged += OnScaleChanged;

        ActionHintsContainerScale = Config.Bind(MainScale, nameof(ActionHintsContainerScale), 1f,
            new ConfigDescription(
                "The scale of the little menu at the bottom right of the screen.",
                new AcceptableValueRange<float>(0.1f, 10f), new ConfigurationManagerAttributes {Order = 2}));
        ActionHintsContainerScale.SettingChanged += OnScaleChanged;

        ClockContainerScale = Config.Bind(MainScale, nameof(ClockContainerScale), 1f,
            new ConfigDescription(
                "The scale of clock section at the top right of the screen.",
                new AcceptableValueRange<float>(0.1f, 10f), new ConfigurationManagerAttributes {Order = 1}));
        ClockContainerScale.SettingChanged += OnScaleChanged;

        Config.Bind(MainScale, "Reset to Recommended", true,
            new ConfigDescription("Set scales to default.", null,
                new ConfigurationManagerAttributes
                    {Order = 0, HideDefaultButton = true, CustomDrawer = ResetButtonDrawer}));

        Harmony.CreateAndPatchAll(Assembly.GetExecutingAssembly(), PluginGuid);
        Log.LogInfo($"Plugin {PluginName} is loaded!");
    }

    private static bool _showConfirmationDialog;

    private static void DisplayConfirmationDialog()
    {
        GUILayout.Label("Are you sure you want to reset to default scales?");

        GUILayout.BeginHorizontal();
        {
            if (GUILayout.Button("Yes", GUILayout.ExpandWidth(true)))
            {
                ResetScalesAction();
                _showConfirmationDialog = false;
            }

            if (GUILayout.Button("No", GUILayout.ExpandWidth(true)))
            {
                _showConfirmationDialog = false;
            }
        }
        GUILayout.EndHorizontal();
    }

    private static void ResetButtonDrawer(ConfigEntryBase entry)
    {
        if (_showConfirmationDialog)
        {
            DisplayConfirmationDialog();
        }
        else
        {
            var button = GUILayout.Button("Reset Scales", GUILayout.ExpandWidth(true));
            if (button)
            {
                _showConfirmationDialog = true;
            }
        }
    }

    private static void ResetScalesAction()
    {
        MasterCanvasScale.Value = 1f;
        QuickslotsContainerScale.Value = 1f;
        ActionHintsContainerScale.Value = 1f;
        ClockContainerScale.Value = 1f;

        foreach (var setting in ConfigFileRef.Select(kv => kv.Value))
        {
            setting.BoxedValue = setting.DefaultValue;
        }

        ConfigFileRef.Save();
    }

    private static void OnScaleChanged(object sender, EventArgs e)
    {
        Patches.UpdateMasterCanvasScale();

        if (QuickslotsContainerInstance != null)
        {
            Patches.UpdateScale(QuickslotsContainerInstance.transform, QuickslotsContainerScale.Value);
        }

        if (ActionHintsContainerInstance != null)
        {
            Patches.UpdateScale(ActionHintsContainerInstance.transform, ActionHintsContainerScale.Value);
        }

        if (ClockContainerInstance != null)
        {
            Patches.UpdateScale(ClockContainerInstance.transform, ClockContainerScale.Value);
        }
    }
}
