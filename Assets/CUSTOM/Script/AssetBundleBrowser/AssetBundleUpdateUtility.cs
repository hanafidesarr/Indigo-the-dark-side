using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;

/// <summary>
/// Utilitas terpusat untuk pengecekan pembaruan, validasi, penyimpanan metadata,
/// dan manajemen memori AssetBundle (khususnya yang di-host di Google Drive).
/// </summary>
public static class AssetBundleUpdateUtility
{
    public const long MinValidBundleBytes = 65536; // 64 KB

    [Serializable]
    public class BundleMetadata
    {
        public string directUrl;
        public long fileSize;
        public string etag;
        public string lastModified;
    }

    public class RemoteBundleInfo
    {
        public bool IsSuccess;
        public string DirectUrl;
        public long ContentLength = -1;
        public string ETag = string.Empty;
        public string LastModified = string.Empty;
        public string Error = string.Empty;
    }

    private sealed class PeekDownloadHandler : DownloadHandlerScript
    {
        private readonly byte[] _previewBytes = new byte[16];
        private int _previewCount;
        private int _totalReceived;

        public long ReportedContentLength { get; private set; } = -1;
        public int PreviewCount => _previewCount;
        public byte FirstByte => _previewCount > 0 ? _previewBytes[0] : (byte)0;

        public PeekDownloadHandler() : base(new byte[4096]) { }

        protected override void ReceiveContentLengthHeader(ulong contentLength)
        {
            if (contentLength > 0 && contentLength <= long.MaxValue)
            {
                ReportedContentLength = (long)contentLength;
            }
        }

        protected override bool ReceiveData(byte[] data, int dataLength)
        {
            if (data == null || dataLength <= 0) return true;

            int toCopy = Math.Min(dataLength, _previewBytes.Length - _previewCount);
            if (toCopy > 0)
            {
                Buffer.BlockCopy(data, 0, _previewBytes, _previewCount, toCopy);
                _previewCount += toCopy;
            }

            _totalReceived += dataLength;

            // Jika server mengabaikan header Range: bytes=0-0 dan mengirim seluruh file,
            // segera hentikan transfer body agar tidak membuang kuota/waktu.
            return _totalReceived <= 16;
        }
    }

    /// <summary>
    /// Mengubah URL Google Drive menjadi direct download URL resmi
    /// (drive.usercontent.google.com dengan confirm=t).
    /// </summary>
    public static string GetDirectDownloadUrl(string rawUrl)
    {
        if (string.IsNullOrEmpty(rawUrl)) return rawUrl;

        string trimmed = rawUrl.Trim();
        if (trimmed.Contains("drive.google.com") || trimmed.Contains("drive.usercontent.google.com"))
        {
            string fileId = string.Empty;
            int idIndex = trimmed.IndexOf("id=", StringComparison.OrdinalIgnoreCase);
            if (idIndex >= 0)
            {
                fileId = trimmed.Substring(idIndex + 3);
                int ampIndex = fileId.IndexOf('&');
                if (ampIndex >= 0) fileId = fileId.Substring(0, ampIndex);
            }
            else
            {
                int dIndex = trimmed.IndexOf("/d/", StringComparison.OrdinalIgnoreCase);
                if (dIndex >= 0)
                {
                    fileId = trimmed.Substring(dIndex + 3);
                    int slashIndex = fileId.IndexOf('/');
                    if (slashIndex >= 0) fileId = fileId.Substring(0, slashIndex);
                    int queryIndex = fileId.IndexOf('?');
                    if (queryIndex >= 0) fileId = fileId.Substring(0, queryIndex);
                }
            }

            if (!string.IsNullOrEmpty(fileId))
            {
                return $"https://drive.usercontent.google.com/download?id={fileId}&export=download&confirm=t";
            }
        }

        return trimmed;
    }

    /// <summary>
    /// Memvalidasi apakah file lokal merupakan AssetBundle Unity yang valid
    /// (header UnityFS / UnityRaw / UnityWeb).
    /// </summary>
    public static bool IsValidUnityAssetBundle(string path)
    {
        try
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return false;
            using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                if (fs.Length < 16) return false;
                byte[] header = new byte[7];
                int read = fs.Read(header, 0, 7);
                if (read < 7) return false;
                string magic = Encoding.ASCII.GetString(header);
                return magic.StartsWith("UnityFS", StringComparison.Ordinal) ||
                       magic.StartsWith("UnityRa", StringComparison.Ordinal) ||
                       magic.StartsWith("UnityWe", StringComparison.Ordinal);
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("[AssetBundleUpdateUtility] Gagal memeriksa header AssetBundle: " + e.Message);
            return false;
        }
    }

    /// <summary>
    /// Mengambil metadata file terbaru di server (Content-Length / Content-Range, ETag, Last-Modified).
    /// Mencoba HEAD lebih dulu, lalu fallback ke GET Range: bytes=0-0 karena Google Drive
    /// sering tidak mengembalikan Content-Length pada request HEAD.
    /// </summary>
    public static IEnumerator FetchRemoteBundleInfo(string rawUrl, RemoteBundleInfo result)
    {
        if (result == null) yield break;

        string directUrl = GetDirectDownloadUrl(rawUrl);
        result.DirectUrl = directUrl;
        result.IsSuccess = false;
        result.ContentLength = -1;
        result.ETag = string.Empty;
        result.LastModified = string.Empty;
        result.Error = string.Empty;

        if (string.IsNullOrEmpty(directUrl))
        {
            result.Error = "URL kosong";
            yield break;
        }

        // 1. Coba HTTP HEAD terlebih dahulu
        using (UnityWebRequest headReq = UnityWebRequest.Head(directUrl))
        {
            headReq.timeout = 8;
            ApplyNoCacheHeaders(headReq);
            yield return headReq.SendWebRequest();

            if (headReq.result == UnityWebRequest.Result.Success && !IsHtmlResponse(headReq))
            {
                long headLength = ParseContentLength(headReq.GetResponseHeader("Content-Length"));
                string etag = NormalizeHeader(headReq.GetResponseHeader("ETag"));
                string lastModified = NormalizeHeader(headReq.GetResponseHeader("Last-Modified"));

                if (headLength >= MinValidBundleBytes)
                {
                    result.ContentLength = headLength;
                    result.ETag = etag;
                    result.LastModified = lastModified;
                    result.IsSuccess = true;
                    yield break;
                }
            }
        }

        // 2. Fallback: GET dengan Range: bytes=0-0 (hanya mengunduh 1 byte untuk baca Content-Range & metadata)
        using (UnityWebRequest rangeReq = new UnityWebRequest(directUrl, UnityWebRequest.kHttpVerbGET))
        {
            PeekDownloadHandler peekHandler = new PeekDownloadHandler();
            rangeReq.downloadHandler = peekHandler;
            rangeReq.timeout = 10;
            ApplyNoCacheHeaders(rangeReq);
            rangeReq.SetRequestHeader("Range", "bytes=0-0");

            yield return rangeReq.SendWebRequest();

            long code = rangeReq.responseCode;
            bool httpOk = (code == 200 || code == 206);
            bool html = IsHtmlResponse(rangeReq) || (peekHandler.PreviewCount > 0 && peekHandler.FirstByte == (byte)'<');

            if (httpOk && !html)
            {
                long totalSize = ParseTotalLengthFromContentRange(rangeReq.GetResponseHeader("Content-Range"));
                if (totalSize <= 0 && code == 200)
                {
                    totalSize = ParseContentLength(rangeReq.GetResponseHeader("Content-Length"));
                    if (totalSize <= 0) totalSize = peekHandler.ReportedContentLength;
                }

                string etag = NormalizeHeader(rangeReq.GetResponseHeader("ETag"));
                string lastModified = NormalizeHeader(rangeReq.GetResponseHeader("Last-Modified"));

                if (totalSize >= MinValidBundleBytes || !string.IsNullOrEmpty(etag) || !string.IsNullOrEmpty(lastModified))
                {
                    result.ContentLength = totalSize;
                    result.ETag = etag;
                    result.LastModified = lastModified;
                    result.IsSuccess = true;
                    yield break;
                }
            }

            result.Error = !string.IsNullOrEmpty(rangeReq.error)
                ? $"{rangeReq.error} (HTTP {code})"
                : $"Respon server tidak valid (HTTP {code})";
        }
    }

    /// <summary>
    /// Menentukan apakah AssetBundle lokal perlu diunduh ulang dibandingkan metadata terbaru server.
    /// </summary>
    public static bool NeedsUpdate(string assetBundlePath, string directUrl, RemoteBundleInfo remoteInfo, out string reason)
    {
        if (string.IsNullOrEmpty(assetBundlePath) || !File.Exists(assetBundlePath))
        {
            reason = "File lokal belum ada";
            return true;
        }

        long localFileSize = new FileInfo(assetBundlePath).Length;
        if (localFileSize < MinValidBundleBytes || !IsValidUnityAssetBundle(assetBundlePath))
        {
            reason = "File lokal korup atau tidak lengkap";
            return true;
        }

        if (remoteInfo == null || !remoteInfo.IsSuccess)
        {
            reason = "Gagal mengecek server, mempertahankan file lokal";
            return false;
        }

        BundleMetadata localMeta = LoadLocalMetadata(assetBundlePath);

        // 1. Jika URL / File ID berubah dibanding saat terakhir diunduh
        if (localMeta != null &&
            !string.IsNullOrEmpty(localMeta.directUrl) &&
            !string.IsNullOrEmpty(directUrl) &&
            !string.Equals(localMeta.directUrl, directUrl, StringComparison.Ordinal))
        {
            reason = "URL / File ID Google Drive berubah";
            return true;
        }

        // 2. Bandingkan ukuran file aktual vs server
        if (remoteInfo.ContentLength >= MinValidBundleBytes && localFileSize != remoteInfo.ContentLength)
        {
            reason = $"Ukuran file berbeda (lokal={localFileSize} bytes, server={remoteInfo.ContentLength} bytes)";
            return true;
        }

        // 3. Bandingkan ETag jika tersedia di lokal & server
        if (localMeta != null &&
            !string.IsNullOrEmpty(localMeta.etag) &&
            !string.IsNullOrEmpty(remoteInfo.ETag) &&
            !string.Equals(localMeta.etag, remoteInfo.ETag, StringComparison.Ordinal))
        {
            reason = $"ETag berubah (lokal={localMeta.etag}, server={remoteInfo.ETag})";
            return true;
        }

        // 4. Bandingkan Last-Modified jika tersedia di lokal & server
        if (localMeta != null &&
            !string.IsNullOrEmpty(localMeta.lastModified) &&
            !string.IsNullOrEmpty(remoteInfo.LastModified) &&
            !string.Equals(localMeta.lastModified, remoteInfo.LastModified, StringComparison.Ordinal))
        {
            reason = $"Last-Modified berubah (lokal={localMeta.lastModified}, server={remoteInfo.LastModified})";
            return true;
        }

        // Jika file lokal sebelumnya dibuat sebelum sistem metadata ada, tetapi ukurannya sama dengan server,
        // simpan metadata sekarang agar pembaruan ETag/Last-Modified berikutnya tetap terdeteksi.
        if (localMeta == null && remoteInfo.ContentLength >= MinValidBundleBytes && localFileSize == remoteInfo.ContentLength)
        {
            SaveLocalMetadata(assetBundlePath, directUrl, localFileSize, remoteInfo.ETag, remoteInfo.LastModified);
        }

        reason = $"Sudah versi terbaru (size={localFileSize} bytes)";
        return false;
    }

    public static void ApplyNoCacheHeaders(UnityWebRequest request)
    {
        if (request == null) return;
        request.SetRequestHeader("Cache-Control", "no-cache, no-store, must-revalidate");
        request.SetRequestHeader("Pragma", "no-cache");
    }

    public static string GetMetadataPath(string assetBundlePath)
    {
        return assetBundlePath + ".meta.json";
    }

    public static BundleMetadata LoadLocalMetadata(string assetBundlePath)
    {
        try
        {
            string metaPath = GetMetadataPath(assetBundlePath);
            if (!File.Exists(metaPath)) return null;
            string json = File.ReadAllText(metaPath, Encoding.UTF8);
            if (string.IsNullOrWhiteSpace(json)) return null;
            return JsonUtility.FromJson<BundleMetadata>(json);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[AssetBundleUpdateUtility] Gagal membaca metadata lokal: " + e.Message);
            return null;
        }
    }

    public static void SaveLocalMetadata(string assetBundlePath, string directUrl, long fileSize, string etag, string lastModified)
    {
        try
        {
            BundleMetadata meta = new BundleMetadata
            {
                directUrl = directUrl ?? string.Empty,
                fileSize = fileSize,
                etag = etag ?? string.Empty,
                lastModified = lastModified ?? string.Empty
            };
            string json = JsonUtility.ToJson(meta, true);
            File.WriteAllText(GetMetadataPath(assetBundlePath), json, Encoding.UTF8);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[AssetBundleUpdateUtility] Gagal menyimpan metadata lokal: " + e.Message);
        }
    }

    public static void DeleteLocalBundleAndMetadata(string assetBundlePath)
    {
        try
        {
            if (File.Exists(assetBundlePath)) File.Delete(assetBundlePath);
            string metaPath = GetMetadataPath(assetBundlePath);
            if (File.Exists(metaPath)) File.Delete(metaPath);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[AssetBundleUpdateUtility] Gagal menghapus file bundle/metadata lama: " + e.Message);
        }
    }

    /// <summary>
    /// Meng-unload AssetBundle scene target yang mungkin masih tersimpan di memori Unity
    /// dari sesi sebelumnya agar LoadFromFile selalu memuat versi terbaru tanpa konflik.
    /// </summary>
    public static void UnloadSceneBundleIfLoaded(string targetSceneName)
    {
        if (string.IsNullOrEmpty(targetSceneName)) return;

        string activeSceneName = SceneManager.GetActiveScene().name;
        bool isTargetActive = string.Equals(activeSceneName, targetSceneName, StringComparison.OrdinalIgnoreCase);

        List<AssetBundle> bundlesToUnload = new List<AssetBundle>();
        foreach (AssetBundle loaded in AssetBundle.GetAllLoadedAssetBundles())
        {
            if (loaded == null) continue;
            string[] scenePaths = loaded.GetAllScenePaths();
            if (scenePaths == null || scenePaths.Length == 0) continue;

            for (int i = 0; i < scenePaths.Length; i++)
            {
                string sceneFileName = Path.GetFileNameWithoutExtension(scenePaths[i]);
                if (string.Equals(sceneFileName, targetSceneName, StringComparison.OrdinalIgnoreCase))
                {
                    bundlesToUnload.Add(loaded);
                    break;
                }
            }
        }

        for (int i = 0; i < bundlesToUnload.Count; i++)
        {
            Debug.Log($"[AssetBundleUpdateUtility] Unload AssetBundle lama untuk scene: {targetSceneName}");
            bundlesToUnload[i].Unload(!isTargetActive);
        }
    }

    public static string NormalizeHeader(string value)
    {
        return string.IsNullOrEmpty(value) ? string.Empty : value.Trim();
    }

    private static bool IsHtmlResponse(UnityWebRequest request)
    {
        string contentType = request.GetResponseHeader("Content-Type");
        return !string.IsNullOrEmpty(contentType) &&
               contentType.IndexOf("text/html", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static long ParseContentLength(string headerValue)
    {
        if (string.IsNullOrEmpty(headerValue)) return -1;
        return long.TryParse(headerValue.Trim(), out long parsed) && parsed > 0 ? parsed : -1;
    }

    private static long ParseTotalLengthFromContentRange(string contentRange)
    {
        // Format: "bytes 0-0/10543262"
        if (string.IsNullOrEmpty(contentRange)) return -1;
        int slashIdx = contentRange.LastIndexOf('/');
        if (slashIdx < 0 || slashIdx >= contentRange.Length - 1) return -1;
        string totalPart = contentRange.Substring(slashIdx + 1).Trim();
        return long.TryParse(totalPart, out long parsed) && parsed > 0 ? parsed : -1;
    }
}
