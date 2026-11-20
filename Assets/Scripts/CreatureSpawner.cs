using System.Collections;
using UnityEngine;

public class CreatureSpawner : MonoBehaviour
{
    public static CreatureSpawner Instance { get; private set; }

    [SerializeField] private Creature creaturePrefab;
    [Tooltip("Empty objects placed in different areas of the level")]
    [SerializeField] private Transform[] creatureLocations;
    [Tooltip("Extra spots that only become possible once Stage 2 has started")]
    [SerializeField] private Transform[] stage2ExtraLocations;
    [SerializeField] private float delayBetweenCreatures = 2f;
    [SerializeField] private bool avoidSameLocationTwice = true;

    public Creature Current { get; private set; }

    private int lastIndex = -1;

    private void Awake() { Instance = this; }
    private void OnEnable() { Creature.Rescued += OnCreatureRescued; }
    private void OnDisable() { Creature.Rescued -= OnCreatureRescued; }

    private void Start()
    {
        GameManager.Instance.StateChanged += OnStateChanged;
        StartCoroutine(SpawnAfterDelay());
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.StateChanged -= OnStateChanged;
    }

    private void OnCreatureRescued(Creature creature)
    {
        if (creature != Current) return;
        Current = null;

        if (GameManager.Instance.State == GameState.Playing)
            StartCoroutine(SpawnAfterDelay());
    }

    private void OnStateChanged(GameState state)
    {
        if (state == GameState.Playing) return;
        StopAllCoroutines();
        if (Current != null) Destroy(Current.gameObject);
        Current = null;
    }

    private IEnumerator SpawnAfterDelay()
    {
        yield return new WaitForSeconds(delayBetweenCreatures);

        if (GameManager.Instance.State != GameState.Playing) yield break;
        if (creatureLocations == null || creatureLocations.Length == 0 || creaturePrefab == null)
        {
            Debug.LogWarning("CreatureSpawner: assign the creature prefab and locations.");
            yield break;
        }

        int index = PickIndex();
        Transform spot = GetLocation(index);
        Current = Instantiate(creaturePrefab, spot.position, spot.rotation);
        lastIndex = index;
    }

    // Stage 1 uses creatureLocations. In Stage 2 the extra locations are added to the list.
    private int LocationCount
    {
        get
        {
            int extra = GameManager.Instance.Stage >= 2 && stage2ExtraLocations != null
                ? stage2ExtraLocations.Length : 0;
            return creatureLocations.Length + extra;
        }
    }

    private Transform GetLocation(int index)
    {
        if (index < creatureLocations.Length) return creatureLocations[index];
        return stage2ExtraLocations[index - creatureLocations.Length];
    }

    private int PickIndex()
    {
        int count = LocationCount;
        if (count == 1 || !avoidSameLocationTwice)
            return Random.Range(0, count);

        int index;
        do { index = Random.Range(0, count); }
        while (index == lastIndex);
        return index;
    }
}
