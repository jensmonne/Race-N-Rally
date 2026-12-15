using UnityEngine;
using TMPro;
using Unity.Scripting.LifecycleManagement;

[AutoStaticsCleanup]
public partial class GameManager : MonoBehaviour
{
    public static GameManager instance;

    // Game variables that need to be sent to the Database
    public static float BestTime = 0f;

    [Tooltip("Optional. The cockpit and spectator HUDs show the best time themselves.")]
    [SerializeField] private TextMeshProUGUI BestTimeText;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>Stores a new best lap. Works even when there is no GameManager in the scene.</summary>
    public static void SetBestTime(float newBestTime)
    {
        BestTime = newBestTime;
        if (instance != null && instance.BestTimeText != null)
            instance.BestTimeText.text = "Best Time: " + BestTime.ToString("F2") + "s";
    }

    public void UpdateBestTime(float newBestTime) => SetBestTime(newBestTime);
}
