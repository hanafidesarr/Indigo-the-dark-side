#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// DINONAKTIFKAN sesuai aturan proyek:
/// JANGAN pernah otomatis menyuntikkan model pohon ke tab "Paint Trees" atau model detail/grass ke tab "Paint Details".
/// User menambahkan sendiri secara manual lewat Inspector Unity Terrain.
/// </summary>
public static class TerrainPrototypeInjector
{
    public static void InjectAll()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            return;

        // Bangun ulang prefab alam di disk saja tanpa menyentuh TerrainData.treePrototypes / detailPrototypes
        KarthuliaNatureBuilder.BuildAllNaturePrefabs();
        Debug.Log("[TerrainPrototypeInjector] Injeksi otomatis ke Paint Trees & Paint Details dinonaktifkan sesuai aturan proyek.");
    }
}
#endif
