#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using Unity.AI.Navigation;

public static class FindNavMeshSurfaces
{
    [MenuItem("Tools/Navigation/Find All NavMesh Surfaces")]
    public static void FindAll()
    {
        NavMeshSurface[] surfaces =
            Object.FindObjectsByType<NavMeshSurface>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );

        Debug.Log($"========== NAVMESH SURFACES: {surfaces.Length} ==========");

        if (surfaces.Length == 0)
        {
            Debug.Log("Tidak ada NavMeshSurface di scene aktif.");
            return;
        }

        foreach (NavMeshSurface surface in surfaces)
        {
            Debug.Log(
                $"NavMeshSurface ditemukan:\n" +
                $"GameObject : {surface.gameObject.name}\n" +
                $"Path       : {GetHierarchyPath(surface.transform)}\n" +
                $"Active     : {surface.gameObject.activeInHierarchy}",
                surface.gameObject
            );
        }

        Debug.Log("================================================");
    }

    private static string GetHierarchyPath(Transform current)
    {
        string path = current.name;

        while (current.parent != null)
        {
            current = current.parent;
            path = current.name + "/" + path;
        }

        return path;
    }
}
#endif