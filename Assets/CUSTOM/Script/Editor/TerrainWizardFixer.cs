using System;
using UnityEngine;
using UnityEditor;

namespace NightmareSide.EditorTools
{
    [InitializeOnLoad]
    public static class TerrainWizardFixer
    {
        static TerrainWizardFixer()
        {
            EditorApplication.delayCall += AutoCloseBrokenWizards;
            EditorApplication.delayCall += RebuildGrassLighting;
            EditorApplication.update += MonitorAndCloseBrokenWizard;
        }

        private static bool _grassUpdated = false;
        private static void RebuildGrassLighting()
        {
            if (_grassUpdated) return;
            _grassUpdated = true;
            try
            {
                LightweightGrassDetailBuilder.BuildNativeGrassAssetsOnly();
                Debug.Log("<color=green>[TerrainWizardFixer] Mesh normals, tangents, dan material M_Grass_Ringan berhasil diselaraskan dengan pencahayaan Terrain!</color>");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[TerrainWizardFixer] Error saat rebuild grass: {ex.Message}");
            }
        }

        private static int _checkCount = 0;

        private static void MonitorAndCloseBrokenWizard()
        {
            _checkCount++;
            // Check periodically every ~30 frames
            if (_checkCount % 30 != 0) return;

            AutoCloseBrokenWizards();
        }

        [MenuItem("Horror Tools/Fix/Close Broken Terrain Detail Wizard & Clear Errors", false, 999)]
        public static void AutoCloseBrokenWizards()
        {
            try
            {
                var wizards = Resources.FindObjectsOfTypeAll<ScriptableWizard>();
                bool closedAny = false;
                foreach (var wiz in wizards)
                {
                    if (wiz == null) continue;
                    string typeName = wiz.GetType().Name;
                    if (typeName.Contains("TerrainDetailMeshWizard") || typeName.Contains("TerrainDetailTextureWizard"))
                    {
                        Debug.Log($"<color=yellow>[TerrainWizardFixer] Menutup wizard bermasalah '{typeName}' untuk mencegah loop NullReferenceException IMGUI.</color>");
                        wiz.Close();
                        closedAny = true;
                    }
                }

                if (closedAny)
                {
                    // Clear console log to remove GUI error spam
                    ClearConsole();
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[TerrainWizardFixer] Exception saat memeriksa wizard: {ex.Message}");
            }
        }

        private static void ClearConsole()
        {
            try
            {
                var logEntries = Type.GetType("UnityEditor.LogEntries, UnityEditor.dll");
                var clearMethod = logEntries?.GetMethod("Clear", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public);
                clearMethod?.Invoke(null, null);
            }
            catch { }
        }
    }
}
