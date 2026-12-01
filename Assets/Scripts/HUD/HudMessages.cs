using UnityEngine;

/// <summary>
/// Turns race events into short on-screen messages ("NEW BEST", "LAP NOT COUNTED").
/// Each HUD owns one and reads Text/Color/Visible every frame.
/// </summary>
public class HudMessages
{
    public string Text { get; private set; } = "";
    public Color Color { get; private set; } = Color.white;
    public bool Visible => Time.time < hideAt;

    private readonly float duration;
    private float hideAt;

    public HudMessages(float duration) => this.duration = duration;

    public void Subscribe()
    {
        Finish.LapCompleted += OnLapCompleted;
        Finish.LapNotCounted += OnLapNotCounted;
    }

    public void Unsubscribe()
    {
        Finish.LapCompleted -= OnLapCompleted;
        Finish.LapNotCounted -= OnLapNotCounted;
    }

    private void OnLapCompleted(float lapTime, bool newBest)
    {
        if (newBest) Show($"NEW BEST  {HudBuilder.FormatTime(lapTime)}", HudBuilder.Good);
        else Show($"LAP  {HudBuilder.FormatTime(lapTime)}", HudBuilder.TextColor);
    }

    private void OnLapNotCounted(int passed, int total)
    {
        Show($"LAP NOT COUNTED  ({passed}/{total} checkpoints)", HudBuilder.Warn);
    }

    private void Show(string text, Color color)
    {
        Text = text;
        Color = color;
        hideAt = Time.time + duration;
    }
}
