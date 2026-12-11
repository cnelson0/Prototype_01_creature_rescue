using System;
using UnityEngine;

/// A trapped dog the player carries to the safe zone.
///
/// Prototype III: the dog is animated by its Animator (DogController), which has three states:
///   Idle    - waiting to be found
///   Carried - while the player holds it
///   Rescued - after it reaches the safe zone (it is set down, wags its tail, then disappears)
public class Creature : MonoBehaviour
{
    /// Fired when this creature is delivered to the safe zone.
    public static event Action<Creature> Rescued;

    [Tooltip("Seconds the dog stays at the safe zone playing its Rescued animation")]
    [SerializeField] private float rescuedSeconds = 1.5f;

    public bool IsCarried { get; private set; }

    private Collider[] colliders;
    private Vector3 homePosition;
    private Quaternion homeRotation;
    private bool delivered;
    private Animator animator;

    private void Awake()
    {
        colliders = GetComponentsInChildren<Collider>();
        homePosition = transform.position;
        homeRotation = transform.rotation;
        animator = GetComponentInChildren<Animator>();   // on the dog model inside the prefab
    }

    // --- Trigger: tells the player a creature is close enough to pick up ---
    private void OnTriggerEnter(Collider other)
    {
        if (IsCarried || !other.CompareTag("Player")) return;
        FirstPersonController.Instance.CreatureInReach = this;
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (FirstPersonController.Instance.CreatureInReach == this)
            FirstPersonController.Instance.CreatureInReach = null;
    }

    public void PickUp(FirstPersonController player)
    {
        IsCarried = true;
        SetCollidersEnabled(false);

        transform.SetParent(player.CarryPoint);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;

        player.SetCarried(this);
        PlayAnimation("Carried");
    }

    /// Player died while carrying: put the creature back where it started.
    public void ReturnHome()
    {
        IsCarried = false;
        transform.SetParent(null);
        transform.SetPositionAndRotation(homePosition, homeRotation);
        SetCollidersEnabled(true);
        PlayAnimation("Idle");
    }

    /// Reached the safe zone: counts as rescued.
    public void Deliver()
    {
        if (delivered) return;
        delivered = true;

        GameManager.Instance.RegisterRescue();
        Rescued?.Invoke(this);

        // Set the dog down on the floor (the ground is at y = 0), upright, and celebrate.
        Vector3 position = transform.position;
        transform.SetParent(null);
        transform.position = new Vector3(position.x, 0f, position.z);
        transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
        PlayAnimation("Rescued");

        Destroy(gameObject, rescuedSeconds);   // removed after the animation has had time to play
    }

    /// Cross-fades to a state in DogController ("Idle", "Carried" or "Rescued").
    private void PlayAnimation(string stateName)
    {
        if (animator != null) animator.CrossFade(stateName, 0.2f);
    }

    private void SetCollidersEnabled(bool enabled)
    {
        foreach (Collider c in colliders) c.enabled = enabled;
    }
}
