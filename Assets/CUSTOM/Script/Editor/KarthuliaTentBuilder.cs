#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Builder prosedural untuk Tenda Camping Player (Survival Camp Tent)
/// diletakkan tepat di belakang posisi awal player di area basecamp hutan.
/// Lengkap dengan model tenda kanvas, matras & sleeping bag di dalam tenda,
/// kursi lipat camping di depan tenda menghadap api unggun,
/// lentera camping menyala hangat (dengan efek FireLightFlicker),
/// kotak perlengkapan kayu, dan patok pancang tali tenda.
/// </summary>
public static class KarthuliaTentBuilder
{
    private const string MaterialDir = "Assets/CUSTOM/Material";
    private const string TentFbxPath = "Assets/CUSTOM/prefab/Accesories/tent-v1/source/Tent.fbx";
    private const string ChairFbxPath = "Assets/CUSTOM/prefab/Accesories/FURNITURE/chair-folding.fbx";
    private const string LanternFbxPath = "Assets/CUSTOM/prefab/Accesories/Lantern.fbx";
    private const string WoodBoxFbxPath = "Assets/CUSTOM/prefab/Accesories/wood-box/source/maya2sketchfab.fbx";

    [MenuItem("Horror Tools/Props/Buat Tenda di Belakang Player", priority = 205)]
    public static void BuildTentBehindPlayerMenu()
    {
        GameObject envFolder = GameObject.Find("--- [7. ENVIRONMENT (EDIT HERE)] ---");
        if (envFolder == null) envFolder = GameObject.Find("--- [7. ENVIRONMENT] ---");
        if (envFolder == null) envFolder = new GameObject("--- [7. ENVIRONMENT (EDIT HERE)] ---");

        GameObject tentObj = BuildOrUpdatePlayerTent(null, null, envFolder.transform);

        if (tentObj != null)
        {
            Selection.activeGameObject = tentObj;
            EditorUtility.DisplayDialog("Sukses!",
                $"Tenda Camping Berhasil Dibangun di Belakang Player!\n\n" +
                $"• Posisi: {tentObj.transform.position}\n" +
                $"• Menghadap ke arah depan/api unggun\n" +
                $"• Dilengkapi matras & sleeping bag di dalam tenda\n" +
                $"• Kursi lipat camping & lentera hangat menyala di luar tenda\n" +
                $"• Kotak perbekalan dan patok pancang tali tenda",
                "Keren!");
        }
    }

    public static GameObject BuildOrUpdatePlayerTent(Vector3? overridePos, Quaternion? overrideRot, Transform parent)
    {
        GameObject tentRoot = GameObject.Find("Tenda_Camping_Player");
        if (tentRoot == null)
        {
            tentRoot = new GameObject("Tenda_Camping_Player");
        }
        if (parent != null) tentRoot.transform.SetParent(parent, true);

        // Hapus child lama agar bersih saat rebuild
        while (tentRoot.transform.childCount > 0)
        {
            Object.DestroyImmediate(tentRoot.transform.GetChild(0).gameObject);
        }

        // 1. Tentukan posisi dan rotasi tepat di belakang player
        Vector3 targetPos;
        Quaternion targetRot;

        if (overridePos.HasValue && overrideRot.HasValue)
        {
            targetPos = overridePos.Value;
            targetRot = overrideRot.Value;
        }
        else
        {
            PlayerController player = Object.FindFirstObjectByType<PlayerController>();
            Vector3 playerPos;
            Vector3 playerForward;

            if (player != null)
            {
                playerPos = player.transform.position;
                playerForward = player.transform.forward;
                playerForward.y = 0f;
                if (playerForward.sqrMagnitude < 0.01f) playerForward = Vector3.forward;
                else playerForward.Normalize();
            }
            else
            {
                // Posisi shelter default player di Terrain Hutan (x: 100, z: 40)
                playerPos = new Vector3(100f, 18.2f, 40f);
                playerForward = Vector3.forward;
            }

            // Tenda diposisikan 3.8 meter tepat di belakang player
            targetPos = playerPos - playerForward * 3.8f;

            // Sesuaikan tinggi Y menempel sempurna di permukaan Terrain
            Terrain[] terrains = Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Terrain targetT = null;
            foreach (var t in terrains)
            {
                if (t.name.Contains("Hutan") || (!t.name.Contains("Desa") && targetPos.x < 250f))
                {
                    targetT = t;
                    break;
                }
            }
            if (targetT != null)
            {
                targetPos.y = targetT.SampleHeight(targetPos) + targetT.transform.position.y;
            }

            // Arah hadap tenda: pintu menghadap ke depan (ke arah player & api unggun)
            targetRot = Quaternion.LookRotation(playerForward, Vector3.up);
        }

        tentRoot.transform.position = targetPos;
        tentRoot.transform.rotation = targetRot;

        // 2. Bangun Model Tenda (Pakai Tent.fbx atau Procedural Canvas Tent)
        GameObject tentModel = InstantiateOrBuildTentModel(tentRoot.transform);

        // 3. Matras & Sleeping Bag di Dalam Tenda
        BuildInteriorSleepingGear(tentRoot.transform);

        // 4. Kursi Lipat Camping di Luar Tenda (Menghadap Api Unggun)
        BuildCampingChair(tentRoot.transform);

        // 5. Kotak Kayu & Lentera Hangat Menyala (FireLightFlicker)
        BuildLanternAndSupplyBox(tentRoot.transform);

        // 6. Patok & Tali Pancang Tenda
        BuildGuyLinesAndStakes(tentRoot.transform);

        if (!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isPlaying)
        {
            EditorUtility.SetDirty(tentRoot);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
        }

        Debug.Log($"[KarthuliaTentBuilder] Tenda Camping Player berhasil dibangun di posisi {targetPos}!");
        return tentRoot;
    }

    private static GameObject InstantiateOrBuildTentModel(Transform parent)
    {
        GameObject tentModel = null;
        GameObject tentFbx = AssetDatabase.LoadAssetAtPath<GameObject>(TentFbxPath);

        if (tentFbx != null)
        {
            tentModel = (GameObject)PrefabUtility.InstantiatePrefab(tentFbx, parent);
            if (tentModel == null) tentModel = Object.Instantiate(tentFbx, parent);
            tentModel.name = "Model_Tenda_Utama";
            tentModel.transform.localPosition = Vector3.zero;
            // Di FBX, orientasi pintu tenda menghadap Z+
            tentModel.transform.localRotation = Quaternion.identity;

            // Hitung ukuran bounding box dan skala ke ukuran tenda camping realistis (~2.4m x 2.2m x 1.6m)
            Bounds b = CalculateCombinedBounds(tentModel);
            float currentMax = Mathf.Max(b.size.x, b.size.z, b.size.y);
            if (currentMax > 0.05f)
            {
                float targetSize = 2.4f; // Diameter tenda dome
                float scale = targetSize / currentMax;
                tentModel.transform.localScale = Vector3.one * scale;

                // Ratakan dasar tenda menempel di tanah (Y = 0)
                Bounds scaledBounds = CalculateCombinedBounds(tentModel);
                float yOffset = -scaledBounds.min.y;
                tentModel.transform.localPosition = new Vector3(0f, yOffset, 0f);
            }

            // Pastikan Material Tent_MAP terhubung dengan tekstur albedo Tent_Red_BaseColor
            Material tentMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/CUSTOM/prefab/Accesories/tent-v1/source/Tent_MAP.mat");
            if (tentMat != null)
            {
                Texture2D tentTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/CUSTOM/prefab/Accesories/tent-v1/textures/Tent_Red_BaseColor.png");
                if (tentTex != null) tentMat.mainTexture = tentTex;
                tentMat.color = Color.white;
                tentMat.SetFloat("_Glossiness", 0.25f);

                Renderer[] renderers = tentModel.GetComponentsInChildren<Renderer>(true);
                foreach (var r in renderers)
                {
                    r.sharedMaterial = tentMat;
                }
            }

            // Tambahkan BoxCollider pelindung agar solid
            BoxCollider col = tentModel.GetComponent<BoxCollider>();
            if (col == null) col = tentModel.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.75f, 0f);
            col.size = new Vector3(2.2f, 1.5f, 2.2f);
        }
        else
        {
            // Fallback: Tenda Kanvas Prosedural Bentuk Piramida / Dome
            tentModel = BuildProceduralTent(parent);
        }

        return tentModel;
    }

    private static GameObject BuildProceduralTent(Transform parent)
    {
        GameObject tent = new GameObject("Model_Tenda_Prosedural");
        tent.transform.SetParent(parent, false);
        tent.transform.localPosition = Vector3.zero;

        Material tentMat = GetOrCreateCanvasMaterial("M_Tenda_Kanvas_Merah", new Color(0.85f, 0.22f, 0.18f, 1f));
        Material flapMat = GetOrCreateCanvasMaterial("M_Tenda_Kanvas_Putih", new Color(0.92f, 0.90f, 0.85f, 1f));
        Material groundMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialDir}/Wood light.mat");
        if (groundMat == null) groundMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialDir}/M_Bark_Mahoni.mat");

        // Lantai Terpal Tenda (Groundsheet)
        GameObject groundSheet = GameObject.CreatePrimitive(PrimitiveType.Cube);
        groundSheet.name = "Alas_Terpal_Tenda";
        groundSheet.transform.SetParent(tent.transform, false);
        groundSheet.transform.localPosition = new Vector3(0f, 0.02f, 0f);
        groundSheet.transform.localScale = new Vector3(2.4f, 0.04f, 2.2f);
        if (groundMat != null) groundSheet.GetComponent<Renderer>().sharedMaterial = groundMat;

        // Dinding Kanvas Kiri (Miring)
        GameObject wallL = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wallL.name = "Kanvas_Miring_Kiri";
        wallL.transform.SetParent(tent.transform, false);
        wallL.transform.localPosition = new Vector3(-0.65f, 0.85f, 0f);
        wallL.transform.localRotation = Quaternion.Euler(0f, 0f, 42f);
        wallL.transform.localScale = new Vector3(0.08f, 1.85f, 2.2f);
        if (tentMat != null) wallL.GetComponent<Renderer>().sharedMaterial = tentMat;

        // Dinding Kanvas Kanan (Miring)
        GameObject wallR = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wallR.name = "Kanvas_Miring_Kanan";
        wallR.transform.SetParent(tent.transform, false);
        wallR.transform.localPosition = new Vector3(0.65f, 0.85f, 0f);
        wallR.transform.localRotation = Quaternion.Euler(0f, 0f, -42f);
        wallR.transform.localScale = new Vector3(0.08f, 1.85f, 2.2f);
        if (tentMat != null) wallR.GetComponent<Renderer>().sharedMaterial = tentMat;

        // Dinding Belakang Tenda
        GameObject wallBack = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wallBack.name = "Kanvas_Belakang";
        wallBack.transform.SetParent(tent.transform, false);
        wallBack.transform.localPosition = new Vector3(0f, 0.75f, -1.05f);
        wallBack.transform.localScale = new Vector3(2.1f, 1.45f, 0.08f);
        if (tentMat != null) wallBack.GetComponent<Renderer>().sharedMaterial = tentMat;

        // Pintu Depan / Flap Terbuka Sedikit
        GameObject flapL = GameObject.CreatePrimitive(PrimitiveType.Cube);
        flapL.name = "Pintu_Kanvas_Kiri";
        flapL.transform.SetParent(tent.transform, false);
        flapL.transform.localPosition = new Vector3(-0.55f, 0.65f, 1.05f);
        flapL.transform.localRotation = Quaternion.Euler(0f, 25f, 0f);
        flapL.transform.localScale = new Vector3(0.6f, 1.25f, 0.05f);
        if (flapMat != null) flapL.GetComponent<Renderer>().sharedMaterial = flapMat;

        GameObject flapR = GameObject.CreatePrimitive(PrimitiveType.Cube);
        flapR.name = "Pintu_Kanvas_Kanan";
        flapR.transform.SetParent(tent.transform, false);
        flapR.transform.localPosition = new Vector3(0.55f, 0.65f, 1.05f);
        flapR.transform.localRotation = Quaternion.Euler(0f, -25f, 0f);
        flapR.transform.localScale = new Vector3(0.6f, 1.25f, 0.05f);
        if (flapMat != null) flapR.GetComponent<Renderer>().sharedMaterial = flapMat;

        // Collider Tenda
        BoxCollider col = tent.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 0.8f, 0f);
        col.size = new Vector3(2.4f, 1.6f, 2.2f);

        return tent;
    }

    private static void BuildInteriorSleepingGear(Transform parent)
    {
        GameObject gearRoot = new GameObject("Perlengkapan_Tidur_Tenda");
        gearRoot.transform.SetParent(parent, false);

        Material matrasMat = GetOrCreateCanvasMaterial("M_Matras_Busa_Camping", new Color(0.18f, 0.32f, 0.45f, 1f));
        Material sleepingBagMat = GetOrCreateCanvasMaterial("M_Sleeping_Bag_Biru", new Color(0.15f, 0.45f, 0.65f, 1f));

        // Matras Busa Gulung
        GameObject matras = GameObject.CreatePrimitive(PrimitiveType.Cube);
        matras.name = "Matras_Camping";
        matras.transform.SetParent(gearRoot.transform, false);
        matras.transform.localPosition = new Vector3(0f, 0.05f, 0.1f);
        matras.transform.localScale = new Vector3(0.95f, 0.06f, 1.85f);
        Collider mCol = matras.GetComponent<Collider>();
        if (mCol != null) Object.DestroyImmediate(mCol);
        if (matrasMat != null) matras.GetComponent<Renderer>().sharedMaterial = matrasMat;

        // Sleeping Bag (Kantong Tidur Hangat)
        GameObject bag = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        bag.name = "Sleeping_Bag_Hangat";
        bag.transform.SetParent(gearRoot.transform, false);
        bag.transform.localPosition = new Vector3(0f, 0.12f, 0.05f);
        bag.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        bag.transform.localScale = new Vector3(0.72f, 0.80f, 0.14f);
        Collider bCol = bag.GetComponent<Collider>();
        if (bCol != null) Object.DestroyImmediate(bCol);
        if (sleepingBagMat != null) bag.GetComponent<Renderer>().sharedMaterial = sleepingBagMat;

        // Bantal Camping di Ujung Tenda
        GameObject pillow = GameObject.CreatePrimitive(PrimitiveType.Cube);
        pillow.name = "Bantal_Camping";
        pillow.transform.SetParent(gearRoot.transform, false);
        pillow.transform.localPosition = new Vector3(0f, 0.14f, -0.65f);
        pillow.transform.localScale = new Vector3(0.55f, 0.10f, 0.32f);
        Collider pCol = pillow.GetComponent<Collider>();
        if (pCol != null) Object.DestroyImmediate(pCol);
        if (matrasMat != null) pillow.GetComponent<Renderer>().sharedMaterial = matrasMat;
    }

    private static void BuildCampingChair(Transform parent)
    {
        GameObject chairFbx = AssetDatabase.LoadAssetAtPath<GameObject>(ChairFbxPath);
        if (chairFbx != null)
        {
            GameObject chair = (GameObject)PrefabUtility.InstantiatePrefab(chairFbx, parent);
            if (chair == null) chair = Object.Instantiate(chairFbx, parent);
            chair.name = "Kursi_Lipat_Camping";
            // Diletakkan di depan sebelah kanan tenda menghadap ke api unggun
            chair.transform.localPosition = new Vector3(1.35f, 0f, 1.1f);
            chair.transform.localRotation = Quaternion.Euler(0f, -20f, 0f);

            Bounds b = CalculateCombinedBounds(chair);
            float maxDim = Mathf.Max(b.size.x, b.size.z, b.size.y);
            if (maxDim > 0.05f)
            {
                float targetH = 0.85f; // Tinggi kursi lipat standar ~85cm
                chair.transform.localScale = Vector3.one * (targetH / maxDim);
            }
        }
        else
        {
            // Fallback Kursi Kayu Sederhana
            GameObject chair = GameObject.CreatePrimitive(PrimitiveType.Cube);
            chair.name = "Kursi_Lipat_Camping_Fallback";
            chair.transform.SetParent(parent, false);
            chair.transform.localPosition = new Vector3(1.35f, 0.25f, 1.1f);
            chair.transform.localRotation = Quaternion.Euler(0f, -20f, 0f);
            chair.transform.localScale = new Vector3(0.55f, 0.45f, 0.55f);
            Material woodMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialDir}/Wood light.mat");
            if (woodMat != null) chair.GetComponent<Renderer>().sharedMaterial = woodMat;
        }
    }

    private static void BuildLanternAndSupplyBox(Transform parent)
    {
        GameObject sideArea = new GameObject("Area_Lentera_Dan_Perbekalan");
        sideArea.transform.SetParent(parent, false);
        // Diletakkan di depan sebelah kiri tenda
        sideArea.transform.localPosition = new Vector3(-1.35f, 0f, 1.0f);

        // 1. Kotak Kayu / Supply Box
        GameObject boxFbx = AssetDatabase.LoadAssetAtPath<GameObject>(WoodBoxFbxPath);
        GameObject boxObj = null;
        if (boxFbx != null)
        {
            boxObj = (GameObject)PrefabUtility.InstantiatePrefab(boxFbx, sideArea.transform);
            if (boxObj == null) boxObj = Object.Instantiate(boxFbx, sideArea.transform);
            boxObj.name = "Kotak_Kayu_Perbekalan";
            boxObj.transform.localPosition = Vector3.zero;
            boxObj.transform.localRotation = Quaternion.Euler(0f, 35f, 0f);

            Bounds b = CalculateCombinedBounds(boxObj);
            float maxDim = Mathf.Max(b.size.x, b.size.z, b.size.y);
            if (maxDim > 0.05f)
            {
                float targetS = 0.55f;
                boxObj.transform.localScale = Vector3.one * (targetS / maxDim);
            }
        }
        else
        {
            boxObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            boxObj.name = "Kotak_Kayu_Perbekalan";
            boxObj.transform.SetParent(sideArea.transform, false);
            boxObj.transform.localPosition = new Vector3(0f, 0.22f, 0f);
            boxObj.transform.localScale = new Vector3(0.55f, 0.44f, 0.55f);
            Material woodMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialDir}/Wood light.mat");
            if (woodMat != null) boxObj.GetComponent<Renderer>().sharedMaterial = woodMat;
        }

        // 2. Lentera Camping Hangat di Atas Kotak
        GameObject lanternFbx = AssetDatabase.LoadAssetAtPath<GameObject>(LanternFbxPath);
        GameObject lanternObj = null;
        if (lanternFbx != null)
        {
            lanternObj = (GameObject)PrefabUtility.InstantiatePrefab(lanternFbx, sideArea.transform);
            if (lanternObj == null) lanternObj = Object.Instantiate(lanternFbx, sideArea.transform);
            lanternObj.name = "Lentera_Camping";
            lanternObj.transform.localPosition = new Vector3(0f, 0.45f, 0f);
            lanternObj.transform.localRotation = Quaternion.identity;

            Bounds b = CalculateCombinedBounds(lanternObj);
            float maxDim = Mathf.Max(b.size.x, b.size.z, b.size.y);
            if (maxDim > 0.05f)
            {
                float targetH = 0.35f;
                lanternObj.transform.localScale = Vector3.one * (targetH / maxDim);
            }
        }
        else
        {
            lanternObj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            lanternObj.name = "Lentera_Camping";
            lanternObj.transform.SetParent(sideArea.transform, false);
            lanternObj.transform.localPosition = new Vector3(0f, 0.58f, 0f);
            lanternObj.transform.localScale = new Vector3(0.18f, 0.24f, 0.18f);
            Collider lCol = lanternObj.GetComponent<Collider>();
            if (lCol != null) Object.DestroyImmediate(lCol);
        }

        // Cahaya Lampu Hangat Berkedip Alami (FireLightFlicker)
        Light lanternLight = lanternObj.GetComponentInChildren<Light>();
        if (lanternLight == null) lanternLight = lanternObj.AddComponent<Light>();
        lanternLight.type = LightType.Point;
        lanternLight.color = new Color(1.0f, 0.72f, 0.42f, 1f); // Cahaya jingga hangat lilin/minyak
        lanternLight.range = 5.5f;
        lanternLight.intensity = 1.35f;
        lanternLight.shadows = LightShadows.Soft;

        FireLightFlicker flicker = lanternObj.GetComponent<FireLightFlicker>();
        if (flicker == null) flicker = lanternObj.AddComponent<FireLightFlicker>();
        flicker.minIntensity = 1.15f;
        flicker.maxIntensity = 1.65f;
        flicker.flickerSpeed = 4.5f;
    }

    private static void BuildGuyLinesAndStakes(Transform parent)
    {
        GameObject stakesRoot = new GameObject("Patok_Tali_Pancang_Tenda");
        stakesRoot.transform.SetParent(parent, false);

        Material woodMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialDir}/Wood light.mat");
        if (woodMat == null) woodMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialDir}/M_Bark_Mahoni.mat");

        // 4 Sudut Patok Kayu
        Vector3[] stakeCoords = new Vector3[]
        {
            new Vector3(-1.45f, 0.1f, 1.35f),
            new Vector3(1.45f, 0.1f, 1.35f),
            new Vector3(-1.45f, 0.1f, -1.35f),
            new Vector3(1.45f, 0.1f, -1.35f)
        };

        for (int i = 0; i < stakeCoords.Length; i++)
        {
            GameObject stake = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            stake.name = $"Patok_Pancang_{i + 1}";
            stake.transform.SetParent(stakesRoot.transform, false);
            stake.transform.localPosition = stakeCoords[i];
            stake.transform.localScale = new Vector3(0.06f, 0.22f, 0.06f);
            stake.transform.localRotation = Quaternion.Euler(Random.Range(10f, 20f), Random.Range(0f, 360f), 0f);
            Collider sCol = stake.GetComponent<Collider>();
            if (sCol != null) Object.DestroyImmediate(sCol);
            if (woodMat != null) stake.GetComponent<Renderer>().sharedMaterial = woodMat;
        }
    }

    private static Bounds CalculateCombinedBounds(GameObject go)
    {
        Bounds b = new Bounds(go.transform.position, Vector3.zero);
        Renderer[] rends = go.GetComponentsInChildren<Renderer>(true);
        bool hasInit = false;
        foreach (var r in rends)
        {
            if (!hasInit) { b = r.bounds; hasInit = true; }
            else b.Encapsulate(r.bounds);
        }
        return b;
    }

    private static Material GetOrCreateCanvasMaterial(string name, Color col)
    {
        string path = $"{MaterialDir}/{name}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Standard"));
            mat.name = name;
            mat.color = col;
            mat.SetFloat("_Glossiness", 0.15f);
            mat.SetFloat("_Metallic", 0.0f);
            AssetDatabase.CreateAsset(mat, path);
            AssetDatabase.SaveAssets();
        }
        return mat;
    }
}
#endif
