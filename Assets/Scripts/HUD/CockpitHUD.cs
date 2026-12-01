using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// In-car HUD for the VR driver: lap time, best lap, brake warning and short race messages.
/// Fixed to the car (not to the head), which is far more comfortable in VR.
///
/// Setup: create an empty GameObject as a child of the car, place it above the dashboard
/// behind the steering wheel (the yellow gizmo shows the panel), and add this component.
/// 1 unit in the panel = 1 mm in the world.
/// </summary>
public class CockpitHUD : MonoBehaviour
{
    [Header("Layout (millimetres)")]
    [SerializeField] private float width = 280f;
    [SerializeField] private float brakeHeight = 56f;
    [SerializeField] private float timeHeight = 72f;
    [SerializeField] private float messageHeight = 30f;
    [SerializeField] private float gap = 8f;

    [Header("Behaviour")]
    [Tooltip("Brake banner pulses this many times per second.")]
    [SerializeField] private float brakePulseSpeed = 3f;
    [SerializeField] private float messageDuration = 3f;

    private Image brakePanel;
    private TextMeshProUGUI brakeText;
    private TextMeshProUGUI timeText;
    private TextMeshProUGUI bestText;
    private Image messagePanel;
    private TextMeshProUGUI messageText;
    private HudMessages messages;

    private float TotalHeight => brakeHeight + gap + timeHeight + gap + messageHeight;

    private void Awake()
    {
        messages = new HudMessages(messageDuration);
        Build();

        if (GetComponentInParent<RallyCarController>() == null)
            Debug.LogWarning("CockpitHUD is not a child of the car, so it won't move with it.", this);
    }

    private void OnEnable() => messages.Subscribe();
    private void OnDisable() => messages.Unsubscribe();

    private void Build()
    {
        var canvasGo = new GameObject("Cockpit HUD Canvas", typeof(RectTransform));
        canvasGo.layer = gameObject.layer;
        var canvasRect = (RectTransform)canvasGo.transform;
        canvasRect.SetParent(transform, false);
        canvasRect.localScale = Vector3.one * 0.001f; // 1 unit = 1 mm
        canvasRect.sizeDelta = new Vector2(width, TotalHeight);

        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = Camera.main;
        canvasGo.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 10f;

        Vector2 top = new Vector2(0.5f, 1f);
        float y = 0f;

        // Brake banner (top)
        RectTransform brakeRect = HudBuilder.CreateRect("Brake", canvasRect, top, top, top, new Vector2(0f, y), new Vector2(width, brakeHeight));
        brakePanel = HudBuilder.AddImage(brakeRect, HudBuilder.BrakeRed);
        brakeText = HudBuilder.AddText(HudBuilder.CreateFill("Text", brakeRect, 4f), "BRAKE", 30f,
            Color.white, TextAlignmentOptions.Center, true);
        y -= brakeHeight + gap;

        // Lap time + best (middle)
        RectTransform timeRect = HudBuilder.CreateRect("Time", canvasRect, top, top, top, new Vector2(0f, y), new Vector2(width, timeHeight));
        HudBuilder.AddImage(timeRect, HudBuilder.PanelColor);

        RectTransform timeTextRect = HudBuilder.CreateRect("LapTime", timeRect, new Vector2(0f, 0.35f), Vector2.one,
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-24f, 0f));
        timeText = HudBuilder.AddText(timeTextRect, "0:00.00", 34f, HudBuilder.TextColor, TextAlignmentOptions.Left, true);

        RectTransform bestTextRect = HudBuilder.CreateRect("Best", timeRect, Vector2.zero, new Vector2(1f, 0.38f),
            new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(-24f, 0f));
        bestText = HudBuilder.AddText(bestTextRect, "BEST -:--.--", 16f, HudBuilder.Accent, TextAlignmentOptions.Left);
        y -= timeHeight + gap;

        // Message line (bottom)
        RectTransform msgRect = HudBuilder.CreateRect("Message", canvasRect, top, top, top, new Vector2(0f, y), new Vector2(width, messageHeight));
        messagePanel = HudBuilder.AddImage(msgRect, HudBuilder.PanelColor);
        messageText = HudBuilder.AddText(HudBuilder.CreateFill("Text", msgRect, 4f), "", 15f,
            HudBuilder.TextColor, TextAlignmentOptions.Center, true);
    }

    private void Update()
    {
        // Brake warning
        bool braking = BrakePoints.PlayerInBrakeZone;
        brakePanel.gameObject.SetActive(braking);
        if (braking)
        {
            brakeText.text = BrakePoints.CurrentCallout;
            float pulse = 0.65f + 0.35f * Mathf.Sin(Time.time * brakePulseSpeed * Mathf.PI * 2f);
            Color c = HudBuilder.BrakeRed;
            c.a = pulse;
            brakePanel.color = c;
        }

        // Times
        timeText.text = HudBuilder.FormatTime(Timer.CurrentTime);
        bestText.text = $"BEST {HudBuilder.FormatTime(GameManager.BestTime, true)}";

        // Messages
        messagePanel.gameObject.SetActive(messages.Visible);
        if (messages.Visible)
        {
            messageText.text = messages.Text;
            messageText.color = messages.Color;
        }
    }

    private void OnDrawGizmos()
    {
        // Shows where the panel will be, so it can be placed in the editor
        Gizmos.color = new Color(1f, 0.8f, 0.1f, 0.8f);
        Gizmos.matrix = transform.localToWorldMatrix;
        float w = width * 0.001f, h = TotalHeight * 0.001f;
        Gizmos.DrawWireCube(Vector3.zero, new Vector3(w, h, 0f));
        Gizmos.DrawLine(Vector3.zero, Vector3.forward * 0.05f); // should point away from the driver
    }
}
