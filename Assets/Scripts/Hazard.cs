using UnityEngine;

public class Hazard : MonoBehaviour
{
    [SerializeField] private string deathReason = "Touched a hazard";

    // Optional: if this hazard is a SpikeTrap, it only hurts while the spikes are up.
    private SpikeTrap trap;

    private void Awake() => trap = GetComponent<SpikeTrap>();

    private void OnTriggerEnter(Collider other) => TryKill(other);
    private void OnTriggerStay(Collider other) => TryKill(other);

    private void TryKill(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (GameManager.Instance.State != GameState.Playing) return;
        if (trap != null && !trap.IsDangerous) return;

        FirstPersonController.Instance.Die(deathReason);
    }
}
