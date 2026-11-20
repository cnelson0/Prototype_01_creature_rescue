using UnityEngine;
using UnityEngine.AI;

/// A creature that walks between waypoints (Patrol), runs after the player when it
/// notices them (Chase), and costs the player a life when it catches them (Attack).
/// Its model (Assets/Resources/Monster/MonsterPSX.fbx) is loaded when the game starts.
[RequireComponent(typeof(NavMeshAgent))]
public class Stalker : MonoBehaviour
{
    private enum State { Patrol, Chase, Attack }

    [Header("Patrol")]
    [SerializeField] private Transform[] waypoints;
    [SerializeField] private float patrolSpeed = 2.5f;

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

    private NavMeshAgent agent;
    private AudioSource audioSource;
    private Animation anim;
    private string currentAnim;
    private State state = State.Patrol;
    private int waypointIndex;
    private Vector3 lastSeenPosition;
    private float lastSeenTime;
    private float attackEndTime;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 1f;

        LoadModel();
    }

    private void Start() => StartPatrol();

    private void Update()
    {
        if (!agent.isOnNavMesh) return;   // not placed on the walkable area yet

        // Freeze (and stand still) when the game is over.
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
        agent.speed = patrolSpeed;
        PlayAnim("Walk");
        if (waypoints != null && waypoints.Length > 0)
            agent.SetDestination(waypoints[waypointIndex].position);
    }

    private void NextWaypoint()
    {
        if (waypoints == null || waypoints.Length == 0) return;
        waypointIndex = (waypointIndex + 1) % waypoints.Length;
        agent.SetDestination(waypoints[waypointIndex].position);
    }

    private void StartChase()
    {
        state = State.Chase;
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

        // Line of sight: the first thing the ray hits must be the player, not a wall.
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

        // The FBX also contains Blender's bone-shape helper meshes (WGT_...). Hide those
        // and put the monster texture on everything else.
        foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
        {
            if (r.name.StartsWith("WGT_")) r.enabled = false;
            else if (skin != null) r.sharedMaterial = skin;
        }

        // The model is imported with a Legacy rig, so its clips play through an Animation component.
        anim = model.GetComponent<Animation>();
        if (anim == null) anim = model.AddComponent<Animation>();
        if (anim.GetClipCount() == 0)
        {
            foreach (AnimationClip clip in Resources.LoadAll<AnimationClip>("Monster/MonsterPSX"))
                if (!clip.name.StartsWith("__preview__")) anim.AddClip(clip, clip.name);
        }
    }

    /// Plays the clip whose name contains the key: "Walk", "Run", "Attack" or "Idle".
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
