using UnityEngine;

public class ConversationLock : MonoBehaviour
{
    [Header("Player Controls")]
    public MonoBehaviour movementScript;

    [Header("Player Physics")]
    public Rigidbody playerRigidbody;

    public void LockPlayer()
    {
        if (movementScript != null)
        {
            movementScript.enabled = false;
        }

        if (playerRigidbody != null)
        {
            playerRigidbody.linearVelocity = Vector3.zero;
            playerRigidbody.angularVelocity = Vector3.zero;
            playerRigidbody.isKinematic = true;
        }
    }

    public void UnlockPlayer()
    {
        if (playerRigidbody != null)
        {
            playerRigidbody.isKinematic = false;
        }

        if (movementScript != null)
        {
            movementScript.enabled = true;
        }
    }
}
