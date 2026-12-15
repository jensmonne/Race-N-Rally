using System.Text.RegularExpressions;
using UnityEngine;

/// <summary>
/// On a Quest headset, picks the quality level before the first scene loads:
/// Quest 2 (and other older Adreno 6xx headsets) get the lighter "Quest 2" level,
/// Quest 3 / 3S keep the build's default level, which looks the same as PC.
/// Does nothing on PC.
/// </summary>
public static class QuestQualitySelector
{
    private const string Quest2Level = "Quest 2";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Select()
    {
        if (Application.platform != RuntimePlatform.Android) return;

        string gpu = SystemInfo.graphicsDeviceName;   // Quest 2: "Adreno (TM) 650", Quest 3: "Adreno (TM) 740"
        string model = SystemInfo.deviceModel;

        bool fullQuality;
        Match adreno = Regex.Match(gpu ?? "", @"Adreno\D*(\d{3})");
        if (adreno.Success)
            fullQuality = int.Parse(adreno.Groups[1].Value) >= 700;
        else
            fullQuality = model != null && model.Contains("Quest 3");

        if (fullQuality)
        {
            Debug.Log($"QuestQualitySelector: {model} / {gpu} -> full quality ({QualitySettings.names[QualitySettings.GetQualityLevel()]})");
            return;
        }

        int level = System.Array.IndexOf(QualitySettings.names, Quest2Level);
        if (level < 0)
        {
            Debug.LogError($"QuestQualitySelector: quality level '{Quest2Level}' is not in this build. Add it to the Meta Quest build profile.");
            return;
        }

        QualitySettings.SetQualityLevel(level, true);
        Debug.Log($"QuestQualitySelector: {model} / {gpu} -> {Quest2Level}");
    }
}
