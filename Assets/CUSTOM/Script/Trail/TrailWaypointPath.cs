using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Sistem Pembuat Jalur & Batas Pagar Waypoint (Racing-style Path & Modular Boundary Generator):
/// - Menentukan alur jalan pemain melalui titik-titik Waypoint yang bisa digeser bebas di Scene View.
/// - Menghasilkan Pagar modular rapat (tiled) bersambung di sisi KIRI dan KANAN jalan secara otomatis.
/// - Collider solid bersumber langsung dari prefab pagar itu sendiri (BoxCollider bawaan pagar).
/// - Mendukung fitur Pertigaan Jalan (Branch Path) dengan otomatis membuka celah (gap) pada pagar di titik cabang.
/// - Jarak lebar jalan (pathWidth) dapat diatur fleksibel di Inspector.
/// </summary>
[ExecuteAlways]
[SelectionBase]
public class TrailWaypointPath : MonoBehaviour
{
    public enum BranchSide { Kanan, Kiri }

    [System.Serializable]
    public class PathBranch
    {
        public string branchName = "Cabang_Baru";
        [Tooltip("Indeks titik waypoint utama tempat pertigaan bermula")]
        public int atWaypointIndex = 1;
        [Tooltip("Sisi pagar yang dibuka sebagai pintu masuk pertigaan")]
        public BranchSide side = BranchSide.Kanan;
        [Tooltip("Lebar celah bukaan pagar untuk pertigaan (meter)")]
        [Range(2.0f, 10.0f)]
        public float openingWidth = 4.2f;
        [Tooltip("Komponen TrailWaypointPath untuk jalur cabang ini")]
        public TrailWaypointPath branchPath;
    }

    [Header("=== PENGATURAN LEBAR JALUR ===")]
    [Tooltip("Total lebar jalan setapak antara pagar kiri dan pagar kanan (meter)")]
    [Range(2.0f, 15.0f)]
    public float pathWidth = 4.2f;

    [Header("=== MODULAR FENCE & COLLIDER ===")]
    [Tooltip("Prefab pagar modular. Collider solid bersumber langsung dari BoxCollider prefab ini.")]
    public GameObject fencePrefab;

    [Tooltip("Panjang dasar 1 unit modul pagar (meter). Default 3.0m untuk Pagar_TrailA.")]
    [Range(1.0f, 6.0f)]
    public float fenceUnitLength = 3.0f;

    [Header("=== KETINGGIAN & OFFSET TANAH ===")]
    [Tooltip("Otomatis menempelkan ketinggian waypoint & kaki pagar ke permukaan Terrain")]
    public bool snapToTerrain = true;

    [Tooltip("Kompensasi ketinggian telapak kaki pagar di atas tanah (meter). Default +0.55m agar kaki tiang pas menapak sempurna di permukaan tanah tanpa melayang atau amblas.")]
    [Range(-1.0f, 2.0f)]
    public float fenceHeightOffset = 0.55f;

    [Header("=== PERLINDUNGAN BUKIT TINGGI (AUTO-HIDE PAGAR & WALL COLLIDER) ===")]
    [Tooltip("Otomatis hilangkan model visual pagar jika bersinggungan dengan bukit/tebing tinggi, tetapi collider tetap ada membentang tinggi.")]
    public bool autoHideFenceOnHighGround = true;

    [Tooltip("Ambang batas perbedaan tinggi tanah bukit samping terhadap jalan (meter). Jika tanah samping >= nilai ini, model pagar dihilangkan dan digantikan BoxCollider tak terlihat.")]
    [Range(0.1f, 3.0f)]
    public float highGroundThreshold = 0.5f;

    [Tooltip("Tinggi BoxCollider penahan ke atas agar pemain tidak bisa melompati bukit yang lebih tinggi (meter).")]
    [Range(2.0f, 8.0f)]
    public float wallColliderHeight = 4.0f;

    [Tooltip("Ketebalan BoxCollider penahan dinding tebing (meter).")]
    [Range(0.2f, 2.0f)]
    public float colliderThickness = 0.6f;

    [Header("=== SISTEM PERTIGAAN / CABANG JALUR ===")]
    [Tooltip("Daftar cabang pertigaan yang bermula dari jalur ini")]
    public List<PathBranch> branches = new List<PathBranch>();

    [Header("=== VISUAL GIZMO SCENE VIEW ===")]
    public bool showGizmos = true;
    public Color pathCenterColor = new Color(1.0f, 0.85f, 0.2f, 0.95f); // Kuning
    public Color leftBoundaryColor = new Color(0.2f, 0.8f, 1.0f, 0.9f);  // Biru Muda
    public Color rightBoundaryColor = new Color(1.0f, 0.3f, 0.3f, 0.9f); // Merah Muda
    public Color branchOpeningColor = new Color(0.2f, 1.0f, 0.3f, 0.95f); // Hijau Neon
    public float waypointNodeRadius = 0.5f;

    [Header("=== KONTAINER HASIL GENERATE ===")]
    [SerializeField]
    public Transform leftBoundaryContainer;

    [SerializeField]
    public Transform rightBoundaryContainer;

    /// <summary>
    /// Mendapatkan daftar Transform Waypoint utama (anak langsung yang bukan container atau cabang).
    /// </summary>
    public List<Transform> GetWaypoints()
    {
        List<Transform> list = new List<Transform>();
        for (int i = 0; i < transform.childCount; i++)
        {
            Transform child = transform.GetChild(i);
            if (child == leftBoundaryContainer || child == rightBoundaryContainer)
                continue;
            if (child.name.StartsWith("Batas_") || child.name.StartsWith("Pagar_") || child.name.StartsWith("Cabang_"))
                continue;
            if (child.GetComponent<TrailWaypointPath>() != null)
                continue; // Jangan masukkan child path cabang

            list.Add(child);
        }
        return list;
    }

    /// <summary>
    /// Menambahkan titik Waypoint baru di depan titik terakhir.
    /// </summary>
    public Transform AddWaypoint()
    {
        List<Transform> current = GetWaypoints();
        Vector3 newPos;

        if (current.Count == 0)
        {
            newPos = transform.position;
        }
        else if (current.Count == 1)
        {
            newPos = current[0].position + transform.forward * 5f;
        }
        else
        {
            Vector3 lastDir = current[current.Count - 1].position - current[current.Count - 2].position;
            if (lastDir.magnitude < 0.1f) lastDir = transform.forward * 5f;
            newPos = current[current.Count - 1].position + lastDir.normalized * 5f;
        }

        if (snapToTerrain)
        {
            newPos.y = GetGroundY(newPos);
        }

        GameObject wp = new GameObject($"Waypoint_{current.Count + 1}");
        wp.transform.SetParent(transform, true);
        wp.transform.position = newPos;
        wp.transform.rotation = Quaternion.identity;

#if UNITY_EDITOR
        UnityEditor.Undo.RegisterCreatedObjectUndo(wp, "Add Waypoint Node");
#endif
        return wp.transform;
    }

    /// <summary>
    /// Menempelkan seluruh titik waypoint ke permukaan Terrain aktif.
    /// </summary>
    public void SnapAllWaypointsToTerrain()
    {
        List<Transform> points = GetWaypoints();
        foreach (var p in points)
        {
            if (p == null) continue;
            Vector3 pos = p.position;
            pos.y = GetGroundY(pos);
#if UNITY_EDITOR
            UnityEditor.Undo.RecordObject(p, "Snap Waypoint to Ground");
#endif
            p.position = pos;
        }
    }

    /// <summary>
    /// Membuat jalur cabang baru (pertigaan jalan) di titik waypoint tertentu.
    /// </summary>
    public PathBranch CreateBranchAtWaypoint(int waypointIndex, BranchSide side, string branchName, Vector3 targetDirection)
    {
        List<Transform> points = GetWaypoints();
        if (points.Count == 0) return null;

        waypointIndex = Mathf.Clamp(waypointIndex, 0, points.Count - 1);
        Transform forkPoint = points[waypointIndex];

        // Buat GameObject Cabang baru
        GameObject branchGO = new GameObject($"Cabang_{branchName}");
        branchGO.transform.SetParent(transform, true);
        branchGO.transform.position = forkPoint.position;

        TrailWaypointPath branchComp = branchGO.AddComponent<TrailWaypointPath>();
        branchComp.pathWidth = pathWidth;
        branchComp.fencePrefab = fencePrefab;
        branchComp.fenceUnitLength = fenceUnitLength;
        branchComp.snapToTerrain = snapToTerrain;

        // Buat titik awal cabang di mulut pertigaan
        Vector3 forward = (waypointIndex < points.Count - 1) ? 
            (points[waypointIndex + 1].position - forkPoint.position).normalized : 
            (forkPoint.position - points[Mathf.Max(0, waypointIndex - 1)].position).normalized;
        forward.y = 0;
        if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;

        Vector3 sideDir = (side == BranchSide.Kanan) ? new Vector3(forward.z, 0, -forward.x) : new Vector3(-forward.z, 0, forward.x);
        Vector3 startBranchPos = forkPoint.position + sideDir * (pathWidth * 0.5f);
        if (snapToTerrain) startBranchPos.y = GetGroundY(startBranchPos);

        // WP 1 Cabang (Mulut pertigaan)
        GameObject wp1 = new GameObject("Waypoint_1");
        wp1.transform.SetParent(branchGO.transform, true);
        wp1.transform.position = startBranchPos;

        // WP 2 Cabang (Arah target, misal ke kotak-kotak/cutter)
        Vector3 branchDir = targetDirection != Vector3.zero ? targetDirection.normalized : sideDir;
        Vector3 wp2Pos = startBranchPos + branchDir * 6f;
        if (snapToTerrain) wp2Pos.y = GetGroundY(wp2Pos);

        GameObject wp2 = new GameObject("Waypoint_2");
        wp2.transform.SetParent(branchGO.transform, true);
        wp2.transform.position = wp2Pos;

        PathBranch newBranch = new PathBranch
        {
            branchName = branchName,
            atWaypointIndex = waypointIndex,
            side = side,
            openingWidth = pathWidth,
            branchPath = branchComp
        };

        branches.Add(newBranch);

#if UNITY_EDITOR
        UnityEditor.Undo.RegisterCreatedObjectUndo(branchGO, "Create Branch Path");
#endif
        return newBranch;
    }

    /// <summary>
    /// Menghasilkan pagar modular rapat bersambung di sisi Kiri dan Kanan jalur.
    /// Membuka celah otomatis di titik cabang pertigaan.
    /// </summary>
    public void GenerateBoundaries()
    {
        List<Transform> points = GetWaypoints();
        if (points.Count < 2)
        {
            Debug.LogWarning("[TrailWaypointPath] Dibutuhkan minimal 2 titik Waypoint untuk menghasilkan jalur!");
            return;
        }

        EnsureContainers();
        ClearGeneratedBoundaries();

        float halfWidth = pathWidth * 0.5f;

        List<Vector3> leftLine = new List<Vector3>();
        List<Vector3> rightLine = new List<Vector3>();
        List<Vector3> centerLine = new List<Vector3>();

        // 1. Hitung garis batas kiri & kanan untuk setiap node
        for (int i = 0; i < points.Count; i++)
        {
            centerLine.Add(points[i].position);

            Vector3 forwardDir;
            if (i == 0)
            {
                forwardDir = points[1].position - points[0].position;
            }
            else if (i == points.Count - 1)
            {
                forwardDir = points[i].position - points[i - 1].position;
            }
            else
            {
                Vector3 d1 = (points[i].position - points[i - 1].position).normalized;
                Vector3 d2 = (points[i + 1].position - points[i].position).normalized;
                forwardDir = (d1 + d2) * 0.5f;
            }

            forwardDir.y = 0;
            if (forwardDir.sqrMagnitude < 0.001f) forwardDir = Vector3.forward;
            forwardDir.Normalize();

            Vector3 rightDir = new Vector3(forwardDir.z, 0, -forwardDir.x);
            Vector3 leftDir = -rightDir;

            Vector3 pLeft = points[i].position + leftDir * halfWidth;
            Vector3 pRight = points[i].position + rightDir * halfWidth;

            if (snapToTerrain)
            {
                pLeft.y = GetGroundY(pLeft);
                pRight.y = GetGroundY(pRight);
            }

            leftLine.Add(pLeft);
            rightLine.Add(pRight);
        }

        // 2. Bangun pagar modular bersambung sisi kiri (dengan filter celah pertigaan & pelindung bukit)
        BuildTiledFenceLine(leftLine, centerLine, leftBoundaryContainer, "Pagar_Kiri", BranchSide.Kiri);

        // 3. Bangun pagar modular bersambung sisi kanan (dengan filter celah pertigaan & pelindung bukit)
        BuildTiledFenceLine(rightLine, centerLine, rightBoundaryContainer, "Pagar_Kanan", BranchSide.Kanan);

        Debug.Log($"[TrailWaypointPath] Sukses membangun pagar rapat bersambung ({points.Count} waypoints, lebar: {pathWidth}m)!");
    }

    /// <summary>
    /// Menghasilkan pagar untuk jalur ini DAN seluruh cabang pertigaannya sekaligus.
    /// </summary>
    public void GenerateAllPathsAndBranches()
    {
        GenerateBoundaries();
        foreach (var b in branches)
        {
            if (b != null && b.branchPath != null)
            {
                b.branchPath.GenerateBoundaries();
            }
        }
    }

    private void BuildTiledFenceLine(List<Vector3> nodes, List<Vector3> centerNodes, Transform container, string prefix, BranchSide side)
    {
        GameObject resolvedPrefab = fencePrefab != null ? fencePrefab : GetDefaultFencePrefab();
        float unitLength = Mathf.Max(1.0f, fenceUnitLength);

        int segIndex = 1;
        for (int i = 0; i < nodes.Count - 1; i++)
        {
            // Periksa apakah segmen ini adalah celah pertigaan (gap)
            if (IsBranchGapSegment(i, side))
            {
                // Lewati pemasangan pagar pada ruas ini agar menjadi celah bukaan pertigaan!
                continue;
            }

            Vector3 p1 = nodes[i];
            Vector3 p2 = nodes[i + 1];

            Vector3 c1 = (centerNodes != null && i < centerNodes.Count) ? centerNodes[i] : p1;
            Vector3 c2 = (centerNodes != null && i + 1 < centerNodes.Count) ? centerNodes[i + 1] : p2;

            Vector3 delta = p2 - p1;
            float totalDist = delta.magnitude;
            if (totalDist < 0.2f) continue;

            Vector3 dir = delta.normalized;
            Quaternion rot = Quaternion.LookRotation(dir);

            // Hitung jumlah modul pagar agar rapat bersambung
            int numUnits = Mathf.Max(1, Mathf.RoundToInt(totalDist / unitLength));
            float actualStep = totalDist / numUnits;

            for (int k = 0; k < numUnits; k++)
            {
                float tMid = (k + 0.5f) / numUnits;
                Vector3 midPos = Vector3.Lerp(p1, p2, tMid);
                Vector3 centerPos = Vector3.Lerp(c1, c2, tMid);

                float sideGroundY = snapToTerrain ? GetGroundY(midPos) : midPos.y;
                float pathGroundY = snapToTerrain ? GetGroundY(centerPos) : centerPos.y;
                float heightDiff = Mathf.Max(0f, sideGroundY - pathGroundY);
                float minGroundY = Mathf.Min(sideGroundY, pathGroundY);
                float maxGroundY = Mathf.Max(sideGroundY, pathGroundY);
                // Tutup penuh dari 1.5m di bawah tanah terendah sampai wallColliderHeight di atas tanah tertinggi (anti tembus atas/bawah di jurang!)
                float sealedBottomY = minGroundY - 1.5f;
                float sealedTopY = maxGroundY + Mathf.Max(3.2f, wallColliderHeight);
                float sealedHeight = Mathf.Max(4.0f, sealedTopY - sealedBottomY);
                float sealedCenterWorldY = (sealedBottomY + sealedTopY) * 0.5f;
                // Overlap 0.75m & ketebalan minimal 0.85m agar rapat 100% tanpa celah di tikungan tajam
                float safeThickness = Mathf.Max(0.85f, colliderThickness);
                float sealedWorldLength = actualStep + 0.75f;

                bool isHighGround = autoHideFenceOnHighGround && (heightDiff >= highGroundThreshold);

                if (isHighGround)
                {
                    // Bersinggungan dengan bukit tinggi (>= threshold):
                    // HILANGKAN object visual pagar, HANYA pasang BoxCollider tinggi & rapat (Invisible Wall)!
                    GameObject wallInstance = new GameObject($"{prefix}_Tebing_Collider_{segIndex}");
                    wallInstance.transform.SetParent(container, false);
                    wallInstance.transform.position = new Vector3(midPos.x, sealedCenterWorldY, midPos.z);
                    wallInstance.transform.rotation = rot;

                    BoxCollider wbc = wallInstance.AddComponent<BoxCollider>();
                    wbc.isTrigger = false;
                    wbc.size = new Vector3(safeThickness, sealedHeight, sealedWorldLength);
                    wbc.center = Vector3.zero;

                    segIndex++;
                    continue;
                }

                // Jika tanah datar atau landai: munculkan model visual pagar
                midPos.y = sideGroundY + fenceHeightOffset;

                GameObject fenceInstance;
                if (resolvedPrefab != null)
                {
#if UNITY_EDITOR
                    fenceInstance = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(resolvedPrefab, container);
                    if (fenceInstance != null)
                    {
                        fenceInstance.transform.position = midPos;
                        fenceInstance.transform.rotation = rot;
                    }
                    else
                    {
                        fenceInstance = Instantiate(resolvedPrefab, midPos, rot, container);
                    }
#else
                    fenceInstance = Instantiate(resolvedPrefab, midPos, rot, container);
#endif
                }
                else
                {
                    fenceInstance = BuildProceduralWoodenFence(midPos, rot, container, actualStep);
                }

                fenceInstance.name = $"{prefix}_{segIndex}";

                // Sesuaikan skala panjang modul jika perlu agar menyambung presisi
                Vector3 scale = fenceInstance.transform.localScale;
                scale.z = actualStep / unitLength;
                fenceInstance.transform.localScale = scale;

                // BoxCollider rapat & tinggi pada pagar — kompensasi localScale agar tidak menyusut & tidak ada celah antar segmen / jurang!
                float invScaleX = Mathf.Abs(scale.x) > 0.001f ? 1f / Mathf.Abs(scale.x) : 1f;
                float invScaleY = Mathf.Abs(scale.y) > 0.001f ? 1f / Mathf.Abs(scale.y) : 1f;
                float invScaleZ = Mathf.Abs(scale.z) > 0.001f ? 1f / Mathf.Abs(scale.z) : 1f;

                BoxCollider fbc = fenceInstance.GetComponent<BoxCollider>();
                if (fbc == null) fbc = fenceInstance.AddComponent<BoxCollider>();
                fbc.isTrigger = false;
                fbc.size = new Vector3(safeThickness * invScaleX, sealedHeight * invScaleY, sealedWorldLength * invScaleZ);
                fbc.center = new Vector3(0f, (sealedCenterWorldY - midPos.y) * invScaleY, 0f);

                segIndex++;
            }
        }
    }

    private bool IsBranchGapSegment(int nodeIndex, BranchSide side)
    {
        if (branches == null) return false;
        foreach (var b in branches)
        {
            if (b == null) continue;
            if (b.side == side && (b.atWaypointIndex == nodeIndex || b.atWaypointIndex == nodeIndex + 1))
            {
                return true;
            }
        }
        return false;
    }

    private GameObject BuildProceduralWoodenFence(Vector3 pos, Quaternion rot, Transform parent, float length)
    {
        GameObject root = new GameObject("Pagar_Modular");
        root.transform.SetParent(parent, false);
        root.transform.position = pos;
        root.transform.rotation = rot;

        BoxCollider bc = root.AddComponent<BoxCollider>();
        bc.size = new Vector3(0.35f, 1.1f, length + 0.15f);
        bc.center = new Vector3(0, 0.55f, 0);

        Material barkMat = GetDefaultBarkMaterial();

        // 2 Tiang Silinder
        CreateChildCylinder(root.transform, "Tiang_1", new Vector3(0, 0.55f, -length * 0.48f), barkMat);
        CreateChildCylinder(root.transform, "Tiang_2", new Vector3(0, 0.55f, length * 0.48f), barkMat);

        // 2 Palang Kayu Horizontal
        CreateChildCube(root.transform, "Palang_Atas", new Vector3(0, 0.77f, 0), length, barkMat);
        CreateChildCube(root.transform, "Palang_Bawah", new Vector3(0, 0.40f, 0), length, barkMat);

        return root;
    }

    private void CreateChildCylinder(Transform parent, string name, Vector3 localPos, Material mat)
    {
        GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        post.name = name;
        post.transform.SetParent(parent, false);
        post.transform.localPosition = localPos;
        post.transform.localScale = new Vector3(0.12f, 0.55f, 0.12f);
        Collider c = post.GetComponent<Collider>();
        if (c != null) DestroyImmediate(c);
        if (mat != null) post.GetComponent<Renderer>().sharedMaterial = mat;
    }

    private void CreateChildCube(Transform parent, string name, Vector3 localPos, float length, Material mat)
    {
        GameObject rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
        rail.name = name;
        rail.transform.SetParent(parent, false);
        rail.transform.localPosition = localPos;
        rail.transform.localScale = new Vector3(0.08f, 0.12f, length);
        Collider c = rail.GetComponent<Collider>();
        if (c != null) DestroyImmediate(c);
        if (mat != null) rail.GetComponent<Renderer>().sharedMaterial = mat;
    }

    private GameObject GetDefaultFencePrefab()
    {
#if UNITY_EDITOR
        GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CUSTOM/prefab/Pagar_TrailA.prefab");
        if (prefab != null) return prefab;
#endif
        return null;
    }

    private Material GetDefaultBarkMaterial()
    {
#if UNITY_EDITOR
        Material mat = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/CUSTOM/Material/M_Bark_Mahoni.mat");
        if (mat != null) return mat;
        return UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/CUSTOM/Material/Wood light.mat");
#else
        return null;
#endif
    }

    /// <summary>
    /// Menghapus seluruh pagar yang telah di-generate sebelumnya.
    /// </summary>
    public void ClearGeneratedBoundaries()
    {
        EnsureContainers();

        if (leftBoundaryContainer != null)
        {
            List<GameObject> children = new List<GameObject>();
            for (int i = 0; i < leftBoundaryContainer.childCount; i++)
                children.Add(leftBoundaryContainer.GetChild(i).gameObject);
            foreach (var c in children) DestroyImmediate(c);
        }

        if (rightBoundaryContainer != null)
        {
            List<GameObject> children = new List<GameObject>();
            for (int i = 0; i < rightBoundaryContainer.childCount; i++)
                children.Add(rightBoundaryContainer.GetChild(i).gameObject);
            foreach (var c in children) DestroyImmediate(c);
        }
    }

    private void EnsureContainers()
    {
        if (leftBoundaryContainer == null)
        {
            Transform t = transform.Find("Batas_Kiri_Container");
            if (t == null)
            {
                GameObject go = new GameObject("Batas_Kiri_Container");
                go.transform.SetParent(transform, false);
                t = go.transform;
            }
            leftBoundaryContainer = t;
        }

        if (rightBoundaryContainer == null)
        {
            Transform t = transform.Find("Batas_Kanan_Container");
            if (t == null)
            {
                GameObject go = new GameObject("Batas_Kanan_Container");
                go.transform.SetParent(transform, false);
                t = go.transform;
            }
            rightBoundaryContainer = t;
        }
    }

    public float GetGroundY(Vector3 worldPos)
    {
        // 1. Prioritas: Physics.Raycast langsung menembus ke Terrain di bawah titik
        Ray ray = new Ray(new Vector3(worldPos.x, worldPos.y + 80f, worldPos.z), Vector3.down);
        RaycastHit[] hits = Physics.RaycastAll(ray, 160f);
        foreach (var hit in hits)
        {
            if (hit.collider is TerrainCollider || hit.collider.gameObject.name.Contains("Terrain"))
            {
                return hit.point.y;
            }
        }
        if (hits.Length > 0)
        {
            for (int i = 0; i < hits.Length; i++)
            {
                if (!hits[i].collider.isTrigger && !hits[i].collider.transform.IsChildOf(transform))
                {
                    return hits[i].point.y;
                }
            }
        }

        // 2. Fallback: Cari Terrain lokal yang membawahi koordinat XZ (Multi/Dual-Terrain Aware)
        Terrain[] terrains = Terrain.activeTerrains;
        if (terrains == null || terrains.Length == 0)
        {
            terrains = UnityEngine.Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        }

        if (terrains != null)
        {
            foreach (var ter in terrains)
            {
                if (ter == null || ter.terrainData == null) continue;
                Vector3 tPos = ter.transform.position;
                Vector3 tSize = ter.terrainData.size;
                if (worldPos.x >= tPos.x && worldPos.x <= tPos.x + tSize.x &&
                    worldPos.z >= tPos.z && worldPos.z <= tPos.z + tSize.z)
                {
                    return ter.SampleHeight(worldPos) + tPos.y;
                }
            }
        }

        Terrain active = Terrain.activeTerrain;
        if (active != null)
        {
            return active.SampleHeight(worldPos) + active.transform.position.y;
        }

        return worldPos.y;
    }

    private void OnDrawGizmos()
    {
        if (!showGizmos) return;

        List<Transform> points = GetWaypoints();
        if (points.Count == 0) return;

        float halfWidth = pathWidth * 0.5f;

        // 1. Gambar titik-titik Waypoint & garis tengah
        Gizmos.color = pathCenterColor;
        for (int i = 0; i < points.Count; i++)
        {
            if (points[i] == null) continue;
            Vector3 pos = points[i].position;
            Gizmos.DrawSphere(pos, waypointNodeRadius);

            if (i < points.Count - 1 && points[i + 1] != null)
            {
                Gizmos.DrawLine(pos, points[i + 1].position);
            }
        }

        // 2. Gambar garis batas Kiri & Kanan realtime
        if (points.Count >= 2)
        {
            for (int i = 0; i < points.Count - 1; i++)
            {
                if (points[i] == null || points[i + 1] == null) continue;

                Vector3 p1 = points[i].position;
                Vector3 p2 = points[i + 1].position;
                Vector3 dir = (p2 - p1);
                dir.y = 0;
                if (dir.sqrMagnitude < 0.001f) continue;
                dir.Normalize();

                Vector3 right = new Vector3(dir.z, 0, -dir.x) * halfWidth;
                Vector3 left = -right;

                Vector3 p1L = p1 + left;
                Vector3 p2L = p2 + left;
                Vector3 p1R = p1 + right;
                Vector3 p2R = p2 + right;

                // Garis Kiri (Biru / Hijau jika cabang / Ungu jika tebing tinggi)
                bool isLeftGap = IsBranchGapSegment(i, BranchSide.Kiri);
                float p1L_ground = snapToTerrain ? GetGroundY(p1L) : p1L.y;
                float p1_ground = snapToTerrain ? GetGroundY(p1) : p1.y;
                bool isLeftHigh = autoHideFenceOnHighGround && (p1L_ground - p1_ground >= highGroundThreshold);

                if (isLeftGap) Gizmos.color = branchOpeningColor;
                else if (isLeftHigh) Gizmos.color = new Color(0.7f, 0.35f, 1.0f, 0.9f); // Ungu = Tebing Tinggi (Pagar otomatis hilang)
                else Gizmos.color = leftBoundaryColor;

                Gizmos.DrawLine(p1L, p2L);

                // Garis Kanan (Merah / Hijau jika cabang / Ungu jika tebing tinggi)
                bool isRightGap = IsBranchGapSegment(i, BranchSide.Kanan);
                float p1R_ground = snapToTerrain ? GetGroundY(p1R) : p1R.y;
                bool isRightHigh = autoHideFenceOnHighGround && (p1R_ground - p1_ground >= highGroundThreshold);

                if (isRightGap) Gizmos.color = branchOpeningColor;
                else if (isRightHigh) Gizmos.color = new Color(0.7f, 0.35f, 1.0f, 0.9f); // Ungu = Tebing Tinggi (Pagar otomatis hilang)
                else Gizmos.color = rightBoundaryColor;

                Gizmos.DrawLine(p1R, p2R);

                // Palang koridor jalan
                Gizmos.color = new Color(1, 1, 1, 0.25f);
                Gizmos.DrawLine(p1L, p1R);
                if (i == points.Count - 2)
                {
                    Gizmos.DrawLine(p2L, p2R);
                }
            }
        }
    }
}
