using UnityEngine;
using UnityEditor;
using System.IO;

public static class PersistentDataPathHelper
{
    [MenuItem("Horror Tools/Build/Buka Folder AssetBundle (persistentDataPath)")]
    public static void OpenPersistentDataPath()
    {
        string path = Application.persistentDataPath;
        if (!Directory.Exists(path))
        {
            Directory.CreateDirectory(path);
        }
        EditorUtility.RevealInFinder(path);
        Debug.Log("[PersistentDataPathHelper] Folder persistentDataPath: " + path);
    }
}
