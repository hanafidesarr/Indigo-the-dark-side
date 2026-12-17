#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(NPCWandererDialogue))]
public class NPCWandererDialogueEditor : Editor
{
    public override void OnInspectorGUI()
    {
        if (target == null || serializedObject == null) return;

        NPCWandererDialogue npc = (NPCWandererDialogue)target;
        if (npc == null) return;

        serializedObject.Update();

        EditorGUILayout.Space(5);
        EditorGUILayout.HelpBox("Sistem NPC Patroli & Dialog Dinamis.\nCentang 'Tanpa Modal (Hanya Teks Subtitle)' agar dialog tampil sebagai teks saja (Warga = Kuning Jeruk, Player = Putih).", MessageType.Info);
        EditorGUILayout.Space(5);

        // Modal / Subtitle Toggle
        EditorGUILayout.LabelField("Pengaturan Tampilan Dialog", EditorStyles.boldLabel);
        SerializedProperty disableModalProp = serializedObject.FindProperty("disableDialogueModal");
        if (disableModalProp != null)
        {
            EditorGUILayout.PropertyField(disableModalProp, new GUIContent("Tanpa Modal / Hanya Teks Subtitle (Checkbox)"));
        }
        SerializedProperty enableTypingProp = serializedObject.FindProperty("enableTypingEffect");
        if (enableTypingProp != null)
        {
            EditorGUILayout.PropertyField(enableTypingProp, new GUIContent("Efek Mengetik / Typing (Checkbox)"));
            if (enableTypingProp.boolValue)
            {
                SerializedProperty typingSpeedProp = serializedObject.FindProperty("typingSpeed");
                if (typingSpeedProp != null)
                {
                    EditorGUILayout.PropertyField(typingSpeedProp, new GUIContent("Kecepatan Typing (detik/huruf)"));
                }
            }
        }
        SerializedProperty npcColorProp = serializedObject.FindProperty("npcTextColor");
        if (npcColorProp != null)
        {
            EditorGUILayout.PropertyField(npcColorProp, new GUIContent("Warna Teks Warga / Lawan Bicara"));
        }
        SerializedProperty playerColorProp = serializedObject.FindProperty("playerTextColor");
        if (playerColorProp != null)
        {
            EditorGUILayout.PropertyField(playerColorProp, new GUIContent("Warna Teks Player"));
        }

        EditorGUILayout.Space(5);

        // Movement Mode
        EditorGUILayout.LabelField("Mode Pergerakan", EditorStyles.boldLabel);
        SerializedProperty stayInPlaceProp = serializedObject.FindProperty("stayInPlace");
        if (stayInPlaceProp != null)
        {
            EditorGUILayout.PropertyField(stayInPlaceProp, new GUIContent("Diam di Tempat (Stay In Place)"));
        }
        SerializedProperty skipSnapProp = serializedObject.FindProperty("skipSnapToGround");
        if (skipSnapProp != null)
        {
            EditorGUILayout.PropertyField(skipSnapProp, new GUIContent("Jangan Tarik ke Tanah (Duduk di Gubuk/Kursi)"));
        }

        SerializedProperty useWaypointsProp = serializedObject.FindProperty("useWaypoints");
        EditorGUILayout.PropertyField(useWaypointsProp, new GUIContent("Gunakan Waypoints? (Checkbox)"));

        if (useWaypointsProp.boolValue)
        {
            EditorGUILayout.PropertyField(serializedObject.FindProperty("waypoints"), true);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("loopWaypoints"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("waypointStoppingDistance"));
        }
        else
        {
            EditorGUILayout.PropertyField(serializedObject.FindProperty("wanderRadius"), new GUIContent("Radius Jalan Acak (Wander)"));
        }

        EditorGUILayout.Space(5);
        EditorGUILayout.LabelField("Kecepatan & Perilaku", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("moveSpeed"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("waitTimeAtPoint"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("rotationSpeed"));

        EditorGUILayout.Space(5);
        EditorGUILayout.LabelField("Animasi & Model", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("animator"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("walkBoolParameter"));
        SerializedProperty walkAnimSpeedProp = serializedObject.FindProperty("walkAnimSpeed");
        if (walkAnimSpeedProp != null)
        {
            EditorGUILayout.PropertyField(walkAnimSpeedProp, new GUIContent("Kecepatan Animasi Jalan"));
        }

        EditorGUILayout.Space(5);
        EditorGUILayout.LabelField("Deteksi Pemain & Trigger", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("triggerDistance"), new GUIContent("Jarak Deteksi Otomatis"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("triggerOnProximity"), new GUIContent("Trigger Dekat"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("triggerOnTouch"), new GUIContent("Trigger Sentuh (Collider)"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("triggerOnClick"), new GUIContent("Trigger Klik / Tap"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("dialogueCooldown"), new GUIContent("Cooldown Dialog (detik)"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("leaveDistanceToResume"), new GUIContent("Jarak Menjauh"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("playerTransform"));

        EditorGUILayout.Space(5);
        EditorGUILayout.LabelField("Menatap Pemain", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("lookAtPlayerWhileTalking"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("lookAtTurnSpeed"));

        EditorGUILayout.Space(5);
        EditorGUILayout.LabelField("Dialog Dinamis (Default)", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("sequenceMode"), new GUIContent("Mode Urutan Dialog"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("dialogues"), true);

        EditorGUILayout.Space(6);
        EditorGUILayout.LabelField("Suara Dalam Hati Player (Setelah Dialog)", EditorStyles.boldLabel);
        SerializedProperty postMonoProp = serializedObject.FindProperty("postDialogueMonologue");
        if (postMonoProp != null)
        {
            EditorGUILayout.PropertyField(postMonoProp, new GUIContent("Teks Suara Dalam Hati"));
        }
        SerializedProperty postMonoDurProp = serializedObject.FindProperty("postDialogueMonologueDuration");
        if (postMonoDurProp != null)
        {
            EditorGUILayout.PropertyField(postMonoDurProp, new GUIContent("Durasi Tampil (detik)"));
        }

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("Multi-Event Dialogue Sets (GlobalStoryFlags)", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Tambahkan beberapa paket dialog berbeda untuk 1 karakter sesuai event/flag cerita (GlobalStoryFlags).\n" +
            "Paket dengan Priority tertinggi yang syarat Required Flag-nya terpenuhi akan otomatis diputar. Jika tidak ada yang cocok, memakai Dialogues default di atas.",
            MessageType.None);
        SerializedProperty eventSetsProp = serializedObject.FindProperty("eventDialogueSets");
        if (eventSetsProp != null)
        {
            EditorGUILayout.PropertyField(eventSetsProp, new GUIContent("Event Dialogue Sets"), true);
        }

        EditorGUILayout.Space(5);
        EditorGUILayout.LabelField("Audio & Event", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("audioSource"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("onDialogueStart"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("onDialogueEnd"));

        serializedObject.ApplyModifiedProperties();

        if (Application.isPlaying)
        {
            EditorGUILayout.Space(10);
            if (GUILayout.Button("Uji Coba Dialog Sekarang (Play Mode)", GUILayout.Height(30)))
            {
                npc.TriggerDialogue();
            }
        }
    }
}

[InitializeOnLoad]
public static class KarhutlaEditorVillageNPCSync
{
    static KarhutlaEditorVillageNPCSync()
    {
        EditorApplication.delayCall += RunSync;
        UnityEditor.SceneManagement.EditorSceneManager.sceneOpened += (_, __) => EditorApplication.delayCall += RunSync;
    }

    private static void RunSync()
    {
        if (Application.isPlaying) return;
        // DINONAKTIFKAN sesuai aturan GEMINI.md: daftar Paint Trees & Paint Details di Terrain sudah FIXED oleh user.
        KarhutlaStoryPrologue[] instances = Object.FindObjectsByType<KarhutlaStoryPrologue>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < instances.Length; i++)
        {
            if (instances[i] != null && instances[i].gameObject.scene.IsValid() && instances[i].gameObject.scene.isLoaded)
            {
                instances[i].EnsureAllVillageNPCsInEditor();
            }
        }
    }

    private static void EnsureDesaPSXTreesAssigned()
    {
        const string terrainAssetPath = "Assets/CUSTOM/Terrain/Karthulia_Desa_TerrainData.asset";
        TerrainData terrainData = AssetDatabase.LoadAssetAtPath<TerrainData>(terrainAssetPath);
        if (terrainData == null) return;

        const string outFolder = "Assets/CUSTOM/Scenes/Karthulia/Nature/Trees";
        const string matFolder = "Assets/CUSTOM/Scenes/Karthulia/Nature/Trees/Materials";
        const string meshFolder = "Assets/CUSTOM/Scenes/Karthulia/Nature/Trees/Meshes";
        if (!AssetDatabase.IsValidFolder(outFolder)) return;
        if (!AssetDatabase.IsValidFolder(matFolder)) AssetDatabase.CreateFolder(outFolder, "Materials");
        if (!AssetDatabase.IsValidFolder(meshFolder)) AssetDatabase.CreateFolder(outFolder, "Meshes");

        var specs = new (string prefabName, string fbxPath, string texPath, bool alphaCutout, float targetHeightMeters)[]
        {
            (
                "Pohon_Desa_PSX_Daun",
                "Assets/CUSTOM/kampung gajah/TREE/leaf-tree-ps1-low-poly (1)/source/tree_leaf.fbx",
                "Assets/CUSTOM/kampung gajah/TREE/leaf-tree-ps1-low-poly (1)/textures/tree2_tex.png",
                true,
                6.5f
            ),
            (
                "Pohon_Desa_PSX_Pinus",
                "Assets/CUSTOM/kampung gajah/TREE/psxps1-style-pine-tree/source/PineTreeFull.fbx",
                "Assets/CUSTOM/kampung gajah/TREE/psxps1-style-pine-tree/textures/Tree1wTrunk.png",
                true,
                7.5f
            ),
            (
                "Pohon_Desa_LowPoly",
                "Assets/CUSTOM/Prefab/tree-low-poly-lowpoly/source/Tree 1 and 2.fbx",
                "Assets/CUSTOM/Prefab/tree-low-poly-lowpoly/textures/Tree.png",
                true,
                6.0f
            )
        };

        var existingList = new System.Collections.Generic.List<TreePrototype>(terrainData.treePrototypes ?? new TreePrototype[0]);
        bool changed = false;

        for (int i = 0; i < specs.Length; i++)
        {
            var s = specs[i];
            string prefabPath = $"{outFolder}/{s.prefabName}.prefab";
            string meshPath = $"{meshFolder}/{s.prefabName}_Baked.asset";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);

            // Unity Terrain Paint Trees membutuhkan MeshFilter + MeshRenderer langsung di ROOT prefab
            // dengan skala meter yang benar & pivot di dasar batang (y = 0).
            bool needsRebuild = prefab == null
                || prefab.GetComponent<MeshFilter>() == null
                || prefab.GetComponent<MeshRenderer>() == null
                || prefab.GetComponent<MeshFilter>().sharedMesh == null;

            if (needsRebuild)
            {
                GameObject srcFbx = AssetDatabase.LoadAssetAtPath<GameObject>(s.fbxPath);
                if (srcFbx == null) continue;

                // 1. Pastikan Material mobile-friendly dengan tekstur aslinya
                string matPath = $"{matFolder}/M_{s.prefabName}.mat";
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null)
                {
                    Shader shader = Shader.Find(s.alphaCutout ? "Legacy Shaders/Transparent/Cutout/Diffuse" : "Legacy Shaders/Diffuse");
                    if (shader == null) shader = Shader.Find("Standard");
                    mat = new Material(shader);
                    mat.name = $"M_{s.prefabName}";
                    Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(s.texPath);
                    if (tex != null) mat.mainTexture = tex;
                    if (s.alphaCutout && mat.HasProperty("_Cutoff")) mat.SetFloat("_Cutoff", 0.4f);
                    mat.color = Color.white;
                    mat.enableInstancing = true;
                    AssetDatabase.CreateAsset(mat, matPath);
                }
                else
                {
                    mat.enableInstancing = true;
                    EditorUtility.SetDirty(mat);
                }

                // 2. Gabungkan seluruh child mesh FBX menjadi 1 Mesh datar, tegak, pivot di bawah (y = 0), tinggi ~targetHeightMeters
                GameObject tempFbx = Object.Instantiate(srcFbx);
                tempFbx.transform.position = Vector3.zero;
                tempFbx.transform.rotation = Quaternion.identity;
                tempFbx.transform.localScale = Vector3.one;

                MeshFilter[] filters = tempFbx.GetComponentsInChildren<MeshFilter>(true);
                var combines = new System.Collections.Generic.List<CombineInstance>();
                for (int f = 0; f < filters.Length; f++)
                {
                    if (filters[f] == null || filters[f].sharedMesh == null) continue;
                    // Untuk "Tree 1 and 2.fbx" yang punya 2 pohon terpisah, ambil pohon pertama saja jika ada >1 mesh terpisah jauh
                    if (s.prefabName == "Pohon_Desa_LowPoly" && combines.Count > 0 && filters[f].transform.localPosition.sqrMagnitude > 1f)
                        continue;

                    Mesh m = filters[f].sharedMesh;
                    Matrix4x4 matx = tempFbx.transform.worldToLocalMatrix * filters[f].transform.localToWorldMatrix;
                    for (int sub = 0; sub < m.subMeshCount; sub++)
                    {
                        combines.Add(new CombineInstance
                        {
                            mesh = m,
                            subMeshIndex = sub,
                            transform = matx
                        });
                    }
                }
                Object.DestroyImmediate(tempFbx);

                if (combines.Count == 0) continue;

                Mesh bakedMesh = new Mesh();
                bakedMesh.name = $"{s.prefabName}_Baked";
                bakedMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                bakedMesh.CombineMeshes(combines.ToArray(), true, true);
                bakedMesh.RecalculateBounds();

                // Normalisasi ukuran ke tinggi target (meter) & geser pivot tepat ke dasar batang (x=center, y=min, z=center)
                Bounds b = bakedMesh.bounds;
                float currentH = Mathf.Max(0.001f, b.size.y);
                float scaleFactor = s.targetHeightMeters / currentH;
                Vector3 pivotOffset = new Vector3(b.center.x, b.min.y, b.center.z);

                Vector3[] verts = bakedMesh.vertices;
                for (int v = 0; v < verts.Length; v++)
                {
                    verts[v] = (verts[v] - pivotOffset) * scaleFactor;
                }
                bakedMesh.vertices = verts;
                bakedMesh.RecalculateBounds();

                Mesh existingMesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                if (existingMesh != null) AssetDatabase.DeleteAsset(meshPath);
                AssetDatabase.CreateAsset(bakedMesh, meshPath);

                // 3. Buat Prefab FLAT dengan MeshFilter + MeshRenderer di ROOT (100% kompatibel dengan Terrain Paint Trees!)
                GameObject flatRoot = new GameObject(s.prefabName);
                MeshFilter rootMf = flatRoot.AddComponent<MeshFilter>();
                rootMf.sharedMesh = bakedMesh;

                MeshRenderer rootMr = flatRoot.AddComponent<MeshRenderer>();
                rootMr.sharedMaterial = mat;
                rootMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rootMr.receiveShadows = false;

                if (prefab != null) AssetDatabase.DeleteAsset(prefabPath);
                prefab = PrefabUtility.SaveAsPrefabAsset(flatRoot, prefabPath);
                Object.DestroyImmediate(flatRoot);
                changed = true;
            }

            if (prefab == null) continue;

            bool alreadyInTerrain = false;
            for (int t = 0; t < existingList.Count; t++)
            {
                if (existingList[t].prefab == prefab || (existingList[t].prefab != null && existingList[t].prefab.name == s.prefabName))
                {
                    existingList[t].prefab = prefab;
                    alreadyInTerrain = true;
                    break;
                }
            }

            if (!alreadyInTerrain)
            {
                existingList.Add(new TreePrototype
                {
                    prefab = prefab,
                    bendFactor = 0.25f
                });
                changed = true;
            }
        }

        if (changed)
        {
            terrainData.treePrototypes = existingList.ToArray();
            terrainData.RefreshPrototypes();
            EditorUtility.SetDirty(terrainData);
            AssetDatabase.SaveAssets();
            Debug.Log("[Karhutla] 3 Prefab Pohon PSX Desa (flat root mesh + skala meter) siap & terdaftar di Paint Trees Terrain_Desa!");
        }
    }
}
#endif
