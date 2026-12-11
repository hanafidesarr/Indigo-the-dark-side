#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Otomatis membuat material Built-in RP (Standard matte retro) untuk seluruh 79 karakter di
/// Assets/CUSTOM/Character Global/Characters_PSX_Library/, mengompres tekstur 512px Point,
/// me-remap material langsung ke tiap FBX, serta mengaktifkan Humanoid Rig + MeshCompression High.
/// Idempoten: berjalan sekali dan tidak menambah menu baru di Unity Editor.
/// </summary>
[InitializeOnLoad]
public static class PSXCharacterLibraryMaterialSetup
{
    private const string RootDir = "Assets/CUSTOM/Character Global/Characters_PSX_Library";
    private const string ModelsDir = RootDir + "/Models";
    private const string TexturesDir = RootDir + "/Textures";
    private const string MaterialsDir = RootDir + "/Materials";
    private const string DoneMarkerPath = MaterialsDir + "/.psx_materials_applied_v1";

    static PSXCharacterLibraryMaterialSetup()
    {
        EditorApplication.delayCall += RunOnceIfNeeded;
    }

    private static void RunOnceIfNeeded()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isUpdating)
            return;

        if (!AssetDatabase.IsValidFolder(RootDir) || !AssetDatabase.IsValidFolder(ModelsDir))
            return;

        if (File.Exists(DoneMarkerPath))
            return;

        if (!AssetDatabase.IsValidFolder(MaterialsDir))
            AssetDatabase.CreateFolder(RootDir, "Materials");

        // 1. Kumpulkan & optimalkan seluruh tekstur JPG di Textures/
        string[] texGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { TexturesDir });
        if (texGuids.Length == 0)
        {
            AssetDatabase.Refresh();
            texGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { TexturesDir });
            if (texGuids.Length == 0) return;
        }

        Dictionary<string, Material> matByKey = new Dictionary<string, Material>();
        Shader standardShader = Shader.Find("Standard");

        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (string guid in texGuids)
            {
                string texPath = AssetDatabase.GUIDToAssetPath(guid);
                TextureImporter ti = AssetImporter.GetAtPath(texPath) as TextureImporter;
                if (ti != null)
                {
                    bool dirty = false;
                    if (ti.maxTextureSize > 512) { ti.maxTextureSize = 512; dirty = true; }
                    if (!ti.crunchedCompression) { ti.crunchedCompression = true; dirty = true; }
                    if (ti.compressionQuality != 65) { ti.compressionQuality = 65; dirty = true; }
                    if (ti.filterMode != FilterMode.Point) { ti.filterMode = FilterMode.Point; dirty = true; }
                    if (dirty) ti.SaveAndReimport();
                }
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }

        // 2. Buat Material Built-in RP untuk tiap tekstur
        foreach (string guid in texGuids)
        {
            string texPath = AssetDatabase.GUIDToAssetPath(guid);
            string baseName = Path.GetFileNameWithoutExtension(texPath);
            string matPath = $"{MaterialsDir}/M_{baseName}.mat";

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);

            if (mat == null)
            {
                mat = new Material(standardShader);
                mat.SetFloat("_Glossiness", 0.10f);
                mat.SetFloat("_Metallic", 0.0f);
                if (tex != null) mat.mainTexture = tex;
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (tex != null && mat.mainTexture == null)
            {
                mat.mainTexture = tex;
                EditorUtility.SetDirty(mat);
            }

            matByKey[baseName.ToLowerInvariant()] = mat;
        }
        AssetDatabase.SaveAssets();

        // 3. Remap material + set Humanoid Rig + kompresi mobile pada seluruh 79 FBX
        string[] modelGuids = AssetDatabase.FindAssets("t:Model", new[] { ModelsDir });
        int remappedCount = 0;

        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (string guid in modelGuids)
            {
                string fbxPath = AssetDatabase.GUIDToAssetPath(guid);
                if (!fbxPath.ToLowerInvariant().EndsWith(".fbx")) continue;

                string baseName = Path.GetFileNameWithoutExtension(fbxPath);
                string key = baseName.ToLowerInvariant();

                Material targetMat = null;
                if (!matByKey.TryGetValue(key, out targetMat))
                {
                    // Fallback untuk 2 karakter tanpa tekstur khusus (Character_33_Female & Character_Female_01)
                    if (key == "character_33_female") matByKey.TryGetValue("character_32_female", out targetMat);
                    else if (key == "character_female_01") matByKey.TryGetValue("character_female_02", out targetMat);
                }

                ModelImporter mi = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
                if (mi == null) continue;

                mi.meshCompression = ModelImporterMeshCompression.High;
                mi.importCameras = false;
                mi.importLights = false;
                mi.isReadable = false;
                mi.animationType = ModelImporterAnimationType.Human;
                mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                mi.materialLocation = ModelImporterMaterialLocation.InPrefab;

                if (targetMat != null)
                {
                    Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
                    bool mappedAny = false;
                    foreach (Object sub in subAssets)
                    {
                        if (sub is Material subMat)
                        {
                            mi.AddRemap(new AssetImporter.SourceAssetIdentifier(subMat), targetMat);
                            mappedAny = true;
                        }
                    }
                    if (!mappedAny)
                    {
                        mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), baseName), targetMat);
                    }
                    remappedCount++;
                }

                mi.SaveAndReimport();
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }

        File.WriteAllText(DoneMarkerPath, $"Applied {matByKey.Count} materials to {remappedCount} PSX FBX models.");
        AssetDatabase.SaveAssets();
        Debug.Log($"[PSXLibraryMaterials] Berhasil membuat {matByKey.Count} material Built-in RP & memasangnya ke {remappedCount} karakter PSX (+ Humanoid Rig & MeshCompression High)!");
    }
}
#endif
