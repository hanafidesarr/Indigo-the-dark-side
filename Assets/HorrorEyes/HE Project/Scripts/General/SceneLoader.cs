using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.IO;
using UnityEngine.Networking;

public class SceneLoader : MonoBehaviour
{
    public bool isStartScene;
    [HideInInspector]
    public string sceneName;
    [Tooltip("Name of Main Menu scene")]
    public string mainMenuSceneName;
    public Image loadingBar;

    [Header("Asset Bundle")]
    public string m_sceneName;
    private AssetBundle assetBundle;
    private string assetBundlePath;
    private long serverFileSize;

    public Text labelText;
    public string url;

    private void Awake()
    {
        if (!isStartScene)
        {
            sceneName = PlayerPrefs.GetString("GameLevel");
        }
        else
        {
            sceneName = mainMenuSceneName;
        }
    }

    private void Start()
    {
        StartCoroutine(SceneLoad());
    }

    private void SetDownloadLabel(string text)
    {
        if (labelText != null)
        {
            if (LocalizationManager.IsJapanese && LocalizationManager.CJKFallbackFont != null)
            {
                labelText.font = LocalizationManager.CJKFallbackFont;
            }
            labelText.text = text;
        }
    }

    IEnumerator SceneLoad()
    {
        assetBundlePath = Path.Combine(Application.persistentDataPath, m_sceneName + ".bundle");
        try
        {
            if (!Directory.Exists(Application.persistentDataPath))
            {
                Directory.CreateDirectory(Application.persistentDataPath);
            }
        }
        catch { }

        // 1. Jika di Unity Editor, coba pakai bundle lokal atau langsung load scene via SceneManager
        if (Application.isEditor)
        {
            string editorBundle = Path.Combine("AssetBundles", "Android", m_sceneName.ToLower());
            if (File.Exists(editorBundle) && IsValidUnityAssetBundle(editorBundle))
            {
                Debug.Log("[SceneLoader] Menggunakan AssetBundle lokal Editor: " + editorBundle);
                try { File.Copy(editorBundle, assetBundlePath, true); } catch { }
                yield return StartCoroutine(LoadAssetBundle());
                yield break;
            }

            if (SceneExistsInBuild(m_sceneName))
            {
                Debug.Log("[SceneLoader Editor] Langsung memuat scene lokal tanpa download: " + m_sceneName);
                yield return StartCoroutine(LoadSceneDirect());
                yield break;
            }
        }

        // 2. Jika scene sudah terdaftar aktif di Build Settings
        if (SceneExistsInBuild(m_sceneName))
        {
            Debug.Log("[SceneLoader] Scene ada di Build Settings → langsung load: " + m_sceneName);
            yield return StartCoroutine(LoadSceneDirect());
            yield break;
        }

        if (IsConnectedToInternet())
        {
            Debug.Log("KONEK TO INTERNET");
            yield return StartCoroutine(CheckAndUpdateAssetBundle());
        }
        else
        {
            Debug.Log("TIDAK KONEK TO INTERNET");
            if (File.Exists(assetBundlePath) && IsValidUnityAssetBundle(assetBundlePath))
            {
                yield return StartCoroutine(LoadAssetBundle());
            }
            else
            {
                SetDownloadLabel(LocalizationManager.Get("FAILED_CONNECT_SERVER", "Gagal terhubung ke server untuk pembaruan"));
            }
            yield break;
        }
    }

    private bool SceneExistsInBuild(string targetSceneName)
    {
        if (string.IsNullOrEmpty(targetSceneName)) return false;
        int count = SceneManager.sceneCountInBuildSettings;
        for (int i = 0; i < count; i++)
        {
            string path = SceneUtility.GetScenePathByBuildIndex(i);
            string name = Path.GetFileNameWithoutExtension(path);
            if (string.Equals(name, targetSceneName, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    IEnumerator LoadSceneDirect()
    {
        SetDownloadLabel(LocalizationManager.Get("PREPARING", "Menyiapkan..."));
        AsyncOperation operation = SceneManager.LoadSceneAsync(m_sceneName);
        while (!operation.isDone)
        {
            float progress = Mathf.Clamp01(operation.progress / 0.9f);
            if (loadingBar != null) loadingBar.fillAmount = progress;
            yield return null;
        }
    }

    private long GetKnownBundleSize()
    {
        // MainMenu bundle size di Google Drive terverifikasi 30,881,084 bytes (~29.5 MB)
        if (string.Equals(m_sceneName, "MainMenu", StringComparison.OrdinalIgnoreCase))
        {
            return 30881084;
        }
        return -1;
    }

    private string GetDirectDownloadUrl(string rawUrl)
    {
        if (string.IsNullOrEmpty(rawUrl)) return rawUrl;

        // Ekstrak ID file Google Drive dan ubah langsung ke link download usercontent resmi
        if (rawUrl.Contains("drive.google.com") || rawUrl.Contains("drive.usercontent.google.com"))
        {
            string fileId = "";
            int idIndex = rawUrl.IndexOf("id=", StringComparison.OrdinalIgnoreCase);
            if (idIndex >= 0)
            {
                fileId = rawUrl.Substring(idIndex + 3);
                int ampIndex = fileId.IndexOf("&");
                if (ampIndex >= 0) fileId = fileId.Substring(0, ampIndex);
            }
            else
            {
                int dIndex = rawUrl.IndexOf("/d/", StringComparison.OrdinalIgnoreCase);
                if (dIndex >= 0)
                {
                    fileId = rawUrl.Substring(dIndex + 3);
                    int slashIndex = fileId.IndexOf("/");
                    if (slashIndex >= 0) fileId = fileId.Substring(0, slashIndex);
                }
            }

            if (!string.IsNullOrEmpty(fileId))
            {
                // Selalu arahkan langsung ke drive.usercontent.google.com dengan confirm=t
                // agar Google Drive langsung mengembalikan HTTP 200 dan Content-Length yang valid tanpa redirect
                return $"https://drive.usercontent.google.com/download?id={fileId}&export=download&confirm=t";
            }
        }
        return rawUrl;
    }

    IEnumerator CheckAndUpdateAssetBundle()
    {
        yield return StartCoroutine(GetServerFileSize());

        if (File.Exists(assetBundlePath) && IsValidUnityAssetBundle(assetBundlePath))
        {
            long localFileSize = new FileInfo(assetBundlePath).Length;

            if (serverFileSize > 0 && localFileSize == serverFileSize)
            {
                Debug.Log($"TIDAK PERLU DOWNLOAD (local={localFileSize}, server={serverFileSize})");
                yield return StartCoroutine(LoadAssetBundle());
                yield break;
            }
        }

        yield return StartCoroutine(DownloadFiles());
    }

    IEnumerator GetServerFileSize()
    {
        serverFileSize = GetKnownBundleSize();

        string directUrl = GetDirectDownloadUrl(url);
        if (string.IsNullOrEmpty(directUrl)) yield break;

        using (UnityWebRequest request = UnityWebRequest.Head(directUrl))
        {
            request.timeout = 5;
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                string contentLength = request.GetResponseHeader("Content-Length");
                if (!string.IsNullOrEmpty(contentLength) && long.TryParse(contentLength, out long parsedSize) && parsedSize > 0)
                {
                    serverFileSize = parsedSize;
                }
            }
        }
    }

    private bool IsValidUnityAssetBundle(string path)
    {
        try
        {
            if (!File.Exists(path)) return false;
            using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                if (fs.Length < 16) return false;
                byte[] header = new byte[7];
                int read = fs.Read(header, 0, 7);
                if (read < 7) return false;
                string magic = System.Text.Encoding.ASCII.GetString(header);
                return magic.StartsWith("UnityFS") || magic.StartsWith("UnityRa") || magic.StartsWith("UnityWe");
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("Gagal memeriksa header AssetBundle: " + e.Message);
            return false;
        }
    }

    IEnumerator DownloadFiles()
    {
        string tempPath = assetBundlePath + ".tmp";
        if (File.Exists(tempPath)) File.Delete(tempPath);

        string downloadUrl = GetDirectDownloadUrl(url);
        long knownTotal = GetKnownBundleSize();
        long totalBytes = serverFileSize > 0 ? serverFileSize : knownTotal;

        SetDownloadLabel(LocalizationManager.Get("DOWNLOADING_ASSETS", "Mengunduh: ") + "0%");
        if (loadingBar != null) loadingBar.fillAmount = 0f;

        using (UnityWebRequest www = UnityWebRequest.Get(downloadUrl))
        {
            www.downloadHandler = new DownloadHandlerFile(tempPath);
            var operation = www.SendWebRequest();

            while (!operation.isDone)
            {
                ulong bytes = www.downloadedBytes;
                float mb = bytes / (1024f * 1024f);

                if (totalBytes <= 0)
                {
                    string contentLengthHeader = www.GetResponseHeader("Content-Length");
                    if (!string.IsNullOrEmpty(contentLengthHeader))
                    {
                        long.TryParse(contentLengthHeader, out totalBytes);
                    }
                }

                string prefix = LocalizationManager.Get("DOWNLOADING_ASSETS", "Mengunduh: ");
                if (totalBytes > 0)
                {
                    float totalMb = totalBytes / (1024f * 1024f);
                    float progress = Mathf.Clamp01((float)bytes / totalBytes);
                    int pct = Mathf.Clamp(Mathf.RoundToInt(progress * 100f), 0, 100);
                    SetDownloadLabel($"{prefix}{pct}% ({mb:F1} / {totalMb:F1} MB)");
                    if (loadingBar != null) loadingBar.fillAmount = progress;
                }
                else if (bytes > 0)
                {
                    SetDownloadLabel($"{prefix}{mb:F1} MB");
                }
                else
                {
                    SetDownloadLabel(LocalizationManager.Get("CONNECTING_SERVER", "Menghubungkan ke server..."));
                }

                yield return null;
            }

            if (www.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("Download failed: " + www.error);
                if (File.Exists(tempPath)) File.Delete(tempPath);

                if (File.Exists(assetBundlePath) && IsValidUnityAssetBundle(assetBundlePath))
                {
                    yield return StartCoroutine(LoadAssetBundle());
                    yield break;
                }

                SetDownloadLabel(LocalizationManager.Get("FAILED_CONNECT_SERVER", "Gagal terhubung ke server untuk pembaruan"));
                yield break;
            }
        }

        if (IsValidUnityAssetBundle(tempPath))
        {
            if (File.Exists(assetBundlePath)) File.Delete(assetBundlePath);
            File.Move(tempPath, assetBundlePath);
            Debug.Log($"Download selesai ({new FileInfo(assetBundlePath).Length} bytes) -> {assetBundlePath}");
            yield return StartCoroutine(LoadAssetBundle());
        }
        else
        {
            Debug.LogError("File hasil download bukan AssetBundle Unity yang valid.");
            if (File.Exists(tempPath)) File.Delete(tempPath);
            SetDownloadLabel(LocalizationManager.Get("ASSET_BUNDLE_CORRUPT", "Asset bundle rusak / gagal dimuat."));
        }
    }

    IEnumerator LoadAssetBundle()
    {
        if (assetBundle != null)
        {
            assetBundle.Unload(true);
            assetBundle = null;
            Resources.UnloadUnusedAssets();
        }

        if (!File.Exists(assetBundlePath))
        {
            Debug.LogError("File AssetBundle tidak ditemukan: " + assetBundlePath);
            SetDownloadLabel(LocalizationManager.Get("FAILED_CONNECT_SERVER", "Gagal terhubung ke server"));
            yield break;
        }

        assetBundle = AssetBundle.LoadFromFile(assetBundlePath);
        if (assetBundle == null)
        {
            Debug.LogError("Gagal memuat AssetBundle dari file: " + assetBundlePath);
            SetDownloadLabel(LocalizationManager.Get("ASSET_BUNDLE_CORRUPT", "Asset bundle rusak / gagal dimuat."));
            yield break;
        }

        Debug.Log("Asset bundle loaded successfully from: " + assetBundlePath);
        SetDownloadLabel(LocalizationManager.Get("PREPARING", "Menyiapkan..."));

        AsyncOperation operation = SceneManager.LoadSceneAsync(m_sceneName);
        while (!operation.isDone)
        {
            float progress = Mathf.Clamp01(operation.progress / 0.9f);
            if (loadingBar != null) loadingBar.fillAmount = progress;
            yield return null;
        }
    }

    public bool IsConnectedToInternet()
    {
        return Application.internetReachability != NetworkReachability.NotReachable;
    }
}
