using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUD on the spectator monitor: speed, lap time, best lap, lap number, driver inputs,
/// assist level, brake warning and race messages. Uses a Screen Space - Overlay canvas,
/// which is drawn on the monitor only, never inside the VR headset.
///
/// Setup: add this component to any object in the scene (e.g. GameManager).
/// </summary>
public class SpectatorHUD : MonoBehaviour
{
    [Tooltip("Leave empty to find the car automatically.")]
    [SerializeField] private RallyCarController car;
    [Tooltip("Leave empty to find the finish line automatically.")]
    [SerializeField] private Finish finish;
    [Tooltip("Display the HUD is drawn on. 1 = Display 1, 2 = Display 2. Match the spectator camera.")]
    [Range(1, 8)] [SerializeField] private int targetDisplay = 2;
    [SerializeField] private float messageDuration = 4f;
    [SerializeField] private float brakePulseSpeed = 3f;

    private TextMeshProUGUI speedText;
    private TextMeshProUGUI timeText;
    private TextMeshProUGUI bestText;
    private TextMeshProUGUI lapText;
    private TextMeshProUGUI assistText;
    private Image brakePanel;
    private TextMeshProUGUI brakeText;
    private Image messagePanel;
    private TextMeshProUGUI messageText;
    private RectTransform throttleFill, brakeFill, steerMarker;
    private float steerTrackWidth;
    private HudMessages messages;

    private void Awake()
    {
        if (car == null) car = FindFirstObjectByType<RallyCarController>();
        if (finish == null) finish = FindFirstObjectByType<Finish>();
        messages = new HudMessages(messageDuration);
        Build();
    }

    private void OnEnable() => messages.Subscribe();
    private void OnDisable() => messages.Unsubscribe();

    private void Build()
    {
        var canvasGo = new GameObject("Spectator HUD Canvas", typeof(RectTransform));
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        canvas.targetDisplay = targetDisplay - 1; // Unity counts displays from 0
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        Transform root = canvasGo.transform;

        // Top-left: lap time, best, lap number
        RectTransform timePanel = HudBuilder.CreateRect("Time", root, new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(0f, 1f), new Vector2(40f, -40f), new Vector2(420f, 190f));
        HudBuilder.AddImage(timePanel, HudBuilder.PanelColor);
        lapText = HudBuilder.AddText(Row(timePanel, 18f, 34f), "LAP 1", 24f, HudBuilder.LabelColor, TextAlignmentOptions.Left, true);
        timeText = HudBuilder.AddText(Row(timePanel, 52f, 80f), "0:00.00", 72f, HudBuilder.TextColor, TextAlignmentOptions.Left, true);
        bestText = HudBuilder.AddText(Row(timePanel, 136f, 40f), "BEST -:--.--", 32f, HudBuilder.Accent, TextAlignmentOptions.Left, true);

        // Top-right: assist level
        RectTransform assistPanel = HudBuilder.CreateRect("Assist", root, Vector2.one, Vector2.one,
            Vector2.one, new Vector2(-40f, -40f), new Vector2(320f, 60f));
        HudBuilder.AddImage(assistPanel, HudBuilder.PanelColor);
        assistText = HudBuilder.AddText(HudBuilder.CreateFill("Text", assistPanel, 12f), "", 26f,
            HudBuilder.LabelColor, TextAlignmentOptions.Center, true);

        // Top-centre: brake warning and messages
        Vector2 topCentre = new Vector2(0.5f, 1f);
        RectTransform brakeRect = HudBuilder.CreateRect("Brake", root, topCentre, topCentre, topCentre,
            new Vector2(0f, -40f), new Vector2(520f, 90f));
        brakePanel = HudBuilder.AddImage(brakeRect, HudBuilder.BrakeRed);
        brakeText = HudBuilder.AddText(HudBuilder.CreateFill("Text", brakeRect, 8f), "BRAKE", 52f,
            Color.white, TextAlignmentOptions.Center, true);

        RectTransform msgRect = HudBuilder.CreateRect("Message", root, topCentre, topCentre, topCentre,
            new Vector2(0f, -145f), new Vector2(720f, 64f));
        messagePanel = HudBuilder.AddImage(msgRect, HudBuilder.PanelColor);
        messageText = HudBuilder.AddText(HudBuilder.CreateFill("Text", msgRect, 8f), "", 34f,
            HudBuilder.TextColor, TextAlignmentOptions.Center, true);

        // Bottom-right: speed
        RectTransform speedPanel = HudBuilder.CreateRect("Speed", root, new Vector2(1f, 0f), new Vector2(1f, 0f),
            new Vector2(1f, 0f), new Vector2(-40f, 40f), new Vector2(340f, 170f));
        HudBuilder.AddImage(speedPanel, HudBuilder.PanelColor);
        RectTransform speedRect = HudBuilder.CreateRect("Value", speedPanel, new Vector2(0f, 0.3f), Vector2.one,
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-40f, 0f));
        speedText = HudBuilder.AddText(speedRect, "0", 110f, HudBuilder.TextColor, TextAlignmentOptions.Right, true);
        RectTransform unitRect = HudBuilder.CreateRect("Unit", speedPanel, Vector2.zero, new Vector2(1f, 0.32f),
            new Vector2(0.5f, 0.5f), new Vector2(0f, 6f), new Vector2(-40f, 0f));
        HudBuilder.AddText(unitRect, "KM/H", 28f, HudBuilder.LabelColor, TextAlignmentOptions.Right, true);

        // Bottom-centre: driver inputs (steering, throttle, brake)
        Vector2 bottomCentre = new Vector2(0.5f, 0f);
        RectTransform inputPanel = HudBuilder.CreateRect("Inputs", root, bottomCentre, bottomCentre, bottomCentre,
            new Vector2(0f, 40f), new Vector2(460f, 150f));
        HudBuilder.AddImage(inputPanel, HudBuilder.PanelColor);

        const float barWidth = 330f;
        InputRow(inputPanel, "STEER", 42f);
        RectTransform steerTrack = HudBuilder.CreateBar("SteerTrack", inputPanel, new Vector2(45f, 42f), new Vector2(barWidth, 22f),
            Color.clear, out _);
        RectTransform centreLine = HudBuilder.CreateRect("Centre", steerTrack, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f),
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(2f, 0f));
        HudBuilder.AddImage(centreLine, HudBuilder.LabelColor);
        steerMarker = HudBuilder.CreateRect("Marker", steerTrack, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f),
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(14f, 6f));
        HudBuilder.AddImage(steerMarker, HudBuilder.TextColor);
        steerTrackWidth = barWidth;

        InputRow(inputPanel, "GAS", 0f);
        HudBuilder.CreateBar("Throttle", inputPanel, new Vector2(45f, 0f), new Vector2(barWidth, 22f), HudBuilder.Good, out throttleFill);
        InputRow(inputPanel, "BRAKE", -42f);
        HudBuilder.CreateBar("BrakeInput", inputPanel, new Vector2(45f, -42f), new Vector2(barWidth, 22f), HudBuilder.BrakeRed, out brakeFill);
    }

    // A full-width text row inside a panel, measured from the top
    private static RectTransform Row(RectTransform panel, float top, float height)
    {
        return HudBuilder.CreateRect("Row", panel, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -top), new Vector2(-48f, height));
    }

    private static void InputRow(RectTransform panel, string label, float y)
    {
        RectTransform rect = HudBuilder.CreateRect(label, panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), new Vector2(-170f, y), new Vector2(90f, 30f));
        HudBuilder.AddText(rect, label, 20f, HudBuilder.LabelColor, TextAlignmentOptions.Left, true);
    }

    private void Update()
    {
        // Speed and inputs
        if (car != null)
        {
            speedText.text = Mathf.RoundToInt(car.SpeedKmh).ToString();

            float throttle = car.IsBraking ? 0f : Mathf.Abs(car.ThrottleInput);
            float brake = car.IsBraking ? Mathf.Abs(car.ThrottleInput) : 0f;
            HudBuilder.SetFill(throttleFill, throttle);
            HudBuilder.SetFill(brakeFill, brake);
            steerMarker.anchoredPosition = new Vector2(car.SteerInput * steerTrackWidth * 0.5f, 0f);

            assistText.text = $"ASSIST: {AssistName(car.AssistLevel)}";
        }

        // Times
        timeText.text = HudBuilder.FormatTime(Timer.CurrentTime);
        bestText.text = $"BEST {HudBuilder.FormatTime(GameManager.BestTime, true)}";
        if (finish != null)
            lapText.text = $"LAP {finish.CurrentLapCount + 1}";

        // Brake warning
        bool inBrakeZone = BrakePoints.PlayerInBrakeZone;
        brakePanel.gameObject.SetActive(inBrakeZone);
        if (inBrakeZone)
        {
            brakeText.text = BrakePoints.CurrentCallout;
            Color c = HudBuilder.BrakeRed;
            c.a = 0.65f + 0.35f * Mathf.Sin(Time.time * brakePulseSpeed * Mathf.PI * 2f);
            brakePanel.color = c;
        }

        // Messages
        messagePanel.gameObject.SetActive(messages.Visible);
        if (messages.Visible)
        {
            messageText.text = messages.Text;
            messageText.color = messages.Color;
        }
    }

    private static string AssistName(float level)
    {
        if (level < 0.2f) return "PRO";
        if (level < 0.6f) return "NORMAL";
        return "BEGINNER";
    }
}
