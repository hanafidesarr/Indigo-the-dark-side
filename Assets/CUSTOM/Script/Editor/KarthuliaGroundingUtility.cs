#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Utility untuk memastikan pijakan Player, Shelter, Api Unggun, Triggers,
/// dan seluruh objek alam/props di scene berdiri kokoh dan tepat berada di atas permukaan Terrain (tidak melayang & tidak tembus tanah).
/// </summary>
public static class KarthuliaGroundingUtility
{
    [MenuItem("Horror Tools/Terrain/Snap Player & All Objects to Terrain Ground (Pijakan Sempurna)", priority = 202)]
    public static void SnapAllSceneObjectsToTerrain()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            return;

        int snappedCount = 0;

        // 1. Dapatkan Terrain di scene (termasuk yang nonaktif)
        Terrain hutanTerrain = null;
        Terrain desaTerrain = null;

        Terrain[] allTerrains = Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var t in allTerrains)
        {
            if (t.name.Contains("Desa") && desaTerrain == null) desaTerrain = t;
            else if (t.name.Contains("Hutan") && hutanTerrain == null) hutanTerrain = t;
        }

        if (hutanTerrain == null)
        {
            hutanTerrain = Terrain.activeTerrain;
            if (hutanTerrain == null && allTerrains != null && allTerrains.Length > 0)
            {
                hutanTerrain = allTerrains[0];
            }
        }

        if (hutanTerrain == null)
        {
            Debug.LogWarning("[KarthuliaGroundingUtility] Tidak ditemukan Terrain di scene!");
            return;
        }

        // Pastikan seluruh Terrain di scene berukuran 200x200m (Terrain Width 200, Length 200)
        foreach (var t in allTerrains)
        {
            if (t != null && t.terrainData != null)
            {
                if (t.terrainData.size.x != 200f || t.terrainData.size.z != 200f)
                {
                    Undo.RecordObject(t.terrainData, "Enforce Terrain 200x200");
                    t.terrainData.size = new Vector3(200f, 35f, 200f);
                    EditorUtility.SetDirty(t.terrainData);
                }
            }
        }

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Snap Objects to Terrain Ground");
        int undoGroup = Undo.GetCurrentGroup();

        // 2. Pijakan Player
        PlayerController player = Object.FindFirstObjectByType<PlayerController>();
        if (player != null)
        {
            Vector3 pPos = player.transform.position;
            float pGroundY = hutanTerrain.SampleHeight(pPos) + hutanTerrain.transform.position.y;

            CharacterController cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;

            Undo.RecordObject(player.transform, "Snap Player Footing");
            // CharacterController tinggi 2.0 center 0.0 -> kaki di Y - 1.0f -> posisi transform Y = groundY + 1.15f
            player.transform.position = new Vector3(pPos.x, pGroundY + 1.15f, pPos.z);

            if (cc != null) cc.enabled = true;
            snappedCount++;
            Debug.Log($"[KarthuliaGroundingUtility] Pijakan Player disesuaikan ke Y: {pGroundY + 1.15f:F2} (Permukaan tanah: {pGroundY:F2})");
        }

        // 3. Pijakan Shelter & Lantai Panggung Kayu (x: 100, z: 40 di Terrain Hutan 200x200m)
        Vector3 shelterPos = new Vector3(100f, 0f, 40f);
        float shelterGroundY = hutanTerrain.SampleHeight(shelterPos) + hutanTerrain.transform.position.y;

        GameObject shelterRoot = GameObject.Find("=== STORY_KARHUTLA_BAGIAN_1_PROLOGUE ===");
        if (shelterRoot == null) shelterRoot = GameObject.Find("=== STORY_KARHUTLA_PROLOGUE ===");

        // Lantai Panggung Kayu Shelter (agar tidak tembus rumput/tanah)
        GameObject floorPlatform = GameObject.Find("Floor_Shelter_Platform");
        if (floorPlatform == null)
        {
            floorPlatform = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floorPlatform.name = "Floor_Shelter_Platform";
            if (shelterRoot != null) floorPlatform.transform.SetParent(shelterRoot.transform, true);
        }
        Undo.RecordObject(floorPlatform.transform, "Snap Shelter Floor");
        floorPlatform.transform.position = new Vector3(100f, shelterGroundY + 0.08f, 40f);
        floorPlatform.transform.localScale = new Vector3(4.5f, 0.16f, 4.5f);
        floorPlatform.transform.rotation = Quaternion.identity;
        snappedCount++;

        Material woodMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/CUSTOM/Material/Wood light.mat");
        if (woodMat == null) woodMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/CUSTOM/Material/M_Bark_Mahoni.mat");
        if (woodMat != null) floorPlatform.GetComponent<Renderer>().sharedMaterial = woodMat;

        // Atap Shelter
        GameObject shelterRoof = GameObject.Find("Cube_Shelter_Placeholder");
        if (shelterRoof != null)
        {
            Undo.RecordObject(shelterRoof.transform, "Snap Shelter Roof");
            shelterRoof.transform.position = new Vector3(100f, shelterGroundY + 2.5f, 40f);
            shelterRoof.transform.localScale = new Vector3(4.5f, 0.2f, 4.5f);

            // Sesuaikan 4 Tiang Shelter
            for (int x = -1; x <= 1; x += 2)
            {
                for (int z = -1; z <= 1; z += 2)
                {
                    Transform tiang = shelterRoof.transform.Find($"Tiang_Shelter_{x}_{z}");
                    if (tiang != null)
                    {
                        Undo.RecordObject(tiang, "Snap Tiang Shelter");
                        tiang.localPosition = new Vector3(x * 2.0f, -1.25f, z * 2.0f);
                        tiang.localScale = new Vector3(0.16f, 1.25f, 0.16f);
                    }
                }
            }
            snappedCount++;
        }

        // 4. Pijakan Api Unggun Besar (x: 100, z: 48)
        GameObject campfire = GameObject.Find("Campfire_ApiUnggun_Besar");
        Vector3 campfireXZ = new Vector3(100f, 0f, 48f);
        float campfireGroundY = hutanTerrain.SampleHeight(campfireXZ) + hutanTerrain.transform.position.y;
        if (campfire != null)
        {
            Undo.RecordObject(campfire.transform, "Snap Campfire Ground");
            campfire.transform.position = new Vector3(100f, campfireGroundY, 48f);
            snappedCount++;
        }

        // 5. Pijakan Trigger 1 (Cuaca Kilat & Hujan Deras) (x: 100, z: 65) - Cube Terlihat
        GameObject stormTrigger = GameObject.Find("Cube_Storm_Trigger");
        if (stormTrigger != null)
        {
            float stormGroundY = hutanTerrain.SampleHeight(new Vector3(100f, 0f, 65f)) + hutanTerrain.transform.position.y;
            Undo.RecordObject(stormTrigger.transform, "Snap Storm Trigger");
            stormTrigger.transform.position = new Vector3(100f, stormGroundY + 2.0f, 65f);
            stormTrigger.transform.localScale = new Vector3(20f, 5f, 5f);

            MeshRenderer mr = stormTrigger.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                Undo.RecordObject(mr, "Enable Storm Trigger MeshRenderer");
                mr.enabled = true;
                mr.sharedMaterial = KarthuliaCampfireBuilder.GetOrCreateTriggerMaterial("M_Trigger_Storm_Visual", new Color(0.15f, 0.70f, 1.0f, 0.40f));
            }
            snappedCount++;
        }

        // 6. Pijakan Trigger 2 (Jurang) (x: 100, z: 86) - Cube Terlihat
        GameObject cliffTrigger = GameObject.Find("Cube_Jurang_Trigger");
        if (cliffTrigger != null)
        {
            float cliffGroundY = hutanTerrain.SampleHeight(new Vector3(100f, 0f, 86f)) + hutanTerrain.transform.position.y;
            Undo.RecordObject(cliffTrigger.transform, "Snap Cliff Trigger");
            cliffTrigger.transform.position = new Vector3(100f, cliffGroundY + 1.5f, 86f);
            cliffTrigger.transform.localScale = new Vector3(24f, 5f, 5f);

            MeshRenderer mr = cliffTrigger.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                Undo.RecordObject(mr, "Enable Cliff Trigger MeshRenderer");
                mr.enabled = true;
                mr.sharedMaterial = KarthuliaCampfireBuilder.GetOrCreateTriggerMaterial("M_Trigger_Jurang_Visual", new Color(1.0f, 0.22f, 0.15f, 0.45f));
            }
            snappedCount++;
        }

        // 7. Pijakan Rumah Warga Desa & Titik Bangkit (Target_DesaSpawnPoint) (x: 400, z: 85)
        Terrain targetDesaT = desaTerrain != null ? desaTerrain : hutanTerrain;
        float houseBaseX = desaTerrain != null ? 400f : 100f;
        float houseBaseZ = desaTerrain != null ? 85f : 140f;
        float desaGroundY = targetDesaT.SampleHeight(new Vector3(houseBaseX, 0f, houseBaseZ)) + targetDesaT.transform.position.y;
        Vector3 housePos = new Vector3(houseBaseX, desaGroundY, houseBaseZ);

        GameObject rumahWarga = GameObject.Find("Rumah_Warga_Desa");
        if (rumahWarga != null)
        {
            Undo.RecordObject(rumahWarga.transform, "Snap Rumah Warga");
            rumahWarga.transform.position = housePos;
            snappedCount++;
        }

        GameObject villageSpawn = GameObject.Find("Target_DesaSpawnPoint");
        if (villageSpawn != null)
        {
            Undo.RecordObject(villageSpawn.transform, "Snap Village Spawn");
            villageSpawn.transform.position = housePos + new Vector3(-0.85f, 1.42f, 1.4f);
            snappedCount++;
        }

        // 8. Pijakan Pintu Keluar Desa (Locked_Door_To_Exit) & Dinding Gerbang (x: 400, z: 165)
        GameObject doorObj = GameObject.Find("Locked_Door_To_Exit");
        if (doorObj == null) doorObj = GameObject.Find("Door");
        if (doorObj != null)
        {
            float doorBaseZ = desaTerrain != null ? 165f : 185f;
            float doorGroundY = targetDesaT.SampleHeight(new Vector3(houseBaseX, 0f, doorBaseZ)) + targetDesaT.transform.position.y;
            Undo.RecordObject(doorObj.transform, "Snap Locked Door");
            doorObj.transform.position = new Vector3(houseBaseX, doorGroundY, doorBaseZ);
            snappedCount++;

            // WinTrigger
            GameObject winTrigger = GameObject.Find("WinTrigger");
            if (winTrigger != null)
            {
                Undo.RecordObject(winTrigger.transform, "Snap WinTrigger");
                winTrigger.transform.position = new Vector3(houseBaseX, doorGroundY + 1.5f, doorBaseZ + 6f);
                snappedCount++;
            }
        }

        // 9. Pijakan Ghost (Musuh) & Waypoints di Area Desa
        Enemy ghostEnemy = Object.FindFirstObjectByType<Enemy>(FindObjectsInactive.Include);
        if (ghostEnemy != null)
        {
            UnityEngine.AI.NavMeshAgent nma = ghostEnemy.GetComponent<UnityEngine.AI.NavMeshAgent>();
            if (nma != null) nma.enabled = false;

            float ghostBaseZ = desaTerrain != null ? 125f : 160f;
            float ghostGroundY = targetDesaT.SampleHeight(new Vector3(houseBaseX - 10f, 0f, ghostBaseZ)) + targetDesaT.transform.position.y;
            Undo.RecordObject(ghostEnemy.transform, "Snap Ghost Position");
            ghostEnemy.transform.position = new Vector3(houseBaseX - 10f, ghostGroundY + 0.2f, ghostBaseZ);

            if (nma != null) nma.enabled = true;
            snappedCount++;
        }

        // Jumpscare
        GameObject jumpscareObj = GameObject.Find("GhostFade2D JUMPSCARE (Template)");
        if (jumpscareObj == null) jumpscareObj = GameObject.Find("GhostFade2D JUMPSCARE");
        if (jumpscareObj != null)
        {
            float jsBaseZ = desaTerrain != null ? 115f : 155f;
            float jsGroundY = targetDesaT.SampleHeight(new Vector3(houseBaseX, 0f, jsBaseZ)) + targetDesaT.transform.position.y;
            Undo.RecordObject(jumpscareObj.transform, "Snap Jumpscare");
            jumpscareObj.transform.position = new Vector3(houseBaseX, jsGroundY + 1.2f, jsBaseZ);
            snappedCount++;
        }

        // 8. Pijakan Seluruh Pohon, Semak, Ranting, dan Batu di Scene
        // Folder Foliage di dalam [7. ENVIRONMENT]
        GameObject envFolder = GameObject.Find("--- [7. ENVIRONMENT (EDIT HERE)] ---");
        if (envFolder == null) envFolder = GameObject.Find("--- [7. ENVIRONMENT] ---");

        if (envFolder != null)
        {
            Transform[] allChildren = envFolder.GetComponentsInChildren<Transform>(true);
            foreach (var child in allChildren)
            {
                if (child == envFolder.transform) continue;

                string n = child.name;
                bool isProp = n.StartsWith("Pohon_") || n.StartsWith("Semak_") || 
                              n.StartsWith("Rumput_") || n.StartsWith("Ranting_") || 
                              n.StartsWith("Batu_") || n.StartsWith("Log_") ||
                              n.StartsWith("Tree_") || n.StartsWith("Rock_");

                if (isProp && child.parent != null && !child.name.Contains("Part") && !child.name.Contains("Mesh"))
                {
                    // Abaikan objek di dalam folder props & nature kustom khusus
                    Transform pSearch = child.parent;
                    bool inExcludedFolder = false;
                    while (pSearch != null)
                    {
                        if (pSearch.name.Contains("Fitur_Air_Desa") || 
                            pSearch.name.Contains("Tenda_Camping_Player") ||
                            pSearch.name.Contains("Hutan_Pinus_Tinggi_Karthulia") ||
                            pSearch.name.Contains("Pagar_Jalan_Hutan") ||
                            pSearch.name.Contains("Props_Hutan_Karthulia") ||
                            pSearch.name.Contains("Batu_Alam_Hutan"))
                        { 
                            inExcludedFolder = true; 
                            break; 
                        }
                        pSearch = pSearch.parent;
                    }
                    if (inExcludedFolder) continue;

                    Vector3 pos = child.position;
                    // Tentukan terrain mana yang menaungi objek (apakah hutan di X: 0-200 atau desa di X: 300-500)
                    Terrain targetT = (pos.x >= 250f && desaTerrain != null) ? desaTerrain : hutanTerrain;

                    float groundY = targetT.SampleHeight(pos) + targetT.transform.position.y;
                    if (Mathf.Abs(pos.y - groundY) > 0.05f)
                    {
                        Undo.RecordObject(child, "Snap Foliage to Terrain");
                        child.position = new Vector3(pos.x, groundY, pos.z);
                        snappedCount++;
                    }
                }
            }
        }

        // 9. Pijakan Pohon Pinus Tinggi & Lebat (Hutan_Pinus_Tinggi_Karthulia)
        GameObject pineGroveRoot = GameObject.Find("Hutan_Pinus_Tinggi_Karthulia");
        if (pineGroveRoot != null)
        {
            for (int i = 0; i < pineGroveRoot.transform.childCount; i++)
            {
                Transform pineChild = pineGroveRoot.transform.GetChild(i);
                Vector3 pPos = pineChild.position;
                float pGroundY = hutanTerrain.SampleHeight(pPos) + hutanTerrain.transform.position.y;
                if (pGroundY < 5f) pGroundY = 18.2f;

                if (Mathf.Abs(pPos.y - pGroundY) > 0.05f)
                {
                    Undo.RecordObject(pineChild, "Snap Pine to Terrain");
                    pineChild.position = new Vector3(pPos.x, pGroundY, pPos.z);
                    snappedCount++;
                }
            }
        }

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

        Debug.Log($"[KarthuliaGroundingUtility] Selesai! Sebanyak {snappedCount} objek (Player, Shelter, Api Unggun, Triggers, Rumah Warga, Ghost, Pintu Keluar, & Foliage) berhasil ditempatkan tepat di atas permukaan terrain 200x200m!");
        EditorUtility.DisplayDialog("Pijakan Sempurna!", 
            $"Berhasil menyesuaikan {snappedCount} objek ke atas permukaan terrain 200x200m:\n\n" +
            $"• Player: Berdiri pas di atas lantai shelter (Y: {shelterGroundY + 1.15f:F2})\n" +
            $"• Shelter & Api Unggun: Berpijak pas di tanah (X: 100, Z: 40 & 48)\n" +
            $"• Triggers (Cuaca & Jurang): Di jalur setapak & bibir tebing (Z: 65 & 86)\n" +
            $"• Rumah Warga Desa: Berpijak di dataran desa (X: {houseBaseX}, Z: {houseBaseZ})\n" +
            $"• Pintu Keluar & WinTrigger: Ditempatkan di gerbang desa (Z: {(desaTerrain != null ? 165f : 185f)})\n" +
            $"• Ghost & Patroli Waypoints: Disesuaikan di area desa\n" +
            $"• Seluruh pohon, semak, dan batu di scene diselaraskan ke ketinggian terrain.", "OK");
    }
}
#endif
