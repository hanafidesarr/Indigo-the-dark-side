using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;

/// <summary>
/// Mengatur Alur Cerita & Prolog untuk Episode Karthulia:
/// 1. Setelah cutscene pembuka selesai, player LANGSUNG BISA DIKONTROL bergerak bebas.
/// 2. Di dekat shelter awal, terdapat Api Unggun Besar yang membara hangat menerangi hutan.
/// 3. Player berjalan menyusuri jalan setapak menuju Trigger 1 (Cuaca Buruk).
/// 4. Saat Trigger 1 tersentuh:
///    - Kilat menyambar terang (White screen flash + directional light surge)
///    - Suara guntur menggelegar
///    - Hujan tiba-tiba turun deras (Heavy Rain Particle System & Audio aktif seketika!)
///    - Monolog batin badai & pembaruan objektif misi.
/// 5. Player lanjut berlari menuju Trigger 2 di bibir jurang (tebing terjal 13 meter).
/// 6. Saat Trigger 2 tersentuh:
///    - Kontrol terkunci, monolog panik, suara longsor, kamera menunduk ke jurang gelap.
///    - Layar Fade to Black.
///    - Hujan & badai dihentikan.
///    - Terrain berganti dari Hutan ke Desa.
///    - Pencahayaan berganti dari Malam Badai ke Siang Hari Berasap Gambut.
///    - Player terbangun di desa, fade in, monolog baru & objektif desa.
/// </summary>
[DefaultExecutionOrder(-100)]
public class KarhutlaStoryPrologue : MonoBehaviour
{
    [Header("=== PLAYER REFERENCES ===")]
    public PlayerController playerController;
    public Camera playerCamera;
    public Transform playerTransform;

    [Header("=== OBJECTS & TRIGGERS ===")]
    [Tooltip("Cutscene Opening HT duduk di depan api unggun (gaya Fears to Fathom)")]
    public GlobalCutsceneController openingHTCutscene;

    [Tooltip("Objek Gunting Rantai (otomatis dicari berdasarkan nama 'Item_Cutter_Kemah')")]
    public GameObject cutterItemObject;

    [Tooltip("Aktifkan Opening HT otomatis setelah cutscene teks bawaan selesai")]
    public bool enableOpeningHTCutscene = true;

    [Tooltip("Placeholder Shelter tempat player berteduh di awal")]
    public GameObject shelterObject;

    [Tooltip("Api unggun besar dengan api berkobar")]
    public GameObject campfireObject;

    [Tooltip("Trigger 1: Di jalan setapak hutan (Memicu kilat & hujan deras)")]
    public Collider stormWeatherTrigger;

    [Tooltip("Trigger 2: Di tepi tebing/jurang (Memicu jatuh & transisi ke desa)")]
    public Collider cliffTrigger;

    [Tooltip("Titik tujuan player terbangun di desa setelah jatuh")]
    public Transform villageSpawnPoint;

    [Header("=== WEATHER & RAIN SYSTEM ===")]
    [Tooltip("Sistem partikel hujan deras")]
    public ParticleSystem rainParticleSystem;

    [Tooltip("Audio source untuk suara hujan deras mengguyur")]
    public AudioSource rainAudioSource;

    [Tooltip("Efek tetesan air hujan pada POV kamera / layar screen player")]
    public CameraRainDropsOverlay cameraRainDrops;

    [Header("=== DUAL TERRAIN SWITCHING ===")]
    [Tooltip("Terrain Hutan (Malam Badai)")]
    public GameObject terrainHutan;

    [Tooltip("Terrain Desa (Siang Asap Gambut)")]
    public GameObject terrainDesa;

    [Header("=== UI REFERENCES (Auto-Created if empty) ===")]
    public Canvas storyCanvas;
    public CanvasGroup lightningFlashPanel;
    public CanvasGroup fadeBlackPanel;
    public Text monologueText;
    public Text objectiveText;

    [Header("=== BEAT 1.1: FLASHLIGHT, EVENT PERSIMPANGAN & KUNTILANAK 2D ===")]
    [Tooltip("Objek Flashlight Item di shelter/pos (otomatis diletakkan di atas box agar mudah diambil)")]
    public GameObject flashlightItemObject;

    [Tooltip("Audio tangisan anak kecil lirih untuk EventStartStopTrigger persimpangan (default: female-crying-softly-268484.mp3 dengan pitch anak kecil)")]
    public AudioClip weepingSound;

    [Tooltip("Pitch audio tangisan persimpangan agar terdengar seperti anak kecil (1.28 untuk clip default, 1.0 jika memakai rekaman anak kecil asli)")]
    [Range(0.75f, 1.6f)]
    public float childWeepingPitch = 1.28f;

    [Header("=== BEAT 1.5: PENAMPAKAN HANTU ANAK KECIL DI BIBIR JURANG ===")]
    [Tooltip("Aktifkan momen kilat & penampakan Hantu Anak Kecil di bibir tebing tepat sebelum Anwar jatuh ke jurang")]
    public bool enableCliffChildGhostScare = true;

    [Tooltip("Prefab/Model Hantu Anak Kecil untuk bibir jurang (jika kosong, otomatis clone dari objek 'Ghost girl' / YoungMarceline_Horror)")]
    public GameObject cliffChildGhostPrefab;

    [Tooltip("Audio jumpscare sting saat Hantu Anak Kecil menoleh di bibir jurang (otomatis fallback jika kosong)")]
    public AudioClip cliffChildScareSfx;

    [Tooltip("Jarak wajah Hantu Anak Kecil tepat di depan kamera Anwar saat jumpscare bibir jurang (meter, ~0.40m = sangat dekat di depan wajah)")]
    [Range(0.25f, 1.5f)]
    public float cliffChildCloseUpDistance = 0.40f;

    [Tooltip("Pengali skala Hantu Anak Kecil saat jumpscare close-up agar wajah seramnya memenuhi layar")]
    [Range(0.8f, 2.5f)]
    public float cliffChildCloseUpScale = 1.45f;

    [Tooltip("Penyesuaian vertikal tambahan posisi wajah Ghost Girl (meter; positif = lebih tinggi, negatif = lebih rendah)")]
    [Range(-1.0f, 1.0f)]
    public float cliffChildFaceHeightOffset = 0f;

    [Tooltip("Durasi momen kaget wajah Hantu Anak Kecil tepat di depan wajah Anwar sebelum tanah amblas & jatuh (detik)")]
    [Range(0.5f, 2.5f)]
    public float cliffChildScareDuration = 0.95f;

    [Tooltip("Sprite Kuntilanak 2D untuk penampakan di EventStartStopTrigger persimpangan (default: Assets/CUSTOM/Image/kuntilanak-2d.png)")]
    public Sprite distantKuntilanakSprite;

    [Tooltip("EventStartStopTrigger existing: Start di persimpangan (tangisan mulai), Stop setelah gerbang (stop audio)")]
    public EventStartStopTrigger intersectionWeepingEvent;

    [Tooltip("Event Penampakan Kuntilanak 2D di dekat Rumah Warga Desa (otomatis aktif saat masuk Desa)")]
    public GameObject villageKuntilanakEvent;

    [Tooltip("Audio jumpscare Kuntilanak singkat di persimpangan hutan (default: Assets/CUSTOM/Sfx/kuntilanak (mp3cut.net).mp3)")]
    public AudioClip villageKuntilanakSfx;

    [Header("=== BEAT 1.2A: TRIGGER AREA KEMUNCULAN PAK BAYU & ANTI POP-IN ===")]
    [Tooltip("Jika aktif, Pak Bayu disembunyikan di awal sampai player menyentuh area trigger eksplorasi")]
    public bool requireExplorationTriggerForPakBayu = true;

    [Tooltip("Cube Trigger Area yang memicu HT Pak Bayu & memunculkan Pak Bayu (otomatis dibuat jika kosong)")]
    public Collider pakBayuAppearanceTrigger;

    [Tooltip("Opsional: Titik spawn Pak Bayu di tenda. Jika kosong, Pak Bayu muncul di posisinya saat ini di Scene")]
    public Transform pakBayuSpawnPoint;

    [Tooltip("Tempelkan otomatis posisi Y Pak Bayu ke permukaan Terrain saat muncul")]
    public bool snapPakBayuSpawnToTerrain = true;

    [Tooltip("Cegah Pak Bayu muncul tiba-tiba di depan pandangan kamera player (Anti Pop-in)")]
    public bool enableAntiPopIn = true;

    [Tooltip("Jarak minimal dari player agar Pak Bayu dianggap aman langsung muncul")]
    public float minSafeSpawnDistance = 10f;

    [Tooltip("Sudut pandang kamera (derajat) yang dianggap sedang melihat titik spawn")]
    public float antiPopInViewAngle = 65f;

    [Tooltip("Jika titik spawn terhalang objek/tenda/bukit, tetap dianggap aman untuk muncul")]
    public bool checkLineOfSightOcclusion = true;

    [Tooltip("Layer penghalang untuk cek Line-of-Sight Anti Pop-in")]
    public LayerMask antiPopInObstacleMask = ~0;

    [Tooltip("Batas waktu maksimal menunggu kondisi Anti Pop-in agar tidak pernah softlock (detik)")]
    public float maxAntiPopInWaitTime = 4f;

    [Header("=== HT PAK BAYU (SETELAH TRIGGER AKTIF) ===")]
    [Tooltip("Cutscene HT saat Pak Bayu menghubungi player dan memberi tahu posisinya di tenda (otomatis dibuat jika kosong)")]
    public GlobalCutsceneController pakBayuHTCutscene;

    [Tooltip("Kunci gerakan player selama mendengarkan HT Pak Bayu (matikan jika ingin player tetap bebas jalan)")]
    public bool lockPlayerDuringPakBayuHT = false;

    [Tooltip("Opsional: Audio kresek HT Pak Bayu (fallback ke kresek radio prosedural jika kosong)")]
    public AudioClip pakBayuHTStaticClip;

    [Header("=== BEAT 1.2B: REKAN SHIFT & LONGSOR AREA TONG ===")]
    [Tooltip("NPC Rekan Shift (otomatis dibuat jika belum ada; posisikan di tenda jika diinginkan)")]
    public NPCWandererDialogue partnerShiftNpc;

    [Tooltip("Daftar Waypoint berurutan yang dilewati Pak Bayu dari tenda menuju titik longsor (agar tidak menembus objek)")]
    public List<Transform> partnerWalkWaypoints = new List<Transform>();

    [Tooltip("Jumlah titik waypoint awal yang otomatis dibuatkan jika daftar waypoint masih kosong")]
    public int defaultPartnerWaypointCount = 4;

    [Tooltip("Kecepatan jalan Pak Bayu saat mengikuti waypoint menuju area longsor")]
    public float partnerWalkSpeed = 2.3f;

    [Tooltip("Kecepatan putar badan Pak Bayu saat berbelok mengikuti waypoint")]
    public float partnerTurnSpeed = 6f;

    [Tooltip("Jarak toleransi dianggap sudah mencapai satu titik waypoint")]
    public float waypointReachDistance = 0.6f;

    [Tooltip("Batas waktu maksimal perjalanan Pak Bayu melewati seluruh waypoint sebelum longsor (detik)")]
    public float maxPartnerWalkDuration = 30f;

    [Tooltip("Tempelkan otomatis ketinggian kaki Pak Bayu ke Terrain saat berjalan")]
    public bool snapPartnerWalkToTerrain = true;

    [Tooltip("Tampilkan garis & bola gizmo jalur waypoint Pak Bayu di Scene View")]
    public bool drawWaypointGizmos = true;

    [Tooltip("Warna garis gizmo jalur waypoint Pak Bayu")]
    public Color waypointGizmoColor = new Color(0.25f, 1f, 0.55f, 0.9f);

    [Tooltip("Titik tujuan akhir rekan shift berjalan ke arah area tong sebelum longsor")]
    public Transform partnerTongDestination;

    [Tooltip("Objek gundukan tanah/batu longsoran yang menutup jalan keluar dekat tong setelah teriakan")]
    public GameObject landslideBlockerObject;

    [Tooltip("Cutscene dialog Player <-> Pak Bayu di depan longsoran (terpicu otomatis saat player mendekat setelah longsor)")]
    public GlobalCutsceneController pakBayuCheckCutscene;

    [Tooltip("Audio erangan Pak Bayu dari balik longsoran (default: PanicBreath.wav, fallback erangan prosedural)")]
    public AudioClip partnerGroanSound;

    [Tooltip("Audio teriakan pria rekan shift saat tertimbun longsor (default: male-scream-85294.mp3)")]
    public AudioClip partnerScreamSound;

    [Tooltip("Model 3D karakter Pak Bayu (default: Assets/CUSTOM/Scenes/Karthulia/Character/police-officer/police-officer.fbx)")]
    public GameObject partnerModelPrefab;

    [Tooltip("Material karakter Pak Bayu (Built-in RP, otomatis dibuat dari textures/lapd1.png)")]
    public Material partnerModelMaterial;

    [Tooltip("Animator Controller karakter Pak Bayu (otomatis dibuat dari animasi di dalam police-officer.fbx)")]
    public RuntimeAnimatorController partnerAnimatorController;

    [Tooltip("Tampilkan kotak visual ungu transparan Trigger di persimpangan hutan (hanya untuk debug Editor — otomatis mati di Mobile build)")]
    public bool showKuntilanakTriggerVisual = false;

    [Header("=== AUDIO REFERENCES ===")]
    public AudioSource audioSource;
    public AudioClip thunderSound;
    public AudioClip rainLoopSound;
    public AudioClip landslideSound;
    public AudioClip chainUnlockSound;

    [Header("=== STORY NARRATIVE TEXTS ===")]
    [TextArea(2, 4)]
    public string monologueInitial = "Tunggu... suara tangisan anak kecil dari arah Blok Timur? Jangan-jangan ada anak warga yang tersesat... Aku harus memeriksanya!";

    [TextArea(2, 4)]
    public string monologueStorm = "Sial! Tangisan tadi mendadak hilang, dan sekarang petir serta hujan turun deras sekali! Aku harus cepat cari tempat berteduh!";

    [TextArea(2, 4)]
    public string monologueCliff = "A-anak kecil?! Tunggu... tanahnya amblas?! JURAANG...!! AARGH!";

    [TextArea(2, 4)]
    public string monologueWakeUpVillage = "Unghh... Di mana... aku...? Kenapa jadi siang hari...?";

    public string missionObjectiveFlashlight = "Ambil senter dinas di atas box Pos Blok 2";
    public string missionObjectiveExploreBeforePakBayu = "Eksplorasi area sekitar terlebih dahulu";
    public string monologueExploreBeforePakBayu = "HT masih mati total... Sebaiknya aku periksa area sekitar dulu sebelum mencari Pak Bayu.";
    public string missionObjectiveMeetPakBayuAtTent = "Temui Pak Bayu di tenda";
    public string missionObjectiveMeetPartner = "Temui Pak Bayu di pertigaan bukit";
    public string missionObjectiveApproachLandslide = "Dekati longsoran & periksa kondisi Pak Bayu!";
    public string missionObjectiveFindCutter = "Cari gunting rantai untuk membuka gerbang Blok Timur";
    public string missionObjectiveCutGate = "Potong rantai gerbang Blok Timur untuk mencari pertolongan!";
    public string missionObjective1 = "Susuri jalan setapak menuju Blok Timur";
    public string monologueAfterFlashlight = "HT masih mati total... Sebaiknya aku temui Pak Bayu di pertigaan bukit dulu.";
    public string monologuePakBayuLandslide = "TIDAK!! Teriakan itu... LONGSOR?! Pak Bayu...! Aku harus cepat cek ke arah area tong!";
    public string missionObjectiveStorm = "Cari tempat berteduh dari hujan badai!";
    public string missionObjective2 = "Bangkit dari dipan dan temui warga desa ini";

    [Header("=== TIMING & ANIMATION SETTINGS ===")]
    public float flashDuration = 0.25f;
    public float lookDownAngle = 60f;
    public float lookDownDuration = 0.8f;
    public float fadeDuration = 1.0f;

    [System.Serializable]
    public class CliffFallCreditSlide
    {
        [Tooltip("Teks judul / baris utama")]
        public string headerText = "";
        [Tooltip("Teks subjudul / keterangan di bawah judul (opsional)")]
        [TextArea(1, 3)]
        public string subText = "";
        [Tooltip("Total durasi tampilan slide ini (detik)")]
        public float duration = 3.3f;
        [Tooltip("Durasi fade in teks (detik)")]
        public float fadeInTime = 0.6f;
        [Tooltip("Durasi fade out teks (detik)")]
        public float fadeOutTime = 0.6f;
        [Tooltip("Ukuran font teks utama")]
        public int headerFontSize = 54;
        [Tooltip("Ukuran font teks subjudul")]
        public int subFontSize = 28;
        [Tooltip("Warna teks utama")]
        public Color headerColor = Color.white;
        [Tooltip("Warna teks subjudul")]
        public Color subColor = new Color(0.88f, 0.88f, 0.88f, 1f);
    }

    [Header("=== CLIFF FALL CREDITS & MUSIC (FALLING TITLE SEQUENCE) ===")]
    [Tooltip("Aktifkan credits & musik sambil player terus terjatuh (kaki tetap terlihat sebelum fade hitam akhir)")]
    public bool enableFallingCreditsSequence = true;

    [Tooltip("Opsional: Model 3D kaki/badan player yang ditampilkan khusus saat jatuh agar kaki terlihat di bawah kamera")]
    public GameObject playerFallingLegsObject;

    [Tooltip("Kecepatan jatuh ke bawah pada benturan awal (m/detik)")]
    public float cliffFallSpeed = 6.5f;

    [Tooltip("Kecepatan meluncur maju pada benturan awal (m/detik)")]
    public float cliffFallForwardSpeed = 2.0f;

    [Tooltip("Faktor pelambatan gerak jatuh saat credits tampil (0.2 - 0.5 memberi efek slow-motion dramatis & anti-pusing)")]
    [Range(0.05f, 1f)]
    public float cliffCreditsSlowMoFactor = 0.32f;

    [Tooltip("Durasi jatuh kencang awal sebelum teks credits mulai masuk (detik)")]
    public float cliffInitialImpactDuration = 2.0f;

    [Tooltip("Tingkat gelap semi-transparan selama credits agar kaki & jurang tetap terlihat tapi teks mudah dibaca")]
    [Range(0f, 0.85f)]
    public float cliffCreditsOverlayAlpha = 0.38f;

    [Tooltip("Durasi fade to black penuh di akhir credits sebelum pindah ke Desa (detik)")]
    public float cliffEndFadeToBlackDuration = 1.8f;

    [Tooltip("Pengali durasi seluruh slide credits (1.0 = normal sesuai durasi tiap slide, 1.5 = 1.5x lebih lama)")]
    [Range(0.25f, 3f)]
    public float cliffCreditsDurationMultiplier = 1.0f;

    [Tooltip("Jeda layar hitam total setelah fade to black sebelum terbangun di dipan desa (detik)")]
    public float cliffCreditsBlackoutHold = 1.0f;

    [Tooltip("Musik sinematik yang diputar selama jatuh & credits")]
    public AudioClip cliffCreditsMusicClip;

    [Tooltip("Volume maksimal musik credits saat jatuh")]
    [Range(0f, 1f)]
    public float cliffCreditsMusicVolume = 0.8f;

    [Tooltip("Durasi fade in musik credits (detik)")]
    public float cliffCreditsMusicFadeIn = 1.2f;

    [Tooltip("Durasi fade out musik credits menjelang bangun di desa (detik)")]
    public float cliffCreditsMusicFadeOut = 1.5f;

    [Tooltip("Izinkan tombol Skip muncul agar player yang replay bisa melewati credits jatuh")]
    public bool allowSkipFallingCredits = true;

    [Tooltip("Jeda sebelum tombol Skip muncul (detik setelah credits mulai)")]
    public float skipFallingCreditsDelay = 2.0f;

    [Tooltip("UI Credits (otomatis dibuat di CANVAS_STORY_PROLOGUE jika kosong)")]
    public CanvasGroup fallingCreditsCanvasGroup;
    public Text fallingCreditsHeaderText;
    public Text fallingCreditsSubText;

    [Tooltip("Daftar slide teks credits & narasi yang tampil bergantian selama player terjatuh (~15 detik total)")]
    public List<CliffFallCreditSlide> cliffFallCreditsSlides = new List<CliffFallCreditSlide>
    {
        new CliffFallCreditSlide
        {
            headerText = "AXEONSOFT PRESENTS",
            subText = "A Nusantara Horror Experience",
            duration = 5.0f,
            fadeInTime = 0.9f,
            fadeOutTime = 0.9f,
            headerFontSize = 46,
            subFontSize = 26,
            headerColor = new Color(0.95f, 0.90f, 0.78f, 1f),
            subColor = new Color(0.82f, 0.82f, 0.82f, 1f)
        },
        new CliffFallCreditSlide
        {
            headerText = "NIGHTMARE SIDE NUSANTARA",
            subText = "Episode: KARHUTLA",
            duration = 5.5f,
            fadeInTime = 1.0f,
            fadeOutTime = 1.0f,
            headerFontSize = 58,
            subFontSize = 32,
            headerColor = Color.white,
            subColor = new Color(1.0f, 0.72f, 0.35f, 1f)
        },
        new CliffFallCreditSlide
        {
            headerText = "",
            subText = "Entah berapa lama aku jatuh ke dalam gelap...",
            duration = 4.5f,
            fadeInTime = 0.9f,
            fadeOutTime = 0.9f,
            headerFontSize = 44,
            subFontSize = 30,
            headerColor = Color.white,
            subColor = new Color(0.90f, 0.90f, 0.92f, 1f)
        }
    };

    private bool skipFallingCreditsRequested = false;
    private Button fallingCreditsSkipButton;
    private AudioSource cliffCreditsMusicSource;
    private GameObject spawnedCliffChildGhost;
    private bool cliffChildGhostWasReusedFromScene = false;
    private Light cliffChildTempFaceLight;

    private bool hasTriggeredStorm = false;
    private bool hasTriggeredCliff = false;
    private bool hasTriggeredPartnerLandslide = false;
    private bool hasTriggeredPakBayuAppearance = false;
    private bool hasPakBayuSpawned = false;
    private bool hasPickedUpFlashlight = false;
    private Quaternion initialCameraRotation;
    private bool isProloguePlaying = false;
    private Coroutine monologueHideRoutine;

    private readonly List<GameObject> cachedHutanObjects = new List<GameObject>();
    private readonly List<GameObject> cachedDesaObjects = new List<GameObject>();
    private bool hasCachedZoneObjects = false;
    private bool currentZoneIsHutan = true;
    private Material cachedNightSkybox;
    private Material cachedDaySkybox;

    public bool IsProloguePlaying() => isProloguePlaying;
    public bool IsFlashlightPickedUp() => hasPickedUpFlashlight || flashlightItemObject == null || !flashlightItemObject.activeInHierarchy;

    private void Awake()
    {
        // Pastikan teks cutscene pembuka (StartCutscenePrint) selalu sesuai cerita Petugas Perhutani Karhutla & terlokalisasi
        GameControll gc = FindFirstObjectByType<GameControll>(FindObjectsInactive.Include);
        if (gc != null && (string.IsNullOrEmpty(gc.m_cutsceneText) || gc.m_cutsceneText.Contains("Bandung") || gc.m_cutsceneText.Contains("classmates")))
        {
            gc.m_cutsceneText = "karhutla_opening_cutscene";
        }

        if (RenderSettings.skybox != null && !RenderSettings.skybox.name.Contains("day") && !RenderSettings.skybox.name.Contains("Day"))
        {
            cachedNightSkybox = RenderSettings.skybox;
        }

        EnsurePlayerReferences();
        EnsureUIReferences();
        EnsureWeatherSystem();
        EnsureTerrainReferences();
        CacheZoneObjects();
    }

    public void EnsureTerrainReferences()
    {
        if (terrainHutan == null || terrainDesa == null)
        {
            Terrain[] allTerrains = FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var t in allTerrains)
            {
                if (t.name.Contains("Hutan") && terrainHutan == null) terrainHutan = t.gameObject;
                else if (t.name.Contains("Desa") && terrainDesa == null) terrainDesa = t.gameObject;
            }
        }
    }

    private void CacheZoneObjects()
    {
        if (hasCachedZoneObjects) return;
        hasCachedZoneObjects = true;

        if (villageSpawnPoint == null)
        {
            GameObject spObj = GameObject.Find("Target_DesaSpawnPoint");
            if (spObj != null) villageSpawnPoint = spObj.transform;
        }

        string[] hutanNames = new string[]
        {
            "Perimeter_Gunung_Tinggi",
            "Cube_Shelter_Placeholder",
            "Floor_Shelter_Platform",
            "Cube_Storm_Trigger",
            "Cube_Jurang_Trigger",
            "Pagar_Jalan_Hutan",
            "Campfire",
            "Campfire_ApiUnggun_Besar",
            "Zona1_Basecamp_Shelter",
            "Zona2_Tong_Pembakar_Hutan",
            "Zona3_Puncak_Jurang_Amblas",
            "Pertigaan_Jalan_Bukit",
            "Cutscene_Opening_HT_Karthulia",
            "Event_Rekan_Shift_Longsor",
            "Event_Tangisan_Persimpangan",
            "Box_Senter_PosBlok2"
        };
        foreach (var n in hutanNames)
        {
            GameObject go = GameObject.Find(n);
            if (go != null && !cachedHutanObjects.Contains(go)) cachedHutanObjects.Add(go);
        }

        string[] desaNames = new string[]
        {
            "Rumah_Warga_Desa",
            "Desa_VillageProps_Group",
            "Fitur_Air_Desa",
            "Sawah_Berundak_Karthulia",
            "Kolam_Ikan_Warga",
            "Gubuk_Sawah_Petani",
            "NPC_Interactive_Character",
            "Warga Desa",
            "Lentera_Gubuk",
            "Lentera_Jalan",
            "Lentera_Kamar_Warga",
            "Locked_Door_To_Exit",
            "Door",
            "Interact_Cupboard",
            "Key_School_Exit",
            "EnemyWayPoints",
            "WinTrigger",
            "KuntiMerangkak",
            "Particle KENCING",
            "Efek_Gemericik_Air_Pancuran"
        };
        foreach (var n in desaNames)
        {
            GameObject go = FindGameObjectIncludingInactive(n);
            if (go != null && !cachedDesaObjects.Contains(go)) cachedDesaObjects.Add(go);
        }

        if (villageKuntilanakEvent != null && !cachedDesaObjects.Contains(villageKuntilanakEvent))
        {
            cachedDesaObjects.Add(villageKuntilanakEvent);
        }

        // Pastikan seluruh NPC Warga Desa masuk ke cachedDesaObjects (KECUALI NPC Pak Bayu yang ada di Hutan!)
        NPCWandererDialogue[] npcs = FindObjectsByType<NPCWandererDialogue>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var npc in npcs)
        {
            if (npc == null) continue;
            if (npc.gameObject.name == "NPC_Pak_Bayu" || npc.gameObject.name == "NPC_Rekan_Shift") continue;
            if (!cachedDesaObjects.Contains(npc.gameObject))
            {
                cachedDesaObjects.Add(npc.gameObject);
            }
        }

        OptimizeSceneRuntimeOnce();
    }

    private bool hasOptimizedRuntimeOnce = false;

    private void OptimizeSceneRuntimeOnce()
    {
        if (hasOptimizedRuntimeOnce) return;
        hasOptimizedRuntimeOnce = true;

        // Hapus seluruh objek & komponen Fog / Kabut dari scene
        ForestAreaFogZone.DestroyAllFogObjects();
        ForestAreaFogZone[] fogZones = FindObjectsByType<ForestAreaFogZone>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var fz in fogZones) { if (fz != null) Destroy(fz.gameObject); }
        PlayerFollowFog[] followFogs = FindObjectsByType<PlayerFollowFog>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var pf in followFogs) { if (pf != null) Destroy(pf.gameObject); }

        QualitySettings.shadows = ShadowQuality.Disable;
        QualitySettings.shadowDistance = 0f;
        QualitySettings.pixelLightCount = 1;

        // 1. Matikan seluruh Shadow Casting & Receive Shadows pada semua Renderer di scene
        Renderer[] allRenderers = FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var r in allRenderers)
        {
            if (r == null) continue;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        // 2. Gabungkan (CombineMesh) objek Rumpun Padi jika belum di-bake permanen di Editor
        bool alreadyBaked = GameObject.Find("Combined_Rumpun_Petak_1_Atas") != null;
        GameObject sawahRoot = GameObject.Find("Sawah_Berundak_Karthulia");
        if (!alreadyBaked && sawahRoot != null)
        {
            string[] petakNames = new string[] { "Petak_1_Atas", "Petak_2_Tengah", "Petak_3_Bawah" };
            foreach (var pName in petakNames)
            {
                Transform petak = sawahRoot.transform.Find(pName);
                if (petak != null) CombineChildMeshesByPrefix(petak, "Rumpun_");
            }
        }

        // 3. Gabungkan mesh objek statis dekorasi hutan (Batu_Alam_Hutan, Pagar_Jalan_Hutan, Props_Hutan_Karthulia, Perimeter_Gunung_Tinggi) agar hemat ratusan Draw Calls
        string[] staticGroupsToCombine = new string[]
        {
            "Batu_Alam_Hutan",
            "Pagar_Jalan_Hutan",
            "Perimeter_Gunung_Tinggi"
        };
        foreach (var groupName in staticGroupsToCombine)
        {
            GameObject groupObj = GameObject.Find(groupName);
            if (groupObj != null)
            {
                // Hapus MeshCollider berat pada batu dekorasi pinggiran/hutan
                if (groupName == "Batu_Alam_Hutan" || groupName == "Perimeter_Gunung_Tinggi")
                {
                    MeshCollider[] mcs = groupObj.GetComponentsInChildren<MeshCollider>(true);
                    foreach (var mc in mcs)
                    {
                        if (mc != null) Destroy(mc);
                    }
                }
                CombineStaticGroupByMaterial(groupObj.transform);
            }
        }
    }

    private void CombineChildMeshesByPrefix(Transform parent, string prefix)
    {
        List<MeshFilter> filters = new List<MeshFilter>();
        Material sharedMat = null;
        foreach (Transform child in parent)
        {
            if (child != null && child.name.StartsWith(prefix))
            {
                MeshFilter mf = child.GetComponent<MeshFilter>();
                MeshRenderer mr = child.GetComponent<MeshRenderer>();
                if (mf != null && mf.sharedMesh != null && mr != null)
                {
                    filters.Add(mf);
                    if (sharedMat == null) sharedMat = mr.sharedMaterial;
                }
            }
        }

        if (filters.Count > 1 && sharedMat != null)
        {
            CombineInstance[] combine = new CombineInstance[filters.Count];
            Matrix4x4 parentWorldToLocal = parent.worldToLocalMatrix;
            for (int i = 0; i < filters.Count; i++)
            {
                combine[i].mesh = filters[i].sharedMesh;
                combine[i].transform = parentWorldToLocal * filters[i].transform.localToWorldMatrix;
                filters[i].gameObject.SetActive(false);
            }

            GameObject combinedGo = new GameObject(parent.name + "_Combined");
            combinedGo.transform.SetParent(parent, false);
            combinedGo.transform.localPosition = Vector3.zero;
            combinedGo.transform.localRotation = Quaternion.identity;
            combinedGo.transform.localScale = Vector3.one;

            Mesh combinedMesh = new Mesh();
            combinedMesh.name = parent.name + "_CombinedMesh";
            combinedMesh.indexFormat = IndexFormat.UInt32;
            combinedMesh.CombineMeshes(combine, true, true);

            MeshFilter cmf = combinedGo.AddComponent<MeshFilter>();
            cmf.sharedMesh = combinedMesh;
            MeshRenderer cmr = combinedGo.AddComponent<MeshRenderer>();
            cmr.sharedMaterial = sharedMat;
            cmr.shadowCastingMode = ShadowCastingMode.Off;
            cmr.receiveShadows = false;
        }
    }

    private void CombineStaticGroupByMaterial(Transform groupRoot)
    {
        if (groupRoot == null) return;
        MeshRenderer[] renderers = groupRoot.GetComponentsInChildren<MeshRenderer>(false);
        if (renderers == null || renderers.Length <= 2) return;

        Dictionary<Material, List<MeshFilter>> byMat = new Dictionary<Material, List<MeshFilter>>();
        foreach (var mr in renderers)
        {
            if (mr == null || mr.sharedMaterial == null || mr.sharedMaterials.Length > 1) continue;
            MeshFilter mf = mr.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
            if (!byMat.TryGetValue(mr.sharedMaterial, out var list))
            {
                list = new List<MeshFilter>();
                byMat[mr.sharedMaterial] = list;
            }
            list.Add(mf);
        }

        Matrix4x4 rootWorldToLocal = groupRoot.worldToLocalMatrix;
        foreach (var kvp in byMat)
        {
            var list = kvp.Value;
            if (list.Count <= 1) continue;

            CombineInstance[] combine = new CombineInstance[list.Count];
            for (int i = 0; i < list.Count; i++)
            {
                combine[i].mesh = list[i].sharedMesh;
                combine[i].transform = rootWorldToLocal * list[i].transform.localToWorldMatrix;
                MeshRenderer mr = list[i].GetComponent<MeshRenderer>();
                if (mr != null) mr.enabled = false;
            }

            GameObject combinedGo = new GameObject(groupRoot.name + "_Batch_" + kvp.Key.name);
            combinedGo.transform.SetParent(groupRoot, false);
            combinedGo.transform.localPosition = Vector3.zero;
            combinedGo.transform.localRotation = Quaternion.identity;
            combinedGo.transform.localScale = Vector3.one;

            Mesh combinedMesh = new Mesh();
            combinedMesh.name = combinedGo.name;
            combinedMesh.indexFormat = IndexFormat.UInt32;
            combinedMesh.CombineMeshes(combine, true, true);

            MeshFilter cmf = combinedGo.AddComponent<MeshFilter>();
            cmf.sharedMesh = combinedMesh;
            MeshRenderer cmr = combinedGo.AddComponent<MeshRenderer>();
            cmr.sharedMaterial = kvp.Key;
            cmr.shadowCastingMode = ShadowCastingMode.Off;
            cmr.receiveShadows = false;
        }
    }

    public void SetZoneActive(bool isHutan)
    {
        currentZoneIsHutan = isHutan;
        EnsureTerrainReferences();
        CacheZoneObjects();

        if (terrainHutan != null)
        {
            terrainHutan.SetActive(isHutan);
            if (isHutan)
            {
                Terrain th = terrainHutan.GetComponent<Terrain>();
                if (th != null) { th.drawHeightmap = true; th.enabled = true; }
            }
        }
        if (terrainDesa != null)
        {
            terrainDesa.SetActive(!isHutan);
            if (!isHutan)
            {
                Terrain td = terrainDesa.GetComponent<Terrain>();
                if (td != null) { td.drawHeightmap = true; td.enabled = true; }
            }
        }

        foreach (var go in cachedHutanObjects)
        {
            if (go != null) go.SetActive(isHutan);
        }

        // Jaga agar NPC Pak Bayu tetap tersembunyi sampai area trigger eksplorasi terpicu
        if (isHutan && Application.isPlaying && requireExplorationTriggerForPakBayu && !hasPakBayuSpawned && partnerShiftNpc != null)
        {
            partnerShiftNpc.gameObject.SetActive(false);
        }

        foreach (var go in cachedDesaObjects)
        {
            if (go != null) go.SetActive(!isHutan);
        }

        AssetBundleSkyboxShaderFixer.FixTerrainRuntime();

        if (isHutan)
        {
            ApplyDarkForestLightingRuntime();
        }
        else
        {
            ApplyDayVillageLightingRuntime();
        }
    }

    public void ApplyDarkForestLightingRuntime()
    {
        if (KarthuliaAtmosphereController.Instance != null)
        {
            if (cachedNightSkybox != null && KarthuliaAtmosphereController.Instance.nightSkyboxMaterial == null)
            {
                KarthuliaAtmosphereController.Instance.nightSkyboxMaterial = cachedNightSkybox;
            }
            KarthuliaAtmosphereController.Instance.SwitchToNightMode();
        }

        // 1. Skybox Pegunungan Malam Gelap (Terrain_Hutan = Malam)
        if (cachedNightSkybox != null)
        {
            RenderSettings.skybox = cachedNightSkybox;
        }
        AssetBundleSkyboxShaderFixer.FixSkyboxRuntime();
        if (RenderSettings.skybox != null)
        {
            if (RenderSettings.skybox.HasProperty("_Exposure"))
                RenderSettings.skybox.SetFloat("_Exposure", 0.18f);
            if (RenderSettings.skybox.HasProperty("_Tint"))
                RenderSettings.skybox.SetColor("_Tint", new Color(0.18f, 0.20f, 0.26f, 0.5f));
        }

        // 2. Ambient Trilight Gelap Gulita (Fokus Senter Player)
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.015f, 0.018f, 0.025f, 1f);     // Sangat gelap
        RenderSettings.ambientEquatorColor = new Color(0.008f, 0.010f, 0.012f, 1f);
        RenderSettings.ambientGroundColor = new Color(0.002f, 0.002f, 0.002f, 1f); // Tanah hitam pekat
        RenderSettings.ambientIntensity = 0.35f;

        // 3. Kabut (Fog) Dimatikan Total Sesuai Permintaan
        RenderSettings.fog = false;
        RenderSettings.fogDensity = 0f;

        // Nonaktifkan seluruh partikel kabut
        PlayerFollowFog followFog = Object.FindFirstObjectByType<PlayerFollowFog>();
        if (followFog != null)
        {
            followFog.gameObject.SetActive(false);
        }

        // 4. Directional Light (Moonlight) Redup Sangat Minim (0.04f), Tanpa Shadow & Spotlight Senter Terang
        QualitySettings.shadows = ShadowQuality.Disable;
        Light[] allLights = FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var l in allLights)
        {
            if (l == null) continue;
            l.shadows = LightShadows.None;
            string lName = l.gameObject.name;
            string pName = l.transform.parent != null ? l.transform.parent.name : "";
            if (lName.Contains("Cliff_PeatEmbers") || lName.Contains("Cahaya_Lentera") || pName.Contains("Lentera_") || lName.Contains("Flashlight_Item_Light"))
            {
                l.enabled = false;
                if (lName.Contains("Flashlight_Item_Light")) l.gameObject.SetActive(false);
                continue;
            }
            if (l.type == LightType.Directional)
            {
                l.transform.rotation = Quaternion.Euler(42f, -45f, 0f);
                l.intensity = 0.04f; // Siluet redup samar-samar pada bukit/pohon atas
                l.color = new Color(0.40f, 0.48f, 0.62f, 1f);
                RenderSettings.sun = l;
            }
            else if (l.type == LightType.Spot)
            {
                // Senter Player: Sumber cahaya utama yang menembus kegelapan malam hutan
                l.enabled = true;
                l.renderMode = LightRenderMode.ForcePixel;
                // Pertahankan range & intensity yang diatur user di Inspector (jangan overwrite ke 20f)
                if (l.range <= 0f) l.range = 30f;
                if (l.intensity <= 0f) l.intensity = 2.0f;
            }
            else if (l.type == LightType.Point)
            {
                l.renderMode = LightRenderMode.ForceVertex;
                // Pertahankan range & intensity yang diatur user di Inspector
                if (l.range <= 0f) l.range = 9f;
                if (l.intensity <= 0f) l.intensity = 1.2f;
            }
        }

        // 5. Kamera: Far clip plane di hutan malam (38m di Mobile agar hemat fillrate, 50m di Desktop)
        Camera[] cameras = FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var cam in cameras)
        {
            if (cam == null || cam.gameObject.name.Contains("UI") || cam.gameObject.name.Contains("Overlay")) continue;
#if UNITY_ANDROID || UNITY_IOS
            cam.farClipPlane = 38f;
#else
            cam.farClipPlane = 50f;
#endif
        }

        // 6. Terrain Hutan: 1 TerrainLayer (ForestFloor) & detail rumput ringan sesuai radius senter
        Terrain[] terrains = FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var t in terrains)
        {
            if (t == null) continue;
            t.shadowCastingMode = ShadowCastingMode.Off;
            t.reflectionProbeUsage = ReflectionProbeUsage.Off;
            t.drawInstanced = true;
            if (t.name.Contains("Hutan"))
            {
#if UNITY_ANDROID || UNITY_IOS
                t.detailObjectDistance = 22f;
                t.detailObjectDensity = 0.35f;
                t.treeDistance = 35f;
                t.treeBillboardDistance = 10f;
                t.treeMaximumFullLODCount = 2;
                t.heightmapPixelError = 24f;
                t.basemapDistance = 20f;
#else
                t.detailObjectDistance = 45f;
                t.detailObjectDensity = 1.0f;
                t.treeDistance = 45f;
                t.treeBillboardDistance = 12f;
                t.treeMaximumFullLODCount = 4;
                t.heightmapPixelError = 16f;
                t.basemapDistance = 25f;
#endif
            }
        }

        DynamicGI.UpdateEnvironment();
    }

    public void ApplyDayVillageLightingRuntime()
    {
        if (KarthuliaAtmosphereController.Instance != null)
        {
            KarthuliaAtmosphereController.Instance.SetStormFog(false, 0.1f);
            KarthuliaAtmosphereController.Instance.SwitchToDayMode();
        }

        // 1. Skybox Siang Hari (Terrain_Desa = Siang)
        if (cachedDaySkybox == null)
        {
            if (KarthuliaAtmosphereController.Instance != null && KarthuliaAtmosphereController.Instance.daySkyboxMaterial != null)
            {
                cachedDaySkybox = KarthuliaAtmosphereController.Instance.daySkyboxMaterial;
            }
#if UNITY_EDITOR
            if (cachedDaySkybox == null)
            {
                cachedDaySkybox = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/CUSTOM/SKY/karthulia_day_sky.mat");
            }
#endif
            if (cachedDaySkybox == null)
            {
                Shader procShader = Shader.Find("Skybox/Procedural");
                if (procShader != null)
                {
                    cachedDaySkybox = new Material(procShader);
                    cachedDaySkybox.name = "M_Runtime_Karthulia_Day_Sky";
                }
            }
        }

        if (cachedDaySkybox != null)
        {
            Shader procShader = Shader.Find("Skybox/Procedural");
            if (procShader != null) cachedDaySkybox.shader = procShader;

            cachedDaySkybox.EnableKeyword("_SUNDISK_HIGH_QUALITY");
            if (cachedDaySkybox.HasProperty("_SunDisk")) cachedDaySkybox.SetFloat("_SunDisk", 2f);
            if (cachedDaySkybox.HasProperty("_SunSize")) cachedDaySkybox.SetFloat("_SunSize", 0.04f);
            if (cachedDaySkybox.HasProperty("_SunSizeConvergence")) cachedDaySkybox.SetFloat("_SunSizeConvergence", 5f);
            if (cachedDaySkybox.HasProperty("_AtmosphereThickness")) cachedDaySkybox.SetFloat("_AtmosphereThickness", 1.35f);
            if (cachedDaySkybox.HasProperty("_SkyTint")) cachedDaySkybox.SetColor("_SkyTint", new Color(0.70f, 0.65f, 0.58f, 1f));
            if (cachedDaySkybox.HasProperty("_GroundColor")) cachedDaySkybox.SetColor("_GroundColor", new Color(0.32f, 0.28f, 0.22f, 1f));
            if (cachedDaySkybox.HasProperty("_Exposure")) cachedDaySkybox.SetFloat("_Exposure", 0.95f);

            RenderSettings.skybox = cachedDaySkybox;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            AssetBundleSkyboxShaderFixer.FixSkyboxRuntime();
        }

        // 2. Ambient Trilight Siang Terang (Terrain_Desa)
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.72f, 0.70f, 0.64f, 1f);
        RenderSettings.ambientEquatorColor = new Color(0.52f, 0.50f, 0.45f, 1f);
        RenderSettings.ambientGroundColor = new Color(0.28f, 0.25f, 0.20f, 1f);
        RenderSettings.ambientIntensity = 1.0f;

        // 3. Fog Siang Dimatikan
        RenderSettings.fog = false;
        RenderSettings.fogDensity = 0f;

        // 4. Directional Light (Sunlight Siang Terik Tanpa Shadow) & Matikan Senter Malam
        QualitySettings.shadows = ShadowQuality.Disable;
        Light[] allLights = FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var l in allLights)
        {
            if (l == null) continue;
            l.shadows = LightShadows.None;
            if (l.type == LightType.Directional)
            {
                l.transform.rotation = Quaternion.Euler(52f, -30f, 0f);
                l.intensity = 1.05f;
                l.color = new Color(1.0f, 0.95f, 0.85f, 1f);
                RenderSettings.sun = l;
            }
            else if (l.type == LightType.Spot || l.type == LightType.Point)
            {
                // Siang hari di desa tidak memerlukan senter malam maupun lampu lentera
                l.intensity = 0f;
                l.enabled = false;
            }
        }

        // 5. Kamera & Terrain Desa: Optimasi jarak render Mobile agar tetap 60 FPS
        Camera[] cameras = FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var cam in cameras)
        {
            if (cam == null || cam.gameObject.name.Contains("UI") || cam.gameObject.name.Contains("Overlay")) continue;
#if UNITY_ANDROID || UNITY_IOS
            cam.farClipPlane = 85f;
#else
            cam.farClipPlane = 120f;
#endif
        }

        Terrain[] desaTerrains = FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var t in desaTerrains)
        {
            if (t == null || !t.name.Contains("Desa")) continue;
            t.shadowCastingMode = ShadowCastingMode.Off;
            t.reflectionProbeUsage = ReflectionProbeUsage.Off;
            t.drawInstanced = true;
#if UNITY_ANDROID || UNITY_IOS
            t.detailObjectDistance = 30f;
            t.detailObjectDensity = 0.35f;
            t.treeDistance = 45f;
            t.treeBillboardDistance = 14f;
            t.treeMaximumFullLODCount = 3;
            t.heightmapPixelError = 22f;
            t.basemapDistance = 28f;
#endif
        }

        DynamicGI.UpdateEnvironment();
    }

    private void Start()
    {
        EnsureFlashlightOnBox();
        MoveKuntiMerangkakToVillage();
        EnsureIntersectionWeepingEvent();
        EnsurePartnerShiftLandslideEvent();
        EnsureChainUnlockAudio();

        bool startInHutan = playerTransform == null || playerTransform.position.x < 250f;
        SetZoneActive(startInHutan);
        if (startInHutan)
        {
            // Sembunyikan Ghost girl sejak awal agar baru muncul mendadak saat trigger bibir jurang
            if (enableCliffChildGhostScare && !hasTriggeredCliff)
            {
                GameObject initialGhostGirl = FindGameObjectIncludingInactive("Ghost girl");
                if (initialGhostGirl != null) initialGhostGirl.SetActive(false);
            }
            StartCoroutine(PlayPrologueSequence());
        }
    }

    private GameObject FindGameObjectIncludingInactive(string targetName)
    {
        GameObject active = GameObject.Find(targetName);
        if (active != null) return active;

        Transform[] all = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null && all[i].name == targetName)
            {
                return all[i].gameObject;
            }
        }
        return null;
    }

    private void Update()
    {
        if (playerTransform == null) return;

        bool isNowInHutan = playerTransform.position.x < 250f;
        if (isNowInHutan != currentZoneIsHutan)
        {
            SetZoneActive(isNowInHutan);
        }

        // Jika menu / pause / option muncul, sembunyikan storyCanvas agar menu selalu berada di paling atas
        if (storyCanvas != null)
        {
            bool isPaused = Time.timeScale == 0f || (GameControll.Instance != null && GameControll.Instance.pausePanel != null && GameControll.Instance.pausePanel.activeInHierarchy);
            if (isPaused && storyCanvas.enabled)
            {
                storyCanvas.enabled = false;
            }
            else if (!isPaused && !storyCanvas.enabled)
            {
                storyCanvas.enabled = true;
            }
        }
    }

    private void EnsurePlayerReferences()
    {
        if (playerController == null)
            playerController = FindFirstObjectByType<PlayerController>();

        if (playerController != null)
        {
            if (playerTransform == null) playerTransform = playerController.transform;
            if (playerCamera == null) playerCamera = playerController.GetComponentInChildren<Camera>(true);
        }

        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        }
        if (audioSource != null)
        {
            audioSource.spatialBlend = 0f; // 2D penuh agar petir, longsor, & rantai terdengar jelas di mana pun player berada
            audioSource.volume = 1f;
            audioSource.mute = false;
        }

#if UNITY_EDITOR
        if (chainUnlockSound == null)
        {
            chainUnlockSound = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/HorrorEyes/HE Project/Sounds/Interact/Doors/Unlock/door_unlock01.wav");
        }
#endif

        // Cari atau pastikan Trigger 1 (Cuaca Buruk) dengan Cube yang terlihat
        if (stormWeatherTrigger == null)
        {
            GameObject stormObj = GameObject.Find("Cube_Storm_Trigger");
            if (stormObj != null)
            {
                stormWeatherTrigger = stormObj.GetComponent<Collider>();
            }
            else if (playerTransform != null)
            {
                Vector3 stormPos = playerTransform.position + new Vector3(0f, 0.5f, 15f);
                GameObject stObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
                stObj.name = "Cube_Storm_Trigger";
                stObj.transform.position = stormPos;
                stObj.transform.localScale = new Vector3(14f, 4f, 4f);
                BoxCollider bc = stObj.GetComponent<BoxCollider>();
                if (bc != null) bc.isTrigger = true;
                StormWeatherTrigger swt = stObj.AddComponent<StormWeatherTrigger>();
                swt.prologueManager = this;
                stormWeatherTrigger = bc;
            }
        }

        if (stormWeatherTrigger != null)
        {
            MeshRenderer mr = stormWeatherTrigger.GetComponent<MeshRenderer>();
            if (mr != null) mr.enabled = !Application.isPlaying;
        }

        // Cari Trigger 2 (Jurang) dengan Cube yang terlihat
        if (cliffTrigger == null)
        {
            GameObject cliffObj = GameObject.Find("Cube_Jurang_Trigger");
            if (cliffObj != null)
            {
                cliffTrigger = cliffObj.GetComponent<Collider>();
                CliffFallTrigger cft = cliffObj.GetComponent<CliffFallTrigger>();
                if (cft == null) cft = cliffObj.AddComponent<CliffFallTrigger>();
                cft.prologueManager = this;
            }
        }

        if (cliffTrigger != null)
        {
            MeshRenderer mr = cliffTrigger.GetComponent<MeshRenderer>();
            if (mr != null) mr.enabled = !Application.isPlaying;
        }

        // Cari Api Unggun
        if (campfireObject == null)
        {
            campfireObject = GameObject.Find("Campfire_ApiUnggun_Besar");
        }

        // Pastikan pijakan awal player tepat menapak di atas permukaan tanah/lantai
        EnsureGroundedFooting();
    }

    private void EnsureGroundedFooting()
    {
        Terrain t = Terrain.activeTerrain;
        if (t == null)
        {
            Terrain[] allT = FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (allT != null)
            {
                foreach (var ter in allT)
                {
                    if (ter.gameObject.activeInHierarchy) { t = ter; break; }
                }
            }
        }

        if (t != null && playerTransform != null)
        {
            float groundY = t.SampleHeight(playerTransform.position) + t.transform.position.y;
            float footY = playerTransform.position.y - 1.0f;

            // Jika kaki player berada di bawah tanah atau melayang terlalu tinggi
            if (footY < groundY - 0.05f || footY > groundY + 2.0f)
            {
                CharacterController cc = playerController != null ? playerController.GetComponent<CharacterController>() : null;
                if (cc != null) cc.enabled = false;

                playerTransform.position = new Vector3(playerTransform.position.x, groundY + 1.15f, playerTransform.position.z);

                if (cc != null) cc.enabled = true;
            }
        }
    }

    private void EnsureWeatherSystem()
    {
        // Pastikan rain particle system & audio tersedia
        if (rainParticleSystem == null)
        {
            GameObject rainObj = GameObject.Find("Environment_HeavyRainSystem");
            if (rainObj == null)
            {
                rainObj = new GameObject("Environment_HeavyRainSystem");
                rainObj.transform.position = playerTransform != null ? playerTransform.position + new Vector3(0f, 20f, 15f) : new Vector3(70f, 26f, 50f);
                ParticleSystem ps = rainObj.AddComponent<ParticleSystem>();
                ParticleSystemRenderer psRenderer = rainObj.GetComponent<ParticleSystemRenderer>();
                psRenderer.renderMode = ParticleSystemRenderMode.Stretch;
                psRenderer.lengthScale = 4.0f;
                psRenderer.velocityScale = 0.015f;

                var main = ps.main;
                main.loop = true;
                main.playOnAwake = false;
                main.startLifetime = 0.8f;
                main.startSpeed = 28f;
                main.startSize = 0.08f;
                main.startColor = new Color(0.75f, 0.85f, 0.95f, 0.55f);
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.maxParticles = 60;

                var emission = ps.emission;
                emission.rateOverTime = 45;

                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(45f, 1f, 55f);

                var vel = ps.velocityOverLifetime;
                vel.enabled = true;
                vel.x = -3.0f;
                vel.y = -28.0f;
                vel.z = 2.0f;

                AudioSource rainAudio = rainObj.AddComponent<AudioSource>();
                rainAudio.loop = true;
                rainAudio.playOnAwake = false;
                rainAudio.volume = 0.85f;
            }
            rainParticleSystem = rainObj.GetComponent<ParticleSystem>();
            rainAudioSource = rainObj.GetComponent<AudioSource>();
        }

        // Pastikan partikel hujan yang sudah ada di scene dirampingkan agar tidak memicu 1200 partikel/detik di mobile
        if (rainParticleSystem != null)
        {
            var rMain = rainParticleSystem.main;
            if (rMain.maxParticles > 60) rMain.maxParticles = 60;
            var rEm = rainParticleSystem.emission;
            rEm.rateOverTime = 45f;
        }

        // Pastikan sistem hujan mengikuti player & rintikan mengarah ke POV kamera
        if (rainParticleSystem != null)
        {
            RainFollowPlayer follow = rainParticleSystem.GetComponent<RainFollowPlayer>();
            if (follow == null) follow = rainParticleSystem.gameObject.AddComponent<RainFollowPlayer>();
            follow.playerTransform = playerTransform;
            follow.playerCamera = playerCamera;
            follow.EnsureReferences();
        }

        // Awalnya matikan hujan sampai trigger 1 tersentuh
        if (rainParticleSystem != null)
        {
            rainParticleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        if (rainAudioSource != null)
        {
            rainAudioSource.loop = true;
            rainAudioSource.playOnAwake = false;
            if (rainAudioSource.clip == null) rainAudioSource.clip = rainLoopSound;
            rainAudioSource.Stop();
        }

        // Hapus seluruh sistem kabut/fog sesuai permintaan user
        ForestAreaFogZone.DestroyAllFogObjects();
    }

    private void EnsureUIReferences()
    {
        if (storyCanvas == null)
        {
            GameObject canvasObj = GameObject.Find("CANVAS_STORY_PROLOGUE");
            if (canvasObj == null)
            {
                Canvas[] allCanvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var c in allCanvases)
                {
                    if (c != null && c.gameObject.name == "CANVAS_STORY_PROLOGUE")
                    {
                        canvasObj = c.gameObject;
                        break;
                    }
                }
            }
            if (canvasObj == null)
            {
                canvasObj = new GameObject("CANVAS_STORY_PROLOGUE");
                storyCanvas = canvasObj.AddComponent<Canvas>();
                storyCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                storyCanvas.sortingOrder = 10; // Sorting order rendah agar selalu berada di bawah PauseMenu / Options
                CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0.5f;
                canvasObj.AddComponent<GraphicRaycaster>();
            }
            else
            {
                storyCanvas = canvasObj.GetComponent<Canvas>();
                if (!canvasObj.activeSelf) canvasObj.SetActive(true);
            }
        }

        // 1. Panel Flash Putih Petir
        if (lightningFlashPanel == null)
        {
            Transform flashTrans = storyCanvas.transform.Find("Panel_LightningFlash");
            if (flashTrans == null)
            {
                GameObject flashObj = new GameObject("Panel_LightningFlash");
                flashObj.transform.SetParent(storyCanvas.transform, false);
                Image img = flashObj.AddComponent<Image>();
                img.color = Color.white;
                RectTransform rt = flashObj.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.sizeDelta = Vector2.zero;
                lightningFlashPanel = flashObj.AddComponent<CanvasGroup>();
                lightningFlashPanel.alpha = 0f;
                lightningFlashPanel.blocksRaycasts = false;
            }
            else
            {
                lightningFlashPanel = flashTrans.GetComponent<CanvasGroup>();
            }
        }
        if (lightningFlashPanel != null && lightningFlashPanel.alpha <= 0.001f)
        {
            lightningFlashPanel.gameObject.SetActive(false);
        }

        // 2. Panel Fade Hitam
        if (fadeBlackPanel == null)
        {
            Transform blackTrans = storyCanvas.transform.Find("Panel_FadeBlack");
            if (blackTrans == null)
            {
                GameObject blackObj = new GameObject("Panel_FadeBlack");
                blackObj.transform.SetParent(storyCanvas.transform, false);
                Image img = blackObj.AddComponent<Image>();
                img.color = Color.black;
                RectTransform rt = blackObj.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.sizeDelta = Vector2.zero;
                fadeBlackPanel = blackObj.AddComponent<CanvasGroup>();
                fadeBlackPanel.alpha = 0f;
                fadeBlackPanel.blocksRaycasts = false;
            }
            else
            {
                fadeBlackPanel = blackTrans.GetComponent<CanvasGroup>();
            }
        }
        if (fadeBlackPanel != null && fadeBlackPanel.alpha <= 0.001f)
        {
            fadeBlackPanel.gameObject.SetActive(false);
        }

        // 3. Teks Misi Atas Tengah (Hanya buat default jika belum ada di scene; jika sudah ada, pertahankan editan Editor!)
        if (objectiveText == null)
        {
            Transform objTrans = storyCanvas.transform.Find("Text_ObjectiveMisi");
            if (objTrans == null)
            {
                GameObject textObj = new GameObject("Text_ObjectiveMisi");
                textObj.transform.SetParent(storyCanvas.transform, false);
                objectiveText = textObj.AddComponent<Text>();
                objectiveText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                objectiveText.fontSize = 36;
                objectiveText.fontStyle = FontStyle.Bold;
                objectiveText.alignment = TextAnchor.UpperCenter;
                objectiveText.color = new Color(1f, 0.88f, 0.45f, 1f);
                objectiveText.raycastTarget = false;

                RectTransform rt = objectiveText.rectTransform;
                rt.anchorMin = new Vector2(0.5f, 1f);
                rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -64f);
                rt.sizeDelta = new Vector2(820f, 96f);

                Shadow shadow = textObj.AddComponent<Shadow>();
                shadow.effectColor = new Color(0f, 0f, 0f, 0.95f);
                shadow.effectDistance = new Vector2(2f, -2f);

                Outline outline = textObj.AddComponent<Outline>();
                outline.effectColor = new Color(0f, 0f, 0f, 0.75f);
                outline.effectDistance = new Vector2(1.2f, -1.2f);

                textObj.SetActive(false);
            }
            else
            {
                objectiveText = objTrans.GetComponent<Text>();
            }
        }

        // 4. Hapus Text_MonologueSubtitle lama jika masih ada (monolog player kini terpadu di UnifiedSubtitleUI / CANVAS_NPC_SUBTITLE)
        Transform oldMonoTrans = storyCanvas.transform.Find("Text_MonologueSubtitle");
        if (oldMonoTrans != null)
        {
            if (monologueText != null && monologueText.transform == oldMonoTrans) monologueText = null;
            oldMonoTrans.gameObject.SetActive(false);
        }

        // 5. Hapus Panel Efek Tetesan Air Hujan di POV Kamera (Camera Rain Drops) jika ada
        cameraRainDrops = null;
        Transform dropsTrans = storyCanvas.transform.Find("Panel_CameraRainDrops");
        if (dropsTrans != null)
        {
            Destroy(dropsTrans.gameObject);
        }
    }

    private IEnumerator PlayPrologueSequence()
    {
        // 1. Jika ada cutscene teks pembuka bawaan (StartCutscenePrint), tunggu sampai selesai
        while (GameControll.Instance != null && !GameControll.IsGameStarted)
        {
            yield return null;
        }

        // 2. Jalankan Opening HT (duduk di depan api unggun + pilihan dialog 2 opsi ala Fears to Fathom)
        if (enableOpeningHTCutscene)
        {
            EnsureOpeningHTCutscene();
            if (openingHTCutscene != null)
            {
                openingHTCutscene.PlayCutscene();
                while (openingHTCutscene.IsPlaying())
                {
                    yield return null;
                }
            }
        }

        // 3. SETELAH OPENING HT SELESAI: Player berdiri & LANGSUNG BISA DIKONTROL!
        SetPlayerMovementActive(true);

        // Pastikan Senter berada di atas Box, KuntiMerangkak dipindah ke Desa, & Event Hutan siap
        EnsureFlashlightOnBox();
        MoveKuntiMerangkakToVillage();
        EnsureIntersectionWeepingEvent();
        EnsurePartnerShiftLandslideEvent();

        // 4. BEAT 1.1: Tunggu player mengambil Senter Dinas di atas box
        if (flashlightItemObject != null && flashlightItemObject.activeInHierarchy)
        {
            ShowObjective("[!] " + missionObjectiveFlashlight);

            Vector3 startPos = playerTransform != null ? playerTransform.position : Vector3.zero;
            while (!hasTriggeredStorm && flashlightItemObject != null && flashlightItemObject.activeInHierarchy)
            {
                if (playerTransform != null && Vector3.Distance(playerTransform.position, startPos) > 12f)
                {
                    break;
                }
                yield return null;
            }
        }
        hasPickedUpFlashlight = true;

        // 5. BEAT 1.2: Eksplorasi area -> Trigger HT Pak Bayu -> Temui Pak Bayu di Tenda -> Longsor Area Tong -> Cari Gunting Rantai
        if (!hasTriggeredStorm)
        {
            if (requireExplorationTriggerForPakBayu && !hasTriggeredPakBayuAppearance)
            {
                ShowObjective("[!] " + missionObjectiveExploreBeforePakBayu);
                ShowMonologueAuto(monologueExploreBeforePakBayu, 4.5f);
            }
            else
            {
                ShowObjective("[!] " + (requireExplorationTriggerForPakBayu ? missionObjectiveMeetPakBayuAtTent : missionObjectiveMeetPartner));
                ShowMonologueAuto(monologueAfterFlashlight, 4.5f);
            }
            StartCoroutine(TrackHillBranchAndCutterObjectives());
        }
    }

    private IEnumerator TrackHillBranchAndCutterObjectives()
    {
        if (cutterItemObject == null)
        {
            cutterItemObject = FindGameObjectIncludingInactive("Item_Cutter_Kemah");
        }

        bool sawCheckDialogue = false;
        bool askedForCutter = false;

        while (!hasTriggeredStorm)
        {
            if (!askedForCutter && pakBayuCheckCutscene != null)
            {
                if (pakBayuCheckCutscene.IsPlaying())
                {
                    sawCheckDialogue = true;
                }
                else if (sawCheckDialogue)
                {
                    // Dialog dengan Pak Bayu selesai -> baru mulai mencari gunting rantai
                    askedForCutter = true;
                    bool cutterTaken = cutterItemObject == null || !cutterItemObject.activeInHierarchy;
                    ShowObjective("[!] " + (cutterTaken ? missionObjectiveCutGate : missionObjectiveFindCutter));
                }
            }

            if (askedForCutter && (cutterItemObject == null || !cutterItemObject.activeInHierarchy))
            {
                ShowObjective("[!] " + missionObjectiveCutGate);
                yield break;
            }

            yield return new WaitForSeconds(0.25f);
        }
    }

    private List<NPCWandererDialogue.DialogueLine> BuildPakBayuDialogues()
    {
        return new List<NPCWandererDialogue.DialogueLine>
        {
            new NPCWandererDialogue.DialogueLine
            {
                speakerName = "Pak Bayu",
                speechText = "Waduh, bikin kaget saja! Habis buang air kecil, gelap banget malam ini... Ada apa kamu nyusul kemari?",
                hasChoices = true,
                choiceAText = "Tadi Komandan Pos kontak lewat HT, Pak. Bapak diminta segera turun melapor ke Pos Induk di bawah.",
                choiceAReply = "Wah, serius? Berarti berkas cutiku akhirnya turun juga! Sudah satu tahun penuh aku tugas di rimba ini tanpa pulang... kangen sekali sama istri dan anakku.",
                choiceBText = "Ada perintah dari Komandan lewat HT, Pak. Bapak disuruh turun sekarang untuk verifikasi laporan dan cuti.",
                choiceBReply = "Alhamdulillah! Sudah setahun penuh aku nggak ketemu istri dan anakku... akhirnya besok pagi aku bisa peluk mereka lagi."
            },
            new NPCWandererDialogue.DialogueLine
            {
                speakerName = "Pak Bayu",
                speechText = "Tadi anakku sempat nelpon sebelum sinyal mati. Dia minta dibelikan mainan pesawat waktu aku pulang besok. Rasanya lega sekali akhirnya bisa ketemu mereka lagi...",
                hasChoices = true,
                choiceAText = "Ikut senang mendengarnya, Pak. Tapi hati-hati jalan turunnya, kabut malam ini terasa aneh.",
                choiceAReply = "Tenang saja, aku sudah hafal jalur turun dekat area tong. Begitu sampai bawah, aku langsung lapor ke Pos Induk.",
                choiceBText = "Hati-hati di jalan, Pak. Tadi sinyal HT juga mendadak terputus waktu bicara sama Komandan.",
                choiceBReply = "Biasalah kalau kabut malam turun. Aku duluan turun lewat jalur dekat area tong ya."
            },
            new NPCWandererDialogue.DialogueLine
            {
                speakerName = "Pak Bayu",
                speechText = "Aku pamit duluan ke arah jalur turun area tong ya. Jaga pos baik-baik malam ini!",
                playerThought = "Siap, hati-hati di jalan, Pak Bayu!",
                hasChoices = false
            }
        };
    }

    private void RemoveLegacyHT1997Event()
    {
        Transform[] all = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null && all[i].name == "Event_Transmisi_HT_1997")
            {
                GameObject legacy = all[i].gameObject;
                cachedHutanObjects.Remove(legacy);
                if (Application.isPlaying) Destroy(legacy);
                else DestroyImmediate(legacy);
            }
        }
    }

    private List<CutsceneStep> BuildPakBayuLandslideSteps(Transform lookTarget)
    {
        return new List<CutsceneStep>
        {
            new CutsceneStep
            {
                delay = 0.2f,
                cameraTarget = lookTarget,
                cameraMoveDuration = 0.7f,
                message = "Pak Bayu! Pak, apa Bapak baik-baik saja?!",
                isNpcSpeaker = false,
                typingSpeed = 0.028f,
                holdDuration = 1.4f,
                clearText = false
            },
            new CutsceneStep
            {
                delay = 0.5f,
                message = "[Pak Bayu]\n\"Ughh... ahh... uhuk...\"",
                isNpcSpeaker = true,
                typingSpeed = 0.055f,
                holdDuration = 1.4f,
                clearText = false,
                hasChoices = true,
                isChoiceReplyNpc = true,
                choiceAText = "Pak Bayu! Bapak masih bisa dengar saya?! Tahan, Pak!",
                choiceAReply = "[Pak Bayu]\n\"Hhh... uhuk... ughh...\"",
                choiceBText = "Bertahan, Pak! Saya harus cari bantuan sekarang juga!",
                choiceBReply = "[Pak Bayu]\n\"Ughh... hhh...\"",
                choiceReplyHoldDuration = 1.8f
            },
            new CutsceneStep
            {
                delay = 0.4f,
                message = "Pak Bayu?! Tolong jawab saya, Pak!",
                isNpcSpeaker = false,
                typingSpeed = 0.028f,
                holdDuration = 1.2f,
                clearText = false,
                hasChoices = true,
                isChoiceReplyNpc = true,
                choiceAText = "Pak Bayu! Jangan diam saja, Pak! Tolong jawab!",
                choiceAReply = "[Pak Bayu]\n\"...\"",
                choiceBText = "Pak?! Bapak masih sadar di sana?! Jawab saya, Pak!",
                choiceBReply = "[Pak Bayu]\n\"...\"",
                choiceReplyHoldDuration = 2.0f
            },
            new CutsceneStep
            {
                delay = 0.4f,
                message = "Tidak ada jawaban lagi... Jalan keluar tertutup total oleh longsor. Mau tidak mau aku harus lewat gerbang besi Blok Timur meski Komandan melarang karena binatang buas... Aku harus cari gunting rantai!",
                isNpcSpeaker = false,
                typingSpeed = 0.028f,
                holdDuration = 2.8f,
                clearText = true
            }
        };
    }

    private void EnsurePakBayuGroanAudio(GlobalCutsceneController ctrl)
    {
        if (ctrl == null || ctrl.steps == null) return;
        if (ctrl.audioSource != null) ctrl.audioSource.spatialBlend = 0f;

#if UNITY_EDITOR
        if (partnerGroanSound == null)
        {
            partnerGroanSound = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/HorrorEyes/HE Project/Sounds/Player/PanicBreath.wav");
        }
#endif
        AudioClip groan = partnerGroanSound;
        for (int i = 0; i < ctrl.steps.Count; i++)
        {
            CutsceneStep st = ctrl.steps[i];
            if (st != null && st.isNpcSpeaker && st.audioClip == null)
            {
                if (groan == null) groan = CreateProceduralGroanClip();
                st.audioClip = groan;
                st.audioVolume = 0.9f;
            }
        }
    }

    public GameObject EnsurePartnerShiftLandslideEvent()
    {
        RemoveLegacyHT1997Event();

#if UNITY_EDITOR
        if (partnerScreamSound == null)
        {
            partnerScreamSound = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/HorrorEyes/HE Project/Sounds/Interact/Other/male-scream-85294.mp3");
        }
#endif

        GameObject existingRoot = FindGameObjectIncludingInactive("Event_Rekan_Shift_Longsor");
        if (existingRoot != null)
        {
            // Versi lama (tanpa Trigger_Cek_PakBayu_Longsor) dibangun ulang agar posisi & alur selalu benar
            Transform blkCheck = existingRoot.transform.Find("Gundukan_Longsor_Area_Tong");
            bool isCurrentVersion = blkCheck != null && blkCheck.Find("Trigger_Cek_PakBayu_Longsor") != null;
            if (!isCurrentVersion)
            {
                cachedHutanObjects.Remove(existingRoot);
                if (Application.isPlaying) Destroy(existingRoot);
                else DestroyImmediate(existingRoot);
                existingRoot = null;
            }
        }

        if (existingRoot != null)
        {
            partnerShiftNpc = existingRoot.GetComponentInChildren<NPCWandererDialogue>(true);
            Transform destT = existingRoot.transform.Find("Target_Area_Tong_Longsor");
            if (destT != null) partnerTongDestination = destT;
            Transform rockT = existingRoot.transform.Find("Gundukan_Longsor_Area_Tong");
            if (rockT != null)
            {
                landslideBlockerObject = rockT.gameObject;
                // Upgrade visual lama (bola/kubus primitif) ke mesh miring melengkung seperti perosotan tanpa mengubah posisi/rotasi user!
                if (rockT.Find("Longsor_Mesh_CurvedSlope") == null)
                {
                    BuildLandslideSlopeVisuals(rockT.gameObject);
                }
                // Selalu pastikan collider mengikuti bentuk, posisi, rotasi & skala Longsor_Mesh_CurvedSlope yang sekarang
                SyncLandslideColliderToSlopeMesh(rockT.gameObject);
            }
            Transform cutT = existingRoot.transform.Find("Cutscene_Cek_PakBayu_Longsor");
            if (cutT != null) pakBayuCheckCutscene = cutT.GetComponent<GlobalCutsceneController>();

            if (pakBayuCheckCutscene != null)
            {
                if (pakBayuCheckCutscene.playerController == null) pakBayuCheckCutscene.playerController = playerController;
                if (pakBayuCheckCutscene.playerCamera == null) pakBayuCheckCutscene.playerCamera = playerCamera;
                if (pakBayuCheckCutscene.cutsceneText == null) pakBayuCheckCutscene.cutsceneText = GetOrCreateHTCutsceneText();
                pakBayuCheckCutscene.lockPlayer = true;
                pakBayuCheckCutscene.allowLookAround = false;
                pakBayuCheckCutscene.showSkipButton = true;

                // Upgrade otomatis dialog longsor Pak Bayu lama ke versi terbaru (mengerang -> hening "...")
                bool needsLandslideDialogueUpgrade = pakBayuCheckCutscene.steps == null || pakBayuCheckCutscene.steps.Count < 4;
                if (!needsLandslideDialogueUpgrade)
                {
                    bool hasSilentReply = false;
                    for (int s = 0; s < pakBayuCheckCutscene.steps.Count; s++)
                    {
                        var st = pakBayuCheckCutscene.steps[s];
                        if (st != null && st.hasChoices && st.choiceAReply != null && st.choiceAReply.Contains("\"...\""))
                        {
                            hasSilentReply = true;
                            break;
                        }
                    }
                    if (!hasSilentReply) needsLandslideDialogueUpgrade = true;
                }
                if (needsLandslideDialogueUpgrade)
                {
                    Transform existingLook = rockT != null ? rockT.Find("Target_LookAt_PakBayu") : null;
                    pakBayuCheckCutscene.steps = BuildPakBayuLandslideSteps(existingLook);
                }
                EnsurePakBayuGroanAudio(pakBayuCheckCutscene);
            }

            if (partnerShiftNpc != null)
            {
                if (playerTransform != null) partnerShiftNpc.playerTransform = playerTransform;
                partnerShiftNpc.stayInPlace = true;
                partnerShiftNpc.useCutsceneDialogueSystem = true;
                partnerShiftNpc.triggerDistance = 2.0f;
                partnerShiftNpc.leaveDistanceToResume = 3.5f;
                bool needsPartnerDialogueUpgrade = partnerShiftNpc.dialogues == null ||
                                                   partnerShiftNpc.dialogues.Count == 0 ||
                                                   partnerShiftNpc.dialogues[0].speakerName != "Pak Bayu" ||
                                                   (partnerShiftNpc.dialogues[0].speechText != null &&
                                                    partnerShiftNpc.dialogues[0].speechText.Contains("Nah, akhirnya kamu nyusul juga"));
                if (needsPartnerDialogueUpgrade)
                {
                    partnerShiftNpc.dialogues = BuildPakBayuDialogues();
                }
                if (partnerShiftNpc.onDialogueEnd == null)
                    partnerShiftNpc.onDialogueEnd = new UnityEngine.Events.UnityEvent();
                partnerShiftNpc.onDialogueEnd.RemoveListener(TriggerPartnerWalkAndLandslide);
                partnerShiftNpc.onDialogueEnd.AddListener(TriggerPartnerWalkAndLandslide);
                EnsurePartnerVisualModel(partnerShiftNpc);
            }
            if (landslideBlockerObject != null && !hasTriggeredPartnerLandslide && Application.isPlaying)
            {
                landslideBlockerObject.SetActive(false);
            }
            Transform checkTrig = rockT != null ? rockT.Find("Trigger_Cek_PakBayu_Longsor") : null;
            if (checkTrig != null)
            {
                EnsureTriggerVisualMesh(checkTrig.gameObject, new Color(1f, 0.82f, 0.12f, 0.35f));
            }
            EnsurePakBayuExplorationTriggerAndHT(existingRoot);
            if (partnerShiftNpc != null && requireExplorationTriggerForPakBayu && !hasPakBayuSpawned && Application.isPlaying)
            {
                partnerShiftNpc.gameObject.SetActive(false);
            }
            if (!cachedHutanObjects.Contains(existingRoot)) cachedHutanObjects.Add(existingRoot);
            return existingRoot;
        }

        GameObject root = new GameObject("Event_Rekan_Shift_Longsor");
        root.transform.SetParent(transform, true);

        // ---- POSISI (diaudit dari Karthulia.unity) ----
        // Pertigaan bukit = tiang lampu "Lentera TIANG 1 (1)" (X 20.35, Z 29.77), jalur setapak ada di sisi kanannya.
        // Area tong = "Tong_Minyak_1" (dunia kira-kira X 29.3, Z 10.2) -> longsor ditaruh 3.5m sebelum tong, di sisi pertigaan.
        GameObject lampFork = FindGameObjectIncludingInactive("Lentera TIANG 1 (1)");
        Vector3 forkPos = lampFork != null ? lampFork.transform.position : new Vector3(20.35f, 6f, 29.77f);
        Vector3 npcPos = forkPos + new Vector3(1.8f, 0f, -1.5f);

        GameObject tongRef = FindGameObjectIncludingInactive("Tong_Minyak_1");
        Vector3 tongPos = tongRef != null ? tongRef.transform.position : (forkPos + new Vector3(8.9f, 0f, -19.6f));

        Vector3 dirToFork = npcPos - tongPos;
        dirToFork.y = 0f;
        dirToFork = dirToFork.sqrMagnitude > 0.1f ? dirToFork.normalized : Vector3.forward;
        Vector3 destPos = tongPos + dirToFork * 3.5f;

        Terrain activeT = terrainHutan != null ? terrainHutan.GetComponent<Terrain>() : Terrain.activeTerrain;
        if (activeT != null)
        {
            npcPos.y = activeT.SampleHeight(npcPos) + activeT.transform.position.y;
            destPos.y = activeT.SampleHeight(destPos) + activeT.transform.position.y;
        }

        // 1. Titik Tujuan Area Tong (bebas digeser di Scene View!)
        GameObject destObj = new GameObject("Target_Area_Tong_Longsor");
        destObj.transform.SetParent(root.transform, false);
        destObj.transform.position = destPos;
        partnerTongDestination = destObj.transform;

        // 2. Gundukan Tanah & Batu Longsoran berbentuk miring melengkung (seperti perosotan, 1 mesh ringan 0 shadow!)
        GameObject blockerRoot = new GameObject("Gundukan_Longsor_Area_Tong");
        blockerRoot.transform.SetParent(root.transform, false);
        blockerRoot.transform.position = destPos;
        blockerRoot.transform.rotation = Quaternion.LookRotation(-dirToFork, Vector3.up);

        BuildLandslideSlopeVisuals(blockerRoot);
        SyncLandslideColliderToSlopeMesh(blockerRoot);

        // Titik pandang kamera saat dialog (tepat di tengah gundukan tempat Pak Bayu tertimbun)
        GameObject lookTarget = new GameObject("Target_LookAt_PakBayu");
        lookTarget.transform.SetParent(blockerRoot.transform, false);
        lookTarget.transform.localPosition = new Vector3(0f, 1.0f, -0.6f);

        // 3. Trigger dialog di depan longsoran (anak dari gundukan -> baru aktif SETELAH longsor terjadi)
        GameObject checkTrigObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        checkTrigObj.name = "Trigger_Cek_PakBayu_Longsor";
        checkTrigObj.transform.SetParent(blockerRoot.transform, false);
        checkTrigObj.transform.localPosition = new Vector3(0f, 1.8f, -4.8f);
        checkTrigObj.transform.localScale = new Vector3(9f, 4f, 5.2f);
        BoxCollider checkCol = checkTrigObj.GetComponent<BoxCollider>();
        checkCol.isTrigger = true;
        EnsureTriggerVisualMesh(checkTrigObj, new Color(1f, 0.82f, 0.12f, 0.35f));

        // 4. Cutscene dialog LINEAR Player <-> Pak Bayu (tanpa tombol pilihan, terasa panik & mendesak)
        GameObject cutObj = new GameObject("Cutscene_Cek_PakBayu_Longsor");
        cutObj.transform.SetParent(root.transform, false);
        AudioSource cutAudio = cutObj.AddComponent<AudioSource>();
        cutAudio.playOnAwake = false;
        cutAudio.spatialBlend = 0f;

        GlobalCutsceneController cutCtrl = cutObj.AddComponent<GlobalCutsceneController>();
        cutCtrl.playerController = playerController;
        cutCtrl.playerCamera = playerCamera;
        GameObject mcObj = GameObject.Find("MobileControll");
        if (mcObj != null) cutCtrl.mobileController = mcObj;
        cutCtrl.cutsceneText = GetOrCreateHTCutsceneText();
        cutCtrl.audioSource = cutAudio;
        cutCtrl.stopAudioOnStart = true;
        cutCtrl.playAudioOnCutsceneStart = false;
        cutCtrl.fadeOutAudioOnCutsceneEnd = true;
        cutCtrl.audioFadeOutDuration = 0.6f;
        cutCtrl.lockPlayer = true;
        cutCtrl.allowLookAround = false;
        cutCtrl.useSeatedCameraHeight = false;
        cutCtrl.restoreCameraAfterCutscene = false;
        cutCtrl.useFade = false;
        cutCtrl.showSkipButton = true;
        cutCtrl.defaultTypingSpeed = 0.03f;
        cutCtrl.steps = BuildPakBayuLandslideSteps(lookTarget.transform);
        EnsurePakBayuGroanAudio(cutCtrl);

        CutsceneTrigger checkTrigger = checkTrigObj.AddComponent<CutsceneTrigger>();
        checkTrigger.cutsceneController = cutCtrl;
        checkTrigger.playOnce = true;

        pakBayuCheckCutscene = cutCtrl;
        landslideBlockerObject = blockerRoot;
        if (Application.isPlaying) blockerRoot.SetActive(false);

        // 5. NPC Pak Bayu di Pertigaan Bukit (kerinduan pada keluarga & anak setelah 1 tahun bertugas)
        GameObject npcObj = new GameObject("NPC_Pak_Bayu");
        npcObj.transform.SetParent(root.transform, false);
        npcObj.transform.position = npcPos;

        CapsuleCollider cap = npcObj.AddComponent<CapsuleCollider>();
        cap.height = 1.8f;
        cap.center = new Vector3(0f, 0.9f, 0f);
        cap.radius = 0.45f;

        AudioSource npcAudio = npcObj.AddComponent<AudioSource>();
        npcAudio.playOnAwake = false;

        NPCWandererDialogue npc = npcObj.AddComponent<NPCWandererDialogue>();
        npc.stayInPlace = true;
        npc.useCutsceneDialogueSystem = true;
        npc.disableDialogueModal = true;
        npc.triggerOnProximity = true;
        npc.triggerOnTouch = true;
        npc.triggerOnClick = true;
        npc.triggerDistance = 2.0f;
        npc.leaveDistanceToResume = 3.5f;
        npc.audioSource = npcAudio;
        if (playerTransform != null) npc.playerTransform = playerTransform;
        npc.dialogues = BuildPakBayuDialogues();

        if (npc.onDialogueEnd == null)
            npc.onDialogueEnd = new UnityEngine.Events.UnityEvent();
        npc.onDialogueEnd.AddListener(TriggerPartnerWalkAndLandslide);
        EnsurePartnerVisualModel(npc);
        partnerShiftNpc = npc;

        EnsurePakBayuExplorationTriggerAndHT(root);
        if (requireExplorationTriggerForPakBayu && !hasPakBayuSpawned && Application.isPlaying)
        {
            npcObj.SetActive(false);
        }

        if (!cachedHutanObjects.Contains(root)) cachedHutanObjects.Add(root);
        return root;
    }

    private void EnsurePakBayuExplorationTriggerAndHT(GameObject eventRoot)
    {
        if (eventRoot == null) return;

        // 1. Cube Trigger Area untuk memicu HT & kemunculan Pak Bayu
        if (pakBayuAppearanceTrigger == null)
        {
            Transform existingTrig = eventRoot.transform.Find("Cube_Trigger_Muncul_PakBayu");
            if (existingTrig == null)
            {
                GameObject existingGlobal = FindGameObjectIncludingInactive("Cube_Trigger_Muncul_PakBayu");
                if (existingGlobal != null) existingTrig = existingGlobal.transform;
            }

            if (existingTrig == null)
            {
                GameObject trigObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
                trigObj.name = "Cube_Trigger_Muncul_PakBayu";
                trigObj.transform.SetParent(eventRoot.transform, false);

                Vector3 defaultTrigPos = partnerShiftNpc != null
                    ? partnerShiftNpc.transform.position + new Vector3(0f, 1.5f, 4f)
                    : eventRoot.transform.position + new Vector3(0f, 1.5f, 4f);
                Terrain activeT = terrainHutan != null ? terrainHutan.GetComponent<Terrain>() : Terrain.activeTerrain;
                if (activeT != null)
                {
                    defaultTrigPos.y = activeT.SampleHeight(defaultTrigPos) + activeT.transform.position.y + 1.5f;
                }
                trigObj.transform.position = defaultTrigPos;
                trigObj.transform.localScale = new Vector3(4.5f, 3.2f, 4.5f);
                existingTrig = trigObj.transform;
            }

            BoxCollider box = existingTrig.GetComponent<BoxCollider>();
            if (box == null) box = existingTrig.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            pakBayuAppearanceTrigger = box;
        }

        if (pakBayuAppearanceTrigger != null)
        {
            pakBayuAppearanceTrigger.isTrigger = true;
            PakBayuAppearanceTrigger trigComp = pakBayuAppearanceTrigger.GetComponent<PakBayuAppearanceTrigger>();
            if (trigComp == null) trigComp = pakBayuAppearanceTrigger.gameObject.AddComponent<PakBayuAppearanceTrigger>();
            trigComp.prologueManager = this;
            EnsureTriggerVisualMesh(pakBayuAppearanceTrigger.gameObject, new Color(0.20f, 0.90f, 0.45f, 0.35f));
        }

        // 2. Cutscene HT Pak Bayu (memberi tahu posisinya di tenda)
        if (pakBayuHTCutscene == null)
        {
            Transform existingHT = eventRoot.transform.Find("Cutscene_HT_PakBayu_Tenda");
            if (existingHT == null)
            {
                GameObject htObj = new GameObject("Cutscene_HT_PakBayu_Tenda");
                htObj.transform.SetParent(eventRoot.transform, false);
                AudioSource htAudio = htObj.AddComponent<AudioSource>();
                htAudio.playOnAwake = false;
                htAudio.spatialBlend = 0f;

                GlobalCutsceneController htCtrl = htObj.AddComponent<GlobalCutsceneController>();
                htCtrl.playerController = playerController;
                htCtrl.playerCamera = playerCamera;
                GameObject mcObj = GameObject.Find("MobileControll");
                if (mcObj != null) htCtrl.mobileController = mcObj;
                htCtrl.cutsceneText = GetOrCreateHTCutsceneText();
                htCtrl.audioSource = htAudio;
                htCtrl.stopAudioOnStart = true;
                htCtrl.playAudioOnCutsceneStart = false;
                htCtrl.fadeOutAudioOnCutsceneEnd = true;
                htCtrl.audioFadeOutDuration = 0.4f;
                htCtrl.lockPlayer = lockPlayerDuringPakBayuHT;
                htCtrl.allowLookAround = true;
                htCtrl.useSeatedCameraHeight = false;
                htCtrl.restoreCameraAfterCutscene = false;
                htCtrl.useFade = false;
                htCtrl.showSkipButton = true;
                htCtrl.defaultTypingSpeed = 0.03f;
                htCtrl.steps = BuildPakBayuHTSteps();
                pakBayuHTCutscene = htCtrl;
            }
            else
            {
                pakBayuHTCutscene = existingHT.GetComponent<GlobalCutsceneController>();
            }
        }

        if (pakBayuHTCutscene != null)
        {
            if (pakBayuHTCutscene.playerController == null) pakBayuHTCutscene.playerController = playerController;
            if (pakBayuHTCutscene.playerCamera == null) pakBayuHTCutscene.playerCamera = playerCamera;
            if (pakBayuHTCutscene.cutsceneText == null) pakBayuHTCutscene.cutsceneText = GetOrCreateHTCutsceneText();
            if (pakBayuHTCutscene.audioSource == null)
            {
                pakBayuHTCutscene.audioSource = pakBayuHTCutscene.GetComponent<AudioSource>();
                if (pakBayuHTCutscene.audioSource == null)
                    pakBayuHTCutscene.audioSource = pakBayuHTCutscene.gameObject.AddComponent<AudioSource>();
            }
            pakBayuHTCutscene.audioSource.spatialBlend = 0f;
            pakBayuHTCutscene.lockPlayer = lockPlayerDuringPakBayuHT;
            if (pakBayuHTCutscene.steps == null || pakBayuHTCutscene.steps.Count == 0)
            {
                pakBayuHTCutscene.steps = BuildPakBayuHTSteps();
            }

            AudioClip staticClip = pakBayuHTStaticClip;
            for (int i = 0; i < pakBayuHTCutscene.steps.Count; i++)
            {
                var st = pakBayuHTCutscene.steps[i];
                if (st != null && st.isNpcSpeaker && st.audioClip == null)
                {
                    if (staticClip == null) staticClip = CreateProceduralRadioStaticClip();
                    st.audioClip = staticClip;
                    st.audioVolume = i == 0 ? 0.6f : 0.42f;
                }
            }
        }

        // 3. Container Waypoint Pak Bayu (agar mudah diatur di Hierarchy / Scene View)
        Transform wpContainer = eventRoot.transform.Find("Waypoints_PakBayu_Ke_Longsor");
        if (wpContainer == null)
        {
            GameObject wpRoot = new GameObject("Waypoints_PakBayu_Ke_Longsor");
            wpRoot.transform.SetParent(eventRoot.transform, false);
            wpContainer = wpRoot.transform;
        }

        // Bersihkan entri null jika ada di Inspector
        if (partnerWalkWaypoints == null) partnerWalkWaypoints = new List<Transform>();
        partnerWalkWaypoints.RemoveAll(t => t == null);

        // Jika belum ada waypoint sama sekali, buatkan titik awal (WP_1..WP_N) di antara posisi Pak Bayu dan Target_Area_Tong_Longsor
        if (wpContainer.childCount == 0 && partnerWalkWaypoints.Count == 0)
        {
            Vector3 startPos = pakBayuSpawnPoint != null
                ? pakBayuSpawnPoint.position
                : (partnerShiftNpc != null ? partnerShiftNpc.transform.position : eventRoot.transform.position);
            Vector3 endPos = partnerTongDestination != null
                ? partnerTongDestination.position
                : startPos + Vector3.forward * 12f;

            Terrain activeT = terrainHutan != null ? terrainHutan.GetComponent<Terrain>() : Terrain.activeTerrain;
            int count = Mathf.Clamp(defaultPartnerWaypointCount, 1, 12);

            for (int i = 1; i <= count; i++)
            {
                float t = (float)i / (count + 1);
                Vector3 pos = Vector3.Lerp(startPos, endPos, t);
                if (activeT != null)
                {
                    pos.y = activeT.SampleHeight(pos) + activeT.transform.position.y;
                }

                GameObject wpObj = new GameObject("WP_" + i + "_PakBayu");
                wpObj.transform.SetParent(wpContainer, false);
                wpObj.transform.position = pos;
                partnerWalkWaypoints.Add(wpObj.transform);
            }
        }
        else if (partnerWalkWaypoints.Count == 0 && wpContainer.childCount > 0)
        {
            for (int i = 0; i < wpContainer.childCount; i++)
            {
                Transform child = wpContainer.GetChild(i);
                if (child != null) partnerWalkWaypoints.Add(child);
            }
        }
    }

    private List<CutsceneStep> BuildPakBayuHTSteps()
    {
        return new List<CutsceneStep>
        {
            new CutsceneStep
            {
                delay = 0.15f,
                message = "[HT - Pak Bayu]\n\"Kresek... Halo, monitor? Sinyalnya baru nyambung lagi nih...\"",
                isNpcSpeaker = true,
                typingSpeed = 0.028f,
                holdDuration = 1.6f,
                clearText = false
            },
            new CutsceneStep
            {
                delay = 0.25f,
                message = "[HT - Pak Bayu]\n\"Saya sudah balik ke area tenda. Kalau ada pesan dari Komandan, langsung temui saya di tenda ya, ganti.\"",
                isNpcSpeaker = true,
                typingSpeed = 0.028f,
                holdDuration = 2.2f,
                clearText = false
            },
            new CutsceneStep
            {
                delay = 0.2f,
                message = "Akhirnya HT Pak Bayu masuk juga. Aku harus segera menemuinya di tenda!",
                isNpcSpeaker = false,
                typingSpeed = 0.028f,
                holdDuration = 1.8f,
                clearText = true
            }
        };
    }

    public void TriggerPakBayuAppearance()
    {
        if (hasTriggeredPakBayuAppearance) return;
        hasTriggeredPakBayuAppearance = true;
        StartCoroutine(PlayPakBayuHTAndSpawnRoutine());
    }

    private IEnumerator PlayPakBayuHTAndSpawnRoutine()
    {
        // 1. Putar komunikasi HT Pak Bayu memberi tahu posisinya di tenda
        if (pakBayuHTCutscene != null)
        {
            pakBayuHTCutscene.lockPlayer = lockPlayerDuringPakBayuHT;
            pakBayuHTCutscene.PlayCutscene();
            while (pakBayuHTCutscene.IsPlaying())
            {
                yield return null;
            }
        }

        // 2. Tentukan posisi spawn Pak Bayu (di tenda)
        if (partnerShiftNpc != null)
        {
            Vector3 spawnPos = pakBayuSpawnPoint != null
                ? pakBayuSpawnPoint.position
                : partnerShiftNpc.transform.position;

            if (snapPakBayuSpawnToTerrain)
            {
                Terrain activeT = terrainHutan != null ? terrainHutan.GetComponent<Terrain>() : Terrain.activeTerrain;
                if (activeT != null)
                {
                    spawnPos.y = activeT.SampleHeight(spawnPos) + activeT.transform.position.y;
                }
            }

            // 3. Anti Pop-in: tunggu sampai player tidak melihat langsung ke titik spawn (dengan timeout agar tidak softlock)
            if (enableAntiPopIn)
            {
                float waited = 0f;
                float maxWait = Mathf.Max(0.1f, maxAntiPopInWaitTime);
                while (waited < maxWait && !IsSpawnPointSafeFromPopIn(spawnPos))
                {
                    waited += Time.deltaTime;
                    yield return null;
                }
            }

            partnerShiftNpc.transform.position = spawnPos;
            if (pakBayuSpawnPoint != null)
            {
                partnerShiftNpc.transform.rotation = pakBayuSpawnPoint.rotation;
            }
            partnerShiftNpc.gameObject.SetActive(true);
            hasPakBayuSpawned = true;
        }

        // 4. Perbarui objektif misi ke tenda Pak Bayu
        if (!hasTriggeredPartnerLandslide && !hasTriggeredStorm)
        {
            ShowObjective("[!] " + missionObjectiveMeetPakBayuAtTent);
        }
    }

    private bool IsSpawnPointSafeFromPopIn(Vector3 spawnPos)
    {
        if (playerCamera == null) return true;

        Vector3 camPos = playerCamera.transform.position;
        Vector3 targetEyePos = spawnPos + Vector3.up * 1.2f;
        Vector3 toSpawn = targetEyePos - camPos;
        float dist = toSpawn.magnitude;

        // Cukup jauh dari player -> aman langsung spawn
        if (dist >= minSafeSpawnDistance) return true;

        // Di luar sudut pandang kamera -> aman langsung spawn
        float angle = Vector3.Angle(playerCamera.transform.forward, toSpawn.normalized);
        if (angle > antiPopInViewAngle) return true;

        // Terhalang objek/tenda/bukit (Line-of-Sight occlusion) -> aman langsung spawn
        if (checkLineOfSightOcclusion && dist > 0.5f)
        {
            if (Physics.Linecast(camPos + toSpawn.normalized * 0.4f, targetEyePos, out RaycastHit hit, antiPopInObstacleMask, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider != null &&
                    (playerTransform == null || !hit.transform.IsChildOf(playerTransform)) &&
                    (partnerShiftNpc == null || !hit.transform.IsChildOf(partnerShiftNpc.transform)))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private void EnsurePartnerVisualModel(NPCWandererDialogue partnerNpc)
    {
        if (partnerNpc == null) return;

#if UNITY_EDITOR
        const string policeFbxPath = "Assets/CUSTOM/Scenes/Karthulia/Character/police-officer/police-officer.fbx";
        const string policeTexPath = "Assets/CUSTOM/Scenes/Karthulia/Character/police-officer/textures/lapd1.png";
        const string policeMatPath = "Assets/CUSTOM/Scenes/Karthulia/Character/police-officer/M_PoliceOfficer.mat";
        const string policeCtrlPath = "Assets/CUSTOM/Scenes/Karthulia/Character/police-officer/PoliceOfficer.controller";

        // 1. Pastikan animasi bawaan di dalam police-officer.fbx di-import & loop aktif
        UnityEditor.ModelImporter importer = UnityEditor.AssetImporter.GetAtPath(policeFbxPath) as UnityEditor.ModelImporter;
        if (importer != null)
        {
            bool needsReimport = false;
            if (!importer.importAnimation)
            {
                importer.importAnimation = true;
                needsReimport = true;
            }
            if (importer.clipAnimations == null || importer.clipAnimations.Length == 0)
            {
                UnityEditor.ModelImporterClipAnimation[] defaultClips = importer.defaultClipAnimations;
                if (defaultClips != null && defaultClips.Length > 0)
                {
                    for (int c = 0; c < defaultClips.Length; c++)
                    {
                        defaultClips[c].loopTime = true;
                        defaultClips[c].loopPose = true;
                    }
                    importer.clipAnimations = defaultClips;
                    needsReimport = true;
                }
            }
            else
            {
                UnityEditor.ModelImporterClipAnimation[] clips = importer.clipAnimations;
                bool clipChanged = false;
                for (int c = 0; c < clips.Length; c++)
                {
                    if (!clips[c].loopTime)
                    {
                        clips[c].loopTime = true;
                        clips[c].loopPose = true;
                        clipChanged = true;
                    }
                }
                if (clipChanged)
                {
                    importer.clipAnimations = clips;
                    needsReimport = true;
                }
            }
            if (needsReimport)
            {
                importer.SaveAndReimport();
            }
        }

        // 2. Muat Prefab/FBX police-officer
        GameObject loadedPoliceFbx = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(policeFbxPath);
        if (loadedPoliceFbx != null)
        {
            partnerModelPrefab = loadedPoliceFbx;
        }

        // 3. Muat atau buat Material Built-in RP (Standard) dengan texture lapd1.png
        Material loadedPoliceMat = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(policeMatPath);
        Texture2D loadedPoliceTex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(policeTexPath);
        if (loadedPoliceMat == null)
        {
            Shader stdShader = Shader.Find("Standard");
            if (stdShader == null) stdShader = Shader.Find("Legacy Shaders/Diffuse");
            if (stdShader != null)
            {
                loadedPoliceMat = new Material(stdShader);
                loadedPoliceMat.name = "M_PoliceOfficer";
                if (loadedPoliceTex != null) loadedPoliceMat.mainTexture = loadedPoliceTex;
                if (loadedPoliceMat.HasProperty("_Glossiness")) loadedPoliceMat.SetFloat("_Glossiness", 0.2f);
                if (loadedPoliceMat.HasProperty("_Metallic")) loadedPoliceMat.SetFloat("_Metallic", 0f);
                UnityEditor.AssetDatabase.CreateAsset(loadedPoliceMat, policeMatPath);
                UnityEditor.AssetDatabase.SaveAssets();
            }
        }
        else if (loadedPoliceTex != null && loadedPoliceMat.mainTexture == null)
        {
            loadedPoliceMat.mainTexture = loadedPoliceTex;
            UnityEditor.EditorUtility.SetDirty(loadedPoliceMat);
        }
        if (loadedPoliceMat != null) partnerModelMaterial = loadedPoliceMat;

        // 4. Muat atau buat AnimatorController dengan 2 State:
        //    - Default: "Idle" (berdiri tegak biasa, kedua kaki sejajar, tangan rileks di samping badan, napas pelan)
        //    - "Walk" (aktif HANYA saat Walk == true setelah dialog selesai, dari police-officer.fbx)
        const string idleFbxPath = "Assets/CUSTOM/Prefab/CORPSE/Old Man Idle.fbx";
        const string oldIdleAnimPath = "Assets/CUSTOM/Scenes/Karthulia/Character/police-officer/PoliceOfficer_Idle.anim";
        const string policeIdleAnimPath = "Assets/CUSTOM/Scenes/Karthulia/Character/police-officer/PoliceOfficer_Idle_Standing.anim";

        // Hapus clip idle lama yang posenya membungkuk/akan berjalan agar folder bersih
        if (UnityEditor.AssetDatabase.LoadAssetAtPath<AnimationClip>(oldIdleAnimPath) != null)
        {
            UnityEditor.AssetDatabase.DeleteAsset(oldIdleAnimPath);
        }

        AnimationClip walkClip = null;
        UnityEngine.Object[] fbxSubAssets = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(policeFbxPath);
        if (fbxSubAssets != null)
        {
            for (int i = 0; i < fbxSubAssets.Length; i++)
            {
                AnimationClip clip = fbxSubAssets[i] as AnimationClip;
                if (clip != null && !clip.name.StartsWith("__preview__"))
                {
                    walkClip = clip;
                    break;
                }
            }
        }

        AnimationClip idleClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AnimationClip>(policeIdleAnimPath);
        if (idleClip == null)
        {
            AnimationClip srcIdleClip = null;
            UnityEngine.Object[] idleSubAssets = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(idleFbxPath);
            if (idleSubAssets != null)
            {
                for (int i = 0; i < idleSubAssets.Length; i++)
                {
                    AnimationClip clip = idleSubAssets[i] as AnimationClip;
                    if (clip != null && !clip.name.StartsWith("__preview__"))
                    {
                        srcIdleClip = clip;
                        break;
                    }
                }
            }

            idleClip = new AnimationClip();
            idleClip.name = "PoliceOfficer_Idle_Standing";
            idleClip.frameRate = 30f;
            float idleDuration = 3.0f;

            // 1. Salin kurva rotasi lengan, bahu & tangan dari Old Man Idle (agar tangan rileks di samping badan, tidak T-Pose)
            if (srcIdleClip != null)
            {
                idleDuration = Mathf.Max(2.0f, srcIdleClip.length);
                UnityEditor.EditorCurveBinding[] bindings = UnityEditor.AnimationUtility.GetCurveBindings(srcIdleClip);
                for (int b = 0; b < bindings.Length; b++)
                {
                    string path = bindings[b].path ?? "";
                    string prop = bindings[b].propertyName ?? "";
                    if (!prop.StartsWith("m_LocalRotation")) continue;

                    bool isUpperLimb = path.Contains("Shoulder") || path.Contains("Arm") || path.Contains("Hand");
                    if (!isUpperLimb) continue;

                    AnimationCurve curve = UnityEditor.AnimationUtility.GetEditorCurve(srcIdleClip, bindings[b]);
                    if (curve != null)
                    {
                        UnityEditor.AnimationUtility.SetEditorCurve(idleClip, bindings[b], curve);
                    }
                }
            }

            // 2. Tegakkan pinggul, tulang belakang, kepala & kedua kaki agar BERDIRI TEGAK BIASA (tidak membungkuk / tidak posisi akan melangkah)
            SetConstantQuaternionCurve(idleClip, "mixamorig:Hips", Quaternion.identity, idleDuration);
            SetBreathingQuaternionCurve(idleClip, "mixamorig:Hips/mixamorig:Spine", Quaternion.identity, Quaternion.Euler(1.5f, 0f, 0f), idleDuration);
            SetBreathingQuaternionCurve(idleClip, "mixamorig:Hips/mixamorig:Spine/mixamorig:Spine1", Quaternion.identity, Quaternion.Euler(2.0f, 0f, 0f), idleDuration);
            SetConstantQuaternionCurve(idleClip, "mixamorig:Hips/mixamorig:Spine/mixamorig:Spine1/mixamorig:Spine2", Quaternion.identity, idleDuration);
            SetConstantQuaternionCurve(idleClip, "mixamorig:Hips/mixamorig:Spine/mixamorig:Spine1/mixamorig:Spine2/mixamorig:Neck", Quaternion.identity, idleDuration);
            SetBreathingQuaternionCurve(idleClip, "mixamorig:Hips/mixamorig:Spine/mixamorig:Spine1/mixamorig:Spine2/mixamorig:Neck/mixamorig:Head", Quaternion.Euler(0f, -2f, 0f), Quaternion.Euler(1.5f, 2f, 0f), idleDuration);

            // Kedua kaki lurus sejajar menapak tanah (bukan langkah berjalan)
            SetConstantQuaternionCurve(idleClip, "mixamorig:Hips/mixamorig:LeftUpLeg", new Quaternion(0f, 0f, 0.9994f, 0.035f).normalized, idleDuration);
            SetConstantQuaternionCurve(idleClip, "mixamorig:Hips/mixamorig:LeftUpLeg/mixamorig:LeftLeg", Quaternion.identity, idleDuration);
            SetConstantQuaternionCurve(idleClip, "mixamorig:Hips/mixamorig:LeftUpLeg/mixamorig:LeftLeg/mixamorig:LeftFoot", new Quaternion(0.48f, 0f, 0f, 0.877f).normalized, idleDuration);
            SetConstantQuaternionCurve(idleClip, "mixamorig:Hips/mixamorig:LeftUpLeg/mixamorig:LeftLeg/mixamorig:LeftFoot/mixamorig:LeftToeBase", new Quaternion(0.26f, 0f, 0f, 0.966f).normalized, idleDuration);

            SetConstantQuaternionCurve(idleClip, "mixamorig:Hips/mixamorig:RightUpLeg", new Quaternion(0f, 0f, 0.9994f, -0.035f).normalized, idleDuration);
            SetConstantQuaternionCurve(idleClip, "mixamorig:Hips/mixamorig:RightUpLeg/mixamorig:RightLeg", Quaternion.identity, idleDuration);
            SetConstantQuaternionCurve(idleClip, "mixamorig:Hips/mixamorig:RightUpLeg/mixamorig:RightLeg/mixamorig:RightFoot", new Quaternion(0.48f, 0f, 0f, 0.877f).normalized, idleDuration);
            SetConstantQuaternionCurve(idleClip, "mixamorig:Hips/mixamorig:RightUpLeg/mixamorig:RightLeg/mixamorig:RightFoot/mixamorig:RightToeBase", new Quaternion(0.26f, 0f, 0f, 0.966f).normalized, idleDuration);

            UnityEditor.AnimationClipSettings clipSettings = UnityEditor.AnimationUtility.GetAnimationClipSettings(idleClip);
            clipSettings.loopTime = true;
            clipSettings.loopBlend = true;
            UnityEditor.AnimationUtility.SetAnimationClipSettings(idleClip, clipSettings);

            UnityEditor.AssetDatabase.CreateAsset(idleClip, policeIdleAnimPath);
            UnityEditor.AssetDatabase.SaveAssets();
        }

        UnityEditor.Animations.AnimatorController policeCtrl =
            UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(policeCtrlPath);
        bool needsControllerRebuild = policeCtrl == null;
        if (!needsControllerRebuild && policeCtrl.layers != null && policeCtrl.layers.Length > 0)
        {
            var smCheck = policeCtrl.layers[0].stateMachine;
            bool hasIdle = false;
            bool hasWalk = false;
            if (smCheck != null && smCheck.states != null)
            {
                for (int s = 0; s < smCheck.states.Length; s++)
                {
                    var st = smCheck.states[s].state;
                    if (st == null) continue;
                    if (st.name == "Idle" && st.motion == idleClip) hasIdle = true;
                    if (st.name == "Walk" && st.motion == walkClip) hasWalk = true;
                }
            }
            if (!hasIdle || !hasWalk || smCheck == null || smCheck.defaultState == null || smCheck.defaultState.name != "Idle")
            {
                needsControllerRebuild = true;
            }
        }

        if (needsControllerRebuild)
        {
            if (policeCtrl != null)
            {
                UnityEditor.AssetDatabase.DeleteAsset(policeCtrlPath);
            }
            policeCtrl = UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPath(policeCtrlPath);
            if (policeCtrl != null)
            {
                policeCtrl.AddParameter("Walk", AnimatorControllerParameterType.Bool);
                var sm = policeCtrl.layers[0].stateMachine;

                var idleState = sm.AddState("Idle", new Vector3(260f, 80f, 0f));
                if (idleClip != null) idleState.motion = idleClip;
                sm.defaultState = idleState;

                var walkState = sm.AddState("Walk", new Vector3(260f, 200f, 0f));
                if (walkClip != null) walkState.motion = walkClip;

                var toWalk = idleState.AddTransition(walkState);
                toWalk.hasExitTime = false;
                toWalk.duration = 0.2f;
                toWalk.AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0f, "Walk");

                var toIdle = walkState.AddTransition(idleState);
                toIdle.hasExitTime = false;
                toIdle.duration = 0.2f;
                toIdle.AddCondition(UnityEditor.Animations.AnimatorConditionMode.IfNot, 0f, "Walk");

                UnityEditor.EditorUtility.SetDirty(policeCtrl);
                UnityEditor.AssetDatabase.SaveAssets();
            }
        }
        if (policeCtrl != null) partnerAnimatorController = policeCtrl;
#endif

        // 5. Cek apakah child police-officer sudah terpasang di NPC_Pak_Bayu
        Transform existingPolice = partnerNpc.transform.Find("police-officer");
        if (existingPolice != null && existingPolice.GetComponentInChildren<SkinnedMeshRenderer>(true) != null)
        {
            ApplyPartnerVisualSettings(partnerNpc, existingPolice.gameObject);
            return;
        }

        // 6. Hapus model lama (misal mabok-man, Capsule, placeholder) sebelum pasang police-officer
        for (int i = partnerNpc.transform.childCount - 1; i >= 0; i--)
        {
            Transform child = partnerNpc.transform.GetChild(i);
            if (child == null) continue;
            bool isOldModel = child.name == "mabok-man" ||
                              child.name == "Capsule" ||
                              child.name == "Model_Character" ||
                              child.name == "Model_Character_Placeholder" ||
                              child.name == "police-officer" ||
                              child.GetComponentInChildren<SkinnedMeshRenderer>(true) != null;
            if (isOldModel)
            {
                if (Application.isPlaying) Destroy(child.gameObject);
                else DestroyImmediate(child.gameObject);
            }
        }

        // 7. Pasang model police-officer sebagai child permanen (bekerja di Editor & Android APK!)
        if (partnerModelPrefab != null)
        {
            GameObject inst = Instantiate(partnerModelPrefab, partnerNpc.transform);
            inst.name = "police-officer";
            inst.SetActive(true);

            ApplyPartnerVisualSettings(partnerNpc, inst);
            return;
        }

        // Fallback darurat hanya jika partnerModelPrefab belum ter-assign sama sekali
        if (partnerNpc.GetComponentInChildren<SkinnedMeshRenderer>(true) != null) return;
        NPCWandererDialogue[] allNpcs = FindObjectsByType<NPCWandererDialogue>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < allNpcs.Length; i++)
        {
            NPCWandererDialogue donor = allNpcs[i];
            if (donor == null || donor == partnerNpc) continue;

            SkinnedMeshRenderer donorSmr = donor.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (donorSmr == null) continue;

            Transform modelRoot = donorSmr.transform;
            while (modelRoot.parent != null && modelRoot.parent != donor.transform)
            {
                modelRoot = modelRoot.parent;
            }

            GameObject clonedModel = Instantiate(modelRoot.gameObject, partnerNpc.transform);
            clonedModel.name = modelRoot.name;
            clonedModel.transform.localPosition = Vector3.zero;
            clonedModel.transform.localRotation = Quaternion.identity;
            clonedModel.transform.localScale = modelRoot.localScale;
            clonedModel.SetActive(true);
            ApplyPartnerVisualSettings(partnerNpc, clonedModel);
            break;
        }
    }

    private void ApplyPartnerVisualSettings(NPCWandererDialogue partnerNpc, GameObject modelObj)
    {
        if (partnerNpc == null || modelObj == null) return;

        // Skala police-officer = 130 agar proporsi tubuh Pak Bayu pas dengan tinggi kamera player
        modelObj.transform.localPosition = Vector3.zero;
        modelObj.transform.localRotation = Quaternion.identity;
        modelObj.transform.localScale = modelObj.name == "police-officer"
            ? new Vector3(130f, 130f, 130f)
            : Vector3.one;

        Renderer[] rends = modelObj.GetComponentsInChildren<Renderer>(true);
        for (int r = 0; r < rends.Length; r++)
        {
            if (rends[r] == null) continue;
            if (partnerModelMaterial != null)
            {
                rends[r].sharedMaterial = partnerModelMaterial;
            }
            // Matikan shadow pada karakter NPC agar tetap ringan 60 FPS di Mobile
            rends[r].shadowCastingMode = ShadowCastingMode.Off;
            rends[r].receiveShadows = false;
            if (rends[r] is SkinnedMeshRenderer smr)
            {
                // Cegah karakter tiba-tiba hilang karena frustum culling saat animasi
                smr.updateWhenOffscreen = true;
            }
        }

        Animator anim = modelObj.GetComponentInChildren<Animator>(true);
        if (anim == null) anim = modelObj.AddComponent<Animator>();
        if (partnerAnimatorController != null)
        {
            anim.runtimeAnimatorController = partnerAnimatorController;
        }
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        anim.applyRootMotion = false;
        if (Application.isPlaying && !hasTriggeredPartnerLandslide && anim.runtimeAnimatorController != null)
        {
            anim.SetBool("Walk", false);
        }
        partnerNpc.animator = anim;
    }

#if UNITY_EDITOR
    private static void SetConstantQuaternionCurve(AnimationClip clip, string path, Quaternion q, float duration)
    {
        clip.SetCurve(path, typeof(Transform), "localRotation.x", AnimationCurve.Linear(0f, q.x, duration, q.x));
        clip.SetCurve(path, typeof(Transform), "localRotation.y", AnimationCurve.Linear(0f, q.y, duration, q.y));
        clip.SetCurve(path, typeof(Transform), "localRotation.z", AnimationCurve.Linear(0f, q.z, duration, q.z));
        clip.SetCurve(path, typeof(Transform), "localRotation.w", AnimationCurve.Linear(0f, q.w, duration, q.w));
    }

    private static void SetBreathingQuaternionCurve(AnimationClip clip, string path, Quaternion qA, Quaternion qB, float duration)
    {
        float mid = duration * 0.5f;
        clip.SetCurve(path, typeof(Transform), "localRotation.x", new AnimationCurve(new Keyframe(0f, qA.x), new Keyframe(mid, qB.x), new Keyframe(duration, qA.x)));
        clip.SetCurve(path, typeof(Transform), "localRotation.y", new AnimationCurve(new Keyframe(0f, qA.y), new Keyframe(mid, qB.y), new Keyframe(duration, qA.y)));
        clip.SetCurve(path, typeof(Transform), "localRotation.z", new AnimationCurve(new Keyframe(0f, qA.z), new Keyframe(mid, qB.z), new Keyframe(duration, qA.z)));
        clip.SetCurve(path, typeof(Transform), "localRotation.w", new AnimationCurve(new Keyframe(0f, qA.w), new Keyframe(mid, qB.w), new Keyframe(duration, qA.w)));
    }
#endif

    public void SyncLandslideColliderToSlopeMesh(GameObject blockerRoot)
    {
        if (blockerRoot == null) return;

        Transform slopeT = blockerRoot.transform.Find("Longsor_Mesh_CurvedSlope");
        if (slopeT == null) return;

        // Pastikan mesh prosedural selalu terpasang (penting saat scene dibuka ulang / APK build!)
        MeshFilter mf = slopeT.GetComponent<MeshFilter>();
        if (mf != null && mf.sharedMesh == null)
        {
            mf.sharedMesh = CreateCurvedLandslideMesh(7.2f, 5.6f, 3.6f, 14, 12);
        }

        // Hapus BoxCollider & MeshCollider di parent maupun di Longsor_Mesh_CurvedSlope (karena Longsor_Mesh_CurvedSlope
        // punya localScale besar (2,4,3) yang membuat BoxCollider-nya meluber jauh ke depan menutupi trigger dialog!)
        BoxCollider oldParentBox = blockerRoot.GetComponent<BoxCollider>();
        if (oldParentBox != null)
        {
            if (Application.isPlaying) Destroy(oldParentBox);
            else DestroyImmediate(oldParentBox);
        }
        MeshCollider oldMc = slopeT.GetComponent<MeshCollider>();
        if (oldMc != null)
        {
            if (Application.isPlaying) Destroy(oldMc);
            else DestroyImmediate(oldMc);
        }
        BoxCollider oldSlopeBc = slopeT.GetComponent<BoxCollider>();
        if (oldSlopeBc != null)
        {
            if (Application.isPlaying) Destroy(oldSlopeBc);
            else DestroyImmediate(oldSlopeBc);
        }

        // 1. Dinding BoxCollider BESAR tegak lurus (Wall_Blocker_Longsor, localScale 1,1,1 -> ukuran world akurat 18m x 10m x 6m)
        //    agar player MUSTAHIL melewati, memanjat, atau menyelip di sisi kiri/kanan area longsor!
        Transform wallT = blockerRoot.transform.Find("Wall_Blocker_Longsor");
        GameObject wallObj = wallT != null ? wallT.gameObject : new GameObject("Wall_Blocker_Longsor");
        if (wallT == null)
        {
            wallObj.transform.SetParent(blockerRoot.transform, false);
        }
        wallObj.transform.position = slopeT.position;
        wallObj.transform.rotation = Quaternion.Euler(0f, slopeT.eulerAngles.y, 0f);
        wallObj.transform.localScale = Vector3.one;

        BoxCollider wallBc = wallObj.GetComponent<BoxCollider>();
        if (wallBc == null) wallBc = wallObj.AddComponent<BoxCollider>();
        wallBc.center = new Vector3(0f, 4.5f, 0f);
        wallBc.size = new Vector3(18f, 10f, 6f);
        wallBc.isTrigger = false;
        wallBc.enabled = true;

        // 2. Pastikan Trigger_Cek_PakBayu_Longsor berada TEPAT DI DEPAN Wall_Blocker_Longsor (arah datang pemain / pertigaan)
        //    sehingga pemain PASTI masuk trigger dialog Pak Bayu sebelum mentok dinding longsor!
        Transform checkTrigT = blockerRoot.transform.Find("Trigger_Cek_PakBayu_Longsor");
        if (checkTrigT != null)
        {
            // Arah ke pemain / pertigaan (bukan menebak forward saja, pastikan selalu menghadap ke sisi pertigaan/Pak Bayu)
            Vector3 dirTowardApproach = -wallObj.transform.forward;
            if (partnerShiftNpc != null)
            {
                Vector3 toNpcStart = partnerShiftNpc.transform.position - wallObj.transform.position;
                toNpcStart.y = 0f;
                if (toNpcStart.sqrMagnitude > 1f && Vector3.Dot(dirTowardApproach, toNpcStart) < 0f)
                {
                    dirTowardApproach = -dirTowardApproach;
                }
            }
            dirTowardApproach.y = 0f;
            dirTowardApproach = dirTowardApproach.sqrMagnitude > 0.01f ? dirTowardApproach.normalized : Vector3.forward;

            // Dinding tebal 6m -> tepi depannya di +3m; taruh trigger di +5.2m (rentang +2.7m s/d +7.7m di depan dinding!)
            Vector3 frontOfWall = wallObj.transform.position + dirTowardApproach * 5.2f;
            frontOfWall.y = wallObj.transform.position.y + 2.0f;
            checkTrigT.position = frontOfWall;
            checkTrigT.rotation = wallObj.transform.rotation;
            checkTrigT.localScale = new Vector3(14f, 4.5f, 5.0f);

            CutsceneTrigger ct = checkTrigT.GetComponent<CutsceneTrigger>();
            if (ct != null && ct.cutsceneController == null && pakBayuCheckCutscene != null)
            {
                ct.cutsceneController = pakBayuCheckCutscene;
            }
        }
    }

    public void BuildLandslideSlopeVisuals(GameObject blockerRoot)
    {
        if (blockerRoot == null) return;

        // Hapus child visual lama (bola/kubus atau mesh lama) tanpa menyentuh Trigger_Cek_PakBayu_Longsor / Target_LookAt_PakBayu
        for (int i = blockerRoot.transform.childCount - 1; i >= 0; i--)
        {
            Transform ch = blockerRoot.transform.GetChild(i);
            if (ch != null && (ch.name.StartsWith("Longsor_BatuTanah_") || ch.name == "Longsor_Mesh_CurvedSlope" || ch.name.StartsWith("Longsor_BatuAksen_")))
            {
                if (Application.isPlaying) Destroy(ch.gameObject);
                else DestroyImmediate(ch.gameObject);
            }
        }

        Shader earthShader = Shader.Find("Legacy Shaders/Diffuse") ?? Shader.Find("Standard");
        Material earthMat = new Material(earthShader);
        earthMat.name = "M_Longsor_TanahMiring";
        earthMat.color = new Color(0.26f, 0.19f, 0.13f, 1f);

        Material rockMat = new Material(earthShader);
        rockMat.name = "M_Longsor_BatuAksen";
        rockMat.color = new Color(0.30f, 0.29f, 0.27f, 1f);

        // Bangun 1 mesh prosedural miring & melengkung cekung seperti perosotan (rendah di depan -Z, melengkung naik tinggi di belakang +Z)
        GameObject slopeObj = new GameObject("Longsor_Mesh_CurvedSlope");
        slopeObj.transform.SetParent(blockerRoot.transform, false);
        slopeObj.transform.localPosition = Vector3.zero;
        slopeObj.transform.localRotation = Quaternion.identity;
        slopeObj.transform.localScale = Vector3.one;

        MeshFilter mf = slopeObj.AddComponent<MeshFilter>();
        MeshRenderer mr = slopeObj.AddComponent<MeshRenderer>();
        mr.sharedMaterial = earthMat;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
        mf.sharedMesh = CreateCurvedLandslideMesh(7.2f, 5.6f, 3.6f, 14, 12);

        // Tambahkan 3 batu aksen kecil di kaki lereng depan agar terasa alami seperti longsoran tanah & batu
        Vector3[] rockOffsets = new Vector3[]
        {
            new Vector3(-1.6f, 0.22f, -1.9f),
            new Vector3(1.4f, 0.28f, -1.6f),
            new Vector3(0.2f, 0.18f, -2.3f)
        };
        Vector3[] rockScales = new Vector3[]
        {
            new Vector3(0.95f, 0.55f, 0.85f),
            new Vector3(1.15f, 0.65f, 0.90f),
            new Vector3(0.75f, 0.42f, 0.70f)
        };
        for (int i = 0; i < rockOffsets.Length; i++)
        {
            GameObject rk = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            rk.name = "Longsor_BatuAksen_" + (i + 1);
            rk.transform.SetParent(blockerRoot.transform, false);
            rk.transform.localPosition = rockOffsets[i];
            rk.transform.localRotation = Quaternion.Euler(12f * i, 45f * i, 8f * i);
            rk.transform.localScale = rockScales[i];
            Collider c = rk.GetComponent<Collider>();
            if (c != null)
            {
                if (Application.isPlaying) Destroy(c);
                else DestroyImmediate(c);
            }
            Renderer r = rk.GetComponent<Renderer>();
            if (r != null)
            {
                r.sharedMaterial = rockMat;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
        }
    }

    private Mesh CreateCurvedLandslideMesh(float width, float depth, float maxHeight, int cols, int rows)
    {
        Mesh mesh = new Mesh();
        mesh.name = "Procedural_CurvedLandslideSlope";

        int topVertCount = (cols + 1) * (rows + 1);
        // Tambah skirt dasar di sisi belakang, kiri, & kanan agar tidak terlihat bolong di tanah miring
        List<Vector3> verts = new List<Vector3>(topVertCount + (cols + 1) * 2 + (rows + 1) * 2);
        List<Vector2> uvs = new List<Vector2>(topVertCount + (cols + 1) * 2 + (rows + 1) * 2);
        List<int> tris = new List<int>(cols * rows * 6 + (cols + rows) * 12);

        float halfW = width * 0.5f;
        float halfD = depth * 0.5f;

        // 1. Permukaan lereng melengkung cekung (seperti perosotan anak)
        for (int r = 0; r <= rows; r++)
        {
            float t = (float)r / rows; // 0 = depan (-Z, rendah), 1 = belakang (+Z, tinggi)
            float z = Mathf.Lerp(-halfD, halfD, t);

            // Profil melengkung cekung halus: landai di depan, melengkung curam naik di belakang
            float curveH = maxHeight * Mathf.Pow(t, 1.6f);

            for (int c = 0; c <= cols; c++)
            {
                float u = (float)c / cols; // 0..1
                float x = Mathf.Lerp(-halfW, halfW, u);
                float centered = (u - 0.5f) * 2f; // -1..1

                // Sedikit lebih tinggi di tengah & melandai alami ke pinggir
                float sideProfile = 1f - 0.22f * (centered * centered);
                float organicBump = (Mathf.PerlinNoise(u * 3.4f + 1.2f, t * 3.1f + 0.7f) - 0.5f) * 0.34f * Mathf.Sin(t * Mathf.PI);

                float y = Mathf.Max(-0.08f, curveH * sideProfile + organicBump);
                if (r == 0) y = -0.15f; // Tepi depan tertanam rapat ke tanah

                verts.Add(new Vector3(x, y, z));
                uvs.Add(new Vector2(u * 2f, t * 2f));
            }
        }

        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                int i0 = r * (cols + 1) + c;
                int i1 = i0 + 1;
                int i2 = i0 + (cols + 1);
                int i3 = i2 + 1;

                tris.Add(i0); tris.Add(i2); tris.Add(i1);
                tris.Add(i1); tris.Add(i2); tris.Add(i3);
            }
        }

        // 2. Dinding belakang (+Z) turun ke y = -0.8f agar kokoh dari belakang
        int backStart = verts.Count;
        for (int c = 0; c <= cols; c++)
        {
            int topIdx = rows * (cols + 1) + c;
            Vector3 p = verts[topIdx];
            verts.Add(new Vector3(p.x, -0.8f, p.z));
            uvs.Add(new Vector2((float)c / cols, 0f));
        }
        for (int c = 0; c < cols; c++)
        {
            int t0 = rows * (cols + 1) + c;
            int t1 = t0 + 1;
            int b0 = backStart + c;
            int b1 = b0 + 1;
            tris.Add(t0); tris.Add(b0); tris.Add(t1);
            tris.Add(t1); tris.Add(b0); tris.Add(b1);
        }

        // 3. Dinding samping kiri (-X) & kanan (+X) turun ke y = -0.8f
        int leftStart = verts.Count;
        for (int r = 0; r <= rows; r++)
        {
            Vector3 p = verts[r * (cols + 1)];
            verts.Add(new Vector3(p.x, -0.8f, p.z));
            uvs.Add(new Vector2((float)r / rows, 0f));
        }
        for (int r = 0; r < rows; r++)
        {
            int t0 = r * (cols + 1);
            int t1 = (r + 1) * (cols + 1);
            int b0 = leftStart + r;
            int b1 = b0 + 1;
            tris.Add(t0); tris.Add(b0); tris.Add(t1);
            tris.Add(t1); tris.Add(b0); tris.Add(b1);
        }

        int rightStart = verts.Count;
        for (int r = 0; r <= rows; r++)
        {
            Vector3 p = verts[r * (cols + 1) + cols];
            verts.Add(new Vector3(p.x, -0.8f, p.z));
            uvs.Add(new Vector2((float)r / rows, 0f));
        }
        for (int r = 0; r < rows; r++)
        {
            int t0 = r * (cols + 1) + cols;
            int t1 = (r + 1) * (cols + 1) + cols;
            int b0 = rightStart + r;
            int b1 = b0 + 1;
            tris.Add(t0); tris.Add(t1); tris.Add(b0);
            tris.Add(t1); tris.Add(b1); tris.Add(b0);
        }

        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    public void TriggerPartnerWalkAndLandslide()
    {
        if (hasTriggeredPartnerLandslide) return;
        hasTriggeredPartnerLandslide = true;
        StartCoroutine(PlayPartnerWalkAndLandslideRoutine());
    }

    private IEnumerator PlayPartnerWalkAndLandslideRoutine()
    {
        if (partnerShiftNpc == null) yield break;

        // 1. Pak Bayu berjalan mengikuti daftar waypoint dari tenda menuju titik longsor (tidak menembus objek)
        partnerShiftNpc.triggerOnProximity = false;
        partnerShiftNpc.triggerOnTouch = false;
        partnerShiftNpc.triggerOnClick = false;
        partnerShiftNpc.enabled = false; // Ambil alih gerak halus mengikuti waypoint

        Transform npcT = partnerShiftNpc.transform;
        Animator npcAnim = partnerShiftNpc.GetComponentInChildren<Animator>(true);
        if (npcAnim != null) npcAnim.SetBool("Walk", true);

        List<Vector3> routePoints = new List<Vector3>();
        if (partnerWalkWaypoints != null)
        {
            for (int i = 0; i < partnerWalkWaypoints.Count; i++)
            {
                if (partnerWalkWaypoints[i] != null)
                {
                    routePoints.Add(partnerWalkWaypoints[i].position);
                }
            }
        }

        if (partnerTongDestination != null)
        {
            routePoints.Add(partnerTongDestination.position);
        }
        else if (routePoints.Count == 0)
        {
            routePoints.Add(npcT.position + npcT.forward * 10f);
        }

        Terrain activeT = terrainHutan != null ? terrainHutan.GetComponent<Terrain>() : Terrain.activeTerrain;
        float elapsed = 0f;
        float speed = Mathf.Max(0.2f, partnerWalkSpeed);
        float turnSpd = Mathf.Max(0.5f, partnerTurnSpeed);
        float reachSqr = Mathf.Max(0.05f, waypointReachDistance) * Mathf.Max(0.05f, waypointReachDistance);
        float maxDuration = Mathf.Max(3f, maxPartnerWalkDuration);

        for (int wpIdx = 0; wpIdx < routePoints.Count && elapsed < maxDuration && npcT != null; wpIdx++)
        {
            Vector3 currentTarget = routePoints[wpIdx];
            while (elapsed < maxDuration && npcT != null)
            {
                elapsed += Time.deltaTime;
                Vector3 toTarget = currentTarget - npcT.position;
                toTarget.y = 0f;
                if (toTarget.sqrMagnitude <= reachSqr) break;

                Vector3 dir = toTarget.normalized;
                npcT.rotation = Quaternion.Slerp(npcT.rotation, Quaternion.LookRotation(dir), Time.deltaTime * turnSpd);
                Vector3 nextPos = npcT.position + dir * speed * Time.deltaTime;
                if (snapPartnerWalkToTerrain && activeT != null)
                {
                    nextPos.y = activeT.SampleHeight(nextPos) + activeT.transform.position.y;
                }
                npcT.position = nextPos;
                yield return null;
            }
        }

        // 2. TIBA-TIBA: TERIAKAN PAK BAYU + GEMURUH LONGSOR + GUNCANGAN KAMERA!
        if (audioSource != null)
        {
            audioSource.spatialBlend = 0f;
            audioSource.volume = 1f;
            if (partnerScreamSound != null) audioSource.PlayOneShot(partnerScreamSound, 0.95f);
            if (landslideSound == null) landslideSound = CreateProceduralLandslideClip();
            if (landslideSound != null) audioSource.PlayOneShot(landslideSound, 1.0f);
        }

        // Aktifkan gundukan longsor (beserta Trigger_Cek_PakBayu_Longsor) & sembunyikan Pak Bayu yang tertimbun
        if (landslideBlockerObject != null)
        {
            landslideBlockerObject.SetActive(true);
        }
        if (npcT != null)
        {
            npcT.gameObject.SetActive(false);
        }

        // Guncangan kamera ringan selama 1.1 detik
        if (playerCamera != null)
        {
            Vector3 origCamPos = playerCamera.transform.localPosition;
            float shakeElapsed = 0f;
            while (shakeElapsed < 1.1f)
            {
                shakeElapsed += Time.deltaTime;
                float mag = Mathf.Lerp(0.08f, 0f, shakeElapsed / 1.1f);
                playerCamera.transform.localPosition = origCamPos + new Vector3(
                    Mathf.Sin(shakeElapsed * 42f) * mag,
                    Mathf.Cos(shakeElapsed * 37f) * mag,
                    0f
                );
                yield return null;
            }
            playerCamera.transform.localPosition = origCamPos;
        }

        // 3. Monolog panik Player & objektif mendekati longsoran (dialog Pak Bayu terpicu saat player tiba di depan longsoran)
        ShowMonologueAuto(monologuePakBayuLandslide, 5.2f);
        if (!hasTriggeredStorm)
        {
            ShowObjective("[!] " + missionObjectiveApproachLandslide);
        }
    }

    private AudioClip CreateProceduralGroanClip()
    {
        int sampleRate = 8000;
        int lengthSamples = (int)(sampleRate * 1.5f);
        float[] samples = new float[lengthSamples];

        System.Random rnd = new System.Random(88);
        float noiseLP = 0f;
        float phase = 0f;
        for (int i = 0; i < lengthSamples; i++)
        {
            float t = (float)i / sampleRate;
            float env = Mathf.Sin(Mathf.Clamp01(t / 1.5f) * Mathf.PI);
            // Erangan berat: nada rendah (~95 -> 70 Hz) bergetar + napas serak
            float freq = Mathf.Lerp(95f, 70f, t / 1.5f) + Mathf.Sin(t * 11f) * 6f;
            phase += 2f * Mathf.PI * freq / sampleRate;
            float voiced = Mathf.Sin(phase) * 0.55f + Mathf.Sin(phase * 2f) * 0.22f;
            float white = (float)(rnd.NextDouble() * 2.0 - 1.0);
            noiseLP = Mathf.Lerp(noiseLP, white, 0.25f);
            samples[i] = Mathf.Clamp((voiced * 0.8f + noiseLP * 0.35f) * env, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create("ProceduralGroan", lengthSamples, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    public void EnsureFlashlightOnBox()
    {
        if (flashlightItemObject == null)
        {
            flashlightItemObject = GameObject.Find("Flashlight Item");
        }
        if (flashlightItemObject == null) return;

        // Matikan lampu pada item senter agar hanya menjadi objek pickup biasa (seperti kunci/cutter, 0 extra light pass!)
        Transform flLight = flashlightItemObject.transform.Find("Flashlight_Item_Light");
        if (flLight != null)
        {
            flLight.gameObject.SetActive(false);
        }

        Transform flTransform = flashlightItemObject.transform;
        GameObject existingBox = GameObject.Find("Box_Senter_PosBlok2");

        // Hitung tinggi permukaan tanah di posisi senter
        Vector3 flPos = flTransform.position;
        Terrain activeT = terrainHutan != null ? terrainHutan.GetComponent<Terrain>() : Terrain.activeTerrain;
        float groundY = activeT != null
            ? activeT.SampleHeight(flPos) + activeT.transform.position.y
            : flPos.y;

        // Jika belum ada box atau senter masih terlalu rendah di lantai (< 0.45m di atas tanah), pasang box dan taruh senter di atasnya
        if (existingBox == null)
        {
            existingBox = GameObject.CreatePrimitive(PrimitiveType.Cube);
            existingBox.name = "Box_Senter_PosBlok2";
            existingBox.transform.SetParent(flTransform.parent != null ? flTransform.parent : transform, true);

            float boxHeight = 0.78f;
            existingBox.transform.localScale = new Vector3(0.72f, boxHeight, 0.72f);
            existingBox.transform.position = new Vector3(flPos.x, groundY + (boxHeight * 0.5f), flPos.z);

            Renderer boxRend = existingBox.GetComponent<Renderer>();
            if (boxRend != null)
            {
                Shader sh = Shader.Find("Standard") ?? Shader.Find("Legacy Shaders/Diffuse");
                Material mat = new Material(sh);
                mat.color = new Color(0.32f, 0.22f, 0.14f, 1f);
                boxRend.sharedMaterial = mat;
                boxRend.shadowCastingMode = ShadowCastingMode.Off;
                boxRend.receiveShadows = false;
            }
        }

        if (existingBox != null)
        {
            float boxTopY = existingBox.transform.position.y + (existingBox.transform.localScale.y * 0.5f);
            if (flPos.y < boxTopY - 0.02f)
            {
                flTransform.position = new Vector3(existingBox.transform.position.x, boxTopY + 0.08f, existingBox.transform.position.z);
            }
        }
    }

    public void MoveKuntiMerangkakToVillage()
    {
        // Bersihkan Event_Penampakan_Kuntilanak_Desa lama yang tidak terpakai (karena sprite 2D tetap di persimpangan Hutan)
        Transform[] allTransforms = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < allTransforms.Length; i++)
        {
            if (allTransforms[i] != null && allTransforms[i].name == "Event_Penampakan_Kuntilanak_Desa")
            {
                GameObject oldDesa = allTransforms[i].gameObject;
                cachedDesaObjects.Remove(oldDesa);
                if (Application.isPlaying) Destroy(oldDesa);
                else DestroyImmediate(oldDesa);
            }
        }
        villageKuntilanakEvent = null;

        // Cari objek 3D KuntiMerangkak di Hutan dan pindahkan ke Desa di dekat Rumah_Warga_Desa
        GameObject kunti3D = FindGameObjectIncludingInactive("KuntiMerangkak");
        if (kunti3D == null) return;

        Vector3 targetPos = new Vector3(400f, 6.2f, 96f);
        GameObject rumahDesa = FindGameObjectIncludingInactive("Rumah_Warga_Desa");
        if (rumahDesa != null)
        {
            targetPos = new Vector3(rumahDesa.transform.position.x + 3.5f, rumahDesa.transform.position.y, rumahDesa.transform.position.z + 9f);
        }

        Terrain desaT = terrainDesa != null ? terrainDesa.GetComponent<Terrain>() : null;
        if (desaT != null)
        {
            targetPos.y = desaT.SampleHeight(targetPos) + desaT.transform.position.y;
        }

        // Pindahkan hanya jika masih berada di area Hutan (x < 250)
        if (kunti3D.transform.position.x < 250f)
        {
            UnityEngine.AI.NavMeshAgent nav = kunti3D.GetComponent<UnityEngine.AI.NavMeshAgent>();
            if (nav != null && nav.enabled)
            {
                nav.enabled = false;
                kunti3D.transform.position = targetPos;
                nav.enabled = true;
            }
            else
            {
                kunti3D.transform.position = targetPos;
            }
        }

        cachedHutanObjects.Remove(kunti3D);
        if (!cachedDesaObjects.Contains(kunti3D))
        {
            cachedDesaObjects.Add(kunti3D);
        }
        kunti3D.SetActive(!currentZoneIsHutan);
    }

    public EventStartStopTrigger EnsureIntersectionWeepingEvent()
    {
        // Pastikan selalu memakai setup terbaru (persimpangan: Tangisan + Jumpscare Kuntilanak 2D Sprite + Kamera Menengok Otomatis)
        Transform[] allTr = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < allTr.Length; i++)
        {
            if (allTr[i] != null && allTr[i].name == "Event_Tangisan_Persimpangan")
            {
                // Jika sudah punya Trigger_Start di posisi persimpangan lampu (bukan 0,0,0), punya visual MeshRenderer, dan sudah bersih tanpa sprite Kuntilanak
                Transform existingStart = allTr[i].Find("Trigger_Start_Tangisan_Persimpangan");
                Transform oldKunti = allTr[i].Find("Kuntilanak_2D_Persimpangan");
                Transform oldCut = allTr[i].Find("Cutscene_Penampakan_Kuntilanak");
                bool validExisting = existingStart != null &&
                                     oldKunti == null && oldCut == null &&
                                     existingStart.position.sqrMagnitude > 25f &&
                                     existingStart.GetComponent<MeshRenderer>() != null;
                if (validExisting)
                {
                    intersectionWeepingEvent = allTr[i].GetComponent<EventStartStopTrigger>();
                    if (intersectionWeepingEvent != null)
                    {
                        if (intersectionWeepingEvent.player == null) intersectionWeepingEvent.player = playerTransform;
                        MeshRenderer mr = existingStart.GetComponent<MeshRenderer>();
                        if (mr != null)
                        {
#if UNITY_EDITOR
                            mr.enabled = showKuntilanakTriggerVisual || !Application.isPlaying;
#else
                            mr.enabled = false;
#endif
                        }

                        // Pastikan Trigger_Stop_Tangisan_Gerbang juga punya kotak visual merah transparan di Editor (mati otomatis di Mobile build)
                        Transform existingStop = allTr[i].Find("Trigger_Stop_Tangisan_Gerbang");
                        if (existingStop != null)
                        {
                            EnsureTriggerVisualMesh(existingStop.gameObject, new Color(0.95f, 0.25f, 0.20f, 0.35f));
                        }

                        // Pastikan pitch tangisan persimpangan sesuai suara anak kecil
                        if (intersectionWeepingEvent.eventAudioSource != null)
                        {
                            intersectionWeepingEvent.eventAudioSource.pitch = Mathf.Clamp(childWeepingPitch, 0.5f, 2.0f);
                        }
                        return intersectionWeepingEvent;
                    }
                }
                else
                {
                    cachedHutanObjects.Remove(allTr[i].gameObject);
                    if (Application.isPlaying) Destroy(allTr[i].gameObject);
                    else DestroyImmediate(allTr[i].gameObject);
                }
            }
        }
        intersectionWeepingEvent = null;

#if UNITY_EDITOR
        if (weepingSound == null)
        {
            weepingSound = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/HorrorEyes/HE Project/Sounds/Interact/Other/female-crying-softly-268484.mp3");
        }
        if (distantKuntilanakSprite == null)
        {
            distantKuntilanakSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/CUSTOM/Image/kuntilanak-2d.png");
            if (distantKuntilanakSprite == null)
            {
                Texture2D tex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/CUSTOM/Image/kuntilanak-2d.png");
                if (tex != null)
                {
                    distantKuntilanakSprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0f), 100f);
                }
            }
        }
        if (villageKuntilanakSfx == null)
        {
            villageKuntilanakSfx = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/CUSTOM/Sfx/kuntilanak (mp3cut.net).mp3");
        }
#endif

        GameObject eventRoot = new GameObject("Event_Tangisan_Persimpangan");
        eventRoot.transform.SetParent(transform, true);
        intersectionWeepingEvent = eventRoot.AddComponent<EventStartStopTrigger>();

        // Tentukan posisi Start (Persimpangan yang ada tiang lampunya: Lentera TIANG 1 (1)) dan Stop (Setelah Gerbang / Cube_Storm_Trigger)
        GameObject lampPersimpangan = FindGameObjectIncludingInactive("Lentera TIANG 1 (1)");
        if (lampPersimpangan == null) lampPersimpangan = FindGameObjectIncludingInactive("Tiang_Lentera_Pertigaan");

        Vector3 startPos = lampPersimpangan != null
            ? lampPersimpangan.transform.position
            : (playerTransform != null ? playerTransform.position + playerTransform.forward * 14f : new Vector3(20.35f, 9.38f, 29.77f));

        Vector3 stopPos = stormWeatherTrigger != null
            ? stormWeatherTrigger.transform.position
            : startPos + new Vector3(0f, 0f, 18f);

        Terrain activeT = terrainHutan != null ? terrainHutan.GetComponent<Terrain>() : Terrain.activeTerrain;
        if (activeT != null)
        {
            startPos.y = activeT.SampleHeight(startPos) + activeT.transform.position.y + 1.5f;
            stopPos.y = activeT.SampleHeight(stopPos) + activeT.transform.position.y + 1.5f;
        }

        // 1. Trigger Start (Persimpangan Lampu) — memakai Cube dengan visual ungu transparan agar jelas terlihat!
        GameObject startTrigObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        startTrigObj.name = "Trigger_Start_Tangisan_Persimpangan";
        startTrigObj.transform.SetParent(eventRoot.transform, false);
        startTrigObj.transform.position = startPos;
        startTrigObj.transform.localScale = new Vector3(12f, 4.5f, 5f);
        BoxCollider startCol = startTrigObj.GetComponent<BoxCollider>();
        startCol.isTrigger = true;

        MeshRenderer startMr = startTrigObj.GetComponent<MeshRenderer>();
        if (startMr != null)
        {
            Shader trShader = Shader.Find("Legacy Shaders/Transparent/Diffuse") ?? Shader.Find("Standard");
            Material trMat = new Material(trShader);
            trMat.color = new Color(0.85f, 0.15f, 0.95f, 0.35f);
            startMr.sharedMaterial = trMat;
            startMr.shadowCastingMode = ShadowCastingMode.Off;
            startMr.receiveShadows = false;
#if UNITY_EDITOR
            startMr.enabled = showKuntilanakTriggerVisual || !Application.isPlaying;
#else
            startMr.enabled = false;
#endif
        }

        // 2. Trigger Stop (Setelah melewati gerbang) — memakai Cube visual merah transparan di Editor (otomatis mati di Mobile build)
        GameObject stopTrigObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        stopTrigObj.name = "Trigger_Stop_Tangisan_Gerbang";
        stopTrigObj.transform.SetParent(eventRoot.transform, false);
        stopTrigObj.transform.position = stopPos;
        stopTrigObj.transform.localScale = new Vector3(18f, 5f, 5f);
        BoxCollider stopCol = stopTrigObj.GetComponent<BoxCollider>();
        stopCol.isTrigger = true;
        EnsureTriggerVisualMesh(stopTrigObj, new Color(0.95f, 0.25f, 0.20f, 0.35f));

        // 3. AudioSource Tangisan Anak Kecil Lirih (Hanya suara tangisan — tanpa sprite Kuntilanak & tanpa tarik kamera)
        AudioSource weepSrc = eventRoot.AddComponent<AudioSource>();
        weepSrc.playOnAwake = false;
        weepSrc.loop = true;
        weepSrc.spatialBlend = 0f;
        weepSrc.pitch = Mathf.Clamp(childWeepingPitch, 0.5f, 2.0f);

        // Hubungkan ke komponen EventStartStopTrigger (fitur existing!)
        intersectionWeepingEvent.startTrigger = startCol;
        intersectionWeepingEvent.stopTrigger = stopCol;
        intersectionWeepingEvent.player = playerTransform;
        intersectionWeepingEvent.triggerOnce = true;
        intersectionWeepingEvent.eventDuration = 0f;
        intersectionWeepingEvent.eventAudioSource = weepSrc;
        intersectionWeepingEvent.eventAudioClip = weepingSound;
        intersectionWeepingEvent.audioVolume = 0.65f;
        intersectionWeepingEvent.loopAudio = true;
        intersectionWeepingEvent.stopAudioOnStop = true;
        intersectionWeepingEvent.objects = new List<GameObject>();

        if (!cachedHutanObjects.Contains(eventRoot))
        {
            cachedHutanObjects.Add(eventRoot);
        }

        return intersectionWeepingEvent;
    }

    private void EnsureTriggerVisualMesh(GameObject trigObj, Color tint)
    {
        if (trigObj == null) return;

        MeshFilter mf = trigObj.GetComponent<MeshFilter>();
        MeshRenderer mr = trigObj.GetComponent<MeshRenderer>();

        if (mf == null)
        {
            // Jika sebelumnya Empty GameObject dengan BoxCollider.size besar, samakan localScale dengan size collider agar visual akurat
            BoxCollider bc = trigObj.GetComponent<BoxCollider>();
            if (bc != null && (bc.size.x > 1.01f || bc.size.y > 1.01f || bc.size.z > 1.01f))
            {
                trigObj.transform.localScale = Vector3.Scale(trigObj.transform.localScale, bc.size);
                bc.size = Vector3.one;
            }

            GameObject tempCube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Mesh cubeMesh = tempCube.GetComponent<MeshFilter>().sharedMesh;
            if (Application.isPlaying) Destroy(tempCube);
            else DestroyImmediate(tempCube);

            mf = trigObj.AddComponent<MeshFilter>();
            mf.sharedMesh = cubeMesh;
        }

        if (mr == null)
        {
            mr = trigObj.AddComponent<MeshRenderer>();
        }

        if (mr.sharedMaterial == null || mr.sharedMaterial.name.Contains("Default-Material"))
        {
            Shader trShader = Shader.Find("Legacy Shaders/Transparent/Diffuse") ?? Shader.Find("Standard");
            Material trMat = new Material(trShader);
            trMat.color = tint;
            mr.sharedMaterial = trMat;
        }
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
#if UNITY_EDITOR
        mr.enabled = showKuntilanakTriggerVisual || !Application.isPlaying;
#else
        mr.enabled = false;
#endif
    }

    private bool hasWiredChainUnlockAudio = false;
    private void EnsureChainUnlockAudio()
    {
        if (hasWiredChainUnlockAudio) return;
        hasWiredChainUnlockAudio = true;

        InteractObject[] interactables = FindObjectsByType<InteractObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < interactables.Length; i++)
        {
            InteractObject io = interactables[i];
            if (io != null && io.m_itemToInteractId == 4) // Cutter pemotong rantai & gembok
            {
                io.Interact_Event.AddListener(() =>
                {
                    if (chainUnlockSound == null) chainUnlockSound = CreateProceduralChainSnipClip();
                    if (audioSource != null && chainUnlockSound != null)
                    {
                        audioSource.spatialBlend = 0f;
                        audioSource.PlayOneShot(chainUnlockSound, 1.0f);
                    }
                });
            }
        }
    }

    public GlobalCutsceneController EnsureOpeningHTCutscene()
    {
        if (openingHTCutscene == null)
        {
            GameObject existing = GameObject.Find("Cutscene_Opening_HT_Karthulia");
            if (existing != null)
            {
                openingHTCutscene = existing.GetComponent<GlobalCutsceneController>();
            }
        }

        if (openingHTCutscene == null)
        {
            GameObject htObj = new GameObject("Cutscene_Opening_HT_Karthulia");
            htObj.transform.SetParent(transform, true);
            openingHTCutscene = htObj.AddComponent<GlobalCutsceneController>();
            ConfigureDefaultOpeningHTCutscene(openingHTCutscene);
        }
        else
        {
            // Pastikan referensi inti selalu terhubung & kamera terkunci penuh selama dialog HT
            if (openingHTCutscene.playerController == null) openingHTCutscene.playerController = playerController;
            if (openingHTCutscene.playerCamera == null) openingHTCutscene.playerCamera = playerCamera;
            if (openingHTCutscene.cutsceneText == null) openingHTCutscene.cutsceneText = GetOrCreateHTCutsceneText();
            openingHTCutscene.lockPlayer = true;
            openingHTCutscene.allowLookAround = false;
            if (openingHTCutscene.audioSource == null)
            {
                openingHTCutscene.audioSource = openingHTCutscene.GetComponent<AudioSource>();
                if (openingHTCutscene.audioSource == null) openingHTCutscene.audioSource = openingHTCutscene.gameObject.AddComponent<AudioSource>();
            }
            bool needsHTUpgrade = openingHTCutscene.steps == null ||
                                  openingHTCutscene.steps.Count == 0 ||
                                  (openingHTCutscene.steps.Count > 1 && openingHTCutscene.steps[1] != null &&
                                   !string.IsNullOrEmpty(openingHTCutscene.steps[1].message) &&
                                   openingHTCutscene.steps[1].message.Contains("anomali titik asap"));
            if (needsHTUpgrade)
            {
                ConfigureDefaultOpeningHTCutscene(openingHTCutscene);
            }
        }

        // Beri suara kresek HT prosedural (8kHz ringan) di setiap baris transmisi HT & saat membalas pilihan
        if (openingHTCutscene != null && openingHTCutscene.steps != null)
        {
            if (openingHTCutscene.audioSource != null) openingHTCutscene.audioSource.spatialBlend = 0f;
            AudioClip staticClip = null;
            for (int i = 0; i < openingHTCutscene.steps.Count; i++)
            {
                if (openingHTCutscene.steps[i] != null && openingHTCutscene.steps[i].isNpcSpeaker && openingHTCutscene.steps[i].audioClip == null)
                {
                    if (staticClip == null) staticClip = CreateProceduralRadioStaticClip();
                    openingHTCutscene.steps[i].audioClip = staticClip;
                    openingHTCutscene.steps[i].audioVolume = (i == 0 || i == 3) ? 0.65f : 0.42f;
                }
            }
            if (openingHTCutscene.choiceSelectAudio == null)
            {
                if (staticClip == null) staticClip = CreateProceduralRadioStaticClip();
                openingHTCutscene.choiceSelectAudio = staticClip;
            }
        }

        return openingHTCutscene;
    }

    public void ConfigureDefaultOpeningHTCutscene(GlobalCutsceneController ctrl)
    {
        if (ctrl == null) return;

        EnsurePlayerReferences();
        EnsureUIReferences();

        ctrl.playerController = playerController;
        ctrl.playerCamera = playerCamera;

        if (ctrl.mobileController == null)
        {
            GameObject mc = GameObject.Find("MobileControll");
            if (mc != null) ctrl.mobileController = mc;
        }

        ctrl.cutsceneText = GetOrCreateHTCutsceneText();

        AudioSource src = ctrl.GetComponent<AudioSource>();
        if (src == null) src = ctrl.gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;
        ctrl.audioSource = src;
        ctrl.stopAudioOnStart = true;
        ctrl.playAudioOnCutsceneStart = false;
        ctrl.fadeOutAudioOnCutsceneEnd = true;
        ctrl.audioFadeOutDuration = 0.8f;

        ctrl.lockPlayer = true;
        ctrl.allowLookAround = false;
        ctrl.useSeatedCameraHeight = true;
        ctrl.seatedCameraYOffset = 0.25f;
        ctrl.seatedTransitionDuration = 0.75f;
        ctrl.restoreCameraAfterCutscene = false;
        ctrl.useFade = false;
        ctrl.defaultTypingSpeed = 0.032f;

        ctrl.steps = new List<CutsceneStep>
        {
            new CutsceneStep
            {
                delay = 0.5f,
                message = "[HT - Pos Induk]\n\"Kresek... Pos Induk memanggil Pos Blok 2... monitor, ganti.\"",
                isNpcSpeaker = true,
                typingSpeed = 0.032f,
                holdDuration = 1.4f,
                clearText = false
            },
            new CutsceneStep
            {
                delay = 0.2f,
                message = "[Komandan Pos]\n\"Monitor, Petugas. Tolong sampaikan ke Pak Bayu, dia diminta segera turun melapor ke Pos Induk di bawah malam ini juga untuk verifikasi laporan shift dan berkas cutinya.\"",
                isNpcSpeaker = true,
                typingSpeed = 0.03f,
                hasChoices = true,
                isChoiceReplyNpc = true,
                choiceAText = "Siap Komandan, Pak Bayu tadi izin buang air kecil ke arah persimpangan. Saya susul sekarang.",
                choiceAReply = "[Komandan Pos]\n\"Bagus. Sampaikan segera supaya dia bisa langsung turun sebelum kabut makin tebal.\"",
                choiceBText = "Monitor Komandan, Pak Bayu sedang di sekitar persimpangan. Saya panggilkan sekarang juga.",
                choiceBReply = "[Komandan Pos]\n\"Segera sampaikan. Pastikan dia turun lewat jalur utama dekat area tong.\"",
                choiceReplyHoldDuration = 2.4f,
                holdDuration = 0.2f,
                clearText = false
            },
            new CutsceneStep
            {
                delay = 0.2f,
                message = "[Komandan Pos]\n\"Satu hal lagi... jangan pernah membuka gerbang besi Blok Timur. Laporan terakhir banyak binatang buas berkeliaran di dalam sektor sana.\"",
                isNpcSpeaker = true,
                typingSpeed = 0.028f,
                hasChoices = true,
                isChoiceReplyNpc = true,
                choiceAText = "Siap Komandan, saya tidak akan mendekati gerbang besi Blok Timur.",
                choiceAReply = "[Komandan Pos]\n\"Bagus. Selalu bawa senter dinasmu saat menyusul Pak Bayu, jangan sampai— [KRESEK!]\"",
                choiceBText = "Binatang buas? Memangnya ada laporan serangan di Blok Timur, Komandan?",
                choiceBReply = "[Komandan Pos]\n\"Cukup patuhi perintah! Gerbang itu dirantai demi keselamatan kalian. Pokoknya jangan— [KRESEK!]\"",
                choiceReplyHoldDuration = 2.6f,
                holdDuration = 0.2f,
                clearText = false
            },
            new CutsceneStep
            {
                delay = 0.1f,
                message = "[HT - Sinyal Terputus]\n\"KRESEK KERAS... BEEP...\"",
                isNpcSpeaker = true,
                typingSpeed = 0.025f,
                holdDuration = 1.6f,
                stopAudio = true,
                clearText = false
            },
            new CutsceneStep
            {
                delay = 0.2f,
                message = "Sial, HT-nya putus... Aku harus ambil senter dinas di atas box pos dulu, lalu susul Pak Bayu di persimpangan untuk menyampaikan pesan Komandan.",
                isNpcSpeaker = false,
                typingSpeed = 0.032f,
                holdDuration = 2.2f,
                clearText = true
            }
        };
    }

    private Text GetOrCreateHTCutsceneText()
    {
        EnsureUIReferences();
        if (storyCanvas == null) return null;

        Transform existing = storyCanvas.transform.Find("Text_HT_CutsceneSubtitle");
        if (existing != null)
        {
            // Hapus Outline berat pada teks typewriter agar rebuild Canvas jauh lebih ringan di Mobile
            Outline oldOutline = existing.GetComponent<Outline>();
            if (oldOutline != null)
            {
                if (Application.isPlaying) Destroy(oldOutline);
                else DestroyImmediate(oldOutline);
            }
            Text existingText = existing.GetComponent<Text>();
            if (existingText != null) return existingText;
        }

        GameObject txtObj = new GameObject("Text_HT_CutsceneSubtitle");
        txtObj.transform.SetParent(storyCanvas.transform, false);

        Text txt = txtObj.AddComponent<Text>();
        txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        txt.fontSize = 32;
        txt.fontStyle = FontStyle.Bold;
        txt.alignment = TextAnchor.LowerCenter;
        txt.color = new Color(1f, 0.96f, 0.88f, 1f);
        txt.raycastTarget = false;

        RectTransform rt = txt.rectTransform;
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 68f);
        rt.sizeDelta = new Vector2(1480f, 160f);

        Shadow shadow = txtObj.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.95f);
        shadow.effectDistance = new Vector2(2f, -2f);

        txtObj.SetActive(false);
        return txt;
    }

    /// <summary>
    /// Dipanggil oleh Trigger 1 (StormWeatherTrigger) saat disentuh player di jalan setapak.
    /// Menyebabkan kilat menyambar, guntur menggelegar, dan hujan deras tiba-tiba mengguyur!
    /// </summary>
    public void TriggerStormWeather()
    {
        if (hasTriggeredStorm) return;
        hasTriggeredStorm = true;

        StartCoroutine(PlayStormWeatherSequence());
    }

    private IEnumerator PlayStormWeatherSequence()
    {
        // 1. Kilatan Petir Terang
        yield return StartCoroutine(DoLightningFlash());

        // 2. Suara Guntur Menggelegar (2D penuh agar selalu terdengar lantang)
        if (thunderSound == null) thunderSound = CreateProceduralThunderClip();
        if (thunderSound != null && audioSource != null)
        {
            audioSource.spatialBlend = 0f;
            audioSource.volume = 1f;
            audioSource.PlayOneShot(thunderSound, 1.0f);
        }

        // 3. Hujan Tiba-Tiba Turun Deras!
        if (rainParticleSystem != null)
        {
            rainParticleSystem.Play(true);
        }

        if (rainAudioSource != null)
        {
            if (rainAudioSource.clip == null)
            {
                if (rainLoopSound == null) rainLoopSound = CreateProceduralRainClip();
                rainAudioSource.clip = rainLoopSound;
            }
            rainAudioSource.volume = 0f;
            rainAudioSource.Play();
            StartCoroutine(FadeAudio(rainAudioSource, 0f, 0.85f, 1.2f));
        }

        // Fog tetap dimatikan total
        RenderSettings.fog = false;
        RenderSettings.fogDensity = 0f;

        // 4. Monolog Batin Cuaca Buruk
        ShowMonologueAuto(monologueStorm, 4.5f);

        // 5. Perbarui Objektif Misi
        ShowObjective("[!] " + missionObjectiveStorm);
    }

    private IEnumerator DoLightningFlash()
    {
        Light dirLight = RenderSettings.sun;
        if (dirLight == null)
        {
            Light[] lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
            foreach (var l in lights)
            {
                if (l.type == LightType.Directional) { dirLight = l; break; }
            }
        }

        float originalIntensity = dirLight != null ? dirLight.intensity : 0.45f;
        Color originalColor = dirLight != null ? dirLight.color : Color.white;

        if (dirLight != null)
        {
            dirLight.intensity = 4.0f;
            dirLight.color = new Color(0.88f, 0.94f, 1.0f);
        }

        if (lightningFlashPanel != null)
        {
            lightningFlashPanel.gameObject.SetActive(true);
            lightningFlashPanel.alpha = 1f;
            float elapsed = 0f;
            while (elapsed < flashDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / flashDuration;
                lightningFlashPanel.alpha = Mathf.Lerp(1f, 0f, t);
                if (dirLight != null)
                {
                    dirLight.intensity = Mathf.Lerp(4.0f, originalIntensity, t);
                }
                yield return null;
            }
            lightningFlashPanel.alpha = 0f;
            lightningFlashPanel.gameObject.SetActive(false);
        }

        if (dirLight != null)
        {
            dirLight.intensity = originalIntensity;
            dirLight.color = originalColor;
        }
    }

    private void EnsureFallingCreditsUI()
    {
        EnsureUIReferences();
        if (storyCanvas == null) return;

        if (fallingCreditsCanvasGroup == null)
        {
            Transform existingPanel = storyCanvas.transform.Find("Panel_FallingCredits");
            GameObject panelObj;
            if (existingPanel == null)
            {
                panelObj = new GameObject("Panel_FallingCredits");
                panelObj.transform.SetParent(storyCanvas.transform, false);
                RectTransform panelRt = panelObj.AddComponent<RectTransform>();
                panelRt.anchorMin = Vector2.zero;
                panelRt.anchorMax = Vector2.one;
                panelRt.sizeDelta = Vector2.zero;
                fallingCreditsCanvasGroup = panelObj.AddComponent<CanvasGroup>();
            }
            else
            {
                panelObj = existingPanel.gameObject;
                fallingCreditsCanvasGroup = panelObj.GetComponent<CanvasGroup>();
                if (fallingCreditsCanvasGroup == null)
                    fallingCreditsCanvasGroup = panelObj.AddComponent<CanvasGroup>();
            }
            fallingCreditsCanvasGroup.alpha = 0f;
            fallingCreditsCanvasGroup.blocksRaycasts = false;
        }

        if (fallingCreditsHeaderText == null && fallingCreditsCanvasGroup != null)
        {
            Transform headerT = fallingCreditsCanvasGroup.transform.Find("Text_FallingCredits_Header");
            if (headerT == null)
            {
                GameObject headerObj = new GameObject("Text_FallingCredits_Header");
                headerObj.transform.SetParent(fallingCreditsCanvasGroup.transform, false);
                fallingCreditsHeaderText = headerObj.AddComponent<Text>();
                fallingCreditsHeaderText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                fallingCreditsHeaderText.fontSize = 54;
                fallingCreditsHeaderText.fontStyle = FontStyle.Bold;
                fallingCreditsHeaderText.alignment = TextAnchor.MiddleCenter;
                fallingCreditsHeaderText.color = Color.white;
                fallingCreditsHeaderText.raycastTarget = false;

                RectTransform rt = fallingCreditsHeaderText.rectTransform;
                rt.anchorMin = new Vector2(0.1f, 0.52f);
                rt.anchorMax = new Vector2(0.9f, 0.72f);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;

                Shadow sh = headerObj.AddComponent<Shadow>();
                sh.effectColor = new Color(0f, 0f, 0f, 0.92f);
                sh.effectDistance = new Vector2(2f, -2f);
            }
            else
            {
                fallingCreditsHeaderText = headerT.GetComponent<Text>();
            }
        }

        if (fallingCreditsSubText == null && fallingCreditsCanvasGroup != null)
        {
            Transform subT = fallingCreditsCanvasGroup.transform.Find("Text_FallingCredits_Sub");
            if (subT == null)
            {
                GameObject subObj = new GameObject("Text_FallingCredits_Sub");
                subObj.transform.SetParent(fallingCreditsCanvasGroup.transform, false);
                fallingCreditsSubText = subObj.AddComponent<Text>();
                fallingCreditsSubText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                fallingCreditsSubText.fontSize = 28;
                fallingCreditsSubText.fontStyle = FontStyle.Italic;
                fallingCreditsSubText.alignment = TextAnchor.MiddleCenter;
                fallingCreditsSubText.color = new Color(0.88f, 0.88f, 0.88f, 1f);
                fallingCreditsSubText.raycastTarget = false;

                RectTransform rt = fallingCreditsSubText.rectTransform;
                rt.anchorMin = new Vector2(0.12f, 0.36f);
                rt.anchorMax = new Vector2(0.88f, 0.54f);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;

                Shadow sh = subObj.AddComponent<Shadow>();
                sh.effectColor = new Color(0f, 0f, 0f, 0.92f);
                sh.effectDistance = new Vector2(1.8f, -1.8f);
            }
            else
            {
                fallingCreditsSubText = subT.GetComponent<Text>();
            }
        }

        if (allowSkipFallingCredits && fallingCreditsSkipButton == null)
        {
            Transform existingSkip = storyCanvas.transform.Find("Button_SkipFallingCredits");
            if (existingSkip == null)
            {
                GameObject btnObj = new GameObject("Button_SkipFallingCredits");
                btnObj.transform.SetParent(storyCanvas.transform, false);
                RectTransform brt = btnObj.AddComponent<RectTransform>();
                brt.anchorMin = new Vector2(1f, 0f);
                brt.anchorMax = new Vector2(1f, 0f);
                brt.pivot = new Vector2(1f, 0f);
                brt.anchoredPosition = new Vector2(-42f, 36f);
                brt.sizeDelta = new Vector2(160f, 48f);

                Image img = btnObj.AddComponent<Image>();
                img.color = new Color(0f, 0f, 0f, 0.55f);

                fallingCreditsSkipButton = btnObj.AddComponent<Button>();
                fallingCreditsSkipButton.onClick.AddListener(RequestSkipFallingCredits);

                GameObject lblObj = new GameObject("Text");
                lblObj.transform.SetParent(btnObj.transform, false);
                Text lbl = lblObj.AddComponent<Text>();
                lbl.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                lbl.text = "SKIP >>";
                lbl.fontSize = 22;
                lbl.fontStyle = FontStyle.Bold;
                lbl.alignment = TextAnchor.MiddleCenter;
                lbl.color = new Color(1f, 1f, 1f, 0.9f);
                RectTransform lrt = lbl.rectTransform;
                lrt.anchorMin = Vector2.zero;
                lrt.anchorMax = Vector2.one;
                lrt.offsetMin = Vector2.zero;
                lrt.offsetMax = Vector2.zero;

                btnObj.SetActive(false);
            }
            else
            {
                fallingCreditsSkipButton = existingSkip.GetComponent<Button>();
                if (fallingCreditsSkipButton != null)
                {
                    fallingCreditsSkipButton.onClick.RemoveListener(RequestSkipFallingCredits);
                    fallingCreditsSkipButton.onClick.AddListener(RequestSkipFallingCredits);
                }
                existingSkip.gameObject.SetActive(false);
            }
        }
    }

    public void RequestSkipFallingCredits()
    {
        skipFallingCreditsRequested = true;
    }

    private void ApplyContinuousFallMotion(float elapsed, float slowMoBlend, Vector3 camOriginalLocalPos, Quaternion baseFallRot)
    {
        float speedFactor = Mathf.Lerp(1f, Mathf.Clamp(cliffCreditsSlowMoFactor, 0.05f, 1f), slowMoBlend);

        if (playerTransform != null)
        {
            playerTransform.position += (Vector3.down * (cliffFallSpeed * speedFactor) +
                                         playerTransform.forward * (cliffFallForwardSpeed * speedFactor)) * Time.deltaTime;
        }

        if (playerCamera != null)
        {
            // Transisi halus dari guncangan keras awal -> ayunan slow-motion lembut saat credits agar kaki tetap terlihat & tidak bikin pusing
            float shakeIntensity = Mathf.Lerp(1f, 0.28f, slowMoBlend);
            float freqScale = Mathf.Lerp(1f, 0.35f, slowMoBlend);

            float shakePitch = Mathf.Sin(elapsed * 24f * freqScale) * 7.5f * shakeIntensity;
            float shakeYaw = Mathf.Cos(elapsed * 19f * freqScale) * 5.0f * shakeIntensity;
            float shakeRoll = Mathf.Sin(elapsed * 13f * freqScale) * 14f * shakeIntensity;

            playerCamera.transform.localRotation = Quaternion.Euler(
                baseFallRot.eulerAngles.x + shakePitch,
                baseFallRot.eulerAngles.y + shakeYaw,
                shakeRoll
            );

            float jitterScale = Mathf.Lerp(1f, 0.22f, slowMoBlend);
            float jitterX = (Mathf.PerlinNoise(elapsed * 20f * freqScale, 0f) - 0.5f) * 0.22f * jitterScale;
            float jitterY = (Mathf.PerlinNoise(0f, elapsed * 20f * freqScale) - 0.5f) * 0.30f * jitterScale;
            float jitterZ = (Mathf.PerlinNoise(elapsed * 20f * freqScale, elapsed * 20f * freqScale) - 0.5f) * 0.22f * jitterScale;
            playerCamera.transform.localPosition = camOriginalLocalPos + new Vector3(jitterX, jitterY, jitterZ);
        }
    }

    private IEnumerator PlayContinuousFallingCreditsRoutine(Vector3 camOriginalLocalPos, Quaternion baseFallRot)
    {
        EnsureFallingCreditsUI();
        skipFallingCreditsRequested = false;

        if (fadeBlackPanel != null)
        {
            fadeBlackPanel.gameObject.SetActive(true);
            fadeBlackPanel.alpha = 0f;
        }

        if (fallingCreditsCanvasGroup != null)
        {
            fallingCreditsCanvasGroup.gameObject.SetActive(true);
            fallingCreditsCanvasGroup.transform.SetAsLastSibling();
            fallingCreditsCanvasGroup.alpha = 0f;
        }
        if (fallingCreditsSkipButton != null)
        {
            fallingCreditsSkipButton.transform.SetAsLastSibling();
            fallingCreditsSkipButton.gameObject.SetActive(false);
        }

        // Siapkan AudioSource khusus musik credits jatuh
        if (cliffCreditsMusicClip != null)
        {
            if (cliffCreditsMusicSource == null)
            {
                GameObject musicObj = new GameObject("Audio_CliffCreditsMusic");
                musicObj.transform.SetParent(transform, false);
                cliffCreditsMusicSource = musicObj.AddComponent<AudioSource>();
                cliffCreditsMusicSource.playOnAwake = false;
                cliffCreditsMusicSource.loop = false;
                cliffCreditsMusicSource.spatialBlend = 0f;
            }
            cliffCreditsMusicSource.clip = cliffCreditsMusicClip;
            cliffCreditsMusicSource.volume = 0f;
            cliffCreditsMusicSource.Play();
        }

        float totalFallElapsed = 0f;
        float impactDur = Mathf.Max(0.5f, cliffInitialImpactDuration);

        // Fase A: Benturan awal jatuh kencang sebelum teks credits masuk (kaki & jurang terlihat penuh)
        float phaseAElapsed = 0f;
        while (phaseAElapsed < impactDur)
        {
            phaseAElapsed += Time.deltaTime;
            totalFallElapsed += Time.deltaTime;
            float tA = Mathf.Clamp01(phaseAElapsed / impactDur);

            ApplyContinuousFallMotion(totalFallElapsed, Mathf.SmoothStep(0f, 0.7f, tA), camOriginalLocalPos, baseFallRot);

            if (fadeBlackPanel != null)
            {
                fadeBlackPanel.alpha = Mathf.Lerp(0f, cliffCreditsOverlayAlpha, tA);
            }
            if (cliffCreditsMusicSource != null && cliffCreditsMusicFadeIn > 0.05f)
            {
                cliffCreditsMusicSource.volume = Mathf.Clamp01(totalFallElapsed / cliffCreditsMusicFadeIn) * cliffCreditsMusicVolume;
            }

            yield return null;
        }

        HideMonologue();

        // Fase B: Credits (~10 detik) tampil bergantian SEMENTARA player masih terus terjatuh (slow-motion)
        float creditsElapsed = 0f;
        List<CliffFallCreditSlide> slides = cliffFallCreditsSlides;
        if (slides == null || slides.Count == 0)
        {
            slides = new List<CliffFallCreditSlide>
            {
                new CliffFallCreditSlide { headerText = "NIGHTMARE SIDE NUSANTARA", subText = "Episode: KARHUTLA", duration = 10f }
            };
        }

        for (int s = 0; s < slides.Count && !skipFallingCreditsRequested; s++)
        {
            CliffFallCreditSlide slide = slides[s];
            if (slide == null) continue;

            if (fallingCreditsHeaderText != null)
            {
                fallingCreditsHeaderText.text = slide.headerText ?? "";
                fallingCreditsHeaderText.fontSize = Mathf.Max(16, slide.headerFontSize);
                fallingCreditsHeaderText.color = slide.headerColor;
            }
            if (fallingCreditsSubText != null)
            {
                fallingCreditsSubText.text = slide.subText ?? "";
                fallingCreditsSubText.fontSize = Mathf.Max(14, slide.subFontSize);
                fallingCreditsSubText.color = slide.subColor;
            }

            float durMult = Mathf.Max(0.25f, cliffCreditsDurationMultiplier);
            float slideDur = Mathf.Max(0.5f, slide.duration * durMult);
            float fadeIn = Mathf.Clamp(slide.fadeInTime * durMult, 0.05f, slideDur * 0.45f);
            float fadeOut = Mathf.Clamp(slide.fadeOutTime * durMult, 0.05f, slideDur * 0.45f);
            float slideElapsed = 0f;

            while (slideElapsed < slideDur && !skipFallingCreditsRequested)
            {
                slideElapsed += Time.deltaTime;
                creditsElapsed += Time.deltaTime;
                totalFallElapsed += Time.deltaTime;

                ApplyContinuousFallMotion(totalFallElapsed, 1f, camOriginalLocalPos, baseFallRot);

                if (cliffCreditsMusicSource != null && cliffCreditsMusicFadeIn > 0.05f)
                {
                    cliffCreditsMusicSource.volume = Mathf.Clamp01(totalFallElapsed / cliffCreditsMusicFadeIn) * cliffCreditsMusicVolume;
                }

                if (allowSkipFallingCredits && creditsElapsed >= skipFallingCreditsDelay)
                {
                    if (fallingCreditsSkipButton != null && !fallingCreditsSkipButton.gameObject.activeSelf)
                    {
                        fallingCreditsSkipButton.gameObject.SetActive(true);
                    }
                    if (Input.GetKeyDown(KeyCode.Space))
                    {
                        skipFallingCreditsRequested = true;
                    }
                }

                // Hitung alpha teks slide (fade in -> hold -> fade out)
                float textAlpha = 1f;
                if (slideElapsed < fadeIn)
                {
                    textAlpha = Mathf.Clamp01(slideElapsed / fadeIn);
                }
                else if (slideElapsed > slideDur - fadeOut)
                {
                    textAlpha = Mathf.Clamp01((slideDur - slideElapsed) / fadeOut);
                }

                if (fallingCreditsCanvasGroup != null)
                {
                    fallingCreditsCanvasGroup.alpha = textAlpha;
                }

                yield return null;
            }
        }

        if (fallingCreditsSkipButton != null)
        {
            fallingCreditsSkipButton.gameObject.SetActive(false);
        }

        // Fase C: Fade to black penuh di akhir credits sambil tetap meluncur jatuh & musik fade out
        float endFadeDur = Mathf.Max(0.3f, cliffEndFadeToBlackDuration);
        float startOverlayAlpha = fadeBlackPanel != null ? fadeBlackPanel.alpha : cliffCreditsOverlayAlpha;
        float startTextAlpha = fallingCreditsCanvasGroup != null ? fallingCreditsCanvasGroup.alpha : 0f;
        float startMusicVol = cliffCreditsMusicSource != null ? cliffCreditsMusicSource.volume : 0f;
        float endElapsed = 0f;

        while (endElapsed < endFadeDur)
        {
            endElapsed += Time.deltaTime;
            totalFallElapsed += Time.deltaTime;
            float tEnd = Mathf.Clamp01(endElapsed / endFadeDur);

            ApplyContinuousFallMotion(totalFallElapsed, 1f, camOriginalLocalPos, baseFallRot);

            if (fadeBlackPanel != null)
            {
                fadeBlackPanel.alpha = Mathf.Lerp(startOverlayAlpha, 1f, tEnd);
            }
            if (fallingCreditsCanvasGroup != null)
            {
                fallingCreditsCanvasGroup.alpha = Mathf.Lerp(startTextAlpha, 0f, tEnd);
            }
            if (cliffCreditsMusicSource != null)
            {
                float musicFadeT = cliffCreditsMusicFadeOut > 0.05f
                    ? Mathf.Clamp01(endElapsed / Mathf.Max(endFadeDur, cliffCreditsMusicFadeOut))
                    : tEnd;
                cliffCreditsMusicSource.volume = Mathf.Lerp(startMusicVol, 0f, musicFadeT);
            }

            yield return null;
        }

        if (fallingCreditsCanvasGroup != null)
        {
            fallingCreditsCanvasGroup.alpha = 0f;
            fallingCreditsCanvasGroup.gameObject.SetActive(false);
        }
        if (cliffCreditsMusicSource != null)
        {
            cliffCreditsMusicSource.volume = 0f;
            cliffCreditsMusicSource.Stop();
        }
    }

    /// <summary>
    /// Sekuens penampakan Hantu Anak Kecil close-up tepat di depan wajah Anwar saat menyentuh bibir jurang:
    /// Menggunakan langsung objek 'Ghost girl' yang ada di scene (tidak menduplikasi), melompat tepat di depan
    /// kamera sejajar wajah disertai kilat, lampu wajah dingin, audio screamer, & guncangan kaget sebelum jatuh.
    /// </summary>
    private IEnumerator PlayCliffChildGhostScareRoutine(Vector3 camOriginalLocalPos)
    {
        if (playerTransform == null || playerCamera == null) yield break;

        Transform camTr = playerCamera.transform;
        Vector3 camPos = camTr.position;
        Vector3 camForward = camTr.forward;
        if (camForward.sqrMagnitude < 0.001f) camForward = playerTransform.forward;
        camForward.Normalize();

        // Arah horizontal menghadap lurus ke wajah kamera Anwar
        Vector3 flatToCam = -camForward;
        flatToCam.y = 0f;
        if (flatToCam.sqrMagnitude < 0.001f) flatToCam = -playerTransform.forward;
        flatToCam.Normalize();
        Quaternion facingAnwarRot = Quaternion.LookRotation(flatToCam, Vector3.up);

        float closeDist = Mathf.Clamp(cliffChildCloseUpDistance, 0.25f, 1.5f);
        float startDist = closeDist + 0.38f;

        spawnedCliffChildGhost = ResolveOrSpawnCliffChildGhost(camPos + camForward * startDist, facingAnwarRot);
        if (spawnedCliffChildGhost == null) yield break;

        // Turunkan sementara nearClipPlane kamera agar wajah close-up (0.35-0.45m) tidak terpotong clipping!
        float originalNearClip = playerCamera.nearClipPlane;
        if (playerCamera.nearClipPlane > 0.05f)
        {
            playerCamera.nearClipPlane = 0.05f;
        }

        // Perbesar sedikit agar wajah seram memenuhi layar di depan wajah Anwar
        Vector3 baseScale = spawnedCliffChildGhost.transform.localScale;
        float mult = Mathf.Clamp(cliffChildCloseUpScale, 0.8f, 2.5f);
        spawnedCliffChildGhost.transform.localScale = baseScale * mult;

        // Evaluasi pose Animator 1 tick agar posisi tulang kepala (Head bone) 100% akurat setelah dipindah & di-scale
        Animator ghostAnim = spawnedCliffChildGhost.GetComponentInChildren<Animator>(true);
        if (ghostAnim != null)
        {
            ghostAnim.Update(0f);
        }

        // Hitung offset dari root ghost ke titik tengah wajah/kepalanya supaya WAJAHNYA tepat sejajar kamera!
        Vector3 faceOffsetFromRoot = EstimateGhostFaceOffsetFromRoot(spawnedCliffChildGhost, mult);
        faceOffsetFromRoot.y -= cliffChildFaceHeightOffset;

        // Pasang lampu pucat terang tepat di antara kamera & wajah hantu agar ekspresi seram terlihat sangat jelas di malam hari
        if (cliffChildTempFaceLight != null)
        {
            Destroy(cliffChildTempFaceLight.gameObject);
            cliffChildTempFaceLight = null;
        }
        GameObject lightObj = new GameObject("Temp_CliffChild_FaceLight");
        lightObj.transform.position = camPos + camForward * Mathf.Max(0.12f, closeDist * 0.45f);
        cliffChildTempFaceLight = lightObj.AddComponent<Light>();
        cliffChildTempFaceLight.type = LightType.Point;
        cliffChildTempFaceLight.color = new Color(0.86f, 0.92f, 1.0f);
        cliffChildTempFaceLight.range = 4.0f;
        cliffChildTempFaceLight.intensity = 4.8f;
        cliffChildTempFaceLight.shadows = LightShadows.None;

        // 1. Kilat petir + guntur + audio screamer serentak!
        StartCoroutine(DoLightningFlash());
        if (thunderSound == null) thunderSound = CreateProceduralThunderClip();
        if (thunderSound != null && audioSource != null)
        {
            audioSource.spatialBlend = 0f;
            audioSource.PlayOneShot(thunderSound, 0.85f);
        }

        if (cliffChildScareSfx == null)
        {
#if UNITY_EDITOR
            cliffChildScareSfx = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/HorrorEyes/HE Project/Sounds/Enemy/Catch/PlayerCatch_ScreamerSound.wav");
#endif
            if (cliffChildScareSfx == null) cliffChildScareSfx = CreateProceduralScareStingClip();
        }
        if (cliffChildScareSfx != null && audioSource != null)
        {
            audioSource.spatialBlend = 0f;
            audioSource.PlayOneShot(cliffChildScareSfx, 1.0f);
        }

        ShowMonologue(monologueCliff);

        // 2. Menerjang cepat (0.14s) tepat ke depan wajah Anwar + guncangan kaget keras
        Quaternion shockBaseLocalRot = camTr.localRotation;
        float lungeDuration = 0.14f;
        float lungeElapsed = 0f;
        while (lungeElapsed < lungeDuration)
        {
            lungeElapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, lungeElapsed / lungeDuration);
            float curDist = Mathf.Lerp(startDist, closeDist, t);

            Vector3 desiredFaceWorld = camPos + camForward * curDist;
            spawnedCliffChildGhost.transform.position = desiredFaceWorld - faceOffsetFromRoot;
            spawnedCliffChildGhost.transform.rotation = facingAnwarRot;

            float jolt = Mathf.Sin(t * Mathf.PI);
            camTr.localPosition = camOriginalLocalPos + new Vector3(
                (Mathf.PerlinNoise(lungeElapsed * 75f, 1f) - 0.5f) * 0.16f,
                (Mathf.PerlinNoise(2f, lungeElapsed * 75f) - 0.5f) * 0.16f,
                -0.10f * jolt
            );
            camTr.localRotation = shockBaseLocalRot * Quaternion.Euler(-5.0f * jolt, 0f, 7.5f * jolt);
            yield return null;
        }

        // 3. Tahan wajah seram tepat di depan wajah Anwar dengan getaran horor sebelum lenyap & jatuh ke jurang
        float holdDuration = Mathf.Max(0.30f, cliffChildScareDuration - lungeDuration);
        float holdElapsed = 0f;
        while (holdElapsed < holdDuration)
        {
            holdElapsed += Time.deltaTime;
            float fadeT = holdElapsed / holdDuration;

            Vector3 twitch = new Vector3(
                (Mathf.PerlinNoise(holdElapsed * 35f, 9f) - 0.5f) * 0.03f,
                (Mathf.PerlinNoise(8f, holdElapsed * 35f) - 0.5f) * 0.03f,
                0f
            );
            spawnedCliffChildGhost.transform.position = (camPos + camForward * closeDist + twitch) - faceOffsetFromRoot;
            spawnedCliffChildGhost.transform.rotation = facingAnwarRot * Quaternion.Euler(
                0f,
                0f,
                Mathf.Sin(holdElapsed * 28f) * 4.5f
            );

            if (cliffChildTempFaceLight != null)
            {
                cliffChildTempFaceLight.intensity = Mathf.Lerp(4.2f, 1.5f, fadeT);
            }

            float jitter = (1f - fadeT * 0.35f) * 0.09f;
            camTr.localPosition = camOriginalLocalPos + new Vector3(
                (Mathf.PerlinNoise(holdElapsed * 55f, 3f) - 0.5f) * jitter,
                (Mathf.PerlinNoise(4f, holdElapsed * 55f) - 0.5f) * jitter,
                0f
            );
            camTr.localRotation = shockBaseLocalRot * Quaternion.Euler(
                (Mathf.PerlinNoise(holdElapsed * 40f, 5f) - 0.5f) * 5.0f,
                (Mathf.PerlinNoise(6f, holdElapsed * 40f) - 0.5f) * 4.0f,
                (Mathf.PerlinNoise(holdElapsed * 45f, 7f) - 0.5f) * 6.5f
            );
            yield return null;
        }

        // 4. Lenyapkan hantu, kembalikan nearClipPlane, & matikan lampu sesaat tepat sebelum kamera menunduk jatuh ke jurang
        camTr.localPosition = camOriginalLocalPos;
        camTr.localRotation = shockBaseLocalRot;
        playerCamera.nearClipPlane = originalNearClip;

        if (cliffChildTempFaceLight != null)
        {
            Destroy(cliffChildTempFaceLight.gameObject);
            cliffChildTempFaceLight = null;
        }
        if (spawnedCliffChildGhost != null)
        {
            spawnedCliffChildGhost.SetActive(false);
        }
    }

    private Vector3 EstimateGhostFaceOffsetFromRoot(GameObject ghost, float appliedScaleMult)
    {
        float fallbackHeight = 1.18f * Mathf.Max(0.5f, appliedScaleMult);
        if (ghost == null) return new Vector3(0f, fallbackHeight, 0f);

        Vector3 rootPos = ghost.transform.position;

        // 1. Cek Humanoid Head bone (wajib punya tinggi > 0.5m dari root agar tidak tertukar pivot mesh di kaki)
        Animator anim = ghost.GetComponentInChildren<Animator>(true);
        if (anim != null && anim.isHuman)
        {
            Transform headBone = anim.GetBoneTransform(HumanBodyBones.Head);
            if (headBone != null)
            {
                Vector3 boneOffset = (headBone.position + Vector3.up * 0.08f) - rootPos;
                if (boneOffset.y > 0.5f)
                {
                    return boneOffset;
                }
            }
        }

        // 2. Cari tulang kepala asli (ABAIKAN objek MeshRenderer/SkinnedMeshRenderer seperti "YMr-Head" yang pivotnya di kaki 0,0,0!)
        Transform[] children = ghost.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < children.Length; i++)
        {
            Transform tr = children[i];
            if (tr.GetComponent<Renderer>() != null) continue;
            string n = tr.name.ToLowerInvariant();
            if (n == "head" || n.EndsWith(":head") || n.EndsWith("_head") || n.Contains("head"))
            {
                Vector3 boneOffset = (tr.position + Vector3.up * 0.08f) - rootPos;
                if (boneOffset.y > 0.5f)
                {
                    return boneOffset;
                }
            }
        }

        // 3. Fallback: ukur tinggi aktual dari SkinnedMeshRenderer / Renderer bounds (dengan updateWhenOffscreen aktif)
        Renderer[] rends = ghost.GetComponentsInChildren<Renderer>(true);
        if (rends.Length > 0)
        {
            bool hasBounds = false;
            Bounds worldB = new Bounds();
            for (int i = 0; i < rends.Length; i++)
            {
                if (rends[i] is SkinnedMeshRenderer smr)
                {
                    smr.updateWhenOffscreen = true;
                }
                Bounds wb = rends[i].bounds;
                if (wb.size.y > 0.1f)
                {
                    if (!hasBounds) { worldB = wb; hasBounds = true; }
                    else worldB.Encapsulate(wb);
                }
            }
            if (hasBounds)
            {
                float approxY = Mathf.Lerp(worldB.min.y, worldB.max.y, 0.86f) - rootPos.y;
                if (approxY > 0.5f)
                {
                    return new Vector3(0f, approxY, 0f);
                }
            }
        }

        // 4. Fallback pasti: tinggi standar Ghost girl (1.35m * scaleMult, wajah di ~87% tinggi)
        return new Vector3(0f, fallbackHeight, 0f);
    }

    private GameObject ResolveOrSpawnCliffChildGhost(Vector3 spawnPos, Quaternion spawnRot)
    {
        if (spawnedCliffChildGhost != null && !cliffChildGhostWasReusedFromScene)
        {
            Destroy(spawnedCliffChildGhost);
            spawnedCliffChildGhost = null;
        }

        cliffChildGhostWasReusedFromScene = false;

        // 1. Prioritaskan memakai LANGSUNG objek "Ghost girl" di scene agar TIDAK PERNAH muncul ganda (2 Ghost girl)!
        GameObject existingSceneGhost = FindGameObjectIncludingInactive("Ghost girl");
        if (existingSceneGhost != null)
        {
            cliffChildGhostWasReusedFromScene = true;
            existingSceneGhost.SetActive(true);
            existingSceneGhost.transform.position = spawnPos;
            existingSceneGhost.transform.rotation = spawnRot;

            Collider[] cols = existingSceneGhost.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++) cols[i].enabled = false;

            Animator anim = existingSceneGhost.GetComponentInChildren<Animator>(true);
            if (anim != null)
            {
                anim.enabled = true;
                anim.applyRootMotion = false;
            }
            return existingSceneGhost;
        }

        // 2. Fallback: hanya instantiate jika "Ghost girl" memang tidak ada di scene
        GameObject template = cliffChildGhostPrefab;
#if UNITY_EDITOR
        if (template == null)
        {
            template = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CUSTOM/Scenes/Karthulia/Character/YoungMarceline_Horror/YMr.FBX");
        }
#endif

        if (template == null)
        {
            Debug.LogWarning("[KarhutlaPrologue] Model Hantu Anak Kecil untuk bibir jurang tidak ditemukan (assign cliffChildGhostPrefab atau pastikan 'Ghost girl' ada di scene).");
            return null;
        }

        GameObject clone = Instantiate(template, spawnPos, spawnRot);
        clone.name = "Cliff_ChildGhost_Apparition";
        clone.SetActive(true);

        Collider[] cloneCols = clone.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < cloneCols.Length; i++) cloneCols[i].enabled = false;

        AudioSource[] srcs = clone.GetComponentsInChildren<AudioSource>(true);
        for (int i = 0; i < srcs.Length; i++) srcs[i].enabled = false;

        Animator cloneAnim = clone.GetComponentInChildren<Animator>(true);
        if (cloneAnim != null)
        {
            cloneAnim.enabled = true;
            cloneAnim.applyRootMotion = false;
        }

        Renderer[] rends = clone.GetComponentsInChildren<Renderer>(true);
        if (rends.Length > 0)
        {
            Bounds combined = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) combined.Encapsulate(rends[i].bounds);
            if (combined.size.y > 0.01f)
            {
                float scaleFactor = 1.35f / combined.size.y;
                clone.transform.localScale *= scaleFactor;
            }
        }

        return clone;
    }

    private AudioClip CreateProceduralScareStingClip()
    {
        int sampleRate = 22050;
        float duration = 0.85f;
        int samples = Mathf.CeilToInt(sampleRate * duration);
        float[] data = new float[samples];
        System.Random rng = new System.Random(1997);

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / sampleRate;
            float env = Mathf.Exp(-t * 4.2f) * Mathf.Clamp01(t / 0.015f);
            // Dissonant horror string/violin screech + low thump
            float highScreech = Mathf.Sin(2f * Mathf.PI * (740f + t * 90f) * t) * 0.35f
                              + Mathf.Sin(2f * Mathf.PI * 783.99f * t) * 0.30f;
            float lowThump = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(110f, 38f, t / duration) * t) * 0.55f * Mathf.Exp(-t * 7f);
            float breathNoise = ((float)rng.NextDouble() * 2f - 1f) * 0.18f * Mathf.Exp(-t * 5f);
            data[i] = Mathf.Clamp((highScreech + lowThump + breathNoise) * env, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create("Procedural_CliffScareSting", samples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    /// <summary>
    /// Dipanggil oleh Trigger 2 (CliffFallTrigger) saat disentuh player di bibir jurang.
    /// Mengunci kontrol, memicu kilat & penampakan Hantu Anak Kecil di bibir tebing, lalu kamera menunduk lambat,
    /// guncangan kamera jatuh hebat ke jurang dalam, pingsan, dan terbangun di dipan rumah warga desa.
    /// </summary>
    public void TriggerCliffFall()
    {
        if (hasTriggeredCliff) return;
        hasTriggeredCliff = true;
        StartCoroutine(PlayCliffFallSequence());
    }

    private IEnumerator PlayCliffFallSequence()
    {
        // 1. Kunci kontrol player
        SetPlayerMovementActive(false);

        Vector3 camOriginalLocalPos = playerCamera != null ? playerCamera.transform.localPosition : Vector3.zero;

        // 1.5. Penampakan Hantu Anak Kecil di bibir jurang diterangi kilat sebelum tanah amblas
        if (enableCliffChildGhostScare)
        {
            yield return StartCoroutine(PlayCliffChildGhostScareRoutine(camOriginalLocalPos));
        }

        // 2. Monolog panik saat tahu pijakan tanah amblas ke jurang
        ShowMonologue(monologueCliff);

        // Suara gemuruh tanah & bebatuan longsor
        if (landslideSound == null) landslideSound = CreateProceduralLandslideClip();
        if (landslideSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(landslideSound, 1.0f);
        }

        // 3. Kamera menunduk ke bawah jurang secara lebih lambat dan menegangkan (1.6 detik)
        if (playerCamera != null)
        {
            initialCameraRotation = playerCamera.transform.localRotation;
            Quaternion targetLookDown = Quaternion.Euler(lookDownAngle, initialCameraRotation.eulerAngles.y, 0f);

            float lookElapsed = 0f;
            float slowLookDuration = 1.6f;
            while (lookElapsed < slowLookDuration)
            {
                lookElapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, lookElapsed / slowLookDuration);
                playerCamera.transform.localRotation = Quaternion.Slerp(initialCameraRotation, targetLookDown, t);
                yield return null;
            }
        }

        // 4. Goyangan Kamera Jatuh & Credits Sequence
        bool didActivateCustomLegs = false;
        if (playerFallingLegsObject != null && !playerFallingLegsObject.activeSelf)
        {
            playerFallingLegsObject.SetActive(true);
            didActivateCustomLegs = true;
        }

        Quaternion baseFallRot = playerCamera != null ? playerCamera.transform.localRotation : Quaternion.identity;

        if (enableFallingCreditsSequence)
        {
            yield return StartCoroutine(PlayContinuousFallingCreditsRoutine(camOriginalLocalPos, baseFallRot));
        }
        else
        {
            // Mode klasik: jatuh ~4.8 detik lalu blackout
            float fallDuration = 4.8f;
            float fallElapsed = 0f;

            while (fallElapsed < fallDuration)
            {
                fallElapsed += Time.deltaTime;
                float tFall = fallElapsed / fallDuration;

                if (playerTransform != null)
                {
                    playerTransform.position += (Vector3.down * cliffFallSpeed + playerTransform.forward * cliffFallForwardSpeed) * Time.deltaTime;
                }

                if (playerCamera != null)
                {
                    float shakePitch = Mathf.Sin(fallElapsed * 24f) * 7.5f;
                    float shakeYaw = Mathf.Cos(fallElapsed * 19f) * 5.0f;
                    float shakeRoll = Mathf.Sin(fallElapsed * 13f) * (12f + tFall * 8f);

                    playerCamera.transform.localRotation = Quaternion.Euler(
                        baseFallRot.eulerAngles.x + shakePitch,
                        baseFallRot.eulerAngles.y + shakeYaw,
                        shakeRoll
                    );

                    float jitterX = (Mathf.PerlinNoise(fallElapsed * 28f, 0f) - 0.5f) * 0.22f;
                    float jitterY = (Mathf.PerlinNoise(0f, fallElapsed * 28f) - 0.5f) * 0.32f;
                    float jitterZ = (Mathf.PerlinNoise(fallElapsed * 28f, fallElapsed * 28f) - 0.5f) * 0.22f;
                    playerCamera.transform.localPosition = camOriginalLocalPos + new Vector3(jitterX, jitterY, jitterZ);
                }

                if (fallElapsed >= 3.0f && fadeBlackPanel != null)
                {
                    if (!fadeBlackPanel.gameObject.activeSelf) fadeBlackPanel.gameObject.SetActive(true);
                    fadeBlackPanel.alpha = Mathf.Clamp01((fallElapsed - 3.0f) / 1.8f);
                }

                yield return null;
            }
        }

        if (didActivateCustomLegs && playerFallingLegsObject != null)
        {
            playerFallingLegsObject.SetActive(false);
        }

        // 5. Layar Gelap Gulita Total (Pingsan tidak sadarkan diri)
        if (cliffChildTempFaceLight != null)
        {
            Destroy(cliffChildTempFaceLight.gameObject);
            cliffChildTempFaceLight = null;
        }
        if (spawnedCliffChildGhost != null)
        {
            if (cliffChildGhostWasReusedFromScene)
            {
                spawnedCliffChildGhost.SetActive(false);
            }
            else
            {
                Destroy(spawnedCliffChildGhost);
            }
            spawnedCliffChildGhost = null;
        }
        if (fadeBlackPanel != null)
        {
            if (!fadeBlackPanel.gameObject.activeSelf) fadeBlackPanel.gameObject.SetActive(true);
            fadeBlackPanel.alpha = 1f;
        }
        if (playerCamera != null) playerCamera.transform.localPosition = camOriginalLocalPos;
        HideMonologue();

        // Hentikan Hujan & Suara Badai
        if (rainParticleSystem != null)
        {
            rainParticleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
        if (rainAudioSource != null)
        {
            rainAudioSource.Stop();
        }

        // Jeda hening dalam kegelapan total sebelum terbangun di desa
        float blackoutWait = enableFallingCreditsSequence ? Mathf.Max(0.2f, cliffCreditsBlackoutHold) : 1.8f;
        yield return new WaitForSeconds(blackoutWait);

        // 6. Ganti Terrain & Suasana ke Siang Hari Desa saat layar masih gelap gulita
        SetZoneActive(false); // Nonaktifkan Hutan total, aktifkan Desa & props desa

        if (villageSpawnPoint == null)
        {
            GameObject spObj = GameObject.Find("Target_DesaSpawnPoint");
            if (spObj != null) villageSpawnPoint = spObj.transform;
        }

        // Matikan kabut khusus hutan total saat berpindah ke desa
        try
        {
            if (ForestAreaFogZone.Instance != null)
            {
                ForestAreaFogZone.Instance.DisableFogForVillage(0.1f);
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning("[Prologue] DisableFogForVillage warning: " + ex.Message);
        }
        RenderSettings.fog = false;

        try
        {
            ApplyDayVillageLightingRuntime();
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning("[Prologue] SwitchToDayMode warning: " + ex.Message);
        }

        // 7. Pindahkan Player berbaring di atas Dipan Kayu di dalam Rumah Warga Desa
        if (villageSpawnPoint != null && playerTransform != null)
        {
            CharacterController cc = playerController != null ? playerController.GetComponent<CharacterController>() : null;
            if (cc != null) cc.enabled = false;

            // Dapatkan posisi aman menapak kokoh di atas lantai kayu rumah warga
            Vector3 targetSpawnPos = villageSpawnPoint.position;
            GameObject rumahObj = GameObject.Find("Rumah_Warga_Desa");
            if (rumahObj != null)
            {
                // Lantai panggung berada di Y = rumahObj.position.y + 0.40m.
                // CharacterController center = 0 height = 2, sehingga posisi Y player harus minimal +1.42m
                float safeFloorY = rumahObj.transform.position.y + 1.42f;
                if (targetSpawnPos.y < safeFloorY - 0.15f)
                {
                    targetSpawnPos.y = safeFloorY;
                }
            }

            playerTransform.position = targetSpawnPos;
            playerTransform.rotation = villageSpawnPoint.rotation;

            if (cc != null)
            {
                cc.enabled = true;
                cc.Move(Vector3.down * 0.05f); // Lekatkan controller ke lantai
            }

            // Kamera awal dalam posisi berbaring miring di atas bantal/dipan menatap langit-langit kayu & jendela
            if (playerCamera != null)
            {
                playerCamera.transform.localRotation = Quaternion.Euler(-18f, 25f, 14f);
            }
        }

        yield return new WaitForSeconds(0.8f);

        // 8. Efek Berkedip Perlahan (Slow Eye Blinks) & Monolog "Di mana... aku...?"
        // --- KEDIPAN 1: Mata sayu perlahan membuka sedikit lalu terpejam lagi ---
        yield return StartCoroutine(FadeBlack(1f, 0.45f, 1.5f)); // Membuka sayu
        yield return new WaitForSeconds(0.35f);
        yield return StartCoroutine(FadeBlack(0.45f, 0.92f, 0.8f)); // Terpejam lagi karena pusing

        ShowMonologue(monologueWakeUpVillage);
        yield return new WaitForSeconds(0.6f);

        // --- KEDIPAN 2: Mata membuka lebih lebar, ruangan kamar rumah warga mulai terlihat jelas ---
        yield return StartCoroutine(FadeBlack(0.92f, 0.22f, 1.5f));
        ShowMonologue("Kepalaku sakit sekali... Ini di dalam rumah warga...?");
        yield return StartCoroutine(FadeBlack(0.22f, 0.50f, 0.6f)); // Flutter kedip cepat
        yield return new WaitForSeconds(0.3f);

        // --- KEDIPAN 3 & BANGKIT PERLAHAN: Mata membuka penuh dan kamera tegak secara lembut ---
        Coroutine camRiseRoutine = StartCoroutine(SmoothCameraRise(2.2f));
        yield return StartCoroutine(FadeBlack(0.50f, 0f, 1.8f)); // Terbuka jernih sempurna!
        yield return camRiseRoutine;

        // Bersihkan monolog manual ("Kepalaku sakit sekali...") agar teks berikutnya otomatis hilang setelah beberapa detik
        HideMonologue();
        ShowMonologueAuto("Seseorang pasti telah menolongku dari jurang itu... Aku harus mencari tahu.", 4.5f);

        // 9. Buka kontrol kembali secara lembut & tampilkan objektif baru
        SetPlayerMovementActive(true);
        ShowObjective("[!] " + missionObjective2);
    }

    private IEnumerator SmoothCameraRise(float duration)
    {
        if (playerCamera == null) yield break;
        Quaternion startRot = playerCamera.transform.localRotation;
        Quaternion endRot = Quaternion.identity;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
            playerCamera.transform.localRotation = Quaternion.Slerp(startRot, endRot, t);
            yield return null;
        }

        playerCamera.transform.localRotation = endRot;
    }

    private IEnumerator FadeBlack(float from, float to, float duration)
    {
        if (fadeBlackPanel != null)
        {
            fadeBlackPanel.gameObject.SetActive(true);
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                fadeBlackPanel.alpha = Mathf.Lerp(from, to, elapsed / duration);
                yield return null;
            }
            fadeBlackPanel.alpha = to;
            if (to <= 0.001f)
            {
                fadeBlackPanel.gameObject.SetActive(false);
            }
        }
    }

    private IEnumerator FadeAudio(AudioSource source, float from, float to, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            source.volume = Mathf.Lerp(from, to, elapsed / duration);
            yield return null;
        }
        source.volume = to;
    }

    private void SetPlayerMovementActive(bool active)
    {
        if (playerController != null)
        {
            playerController.enabled = active;
            playerController.locked = !active;
        }

        if (active)
        {
            isProloguePlaying = false;
            if (GameControll.Instance != null)
            {
                GameControll.Instance.StartGameGameplay();
            }
        }
        else
        {
            isProloguePlaying = true;
            if (GameControll.Instance != null)
            {
                GameControll.Instance.LockGameplayForCutscene();
            }
        }
    }

    private void ShowMonologue(string text)
    {
        string localized = LocalizationManager.Get(text);
        if (monologueHideRoutine != null)
        {
            StopCoroutine(monologueHideRoutine);
            monologueHideRoutine = null;
        }

        UnifiedSubtitleUI unified = UnifiedSubtitleUI.GetOrFind();
        if (unified != null)
        {
            unified.ShowPlayerMonologueImmediate(localized);
            return;
        }

        if (monologueText != null)
        {
            monologueText.text = localized;
            monologueText.gameObject.SetActive(true);
        }
    }

    public void ShowMonologueAuto(string text, float duration)
    {
        string localized = LocalizationManager.Get(text);
        UnifiedSubtitleUI unified = UnifiedSubtitleUI.GetOrFind();
        if (unified != null)
        {
            unified.HidePlayerMonologueImmediate();
            unified.EnqueuePlayerSubtitle(localized, duration);
            return;
        }

        ShowMonologue(localized);
        monologueHideRoutine = StartCoroutine(AutoHideMonologue(duration));
    }

    private IEnumerator AutoHideMonologue(float delay)
    {
        yield return new WaitForSeconds(delay);
        HideMonologue();
        monologueHideRoutine = null;
    }

    private void HideMonologue()
    {
        UnifiedSubtitleUI unified = UnifiedSubtitleUI.GetOrFind();
        if (unified != null)
        {
            unified.HidePlayerMonologueImmediate();
            return;
        }

        if (monologueText != null)
        {
            monologueText.text = "";
            monologueText.gameObject.SetActive(false);
        }
    }

    private void ShowObjective(string text)
    {
        if (objectiveText != null)
        {
            string localized = text;
            if (!string.IsNullOrEmpty(text) && text.StartsWith("[!] "))
            {
                localized = "[!] " + LocalizationManager.Get(text.Substring(4));
            }
            else if (!string.IsNullOrEmpty(text))
            {
                localized = LocalizationManager.Get(text);
            }
            objectiveText.text = localized;
            objectiveText.gameObject.SetActive(true);
        }
    }

    #region Procedural Audio Generators
    private AudioClip CreateProceduralThunderClip()
    {
        int sampleRate = 8000;
        int lengthSamples = (int)(sampleRate * 2.4f); // 8kHz ringan & cepat di Mobile CPU
        float[] samples = new float[lengthSamples];

        System.Random rnd = new System.Random(42);
        float lowPass = 0f;

        for (int i = 0; i < lengthSamples; i++)
        {
            float t = (float)i / sampleRate;
            float white = (float)(rnd.NextDouble() * 2.0 - 1.0);
            lowPass = Mathf.Lerp(lowPass, white, 0.14f);

            float crack = (t < 0.18f) ? white * Mathf.Exp(-t * 15f) * 0.9f : 0f;
            float boomEnv = (t < 0.12f) ? (t / 0.12f) : Mathf.Exp(-(t - 0.12f) * 1.25f);
            float rumble = 0.72f + 0.28f * Mathf.Sin(t * 16f);
            float boom = lowPass * boomEnv * rumble * 2.1f;

            samples[i] = Mathf.Clamp(crack + boom, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create("ProceduralThunder", lengthSamples, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private AudioClip CreateProceduralChainSnipClip()
    {
        int sampleRate = 8000;
        int lengthSamples = (int)(sampleRate * 0.55f); // 8kHz ringan di Mobile
        float[] samples = new float[lengthSamples];

        System.Random rnd = new System.Random(313);
        for (int i = 0; i < lengthSamples; i++)
        {
            float t = (float)i / sampleRate;
            float white = (float)(rnd.NextDouble() * 2.0 - 1.0);
            float snip = (t < 0.08f) ? (white * 0.6f + Mathf.Sin(2f * Mathf.PI * 1900f * t) * 0.5f) * Mathf.Exp(-t * 32f) : 0f;
            float clank = (t > 0.14f) ? (Mathf.Sin(2f * Mathf.PI * 620f * t) * 0.45f + Mathf.Sin(2f * Mathf.PI * 1280f * t) * 0.35f) * Mathf.Exp(-(t - 0.14f) * 8f) : 0f;
            samples[i] = Mathf.Clamp((snip + clank) * 1.1f, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create("ProceduralChainSnip", lengthSamples, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private AudioClip CreateProceduralRainClip()
    {
        int sampleRate = 8000;
        int lengthSamples = sampleRate * 2; // 2 seconds loop @ 8kHz
        float[] samples = new float[lengthSamples];

        System.Random rnd = new System.Random(101);
        float filter = 0f;

        for (int i = 0; i < lengthSamples; i++)
        {
            float white = (float)(rnd.NextDouble() * 2.0 - 1.0);
            filter = Mathf.Lerp(filter, white, 0.30f);

            // Suara rintik hujan deras
            float rainWave = 0.85f + 0.15f * Mathf.Sin((float)i / sampleRate * 4f);
            samples[i] = filter * 0.35f * rainWave;
        }

        AudioClip clip = AudioClip.Create("ProceduralHeavyRain", lengthSamples, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private AudioClip CreateProceduralLandslideClip()
    {
        int sampleRate = 8000;
        int lengthSamples = (int)(sampleRate * 1.5f); // 1.5 seconds @ 8kHz
        float[] samples = new float[lengthSamples];

        System.Random rnd = new System.Random(999);
        float filter = 0f;

        for (int i = 0; i < lengthSamples; i++)
        {
            float t = (float)i / sampleRate;
            float white = (float)(rnd.NextDouble() * 2.0 - 1.0);
            filter = Mathf.Lerp(filter, white, 0.10f);

            float env = Mathf.Sin(t / 1.5f * Mathf.PI);
            samples[i] = filter * env * 0.8f;
        }

        AudioClip clip = AudioClip.Create("ProceduralLandslide", lengthSamples, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private AudioClip CreateProceduralRadioStaticClip()
    {
        int sampleRate = 8000;
        int lengthSamples = (int)(sampleRate * 0.75f);
        float[] samples = new float[lengthSamples];

        System.Random rnd = new System.Random(707);
        float prev = 0f;

        for (int i = 0; i < lengthSamples; i++)
        {
            float t = (float)i / sampleRate;
            float white = (float)(rnd.NextDouble() * 2.0 - 1.0);
            // Band-pass kasar seperti kresek walkie-talkie (HT)
            float highPass = white - prev * 0.60f;
            prev = white;

            float env = 1f;
            if (t < 0.04f) env = t / 0.04f;
            else if (t > 0.62f) env = Mathf.Max(0f, (0.75f - t) / 0.13f);

            // Nada squelch chirp singkat khas HT saat mulai & putus
            float chirp = (t > 0.54f && t < 0.66f) ? Mathf.Sin(2f * Mathf.PI * 1250f * t) * 0.42f : 0f;
            float crackle = (rnd.NextDouble() > 0.94) ? white * 0.85f : 0f;
            samples[i] = Mathf.Clamp((highPass * 0.48f + crackle * 0.35f + chirp) * env, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create("ProceduralRadioStatic", lengthSamples, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private void OnDrawGizmos()
    {
        if (!drawWaypointGizmos) return;

        List<Vector3> pts = new List<Vector3>();
        if (pakBayuSpawnPoint != null) pts.Add(pakBayuSpawnPoint.position);
        else if (partnerShiftNpc != null) pts.Add(partnerShiftNpc.transform.position);

        if (partnerWalkWaypoints != null)
        {
            for (int i = 0; i < partnerWalkWaypoints.Count; i++)
            {
                if (partnerWalkWaypoints[i] != null)
                    pts.Add(partnerWalkWaypoints[i].position);
            }
        }

        if (partnerTongDestination != null) pts.Add(partnerTongDestination.position);
        if (pts.Count < 2) return;

        Gizmos.color = waypointGizmoColor;
        for (int i = 0; i < pts.Count; i++)
        {
            Vector3 p = pts[i] + Vector3.up * 0.5f;
            bool isEndpoint = (i == 0 || i == pts.Count - 1);
            Gizmos.color = isEndpoint ? new Color(1f, 0.85f, 0.15f, 0.95f) : waypointGizmoColor;
            Gizmos.DrawSphere(p, isEndpoint ? 0.38f : 0.30f);
            if (i + 1 < pts.Count)
            {
                Vector3 next = pts[i + 1] + Vector3.up * 0.5f;
                Gizmos.color = waypointGizmoColor;
                Gizmos.DrawLine(p, next);
            }
        }
    }
    #endregion
}
