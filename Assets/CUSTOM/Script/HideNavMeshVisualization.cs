#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.AI;

public static class HideNavMeshVisualization
{
    [MenuItem("Tools/Navigation/Hide NavMesh Visualization")]
    public static void Hide()
    {
#pragma warning disable CS0618
        NavMeshVisualizationSettings.showNavigation = 0;
#pragma warning restore CS0618

        UnityEditor.SceneView.RepaintAll();

        UnityEngine.Debug.Log("NavMesh visualization dimatikan.");
    }
}
#endif
