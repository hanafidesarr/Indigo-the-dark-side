#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class TerrainFlattener
{
    [MenuItem("Horror Tools/Terrain/Flatten Base Terrain 50x50", priority = 206)]
    public static void Flatten()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            return;

        string assetPath = "Assets/CUSTOM/Terrain/Base_Terrain_50x50_Data.asset";
        TerrainData td = AssetDatabase.LoadAssetAtPath<TerrainData>(assetPath);
        if (td != null)
        {
            td.size = new Vector3(50f, 15f, 50f);
            int res = td.heightmapResolution;
            float[,] heights = new float[res, res];
            td.SetHeights(0, 0, heights);
            EditorUtility.SetDirty(td);
            AssetDatabase.SaveAssets();
            Debug.Log("[TerrainFlattener] Successfully flattened Base_Terrain_50x50_Data.asset to 0.0f height!");
        }
    }
}
#endif
