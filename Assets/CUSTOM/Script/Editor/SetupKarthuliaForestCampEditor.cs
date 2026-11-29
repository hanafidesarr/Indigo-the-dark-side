using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

public class SetupKarthuliaForestCampEditor
{
    [MenuItem("Horror Tools/Scene/★ Setup Karthulia Forest Camp in MainMenu ★", priority = 95)]
    public static void SetupForestCamp()
    {
        string scenePath = "Assets/HorrorEyes/HE Project/Scenes/MainMenu.unity";
        var currentScene = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
        if (currentScene.path != scenePath)
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scenePath);
        }

        GameObject karthuliaRoot = GameObject.Find("Karthulia");
        if (karthuliaRoot == null)
        {
            // Cari di hierarki
            foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
            {
                if (go.name == "Karthulia" && go.transform.parent != null && (go.transform.parent.name == "LEVELS" || go.transform.parent.name.Contains("Level")))
                {
                    karthuliaRoot = go;
                    break;
                }
            }
        }

        if (karthuliaRoot == null)
        {
            Debug.LogError("[ForestCamp] GameObject 'Karthulia' tidak ditemukan di scene MainMenu!");
            return;
        }

        Undo.RegisterFullObjectHierarchyUndo(karthuliaRoot, "Setup Karthulia Forest Camp");

        // 1. Bersihkan modul sekolah lama di bawah Karthulia
        List<GameObject> childrenToDestroy = new List<GameObject>();
        for (int i = 0; i < karthuliaRoot.transform.childCount; i++)
        {
            Transform child = karthuliaRoot.transform.GetChild(i);
            if (child.name.Contains("School") || child.name.Contains("Lights"))
            {
                childrenToDestroy.Add(child.gameObject);
            }
        }
        foreach (var c in childrenToDestroy)
        {
            Undo.DestroyObjectImmediate(c);
        }

        // 2. Pastikan Campfire ada
        Transform campfire = karthuliaRoot.transform.Find("Campfire_ApiUnggun_Besar");
        if (campfire == null)
        {
            Debug.LogWarning("[ForestCamp] Campfire_ApiUnggun_Besar tidak ditemukan langsung di bawah Karthulia.");
        }
        else
        {
            campfire.localPosition = new Vector3(0, 0, 0); // Posisikan di tengah area camp
            campfire.localScale = new Vector3(0.6f, 0.6f, 0.6f);
        }

        // 3. Buat atau perbarui Ground Tanah Hutan (Hutan_Tanah_Ground)
        Transform groundT = karthuliaRoot.transform.Find("Hutan_Tanah_Ground");
        GameObject groundGO;
        if (groundT == null)
        {
            groundGO = GameObject.CreatePrimitive(PrimitiveType.Plane);
            groundGO.name = "Hutan_Tanah_Ground";
            Undo.RegisterCreatedObjectUndo(groundGO, "Create Forest Ground");
            groundGO.transform.SetParent(karthuliaRoot.transform, false);
        }
        else
        {
            groundGO = groundT.gameObject;
        }

        groundGO.transform.localPosition = new Vector3(0, -0.05f, 0);
        groundGO.transform.localRotation = Quaternion.identity;
        groundGO.transform.localScale = new Vector3(3.5f, 1f, 3.5f); // Area 35m x 35m

        // Lepas collider agar sangat ringan
        Collider col = groundGO.GetComponent<Collider>();
        if (col != null) Object.DestroyImmediate(col);

        // Pasang material tanah hutan
        Material groundMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/CUSTOM/Material/M_ForestCamp_Ground.mat");
        if (groundMat != null)
        {
            MeshRenderer mr = groundGO.GetComponent<MeshRenderer>();
            mr.sharedMaterial = groundMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = true;
        }

        // 4. Buat Container Pepohonan Siluet Sprite
        Transform treesParent = karthuliaRoot.transform.Find("Pepohonan_Siluet_Hutan");
        if (treesParent != null)
        {
            Undo.DestroyObjectImmediate(treesParent.gameObject);
        }

        GameObject treesGO = new GameObject("Pepohonan_Siluet_Hutan");
        Undo.RegisterCreatedObjectUndo(treesGO, "Create Trees Parent");
        treesGO.transform.SetParent(karthuliaRoot.transform, false);
        treesGO.transform.localPosition = Vector3.zero;
        treesGO.transform.localRotation = Quaternion.identity;

        // Load sprite silhouettes
        Sprite s1 = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/CUSTOM/Texture/ForestCamp/tree_pine_silhouette_1.png");
        Sprite s2 = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/CUSTOM/Texture/ForestCamp/tree_pine_silhouette_2.png");
        Sprite s3 = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/CUSTOM/Texture/ForestCamp/tree_spooky_silhouette_3.png");

        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/CUSTOM/Material/M_Tree_Silhouette.mat");

        Sprite[] sprites = new Sprite[] { s1, s2, s3 };

        // Buat susunan pohon di sekeliling api unggun (membentuk formasi kemah di tengah hutan)
        // 14 pohon ring (radius 6m - 14m)
        int treeCount = 14;
        for (int i = 0; i < treeCount; i++)
        {
            float angle = (i / (float)treeCount) * Mathf.PI * 2f;
            float radius = Random.Range(6.5f, 13.5f);
            float posX = Mathf.Cos(angle) * radius;
            float posZ = Mathf.Sin(angle) * radius;

            GameObject treeObj = new GameObject($"Pohon_Siluet_{i + 1}");
            treeObj.transform.SetParent(treesGO.transform, false);
            treeObj.transform.localPosition = new Vector3(posX, 0f, posZ);

            float scale = Random.Range(2.4f, 4.2f);
            treeObj.transform.localScale = new Vector3(scale, scale, scale);

            SpriteRenderer sr = treeObj.AddComponent<SpriteRenderer>();
            sr.sprite = sprites[i % sprites.Length];
            if (spriteMat != null) sr.sharedMaterial = spriteMat;
            sr.color = new Color(0.08f, 0.09f, 0.11f, 1f); // Siluet hitam malam hari

            // Pasang billboard agar selalu menghadap ke camera
            treeObj.AddComponent<BillboardFaceCamera>();
        }

        // Tandai scene dirty & simpan
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(currentScene);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(currentScene);
        Debug.Log("<color=green>[ForestCamp] Sukses! Lantai tanah hutan dan pepohonan siluet kemah berhasil dibuat di MainMenu!</color>");
    }
}
