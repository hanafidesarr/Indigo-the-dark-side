using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Sistem Pembuat Jalur & Batas Collider Waypoint (Racing-style Path & Boundary Generator):
/// - Menentukan alur jalan pemain melalui titik-titik Waypoint yang bisa digeser bebas di Scene View.
/// - Menghasilkan Collider solid dan Pagar di sisi KIRI dan KANAN jalan secara otomatis.
/// - Jarak lebar jalan (pathWidth) dapat diatur fleksibel di Inspector.
/// - Objek pagar / prefab modular dapat di-assign secara kustom.
/// </summary>
[ExecuteAlways]
[SelectionBase]
public class TrailWaypointPath : MonoBehaviour
{
    [Header("=== PENGATURAN LEBAR JALUR ===")]
    [Tooltip("Total lebar jalan setapak antara batas kiri dan batas kanan (meter)")]
    [Range(2.0f, 15.0f)]
    public float pathWidth = 4.2f;

    [Header("=== PREFAB & PEMBATAS ===")]
    [Tooltip("Prefab pagar kustom (opsional). Jika kosong, akan otomatis membangun pagar modular kayu mahoni Pagar_TrailA.")]
    public GameObject fencePrefab;

    [Tooltip("Apakah memunculkan model visual pagar di kiri dan kanan jalur?")]
    public bool spawnFences = true;

    [Tooltip("Apakah membuat BoxCollider solid di sisi kiri dan kanan jalan?")]
    public bool generateColliders = true;

    [Tooltip("Tinggi collider dinding pembatas (meter)")]
    [Range(1.0f, 6.0f)]
    public float colliderHeight = 2.0f;

    [Tooltip("Ketebalan collider pembatas (meter)")]
    [Range(0.2f, 1.5f)]
    public float colliderThickness = 0.4f;

    [Header("=== TERRAIN & COLLISION SAFETY ===")]
    [Tooltip("Otomatis menempelkan ketinggian waypoint & pagar ke permukaan Terrain")]
    public bool snapToTerrain = true;

    [Tooltip("Collider saling bertumpuk (overlap) di setiap belokan agar pemain meluncur halus tanpa tersangkut (Anti-Stuck)")]
    public bool continuousSlidingColliders = true;

    [Header("=== VISUAL GIZMO SCENE VIEW ===")]
    public bool showGizmos = true;
    public Color pathCenterColor = new Color(1.0f, 0.85f, 0.2f, 0.95f); // Kuning
    public Color leftBoundaryColor = new Color(0.2f, 0.8f, 1.0f, 0.9f);  // Biru Muda
    public Color rightBoundaryColor = new Color(1.0f, 0.3f, 0.3f, 0.9f); // Merah Muda
    public float waypointNodeRadius = 0.5f;

    [Header("=== KONTAINER HASIL GENERATE ===")]
    [SerializeField]
    public Transform leftBoundaryContainer;

    [SerializeField]
    public Transform rightBoundaryContainer;

    /// <summary>
    /// Mendapatkan daftar Transform Waypoint (seluruh child langsung selain container hasil generate).
    /// </summary>
    public List<Transform> GetWaypoints()
    {
        List<Transform> list = new List<Transform>();
        for (int i = 0; i < transform.childCount; i++)
        {
            Transform child = transform.GetChild(i);
            if (child == leftBoundaryContainer || child == rightBoundaryContainer)
                continue;
            if (child.name.StartsWith("Batas_") || child.name.StartsWith("Pagar_Hasil_"))
                continue;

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
    /// Menghasilkan dinding pembatas & pagar di sisi Kiri dan Kanan jalur.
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

        // 1. Hitung titik batas kiri & kanan untuk setiap node
        for (int i = 0; i < points.Count; i++)
        {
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

        // 2. Bangun ruas batas kiri
        BuildBoundarySegments(leftLine, leftBoundaryContainer, "Batas_Kiri");

        // 3. Bangun ruas batas kanan
        BuildBoundarySegments(rightLine, rightBoundaryContainer, "Batas_Kanan");

        Debug.Log($"[TrailWaypointPath] Sukses membangun pembatas jalur ({points.Count} waypoints, lebar jalan: {pathWidth}m)!");
    }

    private void BuildBoundarySegments(List<Vector3> nodes, Transform container, string prefix)
    {
        for (int i = 0; i < nodes.Count - 1; i++)
        {
            Vector3 p1 = nodes[i];
            Vector3 p2 = nodes[i + 1];

            Vector3 dir = p2 - p1;
            float dist = dir.magnitude;
            if (dist < 0.1f) continue;

            Vector3 mid = (p1 + p2) * 0.5f;
            Quaternion rot = Quaternion.LookRotation(dir);

            GameObject seg = new GameObject($"{prefix}_{i + 1}");
            seg.transform.SetParent(container, true);
            seg.transform.position = mid + new Vector3(0, colliderHeight * 0.5f, 0);
            seg.transform.rotation = rot;

            // BoxCollider anti-stuck dengan overlap
            if (generateColliders)
            {
                BoxCollider bc = seg.AddComponent<BoxCollider>();
                float lengthOverlap = continuousSlidingColliders ? (dist + 0.25f) : dist;
                bc.size = new Vector3(colliderThickness, colliderHeight, lengthOverlap);
                bc.center = Vector3.zero;
            }

            // Spawn Visual Pagar
            if (spawnFences)
            {
                if (fencePrefab != null)
                {
                    GameObject fObj = Instantiate(fencePrefab, mid, rot, seg.transform);
                    fObj.name = "Pagar_Model";
                }
                else
                {
                    CreateDefaultWoodenFence(seg.transform, dist);
                }
            }
        }
    }

    private void CreateDefaultWoodenFence(Transform parent, float length)
    {
        Material barkMat = GetDefaultBarkMaterial();

        // 2 Tiang Silinder
        CreateCylinderPost(parent, "Tiang_1", new Vector3(0, -colliderHeight * 0.5f + 0.55f, -length * 0.48f), barkMat);
        CreateCylinderPost(parent, "Tiang_2", new Vector3(0, -colliderHeight * 0.5f + 0.55f, length * 0.48f), barkMat);

        // 2 Palang Kayu Horizontal
        CreateCubeRail(parent, "Palang_Atas", new Vector3(0, -colliderHeight * 0.5f + 0.80f, 0), length, barkMat);
        CreateCubeRail(parent, "Palang_Bawah", new Vector3(0, -colliderHeight * 0.5f + 0.40f, 0), length, barkMat);
    }

    private void CreateCylinderPost(Transform parent, string name, Vector3 localPos, Material mat)
    {
        GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        post.name = name;
        post.transform.SetParent(parent, false);
        post.transform.localPosition = localPos;
        post.transform.localScale = new Vector3(0.13f, 0.55f, 0.13f);
        post.transform.localRotation = Quaternion.identity;

        Collider c = post.GetComponent<Collider>();
        if (c != null) DestroyImmediate(c);

        if (mat != null) post.GetComponent<Renderer>().sharedMaterial = mat;
    }

    private void CreateCubeRail(Transform parent, string name, Vector3 localPos, float length, Material mat)
    {
        GameObject rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
        rail.name = name;
        rail.transform.SetParent(parent, false);
        rail.transform.localPosition = localPos;
        rail.transform.localScale = new Vector3(0.08f, 0.12f, length);
        rail.transform.localRotation = Quaternion.identity;

        Collider c = rail.GetComponent<Collider>();
        if (c != null) DestroyImmediate(c);

        if (mat != null) rail.GetComponent<Renderer>().sharedMaterial = mat;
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
    /// Menghapus seluruh pagar & collider yang telah di-generate sebelumnya.
    /// </summary>
    public void ClearGeneratedBoundaries()
    {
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

    private float GetGroundY(Vector3 worldPos)
    {
        Terrain t = Terrain.activeTerrain;
        if (t != null)
        {
            return t.SampleHeight(worldPos) + t.transform.position.y;
        }
        return worldPos.y;
    }

    private void OnDrawGizmos()
    {
        if (!showGizmos) return;

        List<Transform> points = GetWaypoints();
        if (points.Count == 0) return;

        float halfWidth = pathWidth * 0.5f;

        // Gambar titik-titik Waypoint & garis tengah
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

        // Gambar garis batas Kiri & Kanan realtime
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

                // Garis Kiri (Biru)
                Gizmos.color = leftBoundaryColor;
                Gizmos.DrawLine(p1L, p2L);

                // Garis Kanan (Merah)
                Gizmos.color = rightBoundaryColor;
                Gizmos.DrawLine(p1R, p2R);

                // Garis Palang Lebar Jalan
                Gizmos.color = new Color(1, 1, 1, 0.35f);
                Gizmos.DrawLine(p1L, p1R);
                if (i == points.Count - 2)
                {
                    Gizmos.DrawLine(p2L, p2R);
                }
            }
        }
    }
}
