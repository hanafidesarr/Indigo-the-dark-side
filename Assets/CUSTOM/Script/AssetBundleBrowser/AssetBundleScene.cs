using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class AssetBundleScene : MonoBehaviour
{
    public GameObject PlayButton;
    public GameObject PreviousButton;
    public GameObject NextButton;
    public GameObject BackButton;
    public string nameFolder; // nama scene dan file .unity3d
    public string url;        // direct URL ke .unity3d, bisa dari Google Drive (uc?export=download)
    public Text labelText;

    private AssetBundle assetBundle;
    private string assetBundlePath;
    private long serverFileSize;

    void Start()
    {
        assetBundlePath = Path.Combine(Application.persistentDataPath, nameFolder);
    }

    private void SetButtonsActive(bool active)
    {
        if (PlayButton != null) PlayButton.SetActive(active);
        if (PreviousButton != null) PreviousButton.SetActive(active);
        if (NextButton != null) NextButton.SetActive(active);
        if (BackButton != null) BackButton.SetActive(active);
    }

    public void Play()
    {
        SetButtonsActive(false);

        if (string.IsNullOrEmpty(assetBundlePath))
        {
            assetBundlePath = Path.Combine(Application.persistentDataPath, nameFolder);
        }

        if (labelText != null) labelText.text = LocalizationManager.Get("Loading");

        if (IsConnectedToInternet())
        {
            Debug.Log("[AssetBundleScene] Terhubung ke internet. Memeriksa pembaruan...");
            StartCoroutine(CheckAndUpdateAssetBundle());
        }
        else
        {
            Debug.Log("[AssetBundleScene] Tidak ada koneksi internet.");
            if (labelText != null) labelText.text = LocalizationManager.Get("OFFLINE_LOADING_LOCAL");
            LoadAssetBundle();
        }
    }

    IEnumerator CheckAndUpdateAssetBundle()
    {
        serverFileSize = -1;
        string directUrl = AssetBundleUpdateUtility.GetDirectDownloadUrl(url);

        if (labelText != null) labelText.text = LocalizationManager.Get("CHECKING_ASSETS", "Memeriksa Aset...");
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
                Debug.LogWarning($"[AssetBundleScene] Gagal cek server ({remoteInfo.Error}). Memuat bundle lokal.");
                LoadAssetBundle();
                yield break;
            }

            if (!AssetBundleUpdateUtility.NeedsUpdate(assetBundlePath, directUrl, remoteInfo, out string reason))
            {
                Debug.Log($"[AssetBundleScene] Bundle sudah terbaru: {reason}");
                LoadAssetBundle();
                yield break;
            }

            Debug.Log($"[AssetBundleScene] Update terdeteksi, mengunduh ulang: {reason}");
        }
        else if (File.Exists(assetBundlePath))
        {
            Debug.LogWarning("[AssetBundleScene] File bundle lokal korup, menghapus dan mengunduh ulang...");
            AssetBundleUpdateUtility.DeleteLocalBundleAndMetadata(assetBundlePath);
        }

        yield return StartCoroutine(DownloadFiles(remoteInfo));
    }

    IEnumerator DownloadFiles(AssetBundleUpdateUtility.RemoteBundleInfo remoteInfo = null)
    {
        string tempDownloadPath = assetBundlePath + ".tmp";
        if (File.Exists(tempDownloadPath)) File.Delete(tempDownloadPath);

        string downloadUrl = AssetBundleUpdateUtility.GetDirectDownloadUrl(url);

        for (int attempt = 0; attempt < 2; attempt++)
        {
            string responseEtag = remoteInfo != null ? remoteInfo.ETag : string.Empty;
            string responseLastModified = remoteInfo != null ? remoteInfo.LastModified : string.Empty;

            using (UnityWebRequest www = UnityWebRequest.Get(downloadUrl))
            {
                AssetBundleUpdateUtility.ApplyNoCacheHeaders(www);
                www.downloadHandler = new DownloadHandlerFile(tempDownloadPath);
                var operation = www.SendWebRequest();

                long totalBytes = serverFileSize;

                while (!operation.isDone)
                {
                    ulong bytes = www.downloadedBytes;
                    string contentLengthHeader = www.GetResponseHeader("Content-Length");
                    if (!string.IsNullOrEmpty(contentLengthHeader) && long.TryParse(contentLengthHeader, out long headerTotal) && headerTotal > 0)
                    {
                        totalBytes = headerTotal;
                    }

                    if (labelText != null)
                    {
                        if (totalBytes > 0)
                        {
                            int progress = Mathf.Clamp(Mathf.RoundToInt((float)bytes / totalBytes * 100f), 0, 100);
                            labelText.text = LocalizationManager.Get("DOWNLOADING") + $"{progress}%";
                        }
                        else if (bytes > 0)
                        {
                            float mb = bytes / (1024f * 1024f);
                            labelText.text = LocalizationManager.Get("DOWNLOADING") + $"{mb:F1} MB";
                        }
                    }

                    yield return null;
                }

                if (www.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogError($"[AssetBundleScene] Download attempt {attempt + 1} gagal: " + www.error);
                    if (File.Exists(tempDownloadPath)) File.Delete(tempDownloadPath);
                    if (attempt == 0) continue;

                    if (File.Exists(assetBundlePath) && AssetBundleUpdateUtility.IsValidUnityAssetBundle(assetBundlePath))
                    {
                        LoadAssetBundle();
                        yield break;
                    }

                    if (labelText != null) labelText.text = LocalizationManager.Get("DOWNLOAD_FAILED");
                    SetButtonsActive(true);
                    yield break;
                }

                string downloadedEtag = AssetBundleUpdateUtility.NormalizeHeader(www.GetResponseHeader("ETag"));
                string downloadedLastModified = AssetBundleUpdateUtility.NormalizeHeader(www.GetResponseHeader("Last-Modified"));
                if (!string.IsNullOrEmpty(downloadedEtag)) responseEtag = downloadedEtag;
                if (!string.IsNullOrEmpty(downloadedLastModified)) responseLastModified = downloadedLastModified;
            }

            if (AssetBundleUpdateUtility.IsValidUnityAssetBundle(tempDownloadPath))
            {
                if (File.Exists(assetBundlePath)) File.Delete(assetBundlePath);
                File.Move(tempDownloadPath, assetBundlePath);
                long finalSize = new FileInfo(assetBundlePath).Length;
                AssetBundleUpdateUtility.SaveLocalMetadata(assetBundlePath, downloadUrl, finalSize, responseEtag, responseLastModified);
                Debug.Log($"[AssetBundleScene] Download selesai ({finalSize} bytes) -> {assetBundlePath}");
                LoadAssetBundle();
                yield break;
            }
            else
            {
                Debug.LogWarning("[AssetBundleScene] File hasil unduhan bukan AssetBundle Unity yang valid. Mencoba ulang...");
                if (File.Exists(tempDownloadPath)) File.Delete(tempDownloadPath);
            }
        }

        if (File.Exists(assetBundlePath) && AssetBundleUpdateUtility.IsValidUnityAssetBundle(assetBundlePath))
        {
            LoadAssetBundle();
            yield break;
        }

        if (labelText != null) labelText.text = LocalizationManager.Get("ASSET_BUNDLE_CORRUPT");
        SetButtonsActive(true);
    }

    void LoadAssetBundle()
    {
        if (!File.Exists(assetBundlePath) || !AssetBundleUpdateUtility.IsValidUnityAssetBundle(assetBundlePath))
        {
            Debug.LogError("[AssetBundleScene] File asset bundle tidak ditemukan atau korup.");
            if (labelText != null) labelText.text = LocalizationManager.Get("FAILED_LOAD_SCENE");
            SetButtonsActive(true);
            return;
        }

        if (assetBundle != null)
        {
            assetBundle.Unload(true);
            assetBundle = null;
        }
        AssetBundleUpdateUtility.UnloadSceneBundleIfLoaded(nameFolder);
        Resources.UnloadUnusedAssets();

        assetBundle = AssetBundle.LoadFromFile(assetBundlePath);

        if (assetBundle == null)
        {
            Debug.LogError("[AssetBundleScene] Gagal memuat asset bundle.");
            if (labelText != null) labelText.text = LocalizationManager.Get("ASSET_BUNDLE_CORRUPT");
            SetButtonsActive(true);
            return;
        }

        Debug.Log("[AssetBundleScene] Asset bundle berhasil dimuat.");
        SceneManager.LoadScene(nameFolder);
    }

    public bool IsConnectedToInternet()
    {
        return Application.internetReachability != NetworkReachability.NotReachable;
    }
}
