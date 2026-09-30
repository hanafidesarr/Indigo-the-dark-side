using UnityEngine;
using Unity.AI.Navigation;

public class ClearNavMesh : MonoBehaviour
{
    public NavMeshSurface surface;

    [ContextMenu("Clear NavMesh")]
    void Start()
    {
        if (surface != null)
        {
            surface.RemoveData();
            Debug.Log("NavMesh berhasil dihapus!");
        }
    }
}