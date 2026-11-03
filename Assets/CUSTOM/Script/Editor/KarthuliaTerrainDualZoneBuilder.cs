#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.IO;
using System.Collections.Generic;
using Object = UnityEngine.Object;

/// <summary>
/// Membangun 2 Terrain khusus untuk episode Karthulia:
/// 1. Terrain Hutan (200x200m): Bukit bergelombang, dataran shelter tinggi, dan jurang tebing terjal 15 meter! (Malam Mendung Badai)
/// 2. Terrain Desa (200x200m): Lembah pemukiman bertingkat, alur sungai/kanal gambut kering, dikelilingi pegunungan alami. (Siang Hari Asap Gambut)
/// Menempatkan seluruh objek: Rumah Warga, Ghost (Musuh), Pintu Keluar, Kunci, Puzzles, Jumpscare, dan Triggers.
/// </summary>
public static class KarthuliaTerrainDualZoneBuilder
{
    private const string TerrainDir = "Assets/CUSTOM/Terrain";
    private const string SkyDir = "Assets/CUSTOM/SKY";

    [InitializeOnLoadMethod]
    private static void AutoEnsureDualTerrains()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
                return;

            string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (string.IsNullOrEmpty(sceneName) || !sceneName.Contains("Karthulia"))
                return;

            Terrain[] allTerrains = Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Terrain hutanT = null;
            Terrain desaT = null;
            int desaCount = 0;
            foreach (var t in allTerrains)
            {
                if (t.name.Contains("Desa"))
                {
                    desaCount++;
                    if (desaT == null) desaT = t;
                }
                else if (t.name.Contains("Hutan") && hutanT == null)
                {
                    hutanT = t;
                }
            }

            bool needsRebuild = hutanT == null || hutanT.terrainData == null || 
                                hutanT.terrainData.size.x != 200f || hutanT.terrainData.size.z != 200f ||
                                desaT == null || desaT.terrainData == null || desaCount > 1;

            if (needsRebuild)
            {
                GenerateAndSetupInScene();
            }
            else
            {
                // Pastikan Terrain Desa SELALU AKTIF agar objek desa (rumah, ghost, pintu) menapak sempurna
                if (desaT != null && !desaT.gameObject.activeSelf)
                {
                    desaT.gameObject.SetActive(true);
                    EditorUtility.SetDirty(desaT.gameObject);
                    EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
                }

                // Pastikan Target_DesaSpawnPoint dan Zone_ForestAreaFog berada di posisi yang benar
                GameObject villageSpawn = GameObject.Find("Target_DesaSpawnPoint");
                GameObject rumahObj = GameObject.Find("Rumah_Warga_Desa");
                if (villageSpawn != null && rumahObj != null)
                {
                    float safeY = rumahObj.transform.position.y + 1.42f;
                    if (villageSpawn.transform.position.y < safeY - 0.2f)
                    {
                        villageSpawn.transform.position = new Vector3(rumahObj.transform.position.x - 0.85f, safeY, rumahObj.transform.position.z + 1.4f);
                        EditorUtility.SetDirty(villageSpawn.transform);
                        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
                    }
                }

                GameObject zoneFog = GameObject.Find("Zone_ForestAreaFog");
                if (zoneFog != null && zoneFog.transform.parent != null && zoneFog.transform.parent.name.Contains("Terrain_Hutan"))
                {
                    GameObject lightFolder = GameObject.Find("--- [2. LIGHTING (EDIT HERE)] ---");
                    if (lightFolder == null) lightFolder = GameObject.Find("--- [2. LIGHTING] ---");
                    if (lightFolder != null) zoneFog.transform.SetParent(lightFolder.transform, true);
                    else zoneFog.transform.SetParent(null, true);
                    EditorUtility.SetDirty(zoneFog);
                    EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
                }
            }
        };
    }

    [MenuItem("Horror Tools/Terrain/Terapkan Terrain Width 200x200 & Update Semua Objek (Rumah, Ghost, Pintu)", priority = 200)]
    public static void ApplyTerrain200x200Menu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            return;

        GenerateAndSetupInScene();

        EditorUtility.DisplayDialog("Sukses Ukuran 200x200!",
            "Terrain Width & Length Berhasil Disetel Menjadi 200x200m!\n\n" +
            "• Terrain Width: 200 meter\n" +
            "• Terrain Length: 200 meter\n" +
            "• Terrain Height: 35 meter\n\n" +
            "Seluruh Posisi Objek Telah Disesuaikan:\n" +
            "1. Shelter & Player: (X: 100, Z: 40)\n" +
            "2. Api Unggun Besar: (X: 100, Z: 48)\n" +
            "3. Trigger 1 Cuaca: (X: 100, Z: 65)\n" +
            "4. Trigger 2 Jurang: (X: 100, Z: 86)\n" +
            "5. Rumah Warga Desa: (X: 400, Z: 85)\n" +
            "6. Ghost (Musuh) & Patroli Waypoints: (X: 390, Z: 125)\n" +
            "7. Pintu Keluar Desa & WinTrigger: (X: 400, Z: 165)\n" +
            "8. Jumpscare: (X: 400, Z: 115)", "Mantap!");
    }

    [MenuItem("Horror Tools/Terrain/Generate Dual Terrains (Hutan Malam & Desa Siang)", priority = 201)]
    public static void GenerateDualTerrainsMenu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            return;

        GenerateAndSetupInScene();

        EditorUtility.DisplayDialog("Sukses!",
            "2 Terrain Luas (200x200m) & Topografi Berbukit/Jurang Berhasil Dibuat!\n\n" +
            "1. Terrain Hutan (200x200m):\n" +
            "   • Dataran Shelter Tinggi (ketinggian ~18m)\n" +
            "   • Bukit-bukit bergelombang alami\n" +
            "   • JURANG TEBING TERJAL curam sedalam ~15 meter\n" +
            "   • Suasana: Malam Mendung Badai & Hujan (Tanpa Bintang)\n\n" +
            "2. Terrain Desa (200x200m):\n" +
            "   • Lembah pemukiman luas bertingkat\n" +
            "   • Posisi Rumah Warga, Ghost (Musuh), & Pintu Keluar diselaraskan rapi\n" +
            "   • Kanal/sungai gambut kering meander\n" +
            "   • Dikelilingi bukit pembatas alami\n" +
            "   • Suasana: Siang Hari Berasap Gambut\n\n" +
            "3. Transisi Dinamis: Saat jatuh ke jurang, Terrain berganti otomatis saat layar hitam!", "Keren!");
    }

    [MenuItem("Horror Tools/Terrain/Bake NavMesh Area Desa Karthulia", priority = 203)]
    public static void BakeNavMeshMenu()
    {
        TryBakeNavMesh();
        EditorUtility.DisplayDialog("Bake NavMesh Selesai", "NavMesh untuk area pemukiman desa Karthulia berhasil di-bake!", "OK");
    }

    public static void GenerateAndSetupInScene()
    {
        if (!AssetDatabase.IsValidFolder(TerrainDir))
        {
            AssetDatabase.CreateFolder("Assets/CUSTOM", "Terrain");
        }

        // 1. Buat Material Skybox Siang (jika belum ada)
        Material daySkyMat = GetOrCreateDaySkybox();

        // 2. Buat atau perbarui TerrainData Hutan (200x200m)
        TerrainData hutanData = GenerateHutanTerrainData();

        // 3. Buat atau perbarui TerrainData Desa (200x200m)
        TerrainData desaData = GenerateDesaTerrainData();

        // 4. Instansiasi / Konfigurasi Objek Terrain di Scene Aktif
        SetupTerrainsInScene(hutanData, desaData, daySkyMat);

        if (!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isPlaying)
        {
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }
    }

    private static Material GetOrCreateDaySkybox()
    {
        string path = $"{SkyDir}/karthulia_day_sky.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Shader proceduralSkyShader = Shader.Find("Skybox/Procedural");
            if (proceduralSkyShader == null) proceduralSkyShader = Shader.Find("Standard");

            mat = new Material(proceduralSkyShader);
            mat.name = "karthulia_day_sky";
            mat.SetFloat("_SunSize", 0.04f);
            mat.SetFloat("_AtmosphereThickness", 1.35f);
            mat.SetColor("_SkyTint", new Color(0.70f, 0.65f, 0.58f, 1f));     // Langit siang abu-krem berasap
            mat.SetColor("_GroundColor", new Color(0.32f, 0.28f, 0.22f, 1f)); // Refleksi tanah gambut
            mat.SetFloat("_Exposure", 0.95f);

            AssetDatabase.CreateAsset(mat, path);
            AssetDatabase.SaveAssets();
        }
        return mat;
    }

    private static TerrainData GenerateHutanTerrainData()
    {
        string path = $"{TerrainDir}/Karthulia_Hutan_TerrainData.asset";
        TerrainData td = AssetDatabase.LoadAssetAtPath<TerrainData>(path);
        if (td == null)
        {
            td = new TerrainData();
            AssetDatabase.CreateAsset(td, path);
        }

        int res = 129;
        td.heightmapResolution = res;
        td.size = new Vector3(200f, 35f, 200f);

        float[,] heights = new float[res, res];

        for (int y = 0; y < res; y++)
        {
            float nz = (float)y / (res - 1); // 0.0 to 1.0 (z: 0m to 200m)

            for (int x = 0; x < res; x++)
            {
                float nx = (float)x / (res - 1); // 0.0 to 1.0 (x: 0m to 200m)

                float h = 0f;

                // Zona 1: Dataran Tinggi & Bukit Shelter (Z: 0.0 - 0.42, 0m - 84m)
                if (nz <= 0.42f)
                {
                    float baseH = 0.52f; // ~18.2 meter di atas nol

                    // Bukit-bukit bergelombang alami di sekitar shelter
                    float hillNoise = (Mathf.PerlinNoise(nx * 3.5f + 1.2f, nz * 3.5f + 0.8f) - 0.5f) * 0.12f;
                    float microNoise = (Mathf.PerlinNoise(nx * 8f, nz * 8f) - 0.5f) * 0.03f;

                    // Ratakan area shelter (nx ~ 0.5, nz ~ 0.20, koordinat X: 100m, Z: 40m)
                    float distToShelter = Vector2.Distance(new Vector2(nx, nz), new Vector2(0.5f, 0.20f));
                    float shelterFlatten = Mathf.Clamp01(distToShelter / 0.14f);

                    h = Mathf.Lerp(baseH, baseH + hillNoise + microNoise, shelterFlatten);
                }
                // Zona 2: JURANG TEBING TERJAL (Z: 0.42 - 0.56, 84m - 112m)
                else if (nz <= 0.56f)
                {
                    float t = (nz - 0.42f) / 0.14f; // 0.0 (atas) to 1.0 (dasar jurang)
                    float smoothT = Mathf.SmoothStep(0f, 1f, t);

                    // Turun tajam dari ketinggian 0.52f (18.2m) ke 0.08f (2.8m) -> Jurang curam ~15 meter!
                    float cliffDrop = Mathf.Lerp(0.52f, 0.08f, smoothT);

                    // Lekukan batu tebing karang kasar
                    float rockRoughness = (Mathf.PerlinNoise(nx * 7f, nz * 10f) - 0.5f) * 0.04f * (1f - Mathf.Abs(t - 0.5f) * 1.5f);

                    h = cliffDrop + rockRoughness;
                }
                // Zona 3: Dasar Lembah / Jurang Bawah (Z: 0.56 - 1.0, 112m - 200m)
                else
                {
                    float baseLow = 0.08f; // ~2.8 meter
                    float valleyNoise = (Mathf.PerlinNoise(nx * 4f + 3.1f, nz * 4f + 5.2f) - 0.5f) * 0.04f;

                    // Pagar bukit alami di batas paling utara (nz > 0.88)
                    if (nz > 0.88f)
                    {
                        float wallT = (nz - 0.88f) / 0.12f;
                        baseLow += wallT * wallT * 0.35f;
                    }

                    h = baseLow + valleyNoise;
                }

                heights[y, x] = Mathf.Clamp01(h);
            }
        }

        td.SetHeights(0, 0, heights);

        // Pasang Lapisan Tekstur & Prototype
        SetupTerrainLayers(td, true);
        PaintHutanAlphamaps(td);

        int tc, dc;
        KarthuliaNatureBuilder.RegisterPrototypesToTerrainInstance(td, out tc, out dc);

        EditorUtility.SetDirty(td);
        AssetDatabase.SaveAssets();
        return td;
    }

    private static TerrainData GenerateDesaTerrainData()
    {
        string path = $"{TerrainDir}/Karthulia_Desa_TerrainData.asset";
        TerrainData td = AssetDatabase.LoadAssetAtPath<TerrainData>(path);
        if (td == null)
        {
            td = new TerrainData();
            AssetDatabase.CreateAsset(td, path);
        }

        int res = 129;
        td.heightmapResolution = res;
        td.size = new Vector3(200f, 35f, 200f);

        float[,] heights = new float[res, res];

        for (int y = 0; y < res; y++)
        {
            float nz = (float)y / (res - 1); // 0.0 to 1.0 (z: 0m to 200m)

            for (int x = 0; x < res; x++)
            {
                float nx = (float)x / (res - 1); // 0.0 to 1.0 (x: 0m to 200m)

                // Jarak ke tengah lembah (0.5, 0.5)
                float distFromCenter = Vector2.Distance(new Vector2(nx, nz), new Vector2(0.5f, 0.5f));

                float h = 0.18f; // Ketinggian dasar dataran desa (~6.3 meter)

                // Alur Sungai/Kanal Gambut Kering (Kanal meander dari Barat ke Timur)
                float canalCenter = 0.50f + Mathf.Sin(nx * 5f) * 0.06f;
                float distToCanal = Mathf.Abs(nz - canalCenter);
                if (distToCanal < 0.06f)
                {
                    float canalDepth = (1f - (distToCanal / 0.06f)) * 0.07f; // Cekungan kanal sedalam ~2.5m
                    h -= canalDepth;
                }

                // Undulasi pedesaan alami
                float ruralNoise = (Mathf.PerlinNoise(nx * 3f + 7f, nz * 3f + 2f) - 0.5f) * 0.05f;
                h += ruralNoise;

                // Cekungan Kolam Ikan Warga Kotak (Local X: 116m - 128m, Z: 82.75m - 91.25m, Pusat: 122m, 87m)
                float pondHalfW = 6.0f; // Lebar X: 12m
                float pondHalfL = 4.25f; // Panjang Z: 8.5m
                float pdx = Mathf.Abs(nx * 200f - 122f);
                float pdz = Mathf.Abs(nz * 200f - 87f);
                if (pdx <= pondHalfW + 1.2f && pdz <= pondHalfL + 1.2f)
                {
                    float edgeX = Mathf.Clamp01((pondHalfW + 1.2f - pdx) / 1.2f);
                    float edgeZ = Mathf.Clamp01((pondHalfL + 1.2f - pdz) / 1.2f);
                    float tPond = Mathf.Min(edgeX, edgeZ);
                    // Kedalaman cekungan kolam kotak ~1.6 meter
                    float pondBowl = Mathf.SmoothStep(0f, 1f, tPond) * (1.6f / 35f);
                    h -= pondBowl;
                }

                // Sawah Berundak Terasering (Local X: 34m - 76m, Z: 54m - 96m)
                float lx = nx * 200f;
                float lz = nz * 200f;
                if (lx >= 34f && lx <= 76f && lz >= 54f && lz <= 96f)
                {
                    float sawahTargetH = -1f;
                    bool isRidge = false;

                    // Petak 1: Atas (X: 38 - 58, Z: 77 - 93) -> Target Y: 6.35m (h = 0.1814f)
                    if (lx >= 38f && lx <= 58f && lz >= 77f && lz <= 93f)
                    {
                        float edgeDist = Mathf.Min(Mathf.Min(lx - 38f, 58f - lx), Mathf.Min(lz - 77f, 93f - lz));
                        if (edgeDist < 1.0f) { sawahTargetH = 0.194f; isRidge = true; } // Pematang pembatas (~6.8m)
                        else sawahTargetH = 0.1814f; // Dasar sawah petak 1 (~6.35m)
                    }
                    // Petak 2: Tengah (X: 58 - 74, Z: 75 - 91) -> Target Y: 6.05m (h = 0.1728f)
                    else if (lx >= 58f && lx <= 74f && lz >= 75f && lz <= 91f)
                    {
                        float edgeDist = Mathf.Min(Mathf.Min(lx - 58f, 74f - lx), Mathf.Min(lz - 75f, 91f - lz));
                        if (edgeDist < 1.0f) { sawahTargetH = 0.185f; isRidge = true; } // Pematang pembatas (~6.5m)
                        else sawahTargetH = 0.1728f; // Dasar sawah petak 2 (~6.05m)
                    }
                    // Petak 3: Bawah (X: 40 - 72, Z: 57 - 73) -> Target Y: 5.75m (h = 0.1643f)
                    else if (lx >= 40f && lx <= 72f && lz >= 57f && lz <= 73f)
                    {
                        float edgeDist = Mathf.Min(Mathf.Min(lx - 40f, 72f - lx), Mathf.Min(lz - 57f, 73f - lz));
                        if (edgeDist < 1.0f) { sawahTargetH = 0.177f; isRidge = true; } // Pematang pembatas (~6.2m)
                        else sawahTargetH = 0.1643f; // Dasar sawah petak 3 (~5.75m)
                    }

                    if (sawahTargetH > 0f)
                    {
                        h = Mathf.Lerp(h, sawahTargetH, isRidge ? 0.75f : 0.90f);
                    }
                }

                // Bukit-bukit pembatas lembah di sekeliling peta (Perimeter Mountain Ridges)
                if (distFromCenter > 0.32f)
                {
                    float rimT = Mathf.Clamp01((distFromCenter - 0.32f) / 0.22f);
                    float ridgeNoise = (Mathf.PerlinNoise(nx * 4f, nz * 4f) * 0.15f);
                    h += (rimT * rimT * 0.55f) + ridgeNoise;
                }

                heights[y, x] = Mathf.Clamp01(h);
            }
        }

        td.SetHeights(0, 0, heights);

        // Pasang Lapisan Tekstur & Prototype
        SetupTerrainLayers(td, false);
        PaintDesaAlphamaps(td);

        int tc, dc;
        KarthuliaNatureBuilder.RegisterPrototypesToTerrainInstance(td, out tc, out dc);

        EditorUtility.SetDirty(td);
        AssetDatabase.SaveAssets();
        return td;
    }

    private static void SetupTerrainLayers(TerrainData td, bool isHutan)
    {
        string[] layerNames = isHutan
            ? new string[] { "ForestFloor_Layer", "Rock_Layer", "Mud_Layer", "TrailRoad_Layer", "BurnedAsh_Layer" }
            : new string[] { "TrailRoad_Layer", "ForestFloor_Layer", "Mud_Layer", "Rock_Layer", "BurnedAsh_Layer" };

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

    private static void PaintHutanAlphamaps(TerrainData td)
    {
        if (td.terrainLayers == null || td.terrainLayers.Length < 4) return;

        int aRes = 128;
        td.alphamapResolution = aRes;
        int layerCount = td.terrainLayers.Length;
        float[,,] maps = new float[aRes, aRes, layerCount];

        for (int y = 0; y < aRes; y++)
        {
            float nz = (float)y / (aRes - 1);
            for (int x = 0; x < aRes; x++)
            {
                float nx = (float)x / (aRes - 1);

                float forest = 0f;
                float rock = 0f;
                float mud = 0f;
                float trail = 0f;
                float ash = 0f;

                // Jalur setapak dari shelter ke tebing (Terrain 200x200m)
                float distToTrail = Mathf.Abs(nx - 0.5f);
                bool onTrail = distToTrail < 0.04f && nz >= 0.16f && nz <= 0.43f;

                if (onTrail)
                {
                    trail = 0.85f;
                    forest = 0.15f;
                }
                else if (nz <= 0.42f)
                {
                    // Dataran hutan atas
                    forest = 0.75f;
                    mud = 0.25f;
                }
                else if (nz <= 0.56f)
                {
                    // Dinding jurang tebing terjal (Batu Karang)
                    rock = 0.90f;
                    mud = 0.10f;
                }
                else
                {
                    // Dasar jurang
                    ash = 0.65f;
                    mud = 0.35f;
                }

                maps[y, x, 0] = forest;
                maps[y, x, 1] = rock;
                maps[y, x, 2] = mud;
                maps[y, x, 3] = trail;
                if (layerCount > 4) maps[y, x, 4] = ash;
            }
        }

        td.SetAlphamaps(0, 0, maps);
    }

    private static void PaintDesaAlphamaps(TerrainData td)
    {
        if (td.terrainLayers == null || td.terrainLayers.Length < 4) return;

        int aRes = 128;
        td.alphamapResolution = aRes;
        int layerCount = td.terrainLayers.Length;
        float[,,] maps = new float[aRes, aRes, layerCount];

        for (int y = 0; y < aRes; y++)
        {
            float nz = (float)y / (aRes - 1);
            for (int x = 0; x < aRes; x++)
            {
                float nx = (float)x / (aRes - 1);

                float trail = 0f;
                float forest = 0f;
                float mud = 0f;
                float rock = 0f;
                float ash = 0f;

                float distCenter = Vector2.Distance(new Vector2(nx, nz), new Vector2(0.5f, 0.5f));
                float canalCenter = 0.50f + Mathf.Sin(nx * 5f) * 0.06f;

                // 1. Kolam Ikan Warga Kotak (Local X: 116m - 128m, Z: 82.75m - 91.25m)
                float pdx = Mathf.Abs(nx * 200f - 122f);
                float pdz = Mathf.Abs(nz * 200f - 87f);
                if (pdx <= 6.0f && pdz <= 4.25f)
                {
                    // Dasar kolam kotak berlumpur basah & batuan dasar
                    mud = 0.75f;
                    rock = 0.25f;
                }
                else if (pdx <= 7.2f && pdz <= 5.4f)
                {
                    // Tanggul dan tepian kolam kotak berbatu alam
                    rock = 0.65f;
                    trail = 0.35f;
                }
                // 2. Sawah Berundak Terasering (Local X: 34m - 76m, Z: 54m - 96m)
                else if (nx * 200f >= 34f && nx * 200f <= 76f && nz * 200f >= 54f && nz * 200f <= 96f)
                {
                    float lx = nx * 200f;
                    float lz = nz * 200f;
                    bool inPlot = (lx >= 39f && lx <= 57f && lz >= 78f && lz <= 92f) ||
                                  (lx >= 59f && lx <= 73f && lz >= 76f && lz <= 90f) ||
                                  (lx >= 41f && lx <= 71f && lz >= 58f && lz <= 72f);
                    if (inPlot)
                    {
                        // Bagian dalam petak sawah: Lumpur basah berair & humus
                        mud = 0.80f;
                        forest = 0.20f;
                    }
                    else
                    {
                        // Pematang galengan sawah: Tanah jalan setapak & rumput
                        trail = 0.70f;
                        forest = 0.30f;
                    }
                }
                // 3. Alur kanal
                else if (Mathf.Abs(nz - canalCenter) < 0.05f)
                {
                    mud = 0.70f;
                    ash = 0.30f;
                }
                else if (distCenter > 0.35f)
                {
                    // Bukit perimeter
                    rock = 0.60f;
                    forest = 0.40f;
                }
                else
                {
                    // Pemukiman desa
                    trail = 0.60f;
                    forest = 0.40f;
                }

                maps[y, x, 0] = trail;
                maps[y, x, 1] = forest;
                maps[y, x, 2] = mud;
                maps[y, x, 3] = rock;
                if (layerCount > 4) maps[y, x, 4] = ash;
            }
        }

        td.SetAlphamaps(0, 0, maps);
    }

    private static void SetupTerrainsInScene(TerrainData hutanData, TerrainData desaData, Material daySkyMat)
    {
        GameObject envFolder = GameObject.Find("--- [7. ENVIRONMENT (EDIT HERE)] ---");
        if (envFolder == null) envFolder = GameObject.Find("--- [7. ENVIRONMENT] ---");
        if (envFolder == null) envFolder = new GameObject("--- [7. ENVIRONMENT (EDIT HERE)] ---");

        // Cari seluruh Terrain di scene termasuk yang nonaktif dan bersihkan duplikat
        Terrain[] sceneTerrains = Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        GameObject hutanGO = null;
        GameObject desaGO = null;
        List<GameObject> extraTerrains = new List<GameObject>();

        foreach (var t in sceneTerrains)
        {
            if (t.name.Contains("Desa"))
            {
                if (desaGO == null) desaGO = t.gameObject;
                else extraTerrains.Add(t.gameObject);
            }
            else
            {
                if (hutanGO == null) hutanGO = t.gameObject;
                else extraTerrains.Add(t.gameObject);
            }
        }

        foreach (var extra in extraTerrains)
        {
            Object.DestroyImmediate(extra);
        }

        // 1. Terrain Hutan (Malam)
        if (hutanGO == null)
        {
            hutanGO = Terrain.CreateTerrainGameObject(hutanData);
            hutanGO.name = "Terrain_Hutan_Karthulia";
        }

        hutanGO.transform.SetParent(envFolder.transform, true);
        hutanGO.transform.position = Vector3.zero;

        Terrain hutanTerrain = hutanGO.GetComponent<Terrain>();
        hutanTerrain.terrainData = hutanData;
        hutanTerrain.terrainData.size = new Vector3(200f, 35f, 200f); // Pastikan ukuran Width 200 & Length 200
        TerrainCollider hutanTc = hutanGO.GetComponent<TerrainCollider>();
        if (hutanTc != null) hutanTc.terrainData = hutanData;
        EditorUtility.SetDirty(hutanTerrain.terrainData);
        ConfigureTerrainSettings(hutanTerrain);
        hutanGO.SetActive(true);

        // Bangun Puncak Gunung Tinggi Mengelilingi Lembah Hutan (Pemandangan Pegunungan Raksasa)
        BuildPerimeterMountains(hutanGO.transform);

        // Bangun Sistem Kabut Lantai Hutan Melayang (Khusus Hanya di Hutan)
        BuildOrUpdateForestGroundMist(hutanGO.transform);

        // 2. Terrain Desa (Siang)
        if (desaGO == null)
        {
            desaGO = Terrain.CreateTerrainGameObject(desaData);
            desaGO.name = "Terrain_Desa_Karthulia";
        }

        desaGO.transform.SetParent(envFolder.transform, true);
        desaGO.transform.position = new Vector3(300f, 0f, 0f); // Offset 300m agar berdampingan rapi dengan Hutan (0-200m)

        Terrain desaTerrain = desaGO.GetComponent<Terrain>();
        desaTerrain.terrainData = desaData;
        desaTerrain.terrainData.size = new Vector3(200f, 35f, 200f); // Pastikan ukuran Width 200 & Length 200
        TerrainCollider desaTc = desaGO.GetComponent<TerrainCollider>();
        if (desaTc != null) desaTc.terrainData = desaData;
        EditorUtility.SetDirty(desaTerrain.terrainData);
        ConfigureTerrainSettings(desaTerrain);
        desaGO.SetActive(true); // HARUS SELALU AKTIF agar objek desa (rumah, ghost, pintu) menapak sempurna di atas terrain!

        // 3. Atur Posisi Objek Cerita (Shelter, Api Unggun Besar, Trigger Cuaca, Jurang, dan Spawn Desa)
        // Hitung ketinggian presisi permukaan terrain di setiap titik koordinat (Terrain Hutan 200x200m)
        float shelterGroundY = hutanTerrain.SampleHeight(new Vector3(100f, 0f, 40f)) + hutanTerrain.transform.position.y;
        Vector3 shelterGroundPos = new Vector3(100f, shelterGroundY, 40f);

        // Lantai Panggung Kayu Shelter
        GameObject floorPlatform = GameObject.Find("Floor_Shelter_Platform");
        if (floorPlatform == null)
        {
            floorPlatform = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floorPlatform.name = "Floor_Shelter_Platform";
            floorPlatform.transform.SetParent(envFolder.transform, true);
        }
        floorPlatform.transform.position = new Vector3(100f, shelterGroundY + 0.08f, 40f);
        floorPlatform.transform.localScale = new Vector3(4.5f, 0.16f, 4.5f);
        Material woodMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/CUSTOM/Material/Wood light.mat");
        if (woodMat == null) woodMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/CUSTOM/Material/M_Bark_Mahoni.mat");
        if (woodMat != null) floorPlatform.GetComponent<Renderer>().sharedMaterial = woodMat;

        // Atap & Tiang Shelter
        GameObject shelter = GameObject.Find("Cube_Shelter_Placeholder");
        if (shelter != null)
        {
            shelter.transform.position = shelterGroundPos + new Vector3(0f, 2.5f, 0f);
            shelter.transform.localScale = new Vector3(4.5f, 0.2f, 4.5f);
        }

        // Pindahkan player ke atas lantai shelter (CharacterController tinggi 2 center 0 -> posisi Y = groundY + 1.15f)
        PlayerController player = Object.FindFirstObjectByType<PlayerController>();
        if (player != null)
        {
            CharacterController cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            player.transform.position = new Vector3(100f, shelterGroundY + 1.15f, 40f);
            if (cc != null) cc.enabled = true;
        }

        // Bangun Tenda Camping tepat di belakang posisi player (x: 100, z: ~36.2)
        KarthuliaTentBuilder.BuildOrUpdatePlayerTent(null, null, envFolder.transform);

        // Bangun & Tanam Pohon Pinus Tinggi & Lebat di sekeliling basecamp & belakang tenda
        GameObject pinePrefab = KarthuliaPineTreeBuilder.BuildOrUpdatePinePrefab();
        if (pinePrefab != null)
        {
            KarthuliaPineTreeBuilder.RegisterToTerrainPrototypes(hutanTerrain, pinePrefab);
            KarthuliaPineTreeBuilder.PlantPineGroveAroundCamp(hutanTerrain, envFolder.transform, pinePrefab);
        }

        // Bangun Api Unggun Besar di depan shelter tepat di atas permukaan tanah (x: 100, z: 48)
        float campfireGroundY = hutanTerrain.SampleHeight(new Vector3(100f, 0f, 48f)) + hutanTerrain.transform.position.y;
        Vector3 campfirePos = new Vector3(100f, campfireGroundY, 48f);
        GameObject campfire = KarthuliaCampfireBuilder.BuildOrUpdateLargeCampfire(campfirePos, envFolder.transform);

        // Bangun Sistem Hujan Deras
        Vector3 rainCenterPos = new Vector3(100f, 28f, 55f);
        GameObject rainSystem = KarthuliaCampfireBuilder.BuildOrUpdateHeavyRainSystem(rainCenterPos, envFolder.transform);

        // Trigger 1: Cuaca Buruk (Kilat & Hujan Deras) di jalan setapak (x: 100, z: 65)
        float stormGroundY = hutanTerrain.SampleHeight(new Vector3(100f, 0f, 65f)) + hutanTerrain.transform.position.y;
        GameObject stormTrigger = GameObject.Find("Cube_Storm_Trigger");
        if (stormTrigger == null)
        {
            stormTrigger = GameObject.CreatePrimitive(PrimitiveType.Cube);
            stormTrigger.name = "Cube_Storm_Trigger";
        }
        stormTrigger.transform.SetParent(envFolder.transform, true);
        stormTrigger.transform.position = new Vector3(100f, stormGroundY + 2.0f, 65f);
        stormTrigger.transform.localScale = new Vector3(20f, 5f, 5f);
        BoxCollider stormCol = stormTrigger.GetComponent<BoxCollider>();
        if (stormCol != null) stormCol.isTrigger = true;
        StormWeatherTrigger stormTriggerComp = stormTrigger.GetComponent<StormWeatherTrigger>();
        if (stormTriggerComp == null) stormTriggerComp = stormTrigger.AddComponent<StormWeatherTrigger>();
        MeshRenderer stormMr = stormTrigger.GetComponent<MeshRenderer>();
        if (stormMr != null)
        {
            stormMr.enabled = true;
            stormMr.sharedMaterial = KarthuliaCampfireBuilder.GetOrCreateTriggerMaterial("M_Trigger_Storm_Visual", new Color(0.15f, 0.70f, 1.0f, 0.40f));
        }

        // Trigger 2: Jurang diletakkan tepat di bibir tebing curam (x: 100, z: 86)
        float cliffGroundY = hutanTerrain.SampleHeight(new Vector3(100f, 0f, 86f)) + hutanTerrain.transform.position.y;
        GameObject cliffTrigger = GameObject.Find("Cube_Jurang_Trigger");
        if (cliffTrigger == null)
        {
            cliffTrigger = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cliffTrigger.name = "Cube_Jurang_Trigger";
            cliffTrigger.transform.SetParent(envFolder.transform, true);
        }
        cliffTrigger.transform.position = new Vector3(100f, cliffGroundY + 1.5f, 86f);
        cliffTrigger.transform.localScale = new Vector3(24f, 5f, 5f);
        BoxCollider cliffCol = cliffTrigger.GetComponent<BoxCollider>();
        if (cliffCol != null) cliffCol.isTrigger = true;
        CliffFallTrigger cliffTriggerComp = cliffTrigger.GetComponent<CliffFallTrigger>();
        if (cliffTriggerComp == null) cliffTriggerComp = cliffTrigger.AddComponent<CliffFallTrigger>();
        MeshRenderer cliffMr = cliffTrigger.GetComponent<MeshRenderer>();
        if (cliffMr != null)
        {
            cliffMr.enabled = true;
            cliffMr.sharedMaterial = KarthuliaCampfireBuilder.GetOrCreateTriggerMaterial("M_Trigger_Jurang_Visual", new Color(1.0f, 0.22f, 0.15f, 0.45f));
        }

        // 4. Posisi Rumah Warga Desa (x: 400, z: 85 di dalam Terrain Desa 200x200m)
        float desaGroundY = desaTerrain.SampleHeight(new Vector3(400f, 0f, 85f)) + desaTerrain.transform.position.y;
        Vector3 housePos = new Vector3(400f, desaGroundY, 85f);
        GameObject rumahWarga = BuildOrUpdateRumahWargaDesa(housePos, envFolder.transform);

        GameObject villageSpawn = GameObject.Find("Target_DesaSpawnPoint");
        if (villageSpawn == null)
        {
            villageSpawn = new GameObject("Target_DesaSpawnPoint");
        }
        villageSpawn.transform.SetParent(rumahWarga.transform, true);
        // Tempatkan player beristirahat di kamar warga menapak kokoh di lantai kayu (Y = housePos.y + 1.42f)
        villageSpawn.transform.position = housePos + new Vector3(-0.85f, 1.42f, 1.4f);
        villageSpawn.transform.rotation = Quaternion.Euler(0f, 140f, 0f); // Menghadap ke arah pintu & jendela

        // 4b. Bangun Fitur Air Desa (Sawah Berundak & Kolam Ikan Tradisional)
        KarthuliaWaterFeaturesBuilder.BuildOrUpdateAllWaterFeatures(desaTerrain, envFolder.transform);

        // 5. Posisi Pintu Keluar Desa, Dinding Gerbang, WinTrigger, & Kunci
        SetupOrUpdateVillagePuzzlesAndDoor(desaTerrain, envFolder.transform);

        // 6. Posisi Ghost (Musuh) & WayPoints Patroli Mengelilingi Desa 200x200m
        SetupOrUpdateGhostAndWaypoints(desaTerrain, envFolder.transform);

        // 7. Posisi Jumpscare Trigger di Jalur Desa
        SetupOrUpdateJumpscares(desaTerrain, envFolder.transform);

        // Selaraskan seluruh objek/foliage yang ada di scene agar menempel sempurna di terrain
        KarthuliaGroundingUtility.SnapAllSceneObjectsToTerrain();

        // 4. Hubungkan Referensi ke KarhutlaStoryPrologue
        KarhutlaStoryPrologue prologue = Object.FindFirstObjectByType<KarhutlaStoryPrologue>();
        if (prologue != null)
        {
            prologue.terrainHutan = hutanGO;
            prologue.terrainDesa = desaGO;
            prologue.villageSpawnPoint = villageSpawn.transform;
            prologue.shelterObject = shelter;
            prologue.campfireObject = campfire;
            prologue.stormWeatherTrigger = stormCol;
            stormTriggerComp.prologueManager = prologue;
            if (cliffTrigger != null) prologue.cliffTrigger = cliffTrigger.GetComponent<Collider>();
            if (rainSystem != null)
            {
                prologue.rainParticleSystem = rainSystem.GetComponent<ParticleSystem>();
                prologue.rainAudioSource = rainSystem.GetComponent<AudioSource>();
            }
            EditorUtility.SetDirty(prologue);
        }

        // 5. Hubungkan Referensi ke KarthuliaAtmosphereController
        KarthuliaAtmosphereController atmos = Object.FindFirstObjectByType<KarthuliaAtmosphereController>();
        if (atmos != null)
        {
            atmos.daySkyboxMaterial = daySkyMat;
            atmos.ApplyNightAtmosphere();
            EditorUtility.SetDirty(atmos);
        }

        // 6. Bake NavMesh Desa secara otomatis
        TryBakeNavMesh();
    }

    public static GameObject BuildOrUpdateRumahWargaDesa(Vector3 villageCenter, Transform parent)
    {
        GameObject houseRoot = GameObject.Find("Rumah_Warga_Desa");
        if (houseRoot == null)
        {
            houseRoot = new GameObject("Rumah_Warga_Desa");
        }
        if (parent != null) houseRoot.transform.SetParent(parent, true);
        houseRoot.transform.position = villageCenter;

        Material woodMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/CUSTOM/Material/Wood light.mat");
        if (woodMat == null) woodMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/CUSTOM/Material/M_Bark_Mahoni.mat");
        Material dipanMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/CUSTOM/Material/dipan kayu.mat");
        if (dipanMat == null) dipanMat = woodMat;
        Material roofMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/CUSTOM/Material/Wood light 1.mat");
        if (roofMat == null) roofMat = woodMat;

        // 1. Lantai Panggung Kayu Tebal (Tebal 0.40m, top surface Y = 0.40m di atas tanah)
        GameObject floorGO = GetOrCreateChildCube(houseRoot, "Lantai_Kayu_Panggung", new Vector3(0f, 0.20f, 0f), new Vector3(7.0f, 0.40f, 7.0f), woodMat);
        BoxCollider floorCol = floorGO.GetComponent<BoxCollider>();
        if (floorCol == null) floorCol = floorGO.AddComponent<BoxCollider>();
        floorCol.isTrigger = false;

        // 4 Tiang Penyangga Kolong Panggung
        GetOrCreateChildCube(houseRoot, "Tiang_Kolong_1", new Vector3(-3.0f, -0.25f, -3.0f), new Vector3(0.3f, 0.8f, 0.3f), woodMat);
        GetOrCreateChildCube(houseRoot, "Tiang_Kolong_2", new Vector3(3.0f, -0.25f, -3.0f), new Vector3(0.3f, 0.8f, 0.3f), woodMat);
        GetOrCreateChildCube(houseRoot, "Tiang_Kolong_3", new Vector3(-3.0f, -0.25f, 3.0f), new Vector3(0.3f, 0.8f, 0.3f), woodMat);
        GetOrCreateChildCube(houseRoot, "Tiang_Kolong_4", new Vector3(3.0f, -0.25f, 3.0f), new Vector3(0.3f, 0.8f, 0.3f), woodMat);

        // 2. Dinding Papan Kayu Tradisional (Tinggi 2.8m)
        // Dinding Belakang (Full)
        GetOrCreateChildCube(houseRoot, "Dinding_Belakang", new Vector3(0f, 1.75f, 3.20f), new Vector3(6.5f, 2.8f, 0.15f), woodMat);
        // Dinding Kanan (Full)
        GetOrCreateChildCube(houseRoot, "Dinding_Kanan", new Vector3(3.20f, 1.75f, 0f), new Vector3(0.15f, 2.8f, 6.5f), woodMat);
        // Dinding Kiri (Dengan bukaan jendela di tengah)
        GetOrCreateChildCube(houseRoot, "Dinding_Kiri_Depan", new Vector3(-3.20f, 1.75f, -2.0f), new Vector3(0.15f, 2.8f, 2.5f), woodMat);
        GetOrCreateChildCube(houseRoot, "Dinding_Kiri_Belakang", new Vector3(-3.20f, 1.75f, 2.0f), new Vector3(0.15f, 2.8f, 2.5f), woodMat);
        GetOrCreateChildCube(houseRoot, "Kusen_Jendela_Bawah", new Vector3(-3.20f, 0.75f, 0f), new Vector3(0.15f, 0.8f, 1.5f), woodMat);
        GetOrCreateChildCube(houseRoot, "Kusen_Jendela_Atas", new Vector3(-3.20f, 2.75f, 0f), new Vector3(0.15f, 0.8f, 1.5f), woodMat);
        // Dinding Depan (Dengan bukaan pintu masuk di tengah)
        GetOrCreateChildCube(houseRoot, "Dinding_Depan_Kiri", new Vector3(-2.1f, 1.75f, -3.20f), new Vector3(2.3f, 2.8f, 0.15f), woodMat);
        GetOrCreateChildCube(houseRoot, "Dinding_Depan_Kanan", new Vector3(2.1f, 1.75f, -3.20f), new Vector3(2.3f, 2.8f, 0.15f), woodMat);
        GetOrCreateChildCube(houseRoot, "Kusen_Pintu_Atas", new Vector3(0f, 2.85f, -3.20f), new Vector3(1.9f, 0.6f, 0.15f), woodMat);

        // 3. Atap Pelana Kayu Tradisional
        GameObject roofL = GetOrCreateChildCube(houseRoot, "Atap_Pelana_Kiri", new Vector3(-1.75f, 3.85f, 0f), new Vector3(3.9f, 0.12f, 7.2f), roofMat);
        roofL.transform.localRotation = Quaternion.Euler(0f, 0f, 22f);
        GameObject roofR = GetOrCreateChildCube(houseRoot, "Atap_Pelana_Kanan", new Vector3(1.75f, 3.85f, 0f), new Vector3(3.9f, 0.12f, 7.2f), roofMat);
        roofR.transform.localRotation = Quaternion.Euler(0f, 0f, -22f);

        // Segitiga Atap Depan & Belakang
        GetOrCreateChildCube(houseRoot, "Atap_Gable_Depan", new Vector3(0f, 3.55f, -3.20f), new Vector3(3.4f, 0.8f, 0.12f), woodMat);
        GetOrCreateChildCube(houseRoot, "Atap_Gable_Belakang", new Vector3(0f, 3.55f, 3.20f), new Vector3(3.4f, 0.8f, 0.12f), woodMat);

        // 4. Tangga Masuk Teras
        GetOrCreateChildCube(houseRoot, "Tangga_Trap_1", new Vector3(0f, 0.05f, -3.75f), new Vector3(1.6f, 0.15f, 0.6f), woodMat);
        GetOrCreateChildCube(houseRoot, "Tangga_Trap_2", new Vector3(0f, 0.20f, -3.45f), new Vector3(1.6f, 0.15f, 0.6f), woodMat);

        // 5. Perabotan Interior Rumah:
        // A. Dipan Kayu Warga (Tempat tidur tempat player terbangun)
        GameObject dipan = GetOrCreateChildCube(houseRoot, "Dipan_Kayu_Warga", new Vector3(-1.85f, 0.45f, 1.4f), new Vector3(2.2f, 0.30f, 1.25f), dipanMat);
        BoxCollider dipanCol = dipan.GetComponent<BoxCollider>();
        if (dipanCol == null) dipanCol = dipan.AddComponent<BoxCollider>();
        dipanCol.isTrigger = false;

        GameObject kasur = GetOrCreateChildCube(dipan, "Kasur_Tikar", new Vector3(0f, 0.55f, 0f), new Vector3(0.96f, 0.15f, 0.94f), dipanMat);
        Collider kasurCol = kasur.GetComponent<Collider>();
        if (kasurCol != null) Object.DestroyImmediate(kasurCol); // Hapus collider kasur agar kaki player tidak tersangkut/terjepit

        GameObject bantal = GetOrCreateChildCube(dipan, "Bantal_Kapuk", new Vector3(0.35f, 0.68f, 0f), new Vector3(0.22f, 0.12f, 0.70f), woodMat);
        Collider bantalCol = bantal.GetComponent<Collider>();
        if (bantalCol != null) Object.DestroyImmediate(bantalCol); // Hapus collider bantal

        // B. Meja Kayu & Kursi Samping Tempat Tidur
        GetOrCreateChildCube(houseRoot, "Meja_Kayu_Warga", new Vector3(-0.35f, 0.65f, 2.2f), new Vector3(1.1f, 0.75f, 0.75f), woodMat);
        GetOrCreateChildCube(houseRoot, "Kursi_Kayu_Warga", new Vector3(-0.35f, 0.52f, 1.35f), new Vector3(0.55f, 0.5f, 0.55f), woodMat);

        // C. Lentera Meja Hangat (Kerosene Lamp)
        GameObject lantern = GameObject.Find("Lentera_Kamar_Warga");
        if (lantern == null) lantern = new GameObject("Lentera_Kamar_Warga");
        lantern.transform.SetParent(houseRoot.transform, false);
        lantern.transform.localPosition = new Vector3(-0.35f, 1.25f, 2.2f);
        Light lanternLight = lantern.GetComponent<Light>();
        if (lanternLight == null) lanternLight = lantern.AddComponent<Light>();
        lanternLight.type = LightType.Point;
        lanternLight.range = 6.5f;
        lanternLight.color = new Color(1.0f, 0.82f, 0.52f, 1f); // Cahaya lilin/lentera kuning hangat
        lanternLight.intensity = 1.1f;
        lanternLight.shadows = LightShadows.None;

        Debug.Log("[KarthuliaTerrainDualZoneBuilder] Rumah Warga Desa tradisional dengan dipan tempat tidur berhasil dibangun!");
        return houseRoot;
    }

    private static GameObject GetOrCreateChildCube(GameObject parent, string name, Vector3 localPos, Vector3 scale, Material mat)
    {
        Transform childTr = parent.transform.Find(name);
        GameObject go;
        if (childTr == null)
        {
            go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent.transform, false);
        }
        else
        {
            go = childTr.gameObject;
        }

        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        if (mat != null)
        {
            Renderer r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = mat;
        }
        return go;
    }

    public static void SetupOrUpdateVillagePuzzlesAndDoor(Terrain desaTerrain, Transform parent)
    {
        // 1. Posisi gerbang pintu keluar desa (X: 400m, Z: 165m di dalam Terrain Desa 200x200m)
        Vector3 doorXZ = new Vector3(400f, 0f, 165f);
        float doorGroundY = desaTerrain != null ? desaTerrain.SampleHeight(doorXZ) + desaTerrain.transform.position.y : 6.5f;
        Vector3 doorPos = new Vector3(400f, doorGroundY, 165f);

        GameObject doorObj = GameObject.Find("Locked_Door_To_Exit");
        if (doorObj == null)
        {
            doorObj = GameObject.Find("Door");
            if (doorObj == null)
            {
                AutomaticDoor ad = Object.FindFirstObjectByType<AutomaticDoor>(FindObjectsInactive.Include);
                if (ad != null) doorObj = ad.gameObject;
            }
        }

        if (doorObj != null)
        {
            doorObj.name = "Locked_Door_To_Exit";
            doorObj.transform.position = doorPos;
            doorObj.transform.rotation = Quaternion.identity;
            if (parent != null) doorObj.transform.SetParent(parent, true);

            AutomaticDoor autoDoor = doorObj.GetComponent<AutomaticDoor>();
            if (autoDoor != null)
            {
                autoDoor.m_locked = true;
                autoDoor.m_keyId = 101;
            }

            // Dinding pembatas kiri & kanan pintu gerbang keluar
            Material wallMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/CUSTOM/Material/Wood light.mat");
            if (wallMat == null) wallMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/CUSTOM/Material/M_Bark_Mahoni.mat");

            GetOrCreateChildCube(doorObj, "Door_Wall_Left", new Vector3(-4.5f, 2.0f, 0f), new Vector3(6.5f, 4.0f, 0.4f), wallMat);
            GetOrCreateChildCube(doorObj, "Door_Wall_Right", new Vector3(4.5f, 2.0f, 0f), new Vector3(6.5f, 4.0f, 0.4f), wallMat);
        }

        // 2. WinTrigger (Diletakkan di balik pintu gerbang keluar pada Z: 171m)
        GameObject winTrigger = GameObject.Find("WinTrigger");
        if (winTrigger == null)
        {
            GameEndTrigger getComp = Object.FindFirstObjectByType<GameEndTrigger>(FindObjectsInactive.Include);
            if (getComp != null) winTrigger = getComp.gameObject;
        }

        if (winTrigger != null)
        {
            winTrigger.transform.position = new Vector3(400f, doorGroundY + 1.5f, 171f);
            winTrigger.transform.localScale = new Vector3(10f, 4.5f, 4f);
            BoxCollider winBc = winTrigger.GetComponent<BoxCollider>();
            if (winBc != null) winBc.isTrigger = true;
            MeshRenderer winMr = winTrigger.GetComponent<MeshRenderer>();
            if (winMr != null) winMr.enabled = false;
            if (parent != null) winTrigger.transform.SetParent(parent, true);
        }

        // 3. Kunci Pintu Keluar & Lemari (Diletakkan di dekat rumah warga desa pada X: 404m, Z: 92m)
        Vector3 cupboardXZ = new Vector3(404f, 0f, 92f);
        float cupboardGroundY = desaTerrain != null ? desaTerrain.SampleHeight(cupboardXZ) + desaTerrain.transform.position.y : 6.5f;

        GameObject cupboard = GameObject.Find("Interact_Cupboard");
        if (cupboard != null)
        {
            cupboard.transform.position = new Vector3(404f, cupboardGroundY, 92f);
            cupboard.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
            if (parent != null) cupboard.transform.SetParent(parent, true);
        }

        GameObject keyObj = GameObject.Find("Key_School_Exit");
        if (keyObj == null) keyObj = GameObject.Find("Kunci Pintu Keluar");
        if (keyObj == null)
        {
            Item[] items = Object.FindObjectsByType<Item>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var it in items)
            {
                if (it.itemID == 101 || it.itemName.Contains("Kunci") || it.name.Contains("Key"))
                {
                    keyObj = it.gameObject;
                    break;
                }
            }
        }

        if (keyObj != null)
        {
            keyObj.name = "Key_School_Exit";
            keyObj.transform.position = new Vector3(404f, cupboardGroundY + 0.85f, 92f);
            Item item = keyObj.GetComponent<Item>();
            if (item != null)
            {
                item.itemID = 101;
                item.itemName = "Kunci Pintu Keluar";
            }
            if (parent != null) keyObj.transform.SetParent(parent, true);
        }
    }

    public static void SetupOrUpdateGhostAndWaypoints(Terrain desaTerrain, Transform parent)
    {
        // Cari Enemy/Ghost utama di scene
        Enemy enemy = Object.FindFirstObjectByType<Enemy>(FindObjectsInactive.Include);
        Vector3 ghostXZ = new Vector3(390f, 0f, 125f);
        float ghostGroundY = desaTerrain != null ? desaTerrain.SampleHeight(ghostXZ) + desaTerrain.transform.position.y : 6.5f;
        Vector3 ghostPos = new Vector3(390f, ghostGroundY + 0.2f, 125f);

        if (enemy != null)
        {
            UnityEngine.AI.NavMeshAgent nma = enemy.GetComponent<UnityEngine.AI.NavMeshAgent>();
            if (nma != null) nma.enabled = false;

            enemy.transform.position = ghostPos;
            enemy.transform.rotation = Quaternion.Euler(0f, 180f, 0f); // Menghadap ke arah rumah warga
            enemy.isActiveIfNearUser = true;
            enemy.distanceWithPlayer = 45f; // Radius deteksi di area 200x200m
            enemy.seeDistance = 35f;

            if (nma != null) nma.enabled = true;
            EditorUtility.SetDirty(enemy);
        }

        // Setup 5 EnemyWayPoints di sekeliling pemukiman & jalan desa 200x200m
        GameObject wpRoot = GameObject.Find("EnemyWayPoints");
        if (wpRoot == null)
        {
            wpRoot = new GameObject("EnemyWayPoints");
        }
        if (parent != null) wpRoot.transform.SetParent(parent, true);
        wpRoot.transform.position = Vector3.zero;

        Vector3[] wpCoords = new Vector3[]
        {
            new Vector3(370f, 0f, 85f),
            new Vector3(430f, 0f, 85f),
            new Vector3(435f, 0f, 145f),
            new Vector3(365f, 0f, 145f),
            new Vector3(400f, 0f, 115f)
        };

        Transform[] wpTransforms = new Transform[wpCoords.Length];
        for (int i = 0; i < wpCoords.Length; i++)
        {
            Transform t = wpRoot.transform.Find($"WayPoint_{i + 1}");
            GameObject wp = t != null ? t.gameObject : new GameObject($"WayPoint_{i + 1}");
            wp.transform.SetParent(wpRoot.transform, true);

            float gy = desaTerrain != null ? desaTerrain.SampleHeight(wpCoords[i]) + desaTerrain.transform.position.y : 6.5f;
            wp.transform.position = new Vector3(wpCoords[i].x, gy + 0.5f, wpCoords[i].z);
            wpTransforms[i] = wp.transform;
        }

        if (enemy != null)
        {
            enemy.wayPoints = wpTransforms;
            enemy.wayPointWaitTime = 3f;
            EditorUtility.SetDirty(enemy);
        }
    }

    public static void SetupOrUpdateJumpscares(Terrain desaTerrain, Transform parent)
    {
        // Cari GhostFade2D Jumpscare trigger di scene
        GameObject jumpscareObj = GameObject.Find("GhostFade2D JUMPSCARE (Template)");
        if (jumpscareObj == null) jumpscareObj = GameObject.Find("GhostFade2D JUMPSCARE");
        if (jumpscareObj == null)
        {
            AdvancedGhostJumpScare js = Object.FindFirstObjectByType<AdvancedGhostJumpScare>(FindObjectsInactive.Include);
            if (js != null) jumpscareObj = js.gameObject;
        }

        if (jumpscareObj != null)
        {
            Vector3 jsXZ = new Vector3(400f, 0f, 115f);
            float jsGroundY = desaTerrain != null ? desaTerrain.SampleHeight(jsXZ) + desaTerrain.transform.position.y : 6.5f;
            jumpscareObj.transform.position = new Vector3(400f, jsGroundY + 1.2f, 115f);
            if (parent != null) jumpscareObj.transform.SetParent(parent, true);
            EditorUtility.SetDirty(jumpscareObj);
        }
    }

    public static GameObject BuildOrUpdateForestGroundMist(Transform parent)
    {
        GameObject mistRoot = GameObject.Find("Environment_ForestGroundMist");
        if (mistRoot == null)
        {
            mistRoot = new GameObject("Environment_ForestGroundMist");
        }
        if (parent != null) mistRoot.transform.SetParent(parent, true);
        mistRoot.transform.position = new Vector3(100f, 15f, 65f);

        ParticleSystem ps = mistRoot.GetComponent<ParticleSystem>();
        if (ps == null) ps = mistRoot.AddComponent<ParticleSystem>();

        ParticleSystemRenderer psRenderer = mistRoot.GetComponent<ParticleSystemRenderer>();
        psRenderer.renderMode = ParticleSystemRenderMode.Billboard;

        Material smokeMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/CUSTOM/Material/Smoke_Blended_Mat.mat");
        if (smokeMat != null) psRenderer.sharedMaterial = smokeMat;

        var main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(10.0f, 16.0f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(10.0f, 18.0f);
        main.startColor = new Color(0.82f, 0.90f, 1.0f, 0.08f); // Kabut putih kebiruan sangat lembut melayang di lantai hutan
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 30; // Sangat ringan & bebas overdraw di GPU mobile

        var emission = ps.emission;
        emission.rateOverTime = 4; // Emisi lembut hemat GPU fillrate

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(160f, 1.5f, 160f); // Merayap di lantai hutan 160x160m (dalam batas terrain 200x200)

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.x = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
        vel.y = new ParticleSystem.MinMaxCurve(0.05f, 0.15f);
        vel.z = new ParticleSystem.MinMaxCurve(-0.2f, 0.2f);

        var colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient grad = new Gradient();
        grad.SetKeys(
            new GradientColorKey[] { new GradientColorKey(Color.white, 0.0f), new GradientColorKey(Color.white, 1.0f) },
            new GradientAlphaKey[] { new GradientAlphaKey(0.0f, 0.0f), new GradientAlphaKey(1.0f, 0.3f), new GradientAlphaKey(1.0f, 0.7f), new GradientAlphaKey(0.0f, 1.0f) }
        );
        colorOverLifetime.color = grad;

        return mistRoot;
    }

    public static GameObject BuildPerimeterMountains(Transform parent)
    {
        GameObject mtnRoot = GameObject.Find("Perimeter_Gunung_Tinggi");
        if (mtnRoot == null)
        {
            mtnRoot = new GameObject("Perimeter_Gunung_Tinggi");
        }
        if (parent != null) mtnRoot.transform.SetParent(parent, true);
        mtnRoot.transform.position = Vector3.zero;

        Material rockMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/CUSTOM/Material/M_Rock_Forest.mat");
        if (rockMat == null) rockMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/CUSTOM/Material/rock.mat");

        // Barisan Puncak Gunung Tinggi Mengelilingi Lembah Hutan 200x200m:
        // 1. Puncak Raksasa Utara (Di seberang jurang, Z > 200)
        CreateMountainPeak(mtnRoot, "Puncak_Gunung_Utara_Tengah", new Vector3(100f, 55f, 235f), new Vector3(110f, 85f, 65f), Quaternion.Euler(-8f, 15f, 0f), rockMat);
        CreateMountainPeak(mtnRoot, "Puncak_Gunung_Utara_Barat", new Vector3(20f, 48f, 225f), new Vector3(85f, 75f, 60f), Quaternion.Euler(5f, -25f, 0f), rockMat);
        CreateMountainPeak(mtnRoot, "Puncak_Gunung_Utara_Timur", new Vector3(180f, 50f, 228f), new Vector3(90f, 78f, 62f), Quaternion.Euler(-5f, 35f, 0f), rockMat);

        // 2. Barisan Puncak Gunung Barat (Membatasi hutan barat, X < 0)
        CreateMountainPeak(mtnRoot, "Puncak_Gunung_Barat_1", new Vector3(-45f, 45f, 65f), new Vector3(65f, 65f, 100f), Quaternion.Euler(0f, 20f, -5f), rockMat);
        CreateMountainPeak(mtnRoot, "Puncak_Gunung_Barat_2", new Vector3(-40f, 48f, 145f), new Vector3(70f, 70f, 95f), Quaternion.Euler(0f, -15f, -8f), rockMat);

        // 3. Barisan Puncak Gunung Timur (Membatasi hutan timur, X > 200)
        CreateMountainPeak(mtnRoot, "Puncak_Gunung_Timur_1", new Vector3(245f, 45f, 65f), new Vector3(65f, 65f, 100f), Quaternion.Euler(0f, -20f, 5f), rockMat);
        CreateMountainPeak(mtnRoot, "Puncak_Gunung_Timur_2", new Vector3(240f, 48f, 145f), new Vector3(70f, 70f, 95f), Quaternion.Euler(0f, 15f, 8f), rockMat);

        // 4. Pegunungan Selatan di belakang shelter awal (Z < 0)
        CreateMountainPeak(mtnRoot, "Puncak_Gunung_Selatan", new Vector3(100f, 40f, -40f), new Vector3(115f, 60f, 55f), Quaternion.Euler(10f, 0f, 0f), rockMat);

        return mtnRoot;
    }

    private static void CreateMountainPeak(GameObject parent, string name, Vector3 pos, Vector3 scale, Quaternion rot, Material mat)
    {
        Transform t = parent.transform.Find(name);
        GameObject go = t != null ? t.gameObject : GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent.transform, false);
        go.transform.position = pos;
        go.transform.localScale = scale;
        go.transform.rotation = rot;
        if (mat != null)
        {
            Renderer r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = mat;
        }
    }

    private static void ConfigureTerrainSettings(Terrain t)
    {
        t.drawTreesAndFoliage = true;
        t.treeDistance = 85f;
        t.treeBillboardDistance = 25f;
        t.treeCrossFadeLength = 8f;
        t.treeMaximumFullLODCount = 15;
        t.detailObjectDistance = 35f;
        t.detailObjectDensity = 0.35f;
        t.heightmapPixelError = 8f;
        t.basemapDistance = 60f;
        t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        t.Flush();
        EditorUtility.SetDirty(t);
    }

    public static void TryBakeNavMesh()
    {
        try
        {
            var nmsType = Type.GetType("Unity.AI.Navigation.NavMeshSurface, Unity.AI.Navigation") 
                       ?? Type.GetType("UnityEngine.AI.NavMeshSurface, Unity.AI.Navigation")
                       ?? Type.GetType("NavMeshSurface");

            if (nmsType != null)
            {
                var surfaces = UnityEngine.Object.FindObjectsByType(nmsType, FindObjectsInactive.Include, FindObjectsSortMode.None);
                if (surfaces != null && surfaces.Length > 0)
                {
                    var buildMethod = nmsType.GetMethod("BuildNavMesh", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
                    if (buildMethod != null)
                    {
                        foreach (var surface in surfaces)
                        {
                            buildMethod.Invoke(surface, null);
                        }
                        Debug.Log("[Karthulia] NavMeshSurface berhasil di-bake otomatis!");
                        return;
                    }
                }
            }

            var navMeshBuilderType = Type.GetType("UnityEditor.AI.NavMeshBuilder, UnityEditor");
            if (navMeshBuilderType != null)
            {
                var buildMethod = navMeshBuilderType.GetMethod("BuildNavMesh", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                if (buildMethod != null)
                {
                    buildMethod.Invoke(null, null);
                    Debug.Log("[Karthulia] UnityEditor.AI.NavMeshBuilder.BuildNavMesh() berhasil dijalankan!");
                }
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning("[Karthulia] Bake NavMesh dilewati: " + ex.Message);
        }
    }
}
#endif
