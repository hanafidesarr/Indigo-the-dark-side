#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// One-shot: memastikan CapsuleCollider batang pada prefab pohon Terrain_Desa_Karthulia
/// berukuran pas (r=0.35m) dan memaksa PhysX TerrainCollider me-rebuild cache tree colliders
/// (RefreshPrototypes -> tc.terrainData = null -> tc.terrainData = td).
/// - TIDAK mengubah daftar treePrototypes, detailPrototypes, maupun jumlah/posisi pohon & grass.
/// </summary>
[InitializeOnLoad]
public static class KarthuliaDesaGrassAndTreesAutoSetup
{
    private const string LogPrefix = "[DesaTreeColliders] ";
    private const string DonePrefKey = "NSN_Karthulia_RebuildTreeColliderCache_v2";
    private const string MovePlayerDoneKey = "NSN_Karthulia_MovePlayerNearGubukPetani_v1";

    static KarthuliaDesaGrassAndTreesAutoSetup()
    {
        EditorApplication.delayCall += TryRebuildTreeColliders;
        EditorApplication.delayCall += TryMovePlayerNearGubukPetani;
    }

    private static void TryMovePlayerNearGubukPetani()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying || BuildPipeline.isBuildingPlayer)
            return;

        if (EditorPrefs.GetBool(MovePlayerDoneKey, false))
            return;

        Transform playerTr = null;
        KarhutlaStoryPrologue prologue = Object.FindFirstObjectByType<KarhutlaStoryPrologue>(FindObjectsInactive.Include);
        if (prologue != null && prologue.playerTransform != null)
            playerTr = prologue.playerTransform;
        if (playerTr == null)
        {
            PlayerController pc = Object.FindFirstObjectByType<PlayerController>(FindObjectsInactive.Include);
            if (pc != null) playerTr = pc.transform;
        }
        if (playerTr == null)
        {
            GameObject tagged = GameObject.FindWithTag("Player");
            if (tagged != null) playerTr = tagged.transform;
        }
        if (playerTr == null)
            return;

        GameObject petaniObj = GameObject.Find("NPC_Interactive_Character_petani");
        GameObject gubukObj = GameObject.Find("Gubuk_Sawah_Petani deket hutan");
        Vector3 targetFocus = petaniObj != null
            ? petaniObj.transform.position
            : (gubukObj != null ? gubukObj.transform.position : new Vector3(464.35f, 6.5f, 109.34f));

        // Tempatkan Player ~4.5m di depan gubuk & petani (menghadap langsung ke petani)
        Vector3 newPos = new Vector3(targetFocus.x, targetFocus.y, targetFocus.z - 4.5f);
        Terrain desaTerrain = FindDesaTerrain();
        if (desaTerrain != null)
        {
            float groundY = desaTerrain.SampleHeight(newPos) + desaTerrain.transform.position.y;
            newPos.y = groundY + 1.05f;
        }

        Undo.RecordObject(playerTr, "Move Player Near Gubuk & Petani");
        playerTr.position = newPos;

        Vector3 lookDir = targetFocus - newPos;
        lookDir.y = 0f;
        if (lookDir.sqrMagnitude > 0.001f)
            playerTr.rotation = Quaternion.LookRotation(lookDir.normalized, Vector3.up);

        EditorUtility.SetDirty(playerTr);
        UnityEngine.SceneManagement.Scene scene = playerTr.gameObject.scene;
        if (scene.IsValid() && scene.isLoaded)
        {
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        }

        EditorPrefs.SetBool(MovePlayerDoneKey, true);
        Debug.Log(LogPrefix + $"Player dipindahkan ke dekat Gubuk & Petani di {newPos} (menghadap {targetFocus}) dan scene disimpan!");
    }

    private static void TryRebuildTreeColliders()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying || BuildPipeline.isBuildingPlayer)
            return;

        if (EditorPrefs.GetBool(DonePrefKey, false))
            return;

        Terrain desaTerrain = FindDesaTerrain();
        if (desaTerrain == null || desaTerrain.terrainData == null)
            return;

        TerrainData td = desaTerrain.terrainData;
        TreePrototype[] protos = td.treePrototypes ?? new TreePrototype[0];
        int updatedPrefabs = 0;

        for (int i = 0; i < protos.Length; i++)
        {
            if (protos[i] == null || protos[i].prefab == null) continue;
            string prefabPath = AssetDatabase.GetAssetPath(protos[i].prefab);
            if (string.IsNullOrEmpty(prefabPath) || !prefabPath.EndsWith(".prefab")) continue;

            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            if (root == null) continue;

            try
            {
                CapsuleCollider col = root.GetComponent<CapsuleCollider>();
                if (col == null) col = root.AddComponent<CapsuleCollider>();

                float treeHeight = 7.0f;
                MeshFilter mf = root.GetComponentInChildren<MeshFilter>(true);
                if (mf != null && mf.sharedMesh != null && mf.sharedMesh.bounds.size.y > 0.5f)
                {
                    treeHeight = mf.sharedMesh.bounds.size.y;
                }

                col.isTrigger = false;
                col.direction = 1;
                col.radius = 0.35f;
                col.height = Mathf.Max(2.0f, treeHeight * 0.85f);
                col.center = new Vector3(0f, col.height * 0.5f, 0f);

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                updatedPrefabs++;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // 1. Refresh prototypes DULU agar TerrainData membaca CapsuleCollider terbaru
        td.RefreshPrototypes();
        EditorUtility.SetDirty(td);
        AssetDatabase.SaveAssets();

        // 2. Baru paksa PhysX TerrainCollider rebuild cache tree colliders via reassign terrainData
        TerrainCollider tc = desaTerrain.GetComponent<TerrainCollider>();
        if (tc != null)
        {
            SerializedObject so = new SerializedObject(tc);
            SerializedProperty prop = so.FindProperty("m_EnableTreeColliders");
            if (prop != null && !prop.boolValue)
            {
                prop.boolValue = true;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            tc.enabled = true;
            tc.terrainData = null;
            tc.terrainData = td;
            EditorUtility.SetDirty(tc);
        }

        desaTerrain.Flush();

        EditorPrefs.SetBool(DonePrefKey, true);
        Debug.Log(LogPrefix + $"Cache PhysX Tree Colliders berhasil di-rebuild untuk {updatedPrefabs} prefab pohon (r=0.35m) di Terrain_Desa_Karthulia!");
    }

    private static Terrain FindDesaTerrain()
    {
        Terrain[] terrains = Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < terrains.Length; i++)
        {
            if (terrains[i] != null && terrains[i].name.Contains("Desa"))
                return terrains[i];
        }
        return null;
    }
}
#endif
