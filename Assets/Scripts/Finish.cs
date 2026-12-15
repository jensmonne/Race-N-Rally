using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Scripting.LifecycleManagement;

/// <summary>
/// Start/finish line. The first lap's timer starts when the traffic light turns green;
/// later laps start when the car leaves this trigger. The timer stops when the car enters
/// it again, but only if every checkpoint was passed in order.
/// Checkpoint order = order of the children under the checkpoints parent in the Hierarchy.
/// Press the reset key (R) to put the car back at its start position, reset laps and timer
/// and run the traffic light countdown again.
/// </summary>
[RequireComponent(typeof(Collider))]
[AutoStaticsCleanup]
public partial class Finish : MonoBehaviour
{
    [Tooltip("Parent object whose children are the checkpoint triggers, in driving order. " +
             "If empty, an object named 'Checkpoints' is used.")]
    [SerializeField] private Transform checkpointsParent;
    [Tooltip("Operator key: car back to start, laps and timer reset.")]
    [SerializeField] private Key resetKey = Key.R;
    [Tooltip("Laps per race. After this many valid laps the timer no longer restarts. 0 = unlimited.")]
    [Min(0)] [SerializeField] private int lapsPerRace = 0;
    [Tooltip("Starts the race when it turns green. If empty, the one in the scene is used.")]
    [SerializeField] private TrafficLight trafficLight;

    /// <summary>A valid lap was completed: lap time, and whether it is a new best.</summary>
    public static event Action<float, bool> LapCompleted;
    /// <summary>The car crossed the line without passing every checkpoint: passed, total.</summary>
    public static event Action<int, int> LapNotCounted;

    public int CurrentLapCount { get; private set; } = 0;
    public int NextCheckpointIndex { get; private set; } = 0;
    public int CheckpointCount => checkpoints.Count;
    public bool RaceFinished => lapsPerRace > 0 && CurrentLapCount >= lapsPerRace;

    private readonly List<Checkpoint> checkpoints = new List<Checkpoint>();

    // The car has several colliders; count them so enter/exit only fires once per crossing
    private readonly HashSet<Collider> carCollidersInside = new HashSet<Collider>();

    // True when leaving the line should start a new lap (after a lap ends)
    private bool startLapOnExit;

    private Rigidbody car;
    private Vector3 carStartPosition;
    private Quaternion carStartRotation;

    public static bool IsPlayer(Collider other)
    {
        Rigidbody body = other.attachedRigidbody;
        return body != null ? body.CompareTag("Player") : other.CompareTag("Player");
    }

    private void Awake()
    {
        if (checkpointsParent == null)
        {
            GameObject found = GameObject.Find("Checkpoints");
            if (found != null) checkpointsParent = found.transform;
        }

        if (trafficLight == null) trafficLight = FindAnyObjectByType<TrafficLight>();
        if (trafficLight != null)
            trafficLight.WentGreen += OnGreen;
        else
            Debug.LogError("Finish: no TrafficLight found. The race timer will not start.", this);

        if (checkpointsParent == null || checkpointsParent.childCount == 0)
        {
            Debug.LogError("Finish: no checkpoints found. Assign 'Checkpoints Parent'. Laps will not be counted.", this);
            return;
        }

        foreach (Transform child in checkpointsParent)
        {
            if (!child.TryGetComponent(out Checkpoint checkpoint))
                checkpoint = child.gameObject.AddComponent<Checkpoint>();

            checkpoint.PlayerEntered += OnCheckpointEntered;
            checkpoints.Add(checkpoint);
        }
    }

    private void Start()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null && player.TryGetComponent(out car))
        {
            carStartPosition = car.position;
            carStartRotation = car.rotation;
        }
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current[resetKey].wasPressedThisFrame)
            ResetRace();
    }

    /// <summary>Car back to its start position, laps and timer reset. The timer starts again on green.</summary>
    public void ResetRace()
    {
        CurrentLapCount = 0;
        NextCheckpointIndex = 0;
        Timer.ResetTimer();
        startLapOnExit = false;
        if (trafficLight != null) trafficLight.Restart();

        if (car != null)
        {
            car.linearVelocity = Vector3.zero;
            car.angularVelocity = Vector3.zero;
            car.position = carStartPosition;
            car.rotation = carStartRotation;
            car.transform.SetPositionAndRotation(carStartPosition, carStartRotation);
        }
    }

    private void OnDestroy()
    {
        if (trafficLight != null) trafficLight.WentGreen -= OnGreen;

        foreach (Checkpoint checkpoint in checkpoints)
            if (checkpoint != null)
                checkpoint.PlayerEntered -= OnCheckpointEntered;
    }

    private void OnGreen()
    {
        // The race starts now, wherever the car is
        NextCheckpointIndex = 0;
        startLapOnExit = false;
        Timer.StartTimer();
    }

    private void OnCheckpointEntered(Checkpoint checkpoint)
    {
        if (NextCheckpointIndex < checkpoints.Count && checkpoints[NextCheckpointIndex] == checkpoint)
            NextCheckpointIndex++;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsPlayer(other)) return;

        bool firstColliderIn = carCollidersInside.Count == 0;
        carCollidersInside.Add(other);
        if (!firstColliderIn || !Timer.IsRunning) return;

        if (checkpoints.Count == 0 || NextCheckpointIndex < checkpoints.Count)
        {
            // Missed a checkpoint (or drove back over the line): no time, lap restarts on exit
            Debug.Log($"Lap not counted: passed {NextCheckpointIndex}/{checkpoints.Count} checkpoints.");
            LapNotCounted?.Invoke(NextCheckpointIndex, checkpoints.Count);
            startLapOnExit = true;
            return;
        }

        float lapTime = Timer.StopTimer();
        CurrentLapCount++;
        startLapOnExit = true;

        bool newBest = lapTime < GameManager.BestTime || GameManager.BestTime == 0f;
        if (newBest)
            GameManager.SetBestTime(lapTime);

        LapCompleted?.Invoke(lapTime, newBest);

        if (RaceFinished)
            Debug.Log("Race Finished!");
    }

    private void OnTriggerExit(Collider other)
    {
        if (!IsPlayer(other)) return;

        carCollidersInside.Remove(other);
        if (carCollidersInside.Count > 0 || RaceFinished || !startLapOnExit) return;

        // Car fully left the line after a lap: start a fresh lap
        startLapOnExit = false;
        NextCheckpointIndex = 0;
        Timer.StartTimer();
    }
}
