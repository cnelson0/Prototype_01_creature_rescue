using UnityEngine;

/// Replaces MovingHazard. The spikes run a repeating cycle:
/// Hidden -> Warning (shake) -> Raised (instant strike) -> Retracting -> Hidden.
/// Hazard.cs still takes the life; it only does so while IsDangerous is true.
public class SpikeTrap : MonoBehaviour
{
    private enum Phase { Hidden, Warning, Raised, Retracting }

    [Header("Timing in seconds (tune the difficulty here)")]
    [Tooltip("Extra wait before the first cycle, so traps don't all strike together")]
    [SerializeField] private float startDelay = 0f;
    [SerializeField] private float hiddenTime = 2.5f;
    [SerializeField] private float warningTime = 0.8f;
    [SerializeField] private float raisedTime = 0.6f;
    [SerializeField] private float retractTime = 0.5f;

    [Header("Movement")]
    [Tooltip("How far the spikes travel up from their hidden position (world space)")]
    [SerializeField] private Vector3 raiseOffset = new Vector3(0f, 1.55f, 0f);
    [Tooltip("How far the spikes jitter during the warning")]
    [SerializeField] private float shakeAmount = 0.08f;

    [Header("Audio (optional)")]
    [SerializeField] private AudioClip warningSound;
    [SerializeField] private AudioClip strikeSound;

    /// True only while the spikes are fully up. Hazard.cs checks this.
    public bool IsDangerous => phase == Phase.Raised;

    private AudioSource audioSource;
    private Vector3 hiddenPosition;
    private Phase phase = Phase.Hidden;
    private float timer;

    private void Awake()
    {
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 1f;   // 3D sound: louder when the player is close
    }

    private void Start()
    {
        hiddenPosition = transform.position;
        timer = startDelay + hiddenTime;
    }

    private void Update()
    {
        if (GameManager.Instance.State != GameState.Playing) return;

        timer -= Time.deltaTime;

        switch (phase)
        {
            case Phase.Hidden:
                if (timer <= 0f) SetPhase(Phase.Warning, warningTime);
                break;

            case Phase.Warning:
                transform.position = hiddenPosition + Random.insideUnitSphere * shakeAmount;
                if (timer <= 0f) SetPhase(Phase.Raised, raisedTime);   // strike: snaps up in one frame
                break;

            case Phase.Raised:
                if (timer <= 0f) SetPhase(Phase.Retracting, retractTime);
                break;

            case Phase.Retracting:
                float t = 1f - Mathf.Clamp01(timer / retractTime);
                transform.position = Vector3.Lerp(hiddenPosition + raiseOffset, hiddenPosition, t);
                if (timer <= 0f) SetPhase(Phase.Hidden, hiddenTime);
                break;
        }
    }

    private void SetPhase(Phase newPhase, float duration)
    {
        phase = newPhase;
        timer = duration;

        if (newPhase == Phase.Warning) Play(warningSound);
        if (newPhase == Phase.Raised)
        {
            transform.position = hiddenPosition + raiseOffset;
            Play(strikeSound);
        }
        if (newPhase == Phase.Hidden) transform.position = hiddenPosition;
    }

    private void Play(AudioClip clip)
    {
        if (clip != null) audioSource.PlayOneShot(clip);
    }
}
