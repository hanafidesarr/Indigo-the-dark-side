using System;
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

    public void Play()
    {
        PlayButton.SetActive(false);
        PreviousButton.SetActive(false);
        NextButton.SetActive(false);
        BackButton.SetActive(false);

        labelText.text = LocalizationManager.Get("Loading");

        if (IsConnectedToInternet())
        {
            Debug.Log("Terhubung ke internet.");
            StartCoroutine(CheckAndUpdateAssetBundle());
        }
        else
        {
            Debug.Log("Tidak ada koneksi internet.");
            labelText.text = LocalizationManager.Get("OFFLINE_LOADING_LOCAL");
            Invoke("LoadAssetBundle", 0f);
        }
    }

    IEnumerator CheckAndUpdateAssetBundle()
    {
        yield return StartCoroutine(GetServerFileSize());

        if (File.Exists(assetBundlePath))
        {
            long localFileSize = new FileInfo(assetBundlePath).Length;
            if (localFileSize == serverFileSize)
            {
                Debug.Log("Bundle sudah sesuai. Tidak perlu download ulang.");
                LoadAssetBundle();
            }
            else
            {
                Debug.Log("Ukuran file berbeda. Mulai download ulang...");
                yield return StartCoroutine(DownloadFiles());
            }
        }
        else
        {
            Debug.Log("Bundle belum ada. Mulai download...");
            yield return StartCoroutine(DownloadFiles());
        }
    }

    IEnumerator GetServerFileSize()
    {
        UnityWebRequest request = UnityWebRequest.Head(url);
        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError("Gagal cek ukuran file: " + request.error);
            yield break;
        }

        string contentLength = request.GetResponseHeader("Content-Length");
        if (!string.IsNullOrEmpty(contentLength))
        {
            serverFileSize = Convert.ToInt64(contentLength);
        }
    }

    IEnumerator DownloadFiles()
    {
        UnityWebRequest www = UnityWebRequest.Get(url);
        string tempDownloadPath = assetBundlePath + ".tmp";

        www.downloadHandler = new DownloadHandlerFile(tempDownloadPath);
        www.SendWebRequest();

        while (!www.isDone)
        {
            float progress = Mathf.RoundToInt(www.downloadProgress * 100);
            labelText.text = LocalizationManager.Get("DOWNLOADING") + $"{progress}%";
            yield return null;
        }

        yield return www;

        if (www.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError("Download gagal: " + www.error);
            labelText.text = LocalizationManager.Get("DOWNLOAD_FAILED");
            yield break;
        }

        // Pindahkan file hasil download ke path final
        if (File.Exists(assetBundlePath)) File.Delete(assetBundlePath);
        File.Move(tempDownloadPath, assetBundlePath);

        LoadAssetBundle();
    }

    void LoadAssetBundle()
    {
        if (!File.Exists(assetBundlePath))
        {
            Debug.LogError("File asset bundle tidak ditemukan.");
            labelText.text = LocalizationManager.Get("FAILED_LOAD_SCENE");
            return;
        }

        if (assetBundle != null)
        {
            assetBundle.Unload(true);
        }

        byte[] bytes = File.ReadAllBytes(assetBundlePath);
        assetBundle = AssetBundle.LoadFromMemory(bytes);

        if (assetBundle == null)
        {
            Debug.LogError("Gagal memuat asset bundle.");
            labelText.text = LocalizationManager.Get("ASSET_BUNDLE_CORRUPT");
            return;
        }

        Debug.Log("Asset bundle berhasil dimuat.");
        SceneManager.LoadScene(nameFolder);
    }

    public bool IsConnectedToInternet()
    {
        return Application.internetReachability != NetworkReachability.NotReachable;
    }
}
