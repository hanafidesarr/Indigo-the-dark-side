#if UNITY_EDITOR
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Membangun aset Grass Ringan (Tex_Grass_Ringan.png, M_Grass_Ringan.mat, Mesh_Grass_Ringan.asset, Detail_Grass_Ringan.prefab)
/// 100% secara native menggunakan Unity C# API (mencegah crash serializer C++ saat Build AssetBundle).
/// TIDAK otomatis berjalan saat startup ([InitializeOnLoad] dihapus) dan TIDAK otomatis menambahkan Detail Mesh atau Grass Texture ke Terrain.
/// </summary>
public static class LightweightGrassDetailBuilder
{
    public const string GrassTexPath = "Assets/CUSTOM/Texture/TerrainDetails/Tex_Grass_Ringan.png";
    public const string GrassMatPath = "Assets/CUSTOM/Material/TerrainDetails/M_Grass_Ringan.mat";
    public const string GrassMeshPath = "Assets/CUSTOM/Mesh/Mesh_Grass_Ringan.asset";
    public const string GrassPrefabPath = "Assets/CUSTOM/prefab/TerrainDetails/Detail_Grass_Ringan.prefab";

    [MenuItem("Horror Tools/Terrain/Rebuild Aset Grass Ringan (Native Anti-Crash)", priority = 2)]
    public static void MenuRebuildGrassAssetsOnly()
    {
        BuildNativeGrassAssetsOnly();
        SanitizeAllTerrainsForAssetBundleBuild();
        EnsureActiveTerrainBrushableSettings();
        EditorUtility.DisplayDialog(
            "Aset Grass Ringan Siap!",
            "Aset Grass Ringan telah dibuat secara native 100% kompatibel dengan Unity 6 & AssetBundle Browser:\n\n" +
            "• Prefab Detail Mesh: Assets/CUSTOM/prefab/TerrainDetails/Detail_Grass_Ringan.prefab\n" +
            "• Grass Texture 2D: Assets/CUSTOM/Texture/TerrainDetails/Tex_Grass_Ringan.png\n\n" +
            "Silakan tambahkan secara manual di Terrain -> Paint Details -> Edit Details.",
            "OK");
    }

    /// <summary>
    /// Membersihkan referensi prototype yang null/rusak pada seluruh TerrainData sebelum Build AssetBundle
    /// (tanpa pernah menambah prototype baru). Mencegah crash C++ TerrainData serializer saat BuildAssetBundles.
    /// </summary>
    public static void SanitizeAllTerrainsForAssetBundleBuild()
    {
        string[] guids = AssetDatabase.FindAssets("t:TerrainData");
        bool anySaved = false;
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(path) || !path.StartsWith("Assets/")) continue;
            TerrainData td = AssetDatabase.LoadAssetAtPath<TerrainData>(path);
            if (td == null) continue;

            bool modified = false;

            if (td.detailPrototypes != null && td.detailPrototypes.Length > 0)
            {
                List<DetailPrototype> validDetails = new List<DetailPrototype>();
                foreach (var dp in td.detailPrototypes)
                {
                    if (dp == null) { modified = true; continue; }

                    if (dp.usePrototypeMesh)
                    {
                        if (dp.prototype == null) { modified = true; continue; }
                        MeshFilter mf = dp.prototype.GetComponent<MeshFilter>();
                        MeshRenderer mr = dp.prototype.GetComponent<MeshRenderer>();
                        if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable ||
                            mf.sharedMesh.vertexCount == 0 || mf.sharedMesh.subMeshCount == 0 ||
                            mr == null || mr.sharedMaterial == null)
                        {
                            modified = true;
                            continue;
                        }

                        if (mr.sharedMaterials != null && mr.sharedMaterials.Length != 1)
                        {
                            mr.sharedMaterials = new Material[] { mr.sharedMaterial };
                            EditorUtility.SetDirty(dp.prototype);
                            modified = true;
                        }

                        if (dp.renderMode == DetailRenderMode.GrassBillboard)
                        {
                            dp.renderMode = DetailRenderMode.VertexLit;
                            modified = true;
                        }

                        if (dp.useInstancing && dp.renderMode != DetailRenderMode.VertexLit)
                        {
                            dp.renderMode = DetailRenderMode.VertexLit;
                            modified = true;
                        }

                        if (!dp.useInstancing)
                        {
                            bool hasLod = dp.prototype.GetComponent<LODGroup>() != null;
                            Vector2[] uvs = mf.sharedMesh.uv;
                            bool hasUv = uvs != null && uvs.Length > 0;
                            bool hasMainTex = mr.sharedMaterial.HasProperty("_MainTex") && mr.sharedMaterial.mainTexture != null;
                            if (hasLod || !hasUv || !hasMainTex)
                            {
                                dp.useInstancing = true;
                                dp.renderMode = DetailRenderMode.VertexLit;
                                modified = true;
                            }
                        }
                    }
                    else
                    {
                        if (dp.prototypeTexture == null) { modified = true; continue; }
                        if (dp.useInstancing)
                        {
                            dp.useInstancing = false;
                            modified = true;
                        }
                        if (dp.renderMode == DetailRenderMode.VertexLit)
                        {
                            dp.renderMode = DetailRenderMode.Grass;
                            modified = true;
                        }
                    }

                    validDetails.Add(dp);
                }
                if (modified)
                {
                    td.detailPrototypes = validDetails.ToArray();
                }
                td.RefreshPrototypes();
            }

            if (td.treePrototypes != null && td.treePrototypes.Length > 0)
            {
                List<TreePrototype> validTrees = new List<TreePrototype>();
                bool treeMod = false;
                foreach (var tp in td.treePrototypes)
                {
                    if (tp == null || tp.prefab == null) { treeMod = true; continue; }
                    validTrees.Add(tp);
                }
                if (treeMod)
                {
                    td.treePrototypes = validTrees.ToArray();
                    td.RefreshPrototypes();
                    modified = true;
                }
            }

            if (modified)
            {
                EditorUtility.SetDirty(td);
                anySaved = true;
                Debug.Log($"[LightweightGrassDetailBuilder] Membersihkan prototype null/invalid pada {path} untuk mencegah crash AssetBundle.");
            }
        }
        if (anySaved)
        {
            AssetDatabase.SaveAssets();
        }
    }

    public static void BuildNativeGrassAssetsOnly()
    {
        Texture2D grassTex = EnsureGrassTextureSettings();
        Mesh grassMesh = BuildNativeGrassMultiTuftMesh();
        Material grassMat = BuildNativeGrassMaterial(grassTex);
        BuildNativeGrassPrefab(grassMesh, grassMat);
        AssetDatabase.SaveAssets();
        Debug.Log("[LightweightGrassDetailBuilder] Aset native Detail_Grass_Ringan.prefab & Mesh_Grass_Ringan.asset berhasil dibuat.");
    }

    public static void EnsureActiveTerrainBrushableSettings()
    {
        Terrain[] sceneTerrains = Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var t in sceneTerrains)
        {
            if (t == null || t.name.Contains("Dummy")) continue;
            t.drawTreesAndFoliage = true;
            t.detailObjectDistance = 150f;
            t.detailObjectDensity = 1.0f;
            if (t.terrainData != null && t.terrainData.detailResolution < 512)
            {
                int oldRes = t.terrainData.detailResolution;
                int protoCount = t.terrainData.detailPrototypes != null ? t.terrainData.detailPrototypes.Length : 0;
                List<int[,]> oldLayers = new List<int[,]>();
                if (oldRes > 0)
                {
                    for (int i = 0; i < protoCount; i++)
                        oldLayers.Add(t.terrainData.GetDetailLayer(0, 0, oldRes, oldRes, i));
                }
                int newRes = 512;
                t.terrainData.SetDetailResolution(newRes, 16);
                if (oldRes > 0 && oldLayers.Count > 0)
                {
                    for (int i = 0; i < oldLayers.Count; i++)
                    {
                        int[,] oldMap = oldLayers[i];
                        int[,] newMap = new int[newRes, newRes];
                        for (int y = 0; y < newRes; y++)
                        {
                            int oy = Mathf.Clamp((y * oldRes) / newRes, 0, oldRes - 1);
                            for (int x = 0; x < newRes; x++)
                            {
                                int ox = Mathf.Clamp((x * oldRes) / newRes, 0, oldRes - 1);
                                newMap[y, x] = oldMap[oy, ox];
                            }
                        }
                        t.terrainData.SetDetailLayer(0, 0, i, newMap);
                    }
                }
                EditorUtility.SetDirty(t.terrainData);
            }
            t.Flush();
            EditorUtility.SetDirty(t);
        }
    }

    private static Texture2D EnsureGrassTextureSettings()
    {
        TextureImporter ti = AssetImporter.GetAtPath(GrassTexPath) as TextureImporter;
        if (ti != null)
        {
            bool dirty = false;
            if (!ti.isReadable) { ti.isReadable = true; dirty = true; }
            if (!ti.alphaIsTransparency) { ti.alphaIsTransparency = true; dirty = true; }
            if (ti.wrapMode != TextureWrapMode.Clamp) { ti.wrapMode = TextureWrapMode.Clamp; dirty = true; }
            if (ti.maxTextureSize != 256) { ti.maxTextureSize = 256; dirty = true; }
            if (dirty)
            {
                ti.SaveAndReimport();
            }
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(GrassTexPath);
    }

    private static Mesh BuildNativeGrassMultiTuftMesh()
    {
        Mesh m = AssetDatabase.LoadAssetAtPath<Mesh>(GrassMeshPath);
        bool isNew = false;
        if (m == null)
        {
            m = new Mesh();
            m.name = "Mesh_Grass_Ringan";
            isNew = true;
        }
        else
        {
            m.Clear();
        }

        Vector3[] tuftOffsets = new Vector3[]
        {
            new Vector3( 0.00f, 0f,  0.00f),
            new Vector3( 0.22f, 0f,  0.14f),
            new Vector3(-0.21f, 0f,  0.16f),
            new Vector3( 0.18f, 0f, -0.22f),
            new Vector3(-0.19f, 0f, -0.20f),
            new Vector3( 0.42f, 0f, -0.04f),
            new Vector3(-0.40f, 0f,  0.03f),
            new Vector3( 0.03f, 0f,  0.38f),
            new Vector3(-0.02f, 0f, -0.40f)
        };
        float[] tuftScales = new float[] { 1.05f, 0.95f, 0.92f, 0.96f, 0.90f, 0.86f, 0.88f, 0.90f, 0.85f };
        float[] baseAngles = new float[] { 0f, 0.45f, 0.95f, 1.45f, 1.95f, 2.35f, 2.75f, 0.25f, 1.15f };

        List<Vector3> verts = new List<Vector3>(72);
        List<Vector3> norms = new List<Vector3>(72);
        List<Vector2> uvs = new List<Vector2>(72);
        List<Color> cols = new List<Color>(72);
        List<int> tris = new List<int>(216);

        for (int t = 0; t < tuftOffsets.Length; t++)
        {
            Vector3 center = tuftOffsets[t];
            float sc = tuftScales[t];
            float halfWBot = 0.48f * sc;
            float halfWTop = 0.58f * sc;
            float height = 0.88f * sc;

            for (int p = 0; p < 2; p++)
            {
                float a = baseAngles[t] + p * (Mathf.PI * 0.5f);
                float ca = Mathf.Cos(a);
                float sa = Mathf.Sin(a);
                float tiltX = -sa * 0.10f * sc;
                float tiltZ = ca * 0.10f * sc;

                Vector3 vBL = center + new Vector3(-ca * halfWBot, 0f, -sa * halfWBot);
                Vector3 vBR = center + new Vector3( ca * halfWBot, 0f,  sa * halfWBot);
                Vector3 vTL = center + new Vector3(-ca * halfWTop + tiltX, height, -sa * halfWTop + tiltZ);
                Vector3 vTR = center + new Vector3( ca * halfWTop + tiltX, height,  sa * halfWTop + tiltZ);

                Vector3 faceNorm = new Vector3(-sa, 0.35f, ca).normalized;
                Vector3 normBL = Vector3.Normalize(new Vector3(-ca * 0.6f, 0.5f, -sa * 0.6f) + faceNorm * 0.5f);
                Vector3 normBR = Vector3.Normalize(new Vector3( ca * 0.6f, 0.5f,  sa * 0.6f) + faceNorm * 0.5f);
                Vector3 normTL = Vector3.Normalize(new Vector3(-ca * 0.4f, 0.7f, -sa * 0.4f) + faceNorm * 0.6f);
                Vector3 normTR = Vector3.Normalize(new Vector3( ca * 0.4f, 0.7f,  sa * 0.4f) + faceNorm * 0.6f);

                int baseIdx = verts.Count;
                verts.Add(vBL);
                verts.Add(vBR);
                verts.Add(vTL);
                verts.Add(vTR);

                norms.Add(normBL);
                norms.Add(normBR);
                norms.Add(normTL);
                norms.Add(normTR);

                uvs.Add(new Vector2(0f, 0f));
                uvs.Add(new Vector2(1f, 0f));
                uvs.Add(new Vector2(0f, 1f));
                uvs.Add(new Vector2(1f, 1f));

                cols.Add(new Color(0f, 0f, 0f, 0f));
                cols.Add(new Color(0f, 0f, 0f, 0f));
                cols.Add(new Color(1f, 1f, 1f, 1f));
                cols.Add(new Color(1f, 1f, 1f, 1f));

                tris.Add(baseIdx + 0); tris.Add(baseIdx + 2); tris.Add(baseIdx + 1);
                tris.Add(baseIdx + 1); tris.Add(baseIdx + 2); tris.Add(baseIdx + 3);
                tris.Add(baseIdx + 0); tris.Add(baseIdx + 1); tris.Add(baseIdx + 2);
                tris.Add(baseIdx + 1); tris.Add(baseIdx + 3); tris.Add(baseIdx + 2);
            }
        }

        m.SetVertices(verts);
        m.SetNormals(norms);
        m.SetUVs(0, uvs);
        m.SetTriangles(tris, 0);
        m.RecalculateBounds();
        m.RecalculateTangents();

        if (isNew)
        {
            AssetDatabase.CreateAsset(m, GrassMeshPath);
        }
        else
        {
            EditorUtility.SetDirty(m);
        }
        return m;
    }

    private static Material BuildNativeGrassMaterial(Texture2D grassTex)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(GrassMatPath);
        Shader stdShader = Shader.Find("Standard") ?? Shader.Find("Legacy Shaders/Transparent/Cutout/Diffuse");
        bool isNew = false;

        if (mat == null)
        {
            mat = new Material(stdShader);
            mat.name = "M_Grass_Ringan";
            isNew = true;
        }
        else if (stdShader != null && mat.shader != stdShader)
        {
            mat.shader = stdShader;
        }

        mat.SetFloat("_Mode", 1f);
        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
        mat.SetInt("_ZWrite", 1);
        mat.EnableKeyword("_ALPHATEST_ON");
        mat.DisableKeyword("_ALPHABLEND_ON");
        mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;

        mat.SetTexture("_MainTex", grassTex);
        Texture2D normalTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/CUSTOM/Texture/TerrainDetails/Tex_Grass_Ringan_Normal.png");
        if (normalTex != null)
        {
            mat.SetTexture("_BumpMap", normalTex);
            mat.SetFloat("_BumpScale", 1.2f);
            mat.EnableKeyword("_NORMALMAP");
        }

        mat.SetColor("_Color", Color.white);
        mat.SetFloat("_Cutoff", 0.32f);
        mat.SetFloat("_Glossiness", 0.28f);
        mat.SetFloat("_Metallic", 0f);
        mat.SetFloat("_SpecularHighlights", 1f);
        mat.SetFloat("_GlossyReflections", 1f);
        mat.DisableKeyword("_SPECULARHIGHLIGHTS_OFF");
        mat.DisableKeyword("_GLOSSYREFLECTIONS_OFF");

        mat.DisableKeyword("_EMISSION");
        mat.SetTexture("_EmissionMap", null);
        mat.SetColor("_EmissionColor", Color.black);
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;

        mat.enableInstancing = true;

        if (isNew)
        {
            AssetDatabase.CreateAsset(mat, GrassMatPath);
        }
        else
        {
            EditorUtility.SetDirty(mat);
        }
        return mat;
    }

    private static GameObject BuildNativeGrassPrefab(Mesh grassMesh, Material grassMat)
    {
        GameObject temp = new GameObject("Detail_Grass_Ringan");
        temp.transform.localScale = Vector3.one;

        MeshFilter mf = temp.AddComponent<MeshFilter>();
        mf.sharedMesh = grassMesh;

        MeshRenderer mr = temp.AddComponent<MeshRenderer>();
        mr.sharedMaterial = grassMat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
        mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        mr.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temp, GrassPrefabPath);
        Object.DestroyImmediate(temp);
        return prefab;
    }
}
#endif
