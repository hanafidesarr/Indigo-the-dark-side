using System.Collections;
using UnityEngine;
using UnityStandardAssets.CrossPlatformInput;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections.Generic;

public class GameControll : MonoBehaviour {

    [Header("Toilet Intro")]
    public ToiletIntro toiletIntro;
    bool toiletStarted = false;

    [Header("ADS")]
    public InterstitialAds interstitialAds; // drag AdsManager ke sini di inspector
    public float calculation_picture_win = 10;
    public float calculation_picture_lose = 25;

    [Header("General parameters")]
    [Tooltip("Player controller script here")]
    public bool m_mobileTouchInput = true;
    [HideInInspector]
    public PlayerController player;
    [HideInInspector]
    public ItemsSpawner m_spawner;
    [HideInInspector]
    public Inventory inventory;
    private bool pause;
    public string m_loadingSceneName;
    public string m_mainMenuSceneName;
    public List<DifficultyModes> m_difficultyModes = new List<DifficultyModes>();

    [Header("Enemy Settings")]
    public Text m_eyesPillsCountText;
    [HideInInspector]
    public List<Enemy> enemy = new List<Enemy>();
    public Animation m_eyesPillsAnimationUI;
    public string m_addEyesPillsAnimation;
    public int m_eyesCount;
    public float m_maxWatchTime;
    float m_currentWatchTime;
    bool m_isOnEnemyEyesView;
    public List<EnemyModes> m_enemyModes = new List<EnemyModes>();

    [Header("Security Cameras System")]
    public AudioClip m_videcamChangeSound;
    public AudioClip m_videcamOnSound;
    public AudioClip m_videcamOffSound;
    bool m_isOnSecurityCamerasView;
    [HideInInspector]
    public Videcam[] m_videcams;
    public GameObject videcamControllPanel;
    public Text m_videcamRoomNameText;
    int m_currentVidecam;


    [Header("UI Settings")]
    public Animation fadeScreen;
    public string fadeOutAnimName;
    public string fadeInAnimName;
    public GameObject enemyEyesControllPanel;
    public GameObject gameControllPanel;
    public GameObject pausePanel;
    public GameObject gameOverPanel;
    public GameObject gameWinPanel;
    public Slider volumeSlider;
    public Slider sensitivitySlider;

    public Toggle toggleJoystick;
    public Toggle toggleTouchpad;
    public GameObject joystickController;
    public GameObject touchpadController;
    public GameObject optionsMenuPanel;

    [Header("Tips Settings")]
    [Tooltip("Tips")]
    public Text m_TipText;
    public float m_TipShowTime;

    [Header("Pictures Settings")]
    public Image m_currentPicture;
    [HideInInspector]
    public Sprite m_nextPicture;
    public Text m_currentPapersCountText;
    public int m_needPicturesCount;
    [HideInInspector]
    public int m_currenPicturestCount;
    public Animation m_paperPicturesAnimationUI;
    public string m_addPaperPictureAnimation;
    PicturePaper.effectType m_currentEffect = PicturePaper.effectType.Null;

    [Header("Start Cutscene Text Printing")]
    [TextArea(10,100)]
    public string m_cutsceneText;
    public GameObject m_cutscenePanel;
    public float m_printSpeed;
    public Text m_cutsceneTextArea;
    public AudioClip[] m_printSound;
    public AudioClip m_printSpaceSound;
    float m_gameHadrnesMultip;
    bool m_cutsceneEnded = false;
    int m_charID = 0;
    int m_charCount;
    bool m_cantPrint = false;
    private GameObject _skipCutsceneBtn;
    private GameObject _skipTypingBtn;
    private bool _hasSkipTypingMode = false;
    private Font _editorCutsceneFont;

    public static GameControll Instance { get; private set; }
    public static bool IsGameStarted { get; private set; } = false;
    public static event System.Action OnGameStart;


    private void OnEnable()
    {
        LocalizationManager.OnLanguageChanged += UpdateCutsceneFont;
    }

    private void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= UpdateCutsceneFont;
    }

    private void UpdateCutsceneFont()
    {
        if (m_cutsceneTextArea == null) return;
        if (_editorCutsceneFont == null) _editorCutsceneFont = m_cutsceneTextArea.font;

        if (LocalizationManager.IsJapanese && LocalizationManager.ContainsCJK(m_cutsceneText))
        {
            if (LocalizationManager.CJKFallbackFont != null)
            {
                m_cutsceneTextArea.font = LocalizationManager.CJKFallbackFont;
            }
        }
        else if (_editorCutsceneFont != null)
        {
            m_cutsceneTextArea.font = _editorCutsceneFont;
        }
    }

    private void Awake()
    {
        Instance = this;
        IsGameStarted = false;

        enemy.Clear();
        Enemy[] enm = FindObjectsOfType<Enemy>();
        enemy.AddRange(enm);
        player = FindObjectOfType<PlayerController>();
        m_videcams = FindObjectsOfType<Videcam>();
        m_spawner = GetComponent<ItemsSpawner>();    
        inventory = GetComponent<Inventory>();
        if (m_cutsceneTextArea != null)
        {
            m_cutsceneTextArea.text = "";
            UpdateCutsceneFont();
        }

        if (string.IsNullOrEmpty(m_cutsceneText))
        {
            m_cutsceneEnded = true;
            m_charCount = 0;
            if (m_cutscenePanel != null) m_cutscenePanel.SetActive(false);

            // Cek apakah ada cutscene / prolog external yang sedang atau akan berjalan
            bool hasExternalCutscene = false;
            KarhutlaStoryPrologue karhutlaPrologue = FindFirstObjectByType<KarhutlaStoryPrologue>();
            if (karhutlaPrologue != null && karhutlaPrologue.IsProloguePlaying())
            {
                hasExternalCutscene = true;
            }
            GlobalCutsceneController gcc = FindFirstObjectByType<GlobalCutsceneController>();
            if (gcc != null && gcc.IsPlaying())
            {
                hasExternalCutscene = true;
            }
            CutsceneAutoStart cas = FindFirstObjectByType<CutsceneAutoStart>();
            if (cas != null && cas.IsPendingPlay())
            {
                hasExternalCutscene = true;
            }

            if (hasExternalCutscene)
            {
                LockGameplayForCutscene();
            }
            else
            {
                StartGameGameplay();
            }
        }
        else
        {
            if (m_cutsceneTextArea != null) m_cutsceneTextArea.text = "";
            m_cutsceneText = LocalizationManager.Get(m_cutsceneText.Trim());
            m_charCount = m_cutsceneText.Length;
            m_cutsceneEnded = false;
            if (m_cutscenePanel != null) m_cutscenePanel.SetActive(true);
            InitCutsceneButtons();
            LockGameplayForCutscene();
        }
        if (m_TipText != null)
        {
            m_TipText.text = "";
            SetTipActive(false);
        }
        if (enemy != null && enemy.Count > 0)
        {
            for (int i = 0; i < enemy.Count; i++)
            {
                if (enemy[i] != null && enemy[i].gameObject != null)
                {
                    enemy[i].gameObject.SetActive(false);
                }
            }
        }
        if (enemy != null) enemy.Clear();
        PrepareGame();

    }

    private void Start()
    {
        if (m_spawner != null)
        {
            m_spawner.SpawnPictures(m_needPicturesCount);
            m_spawner.SpawnPills();
        }
        Time.timeScale = 1.0f;
        if (pausePanel != null) pausePanel.SetActive(false);
        if (enemyEyesControllPanel != null) enemyEyesControllPanel.SetActive(false);
        if (m_currentPapersCountText != null)
        {
            m_currentPapersCountText.text = m_currenPicturestCount.ToString() + "/" + m_needPicturesCount.ToString();
        }

        if (!IsGameStarted)
        {
            if (gameControllPanel != null) gameControllPanel.SetActive(false);
            ApplyMobileControllerVisibility(false);
            if (player != null) player.locked = true;
        }
    }

    private void PrepareGame()
    {
        if (PlayerPrefs.HasKey("Volume"))
        {
            AudioListener.volume = PlayerPrefs.GetFloat("Volume");
            if (volumeSlider != null) volumeSlider.value = PlayerPrefs.GetFloat("Volume");
        }
        else
        {
            AudioListener.volume = 1f;
            if (volumeSlider != null) volumeSlider.value = 1f;
        }

        if (PlayerPrefs.HasKey("Sensitivity"))
        {
            if (player != null) player.mouseSensetivity = PlayerPrefs.GetFloat("Sensitivity");
            if (sensitivitySlider != null) sensitivitySlider.value = PlayerPrefs.GetFloat("Sensitivity");
        }
        else
        {
            const float defaultSensitivity = 80f;
            if (sensitivitySlider != null)
            {
                float val = Mathf.Clamp(defaultSensitivity, sensitivitySlider.minValue, sensitivitySlider.maxValue);
                sensitivitySlider.value = val;
                if (player != null) player.mouseSensetivity = val;
            }
            else if (player != null)
            {
                player.mouseSensetivity = defaultSensitivity;
            }
        }


        if (PlayerPrefs.HasKey("ControllerType"))
        {
            int controllerType = PlayerPrefs.GetInt("ControllerType");
            if (controllerType == 0)
            {
                if (toggleJoystick != null) toggleJoystick.isOn = true;
                if (toggleTouchpad != null) toggleTouchpad.isOn = false;
            }
            else
            {
                if (toggleJoystick != null) toggleJoystick.isOn = false;
                if (toggleTouchpad != null) toggleTouchpad.isOn = true;
            }
        }
        else
        {
            // Default joystick jika belum ada setting
            if (toggleJoystick != null) toggleJoystick.isOn = true;
            if (toggleTouchpad != null) toggleTouchpad.isOn = false;
        }

        m_mobileTouchInput = true;

        if (IsGameStarted)
        {
            ApplyMobileControllerVisibility(true);
            if (gameControllPanel != null) gameControllPanel.SetActive(true);
        }
        else
        {
            ApplyMobileControllerVisibility(false);
            if (gameControllPanel != null) gameControllPanel.SetActive(false);
        }

        if (PlayerPrefs.HasKey("EnemyMode"))
        {
            int EM = PlayerPrefs.GetInt("EnemyMode");

            int i = GetEnemyModeById(EM);

            if(i != -1 && m_enemyModes[i].m_enemys != null)
            {
                for (int e = 0; e < m_enemyModes[i].m_enemys.Length; e++)
                {
                    if (m_enemyModes[i].m_enemys[e] != null && !enemy.Contains(m_enemyModes[i].m_enemys[e]))
                    {
                        enemy.Add(m_enemyModes[i].m_enemys[e]);
                    }
                }
            }else
            {
                Debug.Log("Wrong enemy mode id, cant find mode in Enemy Modes list");
            }
            
        }else
        {
            int EM = 0;

            int i = GetEnemyModeById(EM);

            if (i != -1 && m_enemyModes[i].m_enemys != null)
            {
                for (int e = 0; e < m_enemyModes[i].m_enemys.Length; e++)
                {
                    if (m_enemyModes[i].m_enemys[e] != null && !enemy.Contains(m_enemyModes[i].m_enemys[e]))
                    {
                        enemy.Add(m_enemyModes[i].m_enemys[e]);
                    }
                }
            }
            else
            {
                Debug.Log("Wrong enemy mode id, cant find mode in Enemy Modes list");
            }
        }

        // Fallback: Jika list enemy masih kosong, ambil seluruh Enemy yang ada di scene aktif
        if (enemy.Count == 0)
        {
            Enemy[] sceneEnemies = FindObjectsOfType<Enemy>();
            if (sceneEnemies != null && sceneEnemies.Length > 0)
            {
                for (int e = 0; e < sceneEnemies.Length; e++)
                {
                    if (sceneEnemies[e] != null && !enemy.Contains(sceneEnemies[e]))
                    {
                        enemy.Add(sceneEnemies[e]);
                    }
                }
            }
        }


        if (PlayerPrefs.HasKey("GameDifficulty"))
        {
            int GD = PlayerPrefs.GetInt("GameDifficulty");

            int diffId = GetDifficultyModeById(GD);

            if (diffId != -1)
            {
                for (int i = 0; i < enemy.Count; i++)
                {
                    if (enemy[i] == null) continue;
                    enemy[i].seeDistance = m_difficultyModes[diffId].m_enemySeeDistance;
                    enemy[i].enemyFOV = m_difficultyModes[diffId].m_enemyFOV;
                    enemy[i].lostTime = m_difficultyModes[diffId].m_enemyLostTime;
                    enemy[i].walkSpeed = m_difficultyModes[diffId].m_enemyMoveSpeed;
                    m_gameHadrnesMultip = m_difficultyModes[diffId].m_XP_Multiplayer;
                }
            }else
            {
                Debug.Log("Wrong difficulty mode id, cant find mode in difficulty Modes list");
            }
        }else
        {
            int GD = 0;

            int diffId = GetDifficultyModeById(GD);

            if (diffId != -1)
            {
                for (int i = 0; i < enemy.Count; i++)
                {
                    if (enemy[i] == null) continue;
                    enemy[i].seeDistance = m_difficultyModes[diffId].m_enemySeeDistance;
                    enemy[i].enemyFOV = m_difficultyModes[diffId].m_enemyFOV;
                    enemy[i].lostTime = m_difficultyModes[diffId].m_enemyLostTime;
                    enemy[i].walkSpeed = m_difficultyModes[diffId].m_enemyMoveSpeed;
                    m_gameHadrnesMultip = m_difficultyModes[diffId].m_XP_Multiplayer;
                }
            }
         
        }

        if (!IsGameStarted && enemy != null)
        {
            for (int i = 0; i < enemy.Count; i++)
            {
                if (enemy[i] != null && enemy[i].gameObject != null)
                {
                    enemy[i].gameObject.SetActive(false);
                }
            }
        }
    }

    private void Update()
    {
        ControllGame();
        UpdateStats();
        Cutscene();
    }

    private int GetEnemyModeById(int id)
    {
        for (int i = 0; i < m_enemyModes.Count; i++)
        {
            if(m_enemyModes[i].m_enemyModeId == id)
            {
                return i;
            }
        }

        return -1;
    }

    private int GetDifficultyModeById(int id)
    {
        for (int i = 0; i < m_difficultyModes.Count; i++)
        {
            if (m_difficultyModes[i].m_DifficultyModeId == id)
            {
                return i;
            }
        }

        return -1;
    }

    private void Cutscene()
    {
        if (string.IsNullOrEmpty(m_cutsceneText) || m_cutsceneEnded)
        {
            if (!m_cutsceneEnded)
            {
                m_cutsceneEnded = true;
                if (m_cutscenePanel != null) m_cutscenePanel.SetActive(false);
                if (player != null) player.locked = false;
            }
            return;
        }

        if (!m_cantPrint)
        {
            if (m_charID >= m_cutsceneText.Length)
            {
                m_cutsceneEnded = true;
                StartCoroutine(WaitCutscene());
                return;
            }

            if (m_cutsceneTextArea != null)
            {
                m_cutsceneTextArea.text = (m_cutsceneTextArea.text ?? "") + m_cutsceneText[m_charID];
            }

            if (player != null && player.AS != null)
            {
                if (!char.IsWhiteSpace(m_cutsceneText[m_charID]))
                {
                    if (m_printSound != null && m_printSound.Length > 0)
                    {
                        int r = Random.Range(0, m_printSound.Length);
                        if (m_printSound[r] != null) player.AS.PlayOneShot(m_printSound[r]);
                    }
                }
                else
                {
                    if (m_printSpaceSound != null) player.AS.PlayOneShot(m_printSpaceSound);
                }
            }

            m_charID += 1;
            m_cantPrint = true;

            if (m_charID >= m_charCount || m_charID >= m_cutsceneText.Length)
            {
                if (_hasSkipTypingMode)
                {
                    RevealCutsceneCloseButton();
                }
                else
                {
                    m_cutsceneEnded = true;
                    StartCoroutine(WaitCutscene());
                }
            }
            else
            {
                if (m_mobileTouchInput)
                {
                    bool touched = false;
                    for (var i = 0; i < Input.touchCount; ++i)
                    {
                        if (Input.GetTouch(i).phase == TouchPhase.Began)
                        {
                            touched = true;
                            break;
                        }
                    }

                    if (touched)
                    {
                        StartCoroutine(WaitCharPrintTime(0.0f));
                    }
                    else
                    {
                        StartCoroutine(WaitCharPrintTime(m_printSpeed));
                    }
                }
                else
                {
                    if (CrossPlatformInputManager.GetButton("Interact"))
                    {
                        StartCoroutine(WaitCharPrintTime(0.0f));
                    }
                    else
                    {
                        StartCoroutine(WaitCharPrintTime(m_printSpeed));
                    }
                }
            }
        }
    }

    private Transform FindChildRecursive(Transform parent, string targetName)
    {
        if (parent == null) return null;
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (child.name == targetName) return child;
            Transform found = FindChildRecursive(child, targetName);
            if (found != null) return found;
        }
        return null;
    }

    private void InitCutsceneButtons()
    {
        _skipCutsceneBtn = null;
        _skipTypingBtn = null;
        _hasSkipTypingMode = false;

        if (m_cutscenePanel == null) return;

        Transform closeTr = FindChildRecursive(m_cutscenePanel.transform, "SkipCutsceneButton");
        Transform typingTr = FindChildRecursive(m_cutscenePanel.transform, "Button_SkipTyping");
        if (closeTr != null) _skipCutsceneBtn = closeTr.gameObject;
        if (typingTr != null) _skipTypingBtn = typingTr.gameObject;

        // Jika scene memakai pola 2 tombol (TAMPILKAN SEMUA + Close/SkipCutsceneButton),
        // sembunyikan tombol close selama teks masih diketik.
        if (_skipCutsceneBtn != null && _skipTypingBtn != null)
        {
            _hasSkipTypingMode = true;
            _skipCutsceneBtn.SetActive(false);
            _skipTypingBtn.SetActive(true);
        }
    }

    private void RevealCutsceneCloseButton()
    {
        if (_skipTypingBtn != null) _skipTypingBtn.SetActive(false);
        if (_skipCutsceneBtn != null) _skipCutsceneBtn.SetActive(true);
    }

    public void SkipCutscene()
    {
        StopAllCoroutines();
        m_cutsceneEnded = true;
        if (_skipTypingBtn != null) _skipTypingBtn.SetActive(false);
        if (_skipCutsceneBtn != null) _skipCutsceneBtn.SetActive(false);
        if (m_cutsceneTextArea != null) m_cutsceneTextArea.text = m_cutsceneText ?? "";
        StartCoroutine(WaitCutscene());

        if (!toiletStarted && toiletIntro != null)
        {
            toiletStarted = true;
            toiletIntro.StartPeeSequence();
        }
    }

    /// <summary>
    /// Mempercepat / menyelesaikan typing animasi cutscene seketika tanpa menunggu selesai,
    /// sehingga pemain langsung bisa membaca keseluruhan teks cutscene lalu menutupnya via SkipCutsceneButton.
    /// </summary>
    public void CompleteCutsceneTyping()
    {
        if (m_cutsceneEnded || string.IsNullOrEmpty(m_cutsceneText)) return;

        StopAllCoroutines();
        m_cantPrint = true;
        m_charID = m_cutsceneText.Length;
        if (m_cutsceneTextArea != null)
        {
            m_cutsceneTextArea.text = m_cutsceneText;
        }
        RevealCutsceneCloseButton();
    }

    public void SetEffect(PicturePaper.effectType effectType)
    {
        if (m_currentEffect != PicturePaper.effectType.Null)
        {
            DisableCurrentEffect(m_currentEffect);
        }

        m_currentEffect = effectType;

            switch (effectType)
            {
              case PicturePaper.effectType.Null:
                break;
              case PicturePaper.effectType.AddEyePills:
                AddEyePills(1);
                    break;
                case PicturePaper.effectType.EnemyAlwaysSeePlayer:
             
                for (int i = 0; i < enemy.Count; i++)
                {
                    enemy[i].alwaysSeePlayer = true;
                }
                break;
                case PicturePaper.effectType.EnemyCall:

                for (int i = 0; i < enemy.Count; i++)
                {
                    enemy[i].CallEnemy(player.transform.position);
                }
           
                    break;
                case PicturePaper.effectType.UnlimitedStamina:
                player.m_unlimitedStamina = true;
                    break;
            case PicturePaper.effectType.Random:

                int r = Random.Range(0,3); /// random from 0 to number of effects
                switch (r)
                {
                    case 0:
                        AddEyePills(1);
                        m_currentEffect = PicturePaper.effectType.AddEyePills;
                        break;
                    case 1:
                        for (int i = 0; i < enemy.Count; i++)
                        {
                            enemy[i].alwaysSeePlayer = true;
                        }
                        m_currentEffect = PicturePaper.effectType.EnemyAlwaysSeePlayer;
                        break;
                    case 2:
                        for (int i = 0; i < enemy.Count; i++)
                        {
                            enemy[i].CallEnemy(player.transform.position);
                        }
                        m_currentEffect = PicturePaper.effectType.EnemyCall;
                        break;
                    case 3:
                        player.m_unlimitedStamina = true;
                        m_currentEffect = PicturePaper.effectType.UnlimitedStamina;
                        break;

                }
                break;

            case PicturePaper.effectType.RandomBad:

                int rb = Random.Range(0, 1); /// random from 0 to number of effects
                switch (rb)
                {
                   
                    case 0:
                        for (int i = 0; i < enemy.Count; i++)
                        {
                            enemy[i].alwaysSeePlayer = true;
                        }
                        m_currentEffect = PicturePaper.effectType.EnemyAlwaysSeePlayer;
                        break;
                    case 1:
                        for (int i = 0; i < enemy.Count; i++)
                        {
                            enemy[i].CallEnemy(player.transform.position);
                        }
                        m_currentEffect = PicturePaper.effectType.EnemyCall;
                        break;
         

                }
                break;

            }   
        
    }

    private void DisableCurrentEffect(PicturePaper.effectType effectType)
    {
        switch (effectType)
        {
            case PicturePaper.effectType.Null:
                break;

            case PicturePaper.effectType.AddEyePills:             
                break;
            case PicturePaper.effectType.EnemyAlwaysSeePlayer:
                for (int i = 0; i < enemy.Count; i++)
                {
                    enemy[i].alwaysSeePlayer = false;
                    enemy[i].ResetPatrol();
                }
                break;
            case PicturePaper.effectType.EnemyCall:
                
                break;
            case PicturePaper.effectType.UnlimitedStamina:
                player.m_unlimitedStamina = false;
                break;
            case PicturePaper.effectType.Random:
                break;
            case PicturePaper.effectType.RandomBad:
                break;

        }
    }

    private void UpdateStats()
    {
        m_eyesPillsCountText.text = m_eyesCount.ToString();
        player.m_enemySeePlayer = SomeEnemySeePlayer();
    }

    private bool SomeEnemySeePlayer()
    {
        for (int i = 0; i < enemy.Count; i++)
        {
            if (enemy[i].seePlayer)
            {
                return true;
            }
        }

        return false;
    }

    public void AddPaperPicture()
    {
        m_currenPicturestCount += 1;
        m_paperPicturesAnimationUI.Play(m_addPaperPictureAnimation);
        m_currentPapersCountText.text = m_currenPicturestCount.ToString() + "/" + m_needPicturesCount.ToString();
    }

    public void AddEyePills(int cnt)
    {
        m_eyesCount += cnt;
        m_eyesPillsAnimationUI.Play(m_addEyesPillsAnimation);
    }

    public void ChangePaperPictureIcon()
    {
        m_currentPicture.sprite = m_nextPicture;
    }

    private void ControllGame()
    {
        if (!IsGameStarted) return;

        if(CrossPlatformInputManager.GetButtonDown("Pause"))
        {
            PauseGame();
        }


        if (m_isOnEnemyEyesView)
        {
           if(m_currentWatchTime >= m_maxWatchTime)
            {
                SetEnemyEyes();
            }else
            {
                m_currentWatchTime += Time.deltaTime;
            }
        }
    }

    public void SetSecurityCamerasChange(int id)
    {
        if(m_videcams.Length > 1)
        {
            if (id > 0)
            {
                if (m_currentVidecam + 1 < m_videcams.Length)
                {
                    m_videcams[m_currentVidecam].m_camera.SetActive(false);
                    m_currentVidecam += 1;
                    m_videcams[m_currentVidecam].m_camera.SetActive(true);
                    m_videcamRoomNameText.text = LocalizationManager.Get("CAMERA") + " " + LocalizationManager.Get(m_videcams[m_currentVidecam].m_cameraRoonName);
                }
                else
                {
                    m_videcams[m_currentVidecam].m_camera.SetActive(false);
                    m_currentVidecam = 0;
                    m_videcams[m_currentVidecam].m_camera.SetActive(true);
                    m_videcamRoomNameText.text = LocalizationManager.Get("CAMERA") + " " + LocalizationManager.Get(m_videcams[m_currentVidecam].m_cameraRoonName);
                }
            }
            else

            {
                if (m_currentVidecam > 0)
                {
                    m_videcams[m_currentVidecam].m_camera.SetActive(false);
                    m_currentVidecam -= 1;
                    m_videcams[m_currentVidecam].m_camera.SetActive(true);
                    m_videcamRoomNameText.text = LocalizationManager.Get("CAMERA") + " " + LocalizationManager.Get(m_videcams[m_currentVidecam].m_cameraRoonName);
                }
                else
                {
                    m_videcams[m_currentVidecam].m_camera.SetActive(false);
                    m_currentVidecam = m_videcams.Length - 1;
                    m_videcams[m_currentVidecam].m_camera.SetActive(true);
                    m_videcamRoomNameText.text = LocalizationManager.Get("CAMERA") + " " + LocalizationManager.Get(m_videcams[m_currentVidecam].m_cameraRoonName);
                }
            }
        }

        AudioSource.PlayClipAtPoint(m_videcamChangeSound,m_videcams[m_currentVidecam].transform.position);
    }

    public void SetSecurityCameras()
    {
        
            if (!m_isOnSecurityCamerasView)
            {
               if (m_videcams.Length > 0 && !player.locked)
               {
                gameControllPanel.SetActive(false);
                videcamControllPanel.SetActive(true);
                m_currentVidecam = 0;
                m_isOnSecurityCamerasView = true;
                player.locked = true;
                player.cameraTransform.gameObject.SetActive(false);
                m_videcams[m_currentVidecam].m_camera.SetActive(true);
                AudioSource.PlayClipAtPoint(m_videcamOnSound, m_videcams[m_currentVidecam].transform.position);
                m_videcamRoomNameText.text = LocalizationManager.Get("CAMERA") + " " + LocalizationManager.Get(m_videcams[m_currentVidecam].m_cameraRoonName);
               }
            }
            else
            {
                AudioSource.PlayClipAtPoint(m_videcamOffSound, player.transform.position);
                gameControllPanel.SetActive(true);
                videcamControllPanel.SetActive(false);
                m_isOnSecurityCamerasView = false;
                player.locked = false;
                player.cameraTransform.gameObject.SetActive(true);
                m_videcams[m_currentVidecam].m_camera.SetActive(false);
            }
        
    }

    public void SetEnemyEyes()
    {
        if(!m_isOnEnemyEyesView && !player.locked)
        {
            if (m_eyesCount > 0)
            {
                m_eyesCount -= 1;
                gameControllPanel.SetActive(false);
                enemyEyesControllPanel.SetActive(true);
                m_currentWatchTime = 0;
                m_isOnEnemyEyesView = true;
                player.locked = true;
                player.cameraTransform.gameObject.SetActive(false);
                int eID = GetNearestEnemy();
                enemy[eID].m_enemyHeadCamera.SetActive(true);
            }
        }else
        {
            gameControllPanel.SetActive(true);
            enemyEyesControllPanel.SetActive(false);
            m_currentWatchTime = 0;
            m_isOnEnemyEyesView = false;
            player.locked = false;
            player.cameraTransform.gameObject.SetActive(true);
            for (int i = 0; i < enemy.Count; i++)
            {
                enemy[i].m_enemyHeadCamera.SetActive(false);
            }
           
        }
    }

    int GetNearestEnemy()
    {
        float dist = 90000f;
        int enemyId = 0;

        for (int i = 0; i < enemy.Count; i++)
        {
            float dist2 = Vector3.Distance(enemy[i].transform.position ,player.transform.position);
            if(dist2 < dist)
            {
                dist = dist2;
                enemyId = i;
            }
        }

        return enemyId;
    }

    public void PauseGame()
    {
        
            if (!pause)
            {
               if (!player.lockedByDying)
               {
                pause = true;
                if (pausePanel != null)
                {
                    pausePanel.transform.SetAsLastSibling();
                    pausePanel.SetActive(true);
                }
                Time.timeScale = 0.0f;
                player.locked = true;
               }

            }
            else
            {
            
                pause = false;
                pausePanel.SetActive(pause);
                Time.timeScale = 1.0f;
                player.locked = false;
            
            }
        
    }

    public void GameOver()
    {
       
        gameOverPanel.SetActive(true);

        if (interstitialAds != null)
            interstitialAds.ShowInterstitial();
    }

    public void GameWin()
    {

        
        gameControllPanel.SetActive(false);
        gameWinPanel.SetActive(true);
        player.locked = true;
        player.lockedByDying = true;
        for (int i = 0; i < enemy.Count; i++)
        {
            enemy[i].gameObject.SetActive(false);
        }
        if (interstitialAds != null)
            interstitialAds.ShowInterstitial();
     
    }

    private string GetLocalizedItemName(int itemId)
    {
        if (inventory == null || inventory.m_itemsDatabase == null || inventory.m_itemsDatabase.Items == null)
        {
            return string.Empty;
        }

        int dbIndex = inventory.m_itemsDatabase.GetItemInDatabaseByID(itemId);
        if (dbIndex >= 0 && dbIndex < inventory.m_itemsDatabase.Items.Count)
        {
            return LocalizationManager.Get(inventory.m_itemsDatabase.Items[dbIndex].name);
        }

        if (itemId >= 0 && itemId < inventory.m_itemsDatabase.Items.Count)
        {
            return LocalizationManager.Get(inventory.m_itemsDatabase.Items[itemId].name);
        }

        return string.Empty;
    }

    private void SetTipActive(bool active)
    {
        if (m_TipText == null) return;
        Transform parent = m_TipText.transform.parent;
        if (parent != null && parent.name.Equals("TipText", System.StringComparison.OrdinalIgnoreCase))
        {
            parent.gameObject.SetActive(active);
            if (active) m_TipText.gameObject.SetActive(true);
        }
        else
        {
            m_TipText.gameObject.SetActive(active);
        }
    }

    public void ShowTip(int itemId, int type) /// type 0 - need item, 1 - door damaged, 2 - locked, 3 - find papers, 4 - use item, 5 - no power, 6 - picked up
    {
        string tipMessage = null;

        if (type == 0)
            tipMessage = LocalizationManager.Get("TIP_YOU_NEED") + GetLocalizedItemName(itemId);
        else if (type == 1)
            tipMessage = LocalizationManager.Get("TIP_DOOR_DAMAGED");
        else if (type == 3)
            tipMessage = LocalizationManager.Get("TIP_FIND_PAPERS");
        else if (type == 4)
            tipMessage = LocalizationManager.Get("TIP_USE") + GetLocalizedItemName(itemId);
        else if (type == 5)
            tipMessage = LocalizationManager.Get("TIP_NO_POWER");
        else if (type == 6)
            tipMessage = LocalizationManager.Get("TIP_PICKED_UP") + GetLocalizedItemName(itemId);

        if (string.IsNullOrEmpty(tipMessage)) return;

        ShowCustomTip(tipMessage);
    }

    public void ShowCustomTip(string customMessage)
    {
        if (string.IsNullOrEmpty(customMessage)) return;

        string tipMessage = LocalizationManager.Get(customMessage);

        // Jika UnifiedSubtitleUI tersedia (CANVAS_NPC_SUBTITLE), tampilkan di subtitle putih berantrean (FIFO)
        UnifiedSubtitleUI unified = UnifiedSubtitleUI.GetOrFind();
        if (unified != null)
        {
            SetTipActive(false);
            unified.EnqueuePlayerSubtitle(tipMessage, m_TipShowTime);
            return;
        }

        StopCoroutine(WaitForTip());
        SetTipActive(true);
        if (m_TipText != null)
        {
            m_TipText.text = tipMessage;
            LocalizationManager.EnsureFontForLanguage(m_TipText);
        }
        StartCoroutine(WaitForTip());
    }

    public void ResetPlayerStates()
    {
        if (m_isOnEnemyEyesView)     
        {
            gameControllPanel.SetActive(true);
            enemyEyesControllPanel.SetActive(false);
            m_currentWatchTime = 0;
            m_isOnEnemyEyesView = false;
            player.locked = false;
            player.cameraTransform.gameObject.SetActive(true);
            for (int i = 0; i < enemy.Count; i++)
            {
                enemy[i].m_enemyHeadCamera.SetActive(false);
            }

        }


        if(m_isOnSecurityCamerasView)
        {
            AudioSource.PlayClipAtPoint(m_videcamOffSound, player.transform.position);
            gameControllPanel.SetActive(true);
            videcamControllPanel.SetActive(false);
            m_isOnSecurityCamerasView = false;
            player.locked = false;
            player.cameraTransform.gameObject.SetActive(true);
            m_videcams[m_currentVidecam].m_camera.SetActive(false);
        }









    }

    public void MainMenuExit(int type)
    {
        if (type == 0)
        {
            PlayerPrefs.SetString("GameLevel", m_mainMenuSceneName);
            SceneManager.LoadScene(m_loadingSceneName);
        }

        if(type == 1) //// Game Over
        {
            PlayerPrefs.SetInt("ReturnFromGame", 1);
            PlayerPrefs.SetInt("CollectedPictures", m_currenPicturestCount);
            float plusXP = m_currenPicturestCount * calculation_picture_lose;
            plusXP = plusXP * m_gameHadrnesMultip;
            int xp = Mathf.RoundToInt(plusXP);
            PlayerPrefs.SetInt("PLUS_XP", xp);
            PlayerPrefs.SetString("GameLevel", m_mainMenuSceneName);
            SceneManager.LoadScene(m_loadingSceneName);
        }


        if (type == 2) //// Game Win
        {
            PlayerPrefs.SetInt("ReturnFromGame", 1);
            PlayerPrefs.SetInt("CollectedPictures", m_currenPicturestCount);
            float plusXP = m_currenPicturestCount * calculation_picture_win;
            plusXP = plusXP * m_gameHadrnesMultip;
            int xp = Mathf.RoundToInt(plusXP);
            PlayerPrefs.SetInt("PLUS_XP", xp);
            PlayerPrefs.SetString("GameLevel", m_mainMenuSceneName);
            SceneManager.LoadScene(m_loadingSceneName);
        }
    }

    public void ScreenFade(int state)
    {
        if(state == 0)
        {
            fadeScreen.Play(fadeOutAnimName);
        }

        if(state == 1)
        {
            fadeScreen.Play(fadeInAnimName);
        }

        if(state == 2)
        {
           
            StartCoroutine(WaitKillAnim(1.2f));
        }

    }

    IEnumerator WaitForTip()
    {

        yield return new WaitForSeconds(m_TipShowTime);
        m_TipText.text = "";
        SetTipActive(false);

    }

    private IEnumerator WaitKillAnim(float killTime)
    {
        yield return new WaitForSeconds(killTime);
        fadeScreen.Play(fadeInAnimName);
        StartCoroutine(WaitFadeAnim(fadeInAnimName));
    }

    private IEnumerator WaitCharPrintTime(float speed)
    {
        yield return new WaitForSeconds(speed);
        m_cantPrint = false;

    }

    private IEnumerator WaitCutscene()
    {
        yield return new WaitForSeconds(1f);
        if (fadeScreen != null && !string.IsNullOrEmpty(fadeOutAnimName) && fadeScreen[fadeOutAnimName] != null)
        {
            fadeScreen.Play(fadeOutAnimName);
        }

        StartGameGameplay();

        // 👉 mulai toilet scene
        if (!toiletStarted && toiletIntro != null)
        {
            toiletStarted = true;
            toiletIntro.StartPeeSequence();
        }
    }

    /// <summary>
    /// Kunci gameplay (player, mobile controller, in-game HUD, musuh) selama cutscene aktif.
    /// </summary>
    public void LockGameplayForCutscene()
    {
        IsGameStarted = false;

        if (player != null)
        {
            player.locked = true;
        }

        if (gameControllPanel != null)
        {
            gameControllPanel.SetActive(false);
        }

        ApplyMobileControllerVisibility(false);

        if (enemy != null)
        {
            for (int i = 0; i < enemy.Count; i++)
            {
                if (enemy[i] != null && enemy[i].gameObject != null)
                {
                    enemy[i].gameObject.SetActive(false);
                }
            }
        }
    }

    private bool hasInvokedGameStart = false;

    /// <summary>
    /// Mulai gameplay resmi saat seluruh cutscene selesai:
    /// Membuka kontrol pergerakan player, mengaktifkan HUD in-game & mobile joystick, dan mengaktifkan musuh.
    /// </summary>
    public void StartGameGameplay()
    {
        bool wasStarted = IsGameStarted;
        IsGameStarted = true;
        m_cutsceneEnded = true;

        if (m_cutscenePanel != null)
        {
            m_cutscenePanel.SetActive(false);
        }

        // Buka kontrol player
        if (player != null)
        {
            player.locked = false;
            player.enabled = true;
        }

        // Tampilkan HUD In-Game
        if (gameControllPanel != null)
        {
            gameControllPanel.SetActive(true);
        }

        // Tampilkan mobile controller
        ApplyMobileControllerVisibility(true);

        // Aktifkan musuh
        if (enemy != null)
        {
            for (int i = 0; i < enemy.Count; i++)
            {
                if (enemy[i] != null && enemy[i].gameObject != null)
                {
                    enemy[i].gameObject.SetActive(true);
                }
            }
        }

        if (!wasStarted && !hasInvokedGameStart)
        {
            hasInvokedGameStart = true;
            OnGameStart?.Invoke();
        }
        Debug.Log("[GameControll] Game gameplay resmi dimulai!");
    }

    /// <summary>
    /// Atur visibilitas mobile joystick atau touchpad controller.
    /// </summary>
    public void ApplyMobileControllerVisibility(bool visible)
    {
        // Pastikan parent container MobileControll selalu aktif saat visible = true
        if (joystickController != null && joystickController.transform.parent != null)
        {
            GameObject parentContainer = joystickController.transform.parent.gameObject;
            if (parentContainer.name.Contains("Mobile") || parentContainer.name.Contains("Control"))
            {
                parentContainer.SetActive(visible && m_mobileTouchInput);
            }
        }
        else if (touchpadController != null && touchpadController.transform.parent != null)
        {
            GameObject parentContainer = touchpadController.transform.parent.gameObject;
            if (parentContainer.name.Contains("Mobile") || parentContainer.name.Contains("Control"))
            {
                parentContainer.SetActive(visible && m_mobileTouchInput);
            }
        }

        if (!visible || !m_mobileTouchInput)
        {
            if (joystickController != null) joystickController.SetActive(false);
            if (touchpadController != null) touchpadController.SetActive(false);
            return;
        }

        int controllerType = PlayerPrefs.GetInt("ControllerType", 0);
        if (controllerType == 0)
        {
            if (joystickController != null) joystickController.SetActive(true);
            if (touchpadController != null) touchpadController.SetActive(false);
        }
        else
        {
            if (joystickController != null) joystickController.SetActive(false);
            if (touchpadController != null) touchpadController.SetActive(true);
        }
    }

    private IEnumerator WaitFadeAnim(string name)
    {
        yield return new WaitForSeconds(fadeScreen[name].length);
        GameOver();
        
    }

    public void ConfigureApply()
    {
        if (volumeSlider != null)
        {
            PlayerPrefs.SetFloat("Volume", volumeSlider.value);
            AudioListener.volume = PlayerPrefs.GetFloat("Volume");
        }

        if (sensitivitySlider != null)
        {
            PlayerPrefs.SetFloat("Sensitivity", sensitivitySlider.value);
            if (player != null)
            {
                player.mouseSensetivity = PlayerPrefs.GetFloat("Sensitivity");
            }
        }

        // === Save Controller Type ===
        if (toggleJoystick != null)
        {
            int controllerType = toggleJoystick.isOn ? 0 : 1;
            PlayerPrefs.SetInt("ControllerType", controllerType);
            m_mobileTouchInput = true;

            if (joystickController != null) joystickController.SetActive(controllerType == 0);
            if (touchpadController != null) touchpadController.SetActive(controllerType == 1);

            // === Paksa joystick untuk reset setelah aktif ===
            if (controllerType == 0 && joystickController != null)
            {
                var js = joystickController.GetComponent<JoystickControll>();
                if (js != null)
                {
                    js.enabled = false;  // matikan dulu
                    js.enabled = true;   // nyalakan lagi agar OnEnable() dipanggil ulang
                }
            }
        }

        PlayerPrefs.Save();
    }

}


