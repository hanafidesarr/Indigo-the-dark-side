#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Otomatis mengonfigurasi Humanoid Rig + kompresi mobile untuk PSX_NPCs (Character_20_Police & Character_01),
/// membuat material Built-in RP + PSX_NPC_Humanoid.controller (Idle & Walk Humanoid),
/// dan mengganti visual Pak Bayu (police-officer) serta seluruh mabok-man di scene Karthulia.
/// Tanpa menambah menu baru di Unity Editor.
/// </summary>
[InitializeOnLoad]
public static class KarthuliaPSXCharacterAutoSetup
{
    private const string BaseDir = "Assets/CUSTOM/Scenes/Karthulia/Character/PSX_NPCs";
    private const string PoliceFbxPath = BaseDir + "/Character_20_Police.fbx";
    private const string WargaFbxPath = BaseDir + "/Character_01.fbx";
    private const string PoliceTexPath = BaseDir + "/Textures/Character_20_Police.jpg";
    private const string WargaTexPath = BaseDir + "/Textures/Character_01.jpg";
    private const string MatDir = BaseDir + "/Materials";
    private const string HumanoidCtrlPath = BaseDir + "/PSX_NPC_Humanoid.controller";
    private const string IdleFbxPath = "Assets/HorrorEyes/HE Project/Animation/TP_Player/Locomotion/Player_Idle.FBX";
    private const string WalkFbxPath = "Assets/HorrorEyes/HE Project/Animation/TP_Player/Locomotion/Player_Walk_Forward.FBX";

    static KarthuliaPSXCharacterAutoSetup()
    {
        EditorApplication.delayCall += TrySwapPSXCharacters;
    }

    private static void TrySwapPSXCharacters()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isUpdating)
            return;

        Scene activeScene = SceneManager.GetActiveScene();
        if (!activeScene.IsValid() || !activeScene.name.Contains("Karthulia"))
            return;

        if (AssetDatabase.LoadAssetAtPath<GameObject>(PoliceFbxPath) == null ||
            AssetDatabase.LoadAssetAtPath<GameObject>(WargaFbxPath) == null)
        {
            AssetDatabase.Refresh();
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PoliceFbxPath) == null)
                return;
        }

        // 1. Optimasi Importer & Set Rig ke Humanoid (agar bisa memakai NPC_Humanoid_Controller Idle + Walk)
        OptimizeTexture(PoliceTexPath);
        OptimizeTexture(WargaTexPath);
        Avatar policeAvatar = ConfigureHumanoidModel(PoliceFbxPath);
        Avatar wargaAvatar = ConfigureHumanoidModel(WargaFbxPath);

        // 2. Buat Material Built-in RP (Standard matte retro) & AnimatorController Humanoid (Idle + Walk)
        Material policeMat = GetOrCreateMaterial("M_PSX_PakBayu.mat", PoliceTexPath);
        Material wargaMat = GetOrCreateMaterial("M_PSX_Warga.mat", WargaTexPath);
        RuntimeAnimatorController humanoidCtrl = GetOrCreatePSXHumanoidController();

        GameObject policePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PoliceFbxPath);
        GameObject wargaPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(WargaFbxPath);

        bool sceneChanged = false;

        // 3. Kembalikan Pak Bayu (KarhutlaStoryPrologue & NPC_Pak_Bayu) ke model asli police-officer.fbx
        const string origPoliceFbxPath = "Assets/CUSTOM/Scenes/Karthulia/Character/police-officer/police-officer.fbx";
        const string origPoliceMatPath = "Assets/CUSTOM/Scenes/Karthulia/Character/police-officer/M_PoliceOfficer.mat";
        const string origPoliceCtrlPath = "Assets/CUSTOM/Scenes/Karthulia/Character/police-officer/PoliceOfficer.controller";

        GameObject origPolicePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(origPoliceFbxPath);
        Material origPoliceMat = AssetDatabase.LoadAssetAtPath<Material>(origPoliceMatPath);
        RuntimeAnimatorController origPoliceCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(origPoliceCtrlPath);

        KarhutlaStoryPrologue prologue = Object.FindFirstObjectByType<KarhutlaStoryPrologue>(FindObjectsInactive.Include);
        if (prologue != null && origPolicePrefab != null)
        {
            bool pDirty = false;
            if (prologue.partnerModelPrefab != origPolicePrefab)
            {
                prologue.partnerModelPrefab = origPolicePrefab;
                pDirty = true;
            }
            if (origPoliceMat != null && prologue.partnerModelMaterial != origPoliceMat)
            {
                prologue.partnerModelMaterial = origPoliceMat;
                pDirty = true;
            }
            if (origPoliceCtrl != null && prologue.partnerAnimatorController != origPoliceCtrl)
            {
                prologue.partnerAnimatorController = origPoliceCtrl;
                pDirty = true;
            }
            if (pDirty)
            {
                EditorUtility.SetDirty(prologue);
                sceneChanged = true;
            }
        }

        // 4. Kembalikan visual Pak Bayu ke police-officer & pertahankan warga mabok-man sebagai Character_01 (PSX)
        NPCWandererDialogue[] allNpcs = Object.FindObjectsByType<NPCWandererDialogue>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int restoredPakBayu = 0;
        int swappedMabok = 0;

        foreach (NPCWandererDialogue npc in allNpcs)
        {
            if (npc == null) continue;
            string nName = npc.gameObject.name;

            bool isPakBayu = nName.Contains("Pak_Bayu") || nName.Contains("Rekan_Shift") ||
                             npc.transform.Find("Character_20_Police") != null;
            bool isWargaPSX = npc.transform.Find("Character_01") != null;
            bool hasMabokChild = npc.transform.Find("mabok-man") != null || nName.ToLowerInvariant().Contains("mabok");

            if (isPakBayu)
            {
                if (npc.transform.Find("police-officer") == null && origPolicePrefab != null)
                {
                    RestoreOriginalPakBayu(npc, origPolicePrefab, origPoliceMat, origPoliceCtrl);
                    restoredPakBayu++;
                    sceneChanged = true;
                }
            }
            else if (hasMabokChild || isWargaPSX)
            {
                Transform existing = npc.transform.Find("Character_01");
                if (existing == null)
                {
                    ReplaceNpcVisual(npc, wargaPrefab, "Character_01", wargaMat, wargaAvatar, humanoidCtrl, 1.70f);
                    swappedMabok++;
                    sceneChanged = true;
                }
                else if (EnsureHumanoidAnimator(existing.gameObject, wargaAvatar, humanoidCtrl, npc))
                {
                    swappedMabok++;
                    sceneChanged = true;
                }
            }
        }

        // 5. Cek juga jika ada objek "mabok-man" standalone di luar NPCWandererDialogue
        foreach (GameObject root in activeScene.GetRootGameObjects())
        {
            Transform[] children = root.GetComponentsInChildren<Transform>(true);
            for (int i = children.Length - 1; i >= 0; i--)
            {
                Transform t = children[i];
                if (t == null) continue;
                if (t.name == "mabok-man" && t.GetComponentInParent<NPCWandererDialogue>() == null)
                {
                    ReplaceStandaloneModel(t.gameObject, wargaPrefab, "Character_01", wargaMat, wargaAvatar, humanoidCtrl, 1.70f);
                    swappedMabok++;
                    sceneChanged = true;
                }
            }
        }

        if (sceneChanged)
        {
            EditorSceneManager.MarkSceneDirty(activeScene);
            EditorSceneManager.SaveScene(activeScene);
            Debug.Log($"[PSXCharacterSwap] Pak Bayu dikembalikan ke police-officer ({restoredPakBayu}) & mabok-man PSX ({swappedMabok})!");
        }
    }

    private static void RestoreOriginalPakBayu(
        NPCWandererDialogue npc,
        GameObject origPolicePrefab,
        Material origPoliceMat,
        RuntimeAnimatorController origPoliceCtrl)
    {
        for (int i = npc.transform.childCount - 1; i >= 0; i--)
        {
            Transform c = npc.transform.GetChild(i);
            if (c == null) continue;
            if (c.name == "Character_20_Police" || c.name == "police-officer" || c.name == "mabok-man" ||
                c.GetComponentInChildren<SkinnedMeshRenderer>(true) != null)
            {
                Object.DestroyImmediate(c.gameObject);
            }
        }

        GameObject inst = Object.Instantiate(origPolicePrefab, npc.transform);
        inst.name = "police-officer";
        inst.transform.localPosition = Vector3.zero;
        inst.transform.localRotation = Quaternion.identity;
        inst.transform.localScale = new Vector3(130f, 130f, 130f);

        foreach (Renderer r in inst.GetComponentsInChildren<Renderer>(true))
        {
            if (origPoliceMat != null) r.sharedMaterial = origPoliceMat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;
        }

        Animator anim = inst.GetComponentInChildren<Animator>(true);
        if (anim == null) anim = inst.AddComponent<Animator>();
        if (origPoliceCtrl != null) anim.runtimeAnimatorController = origPoliceCtrl;
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        npc.animator = anim;
        EditorUtility.SetDirty(npc);
    }

    private static void ReplaceNpcVisual(
        NPCWandererDialogue npc,
        GameObject prefab,
        string childName,
        Material mat,
        Avatar avatar,
        RuntimeAnimatorController ctrl,
        float targetHeight)
    {
        for (int i = npc.transform.childCount - 1; i >= 0; i--)
        {
            Transform c = npc.transform.GetChild(i);
            if (c == null) continue;
            if (c.name == "police-officer" || c.name == "mabok-man" || c.name == "Capsule" ||
                c.name == "Model_Character" || c.GetComponentInChildren<SkinnedMeshRenderer>(true) != null)
            {
                Object.DestroyImmediate(c.gameObject);
            }
        }

        GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, npc.transform);
        if (inst == null) inst = Object.Instantiate(prefab, npc.transform);
        inst.name = childName;
        inst.transform.localPosition = Vector3.zero;
        inst.transform.localRotation = Quaternion.identity;
        inst.transform.localScale = Vector3.one;

        NormalizeHeightAndSetup(inst, mat, avatar, ctrl, targetHeight);
        npc.animator = inst.GetComponent<Animator>();
        EditorUtility.SetDirty(npc);
    }

    private static void ReplaceStandaloneModel(
        GameObject oldObj,
        GameObject prefab,
        string newName,
        Material mat,
        Avatar avatar,
        RuntimeAnimatorController ctrl,
        float targetHeight)
    {
        Transform parent = oldObj.transform.parent;
        Vector3 pos = oldObj.transform.position;
        Quaternion rot = oldObj.transform.rotation;
        bool active = oldObj.activeSelf;

        GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        if (inst == null) inst = Object.Instantiate(prefab, parent);
        inst.name = newName;
        inst.transform.position = pos;
        inst.transform.rotation = rot;
        inst.transform.localScale = Vector3.one;

        NormalizeHeightAndSetup(inst, mat, avatar, ctrl, targetHeight);
        inst.SetActive(active);
        Object.DestroyImmediate(oldObj);
    }

    private static void NormalizeHeightAndSetup(
        GameObject inst,
        Material mat,
        Avatar avatar,
        RuntimeAnimatorController ctrl,
        float targetHeight)
    {
        foreach (Renderer r in inst.GetComponentsInChildren<Renderer>(true))
        {
            if (mat != null) r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;
        }

        Renderer[] rends = inst.GetComponentsInChildren<Renderer>(true);
        if (rends.Length > 0)
        {
            Bounds b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
            if (b.size.y > 0.001f)
            {
                float scaleFactor = targetHeight / b.size.y;
                inst.transform.localScale *= scaleFactor;
            }
        }

        Animator anim = inst.GetComponent<Animator>();
        if (anim == null) anim = inst.AddComponent<Animator>();
        if (avatar != null) anim.avatar = avatar;
        if (ctrl != null) anim.runtimeAnimatorController = ctrl;
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
    }

    private static void OptimizeTexture(string path)
    {
        TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) return;
        bool dirty = false;
        if (ti.maxTextureSize > 512) { ti.maxTextureSize = 512; dirty = true; }
        if (!ti.crunchedCompression) { ti.crunchedCompression = true; dirty = true; }
        if (ti.compressionQuality != 65) { ti.compressionQuality = 65; dirty = true; }
        if (ti.filterMode != FilterMode.Point) { ti.filterMode = FilterMode.Point; dirty = true; }
        if (dirty) ti.SaveAndReimport();
    }

    private static Avatar ConfigureHumanoidModel(string path)
    {
        ModelImporter mi = AssetImporter.GetAtPath(path) as ModelImporter;
        if (mi != null)
        {
            bool dirty = false;
            if (mi.meshCompression != ModelImporterMeshCompression.High) { mi.meshCompression = ModelImporterMeshCompression.High; dirty = true; }
            if (mi.importCameras) { mi.importCameras = false; dirty = true; }
            if (mi.importLights) { mi.importLights = false; dirty = true; }
            if (mi.isReadable) { mi.isReadable = false; dirty = true; }
            if (mi.animationType != ModelImporterAnimationType.Human) { mi.animationType = ModelImporterAnimationType.Human; dirty = true; }
            if (mi.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel) { mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel; dirty = true; }
            if (dirty) mi.SaveAndReimport();
        }

        foreach (Object sub in AssetDatabase.LoadAllAssetsAtPath(path))
        {
            if (sub is Avatar av) return av;
        }
        return null;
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
        return mat;
    }

    private static bool EnsureHumanoidAnimator(GameObject modelObj, Avatar avatar, RuntimeAnimatorController ctrl, NPCWandererDialogue npc)
    {
        Animator anim = modelObj.GetComponent<Animator>();
        if (anim == null) anim = modelObj.AddComponent<Animator>();

        bool changed = false;
        if (avatar != null && anim.avatar != avatar) { anim.avatar = avatar; changed = true; }
        if (ctrl != null && anim.runtimeAnimatorController != ctrl) { anim.runtimeAnimatorController = ctrl; changed = true; }
        if (anim.applyRootMotion) { anim.applyRootMotion = false; changed = true; }
        if (npc != null && npc.animator != anim) { npc.animator = anim; EditorUtility.SetDirty(npc); changed = true; }
        if (changed) EditorUtility.SetDirty(anim);
        return changed;
    }

    private static RuntimeAnimatorController GetOrCreatePSXHumanoidController()
    {
        AnimatorController ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(HumanoidCtrlPath);
        if (ctrl != null && ctrl.layers.Length > 0 && ctrl.layers[0].stateMachine.states.Length >= 2)
            return ctrl;

        AnimationClip idleClip = LoadFirstClip(IdleFbxPath);
        AnimationClip walkClip = LoadFirstClip(WalkFbxPath);
        if (idleClip == null && walkClip == null)
        {
            Debug.LogWarning("[PSXCharacterSwap] Gagal memuat clip Humanoid Idle/Walk dari TP_Player/Locomotion.");
            return null;
        }

        if (ctrl == null)
            ctrl = AnimatorController.CreateAnimatorControllerAtPath(HumanoidCtrlPath);

        ctrl.AddParameter("Walk", AnimatorControllerParameterType.Bool);
        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;

        AnimatorState idleState = sm.AddState("Idle");
        idleState.motion = idleClip != null ? idleClip : walkClip;
        sm.defaultState = idleState;

        AnimatorState walkState = sm.AddState("Walk");
        walkState.motion = walkClip != null ? walkClip : idleClip;

        AnimatorStateTransition toWalk = idleState.AddTransition(walkState);
        toWalk.hasExitTime = false;
        toWalk.duration = 0.15f;
        toWalk.AddCondition(AnimatorConditionMode.If, 0f, "Walk");

        AnimatorStateTransition toIdle = walkState.AddTransition(idleState);
        toIdle.hasExitTime = false;
        toIdle.duration = 0.15f;
        toIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "Walk");

        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();
        return ctrl;
    }

    private static AnimationClip LoadFirstClip(string fbxPath)
    {
        foreach (Object sub in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
        {
            if (sub is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                return clip;
        }
        return null;
    }
}
#endif
