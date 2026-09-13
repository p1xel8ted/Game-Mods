namespace SkipOfTheLambLite;

[BepInPlugin(PluginGuid, PluginName, MyPluginInfo.PLUGIN_VERSION)]
[BepInIncompatibility("p1xel8ted.cotl.skipofthelamb")]
public class Plugin : BaseUnityPlugin
{
    private const string PluginGuid = "p1xel8ted.cotl.skipofthelamblite";
    private const string PluginName = "Skip of the Lamb Lite";

    internal static ManualLogSource Log { get; private set; }

    private void Awake()
    {
        Log = Logger;
        Harmony.CreateAndPatchAll(Assembly.GetExecutingAssembly(), PluginGuid);
        Shared.ModLogging.Init(Config, Logger);
        Log.LogInfo($"{PluginName} loaded.");
    }
}
