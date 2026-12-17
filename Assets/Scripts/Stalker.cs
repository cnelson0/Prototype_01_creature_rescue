using UnityEngine;
using UnityEngine.AI;


[RequireComponent(typeof(NavMeshAgent))]
public class Stalker : MonoBehaviour
{
    private enum State { Patrol, Chase, Attack }

    [Header("Patrol")]
    [SerializeField] private Transform[] waypoints;
    [SerializeField] private float patrolSpeed = 2.5f;
    [Tooltip("If it hasn't moved for this many seconds while patrolling, it skips to the next waypoint")]
    [SerializeField] private float stuckTime = 3f;

    [Header("Detection")]
    [Tooltip("How far it can see the player (needs a clear line of sight)")]
    [SerializeField] private float sightRange = 14f;
    [Tooltip("Total viewing angle in front of it")]
    [SerializeField] private float viewAngle = 140f;
    [Tooltip("Inside this distance it notices the player even without line of sight")]
    [SerializeField] private float closeRange = 3f;
    [Tooltip("How long it keeps chasing after losing sight of the player")]
    [SerializeField] private float loseSightTime = 4f;

    [Header("Chase and attack")]
    [Tooltip("The player walks at 5, or 3 while carrying a creature")]
    [SerializeField] private float chaseSpeed = 4f;
    [SerializeField] private float attackRange = 1.6f;
    [Tooltip("After an attack it pauses this long, and can't hit again until it is over")]
    [SerializeField] private float attackCooldown = 2f;
    [SerializeField] private string deathReason = "Caught by the stalker!";

    [Header("Model")]
    [Tooltip("Material with the monster texture, applied to the model")]
    [SerializeField] private Material skin;

    [Header("Audio (optional)")]
    [SerializeField] private AudioClip spotSound;
    [SerializeField] private AudioClip attackSound;

    /// True while at least one stalker is chasing or attacking the player
    public static bool IsChasingPlayer => chasingCount > 0;
    private static int chasingCount;   // shared by every stalker
    private bool isChasing;            // this stalker only

    private NavMeshAgent agent;
    private AudioSource audioSource;
    private Animation anim;
    private string currentAnim;
    private State state = State.Patrol;
    private int waypointIndex;
    private Vector3 lastSeenPosition;
    private float lastSeenTime;
    private float attackEndTime;
    private Vector3 stuckCheckPosition;
    private float stuckCheckTime;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 1f;

        LoadModel();
    }

    private void Start() => StartPatrol();

    // Runs when the stalker is switched off or the scene reloads
    private void OnDisable() => SetChasing(false);

    /// Keeps the shared count right
    private void SetChasing(bool chasing)
    {
        if (chasing == isChasing) return;
        isChasing = chasing;
        chasingCount += chasing ? 1 : -1;
    }

    private void Update()
    {
        if (!agent.isOnNavMesh) return;   // not placed on the walkable area yet
        if (GameManager.Instance.IsPaused) return;   // frozen in place while the game is paused

        // Freeze when the game is over.
        agent.isStopped = GameManager.Instance.State != GameState.Playing;
        if (agent.isStopped)
        {
            PlayAnim("Idle");
            return;
        }

        bool seesPlayer = CanSeePlayer();
        if (seesPlayer)
        {
            lastSeenPosition = FirstPersonController.Instance.transform.position;
            lastSeenTime = Time.time;
        }

        switch (state)
        {
            case State.Patrol:
                if (seesPlayer) StartChase();
                else if (!agent.pathPending && agent.remainingDistance < 0.5f) NextWaypoint();
                else CheckIfStuck();
                break;

            case State.Chase:
                agent.SetDestination(lastSeenPosition);   // runs to where it last saw the player
                if (Time.time - lastSeenTime > loseSightTime) StartPatrol();
                else if (seesPlayer && PlayerDistance() <= attackRange) StartAttack();
                break;

            case State.Attack:
                if (Time.time >= attackEndTime) StartPatrol();
                break;
        }
    }

    // ---------- State changes ----------

    private void StartPatrol()
    {
        state = State.Patrol;
        SetChasing(false);
        agent.speed = patrolSpeed;
        ResetStuckCheck();
        PlayAnim("Walk");
        if (waypoints != null && waypoints.Length > 0)
            agent.SetDestination(waypoints[waypointIndex].position);
    }

    private void NextWaypoint()
    {
        if (waypoints == null || waypoints.Length == 0) return;
        waypointIndex = (waypointIndex + 1) % waypoints.Length;
        agent.SetDestination(waypoints[waypointIndex].position);
        ResetStuckCheck();
    }

    /// if it has barely moved, give up on this waypoint and go to the next.
    private void CheckIfStuck()
    {
        if (Time.time - stuckCheckTime < stuckTime) return;

        float moved = Vector3.Distance(transform.position, stuckCheckPosition);
        if (moved < 0.3f)
        {
            Debug.Log($"Stalker: stuck near waypoint {waypointIndex}, skipping to the next one.");
            NextWaypoint();
        }
        ResetStuckCheck();
    }

    private void ResetStuckCheck()
    {
        stuckCheckPosition = transform.position;
        stuckCheckTime = Time.time;
    }

    private void StartChase()
    {
        state = State.Chase;
        SetChasing(true);
        agent.speed = chaseSpeed;
        PlayAnim("Run");
        Play(spotSound);
    }

    private void StartAttack()
    {
        state = State.Attack;
        attackEndTime = Time.time + attackCooldown;
        agent.ResetPath();   // stand still during the pause
        PlayAnim("Attack", WrapMode.ClampForever);
        Play(attackSound);

        // Same Die() the spikes use, so the 1 second invulnerability stops double damage.
        FirstPersonController.Instance.Die(deathReason);
    }

    // ---------- Detection ----------

    private float PlayerDistance()
    {
        return Vector3.Distance(transform.position, FirstPersonController.Instance.transform.position);
    }

    private bool CanSeePlayer()
    {
        Vector3 playerPos = FirstPersonController.Instance.transform.position;
        Vector3 eye = transform.position;   // the capsule's centre is roughly eye height
        Vector3 toPlayer = playerPos - eye;
        float distance = toPlayer.magnitude;

        if (distance <= closeRange) return true;    // very close: it notices you
        if (distance > sightRange) return false;
        if (Vector3.Angle(transform.forward, toPlayer) > viewAngle * 0.5f) return false;

        // Line of sight
        if (Physics.Raycast(eye, toPlayer.normalized, out RaycastHit hit, distance, ~0, QueryTriggerInteraction.Ignore))
            return hit.collider.CompareTag("Player");
        return false;
    }

    // ---------- Model and animation ----------

    private void LoadModel()
    {
        GameObject prefab = Resources.Load<GameObject>("Monster/MonsterPSX");
        if (prefab == null)
        {
            Debug.LogWarning("Stalker: Assets/Resources/Monster/MonsterPSX.fbx was not found.");
            return;
        }

        GameObject model = Instantiate(prefab, transform);
        model.transform.localPosition = new Vector3(0f, -agent.baseOffset, 0f);   // feet on the floor
        model.transform.localRotation = Quaternion.identity;

        foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
        {
            if (r.name.StartsWith("WGT_")) r.enabled = false;
            else if (skin != null) r.sharedMaterial = skin;
        }

        // animation component
        anim = model.GetComponent<Animation>();
        if (anim == null) anim = model.AddComponent<Animation>();
        if (anim.GetClipCount() == 0)
        {
            foreach (AnimationClip clip in Resources.LoadAll<AnimationClip>("Monster/MonsterPSX"))
                if (!clip.name.StartsWith("__preview__")) anim.AddClip(clip, clip.name);
        }
    }

    /// Walk, run, attack or idle.
    private void PlayAnim(string key, WrapMode mode = WrapMode.Loop)
    {
        if (anim == null || key == currentAnim) return;
        currentAnim = key;

        foreach (AnimationState clip in anim)
        {
            if (!clip.name.Contains(key)) continue;
            clip.wrapMode = mode;
            anim.CrossFade(clip.name, 0.2f);
            return;
        }
    }

    private void Play(AudioClip clip)
    {
        if (clip != null) audioSource.PlayOneShot(clip);
    }
}
