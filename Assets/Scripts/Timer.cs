using UnityEngine;
using TMPro;
using Unity.Scripting.LifecycleManagement;

/// <summary>
/// Lap timer. Works without being in the scene: the time is calculated from when it was started.
/// The component is only needed to show the time on an extra text (optional).
/// </summary>
[NoAutoStaticsCleanup] // statics are reset in ResetStatics below
public class Timer : MonoBehaviour
{
    [Tooltip("Optional. The cockpit and spectator HUDs show the time themselves.")]
    [SerializeField] private TextMeshProUGUI timerText;

    private static float startTime;
    private static float stoppedTime;

    public static bool IsRunning { get; private set; }

    /// <summary>Time of the current lap, or of the last lap once stopped.</summary>
    public static float CurrentTime => IsRunning ? Time.time - startTime : stoppedTime;

    private void Update()
    {
        if (timerText != null)
            timerText.text = $"Time: {CurrentTime:F2}";
    }

    /// <summary>Resets to zero and starts counting.</summary>
    public static void StartTimer()
    {
        startTime = Time.time;
        IsRunning = true;
    }

    /// <summary>Stops counting and returns the time. It stays readable until the next start.</summary>
    public static float StopTimer()
    {
        stoppedTime = CurrentTime;
        IsRunning = false;
        return stoppedTime;
    }

    public static void ResetTimer()
    {
        stoppedTime = 0f;
        IsRunning = false;
    }

    // Statics survive between play sessions when domain reload is off
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => ResetTimer();
}
