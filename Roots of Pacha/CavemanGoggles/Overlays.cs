using JetBrains.Annotations;

namespace CavemanGoggles;

[Harmony]
public static class Overlays
{
    private const string AdvancedScalesHeader = "02. Advanced Scales";
    private static readonly Dictionary<Type, MonoBehaviour> UiComponentCache = new();
    private static readonly Dictionary<Type, ConfigEntry<float>> Scales = new();
    private static int Count { get; set; }

    [HarmonyTargetMethods]
    [UsedImplicitly]
    public static IEnumerable<MethodBase> TargetMethods()
    {
        var uiTypes = AppDomain.CurrentDomain.GetAssemblies()
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type => type.Namespace == "SodaDen.Pacha.UI"
                           && !type.IsAbstract
                           && !type.IsGenericTypeDefinition
                           && (type.Name.EndsWith("Overlay", StringComparison.InvariantCultureIgnoreCase)
                               || type.Name.EndsWith("Container", StringComparison.InvariantCultureIgnoreCase)))
            .ToList();

        if (uiTypes.Count <= 0)
        {
            Plugin.Log.LogWarning("No UI Types Found!");
            yield break;
        }

        foreach (var type in uiTypes)
        {
            ConfigEntry<float> thisUiType;
            if (Count == 0)
            {
                thisUiType = Plugin.ConfigFileRef.Bind<float>(AdvancedScalesHeader, type.Name, 1,
                    new ConfigDescription(
                        "Automatically generated from assemblies UI namespace. Will conflict with some of the main ones. If the setting keeps reverting to 0, the mod can't find the associated object in game.",
                        new AcceptableValueRange<float>(0.0f, 10f),
                        new ConfigurationManagerAttributes { IsAdvanced = true }));
            }
            else
            {
                thisUiType = Plugin.ConfigFileRef.Bind<float>(AdvancedScalesHeader, type.Name, 1,
                    new ConfigDescription(
                        string.Empty,
                        new AcceptableValueRange<float>(0.0f, 10f),
                        new ConfigurationManagerAttributes { IsAdvanced = true }));
            }

            Count++;
            Scales[type] = thisUiType;
            thisUiType.SettingChanged += (_, _) => UpdateScaleForUIType(type, ref thisUiType);
        }
    }

    internal static void ApplySavedScales(GameObject canvas)
    {
        // 0 means the element was never found, 1 is the game's own size
        foreach (var scale in Scales.Where(a => a.Value.Value > 0f && !Mathf.Approximately(a.Value.Value, 1f)))
        {
            if (!typeof(Component).IsAssignableFrom(scale.Key)) continue;
            var uiComponent = canvas.GetComponentInChildren(scale.Key, true);
            if (uiComponent != null)
            {
                Patches.UpdateScale(uiComponent.transform, scale.Value.Value);
            }
        }
    }

    private static void UpdateScaleForUIType(Type type, ref ConfigEntry<float> thisUiType)
    {
        if (!UiComponentCache.TryGetValue(type, out var uiComponent) || uiComponent == null)
        {
            uiComponent = UnityEngine.Object.FindObjectOfType(type) as MonoBehaviour;
            if (uiComponent == null)
            {
                thisUiType.Value = -1;
                return;
            }

            UiComponentCache[type] = uiComponent;
        }

        uiComponent.transform.localScale = new Vector3(thisUiType.Value, thisUiType.Value, 1);
    }
}
