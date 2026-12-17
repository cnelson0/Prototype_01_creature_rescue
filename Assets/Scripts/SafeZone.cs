using UnityEngine;

public class SafeZone : MonoBehaviour
{
    // player is standing inside when picking up.
    private void OnTriggerStay(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (GameManager.Instance.State != GameState.Playing) return;

        FirstPersonController.Instance.DeliverCarried();   // does nothing if not carrying
    }
}
