using System;
using UnityEngine;

public class TrafficLight : MonoBehaviour
{
    [SerializeField] private GameObject redLight;
    [SerializeField] private GameObject yellowLight;
    [SerializeField] private GameObject greenLight;
    [Tooltip("Seconds from red to green. Yellow shows for the last 3 seconds.")]
    [SerializeField] private float timer = 10f;

    public bool GO = false;

    /// <summary>Fired once when the light turns green: the race starts.</summary>
    public event Action WentGreen;

    private float countdown;

    private void Awake()
    {
        countdown = timer;
    }

    void Start()
    {
        ShowRed();
    }

    void Update()
    {
        if (GO) return;

        timer -= Time.deltaTime;

        if (timer <= 3f && timer > 0f)
        {
            yellowLight.SetActive(true);
            redLight.SetActive(false);
            greenLight.SetActive(false);
        }
        else if (timer <= 0f)
        {
            yellowLight.SetActive(false);
            redLight.SetActive(false);
            greenLight.SetActive(true);

            GO = true;
            WentGreen?.Invoke();
        }
    }

    /// <summary>Back to red and run the countdown again.</summary>
    public void Restart()
    {
        timer = countdown;
        GO = false;
        ShowRed();
    }

    private void ShowRed()
    {
        redLight.SetActive(true);
        yellowLight.SetActive(false);
        greenLight.SetActive(false);
    }
}
