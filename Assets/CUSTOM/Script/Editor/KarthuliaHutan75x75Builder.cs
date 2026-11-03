#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Master Builder Khusus untuk Terrain Hutan 75x75 Meter (Karhutla):
/// 1. Membuat Terrain Default Baru yang bersih & teroptimasi mobile 60 FPS (Size: 75x16x75).
/// 2. Memahat kontur bukit dengan 3 area datar utama:
///    - Zona 1 (X: 18, Z: 15): Dataran Basecamp Shelter & Api Unggun (Spawn Point Awal Player).
///    - Zona 2 (X: 18, Z: 60): Dataran Barang-Barang & Tong Pembakar Hutan (Karhutla Burn Site).
///    - Zona 3 (X: 58, Z: 58): Dataran Puncak Tebing & Bibir Jurang Amblas (Titik Longsor Prolog).
/// 3. Jalur Jalan Setapak yang Agak Tinggi (Elevated Ridge Trails) dengan Pagar Kayu:
///    - Menghubungkan Zona 1 -> Pertigaan (X: 38, Z: 36) -> Zona 2 (Kiri) & Zona 3 (Kanan).
/// 4. Pagar Kayu Pedesaan (Split-Rail Fences) di sepanjang tepi kiri & kanan jalan.
/// 5. Sebaran ~130 Pohon Rimbun Berkelompok (Clustered Nature) di lereng bukit (Bebas Shadow Caster).
/// 6. Penataan Props Rapi: Tong Minyak, Peti Suplai, Api Unggun, Papan Peringatan, Triggers.
/// 7. Mengunci suasana malam gelap gulita atmosferik sesuai flow prolog sebelum menuju desa.
/// </summary>
public static class KarthuliaHutan75x75Builder
{
    private const string TerrainDir = "Assets/CUSTOM/Terrain";
    private const string MaterialDir = "Assets/CUSTOM/Material";
    private const string BarrelModel1 = "Assets/CUSTOM/prefab/Accesories/metal barrel/ExplosiveBarrel.fbx";
    private const string BarrelModel2 = "Assets/CUSTOM/prefab/Accesories/metal barrel/barrel-opened.fbx";
    private const string BoxModelPath = "Assets/CUSTOM/prefab/Accesories/wood-box/source/maya2sketchfab.fbx";
    private const string ScenePath = "Assets/CUSTOM/Scenes/Karthulia/Karthulia.unity";

    // Koordinat Landmark 75x75m
    public static readonly Vector2 Zone1_Spawn = new Vector2(18f, 15f);
    public static readonly Vector2 ZoneJunction = new Vector2(38f, 36f);
    public static readonly Vector2 Zone2_TongBakar = new Vector2(18f, 60f);
    public static readonly Vector2 Zone3_Jurang = new Vector2(58f, 58f);

    // Menu Item manual jika user sewaktu-waktu ingin men-generate bukit 75x75 otomatis
    [MenuItem("Horror Tools/Terrain/Bangun Bukit 75x75 & 3 Area Datar (Spawn, Tong Bakar, Jurang)", priority = 10)]
    public static void Build75x75ForestMapMenu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying) return;

        var activeScene = EditorSceneManager.GetActiveScene();
        if (activeScene.path != ScenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        BuildForestMap75x75();

        EditorUtility.DisplayDialog(
            "Pembangunan Hutan 75x75 Selesai!",
            "Terrain Default Hutan 75x75m berhasil dibangun & dipahat secara presisi:\n\n" +
            "1. Zona 1 (Spawn & Shelter): Dataran di (X: 18, Z: 15) lengkap dengan pos kayu & api unggun hangat.\n" +
            "2. Zona 2 (Tong Pembakar Hutan): Dataran di (X: 18, Z: 60) berisi drum minyak, jerigen & peti suplai.\n" +
            "3. Zona 3 (Jurang Tebing Curam): Dataran di (X: 58, Z: 58) dengan jurang amblas sedalam 6.3m.\n" +
            "4. Jalan Punggung Bukit yang Agak Tinggi: Menghubungkan ketiga zona melalui pertigaan di (X: 38, Z: 36).\n" +
            "5. Pagar Kayu: Berdiri rapi di tepi kiri & kanan jalan setapak.\n" +
            "6. Pohon & Vegetasi: 130 pohon lebat tertanam rapat & berkelompok di lereng bukit (bebas shadow caster, ultra-ringan 60 FPS).\n" +
            "7. Alur Malam Terkunci: Suasana malam pekat & kabut tebal aktif sempurna sebelum player jatuh ke jurang.",
            "Mantap Sekali!");
    }

    public static void BuildForestMap75x75()
    {
        // 1. Dapatkan atau Buat Terrain Default Baru (Ukuran 75x75m)
        Terrain hutanTerrain = GetOrCreateHutanTerrain();
        if (hutanTerrain == null) return;

        // 2. Pahatkan Kontur Heightmap & 3 Area Datar
        SculptHutanHeightmap(hutanTerrain.terrainData);

        // 3. Cat Tekstur Tanah (Splatmaps / Alphamaps)
        PaintHutanTextures(hutanTerrain.terrainData);

        // 4. Daftarkan Prototipe Pohon & Tanam Pohon Berkelompok di Lereng Bukit
        PlantTreesOnSlopes(hutanTerrain.terrainData);

        // 5. Tata Seluruh Objek, Pagar Jalan, Tong Bakar, Shelter & Triggers
        SetupAllZoneObjects(hutanTerrain);

        // 6. Optimasi Khusus Mobile 60 FPS
        ApplyTerrainMobileSettings(hutanTerrain);
        KarthuliaMobileOptimizer.OptimizeKarthuliaScene(false);

        // 7. Simpan Scene & Aset
        EditorUtility.SetDirty(hutanTerrain.terrainData);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();

        Debug.Log("[KarthuliaHutan75x75Builder] Sukses membangun Terrain Hutan 75x75m dengan 3 Area Datar, Jalan Berpagar, & Rumpun Pohon!");
    }

    private static Terrain GetActiveHutanTerrain()
    {
        Terrain[] terrains = Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var t in terrains)
        {
            if (t.name.Contains("Hutan")) return t;
        }
        return null;
    }

    private static Terrain GetOrCreateHutanTerrain()
    {
        Terrain hutanTerrain = GetActiveHutanTerrain();

        string tdPath = $"{TerrainDir}/Karthulia_Hutan_75x75_TerrainData.asset";
        TerrainData td = AssetDatabase.LoadAssetAtPath<TerrainData>(tdPath);
        if (td == null)
        {
            td = new TerrainData();
            AssetDatabase.CreateAsset(td, tdPath);
        }

        // Ukuran 75m x 16m x 75m
        td.size = new Vector3(75f, 16f, 75f);
        td.heightmapResolution = 129;
        td.SetDetailResolution(128, 16);
        td.alphamapResolution = 128;
        td.baseMapResolution = 256;

        if (hutanTerrain == null)
        {
            GameObject go = Terrain.CreateTerrainGameObject(td);
            go.name = "Terrain_Hutan_Karthulia";
            go.transform.position = Vector3.zero;
            hutanTerrain = go.GetComponent<Terrain>();
        }
        else
        {
            hutanTerrain.terrainData = td;
            hutanTerrain.transform.position = Vector3.zero;
        }

        ApplyTerrainMobileSettings(hutanTerrain);
        SetupTerrainLayers(td);
        return hutanTerrain;
    }

    private static void ApplyTerrainMobileSettings(Terrain t)
    {
        if (t == null) return;
        t.heightmapPixelError = 10f;
        t.basemapDistance = 45f;
        t.detailObjectDistance = 22f;
        t.detailObjectDensity = 0.35f;
        t.treeDistance = 75f;
        t.treeBillboardDistance = 32f;
        t.treeCrossFadeLength = 5f;
        t.treeMaximumFullLODCount = 10;
        t.drawTreesAndFoliage = true;
        t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        t.bakeLightProbesForTrees = false;
        t.deringLightProbesForTrees = false;
        t.Flush();
    }

    private static void SetupTerrainLayers(TerrainData td)
    {
        string[] layerNames = new string[] {
            "ForestFloor_Layer", "TrailRoad_Layer", "BurnedAsh_Layer", "Rock_Layer", "Mud_Layer"
        };

        List<TerrainLayer> layers = new List<TerrainLayer>();
        foreach (var lName in layerNames)
        {
            string p = $"{TerrainDir}/{lName}.terrainlayer";
            TerrainLayer tl = AssetDatabase.LoadAssetAtPath<TerrainLayer>(p);
            if (tl != null) layers.Add(tl);
        }

        if (layers.Count > 0)
        {
            td.terrainLayers = layers.ToArray();
        }
    }

    // =========================================================================
    // 1. SCULPTING HEIGHTMAP: 3 AREA DATAR, JALAN TINGGI, TEBING JURANG, BUKIT
    // =========================================================================
    public static void SculptHutanHeightmap(TerrainData td)
    {
        int res = td.heightmapResolution;
        float[,] heights = new float[res, res];
        float totalHeightY = td.size.y; // 16m

        // Ketinggian Landmark dalam meter
        float hBase = 2.8f / totalHeightY;
        float h1_norm = 3.2f / totalHeightY;  // Zona 1 (Spawn & Shelter)
        float hj_norm = 4.8f / totalHeightY;  // Pertigaan Bukit (Jalan Punggung Bukit)
        float h2_norm = 3.6f / totalHeightY;  // Zona 2 (Tong Bakar)
        float h3_norm = 7.5f / totalHeightY;  // Zona 3 (Puncak Tebing Jurang)

        float r1 = 6.0f; // Radius Zona 1
        float rj = 5.0f; // Radius Pertigaan
        float r2 = 6.0f; // Radius Zona 2
        float r3 = 5.5f; // Radius Zona 3

        float trailRadius = 3.6f;

        for (int y = 0; y < res; y++)
        {
            float nz = (float)y / (res - 1);
            float worldZ = nz * 75f;

            for (int x = 0; x < res; x++)
            {
                float nx = (float)x / (res - 1);
                float worldX = nx * 75f;
                Vector2 pt = new Vector2(worldX, worldZ);

                // Kontur bukit bergelombang alami
                float hillNoise = Mathf.PerlinNoise(nx * 3.8f, nz * 3.8f);
                float hillNoise2 = Mathf.PerlinNoise(nx * 8.5f + 1.2f, nz * 8.5f + 2.7f) * 0.4f;
                float currentH = hBase + ((hillNoise + hillNoise2) - 0.5f) * (2.8f / totalHeightY);

                // 1. Bobot Dataran Zona 1 (Spawn)
                float d1 = Vector2.Distance(pt, Zone1_Spawn);
                float w1 = 1f - Mathf.Clamp01(d1 / r1);

                // 2. Bobot Dataran Pertigaan
                float dj = Vector2.Distance(pt, ZoneJunction);
                float wj = 1f - Mathf.Clamp01(dj / rj);

                // 3. Bobot Dataran Zona 2 (Tong Bakar)
                float d2 = Vector2.Distance(pt, Zone2_TongBakar);
                float w2 = 1f - Mathf.Clamp01(d2 / r2);

                // 4. Bobot Dataran Zona 3 (Jurang Tebing)
                float d3 = Vector2.Distance(pt, Zone3_Jurang);
                float w3 = 1f - Mathf.Clamp01(d3 / r3);

                // 5. Jalur Jalan Setapak yang Agak Tinggi (Elevated Ridge Trails)
                float tA, tB, tC;
                float distA = DistanceToSegment(pt, Zone1_Spawn, ZoneJunction, out tA);
                float distB = DistanceToSegment(pt, ZoneJunction, Zone2_TongBakar, out tB);
                float distC = DistanceToSegment(pt, ZoneJunction, Zone3_Jurang, out tC);

                float wTrailA = 1f - Mathf.Clamp01(distA / trailRadius);
                float wTrailB = 1f - Mathf.Clamp01(distB / trailRadius);
                float wTrailC = 1f - Mathf.Clamp01(distC / trailRadius);

                float hTrailA = Mathf.Lerp(h1_norm, hj_norm, tA) + (0.35f / totalHeightY);
                float hTrailB = Mathf.Lerp(hj_norm, h2_norm, tB) + (0.35f / totalHeightY);
                float hTrailC = Mathf.Lerp(hj_norm, h3_norm, tC) + (0.45f / totalHeightY);

                // Terapkan jalan yang agak tinggi
                if (wTrailA > 0f) currentH = Mathf.Lerp(currentH, hTrailA, Mathf.SmoothStep(0f, 1f, wTrailA));
                if (wTrailB > 0f) currentH = Mathf.Lerp(currentH, hTrailB, Mathf.SmoothStep(0f, 1f, wTrailB));
                if (wTrailC > 0f) currentH = Mathf.Lerp(currentH, hTrailC, Mathf.SmoothStep(0f, 1f, wTrailC));

                // Ratakan 3 Zona Datar
                if (w1 > 0f) currentH = Mathf.Lerp(currentH, h1_norm, Mathf.SmoothStep(0f, 1f, w1));
                if (wj > 0f) currentH = Mathf.Lerp(currentH, hj_norm, Mathf.SmoothStep(0f, 1f, wj));
                if (w2 > 0f) currentH = Mathf.Lerp(currentH, h2_norm, Mathf.SmoothStep(0f, 1f, w2));
                if (w3 > 0f) currentH = Mathf.Lerp(currentH, h3_norm, Mathf.SmoothStep(0f, 1f, w3));

                // --- 6. JURANG TEBING CURAM DI ZONA 3 (CLIFF DROP SEDALAM 6.3m) ---
                if (worldX > 61f && worldZ > 46f)
                {
                    float cliffEdgeX = 62.5f + (Mathf.PerlinNoise(worldZ * 0.35f, 8.4f) - 0.5f) * 2.2f;
                    if (worldX >= cliffEdgeX)
                    {
                        float cliffDropT = Mathf.Clamp01((worldX - cliffEdgeX) / 3.8f);
                        float bottomH = 1.2f / totalHeightY; // Dasar jurang tebing anjlok
                        currentH = Mathf.Lerp(currentH, bottomH, Mathf.SmoothStep(0f, 1f, cliffDropT));
                    }
                }

                // --- 7. BUKIT PERIMETER PELINDUNG DI PINGGIRAN (AGAR TIDAK JATUH DARI MAP) ---
                float borderDist = Mathf.Min(worldX, 75f - worldX, worldZ, 75f - worldZ);
                bool isCliffSide = (worldX > 61f && worldZ > 46f);
                if (borderDist < 6.5f && !isCliffSide)
                {
                    float wallT = 1f - (borderDist / 6.5f);
                    float wallH = (12.2f + hillNoise * 3.2f) / totalHeightY;
                    currentH = Mathf.Lerp(currentH, wallH, wallT * wallT);
                }

                heights[y, x] = Mathf.Clamp01(currentH);
            }
        }

        td.SetHeights(0, 0, heights);
    }

    private static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b, out float t)
    {
        Vector2 ab = b - a;
        float lenSq = ab.sqrMagnitude;
        if (lenSq < 0.0001f)
        {
            t = 0f;
            return Vector2.Distance(p, a);
        }
        t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
        Vector2 proj = a + t * ab;
        return Vector2.Distance(p, proj);
    }

    // =========================================================================
    // 2. TEXTURING (SPLATMAPS): CAT JALAN TANAH, ABU BAKARAN, BEBATUAN TEBING
    // =========================================================================
    public static void PaintHutanTextures(TerrainData td)
    {
        if (td.terrainLayers == null || td.terrainLayers.Length < 4) return;

        int aRes = 128;
        td.alphamapResolution = aRes;
        int layerCount = td.terrainLayers.Length;
        float[,,] maps = new float[aRes, aRes, layerCount];

        for (int y = 0; y < aRes; y++)
        {
            float nz = (float)y / (aRes - 1);
            float worldZ = nz * 75f;

            for (int x = 0; x < aRes; x++)
            {
                float nx = (float)x / (aRes - 1);
                float worldX = nx * 75f;
                Vector2 pt = new Vector2(worldX, worldZ);

                float forest = 1.0f;
                float trail = 0.0f;
                float burnedAsh = 0.0f;
                float rock = 0.0f;
                float mud = 0.0f;

                // 1. Jalur Jalan Setapak (TrailRoad)
                float tA, tB, tC;
                float distA = DistanceToSegment(pt, Zone1_Spawn, ZoneJunction, out tA);
                float distB = DistanceToSegment(pt, ZoneJunction, Zone2_TongBakar, out tB);
                float distC = DistanceToSegment(pt, ZoneJunction, Zone3_Jurang, out tC);
                float dJ = Vector2.Distance(pt, ZoneJunction);

                float minDist = Mathf.Min(distA, distB, distC);
                if (dJ < 5.0f) minDist = Mathf.Min(minDist, dJ);

                if (minDist < 3.2f)
                {
                    trail = Mathf.SmoothStep(1.0f, 0.0f, minDist / 3.2f);
                }

                // 2. Zona 2 (Karhutla Burned Ash)
                float d2 = Vector2.Distance(pt, Zone2_TongBakar);
                if (d2 < 8.5f)
                {
                    burnedAsh = Mathf.SmoothStep(1.0f, 0.0f, d2 / 8.5f) * 0.95f;
                }

                // 3. Zona 3 & Jurang (Bebatuan Tebing & Longsor)
                if (worldX > 60f && worldZ > 45f)
                {
                    float dCliffEdge = Mathf.Abs(worldX - 63f);
                    rock = Mathf.Clamp01(1.0f - (dCliffEdge / 7.0f));
                }

                // 4. Tebing Bukit Pembatas Luar (Rock)
                float borderDist = Mathf.Min(worldX, 75f - worldX, worldZ, 75f - worldZ);
                if (borderDist < 5.5f)
                {
                    float rT = 1f - (borderDist / 5.5f);
                    rock = Mathf.Max(rock, rT * 0.85f);
                }

                // Normalisasi alphamap
                forest = Mathf.Clamp01(forest - trail - burnedAsh - rock);

                // Layer: 0=ForestFloor, 1=TrailRoad, 2=BurnedAsh, 3=Rock, 4=Mud
                maps[y, x, 0] = forest;
                maps[y, x, 1] = trail;
                maps[y, x, 2] = burnedAsh;
                maps[y, x, 3] = rock;
                if (layerCount > 4) maps[y, x, 4] = mud;
            }
        }

        td.SetAlphamaps(0, 0, maps);
    }

    // =========================================================================
    // 3. SEBARAN POHON DI LERENG BUKIT (130 POHON RAPAT, RUMPUN LEBAT & RINGAN)
    // =========================================================================
    public static void PlantTreesOnSlopes(TerrainData td)
    {
        int tc, dc;
        KarthuliaNatureBuilder.RegisterPrototypesToTerrainInstance(td, out tc, out dc);
        if (td.treePrototypes == null || td.treePrototypes.Length == 0) return;

        List<TreeInstance> list = new List<TreeInstance>();
        Random.InitState(7575);

        int targetTreeCount = 135;

        // 14 Titik Pusat Rumpun Hutan (Grove Centers) di Lereng Bukit 75x75m
        List<Vector2> clusterCenters = new List<Vector2>()
        {
            new Vector2(8f, 32f),   // Lereng barat bawah
            new Vector2(10f, 48f),  // Lereng barat tengah
            new Vector2(28f, 24f),  // Lembah antara Spawn & Pertigaan
            new Vector2(28f, 48f),  // Lereng antara Pertigaan & Tong Bakar
            new Vector2(38f, 18f),  // Lereng bukit selatan tengah
            new Vector2(48f, 26f),  // Lereng bukit tenggara
            new Vector2(46f, 46f),  // Lereng sebelum tebing jurang
            new Vector2(36f, 66f),  // Lereng bukit utara
            new Vector2(58f, 32f),  // Puncak bukit timur
            new Vector2(6f, 12f),   // Tepi sudut barat daya
            new Vector2(6f, 66f),   // Tepi sudut barat laut
            new Vector2(68f, 16f),  // Sudut tenggara atas
            new Vector2(22f, 70f),  // Bukit utara belakang tong bakar
            new Vector2(50f, 66f)   // Bukit utara atas
        };

        // 1. Tanam Pohon Berkelompok Rapat (Clustered Trees: jarak 1.8 - 3.5m antar pohon)
        foreach (var center in clusterCenters)
        {
            int treesInCluster = Random.Range(5, 9);
            for (int k = 0; k < treesInCluster; k++)
            {
                if (list.Count >= targetTreeCount) break;

                Vector2 offset = Random.insideUnitCircle * Random.Range(1.8f, 4.6f);
                Vector2 pt = center + offset;
                pt = new Vector2(Mathf.Clamp(pt.x, 3.5f, 71.5f), Mathf.Clamp(pt.y, 3.5f, 71.5f));

                if (!IsValidTreePosition(pt, list)) continue;

                AddTreeInstance(td, list, pt);
            }
        }

        // 2. Sebar Pohon Tambahan di Lereng Bukit Terbuka
        for (int i = 0; i < 800 && list.Count < targetTreeCount; i++)
        {
            float wx = Random.Range(4.5f, 70.5f);
            float wz = Random.Range(4.5f, 70.5f);
            Vector2 pt = new Vector2(wx, wz);

            if (!IsValidTreePosition(pt, list)) continue;

            AddTreeInstance(td, list, pt);
        }

        td.SetTreeInstances(list.ToArray(), true);
    }

    private static bool IsValidTreePosition(Vector2 pt, List<TreeInstance> existingTrees)
    {
        // JANGAN TANAM POHON DI 3 AREA DATAR
        if (Vector2.Distance(pt, Zone1_Spawn) < 5.8f) return false;
        if (Vector2.Distance(pt, Zone2_TongBakar) < 6.2f) return false;
        if (Vector2.Distance(pt, Zone3_Jurang) < 5.5f) return false;
        if (Vector2.Distance(pt, ZoneJunction) < 4.5f) return false;

        // JANGAN TANAM POHON DI TENGAH BADAN JALAN SETAPAK (bersihkan lebar 2.0m)
        float tA, tB, tC;
        float dA = DistanceToSegment(pt, Zone1_Spawn, ZoneJunction, out tA);
        float dB = DistanceToSegment(pt, ZoneJunction, Zone2_TongBakar, out tB);
        float dC = DistanceToSegment(pt, ZoneJunction, Zone3_Jurang, out tC);
        if (Mathf.Min(dA, dB, dC) < 2.0f) return false;

        // JANGAN TANAM DI DASAR JURANG TERJAL
        if (pt.x > 62f && pt.y > 45f) return false;

        // Jarak minimum antar pohon rapat: 1.8 meter
        for (int i = 0; i < existingTrees.Count; i++)
        {
            Vector2 existingPos = new Vector2(existingTrees[i].position.x * 75f, existingTrees[i].position.z * 75f);
            if (Vector2.Distance(pt, existingPos) < 1.8f) return false;
        }

        return true;
    }

    private static void AddTreeInstance(TerrainData td, List<TreeInstance> list, Vector2 pt)
    {
        float nx = pt.x / 75f;
        float nz = pt.y / 75f;

        // Tentukan variasi pohon sesuai zona
        int protoIdx = 0;
        if (Vector2.Distance(pt, Zone2_TongBakar) < 16f)
        {
            // Dekat area pembakaran: Pohon hangus terbakar
            protoIdx = Random.value > 0.35f ? 4 : 3;
        }
        else if (Vector2.Distance(pt, Zone3_Jurang) < 16f)
        {
            // Dekat tebing jurang: Pohon mati ranting
            protoIdx = Random.value > 0.4f ? 3 : 0;
        }
        else
        {
            // Lereng bukit rimba: Pinus lebat, Beringin, Rimba sedang
            float roll = Random.value;
            if (roll < 0.45f) protoIdx = 0;      // Beringin lebat
            else if (roll < 0.80f) protoIdx = 1; // Pohon rimba sedang
            else protoIdx = 6;                   // Pinus tinggi lebat
        }

        protoIdx = Mathf.Clamp(protoIdx, 0, td.treePrototypes.Length - 1);

        TreeInstance tree = new TreeInstance();
        tree.position = new Vector3(nx, td.GetInterpolatedHeight(nx, nz) / td.size.y, nz);
        tree.prototypeIndex = protoIdx;
        tree.widthScale = Random.Range(0.85f, 1.30f);
        tree.heightScale = Random.Range(0.85f, 1.35f);
        tree.color = Color.white;
        tree.lightmapColor = Color.white;
        list.Add(tree);
    }

    // =========================================================================
    // 4. PENATAAN SELURUH OBJEK, PAGAR KAYU, PROPS, TONG BAKAR & TRIGGERS
    // =========================================================================
    public static void SetupAllZoneObjects(Terrain terrain)
    {
        GameObject envFolder = GameObject.Find("--- [7. ENVIRONMENT (EDIT HERE)] ---");
        if (envFolder == null) envFolder = GameObject.Find("--- [7. ENVIRONMENT] ---");
        if (envFolder == null) envFolder = new GameObject("--- [7. ENVIRONMENT (EDIT HERE)] ---");

        Material woodMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialDir}/M_Bark_Mahoni.mat");
        if (woodMat == null) woodMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialDir}/Wood light.mat");
        Material burntMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialDir}/M_Burnt_Bark_Full.mat");
        if (burntMat == null) burntMat = woodMat;
        Material barrelMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialDir}/Barrel.mat");
        GameObject boxPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BoxModelPath);

        // --- ZONA 1: SPAWN AWAL & SHELTER POS (X: 18, Z: 15) ---
        SetupZone1_SpawnShelter(terrain, envFolder.transform, woodMat);

        // --- ZONA 2: TONG PEMBAKAR HUTAN & BARANG BUKTI (X: 18, Z: 60) ---
        SetupZone2_TongBakar(terrain, envFolder.transform, barrelMat, burntMat, boxPrefab);

        // --- ZONA 3: PUNCAK TEBING JURANG & TRIGGER JATUH (X: 58, Z: 58) ---
        SetupZone3_Jurang(terrain, envFolder.transform, woodMat);

        // --- PERTIGAAN BUKIT: STORM TRIGGER & TIANG LENTERA (X: 38, Z: 36) ---
        SetupJunctionAndStormTrigger(terrain, envFolder.transform, woodMat);

        // --- PAGAR KAYU DI TEPI JALAN SETAPAK (ALONG TRAILS) ---
        BuildElevatedTrailFences(terrain, envFolder.transform, woodMat);

        // Hubungkan referensi ke KarhutlaStoryPrologue & Kunci Suasana Malam
        SyncPrologueReferences(terrain);
    }

    private static void SetupZone1_SpawnShelter(Terrain terrain, Transform parent, Material woodMat)
    {
        GameObject z1Root = GetOrCreateSubfolder(parent, "Zona1_Basecamp_Shelter");

        float gy = terrain.SampleHeight(new Vector3(Zone1_Spawn.x, 0f, Zone1_Spawn.y)) + terrain.transform.position.y;
        Vector3 spawnPos = new Vector3(Zone1_Spawn.x, gy, Zone1_Spawn.y);

        // Pos Shelter Kayu
        GameObject shelter = GameObject.Find("Cube_Shelter_Placeholder");
        if (shelter == null) shelter = GameObject.CreatePrimitive(PrimitiveType.Cube);
        shelter.name = "Cube_Shelter_Placeholder";
        shelter.transform.SetParent(z1Root.transform, true);
        shelter.transform.position = new Vector3(spawnPos.x - 1.2f, gy + 1.4f, spawnPos.z - 1.2f);
        shelter.transform.localScale = new Vector3(3.8f, 2.8f, 3.8f);
        if (woodMat != null) shelter.GetComponent<MeshRenderer>().sharedMaterial = woodMat;
        shelter.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // Api Unggun Hangat
        Vector3 firePos = new Vector3(spawnPos.x + 2.2f, gy, spawnPos.z + 1.5f);
        KarthuliaCampfireBuilder.BuildOrUpdateLargeCampfire(firePos, z1Root.transform);

        // Pindahkan Player Controller ke Posisi Spawn Awal
        PlayerController pc = Object.FindFirstObjectByType<PlayerController>();
        if (pc != null)
        {
            CharacterController cc = pc.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            pc.transform.position = new Vector3(spawnPos.x, gy + 0.15f, spawnPos.z);
            pc.transform.rotation = Quaternion.Euler(0f, 45f, 0f); // Menghadap ke arah jalan setapak menuju Pertigaan
            if (cc != null) cc.enabled = true;
        }
    }

    private static void SetupZone2_TongBakar(Terrain terrain, Transform parent, Material barrelMat, Material burntMat, GameObject boxPrefab)
    {
        GameObject z2Root = GetOrCreateSubfolder(parent, "Zona2_Tong_Pembakar_Hutan");

        float gy = terrain.SampleHeight(new Vector3(Zone2_TongBakar.x, 0f, Zone2_TongBakar.y)) + terrain.transform.position.y;
        Vector3 center = new Vector3(Zone2_TongBakar.x, gy, Zone2_TongBakar.y);

        // 4x Tong Drum Minyak Pembakar Hutan
        GameObject barrelPrefab1 = AssetDatabase.LoadAssetAtPath<GameObject>(BarrelModel1);
        GameObject barrelPrefab2 = AssetDatabase.LoadAssetAtPath<GameObject>(BarrelModel2);

        SpawnBarrel(z2Root.transform, "Tong_Minyak_1", center + new Vector3(-1.2f, 0f, -0.8f), Quaternion.identity, barrelPrefab1, barrelMat, terrain);
        SpawnBarrel(z2Root.transform, "Tong_Minyak_2", center + new Vector3(1.0f, 0f, 0.6f), Quaternion.identity, barrelPrefab1, barrelMat, terrain);
        SpawnBarrel(z2Root.transform, "Tong_Minyak_Terguling_3", center + new Vector3(1.6f, 0f, -1.0f), Quaternion.Euler(85f, 40f, 0f), barrelPrefab2, barrelMat, terrain);
        SpawnBarrel(z2Root.transform, "Tong_Minyak_Terbuka_4", center + new Vector3(-1.4f, 0f, 1.0f), Quaternion.identity, barrelPrefab2, barrelMat, terrain);

        // Peti-Peti Kayu Suplai
        if (boxPrefab != null)
        {
            GameObject box1 = Object.Instantiate(boxPrefab, z2Root.transform);
            box1.name = "Peti_Suplai_Bakar_1";
            box1.transform.position = new Vector3(center.x - 2.5f, gy + 0.35f, center.z);
            box1.transform.localScale = Vector3.one * 0.75f;
            DisableAllShadows(box1);
        }

        // Tumpukan Kayu Bakar Arang
        KarthuliaEnvironmentPopulator.CreateCleanFirewoodStack(z2Root.transform, "Tumpukan_Kayu_Arang_Bakar", center + new Vector3(0f, 0f, 2.0f), terrain, burntMat, burntMat);

        // Papan Peringatan Kejahatan Hutan
        KarthuliaEnvironmentPopulator.CreateCleanWarningSign(z2Root.transform, "Papan_Bahaya_Kebakaran_Hutan", center + new Vector3(-2.8f, 0f, -2.0f), terrain, burntMat);
    }

    private static void SpawnBarrel(Transform parent, string name, Vector3 pos, Quaternion rot, GameObject prefab, Material mat, Terrain terrain)
    {
        GameObject b = null;
        if (prefab != null)
        {
            b = Object.Instantiate(prefab, parent);
        }
        else
        {
            b = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            b.transform.localScale = new Vector3(0.7f, 0.9f, 0.7f);
        }

        b.name = name;
        b.transform.SetParent(parent, true);

        float y = terrain.SampleHeight(pos) + terrain.transform.position.y;
        b.transform.position = new Vector3(pos.x, y + 0.45f, pos.z);
        b.transform.rotation = rot;

        if (mat != null)
        {
            foreach (var r in b.GetComponentsInChildren<Renderer>())
            {
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
        }
    }

    private static void SetupZone3_Jurang(Terrain terrain, Transform parent, Material woodMat)
    {
        GameObject z3Root = GetOrCreateSubfolder(parent, "Zona3_Puncak_Jurang_Amblas");

        float gy = terrain.SampleHeight(new Vector3(Zone3_Jurang.x, 0f, Zone3_Jurang.y)) + terrain.transform.position.y;
        Vector3 cliffPos = new Vector3(Zone3_Jurang.x, gy, Zone3_Jurang.y);

        // Papan Peringatan Bahaya Tebing Jurang
        KarthuliaEnvironmentPopulator.CreateCleanWarningSign(z3Root.transform, "Papan_Peringatan_Jurang", cliffPos + new Vector3(-1.8f, 0f, -1.8f), terrain, woodMat);

        // Batang Pohon Tumbang di Bibir Tebing
        KarthuliaEnvironmentPopulator.CreateCleanFallenTrunk(z3Root.transform, "Batang_Kayu_Bibir_Jurang", cliffPos + new Vector3(1.4f, 0f, 1.2f), terrain, woodMat);

        // Trigger Longsor Jurang (Cube_Jurang_Trigger)
        GameObject cliffTrigger = GameObject.Find("Cube_Jurang_Trigger");
        if (cliffTrigger == null) cliffTrigger = new GameObject("Cube_Jurang_Trigger");
        cliffTrigger.transform.SetParent(z3Root.transform, true);
        cliffTrigger.transform.position = new Vector3(cliffPos.x + 4.2f, gy + 1.5f, cliffPos.z);
        cliffTrigger.transform.localScale = new Vector3(7.5f, 9.0f, 14.0f);

        BoxCollider col = cliffTrigger.GetComponent<BoxCollider>();
        if (col == null) col = cliffTrigger.AddComponent<BoxCollider>();
        col.isTrigger = true;

        CliffFallTrigger comp = cliffTrigger.GetComponent<CliffFallTrigger>();
        if (comp == null) comp = cliffTrigger.AddComponent<CliffFallTrigger>();
    }

    private static void SetupJunctionAndStormTrigger(Terrain terrain, Transform parent, Material woodMat)
    {
        GameObject jRoot = GetOrCreateSubfolder(parent, "Pertigaan_Jalan_Bukit");

        float gy = terrain.SampleHeight(new Vector3(ZoneJunction.x, 0f, ZoneJunction.y)) + terrain.transform.position.y;
        Vector3 jPos = new Vector3(ZoneJunction.x, gy, ZoneJunction.y);

        // Tiang Lentera Kayu di Pertigaan
        KarthuliaEnvironmentPopulator.CreateCleanLanternPost(jRoot.transform, "Tiang_Lentera_Pertigaan", jPos + new Vector3(-2.2f, 0f, -1.0f), terrain, woodMat);

        // Trigger Badai Petir (Cube_Storm_Trigger)
        GameObject stormTrigger = GameObject.Find("Cube_Storm_Trigger");
        if (stormTrigger == null) stormTrigger = new GameObject("Cube_Storm_Trigger");
        stormTrigger.transform.SetParent(jRoot.transform, true);
        stormTrigger.transform.position = new Vector3(jPos.x, gy + 1.5f, jPos.z);
        stormTrigger.transform.localScale = new Vector3(9.0f, 6.5f, 9.0f);

        BoxCollider col = stormTrigger.GetComponent<BoxCollider>();
        if (col == null) col = stormTrigger.AddComponent<BoxCollider>();
        col.isTrigger = true;

        StormWeatherTrigger comp = stormTrigger.GetComponent<StormWeatherTrigger>();
        if (comp == null) comp = stormTrigger.AddComponent<StormWeatherTrigger>();
    }

    // =========================================================================
    // 5. PAGAR KAYU DI TEPI KIRI & KANAN JALAN YANG AGAK TINGGI
    // =========================================================================
    private static void BuildElevatedTrailFences(Terrain terrain, Transform parent, Material woodMat)
    {
        GameObject fenceFolder = GameObject.Find("Pagar_Jalan_Hutan");
        if (fenceFolder == null) fenceFolder = new GameObject("Pagar_Jalan_Hutan");
        fenceFolder.transform.SetParent(parent, true);

        while (fenceFolder.transform.childCount > 0)
        {
            Object.DestroyImmediate(fenceFolder.transform.GetChild(0).gameObject);
        }

        // Pasang pagar di sepanjang 3 segmen jalur setapak 75x75m (4 segmen per sisi jalan)
        BuildFenceLine(fenceFolder.transform, "Pagar_TrailA", Zone1_Spawn + new Vector2(2.0f, 2.0f), ZoneJunction - new Vector2(2.0f, 2.0f), 4, terrain, woodMat);
        BuildFenceLine(fenceFolder.transform, "Pagar_TrailB", ZoneJunction + new Vector2(-2.0f, 2.0f), Zone2_TongBakar + new Vector2(2.0f, -2.0f), 4, terrain, woodMat);
        BuildFenceLine(fenceFolder.transform, "Pagar_TrailC", ZoneJunction + new Vector2(2.0f, 2.0f), Zone3_Jurang + new Vector2(-2.0f, -2.0f), 4, terrain, woodMat);
    }

    private static void BuildFenceLine(Transform parent, string prefix, Vector2 start, Vector2 end, int count, Terrain terrain, Material woodMat)
    {
        Vector2 dir = (end - start).normalized;
        Vector2 perp = new Vector2(-dir.y, dir.x);
        float trailHalfWidth = 2.0f;

        for (int i = 0; i < count; i++)
        {
            float t = (float)(i + 0.5f) / count;
            Vector2 mid = Vector2.Lerp(start, end, t);

            // Sisi Kiri Jalan
            Vector2 leftPt = mid + perp * trailHalfWidth;
            CreateSingleFenceSegment(parent, $"{prefix}_Kiri_{i + 1}", leftPt, dir, 3.2f, terrain, woodMat);

            // Sisi Kanan Jalan
            Vector2 rightPt = mid - perp * trailHalfWidth;
            CreateSingleFenceSegment(parent, $"{prefix}_Kanan_{i + 1}", rightPt, dir, 3.2f, terrain, woodMat);
        }
    }

    private static void CreateSingleFenceSegment(Transform parent, string name, Vector2 pt, Vector2 fwd, float length, Terrain terrain, Material mat)
    {
        GameObject fence = new GameObject(name);
        fence.transform.SetParent(parent, false);

        float y = terrain.SampleHeight(new Vector3(pt.x, 0f, pt.y)) + terrain.transform.position.y;
        fence.transform.position = new Vector3(pt.x, y + 0.45f, pt.y);
        float rotY = Mathf.Atan2(fwd.x, fwd.y) * Mathf.Rad2Deg;
        fence.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

        CreateFencePost(fence.transform, "Tiang_1", new Vector3(0f, 0f, -length * 0.48f), mat);
        CreateFencePost(fence.transform, "Tiang_2", new Vector3(0f, 0f, length * 0.48f), mat);

        CreateFenceRail(fence.transform, "Palang_Atas", new Vector3(0f, 0.22f, 0f), length, mat);
        CreateFenceRail(fence.transform, "Palang_Bawah", new Vector3(0f, -0.15f, 0f), length, mat);

        BoxCollider col = fence.AddComponent<BoxCollider>();
        col.size = new Vector3(0.35f, 1.1f, length);
        col.center = Vector3.zero;

        DisableAllShadows(fence);
    }

    private static void CreateFencePost(Transform parent, string name, Vector3 localPos, Material mat)
    {
        GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        post.name = name;
        post.transform.SetParent(parent, false);
        post.transform.localPosition = localPos;
        post.transform.localScale = new Vector3(0.12f, 0.55f, 0.12f);
        if (mat != null) post.GetComponent<Renderer>().sharedMaterial = mat;
        DisableAllShadows(post);
    }

    private static void CreateFenceRail(Transform parent, string name, Vector3 localPos, float length, Material mat)
    {
        GameObject rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
        rail.name = name;
        rail.transform.SetParent(parent, false);
        rail.transform.localPosition = localPos;
        rail.transform.localScale = new Vector3(0.08f, 0.12f, length);
        if (mat != null) rail.GetComponent<Renderer>().sharedMaterial = mat;
        DisableAllShadows(rail);
    }

    private static void DisableAllShadows(GameObject go)
    {
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
    }

    private static GameObject GetOrCreateSubfolder(Transform parent, string name)
    {
        Transform child = parent.Find(name);
        if (child != null) return child.gameObject;
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, true);
        return go;
    }

    private static void SyncPrologueReferences(Terrain terrain)
    {
        KarhutlaStoryPrologue prologue = Object.FindFirstObjectByType<KarhutlaStoryPrologue>();
        if (prologue != null)
        {
            GameObject shelter = GameObject.Find("Cube_Shelter_Placeholder");
            GameObject campfire = GameObject.Find("Campfire_ApiUnggun_Besar");
            GameObject stormTrig = GameObject.Find("Cube_Storm_Trigger");
            GameObject cliffTrig = GameObject.Find("Cube_Jurang_Trigger");

            if (shelter != null) prologue.shelterObject = shelter;
            if (campfire != null) prologue.campfireObject = campfire;
            if (stormTrig != null) prologue.stormWeatherTrigger = stormTrig.GetComponent<Collider>();
            if (cliffTrig != null) prologue.cliffTrigger = cliffTrig.GetComponent<Collider>();
            prologue.terrainHutan = terrain.gameObject;

            // Pastikan atmosfer malam terkunci pekat selama berada di Hutan
            prologue.ApplyDarkForestLightingRuntime();

            EditorUtility.SetDirty(prologue);
        }
    }
}
#endif