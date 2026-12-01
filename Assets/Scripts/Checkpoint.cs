using System;
using UnityEngine;

/// <summary>
/// A trigger the car must pass through during a lap. Finish adds this automatically
/// to every child of its checkpoints parent, so you don't have to add it by hand.
/// </summary>
[RequireComponent(typeof(Collider))]
public class Checkpoint : MonoBehaviour
{
    public event Action<Checkpoint> PlayerEntered;

    private void OnTriggerEnter(Collider other)
    {
        if (Finish.IsPlayer(other))
            PlayerEntered?.Invoke(this);
    }
}
