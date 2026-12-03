#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class HorrorUIThemeBaker
{
    // [MenuItem("Horror Tools/UI/Apply Horror Theme to Active Scene")]
    public static void ApplyToActiveScene()
    {
        HorrorUIThemeManager.ApplyHorrorThemeToScene();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorUtility.DisplayDialog("Horror UI Theme", 
            "Berhasil menerapkan Horror Theme pada seluruh Canvas, Panel, Button, Text, dan Slider di scene aktif!\n\nSemua sprite/image asli tetap dipertahankan.", 
            "OK");
    }
}
#endif
