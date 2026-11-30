using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.IO;
using UnityEngine.Networking;

public class MainMenu : MonoBehaviour {

    [Header("Settings")]
    [Tooltip("Slider to controll volume")]
    public Slider volumeSlider;
    [Tooltip("Slider to controll sensitivity")]
    public Slider sensitivitySlider;
    [Tooltip("Toggle for mobile joystick controller")]
    public Toggle toggleJoystick;
    [Tooltip("Toggle for mobile touchpad controller")]
    public Toggle toggleTouchpad;
    public GameObject m_lockImageGameObject;

    public Button m_playButton;
    public Button m_backButton;
    public Button m_prevLevel;
    public Button m_nextLevel;
    public Button m_prevEnemy;
    public Button m_nextEnemy;
    public Button m_prevDifficulty;
    public Button m_nextDifficulty;
    
    public GameObject m_startGameWindow;
    public GameObject m_setupGameWindow;
    public GameObject m_returnedFormGameWindow;
    public Text m_plus_Xp_text;
    public Text m_collectedPicturesCountText;

    [Header("Game Setup")]
    public string m_loadingSceneName;
    public LevelSetup[] m_levels;
    public EnemySetup[] m_enemys;
    public DifficultSetup[] m_difficults;
    int levelID = 0;
    int enemyID = 0;
    int difficultID = 0;

    [Header("XP Settings")]
    public Text m_xp_text;
    private static int m_XP;

    [Header("Level Settings")]
    public Text m_levelNameText;
    public Text m_levelDescriptionText;
    public GameObject m_buyLevelIconGO;
    public Text m_levelPriceText;
    public GameObject m_level_NotEnoughXP;
    bool m_selectedLevelIsLocked;


    [Header("Enemy Settings")]
    public Text m_enemyNameText;
    public Text m_enemyDescriptionText;
    public GameObject m_buyEnemyIconGO;
    public Text m_enemyPriceText;
    public GameObject m_enemy_NotEnoughXP;
    bool m_selectedEnemyIsLocked;


    [Header("Difficult Settings")]
    public Text m_difficultNameText;
    public Text m_difficultDescriptionText;


    [Header("Asset Bundle")]
    private AssetBundle assetBundle;
    private string assetBundlePath;
    private long serverFileSize;

    public Text labelText;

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

    [Header("Optimization Settings")]
    [Tooltip("Kamera preview CCTV / RenderTexture (Camera_RT)")]
    public Camera m_cameraRT;

    private void Awake()
    {
        InitOptimization();

        if (PlayerPrefs.HasKey("ReturnFromGame"))
        {
            int m_RFG = PlayerPrefs.GetInt("ReturnFromGame");
            if (m_RFG == 1)
            {

                m_returnedFormGameWindow.SetActive(true);
                m_startGameWindow.SetActive(false);

                if (PlayerPrefs.HasKey("PLUS_XP"))
                {
                 
                    int m_plus_XP = PlayerPrefs.GetInt("PLUS_XP");
                    m_XP += m_plus_XP;
                    PlayerPrefs.SetInt("XP", m_XP);
                    m_plus_Xp_text.text = "+ " + m_plus_XP.ToString();

                }else
                {
                    m_XP += 0;
                    PlayerPrefs.SetInt("XP", m_XP);
                    m_plus_Xp_text.text = "+ " + 0;
                }

                if(PlayerPrefs.HasKey("CollectedPictures"))
                {
                   m_collectedPicturesCountText.text = LocalizationManager.GetFormatted("YOU_COLLECT_PICTURES", PlayerPrefs.GetInt("CollectedPictures"));
                }

                PlayerPrefs.SetInt("ReturnFromGame", 0);
                PlayerPrefs.SetInt("CollectedPictures", 0);
            }
        }


        if (PlayerPrefs.HasKey("XP"))
        {
            m_XP = PlayerPrefs.GetInt("XP");
        }else
        {
            m_XP = 0;
        }
        m_xp_text.text = m_XP.ToString() + " XP";


        if (PlayerPrefs.HasKey("Volume"))
        {
            AudioListener.volume = PlayerPrefs.GetFloat("Volume");
            volumeSlider.value = PlayerPrefs.GetFloat("Volume");
        }
        else
        {
            AudioListener.volume = 1f;
            volumeSlider.value = 1f;
        }

        if (PlayerPrefs.HasKey("Sensitivity"))
        {         
            sensitivitySlider.value = PlayerPrefs.GetFloat("Sensitivity");
        }
        else
        {
            sensitivitySlider.value = sensitivitySlider.maxValue / 2f;
        }

        int controllerType = PlayerPrefs.GetInt("ControllerType", 0);
        if (toggleJoystick != null) toggleJoystick.isOn = (controllerType == 0);
        if (toggleTouchpad != null) toggleTouchpad.isOn = (controllerType == 1);

        GameSetup();
    }

    private void GameSetup()
    {
        m_levelNameText.text = LocalizationManager.Get(m_levels[levelID].name);
        m_levelDescriptionText.text = LocalizationManager.Get(m_levels[levelID].m_description);

        m_enemyNameText.text = LocalizationManager.Get(m_enemys[enemyID].name);
        m_enemyDescriptionText.text = LocalizationManager.Get(m_enemys[enemyID].m_description);

        m_difficultNameText.text = LocalizationManager.Get(m_difficults[difficultID].name);
        m_difficultDescriptionText.text = LocalizationManager.Get(m_difficults[difficultID].m_description);

        m_levels[levelID].m_levelShowGameobject.SetActive(true);

        for (int i = 0; i < m_enemys[enemyID].m_enemyShowGameobject.Length; i++)
        {
            m_enemys[enemyID].m_enemyShowGameobject[i].SetActive(true);
        }


        UpdateGameInfo();
    }

    private void InitOptimization()
    {
        // 1. Matikan Camera_RT saat awal agar tidak membebani GPU merender 2x lipat
        if (m_cameraRT == null)
        {
            GameObject camObj = GameObject.Find("Camera_RT");
            if (camObj != null) m_cameraRT = camObj.GetComponent<Camera>();
        }
        if (m_cameraRT != null)
        {
            m_cameraRT.enabled = false;
        }

        // 2. Nonaktifkan semua Collider 3D di scene MainMenu (menghemat alokasi PhysX & CPU)
        Collider[] allColliders = FindObjectsByType<Collider>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < allColliders.Length; i++)
        {
            if (allColliders[i] != null && allColliders[i].enabled)
            {
                allColliders[i].enabled = false;
            }
        }
    }

    private void Update()
    {
        UpdateCameraRTOptimization();
    }

    private void UpdateCameraRTOptimization()
    {
        if (m_cameraRT == null)
        {
            GameObject camObj = GameObject.Find("Camera_RT");
            if (camObj != null) m_cameraRT = camObj.GetComponent<Camera>();
        }

        if (m_cameraRT != null)
        {
            bool isSetupActive = (m_setupGameWindow != null && m_setupGameWindow.activeInHierarchy);
            if (m_cameraRT.enabled != isSetupActive)
            {
                m_cameraRT.enabled = isSetupActive;
            }
        }
    }

    public void ChangeLevel(int value)
    {
        

        if (value > 0)
        {
            if(levelID < m_levels.Length -1)
            {
                m_levels[levelID].m_levelShowGameobject.SetActive(false);
                levelID += 1;
            }
        }

        if (value < 0)
        {
            if (levelID > 0)
            {
                m_levels[levelID].m_levelShowGameobject.SetActive(false);
                levelID -= 1;
            }
        }


        m_levelNameText.text = LocalizationManager.Get(m_levels[levelID].name);
        m_levelDescriptionText.text = LocalizationManager.Get(m_levels[levelID].m_description);

        m_levels[levelID].m_levelShowGameobject.SetActive(true);

        UpdateGameInfo();
    }

    public void ChangeEnemy(int value)
    {

        if (value > 0)
        {
            if (enemyID < m_enemys.Length - 1)
            {
                for (int i = 0; i < m_enemys[enemyID].m_enemyShowGameobject.Length; i++)
                {
                    m_enemys[enemyID].m_enemyShowGameobject[i].SetActive(false);
                }
                enemyID += 1;
            }
        }

        if (value < 0)
        {
            if (enemyID > 0)
            {
                for (int i = 0; i < m_enemys[enemyID].m_enemyShowGameobject.Length; i++)
                {
                    m_enemys[enemyID].m_enemyShowGameobject[i].SetActive(false);
                }
                enemyID -= 1;
            }
        }

        for (int i = 0; i < m_enemys[enemyID].m_enemyShowGameobject.Length; i++)
        {
            m_enemys[enemyID].m_enemyShowGameobject[i].SetActive(true);
        }
        m_enemyNameText.text = LocalizationManager.Get(m_enemys[enemyID].name);
        m_enemyDescriptionText.text = LocalizationManager.Get(m_enemys[enemyID].m_description);
        UpdateGameInfo();
    }

    public void ChangeDifficulty(int value)
    {


        if (value > 0)
        {
            if (difficultID < m_difficults.Length - 1)
            {
                difficultID += 1;
            }
        }

        if (value < 0)
        {
            if (difficultID > 0)
            {
                difficultID -= 1;
            }
        }

        m_difficultNameText.text = LocalizationManager.Get(m_difficults[difficultID].name);
        m_difficultDescriptionText.text = LocalizationManager.Get(m_difficults[difficultID].m_description);

    }

    public void BuyMode(int modeID) /// buy 1 - level, 2 - enemy
    {
        if(modeID == 1)
        {
            if(m_selectedLevelIsLocked)
            {
                if(m_XP >= m_levels[levelID].m_price)
                {
                    m_XP -= m_levels[levelID].m_price;
                    m_levels[levelID].m_lockState = 1;
                    PlayerPrefs.SetInt(m_levels[levelID].m_sceneName + "LockState", 1);
                    PlayerPrefs.SetInt("XP",m_XP);
                    m_setupGameWindow.SetActive(true);
                    UpdateGameInfo();
                }else
                {
                    m_level_NotEnoughXP.SetActive(true);
                }
            }
        }

        if (modeID == 2)
        {
            if (m_selectedEnemyIsLocked)
            {
                if (m_XP >= m_enemys[enemyID].m_price)
                {
                    m_XP -= m_enemys[enemyID].m_price;
                    m_enemys[enemyID].m_lockState = 1;
                    PlayerPrefs.SetInt("Enemy" + m_enemys[enemyID].m_enemyModeId + "LockState", 1);
                    PlayerPrefs.SetInt("XP", m_XP);
                    m_setupGameWindow.SetActive(true);
                    UpdateGameInfo();
                }
                else
                {
                    m_enemy_NotEnoughXP.SetActive(true);
                }
            }
        }
    }

    private void UpdateGameInfo()
    {
        int m_levelLockState = 0;
        int m_enemyLockState = 0;

        m_xp_text.text = m_XP.ToString() + " XP";

        if (PlayerPrefs.HasKey(m_levels[levelID].m_sceneName + "LockState"))
        {
            m_levelLockState = PlayerPrefs.GetInt(m_levels[levelID].m_sceneName + "LockState");
            m_levels[levelID].m_lockState = m_levelLockState;

            switch (m_levelLockState)
            {
                case 0:
                    m_buyLevelIconGO.SetActive(true);
                    m_selectedLevelIsLocked = true;
                    break;
                case 1:
                    m_buyLevelIconGO.SetActive(false);
                    m_selectedLevelIsLocked = false;
                    break;
            }
        }
        else
        {
            if (m_levels[levelID].m_lockByDefault)
            {
                m_selectedLevelIsLocked = true;
                m_buyLevelIconGO.SetActive(true);
            }
            else
            {
                m_buyLevelIconGO.SetActive(false);
                m_selectedLevelIsLocked = false;
            }
        }



        if (PlayerPrefs.HasKey("Enemy" + m_enemys[enemyID].m_enemyModeId + "LockState"))
        {
            m_enemyLockState = PlayerPrefs.GetInt("Enemy" + m_enemys[enemyID].m_enemyModeId + "LockState");
            m_enemys[enemyID].m_lockState = m_enemyLockState;
            switch (m_enemyLockState)
            {
                case 0:
                    m_buyEnemyIconGO.SetActive(true);
                    m_selectedEnemyIsLocked = true;
                    break;
                case 1:
                    m_buyEnemyIconGO.SetActive(false);
                    m_selectedEnemyIsLocked = false;
                    break;
            }
        }
        else
        {
            if (m_enemys[enemyID].m_lockByDefault)
            {
                m_buyEnemyIconGO.SetActive(true);
                m_selectedEnemyIsLocked = true;
            }
            else
            {
                m_selectedEnemyIsLocked = false;
                m_buyEnemyIconGO.SetActive(false);
            }
        }

        if (m_selectedLevelIsLocked || m_selectedEnemyIsLocked)
        {
            m_lockImageGameObject.SetActive(true);
            m_playButton.interactable = false;
        }else
        {
            m_lockImageGameObject.SetActive(false);
            m_playButton.interactable = true;
        }

        m_levelPriceText.text = m_levels[levelID].m_price.ToString();
        m_enemyPriceText.text = m_enemys[enemyID].m_price.ToString();
    }

    public void ApplyConfig()
    {
        if (volumeSlider != null)
        {
            PlayerPrefs.SetFloat("Volume", volumeSlider.value);
            AudioListener.volume = PlayerPrefs.GetFloat("Volume");
        }

        if (sensitivitySlider != null)
        {
            PlayerPrefs.SetFloat("Sensitivity", sensitivitySlider.value);
        }

        if (toggleJoystick != null)
        {
            int controllerType = toggleJoystick.isOn ? 0 : 1;
            PlayerPrefs.SetInt("ControllerType", controllerType);
        }

        PlayerPrefs.Save();
    }

    public void ClearAllSaves()
    {
        m_XP = 0;
        m_xp_text.text = m_XP.ToString();
        PlayerPrefs.DeleteAll();
        UpdateGameInfo();
    }

    // public void StartGame()
    // {
    //     if (!m_selectedEnemyIsLocked && !m_selectedLevelIsLocked)
    //     {
    //         PlayerPrefs.SetInt("EnemyMode", m_enemys[enemyID].m_enemyModeId);
    //         PlayerPrefs.SetString("GameLevel", m_levels[levelID].m_sceneName);
    //         PlayerPrefs.SetInt("GameDifficulty", m_difficults[difficultID].m_difficultId);

    //         // SceneManager.LoadScene(m_loadingSceneName, LoadSceneMode.Single);
    //     }
    // }

    public void StartGame()
    {
        SetDownloadLabel(LocalizationManager.Get("PREPARING", "Menyiapkan..."));
        if (!m_selectedEnemyIsLocked && !m_selectedLevelIsLocked)
        {

            m_playButton.interactable = false;
            m_backButton.interactable = false;
            m_prevLevel.interactable = false;
            m_nextLevel.interactable = false;
            m_prevEnemy.interactable = false;
            m_nextEnemy.interactable = false;
            m_prevDifficulty.interactable = false;
            m_nextDifficulty.interactable = false;

            PlayerPrefs.SetInt("EnemyMode", m_enemys[enemyID].m_enemyModeId);
            PlayerPrefs.SetString("GameLevel", m_levels[levelID].m_sceneName);
            PlayerPrefs.SetInt("GameDifficulty", m_difficults[difficultID].m_difficultId);

            // Set path here before starting coroutine
            assetBundlePath = Path.Combine(Application.persistentDataPath, m_levels[levelID].m_sceneName + ".bundle");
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
                string editorBundle = Path.Combine("AssetBundles", "Android", m_levels[levelID].m_sceneName.ToLower());
                if (File.Exists(editorBundle) && IsValidUnityAssetBundle(editorBundle))
                {
                    Debug.Log("[MainMenu] Menggunakan AssetBundle lokal Editor: " + editorBundle);
                    try { File.Copy(editorBundle, assetBundlePath, true); } catch { }
                    LoadAssetBundle();
                    return;
                }

                Debug.Log("[MainMenu Editor] Langsung memuat scene lokal tanpa download: " + m_levels[levelID].m_sceneName);
                LoadNextScene();
                return;
            }

            // 2. Jika scene sudah terdaftar aktif di Build Settings
            if (SceneExistsInBuild(m_levels[levelID].m_sceneName))
            {
                Debug.Log("Scene sudah ada di Build Settings → langsung load: " + m_levels[levelID].m_sceneName);
                LoadNextScene();
                return;
            }

            // 3. Cek apakah ada file bundle lokal yang sudah tersimpan
            if (File.Exists(assetBundlePath) && IsValidUnityAssetBundle(assetBundlePath))
            {
                Debug.Log("Bundle lokal sudah ada di persistentDataPath: " + assetBundlePath);
                LoadAssetBundle();
                return;
            }

            // 4. Jika URL kosong atau berupa contoh dummy ("EXAMPLE"), gunakan fallback load
            string currentUrl = m_levels[levelID].url;
            if (string.IsNullOrEmpty(currentUrl) || currentUrl.Contains("EXAMPLE"))
            {
                Debug.LogWarning("[MainMenu] Level URL kosong atau placeholder dummy. Mencoba TryFallbackLoad()...");
                if (!TryFallbackLoad())
                {
                    SetDownloadLabel(LocalizationManager.Get("ASSET_NOT_AVAILABLE", "Asset level belum tersedia"));
                    SetMenuButtonsInteractable(true);
                }
                return;
            }

            // 5. Download dari remote server
            if (IsConnectedToInternet())
            {
                Debug.Log("KONEK TO INTERNET");
                StartCoroutine(CheckAndUpdateAssetBundle());
            }
            else
            {
                Debug.Log("TIDAK KONEK TO INTERNET");
                if (!TryFallbackLoad())
                {
                    SetDownloadLabel(LocalizationManager.Get("FAILED_CONNECT_SERVER", "Gagal terhubung ke server untuk pembaruan"));
                    SetMenuButtonsInteractable(true);
                }
            }
        }
    }


    private void SetMenuButtonsInteractable(bool interactable)
    {
        if (m_playButton != null) m_playButton.interactable = interactable;
        if (m_backButton != null) m_backButton.interactable = interactable;
        if (m_prevLevel != null) m_prevLevel.interactable = interactable;
        if (m_nextLevel != null) m_nextLevel.interactable = interactable;
        if (m_prevEnemy != null) m_prevEnemy.interactable = interactable;
        if (m_nextEnemy != null) m_nextEnemy.interactable = interactable;
        if (m_prevDifficulty != null) m_prevDifficulty.interactable = interactable;
        if (m_nextDifficulty != null) m_nextDifficulty.interactable = interactable;
    }

    IEnumerator CheckAndUpdateAssetBundle()
    {
        serverFileSize = -1;

        // Hanya cek ukuran file ke server jika file bundle lokal sudah ada
        if (File.Exists(assetBundlePath))
        {
            long localFileSize = new FileInfo(assetBundlePath).Length;

            // Pastikan file lokal valid (minimal > 64 KB dan memiliki header UnityFS)
            if (localFileSize > 65536 && IsValidUnityAssetBundle(assetBundlePath))
            {
                SetDownloadLabel(LocalizationManager.Get("CHECKING_ASSETS", "Memeriksa Aset: "));
                yield return StartCoroutine(GetServerFileSize());

                // Jika ukuran sama, atau Google Drive tidak mengirimkan Content-Length (serverFileSize <= 0), langsung pakai file lokal
                if (serverFileSize <= 0 || localFileSize == serverFileSize)
                {
                    Debug.Log($"TIDAK PERLU DOWNLOAD (local={localFileSize}, server={serverFileSize})");
                    LoadAssetBundle();
                    yield break;
                }
                else
                {
                    Debug.Log($"PERLU DOWNLOAD (local={localFileSize}, server={serverFileSize})");
                }
            }
            else
            {
                Debug.LogWarning("File bundle lokal korup atau belum lengkap, mengunduh ulang...");
                File.Delete(assetBundlePath);
            }
        }

        yield return StartCoroutine(DownloadFiles());
    }

    private long GetKnownLevelSize(string sceneName)
    {
        switch (sceneName)
        {
            case "Morgue": return 29355620;          // ~28.0 MB
            case "School_Demo": return 34008682;     // ~32.4 MB
            case "Gua_Jepang": return 25986753;      // ~24.8 MB
            case "Kampung_Gajah": return 30168776;   // ~28.8 MB
            case "Sleep_Paralysis": return 43988105; // ~42.0 MB
            case "Karthulia": return 10549796;       // ~10.1 MB
            default: return -1;
        }
    }

    IEnumerator GetServerFileSize()
    {
        string directUrl = GetDirectDownloadUrl(m_levels[levelID].url, true);
        if (string.IsNullOrEmpty(directUrl))
        {
            serverFileSize = GetKnownLevelSize(m_levels[levelID].m_sceneName);
            yield break;
        }

        using (UnityWebRequest request = UnityWebRequest.Head(directUrl))
        {
            request.timeout = 5; // Maksimal 5 detik agar tidak menggantung di Google Drive
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                string contentLength = request.GetResponseHeader("Content-Length");
                if (!string.IsNullOrEmpty(contentLength) && long.TryParse(contentLength, out long parsedSize) && parsedSize > 0)
                {
                    serverFileSize = parsedSize;
                    yield break;
                }
            }
        }

        serverFileSize = GetKnownLevelSize(m_levels[levelID].m_sceneName);
    }

    private string GetDirectDownloadUrl(string rawUrl, bool forceConfirm = true)
    {
        if (string.IsNullOrEmpty(rawUrl)) return rawUrl;

        // Ekstrak ID file Google Drive dan ubah langsung ke link direct usercontent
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
                // Format /file/d/FILE_ID/view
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
                // agar Google Drive langsung mengembalikan HTTP 200 dan Content-Length valid tanpa redirect
                return $"https://drive.usercontent.google.com/download?id={fileId}&export=download&confirm=t";
            }
        }
        return rawUrl;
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

        long knownTotal = GetKnownLevelSize(m_levels[levelID].m_sceneName);

        for (int attempt = 0; attempt < 2; attempt++)
        {
            string downloadUrl = GetDirectDownloadUrl(m_levels[levelID].url, true);

            Debug.Log($"Downloading asset bundle (attempt {attempt + 1}): {downloadUrl}");
            SetDownloadLabel(LocalizationManager.Get("DOWNLOADING_ASSETS", "Mengunduh: ") + "0%");

            using (UnityWebRequest www = UnityWebRequest.Get(downloadUrl))
            {
                www.downloadHandler = new DownloadHandlerFile(tempPath);
                var operation = www.SendWebRequest();

                long totalBytes = serverFileSize > 0 ? serverFileSize : knownTotal;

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
                        int pct = Mathf.Clamp(Mathf.RoundToInt((float)bytes / totalBytes * 100f), 0, 100);
                        SetDownloadLabel($"{prefix}{pct}% ({mb:F1} / {totalMb:F1} MB)");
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
                    Debug.LogWarning($"Download attempt {attempt + 1} gagal: " + www.error);
                    if (File.Exists(tempPath)) File.Delete(tempPath);
                    if (attempt == 0) continue;

                    if (TryFallbackLoad())
                    {
                        yield break;
                    }

                    SetDownloadLabel(LocalizationManager.Get("FAILED_CONNECT_SERVER", "Gagal terhubung ke server untuk pembaruan"));
                    SetMenuButtonsInteractable(true);
                    yield break;
                }
            }

            // Cek apakah file yang terunduh benar-benar AssetBundle Unity
            if (IsValidUnityAssetBundle(tempPath))
            {
                if (File.Exists(assetBundlePath)) File.Delete(assetBundlePath);
                File.Move(tempPath, assetBundlePath);
                Debug.Log($"Download selesai ({new FileInfo(assetBundlePath).Length} bytes) -> {assetBundlePath}");
                LoadAssetBundle();
                yield break;
            }
            else
            {
                Debug.LogWarning("File yang diunduh bukan AssetBundle valid. Mencoba ulang...");
                if (File.Exists(tempPath)) File.Delete(tempPath);
            }
        }

        if (TryFallbackLoad())
        {
            yield break;
        }

        Debug.LogError("Gagal mengunduh AssetBundle yang valid dari Google Drive.");
        SetDownloadLabel(LocalizationManager.Get("DOWNLOAD_FAILED", "Pengunduhan gagal (Periksa koneksi internet)"));
        SetMenuButtonsInteractable(true);
    }

    private bool TryFallbackLoad()
    {
        // 1. Coba load dari file bundle lokal jika ada
        if (File.Exists(assetBundlePath) && IsValidUnityAssetBundle(assetBundlePath))
        {
            Debug.LogWarning("Menggunakan file AssetBundle lokal yang sudah tersimpan: " + assetBundlePath);
            LoadAssetBundle();
            return true;
        }

        // 2. Jika di Editor, coba gunakan bundle dari folder AssetBundles/Android/
#if UNITY_EDITOR
        string editorBundlePath = Path.Combine("AssetBundles", "Android", m_levels[levelID].m_sceneName.ToLower());
        if (File.Exists(editorBundlePath) && IsValidUnityAssetBundle(editorBundlePath))
        {
            Debug.LogWarning("Menggunakan AssetBundle build lokal Editor: " + editorBundlePath);
            try
            {
                File.Copy(editorBundlePath, assetBundlePath, true);
                LoadAssetBundle();
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("Gagal copy bundle lokal Editor: " + ex.Message);
            }
        }
#endif

        // 3. Fallback langsung load scene jika terdaftar di Build Settings
        if (SceneExistsInBuild(m_levels[levelID].m_sceneName))
        {
            Debug.LogWarning("Fallback langsung memuat scene dari Build Settings: " + m_levels[levelID].m_sceneName);
            LoadNextScene();
            return true;
        }

        return false;
    }

    void LoadAssetBundle()
    {
        if (!File.Exists(assetBundlePath))
        {
            Debug.LogError("File AssetBundle tidak ditemukan di: " + assetBundlePath);
            SetDownloadLabel(LocalizationManager.Get("FAILED_CONNECT_SERVER", "Gagal terhubung ke server untuk pembaruan"));
            SetMenuButtonsInteractable(true);
            return;
        }

        // Jika sebelumnya sudah ada bundle, unload terlebih dahulu
        if (assetBundle != null)
        {
            Debug.Log("Unloading existing asset bundle...");
            assetBundle.Unload(true);
            assetBundle = null;
            Resources.UnloadUnusedAssets(); // membersihkan cache memory
        }

        assetBundle = AssetBundle.LoadFromFile(assetBundlePath);
        if (assetBundle == null)
        {
            Debug.LogError("Gagal memuat AssetBundle dari: " + assetBundlePath);
            SetDownloadLabel(LocalizationManager.Get("ASSET_BUNDLE_CORRUPT", "AssetBundle rusak / gagal dimuat"));
            SetMenuButtonsInteractable(true);
            return;
        }

        Debug.Log("Asset bundle loaded from: " + assetBundlePath);
        ShowInterstitialOrLoadScene();
        Debug.Log("Clicked on button to play scene");
    }


    void ShowInterstitialOrLoadScene()
    {
        if (IronSourceInit.AreAdsEnabled && IronSource.Agent.isInterstitialReady())
        {
            Debug.Log("Interstitial READY - Showing...");
            IronSource.Agent.showInterstitial();
        }
        else
        {
            Debug.Log("Interstitial NOT ready or Ads Disabled - Loading scene directly");
            LoadNextScene();
        }
    }

    void LoadNextScene()
    {
        Debug.Log("Loading scene: " + m_levels[levelID].m_sceneName);
        SceneManager.LoadScene(m_levels[levelID].m_sceneName);
    }

    void OnEnable()
    {
        IronSourceInterstitialEvents.onAdClosedEvent += OnInterstitialClosed;
        LocalizationManager.OnLanguageChanged += OnLanguageChanged;
    }
    void OnDisable()
    {
        IronSourceInterstitialEvents.onAdClosedEvent -= OnInterstitialClosed;
        LocalizationManager.OnLanguageChanged -= OnLanguageChanged;
    }

    private void OnLanguageChanged()
    {
        GameSetup();
    }

    void OnInterstitialClosed(IronSourceAdInfo adInfo)
    {
        Debug.Log("Interstitial closed - Now load scene");
        LoadNextScene();

        // Load interstitial baru untuk nanti
        IronSource.Agent.loadInterstitial();
    }

    // IEnumerator PreloadScenes()
    //      {

    //              // Load the scene in the background
    //              AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(m_levels[levelID].m_sceneName);

    //              // Wait until the asynchronous scene fully loads
    //              while (!asyncLoad.isDone)
    //              {
    //                      Debug.Log("HOHOHOHOO");
    //                      yield return null;
    //              }
    //              // All scenes are preloaded, you can start the game now
    //              Debug.Log("Preloading complete. Game can start.");
    //      }

    public bool IsConnectedToInternet() {
        if (Application.internetReachability != NetworkReachability.NotReachable){
            return true;
        }
        else {
            return false;
        }
    }

    public void QuitGame()
    {      
        Application.Quit();
    }

    private bool SceneExistsInBuild(string sceneName)
    {
        int sceneCount = SceneManager.sceneCountInBuildSettings;
        for (int i = 0; i < sceneCount; i++)
        {
            string path = SceneUtility.GetScenePathByBuildIndex(i);
            string name = System.IO.Path.GetFileNameWithoutExtension(path);
            if (name == sceneName)
            {
                return true;
            }
        }
        return false;
    }

   
}

