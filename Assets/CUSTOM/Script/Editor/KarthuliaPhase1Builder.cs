#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Builder otomatis untuk Elemen Fase 1 Karthulia (Alur Revisi Prolog):
/// 1. Meja Perkakas & Item Cutter (itemID = 4) di Perkemahan (X: 53.5, Z: 14.5).
/// 2. Gerbang Besi Berantai (InteractObject, itemID = 4) di Jalur Setapak (X: 17.5, Z: 44.0).
/// 3. Pagar Modular Seragam (Pagar_TrailA) Kiri & Kanan (Anti-Stuck & Continuous Sliding).
/// 4. Pelebaran Trigger Jurang (Cube_Jurang_Trigger) selebar 38 meter (Anti-Softlock Fall Zone).
/// </summary>
public static class KarthuliaPhase1Builder
{
    private const string MaterialBark = "Assets/CUSTOM/Material/M_Bark_Mahoni.mat";
    private const string CutterPrefabPath = "Assets/HorrorEyes/HE Project/Prefabs/Items/Cutter.prefab";

    [MenuItem("Horror Tools/Storyline/Bangun Pagar, Gerbang Berantai & Cutter (Fase 1)", priority = 206)]
    public static void BuildPhase1Elements()
    {
        var activeScene = EditorSceneManager.GetActiveScene();
        if (!activeScene.name.Contains("Karthulia"))
        {
            EditorUtility.DisplayDialog("Peringatan", "Buka scene Karthulia terlebih dahulu sebelum menjalankan setup ini!", "OK");
            return;
        }

        Terrain hutanTerrain = GameObject.Find("Terrain_Hutan")?.GetComponent<Terrain>();
        if (hutanTerrain == null) hutanTerrain = Terrain.activeTerrain;

        Material barkMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialBark);
        if (barkMat == null) barkMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/CUSTOM/Material/Wood light.mat");

        // 1. Perlebar Cube_Jurang_Trigger (Anti-Softlock)
        SetupExpandedCliffTrigger(hutanTerrain);

        // 2. Buat Meja Perkakas & Letakkan Cutter di Perkemahan
        SetupCutterAndCampTable(hutanTerrain, barkMat);

        // 3. Bangun Gerbang Besi Berantai di Jalur Setapak
        GameObject gateObj = SetupChainedIronGate(hutanTerrain);

        // 4. Bangun Pagar Modular Trail A (Anti-Stuck, Continuous Sliding, Funneling ke Jurang)
        SetupTrailFences(hutanTerrain, barkMat);

        // 5. Tandai Scene Kotor & Simpan
        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Debug.Log("[KarthuliaPhase1Builder] Berhasil mengkonfigurasi Meja Cutter, Gerbang Berantai, Pagar Anti-Stuck, dan Trigger Jurang 38m di Karthulia!");
        EditorUtility.DisplayDialog("Sukses!", 
            "Setup Fase 1 Selesai!\n\n" +
            "1. Cutter & Meja Perkakas terpasang di perkemahan (X: 53.5, Z: 14.5).\n" +
            "2. Gerbang Besi Berantai (InteractObject itemID=4) melintang di Z: 44.0.\n" +
            "3. Pagar modular Pagar_TrailA tersambung anti-stuck memandu dari camp ke jurang.\n" +
            "4. Trigger Jurang (Cube_Jurang_Trigger) diperlebar 38m menutupi seluruh bibir tebing.",
            "OK");
    }

    private static void SetupExpandedCliffTrigger(Terrain terrain)
    {
        GameObject cliffObj = GameObject.Find("Cube_Jurang_Trigger");
        if (cliffObj == null)
        {
            Debug.LogWarning("[KarthuliaPhase1Builder] Cube_Jurang_Trigger tidak ditemukan di scene!");
            return;
        }

        Undo.RecordObject(cliffObj.transform, "Expand Cliff Trigger");
        // Posisi tengah bibir jurang di X: 45, Z: 67
        float groundY = terrain != null ? terrain.SampleHeight(new Vector3(45f, 0f, 67f)) + terrain.transform.position.y : 4.5f;
        cliffObj.transform.position = new Vector3(45f, groundY + 1.5f, 67f);
        cliffObj.transform.rotation = Quaternion.Euler(0f, 15f, 0f); // Selaras dengan bibir lereng jurang
        cliffObj.transform.localScale = new Vector3(38f, 5f, 8f); // Sangat lebar mencakup seluruh bentang jatuh

        BoxCollider bc = cliffObj.GetComponent<BoxCollider>();
        if (bc != null)
        {
            Undo.RecordObject(bc, "Configure Cliff Collider");
            bc.isTrigger = true;
            bc.size = Vector3.one;
        }
    }

    private static void SetupCutterAndCampTable(Terrain terrain, Material woodMat)
    {
        GameObject envFolder = GameObject.Find("--- [7. ENVIRONMENT (EDIT HERE)] ---");
        GameObject basecamp = GameObject.Find("Zona1_Basecamp_Shelter");
        Transform parent = basecamp != null ? basecamp.transform : (envFolder != null ? envFolder.transform : null);

        Vector3 tablePos = new Vector3(53.5f, 0f, 14.5f);
        float groundY = terrain != null ? terrain.SampleHeight(tablePos) + terrain.transform.position.y : 4.3f;
        tablePos.y = groundY + 0.38f;

        // 1. Meja Kayu Perkakas
        GameObject table = GameObject.Find("Meja_Peralatan_Kemah");
        if (table == null)
        {
            table = GameObject.CreatePrimitive(PrimitiveType.Cube);
            table.name = "Meja_Peralatan_Kemah";
            if (parent != null) table.transform.SetParent(parent, true);
        }
        Undo.RecordObject(table.transform, "Setup Camp Table");
        table.transform.position = tablePos;
        table.transform.localScale = new Vector3(1.2f, 0.75f, 0.8f);
        table.transform.rotation = Quaternion.Euler(0f, 12f, 0f);
        if (woodMat != null) table.GetComponent<Renderer>().sharedMaterial = woodMat;

        // 2. Lentera Cahaya Kecil di Meja
        GameObject lanternLight = GameObject.Find("Light_Meja_Cutter");
        if (lanternLight == null)
        {
            lanternLight = new GameObject("Light_Meja_Cutter");
            lanternLight.transform.SetParent(table.transform, false);
            lanternLight.transform.localPosition = new Vector3(0f, 0.65f, 0f);
            Light l = lanternLight.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1.0f, 0.78f, 0.45f);
            l.range = 3.5f;
            l.intensity = 1.3f;
            l.shadows = LightShadows.None;
        }

        // 3. Item Cutter
        GameObject cutter = GameObject.Find("Item_Cutter_Kemah");
        if (cutter == null)
        {
            GameObject cutterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CutterPrefabPath);
            if (cutterPrefab != null)
            {
                cutter = (GameObject)PrefabUtility.InstantiatePrefab(cutterPrefab);
                cutter.name = "Item_Cutter_Kemah";
            }
            else
            {
                cutter = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cutter.name = "Item_Cutter_Kemah";
            }
            if (parent != null) cutter.transform.SetParent(parent, true);
        }
        Undo.RecordObject(cutter.transform, "Setup Cutter Position");
        cutter.transform.position = new Vector3(53.5f, groundY + 0.80f, 14.5f);
        cutter.transform.localScale = new Vector3(0.85f, 0.85f, 0.85f);
        cutter.transform.rotation = Quaternion.Euler(90f, 45f, 0f); // Rebah mendatar di atas meja
        cutter.tag = "Interact";
        cutter.layer = 8; // Layer 8: Items/Interact
    }

    private static GameObject SetupChainedIronGate(Terrain terrain)
    {
        GameObject envFolder = GameObject.Find("--- [7. ENVIRONMENT (EDIT HERE)] ---");
        GameObject gateRoot = GameObject.Find("Gerbang_Besi_Terantai");
        if (gateRoot == null)
        {
            gateRoot = new GameObject("Gerbang_Besi_Terantai");
            if (envFolder != null) gateRoot.transform.SetParent(envFolder.transform, true);
        }

        Vector3 gateCenter = new Vector3(17.5f, 0f, 44.0f);
        float groundY = terrain != null ? terrain.SampleHeight(gateCenter) + terrain.transform.position.y : 4.5f;
        gateCenter.y = groundY;
        gateRoot.transform.position = gateCenter;
        gateRoot.transform.rotation = Quaternion.Euler(0f, -87.5f, 0f); // Melintang memotong jalur

        Material ironMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/CUSTOM/Material/metal.mat");
        if (ironMat == null) ironMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/CUSTOM/Material/M_Rock_Forest.mat");

        // Tiang Kiri & Kanan
        CreateOrUpdateGatePost(gateRoot.transform, "Tiang_Gerbang_Kiri", new Vector3(-2.1f, 1.6f, 0f), ironMat);
        CreateOrUpdateGatePost(gateRoot.transform, "Tiang_Gerbang_Kanan", new Vector3(2.1f, 1.6f, 0f), ironMat);

        // Palang Atas
        GameObject header = gateRoot.transform.Find("Palang_Atas_Gerbang")?.gameObject;
        if (header == null)
        {
            header = GameObject.CreatePrimitive(PrimitiveType.Cube);
            header.name = "Palang_Atas_Gerbang";
            header.transform.SetParent(gateRoot.transform, false);
        }
        header.transform.localPosition = new Vector3(0f, 3.1f, 0f);
        header.transform.localScale = new Vector3(4.3f, 0.22f, 0.22f);
        if (ironMat != null) header.GetComponent<Renderer>().sharedMaterial = ironMat;

        // Daun Gerbang Kiri & Kanan
        CreateOrUpdateGateLeaf(gateRoot.transform, "Daun_Gerbang_Kiri", new Vector3(-1.0f, 1.5f, 0f), ironMat);
        CreateOrUpdateGateLeaf(gateRoot.transform, "Daun_Gerbang_Kanan", new Vector3(1.0f, 1.5f, 0f), ironMat);

        // Rantai & Gembok (InteractObject dengan itemID = 4)
        GameObject chainObj = gateRoot.transform.Find("Rantai_Gembok")?.gameObject;
        if (chainObj == null)
        {
            chainObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            chainObj.name = "Rantai_Gembok";
            chainObj.transform.SetParent(gateRoot.transform, false);
        }
        chainObj.transform.localPosition = new Vector3(0f, 1.5f, 0f);
        chainObj.transform.localScale = new Vector3(0.55f, 0.55f, 0.35f);
        chainObj.tag = "Interact";
        chainObj.layer = 8;

        InteractObject io = chainObj.GetComponent<InteractObject>();
        if (io == null) io = chainObj.AddComponent<InteractObject>();
        io.m_itemToInteractId = 4; // Cutter
        io.m_useOneTime = true;
        io.m_removeItemAfterUse = true;

        return gateRoot;
    }

    private static void CreateOrUpdateGatePost(Transform parent, string name, Vector3 localPos, Material mat)
    {
        GameObject post = parent.Find(name)?.gameObject;
        if (post == null)
        {
            post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            post.name = name;
            post.transform.SetParent(parent, false);
        }
        post.transform.localPosition = localPos;
        post.transform.localScale = new Vector3(0.32f, 1.6f, 0.32f);
        if (mat != null) post.GetComponent<Renderer>().sharedMaterial = mat;
    }

    private static void CreateOrUpdateGateLeaf(Transform parent, string name, Vector3 localPos, Material mat)
    {
        GameObject leaf = parent.Find(name)?.gameObject;
        if (leaf == null)
        {
            leaf = GameObject.CreatePrimitive(PrimitiveType.Cube);
            leaf.name = name;
            leaf.transform.SetParent(parent, false);
        }
        leaf.transform.localPosition = localPos;
        leaf.transform.localScale = new Vector3(1.95f, 2.8f, 0.12f);
        if (mat != null) leaf.GetComponent<Renderer>().sharedMaterial = mat;
    }

    private static void SetupTrailFences(Terrain terrain, Material woodMat)
    {
        GameObject fenceRoot = GameObject.Find("Pagar_Jalan_Hutan");
        if (fenceRoot == null)
        {
            GameObject env = GameObject.Find("--- [7. ENVIRONMENT (EDIT HERE)] ---");
            fenceRoot = new GameObject("Pagar_Jalan_Hutan");
            if (env != null) fenceRoot.transform.SetParent(env.transform, true);
        }

        // Koordinat Jalur Kiri (Dari dekat camp -> Gerbang Kiri -> Bibir Jurang)
        Vector3[] leftFenceNodes = new Vector3[]
        {
            new Vector3(45.0f, 0f, 22.0f),
            new Vector3(37.0f, 0f, 28.0f),
            new Vector3(28.0f, 0f, 33.0f),
            new Vector3(20.0f, 0f, 38.0f),
            new Vector3(15.6f, 0f, 44.0f), // Menempel pilar gerbang kiri
            new Vector3(16.5f, 0f, 49.0f),
            new Vector3(21.0f, 0f, 54.0f),
            new Vector3(27.0f, 0f, 58.0f),
            new Vector3(34.0f, 0f, 62.0f),
            new Vector3(40.0f, 0f, 65.0f)  // Funnel bibir jurang kiri (tertanam di tebing)
        };

        // Koordinat Jalur Kanan (Dari dekat camp -> Gerbang Kanan -> Bibir Jurang)
        Vector3[] rightFenceNodes = new Vector3[]
        {
            new Vector3(49.0f, 0f, 18.0f),
            new Vector3(41.0f, 0f, 24.0f),
            new Vector3(32.0f, 0f, 29.0f),
            new Vector3(24.0f, 0f, 34.0f),
            new Vector3(19.4f, 0f, 44.0f), // Menempel pilar gerbang kanan
            new Vector3(20.2f, 0f, 49.0f),
            new Vector3(25.0f, 0f, 53.0f),
            new Vector3(31.0f, 0f, 57.0f),
            new Vector3(38.0f, 0f, 61.0f),
            new Vector3(48.0f, 0f, 65.0f)  // Funnel bibir jurang kanan (tertanam di tebing)
        };

        BuildFenceSegments(fenceRoot.transform, "Pagar_Kiri", leftFenceNodes, terrain, woodMat);
        BuildFenceSegments(fenceRoot.transform, "Pagar_Kanan", rightFenceNodes, terrain, woodMat);
    }

    private static void BuildFenceSegments(Transform parent, string prefix, Vector3[] nodes, Terrain terrain, Material woodMat)
    {
        for (int i = 0; i < nodes.Length - 1; i++)
        {
            Vector3 p1 = nodes[i];
            Vector3 p2 = nodes[i + 1];

            float y1 = terrain != null ? terrain.SampleHeight(p1) + terrain.transform.position.y : 4.4f;
            float y2 = terrain != null ? terrain.SampleHeight(p2) + terrain.transform.position.y : 4.4f;

            p1.y = y1;
            p2.y = y2;

            Vector3 mid = (p1 + p2) * 0.5f;
            mid.y += 0.55f; // Naik setengah tinggi pagar

            Vector3 dir = p2 - p1;
            float length = dir.magnitude;
            if (length < 0.1f) continue;

            Quaternion rot = Quaternion.LookRotation(dir);

            string segName = $"{prefix}_{i + 1}";
            GameObject seg = parent.Find(segName)?.gameObject;
            if (seg == null)
            {
                seg = new GameObject(segName);
                seg.transform.SetParent(parent, true);
            }

            Undo.RecordObject(seg.transform, "Setup Fence Segment");
            seg.transform.position = mid;
            seg.transform.rotation = rot;
            seg.transform.localScale = Vector3.one;

            // BoxCollider licin & overlap 20cm untuk anti-stuck
            BoxCollider bc = seg.GetComponent<BoxCollider>();
            if (bc == null) bc = seg.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.40f, 1.2f, length + 0.25f);
            bc.center = Vector3.zero;

            // 2 Tiang Silinder
            CreateFencePost(seg.transform, "Tiang_1", new Vector3(0f, 0f, -length * 0.48f), woodMat);
            CreateFencePost(seg.transform, "Tiang_2", new Vector3(0f, 0f, length * 0.48f), woodMat);

            // 2 Palang Kayu Horizontal
            CreateFenceRail(seg.transform, "Palang_Atas", new Vector3(0f, 0.25f, 0f), length, woodMat);
            CreateFenceRail(seg.transform, "Palang_Bawah", new Vector3(0f, -0.15f, 0f), length, woodMat);
        }
    }

    private static void CreateFencePost(Transform parent, string name, Vector3 localPos, Material mat)
    {
        GameObject post = parent.Find(name)?.gameObject;
        if (post == null)
        {
            post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            post.name = name;
            post.transform.SetParent(parent, false);
            // Hapus collider bawaan child agar kolisi murni dikelola parent BoxCollider yang licin
            Collider col = post.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
        }
        post.transform.localPosition = localPos;
        post.transform.localScale = new Vector3(0.13f, 0.55f, 0.13f);
        post.transform.localRotation = Quaternion.identity;
        if (mat != null) post.GetComponent<Renderer>().sharedMaterial = mat;
    }

    private static void CreateFenceRail(Transform parent, string name, Vector3 localPos, float length, Material mat)
    {
        GameObject rail = parent.Find(name)?.gameObject;
        if (rail == null)
        {
            rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rail.name = name;
            rail.transform.SetParent(parent, false);
            Collider col = rail.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
        }
        rail.transform.localPosition = localPos;
        rail.transform.localScale = new Vector3(0.08f, 0.12f, length);
        rail.transform.localRotation = Quaternion.identity;
        if (mat != null) rail.GetComponent<Renderer>().sharedMaterial = mat;
    }
}
#endif
