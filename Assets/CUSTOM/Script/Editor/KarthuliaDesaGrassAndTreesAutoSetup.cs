#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// One-shot sesuai permintaan USER:
/// Memindahkan posisi awal Player kembali ke dekat tenda & api unggun di Terrain_Hutan
/// (sehingga permainan otomatis dimulai dari Prolog Hutan Malam karena X < 250).
/// </summary>
[InitializeOnLoad]
public static class KarthuliaDesaGrassAndTreesAutoSetup
{
    private const string LogPrefix = "[MovePlayerForestTent] ";
    private const string DonePrefKey = "NSN_Karthulia_MovePlayerToForestTent_v1";

    static KarthuliaDesaGrassAndTreesAutoSetup()
    {
        EditorApplication.delayCall += TryMovePlayerToForestTent;
    }

    private static void TryMovePlayerToForestTent()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying || BuildPipeline.isBuildingPlayer)
            return;

        if (EditorPrefs.GetBool(DonePrefKey, false))
            return;

        Scene activeScene = SceneManager.GetActiveScene();
        if (!activeScene.IsValid() || !activeScene.isLoaded || !activeScene.name.Contains("Karthulia"))
            return;

        // 1. Cari Player
        Transform playerTr = null;
        KarhutlaStoryPrologue prologue = Object.FindFirstObjectByType<KarhutlaStoryPrologue>(FindObjectsInactive.Include);
        if (prologue != null && prologue.playerTransform != null)
            playerTr = prologue.playerTransform;
        if (playerTr == null)
        {
            PlayerController pc = Object.FindFirstObjectByType<PlayerController>(FindObjectsInactive.Include);
            if (pc != null) playerTr = pc.transform;
        }
        if (playerTr == null)
        {
            GameObject tagged = GameObject.FindWithTag("Player");
            if (tagged != null) playerTr = tagged.transform;
        }
        if (playerTr == null)
            return;

        // 2. Cari Tenda di area Hutan (x < 250) & Api Unggun untuk arah hadap
        Transform tentTr = FindForestTent();
        GameObject campfireObj = FindExactObjectByName("Campfire_ApiUnggun_Besar");
        Vector3 campfirePos = campfireObj != null ? campfireObj.transform.position : new Vector3(53.87f, 4.0f, 11.75f);

        Vector3 targetPos;
        Vector3 lookTarget = campfirePos;

        if (tentTr != null)
        {
            // Tempatkan Player ~2.8m di depan tenda mengarah ke api unggun
            Vector3 toFire = campfirePos - tentTr.position;
            toFire.y = 0f;
            Vector3 dir = toFire.sqrMagnitude > 0.25f ? toFire.normalized : tentTr.forward;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) dir = Vector3.forward;
            dir.Normalize();

            targetPos = tentTr.position + dir * 2.8f;
        }
        else
        {
            // Fallback rapi: tepat di area basecamp dekat api unggun & senter (x ~ 56.5, z ~ 9.2) menghadap api unggun
            targetPos = new Vector3(campfirePos.x + 2.6f, campfirePos.y, campfirePos.z - 2.4f);
        }

        // 3. Grounding presisi ke Terrain_Hutan menggunakan offset CharacterController
        Terrain hutanTerrain = FindHutanTerrain();
        if (hutanTerrain != null)
        {
            float groundY = hutanTerrain.SampleHeight(targetPos) + hutanTerrain.transform.position.y;
            CharacterController cc = playerTr.GetComponent<CharacterController>();
            float footOffset = cc != null ? Mathf.Max(0f, (cc.height * 0.5f) - cc.center.y) : 1.0f;
            targetPos.y = groundY + footOffset + 0.15f;
        }

        Undo.RecordObject(playerTr, "Move Player Near Forest Tent");
        playerTr.position = targetPos;

        Vector3 lookDir = lookTarget - targetPos;
        lookDir.y = 0f;
        if (lookDir.sqrMagnitude > 0.001f)
            playerTr.rotation = Quaternion.LookRotation(lookDir.normalized, Vector3.up);

        EditorUtility.SetDirty(playerTr);
        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        EditorPrefs.SetBool(DonePrefKey, true);
        Debug.Log(LogPrefix + $"Player berhasil dipindahkan ke dekat tenda hutan di {targetPos} (menghadap api unggun {lookTarget}) & scene disimpan!");
    }

    private static Transform FindForestTent()
    {
        Transform[] all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            Transform tr = all[i];
            if (tr == null) continue;
            if (tr.position.x >= 250f) continue; // Khusus area Hutan saja
            string n = tr.name.ToLowerInvariant();
            if ((n.Contains("tenda") || n.Contains("tent")) && !n.Contains("cutscene"))
                return tr;
        }
        return null;
    }

    private static GameObject FindExactObjectByName(string objName)
    {
        Transform[] all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null && string.Equals(all[i].name.Trim(), objName, System.StringComparison.OrdinalIgnoreCase))
                return all[i].gameObject;
        }
        return null;
    }

    private static Terrain FindHutanTerrain()
    {
        Terrain[] terrains = Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < terrains.Length; i++)
        {
            if (terrains[i] != null && terrains[i].name.Contains("Hutan"))
                return terrains[i];
        }
        return null;
    }
}
#endif
