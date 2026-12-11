#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Otomatis mengatur setiap file animasi FBX di Assets/CUSTOM/Character Global/Animation/
/// menjadi Humanoid + Loop Time + Root Locked (Bake Into Pose) + Optimal Compression,
/// sekaligus menyediakan Global_HappyWalk.controller siap pakai untuk semua karakter Humanoid.
/// </summary>
[InitializeOnLoad]
public class GlobalCharacterAnimationAutoConfig : AssetPostprocessor
{
    private const string AnimFolderPrefix = "Assets/CUSTOM/Character Global/Animation/";
    private const string HappyWalkFbxPath = AnimFolderPrefix + "Happy Walk.fbx";
    private const string HappyWalkCtrlPath = AnimFolderPrefix + "Global_HappyWalk.controller";

    static GlobalCharacterAnimationAutoConfig()
    {
        EditorApplication.delayCall += EnsureHappyWalkController;
    }

    private static void EnsureHappyWalkController()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isUpdating)
            return;

        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(HappyWalkCtrlPath) != null)
            return;

        AnimationClip walkClip = null;
        foreach (Object sub in AssetDatabase.LoadAllAssetsAtPath(HappyWalkFbxPath))
        {
            if (sub is AnimationClip clip && !clip.name.StartsWith("__preview__"))
            {
                walkClip = clip;
                break;
            }
        }
        if (walkClip == null) return;

        AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(HappyWalkCtrlPath);
        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
        AnimatorState walkState = sm.AddState("Happy_Walk");
        walkState.motion = walkClip;
        sm.defaultState = walkState;

        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();
        Debug.Log("[GlobalCharacterAnim] Global_HappyWalk.controller siap pakai dibuat di Assets/CUSTOM/Character Global/Animation/!");
    }

    private void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(AnimFolderPrefix) || !assetPath.ToLowerInvariant().EndsWith(".fbx"))
            return;

        ModelImporter mi = assetImporter as ModelImporter;
        if (mi == null) return;

        mi.animationType = ModelImporterAnimationType.Human;
        mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        mi.animationCompression = ModelImporterAnimationCompression.Optimal;
        mi.importCameras = false;
        mi.importLights = false;
        mi.isReadable = false;
    }

    private void OnPreprocessAnimation()
    {
        if (!assetPath.StartsWith(AnimFolderPrefix) || !assetPath.ToLowerInvariant().EndsWith(".fbx"))
            return;

        ModelImporter mi = assetImporter as ModelImporter;
        if (mi == null) return;

        ModelImporterClipAnimation[] clips = mi.clipAnimations;
        if (clips == null || clips.Length == 0)
            clips = mi.defaultClipAnimations;

        if (clips != null && clips.Length > 0)
        {
            for (int i = 0; i < clips.Length; i++)
            {
                clips[i].loopTime = true;
                clips[i].lockRootPositionXZ = true;
                clips[i].lockRootHeightY = true;
                clips[i].lockRootRotation = true;
                clips[i].keepOriginalPositionXZ = true;
                clips[i].keepOriginalPositionY = true;
                clips[i].keepOriginalOrientation = true;
            }
            mi.clipAnimations = clips;
        }
    }
}
#endif
