#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Master Populator KHUSUS Terrain Hutan Karthulia:
/// 1. Api Unggun: Kecil & realistis selayaknya perkemahan asli.
/// 2. Pepohonan Hutan: Mass place 7 jenis pohon di seluruh Terrain Hutan (dengan zona bersih di basecamp & jalan).
/// 3. Batu Alam Tersebar: Menyebar luas secara alami di seluruh Terrain Hutan 200x200m (bukit, hutan, bibir tebing, jurang).
/// 4. Pagar Kayu Jalan: Beberapa segmen pagar kayu pedesaan/alam di sepanjang sisi jalan tanah coklat (TrailRoad_Layer).
/// 5. Props Hutan Rapi: Bangku log di api unggun, tumpukan kayu bakar, peti suplai, tiang lentera, papan peringatan jurang, batang pohon tumbang.
/// 6. Membersihkan seluruh objek yang sebelumnya sempat terpasang di Terrain Desa agar Desa tetap bersih.
/// </summary>
public static class KarthuliaEnvironmentPopulator
{
    private const string KarthuliaTreeDir = "Assets/CUSTOM/Scenes/Karthulia/Nature/Trees";
    private const string PrefabDir = "Assets/CUSTOM/prefab/Nature";
    private const string MaterialDir = "Assets/CUSTOM/Material";
    private const string RockModelPath = "Assets/CUSTOM/ROCK/low-poly-rock-model-asset/source/A111081224_rock.fbx";
    private const string BoxModelPath = "Assets/CUSTOM/prefab/Accesories/wood-box/source/maya2sketchfab.fbx";

    [MenuItem("Horror Tools/Master/Terapkan Seluruh Alam, Pagar Jalan & Props Karthulia", priority = 190)]
    public static void PopulateHutanOnlyMenu()
    {
        EnsureEnvironmentFolders();

        // 1. Dapatkan referensi Terrain Hutan (fokus eksklusif)
        Terrain hutanTerrain = FindTerrainByName("Hutan");
        Terrain desaTerrain = FindTerrainByName("Desa");

        if (hutanTerrain == null)
        {
            EditorUtility.DisplayDialog("Peringatan", "Terrain Hutan tidak ditemukan di scene!", "OK");
            return;
        }

        GameObject envFolder = GetOrCreateFolder("--- [7. ENVIRONMENT (EDIT HERE)] ---");

        // 2. Bersihkan objek & pohon lama yang sempat terpasang di Desa
        CleanUpDesaAndOldArtifacts(desaTerrain, envFolder.transform);

        // 3. Perbarui Api Unggun Camping (Kecil & Realistis)
        UpdateCampfireToCompact(envFolder.transform);

        // 4. Mass Place Pohon Khusus di Terrain Hutan (7 Prototipe)
        int hutanTrees = PopulateTreesOnHutan(hutanTerrain);

        // 5. Sebar Bebatuan Alam Menyebar Luas di Seluruh Terrain Hutan (80+ Batu)
        int rockCount = PopulateScatteredRocksOnHutan(hutanTerrain, envFolder.transform);

        // 6. Pasang Beberapa Pagar Kayu Rapi di Area Jalan Tanah Coklat Hutan
        int fenceCount = PopulateHutanRoadFences(hutanTerrain, envFolder.transform);

        // 7. Tata Props Hutan dengan Posisi Rapi & Presisi
        int propCount = PopulateHutanProps(hutanTerrain, envFolder.transform);

        // Pastikan seluruh objek menempel sempurna di terrain
        KarthuliaGroundingUtility.SnapAllSceneObjectsToTerrain();

        if (!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isPlaying)
        {
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }

        EditorUtility.DisplayDialog("Selesai & Tertata Rapi!",
            $"Lingkungan Khusus Terrain Hutan Berhasil Dibereskan Secara Rapi:\n\n" +
            $"1. Terrain Desa: Bersih total (tidak ada pohon, pagar, batu, atau props tambahan di desa).\n\n" +
            $"2. Pepohonan Hutan: {hutanTrees} pohon bermacam-macam tersebar alami di Terrain Hutan (Pinus, Rimba, Beringin, Semai, Mati, Hangus).\n\n" +
            $"3. Batu Alam Menyebar: {rockCount} formasi batu alam menyebar merata di seluruh 200x200m Hutan (lereng bukit, kedalaman hutan, bibir tebing, dan lembah jurang).\n\n" +
            $"4. Pagar Jalan Tanah: {fenceCount} segmen pagar kayu hutan rustic di sisi kiri & kanan jalur setapak tanah coklat.\n\n" +
            $"5. Props Hutan Rapi ({propCount} Objek): Bangku log api unggun, tumpukan kayu bakar tenda, peti suplai, tiang lentera bercahaya hangat, papan peringatan jurang, batang tumbang alami.\n\n" +
            $"Semua tertata proporsional dan tidak ada yang berantakan!",
            "Mantap!");
    }

    [MenuItem("Horror Tools/Props/Bersihkan Objek Desa & Rapikan Props Hutan", priority = 191)]
    public static void CleanDesaMenu()
    {
        Terrain desaTerrain = FindTerrainByName("Desa");
        GameObject envFolder = GameObject.Find("--- [7. ENVIRONMENT (EDIT HERE)] ---");
        CleanUpDesaAndOldArtifacts(desaTerrain, envFolder != null ? envFolder.transform : null);
        EditorUtility.DisplayDialog("Bersih!", "Terrain Desa telah dibersihkan dari seluruh penambahan props, pagar, dan pohon otomatis.", "OK");
    }

    // AutoEnsureEnvironmentSetup dinonaktifkan agar tidak men-spawn ulang puluhan batu/pagar otomatis saat Editor reload
    private static void AutoEnsureEnvironmentSetupDisabled()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying) return;
            string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (string.IsNullOrEmpty(sceneName) || !sceneName.Contains("Karthulia")) return;

            // Jika pagar jalan atau props belum ada, pasang otomatis secara rapi
            if (GameObject.Find("Pagar_Jalan_Hutan") == null)
            {
                Terrain hutanT = FindTerrainByName("Hutan");
                Terrain desaT = FindTerrainByName("Desa");
                GameObject env = GetOrCreateFolder("--- [7. ENVIRONMENT (EDIT HERE)] ---");
                if (hutanT != null)
                {
                    CleanUpDesaAndOldArtifacts(desaT, env.transform);
                    PopulateHutanRoadFences(hutanT, env.transform);
                    PopulateHutanProps(hutanT, env.transform);
                    PopulateScatteredRocksOnHutan(hutanT, env.transform);
                }
            }
        };
    }

    // =========================================================================
    // 1. PEMBERSIHAN DESA (SESUAI REQUEST "HANYA DI HUTAN TERRAIN SAJA")
    // =========================================================================
    public static void CleanUpDesaAndOldArtifacts(Terrain desaTerrain, Transform envParent)
    {
        // 1. Hapus treeInstances dari Desa jika sempat terisi
        if (desaTerrain != null && desaTerrain.terrainData != null)
        {
            if (desaTerrain.terrainData.treeInstances != null && desaTerrain.terrainData.treeInstances.Length > 0)
            {
                Undo.RecordObject(desaTerrain.terrainData, "Clear Desa Tree Instances");
                desaTerrain.terrainData.treeInstances = new TreeInstance[0];
                desaTerrain.Flush();
                EditorUtility.SetDirty(desaTerrain.terrainData);
            }
        }

        // 2. Hapus props desa yang dibuat sebelumnya
        string[] desaObjectNames = new string[]
        {
            "Sumur_Tua_Pedesaan",
            "Gerobak_Kayu_Desa",
            "Peti_Panen_Rumah_Desa",
            "Drum_Besi_Samping_Jalan",
            "Gentong_Air_Sumur",
            "Gentong_Air_Depan_Rumah",
            "Jemuran_Padi_Tradisional",
            "Bangku_Kayu_Pos_Desa"
        };

        foreach (var dName in desaObjectNames)
        {
            GameObject go = GameObject.Find(dName);
            if (go != null) Object.DestroyImmediate(go);
        }

        // 3. Hapus folder pagar/batu lama yang berisi item desa
        GameObject oldFenceFolder = GameObject.Find("Pagar_Sisi_Jalan_Karthulia");
        if (oldFenceFolder != null) Object.DestroyImmediate(oldFenceFolder);

        GameObject oldPropFolder = GameObject.Find("Props_Pedesaan_Dan_Hutan");
        if (oldPropFolder != null) Object.DestroyImmediate(oldPropFolder);

        GameObject oldRockFolder = GameObject.Find("Batu_Alam_Tersebar_Karthulia");
        if (oldRockFolder != null) Object.DestroyImmediate(oldRockFolder);
    }

    // =========================================================================
    // 2. API UNGGUN KECIL & REALISTIS
    // =========================================================================
    public static void UpdateCampfireToCompact(Transform parent)
    {
        GameObject campfire = GameObject.Find("Campfire_ApiUnggun_Besar");
        Vector3 pos = campfire != null ? campfire.transform.position : new Vector3(100f, 18.2f, 48f);
        Transform campParent = campfire != null ? campfire.transform.parent : parent;
        KarthuliaCampfireBuilder.BuildOrUpdateLargeCampfire(pos, campParent);
    }

    // =========================================================================
    // 3. MASS PLACE POHON SESUAI TEXTURE TERRAIN (KHUSUS DI ATAS TERRAIN)
    // =========================================================================
    public static int PopulateTreesOnHutan(Terrain terrain)
    {
        if (terrain == null || terrain.terrainData == null) return 0;
        TerrainData td = terrain.terrainData;

        // Pastikan 7 Tree Prototype terdaftar
        int tc, dc;
        KarthuliaNatureBuilder.RegisterPrototypesToTerrainInstance(td, out tc, out dc);
        if (td.treePrototypes == null || td.treePrototypes.Length == 0) return 0;

        int protoCount = td.treePrototypes.Length;

        // Dapatkan indeks layer tekstur terrain secara dinamis dari terrainData
        int forestFloorIdx = -1;
        int rockIdx = -1;
        int mudIdx = -1;
        int trailRoadIdx = -1;
        int burnedAshIdx = -1;

        if (td.terrainLayers != null)
        {
            for (int l = 0; l < td.terrainLayers.Length; l++)
            {
                var layer = td.terrainLayers[l];
                if (layer == null) continue;
                string lName = layer.name;
                if (lName.Contains("ForestFloor")) forestFloorIdx = l;
                else if (lName.Contains("TrailRoad")) trailRoadIdx = l;
                else if (lName.Contains("Rock")) rockIdx = l;
                else if (lName.Contains("Mud")) mudIdx = l;
                else if (lName.Contains("Burned") || lName.Contains("Ash")) burnedAshIdx = l;
            }
        }

        // Baca peta alphamaps (tekstur cat terrain)
        int aRes = td.alphamapResolution;
        float[,,] alphamaps = td.GetAlphamaps(0, 0, aRes, aRes);

        List<TreeInstance> list = new List<TreeInstance>();

        // "harus di atas terain, jangan di bawah"
        // Batas dataran atas Terrain Hutan adalah Z <= 84m (normZ <= 0.42), ketinggian Y >= 15m.
        int targetTreeCount = 420;
        Random.InitState(42071);

        for (int i = 0; i < targetTreeCount * 4; i++)
        {
            if (list.Count >= targetTreeCount) break;

            float normX = Random.Range(0.04f, 0.96f);
            // EKSKLUSIF DI DATARAN ATAS TERRAIN (Z: 6m s/d 83m, TIDAK DI BAWAH JURANG)
            float normZ = Random.Range(0.04f, 0.415f);

            float worldX = normX * td.size.x;
            float worldZ = normZ * td.size.z;

            // Ketinggian presisi di atas permukaan terrain
            float worldY = td.GetInterpolatedHeight(normX, normZ);
            // Pastikan benar-benar di dataran atas (ketinggian Y >= 15 meter, tidak di bawah)
            if (worldY < 15.0f) continue;

            // 1. ZONA STERIL BASECAMP, TENDA, API UNGGUN & PLAYER (X: 88-112, Z: 28-54)
            if (worldX >= 88f && worldX <= 112f && worldZ >= 28f && worldZ <= 54f) continue;

            // 2. CEK TEKSTUR TERRAIN PADA KOORDINAT INI
            int mapX = Mathf.Clamp((int)(normX * (aRes - 1)), 0, aRes - 1);
            int mapZ = Mathf.Clamp((int)(normZ * (aRes - 1)), 0, aRes - 1);

            float trailWeight = trailRoadIdx >= 0 ? alphamaps[mapZ, mapX, trailRoadIdx] : 0f;
            // Jika area jalan setapak coklat (TrailRoad_Layer), JANGAN TANAM POHON DI ATAS JALAN!
            if (trailWeight > 0.12f) continue;

            // Jarak bebas dari sumbu jalan tanah tengah (X = 100)
            if (Mathf.Abs(worldX - 100f) < 4.2f && worldZ >= 46f && worldZ <= 85f) continue;

            float forestWeight = forestFloorIdx >= 0 ? alphamaps[mapZ, mapX, forestFloorIdx] : 0.75f;
            float rockWeight = rockIdx >= 0 ? alphamaps[mapZ, mapX, rockIdx] : 0f;
            float mudWeight = mudIdx >= 0 ? alphamaps[mapZ, mapX, mudIdx] : 0f;
            float ashWeight = burnedAshIdx >= 0 ? alphamaps[mapZ, mapX, burnedAshIdx] : 0f;

            // 3. PILIH PROTOTIPE POHON SESUAI PERSIS DENGAN TEKSTUR TERRAIN:
            int protoIndex = 0;
            float roll = Random.value;

            if (ashWeight > 0.35f)
            {
                // Tekstur Abu / Hangus -> Pohon Hangus Terbakar / Ranting Mati
                if (roll < 0.65f) protoIndex = GetProtoIndex(td, "Hangus", 4);
                else protoIndex = GetProtoIndex(td, "Mati", 3);
            }
            else if (rockWeight > 0.35f)
            {
                // Tekstur Karang Batu -> Pinus Gunung Kokoh & Pohon Ranting
                if (roll < 0.60f) protoIndex = GetProtoIndex(td, "Pinus", 6);
                else protoIndex = GetProtoIndex(td, "Mati", 3);
            }
            else if (mudWeight > 0.40f)
            {
                // Tekstur Tanah Lumpur -> Pohon Rimba Sedang & Semai Rindang
                if (roll < 0.65f) protoIndex = GetProtoIndex(td, "Sedang", 1);
                else protoIndex = GetProtoIndex(td, "Rendah", 2);
            }
            else
            {
                // Tekstur ForestFloor (Lantai Hutan Hijau / Rumput / Lumut):
                // Pohon Hidup Lebat: Pinus Tinggi Lebat (46%), Rimba Tropis (26%), Beringin Rimbun (16%), Semai Hijau (12%)
                if (roll < 0.46f) protoIndex = GetProtoIndex(td, "Pinus", 6);
                else if (roll < 0.72f) protoIndex = GetProtoIndex(td, "Sedang", 1);
                else if (roll < 0.88f) protoIndex = GetProtoIndex(td, "Beringin", 0);
                else protoIndex = GetProtoIndex(td, "Rendah", 2);
            }

            protoIndex = Mathf.Clamp(protoIndex, 0, protoCount - 1);

            TreeInstance ti = new TreeInstance();
            // Ketinggian Y ternormalisasi pas tepat di atas permukaan terrain
            float normY = Mathf.Clamp01(worldY / td.size.y);
            ti.position = new Vector3(normX, normY, normZ);

            float scale = Random.Range(0.88f, 1.25f);
            ti.widthScale = scale;
            ti.heightScale = scale * Random.Range(0.95f, 1.15f);
            ti.rotation = Random.Range(0f, Mathf.PI * 2f);
            ti.prototypeIndex = protoIndex;
            ti.color = Color.white;
            ti.lightmapColor = Color.white;

            list.Add(ti);
        }

        // Terapkan pohon dengan snapToHeight = true agar melekat kokoh di atas permukaan terrain
        td.SetTreeInstances(list.ToArray(), true);
        terrain.Flush();
        EditorUtility.SetDirty(td);

        // Periksa juga jika ada GameObject pinus mandiri agar tidak ada yang berada di bawah
        CleanUpStandalonePineTreesBelowCliff();

        return list.Count;
    }

    private static void CleanUpStandalonePineTreesBelowCliff()
    {
        GameObject pineGroveRoot = GameObject.Find("Hutan_Pinus_Tinggi_Karthulia");
        if (pineGroveRoot != null)
        {
            List<GameObject> toDelete = new List<GameObject>();
            for (int i = 0; i < pineGroveRoot.transform.childCount; i++)
            {
                Transform pine = pineGroveRoot.transform.GetChild(i);
                // Jika posisi Z > 84 atau Y < 14 (di bawah jurang), hapus
                if (pine.position.z >= 84f || pine.position.y < 14f)
                {
                    toDelete.Add(pine.gameObject);
                }
            }
            foreach (var go in toDelete)
            {
                Object.DestroyImmediate(go);
            }
        }
    }

    private static int GetProtoIndex(TerrainData td, string keyword, int fallback)
    {
        if (td.treePrototypes == null) return fallback;
        for (int i = 0; i < td.treePrototypes.Length; i++)
        {
            var p = td.treePrototypes[i];
            if (p != null && p.prefab != null && p.prefab.name.Contains(keyword))
            {
                return i;
            }
        }
        return Mathf.Clamp(fallback, 0, td.treePrototypes.Length - 1);
    }

    // =========================================================================
    // 4. BATU ALAM MENYEBAR LUAS SECARA ALAMI DI SELURUH TERRAIN HUTAN
    // =========================================================================
    public static int PopulateScatteredRocksOnHutan(Terrain terrain, Transform parent)
    {
        if (terrain == null) return 0;

        GameObject rockFolder = GameObject.Find("Batu_Alam_Hutan");
        if (rockFolder == null) rockFolder = new GameObject("Batu_Alam_Hutan");
        rockFolder.transform.SetParent(parent, true);

        while (rockFolder.transform.childCount > 0)
        {
            Object.DestroyImmediate(rockFolder.transform.GetChild(0).gameObject);
        }

        GameObject rockMeshPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RockModelPath);
        Material rockMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialDir}/M_Rock_Forest.mat");
        if (rockMat == null) rockMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/CUSTOM/ROCK/low-poly-rock-model-asset/Materials/StoneMap-Gray.mat");

        int placed = 0;
        Random.InitState(88417);

        // A. 28 Formasi Batu Tebing & Bukit Perimeter (Pinggiran Hutan)
        for (int i = 0; i < 28; i++)
        {
            float rx = (i % 2 == 0) ? Random.Range(8f, 38f) : Random.Range(162f, 192f);
            float rz = Random.Range(10f, 190f);
            if (TrySpawnRock(rockFolder.transform, terrain, $"Batu_Bukit_{placed + 1}", rx, rz, rockMeshPrefab, rockMat, Random.Range(2.2f, 3.6f)))
            {
                placed++;
            }
        }

        // B. 32 Batu Hutan Alami Tersebar di Antara Pohon (Hutan Bagian Atas)
        for (int i = 0; i < 60; i++)
        {
            if (placed >= 60) break;
            float rx = Random.Range(32f, 168f);
            float rz = Random.Range(18f, 82f);

            // Jauhkan dari Basecamp & Jalan Setapak
            if (rx >= 90f && rx <= 110f && rz >= 30f && rz <= 54f) continue;
            if (Mathf.Abs(rx - 100f) < 4.2f && rz >= 46f && rz <= 86f) continue;

            if (TrySpawnRock(rockFolder.transform, terrain, $"Batu_Hutan_{placed + 1}", rx, rz, rockMeshPrefab, rockMat, Random.Range(1.0f, 2.2f)))
            {
                placed++;
            }
        }

        // C. 16 Batu Tebing Jurang (Cliff Precipice Outcrops)
        for (int i = 0; i < 20; i++)
        {
            if (placed >= 76) break;
            float rx = Random.Range(35f, 165f);
            float rz = Random.Range(83f, 96f);

            // Berikan celah aman di jalur pandang pemicu jurang
            if (Mathf.Abs(rx - 100f) < 4.5f && rz >= 84f && rz <= 90f) continue;

            if (TrySpawnRock(rockFolder.transform, terrain, $"Batu_Jurang_{placed + 1}", rx, rz, rockMeshPrefab, rockMat, Random.Range(1.8f, 3.2f)))
            {
                placed++;
            }
        }

        // D. 16 Batu Lembah Karhutla di Bawah Jurang
        for (int i = 0; i < 25; i++)
        {
            if (placed >= 92) break;
            float rx = Random.Range(30f, 170f);
            float rz = Random.Range(105f, 185f);

            if (TrySpawnRock(rockFolder.transform, terrain, $"Batu_Lembah_{placed + 1}", rx, rz, rockMeshPrefab, rockMat, Random.Range(1.4f, 2.8f)))
            {
                placed++;
            }
        }

        return placed;
    }

    private static bool TrySpawnRock(Transform parent, Terrain terrain, string name, float x, float z, GameObject rockPrefab, Material rockMat, float scale)
    {
        Vector3 checkPos = new Vector3(x, 0f, z);
        float groundY = terrain.SampleHeight(checkPos) + terrain.transform.position.y;

        // Tanam batu sedikit (~18% dari tinggi) ke dalam tanah agar tampak tertanam alami & tidak melayang
        float embedOffset = scale * 0.18f;
        Vector3 spawnPos = new Vector3(x, groundY - embedOffset, z);

        GameObject rock;
        if (rockPrefab != null)
        {
            rock = Object.Instantiate(rockPrefab, parent);
            rock.name = name;
        }
        else
        {
            rock = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            rock.name = name;
            rock.transform.SetParent(parent, false);
        }

        rock.transform.position = spawnPos;
        rock.transform.localScale = new Vector3(scale, scale * Random.Range(0.72f, 0.95f), scale * Random.Range(0.85f, 1.18f));
        rock.transform.rotation = Quaternion.Euler(Random.Range(-7f, 7f), Random.Range(0f, 360f), Random.Range(-7f, 7f));

        if (rock.GetComponent<Collider>() == null)
        {
            MeshCollider mc = rock.AddComponent<MeshCollider>();
            mc.convex = true;
        }

        if (rockMat != null)
        {
            var mr = rock.GetComponent<MeshRenderer>();
            if (mr != null) mr.sharedMaterial = rockMat;
        }

        return true;
    }

    // =========================================================================
    // 5. BEBERAPA PAGAR KAYU RAPI DI SEPANJANG JALAN TANAH COKLAT (TRAIL ROAD)
    // =========================================================================
    public static int PopulateHutanRoadFences(Terrain terrain, Transform parent)
    {
        if (terrain == null) return 0;

        GameObject fenceFolder = GameObject.Find("Pagar_Jalan_Hutan");
        if (fenceFolder == null) fenceFolder = new GameObject("Pagar_Jalan_Hutan");
        fenceFolder.transform.SetParent(parent, true);

        while (fenceFolder.transform.childCount > 0)
        {
            Object.DestroyImmediate(fenceFolder.transform.GetChild(0).gameObject);
        }

        Material woodMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialDir}/M_Bark_Mahoni.mat");
        if (woodMat == null) woodMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialDir}/Wood light.mat");

        int fenceCount = 0;

        // Jalur setapak tanah coklat berada di X = 100m, membentang dari Z = 52m hingga Z = 82m.
        // Sisi Kiri Jalan: X = 96.8m
        // Sisi Kanan Jalan: X = 103.2m
        // Dipasang beberapa segmen teratur (bukan menutup total, melainkan pagar pembatas jalur alam yang rapi)
        float[] sectionZStarts = new float[] { 54.0f, 66.0f, 77.5f };

        foreach (float zBase in sectionZStarts)
        {
            // Pagar Sisi Kiri
            CreateRusticSplitRailFence(fenceFolder.transform, $"Pagar_Kiri_Segmen_{fenceCount + 1}", new Vector3(96.8f, 0f, zBase), terrain, woodMat);
            fenceCount++;

            // Pagar Sisi Kanan
            CreateRusticSplitRailFence(fenceFolder.transform, $"Pagar_Kanan_Segmen_{fenceCount + 1}", new Vector3(103.2f, 0f, zBase), terrain, woodMat);
            fenceCount++;
        }

        return fenceCount;
    }

    private static void CreateRusticSplitRailFence(Transform parent, string name, Vector3 pos, Terrain terrain, Material woodMat)
    {
        GameObject fenceRoot = new GameObject(name);
        fenceRoot.transform.SetParent(parent, false);

        float fenceLength = 3.2f;
        float zStart = pos.z;
        float zEnd = pos.z + fenceLength;
        float x = pos.x;

        float yStart = terrain.SampleHeight(new Vector3(x, 0f, zStart)) + terrain.transform.position.y;
        float yEnd = terrain.SampleHeight(new Vector3(x, 0f, zEnd)) + terrain.transform.position.y;
        float yAvg = (yStart + yEnd) * 0.5f;

        fenceRoot.transform.position = new Vector3(x, yAvg, (zStart + zEnd) * 0.5f);

        // 2 Tiang Kayu Bulat Tegak (Menancap Kokoh ke Tanah)
        float[] postZ = new float[] { -fenceLength * 0.5f, fenceLength * 0.5f };
        for (int i = 0; i < 2; i++)
        {
            GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            post.name = $"Tiang_Kayu_{i + 1}";
            post.transform.SetParent(fenceRoot.transform, false);

            float localGroundY = (i == 0 ? yStart : yEnd) - yAvg;
            // Tinggi tiang 1.15m, menancap ke bawah tanah 0.25m
            post.transform.localPosition = new Vector3(0f, localGroundY + 0.45f, postZ[i]);
            post.transform.localScale = new Vector3(0.15f, 0.65f, 0.15f);
            if (woodMat != null) post.GetComponent<Renderer>().sharedMaterial = woodMat;
        }

        // 2 Palang Kayu Melintang Mengikuti Alur Jalan (Arah Sumbu Z)
        for (int r = 0; r < 2; r++)
        {
            GameObject rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rail.name = $"Palang_Kayu_{r + 1}";
            rail.transform.SetParent(fenceRoot.transform, false);

            float railY = 0.28f + r * 0.40f;
            rail.transform.localPosition = new Vector3(0f, railY, 0f);
            rail.transform.localScale = new Vector3(0.08f, 0.12f, fenceLength);
            // Kemiringan halus jika kontur jalan menanjak/menurun
            float slopeAngle = Mathf.Atan2(yEnd - yStart, fenceLength) * Mathf.Rad2Deg;
            rail.transform.localRotation = Quaternion.Euler(-slopeAngle, 0f, 0f);
            if (woodMat != null) rail.GetComponent<Renderer>().sharedMaterial = woodMat;
        }

        BoxCollider bc = fenceRoot.AddComponent<BoxCollider>();
        bc.size = new Vector3(0.35f, 1.1f, fenceLength + 0.2f);
        bc.center = new Vector3(0f, 0.45f, 0f);
    }

    // =========================================================================
    // 6. PROPS KHUSUS HUTAN TERTATA RAPI & PRESISI
    // =========================================================================
    public static int PopulateHutanProps(Terrain terrain, Transform parent)
    {
        if (terrain == null) return 0;

        GameObject propFolder = GameObject.Find("Props_Hutan_Karthulia");
        if (propFolder == null) propFolder = new GameObject("Props_Hutan_Karthulia");
        propFolder.transform.SetParent(parent, true);

        while (propFolder.transform.childCount > 0)
        {
            Object.DestroyImmediate(propFolder.transform.GetChild(0).gameObject);
        }

        Material woodMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialDir}/M_Bark_Mahoni.mat");
        if (woodMat == null) woodMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialDir}/Wood light.mat");
        Material burntMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialDir}/M_Burnt_Bark_Full.mat");
        if (burntMat == null) burntMat = woodMat;
        GameObject boxPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BoxModelPath);

        int count = 0;

        // 1. DUA BANGKU LOG KAYU RAPI DI DEKAT API UNGGUN (Api Unggun di X: 100, Z: 48)
        // Bangku Kiri (X = 98.4, Z = 48)
        CreateCleanLogBench(propFolder.transform, "Bangku_Log_Kiri", new Vector3(98.4f, 0f, 48.0f), Quaternion.identity, terrain, woodMat);
        // Bangku Kanan (X = 101.6, Z = 48)
        CreateCleanLogBench(propFolder.transform, "Bangku_Log_Kanan", new Vector3(101.6f, 0f, 48.0f), Quaternion.identity, terrain, woodMat);
        count += 2;

        // 2. TUMPUKAN KAYU BAKAR RAPI DI DEKAT TENDA & SHELTER (X: 96.8, Z: 38.5)
        CreateCleanFirewoodStack(propFolder.transform, "Tumpukan_Kayu_Bakar_Kemah", new Vector3(96.8f, 0f, 38.5f), terrain, woodMat, burntMat);
        count++;

        // 3. PETI PERLENGKAPAN SUPLAI KAYU BASECAMP (X: 103.2, Z: 38.5)
        CreateCleanCrateStack(propFolder.transform, "Peti_Suplai_Basecamp", new Vector3(103.2f, 0f, 38.5f), terrain, boxPrefab, woodMat);
        count++;

        // 4. TIANG LENTERA JALAN SETAPAK (X: 96.6, Z: 51.5)
        CreateCleanLanternPost(propFolder.transform, "Tiang_Lentera_Jalan_Hutan", new Vector3(96.6f, 0f, 51.5f), terrain, woodMat);
        count++;

        // 5. PAPAN PERINGATAN JURANG (X: 96.6, Z: 83.0)
        CreateCleanWarningSign(propFolder.transform, "Papan_Peringatan_Jurang", new Vector3(96.6f, 0f, 83.0f), terrain, woodMat);
        count++;

        // 6. BATANG POHON TUA TUMBANG ALAMI DI HUTAN (X: 91.0, Z: 64.0)
        CreateCleanFallenTrunk(propFolder.transform, "Batang_Pohon_Tumbang_Hutan", new Vector3(91.0f, 0f, 64.0f), terrain, woodMat);
        count++;

        return count;
    }

    public static void CreateCleanLogBench(Transform parent, string name, Vector3 pos, Quaternion rot, Terrain terrain, Material woodMat)
    {
        float gy = terrain.SampleHeight(pos) + terrain.transform.position.y;
        GameObject bench = new GameObject(name);
        bench.transform.SetParent(parent, false);
        bench.transform.position = new Vector3(pos.x, gy, pos.z);
        bench.transform.rotation = rot;

        // Batang Kayu Tempat Duduk (Membujur Arah Z, Panjang 2.2m)
        GameObject log = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        log.name = "Kayu_Duduk";
        log.transform.SetParent(bench.transform, false);
        log.transform.localPosition = new Vector3(0f, 0.26f, 0f);
        log.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        log.transform.localScale = new Vector3(0.32f, 1.1f, 0.32f);
        if (woodMat != null) log.GetComponent<Renderer>().sharedMaterial = woodMat;

        // 2 Kaki Penyangga Balok Menancap Stabil di Tanah
        for (int i = 0; i < 2; i++)
        {
            GameObject leg = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            leg.name = $"Penyangga_{i + 1}";
            leg.transform.SetParent(bench.transform, false);
            leg.transform.localPosition = new Vector3(0f, 0.12f, (i == 0 ? -0.75f : 0.75f));
            leg.transform.localScale = new Vector3(0.24f, 0.14f, 0.24f);
            if (woodMat != null) leg.GetComponent<Renderer>().sharedMaterial = woodMat;
        }

        BoxCollider bc = bench.AddComponent<BoxCollider>();
        bc.size = new Vector3(0.45f, 0.45f, 2.3f);
        bc.center = new Vector3(0f, 0.22f, 0f);
    }

    public static void CreateCleanFirewoodStack(Transform parent, string name, Vector3 pos, Terrain terrain, Material woodMat, Material burntMat)
    {
        float gy = terrain.SampleHeight(pos) + terrain.transform.position.y;
        GameObject stack = new GameObject(name);
        stack.transform.SetParent(parent, false);
        stack.transform.position = new Vector3(pos.x, gy, pos.z);

        int layers = 3;
        for (int l = 0; l < layers; l++)
        {
            int logsInLayer = 4 - l;
            float y = 0.07f + l * 0.12f;
            for (int i = 0; i < logsInLayer; i++)
            {
                float z = (i - (logsInLayer - 1) * 0.5f) * 0.15f;
                GameObject firewood = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                firewood.name = $"Kayu_{l}_{i}";
                firewood.transform.SetParent(stack.transform, false);
                firewood.transform.localPosition = new Vector3(0f, y, z);
                firewood.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                firewood.transform.localScale = new Vector3(0.11f, 0.45f, 0.11f);

                Material chosen = (i + l) % 2 == 0 ? woodMat : burntMat;
                if (chosen != null) firewood.GetComponent<Renderer>().sharedMaterial = chosen;
            }
        }

        BoxCollider bc = stack.AddComponent<BoxCollider>();
        bc.size = new Vector3(1.0f, 0.45f, 0.75f);
        bc.center = new Vector3(0f, 0.22f, 0f);
    }

    public static void CreateCleanCrateStack(Transform parent, string name, Vector3 pos, Terrain terrain, GameObject boxPrefab, Material woodMat)
    {
        float gy = terrain.SampleHeight(pos) + terrain.transform.position.y;
        GameObject stack = new GameObject(name);
        stack.transform.SetParent(parent, false);
        stack.transform.position = new Vector3(pos.x, gy, pos.z);

        Vector3[] crateOffsets = new Vector3[]
        {
            new Vector3(-0.3f, 0.3f, 0f),
            new Vector3(0.3f, 0.3f, 0.05f),
            new Vector3(0f, 0.88f, 0f) // Peti atas
        };

        for (int i = 0; i < crateOffsets.Length; i++)
        {
            GameObject crate;
            if (boxPrefab != null)
            {
                crate = Object.Instantiate(boxPrefab, stack.transform);
                crate.transform.localPosition = crateOffsets[i];
                crate.transform.localScale = Vector3.one * 0.60f;
            }
            else
            {
                crate = GameObject.CreatePrimitive(PrimitiveType.Cube);
                crate.transform.SetParent(stack.transform, false);
                crate.transform.localPosition = crateOffsets[i];
                crate.transform.localScale = new Vector3(0.60f, 0.60f, 0.60f);
                if (woodMat != null) crate.GetComponent<Renderer>().sharedMaterial = woodMat;
            }
            crate.name = $"Peti_{i + 1}";
            crate.transform.localRotation = Quaternion.Euler(0f, i * 18f, 0f);
        }

        BoxCollider bc = stack.AddComponent<BoxCollider>();
        bc.size = new Vector3(1.3f, 1.25f, 1.0f);
        bc.center = new Vector3(0f, 0.62f, 0f);
    }

    public static void CreateCleanLanternPost(Transform parent, string name, Vector3 pos, Terrain terrain, Material woodMat)
    {
        float gy = terrain.SampleHeight(pos) + terrain.transform.position.y;
        GameObject postGO = new GameObject(name);
        postGO.transform.SetParent(parent, false);
        postGO.transform.position = new Vector3(pos.x, gy, pos.z);

        // Tiang Kayu Tegak
        GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        post.name = "Tiang";
        post.transform.SetParent(postGO.transform, false);
        post.transform.localPosition = new Vector3(0f, 1.05f, 0f);
        post.transform.localScale = new Vector3(0.12f, 1.05f, 0.12f);
        if (woodMat != null) post.GetComponent<Renderer>().sharedMaterial = woodMat;

        // Lengan Gantung
        GameObject arm = GameObject.CreatePrimitive(PrimitiveType.Cube);
        arm.name = "Lengan_Gantung";
        arm.transform.SetParent(postGO.transform, false);
        arm.transform.localPosition = new Vector3(0.28f, 2.0f, 0f);
        arm.transform.localScale = new Vector3(0.60f, 0.08f, 0.08f);
        if (woodMat != null) arm.GetComponent<Renderer>().sharedMaterial = woodMat;

        // Lentera Menggantung
        GameObject lantern = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        lantern.name = "Lentera_Jalan";
        lantern.transform.SetParent(postGO.transform, false);
        lantern.transform.localPosition = new Vector3(0.50f, 1.72f, 0f);
        lantern.transform.localScale = new Vector3(0.15f, 0.18f, 0.15f);

        Material yellowMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialDir}/Kuning.mat");
        if (yellowMat != null) lantern.GetComponent<Renderer>().sharedMaterial = yellowMat;

        // Cahaya Lentera Redup
        GameObject lightObj = new GameObject("Cahaya_Lentera");
        lightObj.transform.SetParent(lantern.transform, false);
        lightObj.transform.localPosition = Vector3.zero;
        Light l = lightObj.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1.0f, 0.68f, 0.28f);
        l.intensity = 1.15f;
        l.range = 7.0f;

        FireLightFlicker flf = lightObj.AddComponent<FireLightFlicker>();
        flf.minIntensity = 0.90f;
        flf.maxIntensity = 1.30f;
        flf.flickerSpeed = 3.5f;
    }

    public static void CreateCleanWarningSign(Transform parent, string name, Vector3 pos, Terrain terrain, Material woodMat)
    {
        float gy = terrain.SampleHeight(pos) + terrain.transform.position.y;
        GameObject sign = new GameObject(name);
        sign.transform.SetParent(parent, false);
        sign.transform.position = new Vector3(pos.x, gy, pos.z);
        sign.transform.rotation = Quaternion.Euler(0f, 0f, 0f); // Menghadap lurus ke arah datangnya player

        // Tiang Kayu
        GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        post.name = "Tiang_Papan";
        post.transform.SetParent(sign.transform, false);
        post.transform.localPosition = new Vector3(0f, 0.85f, 0f);
        post.transform.localScale = new Vector3(0.12f, 0.85f, 0.12f);
        if (woodMat != null) post.GetComponent<Renderer>().sharedMaterial = woodMat;

        // Papan Peringatan
        GameObject board = GameObject.CreatePrimitive(PrimitiveType.Cube);
        board.name = "Papan_Kayu";
        board.transform.SetParent(sign.transform, false);
        board.transform.localPosition = new Vector3(0f, 1.35f, 0f);
        board.transform.localScale = new Vector3(1.10f, 0.50f, 0.08f);
        board.transform.localRotation = Quaternion.Euler(0f, 0f, 3.0f); // Miring sedikit alami

        Material redSignMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialDir}/Red chair.mat");
        if (redSignMat != null) board.GetComponent<Renderer>().sharedMaterial = redSignMat;
        else if (woodMat != null) board.GetComponent<Renderer>().sharedMaterial = woodMat;

        BoxCollider bc = sign.AddComponent<BoxCollider>();
        bc.size = new Vector3(1.2f, 1.7f, 0.25f);
        bc.center = new Vector3(0f, 0.85f, 0f);
    }

    public static void CreateCleanFallenTrunk(Transform parent, string name, Vector3 pos, Terrain terrain, Material woodMat)
    {
        float gy = terrain.SampleHeight(pos) + terrain.transform.position.y;
        GameObject log = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        log.name = name;
        log.transform.SetParent(parent, false);
        // Tumbang melintang alami
        log.transform.position = new Vector3(pos.x, gy + 0.25f, pos.z);
        log.transform.rotation = Quaternion.Euler(0f, 65f, 90f);
        log.transform.localScale = new Vector3(0.50f, 3.0f, 0.50f);
        if (woodMat != null) log.GetComponent<Renderer>().sharedMaterial = woodMat;
    }

    // --- HELPERS ---

    private static Terrain FindTerrainByName(string nameSnippet)
    {
        Terrain[] terrains = Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var t in terrains)
        {
            if (t.name.Contains(nameSnippet)) return t;
        }
        return null;
    }

    private static GameObject GetOrCreateFolder(string name)
    {
        GameObject go = GameObject.Find(name);
        if (go == null) go = new GameObject(name);
        return go;
    }

    private static void EnsureEnvironmentFolders()
    {
        if (!AssetDatabase.IsValidFolder("Assets/CUSTOM")) AssetDatabase.CreateFolder("Assets", "CUSTOM");
        if (!AssetDatabase.IsValidFolder("Assets/CUSTOM/Scenes")) AssetDatabase.CreateFolder("Assets/CUSTOM", "Scenes");
        if (!AssetDatabase.IsValidFolder("Assets/CUSTOM/Scenes/Karthulia")) AssetDatabase.CreateFolder("Assets/CUSTOM/Scenes", "Karthulia");
        if (!AssetDatabase.IsValidFolder("Assets/CUSTOM/Scenes/Karthulia/Nature")) AssetDatabase.CreateFolder("Assets/CUSTOM/Scenes/Karthulia", "Nature");
        if (!AssetDatabase.IsValidFolder(KarthuliaTreeDir)) AssetDatabase.CreateFolder("Assets/CUSTOM/Scenes/Karthulia/Nature", "Trees");
    }
}
#endif
