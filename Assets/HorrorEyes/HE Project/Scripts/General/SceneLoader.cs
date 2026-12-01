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
        // Hanya dipakai sebagai estimasi tampilan progress bar jika server tidak mengirim Content-Length.
        // TIDAK pernah digunakan untuk menentukan apakah file perlu update atau tidak.
        if (string.Equals(m_sceneName, "MainMenu", StringComparison.OrdinalIgnoreCase))
        {
            return 30881092;
        }
        return -1;
    }

    IEnumerator CheckAndUpdateAssetBundle()
    {
        serverFileSize = -1;
        string directUrl = AssetBundleUpdateUtility.GetDirectDownloadUrl(url);

        SetDownloadLabel(LocalizationManager.Get("CHECKING_ASSETS", "Memeriksa Aset..."));
        AssetBundleUpdateUtility.RemoteBundleInfo remoteInfo = new AssetBundleUpdateUtility.RemoteBundleInfo();
        yield return StartCoroutine(AssetBundleUpdateUtility.FetchRemoteBundleInfo(url, remoteInfo));

        if (remoteInfo.IsSuccess && remoteInfo.ContentLength > 0)
        {
            serverFileSize = remoteInfo.ContentLength;
        }

        bool hasValidLocal = File.Exists(assetBundlePath) && AssetBundleUpdateUtility.IsValidUnityAssetBundle(assetBundlePath);
        if (hasValidLocal)
        {
            if (!remoteInfo.IsSuccess)
            {
                Debug.LogWarning($"[SceneLoader] Gagal cek pembaruan server ({remoteInfo.Error}). Menggunakan AssetBundle lokal.");
                yield return StartCoroutine(LoadAssetBundle());
                yield break;
            }

            if (!AssetBundleUpdateUtility.NeedsUpdate(assetBundlePath, directUrl, remoteInfo, out string reason))
            {
                Debug.Log($"[SceneLoader] TIDAK PERLU DOWNLOAD: {reason}");
                yield return StartCoroutine(LoadAssetBundle());
                yield break;
            }

            Debug.Log($"[SceneLoader] UPDATE TERDETEKSI - Mengunduh ulang: {reason}");
        }
        else if (File.Exists(assetBundlePath))
        {
            Debug.LogWarning("[SceneLoader] File bundle lokal korup atau belum lengkap, mengunduh ulang...");
            AssetBundleUpdateUtility.DeleteLocalBundleAndMetadata(assetBundlePath);
        }

        yield return StartCoroutine(DownloadFiles(remoteInfo));
    }

    private bool IsValidUnityAssetBundle(string path)
    {
        return AssetBundleUpdateUtility.IsValidUnityAssetBundle(path);
    }

    IEnumerator DownloadFiles(AssetBundleUpdateUtility.RemoteBundleInfo remoteInfo = null)
    {
        string tempPath = assetBundlePath + ".tmp";
        if (File.Exists(tempPath)) File.Delete(tempPath);

        string downloadUrl = AssetBundleUpdateUtility.GetDirectDownloadUrl(url);
        long knownTotal = GetKnownBundleSize();

        for (int attempt = 0; attempt < 2; attempt++)
        {
            long totalBytes = serverFileSize > 0 ? serverFileSize : knownTotal;
            SetDownloadLabel(LocalizationManager.Get("DOWNLOADING_ASSETS", "Mengunduh: ") + "0%");
            if (loadingBar != null) loadingBar.fillAmount = 0f;

            string responseEtag = remoteInfo != null ? remoteInfo.ETag : string.Empty;
            string responseLastModified = remoteInfo != null ? remoteInfo.LastModified : string.Empty;

            using (UnityWebRequest www = UnityWebRequest.Get(downloadUrl))
            {
                AssetBundleUpdateUtility.ApplyNoCacheHeaders(www);
                www.downloadHandler = new DownloadHandlerFile(tempPath);
                var operation = www.SendWebRequest();

                while (!operation.isDone)
                {
                    ulong bytes = www.downloadedBytes;
                    float mb = bytes / (1024f * 1024f);

                    string contentLengthHeader = www.GetResponseHeader("Content-Length");
                    if (!string.IsNullOrEmpty(contentLengthHeader) && long.TryParse(contentLengthHeader, out long headerTotal) && headerTotal > 0)
                    {
                        totalBytes = headerTotal;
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
                    Debug.LogError($"[SceneLoader] Download attempt {attempt + 1} failed: " + www.error);
                    if (File.Exists(tempPath)) File.Delete(tempPath);
                    if (attempt == 0) continue;

                    if (File.Exists(assetBundlePath) && IsValidUnityAssetBundle(assetBundlePath))
                    {
                        yield return StartCoroutine(LoadAssetBundle());
                        yield break;
                    }

                    SetDownloadLabel(LocalizationManager.Get("FAILED_CONNECT_SERVER", "Gagal terhubung ke server untuk pembaruan"));
                    yield break;
                }

                string downloadedEtag = AssetBundleUpdateUtility.NormalizeHeader(www.GetResponseHeader("ETag"));
                string downloadedLastModified = AssetBundleUpdateUtility.NormalizeHeader(www.GetResponseHeader("Last-Modified"));
                if (!string.IsNullOrEmpty(downloadedEtag)) responseEtag = downloadedEtag;
                if (!string.IsNullOrEmpty(downloadedLastModified)) responseLastModified = downloadedLastModified;
            }

            if (IsValidUnityAssetBundle(tempPath))
            {
                if (File.Exists(assetBundlePath)) File.Delete(assetBundlePath);
                File.Move(tempPath, assetBundlePath);
                long finalSize = new FileInfo(assetBundlePath).Length;
                AssetBundleUpdateUtility.SaveLocalMetadata(assetBundlePath, downloadUrl, finalSize, responseEtag, responseLastModified);
                Debug.Log($"[SceneLoader] Download selesai ({finalSize} bytes) -> {assetBundlePath}");
                yield return StartCoroutine(LoadAssetBundle());
                yield break;
            }
            else
            {
                Debug.LogWarning("[SceneLoader] File hasil download bukan AssetBundle Unity yang valid. Mencoba ulang...");
                if (File.Exists(tempPath)) File.Delete(tempPath);
            }
        }

        if (File.Exists(assetBundlePath) && IsValidUnityAssetBundle(assetBundlePath))
        {
            Debug.LogWarning("[SceneLoader] Fallback ke AssetBundle lokal setelah gagal mengunduh pembaruan.");
            yield return StartCoroutine(LoadAssetBundle());
            yield break;
        }

        SetDownloadLabel(LocalizationManager.Get("ASSET_BUNDLE_CORRUPT", "Asset bundle rusak / gagal dimuat."));
    }

    IEnumerator LoadAssetBundle()
    {
        if (assetBundle != null)
        {
            assetBundle.Unload(true);
            assetBundle = null;
        }
        AssetBundleUpdateUtility.UnloadSceneBundleIfLoaded(m_sceneName);
        Resources.UnloadUnusedAssets();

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
