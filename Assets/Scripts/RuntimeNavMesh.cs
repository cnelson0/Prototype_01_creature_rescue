using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

/// Builds the NavMesh (the walkable area the Stalker uses) when the game starts,
/// and builds it again when Stage 2 switches on its extra walls.
public class RuntimeNavMesh : MonoBehaviour
{
    private NavMeshSurface surface;

    private void Start()
    {
        surface = gameObject.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.All;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;   // walls and ground
        surface.BuildNavMesh();

        GameManager.Instance.StageChanged += OnStageChanged;
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.StageChanged -= OnStageChanged;
    }

    private void OnStageChanged(int stage) => surface.BuildNavMesh();
}
