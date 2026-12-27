namespace AnAlchemicalCollection;

public class TimePatches : MonoBehaviour
{
    private const float DefaultHourPerSec = 45f;
    public void Start()
    {
        Plugin.L("TimePatches.Start",true);;
    }


    public void ResetValues()
    {
        if(TimeManager.timeManagerSetting == null)
        {
            Plugin.L("TimeManager.timeManagerSetting is null",true);
            return;
        }
        SetHourLength(DefaultHourPerSec);
    }

    public void UpdateValues()
    {
        if(TimeManager.timeManagerSetting == null)
        {
            Plugin.L("TimeManager.timeManagerSetting is null",true);
            return;
        }
        // Sixteenths of a second keep whole hours exact, otherwise 6:00 can show as 5:50
        SetHourLength(Mathf.Round(DefaultHourPerSec / Plugin.TimeMultiplier.Value * 16f) / 16f);
        Plugin.L($"TimeManager.hourPerSec set to {TimeManager.timeManagerSetting.hourPerSec}",true);

    }

    // The clock counts seconds since midnight, so scale those too or the time of day jumps
    private static void SetHourLength(float hourPerSec)
    {
        TimeManager.DAY_ELAPSED *= hourPerSec / TimeManager.timeManagerSetting.hourPerSec;
        TimeManager.timeManagerSetting.hourPerSec = hourPerSec;
    }

    private void SceneManager_sceneLoaded(Scene arg0, LoadSceneMode arg1)
    {
        UpdateValues();
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= SceneManager_sceneLoaded;
        ResetValues();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += SceneManager_sceneLoaded;
        UpdateValues();
    }
}