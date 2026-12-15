using System.Collections.Generic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

/// <summary>
/// Brake warning zone. While the car is inside, the cockpit and spectator HUDs show the callout.
/// Overlapping zones are fine: the warning stays until the car has left all of them.
/// </summary>
[RequireComponent(typeof(Collider))]
[AutoStaticsCleanup]
public partial class BrakePoints : MonoBehaviour
{
    [Tooltip("Text shown while the car is in this zone, e.g. \"BRAKE - HAIRPIN LEFT\".")]
    [SerializeField] private string callout = "BRAKE";

    private static readonly List<BrakePoints> activeZones = new List<BrakePoints>();

    public static bool PlayerInBrakeZone => activeZones.Count > 0;

    /// <summary>Callout of the most recently entered zone.</summary>
    public static string CurrentCallout => activeZones.Count > 0 ? activeZones[activeZones.Count - 1].callout : "";

    // The car has several colliders; count them so the zone only toggles once per pass
    private readonly HashSet<Collider> carCollidersInside = new HashSet<Collider>();

    private void OnTriggerEnter(Collider other)
    {
        if (!Finish.IsPlayer(other)) return;

        carCollidersInside.Add(other);
        if (carCollidersInside.Count == 1 && !activeZones.Contains(this))
            activeZones.Add(this);
    }

    private void OnTriggerExit(Collider other)
    {
        if (!Finish.IsPlayer(other)) return;

        carCollidersInside.Remove(other);
        if (carCollidersInside.Count == 0)
            activeZones.Remove(this);
    }

    private void OnDisable()
    {
        carCollidersInside.Clear();
        activeZones.Remove(this);
    }
}
