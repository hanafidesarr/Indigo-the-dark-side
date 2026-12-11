#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Otomatis mengoptimalkan import YoungMarceline_Horror (kompresi mesh, animasi, tekstur mobile),
/// menyiapkan material Built-in RP + AnimatorController dari Animations/Pose.FBX,
/// dan mengganti objek "Ghost girl" di scene Karthulia tanpa menambah menu baru.
/// </summary>
[InitializeOnLoad]
public static class KarthuliaReplaceGhostGirlAutoSetup
{
    private const string BaseDir = "Assets/CUSTOM/Scenes/Karthulia/Character/YoungMarceline_Horror";
    private const string ModelPath = BaseDir + "/YMr.FBX";
    private const string AnimPath = BaseDir + "/Animations/Pose.FBX";
    private const string TexDir = BaseDir + "/Textures";
    private const string MatDir = BaseDir + "/Materials";
    private const string ControllerPath = BaseDir + "/YoungMarceline_Horror.controller";
    private const string CleanAnimPath = BaseDir + "/Animations/YoungMarceline_IdlePose.anim";
    private const string MarkerChildName = "__YMr_Replaced_Marker";

    static KarthuliaReplaceGhostGirlAutoSetup()
    {
        EditorApplication.delayCall += TryReplaceGhostGirl;
    }

    private static void TryReplaceGhostGirl()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isUpdating)
            return;

        Scene activeScene = SceneManager.GetActiveScene();
        if (!activeScene.IsValid() || !activeScene.name.Contains("Karthulia"))
            return;

        GameObject oldGhost = FindGameObjectIncludingInactive(activeScene, "Ghost girl");
        if (oldGhost == null)
            return;

        // Pastikan aset sudah terdeteksi Unity
        if (AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath) == null)
        {
            AssetDatabase.Refresh();
            if (AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath) == null)
            {
                Debug.LogWarning("[ReplaceGhostGirl] Menunggu Unity meng-import YoungMarceline_Horror/YMr.FBX.");
                return;
            }
        }

        // Jika sudah pernah diganti, pastikan clip animasi bersih (tanpa root position override) sudah terpasang
        if (oldGhost.transform.Find(MarkerChildName) != null)
        {
            if (AssetDatabase.LoadAssetAtPath<AnimationClip>(CleanAnimPath) == null)
            {
                Avatar av = OptimizeModelAndGetAvatar();
                AnimationClip rawClip = OptimizeAnimationAndGetClip(av);
                AnimationClip cleanClip = CreateRootLockedAnimClip(rawClip);
                GetOrCreateAnimatorController(cleanClip);
                Animator existingAnim = oldGhost.GetComponent<Animator>();
                if (existingAnim != null)
                {
                    existingAnim.applyRootMotion = false;
                    EditorUtility.SetDirty(existingAnim);
                }
                Debug.Log("[ReplaceGhostGirl] Animasi YoungMarceline_IdlePose.anim diperbarui (root position dikunci agar posisi tidak bergeser saat Play)!");
            }
            return;
        }

        // 1. Optimasi Importer (Hemat Storage & RAM Mobile 3GB)
        OptimizeTextures();
        Avatar sourceAvatar = OptimizeModelAndGetAvatar();
        AnimationClip rawPoseClip = OptimizeAnimationAndGetClip(sourceAvatar);
        AnimationClip poseClip = CreateRootLockedAnimClip(rawPoseClip);

        // 2. Siapkan Material Built-in RP (Anti Pink)
        Material matHead = GetOrCreateMaterial("M_YMr_Head.mat", $"{TexDir}/YMr-Head-Horror.jpg");
        Material matBody = GetOrCreateMaterial("M_YMr_Body.mat", $"{TexDir}/YMr-Body-Horror.jpg");
        Material matHambo = GetOrCreateMaterial("M_YMr_Hambo.mat", $"{TexDir}/Hmb-Horror.jpg");

        // 3. Buat AnimatorController dengan animasi Pose.FBX (Looping)
        AnimatorController controller = GetOrCreateAnimatorController(poseClip);

        // 4. Simpan transform & properti asli "Ghost girl"
        Transform oldParent = oldGhost.transform.parent;
        Vector3 oldPos = oldGhost.transform.position;
        Quaternion oldRot = oldGhost.transform.rotation;
        int oldSiblingIndex = oldGhost.transform.GetSiblingIndex();
        bool oldActive = oldGhost.activeSelf;
        string oldTag = oldGhost.tag;
        int oldLayer = oldGhost.layer;

        // 5. Instantiate Young Marceline (Horror)
        GameObject modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        GameObject newGhost = (GameObject)PrefabUtility.InstantiatePrefab(modelPrefab);
        if (newGhost == null) newGhost = Object.Instantiate(modelPrefab);

        newGhost.name = "Ghost girl";
        newGhost.transform.SetParent(oldParent, true);
        newGhost.transform.SetSiblingIndex(oldSiblingIndex);
        newGhost.transform.position = oldPos;
        newGhost.transform.rotation = oldRot;
        newGhost.tag = oldTag;
        SetLayerRecursive(newGhost, oldLayer);

        // Normalisasi tinggi karakter menjadi ~1.35m (proporsi hantu anak perempuan) & grounding di Y asli
        if (TryGetBounds(newGhost, out Bounds b) && b.size.y > 0.001f)
        {
            float targetHeight = 1.35f;
            float scaleFactor = targetHeight / b.size.y;
            newGhost.transform.localScale *= scaleFactor;

            if (TryGetBounds(newGhost, out Bounds scaledBounds))
            {
                float bottomOffset = newGhost.transform.position.y - scaledBounds.min.y;
                newGhost.transform.position = new Vector3(oldPos.x, oldPos.y + bottomOffset, oldPos.z);
            }
        }

        // Pasang 3 Material Built-in RP ke Renderer
        ApplyMaterials(newGhost, matHead, matBody, matHambo);

        // Pasang Animator + Controller + Avatar
        Animator anim = newGhost.GetComponent<Animator>();
        if (anim == null) anim = newGhost.AddComponent<Animator>();
        anim.runtimeAnimatorController = controller;
        if (sourceAvatar != null) anim.avatar = sourceAvatar;
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

        // Marker idempoten
        GameObject marker = new GameObject(MarkerChildName);
        marker.transform.SetParent(newGhost.transform, false);

        // Pertahankan status aktif asli
        newGhost.SetActive(oldActive);

        // Hapus objek Ghost girl lama
        Object.DestroyImmediate(oldGhost);

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Debug.Log($"[ReplaceGhostGirl] Berhasil mengganti 'Ghost girl' menjadi Young Marceline (Horror) di {oldPos} + Animator ({(poseClip != null ? poseClip.name : "no clip")})!");
    }

    private static void OptimizeTextures()
    {
        string[] texFiles = { $"{TexDir}/YMr-Head-Horror.jpg", $"{TexDir}/YMr-Body-Horror.jpg", $"{TexDir}/Hmb-Horror.jpg" };
        foreach (string path in texFiles)
        {
            TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) continue;

            bool dirty = false;
            if (ti.maxTextureSize > 512) { ti.maxTextureSize = 512; dirty = true; }
            if (!ti.crunchedCompression) { ti.crunchedCompression = true; dirty = true; }
            if (ti.compressionQuality != 65) { ti.compressionQuality = 65; dirty = true; }
            if (!ti.mipmapEnabled) { ti.mipmapEnabled = true; dirty = true; }

            if (dirty) ti.SaveAndReimport();
        }
    }

    private static Avatar OptimizeModelAndGetAvatar()
    {
        ModelImporter mi = AssetImporter.GetAtPath(ModelPath) as ModelImporter;
        if (mi != null)
        {
            bool dirty = false;
            if (mi.meshCompression != ModelImporterMeshCompression.High) { mi.meshCompression = ModelImporterMeshCompression.High; dirty = true; }
            if (mi.importCameras) { mi.importCameras = false; dirty = true; }
            if (mi.importLights) { mi.importLights = false; dirty = true; }
            if (mi.isReadable) { mi.isReadable = false; dirty = true; }
            if (mi.animationType != ModelImporterAnimationType.Generic) { mi.animationType = ModelImporterAnimationType.Generic; dirty = true; }
            if (mi.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel) { mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel; dirty = true; }

            if (dirty) mi.SaveAndReimport();
        }

        foreach (Object sub in AssetDatabase.LoadAllAssetsAtPath(ModelPath))
        {
            if (sub is Avatar av) return av;
        }
        return null;
    }

    private static AnimationClip OptimizeAnimationAndGetClip(Avatar sourceAvatar)
    {
        ModelImporter mi = AssetImporter.GetAtPath(AnimPath) as ModelImporter;
        if (mi != null)
        {
            bool dirty = false;
            if (mi.meshCompression != ModelImporterMeshCompression.High) { mi.meshCompression = ModelImporterMeshCompression.High; dirty = true; }
            if (mi.animationCompression != ModelImporterAnimationCompression.Optimal) { mi.animationCompression = ModelImporterAnimationCompression.Optimal; dirty = true; }
            if (mi.importCameras) { mi.importCameras = false; dirty = true; }
            if (mi.importLights) { mi.importLights = false; dirty = true; }
            if (mi.animationType != ModelImporterAnimationType.Generic) { mi.animationType = ModelImporterAnimationType.Generic; dirty = true; }

            if (sourceAvatar != null && mi.sourceAvatar != sourceAvatar)
            {
                mi.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                mi.sourceAvatar = sourceAvatar;
                dirty = true;
            }

            ModelImporterClipAnimation[] clips = mi.clipAnimations;
            if (clips == null || clips.Length == 0)
                clips = mi.defaultClipAnimations;

            if (clips != null && clips.Length > 0)
            {
                for (int i = 0; i < clips.Length; i++)
                {
                    if (!clips[i].loopTime || !clips[i].lockRootPositionXZ || !clips[i].lockRootHeightY || !clips[i].lockRootRotation)
                    {
                        clips[i].loopTime = true;
                        clips[i].lockRootPositionXZ = true;
                        clips[i].lockRootHeightY = true;
                        clips[i].lockRootRotation = true;
                        clips[i].keepOriginalPositionXZ = true;
                        clips[i].keepOriginalPositionY = true;
                        clips[i].keepOriginalOrientation = true;
                        dirty = true;
                    }
                }
                mi.clipAnimations = clips;
            }

            if (dirty) mi.SaveAndReimport();
        }

        foreach (Object sub in AssetDatabase.LoadAllAssetsAtPath(AnimPath))
        {
            if (sub is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                return clip;
        }
        return null;
    }

    /// <summary>
    /// Membuat salinan AnimationClip yang menghapus curve m_LocalPosition, m_LocalRotation,
    /// dan m_LocalScale pada root (path == "") serta menormalkan offset posisi bone root pertama
    /// agar posisi Ghost girl tidak berpindah saat masuk Play Mode.
    /// </summary>
    private static AnimationClip CreateRootLockedAnimClip(AnimationClip sourceClip)
    {
        if (sourceClip == null) return null;

        AnimationClip cleanClip = Object.Instantiate(sourceClip);
        cleanClip.name = "YoungMarceline_IdlePose";

        // Hapus curve posisi/rotasi/skala pada root object (path kosong)
        // dan normalkan offset XZ pada bone/armature level pertama agar tidak melompat menjauh saat Play
        EditorCurveBinding[] bindings = AnimationUtility.GetCurveBindings(cleanClip);
        foreach (EditorCurveBinding binding in bindings)
        {
            if (string.IsNullOrEmpty(binding.path) &&
                (binding.propertyName.StartsWith("m_LocalPosition") ||
                 binding.propertyName.StartsWith("m_LocalRotation") ||
                 binding.propertyName.StartsWith("m_LocalScale") ||
                 binding.propertyName.StartsWith("localEulerAngles")))
            {
                AnimationUtility.SetEditorCurve(cleanClip, binding, null);
            }
            else if (!binding.path.Contains("/") &&
                (binding.propertyName == "m_LocalPosition.x" || binding.propertyName == "m_LocalPosition.z"))
            {
                AnimationCurve curve = AnimationUtility.GetEditorCurve(cleanClip, binding);
                if (curve != null && curve.length > 0)
                {
                    float offset = curve.keys[0].value;
                    if (Mathf.Abs(offset) > 0.01f)
                    {
                        Keyframe[] keys = curve.keys;
                        for (int k = 0; k < keys.Length; k++)
                            keys[k].value -= offset;
                        curve.keys = keys;
                        AnimationUtility.SetEditorCurve(cleanClip, binding, curve);
                    }
                }
            }
        }

        // Pastikan Loop Time aktif pada clip salinan
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(cleanClip);
        settings.loopTime = true;
        settings.keepOriginalPositionXZ = true;
        settings.keepOriginalPositionY = true;
        settings.keepOriginalOrientation = true;
        AnimationUtility.SetAnimationClipSettings(cleanClip, settings);

        AnimationClip existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(CleanAnimPath);
        if (existing != null)
        {
            EditorUtility.CopySerialized(cleanClip, existing);
            EditorUtility.SetDirty(existing);
            AssetDatabase.SaveAssets();
            return existing;
        }

        AssetDatabase.CreateAsset(cleanClip, CleanAnimPath);
        AssetDatabase.SaveAssets();
        return cleanClip;
    }

    private static Material GetOrCreateMaterial(string fileName, string texPath)
    {
        if (!AssetDatabase.IsValidFolder(MatDir))
            AssetDatabase.CreateFolder(BaseDir, "Materials");

        string matPath = $"{MatDir}/{fileName}";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);

        if (mat == null)
        {
            mat = new Material(Shader.Find("Standard"));
            mat.SetFloat("_Glossiness", 0.15f);
            mat.SetFloat("_Metallic", 0.0f);
            if (tex != null) mat.mainTexture = tex;
            AssetDatabase.CreateAsset(mat, matPath);
        }
        else if (tex != null && mat.mainTexture == null)
        {
            mat.mainTexture = tex;
            EditorUtility.SetDirty(mat);
        }

        return mat;
    }

    private static AnimatorController GetOrCreateAnimatorController(AnimationClip clip)
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null)
        {
            controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        }

        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        if (clip != null)
        {
            AnimatorState state = null;
            foreach (ChildAnimatorState cs in sm.states)
            {
                if (cs.state.name == "Idle_Pose")
                {
                    state = cs.state;
                    break;
                }
            }
            if (state == null)
            {
                state = sm.AddState("Idle_Pose");
                sm.defaultState = state;
            }
            state.motion = clip;
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
        }

        return controller;
    }

    private static void ApplyMaterials(GameObject root, Material matHead, Material matBody, Material matHambo)
    {
        foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
        {
            Material[] mats = r.sharedMaterials;
            string rName = r.name.ToLowerInvariant();

            for (int i = 0; i < mats.Length; i++)
            {
                string mName = mats[i] != null ? mats[i].name.ToLowerInvariant() : "";
                string combined = rName + " " + mName;

                if (combined.Contains("hmb") || combined.Contains("hambo") || combined.Contains("doll") || combined.Contains("plush"))
                    mats[i] = matHambo;
                else if (combined.Contains("head") || combined.Contains("face") || combined.Contains("hair"))
                    mats[i] = matHead;
                else
                    mats[i] = matBody;
            }
            r.sharedMaterials = mats;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
    }

    private static GameObject FindGameObjectIncludingInactive(Scene scene, string targetName)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == targetName) return root;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == targetName) return t.gameObject;
            }
        }
        return null;
    }

    private static bool TryGetBounds(GameObject go, out Bounds bounds)
    {
        Renderer[] renderers = go.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            bounds = new Bounds(go.transform.position, Vector3.one);
            return false;
        }
        bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);
        return true;
    }

    private static void SetLayerRecursive(GameObject go, int layer)
    {
        foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
            t.gameObject.layer = layer;
    }
}
#endif
