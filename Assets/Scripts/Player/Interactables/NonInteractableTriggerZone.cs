using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class NonInteractableTriggerZone : MonoBehaviour
{
    public event Action<Collider> TriggerEntered;

    private void OnTriggerEnter(Collider other)
    {
        TriggerEntered?.Invoke(other);
    }
}
