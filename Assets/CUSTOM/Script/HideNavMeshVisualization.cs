#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.AI;

public static class HideNavMeshVisualization
{
    [MenuItem("Tools/Navigation/Hide NavMesh Visualization")]
    public static void Hide()
    {
        NavMeshVisualizationSettings.showNavigation = 0;

        UnityEditor.SceneView.RepaintAll();

        UnityEngine.Debug.Log("NavMesh visualization dimatikan.");
    }
}
#endif