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
public enum KarthuliaStoryStep
{
    Auto_SesuaiPosisiPlayer = 0,
    Step1_Hutan_Prolog = 1,
    Step1B_Hutan_BukaPagarRantai = 7,
    Step2_Desa_BertemuPetani = 2,
    Step3_Desa_RumahKepalaDesa_Siang = 3,
    Step4_Desa_Malam_DialogKepalaDesa = 4,
    Step5_Desa_Malam_CariLentera = 5,
    Step6_Desa_Malam_BawaLentera_CariHT = 6
}

[DefaultExecutionOrder(-100)]
public class KarhutlaStoryPrologue : MonoBehaviour
{
    [Header("=== STORY STEP / CHECKPOINT (PLAY FROM STAGE) ===")]
    [Tooltip("Pilih Step awal saat tekan Play di Editor. Otomatis menyiapkan posisi Player, siang/malam, NPC, alat/item (senter/lentera), GlobalStoryFlags, dan objektif misi!")]
    public KarthuliaStoryStep startStoryStep = KarthuliaStoryStep.Auto_SesuaiPosisiPlayer;

    [Tooltip("Step cerita yang sedang aktif saat Play Mode (otomatis ter-update mengikuti progres cerita).")]
    public KarthuliaStoryStep currentStoryStep = KarthuliaStoryStep.Step1_Hutan_Prolog;

    [Tooltip("Otomatis lewati cutscene teks awal (StartCutscenePrint) jika mulai langsung dari Step 2 ke atas.")]
    public bool autoSkipOpeningPrintOnLaterSteps = true;

    [Tooltip("Jika FALSE, saat Build (Android/iOS/PC) game selalu mulai normal dari Step 1 / Auto agar tidak sengaja ikut debug step.")]
    public bool allowStepOverrideInBuild = false;

    [Header("=== PLAYER REFERENCES ===")]
    public PlayerController playerController;
    public Camera playerCamera;
    public Transform playerTransform;

    [Header("=== OBJECTS & TRIGGERS ===")]
    [Tooltip("Object cutscene teks awal (StartCutscenePrint_Opening_Karthulia) — edit teks pembuka Bahasa Indonesia langsung di Inspector!")]
    public StoryPrintCutscene openingPrintCutscene;

    [Tooltip("Cutscene Opening HT duduk di depan api unggun (gaya Fears to Fathom)")]
    public GlobalCutsceneController openingHTCutscene;

    [Tooltip("Objek Gunting Rantai (otomatis dicari berdasarkan nama 'Item_Cutter_Kemah')")]
    public GameObject cutterItemObject;

    [Tooltip("Sembunyikan Gunting Rantai di awal permainan dan baru munculkan otomatis saat event longsor Pak Bayu terpicu")]
    public bool hideCutterUntilLandslide = true;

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

    [Header("=== KABUT ASAP GAMBUT DESA (SIANG KARHUTLA) ===")]
    [Tooltip("Aktifkan kabut asap gambut siang di Desa Karhutla (jarak pandang ~30-45m, samarkan pop-in rumput/pohon)")]
    public bool enableDesaPeatFog = true;

    [Tooltip("Warna kabut asap gambut siang hari (smoky dusk mauve-taupe selaras referensi)")]
    public Color desaPeatFogColor = new Color(0.50f, 0.45f, 0.44f, 1f);

    [Tooltip("Kepadatan kabut asap saat pertama tiba di desa (ExponentialSquared, rekomendasi 0.022 - 0.030)")]
    [Range(0f, 0.06f)]
    public float desaPeatFogDensity = 0.026f;

    [Tooltip("Warna kabut asap lebih pekat/kelabu-oranye setelah mimpi api Ratih (Bagian 3 / Klimaks)")]
    public Color desaClimaxFogColor = new Color(0.52f, 0.41f, 0.36f, 1f);

    [Tooltip("Kepadatan kabut asap setelah mimpi api Ratih (rekomendasi 0.028 - 0.036)")]
    [Range(0f, 0.06f)]
    public float desaClimaxFogDensity = 0.033f;

    [Tooltip("Kecerahan Skybox siang berkabut asap (turunkan agar langit tidak terlalu terang dan menyatu dengan kabut)")]
    [Range(0.2f, 1.3f)]
    public float desaSkyboxExposure = 0.48f;

    [Tooltip("Ketebalan atmosfer asap di horizon Skybox (makin besar makin keruh/berasap)")]
    [Range(0.5f, 4.0f)]
    public float desaAtmosphereThickness = 2.6f;

    [Header("=== PENCAHAYAAN MALAM DESA (EDITABLE DI INSPECTOR) ===")]
    [Tooltip("Terang cahaya bulan saat malam di Desa (geser langsung saat Play Mode untuk cek live!)")]
    [Range(0f, 1.0f)]
    public float nightVillageMoonIntensity = 0.24f;

    [Tooltip("Terang ambient lingkungan malam Desa (semakin kecil semakin gelap)")]
    [Range(0f, 1.5f)]
    public float nightVillageAmbientIntensity = 0.58f;

    [Tooltip("Kecerahan langit Skybox malam Desa")]
    [Range(0.05f, 0.5f)]
    public float nightVillageSkyboxExposure = 0.16f;

    [Tooltip("Kepadatan kabut malam Desa (semakin besar semakin pekat)")]
    [Range(0f, 0.05f)]
    public float nightVillageFogDensity = 0.018f;

    [Tooltip("Terang lampu tiang & lampu rumah saat malam di Desa")]
    [Range(0.2f, 5.0f)]
    public float nightVillageLampIntensity = 1.8f;

    [Tooltip("Jarak pancaran cahaya lampu tiang & rumah saat malam di Desa (meter)")]
    [Range(5f, 30f)]
    public float nightVillageLampRange = 14f;

    [Header("=== KABUT MALAM HUTAN & BILLBOARD START (OPTIMASI FPS) ===")]
    [Tooltip("Aktifkan kabut malam di Terrain_Hutan untuk menyamarkan transisi billboard pohon & memperkuat atmosfer horor")]
    public bool enableHutanNightFog = true;

    [Tooltip("Warna kabut malam di Terrain_Hutan")]
    public Color hutanNightFogColor = new Color(0.025f, 0.032f, 0.048f, 1f);

    [Tooltip("Kepadatan kabut malam Hutan (ExponentialSquared, rekomendasi 0.028 - 0.042; geser live saat Play Mode!)")]
    [Range(0f, 0.08f)]
    public float hutanNightFogDensity = 0.034f;

    [Tooltip("Jarak mulai pohon berubah jadi Billboard 2D di Terrain_Hutan (meter — semakin kecil semakin ringan FPS)")]
    [Range(6f, 40f)]
    public float hutanTreeBillboardStart = 16f;

    [Tooltip("Jarak mulai pohon berubah jadi Billboard 2D di Terrain_Desa (meter — diturunkan dari 60m agar jauh lebih ringan di balik kabut)")]
    [Range(10f, 60f)]
    public float desaTreeBillboardStart = 28f;

    private bool isVillageNightActive = false;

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
    public string missionObjectiveApproachLandslide = "Dekati longsoran & periksa kondisi Pak Bayu!";
    public string missionObjectiveFindCutter = "Cari gunting rantai untuk membuka gerbang Blok Timur";
    public string missionObjectiveCutGate = "Potong rantai gerbang Blok Timur untuk mencari pertolongan!";
    public string missionObjective1 = "Susuri jalan setapak menuju Blok Timur";
    public string monologueAfterFlashlight = "HT masih mati total... Sebaiknya aku temui Pak Bayu di tenda dulu.";
    public string monologuePakBayuLandslide = "TIDAK!! Teriakan itu... LONGSOR?! Pak Bayu...! Aku harus cepat cek ke arah area tong!";
    public string missionObjectiveStorm = "Cari tempat berteduh dari hujan badai!";
    public string missionObjective2 = "Susuri desa dan cari warga untuk bertanya";
    public string missionObjectiveFollowFarmer = "Ikuti Petani menuju rumah Pak Kepala Desa";
    public string missionObjectiveTalkVillageHead = "Bicara dengan Pak Kepala Desa";
    public string missionObjectiveGoToSleep = "Istirahat dan tidur di dipan kamar sebelah kiri (Kamar 1)";
    public string missionObjectiveFindVillageLantern = "Cari lentera di luar rumah untuk menerangi jalan malam";
    public string missionObjectiveFindDroppedHT = "Cari HT yang terjatuh di tempat kamu jatuh dari tebing";
    public string missionObjectiveAfterFoundHT = "HT berhasil ditemukan!";
    public string missionObjectiveCollectMemories = "Kumpulkan 5 Barang Milik Warga di desa (0/5)";
    public string missionObjectiveHelp4Villagers = "Bantu 4 warga desa & kumpulkan barang mereka (0/4)";
    public string missionObjectiveFindRatihDoll = "Cari Boneka dari Ibu Ratih sambil hindari Ratih yang marah!";
    public string missionObjectiveCalmRatih = "Dekati Ratih & serahkan Boneka Ibunya untuk menyadarkannya!";
    public string missionObjectiveVillageFreed = "Warga Desa Sei Gambut & Ratih telah terbebas!";
    [TextArea(2, 4)]
    public string monologueAfterNightmare = "Hah... hah... cuma mimpi?! Ratih menangis di dalam api... Tapi terasa nyata sekali! Aku harus keluar dan membantu warga desa ini.";

    [Header("=== MONOLOG & DIALOG CUTSCENE DESA / KLIMAKS (EDITABLE DI INSPECTOR) ===")]
    [TextArea(2, 4)]
    public string monologueAfterFarmerDialogue = "Ratih...? Siapa dia? Lebih baik aku ikuti Bapak petani ini ke rumah Pak Kepala Desa.";
    [TextArea(2, 4)]
    public string dialogueFarmerIntroduceToHead = "[Petani] \"Pak Kades, ini ada petugas Perhutani yang terjatuh dari tebing.\"";
    [TextArea(2, 4)]
    public string monologueAfterVillageHeadDialogue = "Aneh... kenapa Pak Kepala Desa begitu yakin Pak Bayu akan selamat? Lebih baik aku istirahat dulu di dipan dalam rumah.";
    [TextArea(2, 3)]
    public string monologueBeforeSleep = "Mataku mulai berat... aku istirahat sebentar saja...";
    [TextArea(2, 3)]
    public string monologueNightmareRatihFire = "Ratih?! Jangan di situ! Api itu terlalu besar—tunggu, aku tolong!!";
    [TextArea(1, 3)]
    public string monologueNightmareRatihScream = "TIDAK!! RATIH—!!";
    [TextArea(2, 3)]
    public string monologueWakeUpHouse = "Kepalaku sakit sekali... Ini di dalam rumah warga...?";
    [TextArea(2, 3)]
    public string monologueWakeUpSaved = "Seseorang pasti telah menolongku dari jurang itu... Aku harus mencari tahu.";

    [Header("=== DIALOG VISION & KLIMAKS RATIH (EDITABLE DI INSPECTOR) ===")]
    [TextArea(2, 3)]
    public string monologueVisionIntro = "Kepalaku berdenyut lagi... Penglihatan apa ini?!";
    [TextArea(2, 4)]
    public string monologueVisionDukun = "[Sang Dukun]\n\"Nyalakan saja api kecil di tepi hutan itu, Nak Ratih... Jika kau melakukannya, Mbah janji akan mempertemukanmu kembali dengan ibumu...\"";
    [TextArea(2, 4)]
    public string monologueVisionRatih = "[Ratih]\n\"Sungguh, Mbah...? Ratih kangen sekali sama Ibu... Ratih cuma mau ketemu Ibu lagi...\"";
    [TextArea(2, 4)]
    public string monologueVisionAnwar = "[Anwar]\n\"Jadi selama ini... Ratih ditipu Dukun itu dengan janji bertemu ibunya! Aku harus menemukan Boneka dari Ibu Ratih sekarang!\"";
    [TextArea(2, 3)]
    public string monologueRatihChaseStart = "Awas! Ratih merasakan keberadaanku—dia mengejar! Cepat cari Boneka Ibunya!";
    [TextArea(2, 3)]
    public string monologueRatihDollFound = "Boneka Ibu Ratih sudah di tanganku! Aku harus mendekati Ratih dan menyadarkannya!";
    [TextArea(2, 3)]
    public string monologueRatihTooClose = "Aargh! Ratih terlalu dekat—aku harus cepat temukan Boneka Ibunya!";
    [TextArea(2, 4)]
    public string monologueClimaxAnwar1 = "[Anwar]\n\"Ratih, berhenti! Lihat ini... aku membawa Boneka dari ibumu.\"";
    [TextArea(2, 4)]
    public string monologueClimaxAnwar2 = "[Anwar]\n\"Kebakaran itu bukan salahmu, Ratih! Kamu cuma ditipu oleh Dukun jahat itu dengan janji palsu... Jangan menyalahkan dirimu lagi.\"";
    [TextArea(2, 4)]
    public string monologueClimaxVillageHead = "[Pak Kepala Desa & Warga Desa]\n\"Ratih, Nak... kami semua sudah datang. Kami tidak pernah membencimu ataupun menyalahkanmu.\"";
    [TextArea(2, 4)]
    public string monologueClimaxVillagers = "[Warga Desa Sei Gambut]\n\"Kamu hanyalah korban, Nak... Kami semua sudah memaafkanmu. Beristirahatlah dengan tenang bersama ibumu.\"";
    [TextArea(2, 4)]
    public string monologueClimaxRatih = "[Ratih]\n\"Terima kasih, Kak Anwar... Terima kasih semuanya... Ratih sudah tidak takut dan tidak merasa bersalah lagi...\"";
    [TextArea(2, 3)]
    public string monologueEndingReturnRealWorld = "Kabut di desa ini perlahan menghilang... Saatnya kembali ke dunia nyata.";

    [System.Serializable]
    public class VillageQuestNpcDialogueConfig
    {
        public string speakerName;
        [TextArea(2, 4)] public string speechText;
        [TextArea(1, 3)] public string choiceAText;
        [TextArea(2, 4)] public string choiceAReply;
        [TextArea(1, 3)] public string choiceBText;
        [TextArea(2, 4)] public string choiceBReply;
        [TextArea(2, 4)] public string gratefulSpeechText;
    }

    [Header("=== MISI MALAM DESA: LENTERA & HT TERJATUH (EDITABLE DI INSPECTOR) ===")]
    [Tooltip("Object Lentera di luar rumah Pak Kepala Desa (otomatis dibuat di Scene View agar posisinya bisa digeser)")]
    public GameObject villageNightLanternObject;
    [Tooltip("Object HT yang terjatuh di titik spawn desa / tempat jatuh dari tebing (otomatis dibuat di Scene View)")]
    public GameObject villageDroppedHTObject;
    [TextArea(2, 3)]
    public string monologuePickedUpVillageLantern = "Lenteranya masih menyala terang! Sekarang aku bisa menuju tempat aku terjatuh dari tebing untuk mencari HT-ku.";
    [TextArea(2, 3)]
    public string monologueNeedLanternForHT = "Terlalu gelap di sekitar sini... Aku harus cari lentera di luar rumah Pak Kepala Desa dulu.";
    [TextArea(2, 3)]
    public string monologueFoundDroppedHT = "Ini HT-ku yang jatuh dari tebing tadi! Layarnya retak, tapi sepertinya masih menyala...";
    [Tooltip("Material wajah manusia normal (bukan hantu) untuk Ghost Girl saat menyapa di Desa")]
    public Material humanGhostGirlHeadMaterial;
    [Tooltip("Material tubuh/baju manusia normal (bukan hantu) untuk Ghost Girl saat menyapa di Desa")]
    public Material humanGhostGirlBodyMaterial;
    [Tooltip("Opsional: Audio sapaan lembut saat anak perempuan menyapa 'Hai kaka'")]
    public AudioClip humanGirlGreetingAudio;
    [Tooltip("Jarak munculnya anak perempuan (versi manusia) tepat di belakang player setelah selesai mencoba menghubungi Komandan lewat HT")]
    public float humanGirlSpawnBehindDistance = 3.0f;
    [TextArea(2, 3)]
    public string humanGirlGreetingText = "[Anak Perempuan] \"Hai kaka...\"";
    [TextArea(2, 3)]
    public string monologueAfterHumanGirlGreeting = "Siapa... siapa kamu?! Kenapa kamu sendirian di sini malam-malam?!";
    public UnityEngine.Events.UnityEvent onDroppedHTFound = new UnityEngine.Events.UnityEvent();

    [Header("=== CUTSCENE NARASI MALAM DI RUMAH KEPALA DESA (EDITABLE DI INSPECTOR) ===")]
    [Tooltip("Object cutscene bergaya StartCutscenePrint (StartCutscenePrint_MakanKepalaDesa) — edit teks, gambar background, dan kecepatan ketik langsung di Inspector object tersebut!")]
    public StoryPrintCutscene villageDinnerPrintCutscene;

    [Tooltip("Fallback jika villageDinnerPrintCutscene belum terpasang.")]
    [TextArea(2, 4)]
    public List<string> villageDinnerCutsceneLines = new List<string>
    {
        "Anwar masuk ke dalam rumah Pak Kepala Desa, membersihkan diri dari debu dan lumpur hutan...",
        "Sambil menyantap hidangan hangat, Anwar menceritakan seluruh kejadian yang dialaminya di rimba...",
        "Tentang sinyal HT yang terputus, Pak Bayu yang tertimbun longsor, tangisan anak kecil di bibir jurang, hingga dirinya terbangun di desa ini.",
        "Tak terasa waktu berlalu... malam pun menyelimuti Desa Sei Gambut."
    };

    [Tooltip("Durasi tampilan tiap baris narasi cutscene makan & cerita di rumah Kepala Desa (detik).")]
    public float villageDinnerSlideDuration = 3.6f;

    [Header("=== DIALOG NPC (EDITABLE DI UNITY INSPECTOR) ===")]
    [Tooltip("Dialog Pak Bayu di hutan. Jika dikosongkan (Size = 0), akan memakai Dialogues bawaan di Inspector NPC_Pak_Bayu.")]
    public List<NPCWandererDialogue.DialogueLine> pakBayuDialogues = new List<NPCWandererDialogue.DialogueLine>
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

    [Tooltip("Dialog NPC_Interactive_Character_petani. Jika dikosongkan (Size = 0), akan memakai Dialogues di Inspector NPC_Interactive_Character_petani langsung.")]
    public List<NPCWandererDialogue.DialogueLine> farmerDialogues = new List<NPCWandererDialogue.DialogueLine>
    {
        new NPCWandererDialogue.DialogueLine
        {
            speakerName = "Petani",
            speechText = "Hah? Kamu siapa dan dari mana?",
            playerThought = "Maaf Pak, saya ada di mana ya? Saya pegawai Perhutani, Pak. Saya terjatuh dari atas tebing karena kaget bertemu anak kecil yang menangis... dan ajaib, saya masih selamat.",
            hasChoices = false
        },
        new NPCWandererDialogue.DialogueLine
        {
            speakerName = "Petani",
            speechText = "Terjatuh? Anak perempuan yang menangis?",
            playerThought = "Bapak tahu?",
            hasChoices = false
        },
        new NPCWandererDialogue.DialogueLine
        {
            speakerName = "Petani",
            speechText = "Ratih... apa kamu masih merasa bersalah...",
            playerThought = "Ratih? Merasa bersalah?",
            hasChoices = false
        },
        new NPCWandererDialogue.DialogueLine
        {
            speakerName = "Petani",
            speechText = "Ah tidak, sebaiknya saya antar ke rumah Pak Kepala Desa.",
            playerThought = "Baik Pak, saya ikut.",
            hasChoices = false
        }
    };

    [Tooltip("Dialog awal NPC_Pak_Kepala_Desa (di depan rumah — menyuruh membersihkan diri & bercerita di dalam rumah).")]
    public List<NPCWandererDialogue.DialogueLine> villageHeadDialogues = new List<NPCWandererDialogue.DialogueLine>
    {
        new NPCWandererDialogue.DialogueLine
        {
            speakerName = "Pak Kepala Desa",
            speechText = "Selamat datang di Desa Sei Gambut, Nak. Saya Pak Suro, Kepala Desa di sini. Tadi petani kami sudah menceritakan sedikit tentangmu...",
            hasChoices = true,
            choiceAText = "Pak Suro, nama saya Anwar. Bagaimana jalan keluar dari sini? Rekan saya, Pak Bayu, sedang tertimbun longsor di atas!",
            choiceAReply = "Tenanglah, Nak Anwar... Tentang rekanmu, Pak Bayu... percayalah, dia akan selamat.",
            choiceBText = "Pak, saya harus segera cari jalan keluar! Teman shift saya Pak Bayu tertimbun longsor di jalur utama!",
            choiceBReply = "Jangan khawatirkan rekanmu itu, Nak Anwar... Pak Bayu akan selamat. Saya tahu pasti soal itu..."
        },
        new NPCWandererDialogue.DialogueLine
        {
            speakerName = "Pak Kepala Desa",
            speechText = "Kamu terlihat sangat lelah dan penuh debu setelah terjatuh. Ayo masuk dulu ke rumah saya, bersihkan dirimu dan makan secukupnya. Di dalam nanti ceritakan semua kejadiannya pada saya.",
            hasChoices = true,
            choiceAText = "Baik Pak Suro, terima kasih banyak. Saya ikut masuk.",
            choiceAReply = "Mari masuk, Nak Anwar. Jangan sungkan.",
            choiceBText = "Terima kasih Pak... saya memang perlu membersihkan diri sebentar.",
            choiceBReply = "Ayo masuk ke rumah saya, Nak."
        }
    };

    [Tooltip("Dialog kedua NPC_Pak_Kepala_Desa (di dalam rumah malam hari setelah makan & bercerita — menyuruh Anwar tidur di kamar kiri).")]
    public List<NPCWandererDialogue.DialogueLine> villageHeadAfterTalkDialogues = new List<NPCWandererDialogue.DialogueLine>
    {
        new NPCWandererDialogue.DialogueLine
        {
            speakerName = "Pak Kepala Desa",
            speechText = "Terima kasih sudah menceritakan semuanya, Nak Anwar. Hari sudah larut malam, desa ini tidak aman jika kamu keluar sekarang.",
            hasChoices = true,
            choiceAText = "Jadi besok pagi baru bisa cari jalan keluar, Pak?",
            choiceAReply = "Benar, Nak. Istirahatlah dulu malam ini agar tenagamu pulih.",
            choiceBText = "Baik Pak, saya mengerti...",
            choiceBReply = "Bagus, Nak. Kamu juga butuh istirahat setelah kejadian berat tadi."
        },
        new NPCWandererDialogue.DialogueLine
        {
            speakerName = "Pak Kepala Desa",
            speechText = "Saya sudah siapkan dipan di kamar sebelah kiri untukmu tidur. Saya mau masuk ke kamar sebelah dulu. Selamat malam, Nak Anwar.",
            playerThought = "Baik Pak Suro, terima kasih banyak.",
            hasChoices = false
        }
    };

    [Header("=== DIALOG 4 WARGA DESA BAGIAN 3 (EDITABLE DI INSPECTOR) ===")]
    public VillageQuestNpcDialogueConfig ibuSitiDialogue = new VillageQuestNpcDialogueConfig
    {
        speakerName = "Ibu Siti (Warga Desa)",
        speechText = "Nak Anwar... tolong bantu saya mencari Cincin Kawin saya yang terjatuh saat kebakaran dulu. Saya masih menunggu kepulangan suami saya... saya tidak bisa tenang sebelum cincin itu kembali.",
        choiceAText = "Baik Bu, saya akan cari Cincin Kawin Ibu di sekitar desa.",
        choiceAReply = "Terima kasih banyak, Nak... mungkin terjatuh di sekitar pinggir rumah panggung.",
        choiceBText = "Kenapa cincin itu begitu penting, Bu?",
        choiceBReply = "Itu satu-satunya janji terakhir suami saya sebelum kami terpisah oleh asap...",
        gratefulSpeechText = "Cincin kawinku... terima kasih banyak, Nak Anwar. Akhirnya aku bisa tenang..."
    };

    public VillageQuestNpcDialogueConfig pakDarmaDialogue = new VillageQuestNpcDialogueConfig
    {
        speakerName = "Pak Darma (Warga Desa)",
        speechText = "Nak... waktu api datang, istri saya sedang sakit keras. Saya mati penasaran karena tidak sempat menemukan Obat untuknya. Tolong temukan Obat itu di desa ini, Nak...",
        choiceAText = "Akan saya carikan Obat untuk istri Bapak sekarang.",
        choiceAReply = "Terima kasih, Nak Anwar... coba periksa dekat halaman rumah warga sebelah sana.",
        choiceBText = "Apakah Bapak masih ingat di mana terakhir menaruhnya?",
        choiceBReply = "Sepertinya terjatuh dekat jalan setapak saat saya berlari mencari pertolongan...",
        gratefulSpeechText = "Obat untuk istriku sudah ketemu... Terima kasih, Nak. Beban di dadaku akhirnya hilang."
    };

    public VillageQuestNpcDialogueConfig budiDialogue = new VillageQuestNpcDialogueConfig
    {
        speakerName = "Budi (Warga Desa)",
        speechText = "Mas Anwar, tolong bantu cari Sepeda saya ya... Waktu semua warga lari dari kobaran api, saya terpaksa meninggalkannya padahal itu hasil kerja keras saya bertahun-tahun.",
        choiceAText = "Siap, nanti saya carikan Sepeda kamu di sekitar sini.",
        choiceAReply = "Makasih banget, Mas! Terakhir saya sandarkan di sisi luar pemukiman.",
        choiceBText = "Kamu ingat arah terakhir waktu lari?",
        choiceBReply = "Ke arah utara dekat pepohonan pinggir desa, Mas...",
        gratefulSpeechText = "Sepedaku ketemu! Makasih banyak Mas Anwar, aku sudah ikhlas sekarang."
    };

    public VillageQuestNpcDialogueConfig mbahKartoDialogue = new VillageQuestNpcDialogueConfig
    {
        speakerName = "Mbah Karto (Warga Desa)",
        speechText = "Nak Anwar... Mbah punya Surat Wasiat berisi janji lama yang belum sempat Mbah sampaikan sebelum bencana itu terjadi. Tolong temukan surat itu agar Mbah bisa tenang...",
        choiceAText = "Baik Mbah, saya akan cari Surat Wasiat itu.",
        choiceAReply = "Semoga Tuhan membalas kebaikanmu, Nak... Mbah terakhir menyimpannya di sekitar rumah panggung.",
        choiceBText = "Apa isi janji di surat itu, Mbah?",
        choiceBReply = "Tentang tanah dan kebun yang ingin Mbah titipkan pada cucu Mbah...",
        gratefulSpeechText = "Terima kasih, Nak... Janji Mbah akhirnya tersampaikan. Hati-hati dengan Ratih, Nak..."
    };

    public string npcGratefulChoiceAText = "Sama-sama, semoga tenang ya.";
    public string npcGratefulChoiceAReply = "Terima kasih, Nak Anwar...";
    public string npcGratefulChoiceBText = "Saya lanjut membantu warga yang lain dulu.";
    public string npcGratefulChoiceBReply = "Hati-hati di desa ini, Nak...";

    /// <summary>
    /// Mengisi variabel dialog di Inspector jika masih kosong akibat serialisasi scene lama (Size = 0),
    /// dan menyinkronkannya ke komponen NPCWandererDialogue milik Petani & Kepala Desa di Edit Mode.
    /// </summary>
    public bool PopulateEmptyInspectorDialogues()
    {
        bool changed = false;

        if (pakBayuDialogues == null || pakBayuDialogues.Count == 0)
        {
            pakBayuDialogues = new List<NPCWandererDialogue.DialogueLine>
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
            changed = true;
        }

        if (farmerDialogues == null || farmerDialogues.Count == 0)
        {
            farmerDialogues = new List<NPCWandererDialogue.DialogueLine>
            {
                new NPCWandererDialogue.DialogueLine
                {
                    speakerName = "Petani",
                    speechText = "Hah? Kamu siapa dan dari mana?",
                    playerThought = "Maaf Pak, saya ada di mana ya? Saya pegawai Perhutani, Pak. Saya terjatuh dari atas tebing karena kaget bertemu anak kecil yang menangis... dan ajaib, saya masih selamat.",
                    hasChoices = false
                },
                new NPCWandererDialogue.DialogueLine
                {
                    speakerName = "Petani",
                    speechText = "Terjatuh? Anak perempuan yang menangis?",
                    playerThought = "Bapak tahu?",
                    hasChoices = false
                },
                new NPCWandererDialogue.DialogueLine
                {
                    speakerName = "Petani",
                    speechText = "Ratih... apa kamu masih merasa bersalah...",
                    playerThought = "Ratih? Merasa bersalah?",
                    hasChoices = false
                },
                new NPCWandererDialogue.DialogueLine
                {
                    speakerName = "Petani",
                    speechText = "Ah tidak, sebaiknya saya antar ke rumah Pak Kepala Desa.",
                    playerThought = "Baik Pak, saya ikut.",
                    hasChoices = false
                }
            };
            changed = true;
        }

        if (villageHeadDialogues == null || villageHeadDialogues.Count == 0)
        {
            villageHeadDialogues = new List<NPCWandererDialogue.DialogueLine>
            {
                new NPCWandererDialogue.DialogueLine
                {
                    speakerName = "Pak Kepala Desa",
                    speechText = "Selamat datang di Desa Sei Gambut, Nak. Saya Pak Suro, Kepala Desa di sini. Tadi petani kami sudah menceritakan sedikit tentangmu...",
                    hasChoices = true,
                    choiceAText = "Pak Suro, nama saya Anwar. Bagaimana jalan keluar dari sini? Rekan saya, Pak Bayu, sedang tertimbun longsor di atas!",
                    choiceAReply = "Tenanglah, Nak Anwar... Tentang rekanmu, Pak Bayu... percayalah, dia akan selamat.",
                    choiceBText = "Pak, saya harus segera cari jalan keluar! Teman shift saya Pak Bayu tertimbun longsor di jalur utama!",
                    choiceBReply = "Jangan khawatirkan rekanmu itu, Nak Anwar... Pak Bayu akan selamat. Saya tahu pasti soal itu..."
                },
                new NPCWandererDialogue.DialogueLine
                {
                    speakerName = "Pak Kepala Desa",
                    speechText = "Sayangnya, saya tidak bisa berbuat apa-apa saat ini... Jalan keluar dari tempat ini tidak bisa ditembus sembarangan, apalagi malam sebentar lagi datang.",
                    hasChoices = true,
                    choiceAText = "Maksud Bapak apa? Kenapa Bapak begitu yakin Pak Bayu akan selamat?",
                    choiceAReply = "Nanti kau akan mengerti sendiri, Nak... Untuk sekarang, jangan keluar saat gelap. Istirahatlah dulu di dipan dalam rumah ini.",
                    choiceBText = "Baik Pak... tapi besok pagi saya harus segera mencari jalan keluar dari desa ini.",
                    choiceBReply = "Tentu, Nak. Masuklah ke dalam rumah ini dan tidurlah di dipan. Malam di desa ini bukan waktu yang tepat untuk berkeliaran."
                }
            };
            changed = true;
        }

        if (villageHeadAfterTalkDialogues == null || villageHeadAfterTalkDialogues.Count == 0)
        {
            villageHeadAfterTalkDialogues = new List<NPCWandererDialogue.DialogueLine>
            {
                new NPCWandererDialogue.DialogueLine
                {
                    speakerName = "Pak Kepala Desa",
                    speechText = "Masuklah dan istirahat dulu di dipan dalam rumah, Nak Anwar. Malam sudah dekat...",
                    hasChoices = true,
                    choiceAText = "Baik Pak, saya segera istirahat.",
                    choiceAReply = "Tidurlah yang nyenyak, Nak.",
                    choiceBText = "Di mana tempat tidurnya, Pak?",
                    choiceBReply = "Ada dipan kayu di dalam rumah panggung tepat di belakang saya ini."
                }
            };
            changed = true;
        }

        return changed;
    }

    [Header("=== BAGIAN 2: PETANI, KEPALA DESA, TASK TIDUR & MIMPI API RATIH ===")]
    [Tooltip("Otomatis menerapkan alur kanonikal Bagian 2 (Petani → Kepala Desa → Task Tidur → Mimpi Ratih di Kobaran Api)")]
    public bool autoConfigureVillageNPCDialogue = true;

    [Tooltip("Referensi NPC Petani (otomatis mencari 'NPC_Interactive_Character' jika kosong)")]
    public NPCWandererDialogue villageStoryNPC;

    [Tooltip("Referensi NPC Pak Kepala Desa (otomatis dibuat di depan 'Rumah_Warga_Desa (1)' jika kosong)")]
    public NPCWandererDialogue villageHeadNPC;

    [Tooltip("Model 3D prefab untuk Pak Kepala Desa (default: Character_32.fbx)")]
    public GameObject villageHeadModelPrefab;

    [Tooltip("Daftar titik Waypoint jalur Petani mengantar Anwar menuju Pak Kepala Desa (bisa digeser/diubah; titik akhir selalu otomatis mengikuti posisi terbaru Pak Kepala Desa)")]
    public List<Transform> farmerEscortWaypoints = new List<Transform>();

    [Tooltip("Tinggi standar karakter warga desa jika tinggi Pak Bayu belum bisa diukur (meter)")]
    public float villageNPCFallbackHeight = 1.82f;

    [Header("=== BAGIAN 3 & 4: 4 NPC WARGA, 5 BARANG (isObjectUnlocked), VISION & PENYADARAN RATIH ===")]
    [Tooltip("Manajer reusable untuk 4 Barang Warga + 1 Final Usable Item (Boneka Ibu Ratih). Terpisah total dari sistem Paper.")]
    public StoryCollectibleManager storyCollectibleManager;

    [Tooltip("Kecepatan Ratih (Marah) mengejar Anwar saat fase mencari Boneka Ibu Ratih")]
    public float ratihChaseSpeed = 2.65f;

    [Header("=== TIMING & ANIMATION SETTINGS ===")]
    public float flashDuration = 0.25f;
    public float lookDownAngle = 60f;
    public float lookDownDuration = 0.8f;
    [Tooltip("Durasi kamera menunduk melihat jurang sesaat setelah jumpscare sebelum jatuh (detik — semakin kecil semakin cepat)")]
    [Range(0.15f, 2.0f)]
    public float cliffLookDownDuration = 0.50f;
    [Tooltip("Pengali kecepatan jatuh & benturan awal setelah menunduk ke jurang (1.0 = normal, 1.65 = lebih cepat & menegangkan)")]
    [Range(0.5f, 3.0f)]
    public float cliffFallSpeedMultiplier = 1.65f;
    public float fadeDuration = 1.0f;

    [System.Serializable]
    public class CliffFallCreditSlide
    {
        [Tooltip("Teks judul / baris utama")]
        public string headerText = "";
        [Tooltip("Teks subjudul / keterangan di bawah judul (opsional, mendukung banyak baris)")]
        [TextArea(4, 14)]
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
    private bool hasTalkedToVillageNPC = false;
    // Global story flag helper (sinkron dengan GlobalStoryFlags.HasTalkedToVillageHead agar bisa dipakai lintas script/scene)
    public static bool HasTalkedToVillageHeadGlobal
    {
        get => GlobalStoryFlags.GetFlag(GlobalStoryFlags.HasTalkedToVillageHead);
        set => GlobalStoryFlags.SetFlag(GlobalStoryFlags.HasTalkedToVillageHead, value);
    }

    private bool hasTalkedToVillageHead
    {
        get => GlobalStoryFlags.GetFlag(GlobalStoryFlags.HasTalkedToVillageHead);
        set => GlobalStoryFlags.SetFlag(GlobalStoryFlags.HasTalkedToVillageHead, value);
    }
    private bool hasFinishedVillageDinner = false;
    private bool hasCompletedVillageHeadNightDialogue = false;
    private bool hasPickedUpVillageLantern = false;
    private bool hasFoundDroppedHT = false;
    private Light playerNightLanternLight;
    private bool isWaitingForSleepTask = false;
    private bool hasPlayedNightmare = false;
    private Transform villageHeadHouseBed;
    private Light tempBedBeaconLight;
    private bool hasSetupPart3Village = false;
    private bool isRatihChasing = false;
    private bool hasCompletedRatihEnding = false;
    private readonly List<NPCWandererDialogue> villageQuestNPCs = new List<NPCWandererDialogue>();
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
        // Pastikan teks cutscene pembuka (StartCutscenePrint) mengambil dari objek StartCutscenePrint_Opening_Karthulia di Inspector jika tersedia
        GameControll gc = FindFirstObjectByType<GameControll>(FindObjectsInactive.Include);
        if (gc != null)
        {
            if (openingPrintCutscene == null)
            {
                GameObject openObj = FindGameObjectIncludingInactive("StartCutscenePrint_Opening_Karthulia");
                if (openObj != null) openingPrintCutscene = openObj.GetComponent<StoryPrintCutscene>();
            }

            if (openingPrintCutscene != null && !string.IsNullOrWhiteSpace(openingPrintCutscene.cutsceneText))
            {
                gc.m_cutsceneText = openingPrintCutscene.cutsceneText;
                if (openingPrintCutscene.printSpeed > 0f)
                    gc.m_printSpeed = openingPrintCutscene.printSpeed;
            }
            else if (string.IsNullOrEmpty(gc.m_cutsceneText) || gc.m_cutsceneText.Contains("Bandung") || gc.m_cutsceneText.Contains("classmates"))
            {
                gc.m_cutsceneText = "karhutla_opening_cutscene";
            }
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
            "NPC_Interactive_Character_petani",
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
#if UNITY_ANDROID || UNITY_IOS
        QualitySettings.pixelLightCount = 2;
#else
        QualitySettings.pixelLightCount = 4;
#endif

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
                TerrainCollider tc = terrainDesa.GetComponent<TerrainCollider>();
                if (tc != null && td != null && td.terrainData != null)
                {
                    if (tc.terrainData != td.terrainData)
                        tc.terrainData = td.terrainData;
                    tc.enabled = true;
                }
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
            if (Application.isPlaying && !hasTalkedToVillageNPC)
            {
                ApplyFarmerSittingIdlePose();
            }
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

        // 3. Kabut Malam Hutan (samarkan transisi billboard & perkuat atmosfer horor)
        RenderSettings.fog = enableHutanNightFog;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = hutanNightFogColor;
        RenderSettings.fogDensity = enableHutanNightFog ? hutanNightFogDensity : 0f;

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
                if (lName == "HandLantern_FoliageFillLight")
                {
                    l.renderMode = LightRenderMode.ForceVertex;
                    continue;
                }
                bool isCampfireLight = (campfireObject != null && l.transform.IsChildOf(campfireObject.transform))
                    || lName.Contains("Campfire") || lName.Contains("ApiUnggun") || pName.Contains("Campfire") || pName.Contains("ApiUnggun");
                l.renderMode = isCampfireLight ? LightRenderMode.ForcePixel : LightRenderMode.ForceVertex;
                // Cegah lampu tiang Hutan (Latern Point Light Int=5 Range=5 / Lentera TIANG Int=8) meledak terang mendadak saat LOD terrain berubah!
                if (!isCampfireLight && l.transform.position.x < 250f)
                {
                    if (l.range < 11f) l.range = 11f;
                    if (l.intensity > 2.6f) l.intensity = 2.6f;
                }
                else
                {
                    if (l.range <= 0f) l.range = 9f;
                    if (l.intensity <= 0f) l.intensity = 1.2f;
                }
            }
        }

        // 5. Kamera: Far clip plane di hutan malam (38m di Mobile agar hemat fillrate, 50m di Desktop)
        Camera[] cameras = FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var cam in cameras)
        {
            if (cam == null || cam.gameObject.name.Contains("UI") || cam.gameObject.name.Contains("Overlay")) continue;
#if UNITY_ANDROID || UNITY_IOS
            cam.farClipPlane = 32f;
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
                // Pertahankan detailObjectDistance & detailObjectDensity sesuai setting Terrain di Editor
                float bbStart = Mathf.Clamp(hutanTreeBillboardStart, 6f, 40f);
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
                t.detailObjectDistance = 24f;
                t.detailObjectDensity = 0.55f;
#endif
#if UNITY_ANDROID || UNITY_IOS
                t.treeDistance = 32f;
                t.treeBillboardDistance = Mathf.Min(bbStart, 12f);
                t.treeCrossFadeLength = 8f;
                t.treeMaximumFullLODCount = 4;
                t.heightmapPixelError = 14f;
                t.basemapDistance = 36f;
#else
                t.treeDistance = 42f;
                t.treeBillboardDistance = bbStart;
                t.treeCrossFadeLength = 9f;
                t.treeMaximumFullLODCount = 8;
                t.heightmapPixelError = 10f;
                t.basemapDistance = 45f;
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

            ApplyDesaSkyboxHazeParams(cachedDaySkybox, false);

            RenderSettings.skybox = cachedDaySkybox;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            AssetBundleSkyboxShaderFixer.FixSkyboxRuntime();
        }

        // 2. Ambient Trilight Sore/Siang Berkabut Asap (Moody Dusk-Haze selaras referensi)
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.44f, 0.39f, 0.38f, 1f);
        RenderSettings.ambientEquatorColor = new Color(0.35f, 0.31f, 0.29f, 1f);
        RenderSettings.ambientGroundColor = new Color(0.16f, 0.14f, 0.12f, 1f);
        RenderSettings.ambientIntensity = 0.85f;

        // 3. Kabut Asap Gambut Siang (Karhutla) — sedang-tebal (jarak pandang ~30-45m, samarkan pop-in & perkuat atmosfer)
        RenderSettings.fog = enableDesaPeatFog;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = desaPeatFogColor;
        RenderSettings.fogDensity = enableDesaPeatFog ? desaPeatFogDensity : 0f;
        if (KarthuliaAtmosphereController.Instance != null)
        {
            KarthuliaAtmosphereController.Instance.enableDayPeatFog = enableDesaPeatFog;
            KarthuliaAtmosphereController.Instance.dayFogColor = desaPeatFogColor;
            KarthuliaAtmosphereController.Instance.dayFogDensity = desaPeatFogDensity;
            KarthuliaAtmosphereController.Instance.climaxDayFogColor = desaClimaxFogColor;
            KarthuliaAtmosphereController.Instance.climaxDayFogDensity = desaClimaxFogDensity;
        }

        // 4. Directional Light (Sunlight Siang Terik Tanpa Shadow) & Matikan Senter Malam
        QualitySettings.shadows = ShadowQuality.Disable;
        Light[] allLights = FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var l in allLights)
        {
            if (l == null) continue;
            l.shadows = LightShadows.None;
            if (l.type == LightType.Directional)
            {
                l.transform.rotation = Quaternion.Euler(24f, -35f, 0f);
                l.intensity = 0.85f;
                l.color = new Color(1.0f, 0.78f, 0.58f, 1f);
                RenderSettings.sun = l;
            }
            else if (l.type == LightType.Spot || l.type == LightType.Point)
            {
                // Jangan men-0-kan intensity lampu pada m_handLantern milik Player agar tetap terang saat dipakai di malam hari!
                bool isHandLanternLight = GameControll.Instance != null
                    && GameControll.Instance.inventory != null
                    && GameControll.Instance.inventory.m_handLantern != null
                    && l.transform.IsChildOf(GameControll.Instance.inventory.m_handLantern.transform);
                if (isHandLanternLight)
                {
                    continue;
                }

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
            cam.farClipPlane = 95f;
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
            // Transisi pohon lebih ringan (Billboard Start lebih dekat di balik kabut asap gambut)
            float desaBB = Mathf.Clamp(desaTreeBillboardStart, 10f, 60f);
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            t.detailObjectDistance = 30f;
            t.detailObjectDensity = 0.55f;
#endif
#if UNITY_ANDROID || UNITY_IOS
            t.treeDistance = 54f;
            t.treeBillboardDistance = Mathf.Min(desaBB, 22f);
            t.treeCrossFadeLength = 10f;
            t.treeMaximumFullLODCount = 12;
            t.heightmapPixelError = 20f;
            t.basemapDistance = 28f;
#else
            t.treeDistance = 68f;
            t.treeBillboardDistance = desaBB;
            t.treeCrossFadeLength = 12f;
            t.treeMaximumFullLODCount = 24;
#endif
        }

        DynamicGI.UpdateEnvironment();
    }

    private void ApplyDesaSkyboxHazeParams(Material skyMat, bool climax)
    {
        if (skyMat == null) return;

        Color fogCol = climax ? desaClimaxFogColor : desaPeatFogColor;
        Color skyTint = new Color(
            Mathf.Clamp01(fogCol.r * 0.78f),
            Mathf.Clamp01(fogCol.g * 0.76f),
            Mathf.Clamp01(fogCol.b * 0.74f),
            1f);
        Color groundCol = new Color(
            Mathf.Clamp01(fogCol.r * 0.72f),
            Mathf.Clamp01(fogCol.g * 0.70f),
            Mathf.Clamp01(fogCol.b * 0.66f),
            1f);

        // Redupkan piringan matahari & naikkan ketebalan atmosfer agar langit berkabut asap (tidak terang menyilaukan)
        skyMat.DisableKeyword("_SUNDISK_HIGH_QUALITY");
        skyMat.EnableKeyword("_SUNDISK_SIMPLE");
        if (skyMat.HasProperty("_SunDisk")) skyMat.SetFloat("_SunDisk", 1f);
        if (skyMat.HasProperty("_SunSize")) skyMat.SetFloat("_SunSize", 0.055f);
        if (skyMat.HasProperty("_SunSizeConvergence")) skyMat.SetFloat("_SunSizeConvergence", 2.2f);
        if (skyMat.HasProperty("_AtmosphereThickness")) skyMat.SetFloat("_AtmosphereThickness", climax ? desaAtmosphereThickness + 0.4f : desaAtmosphereThickness);
        if (skyMat.HasProperty("_SkyTint")) skyMat.SetColor("_SkyTint", skyTint);
        if (skyMat.HasProperty("_GroundColor")) skyMat.SetColor("_GroundColor", groundCol);
        if (skyMat.HasProperty("_Exposure")) skyMat.SetFloat("_Exposure", climax ? Mathf.Max(0.25f, desaSkyboxExposure - 0.08f) : desaSkyboxExposure);
    }

    private void Start()
    {
        // Reset flag global sesi chapter saat scene baru dimulai
        GlobalStoryFlags.SetFlag(GlobalStoryFlags.HasTalkedToVillageHead, false);
        GlobalStoryFlags.SetFlag("HasFinishedVillageDinner", false);
        GlobalStoryFlags.SetFlag("HasVillageNightLantern", false);
        GlobalStoryFlags.SetFlag("HasFoundDroppedHT", false);
        GlobalStoryFlags.SetFlag(GlobalStoryFlags.HasTalkedToVillageFarmer, false);

        EnsureFlashlightOnBox();
        MoveKuntiMerangkakToVillage();
        EnsureIntersectionWeepingEvent();
        EnsurePartnerShiftLandslideEvent();
        EnsureChainUnlockAudio();
        EnsureVillageStoryDialogue();
        FixSceneAudioLatencyAndReverb();
        EnsureHandLanternFoliageFillLight();

        // Sembunyikan Gunting Rantai sejak awal Play Mode jika hideCutterUntilLandslide aktif (baru muncul saat longsor Pak Bayu terpicu)
        if (cutterItemObject == null)
        {
            cutterItemObject = FindGameObjectIncludingInactive("Item_Cutter_Kemah");
        }
        if (hideCutterUntilLandslide && cutterItemObject != null)
        {
            cutterItemObject.SetActive(false);
        }

        KarthuliaStoryStep effectiveStep = startStoryStep;
#if !UNITY_EDITOR
        if (!allowStepOverrideInBuild && effectiveStep != KarthuliaStoryStep.Auto_SesuaiPosisiPlayer)
        {
            effectiveStep = KarthuliaStoryStep.Step1_Hutan_Prolog;
        }
#endif

        if (effectiveStep != KarthuliaStoryStep.Auto_SesuaiPosisiPlayer)
        {
            StartCoroutine(ApplyStoryStepRoutine(effectiveStep));
            return;
        }

        bool startInHutan = playerTransform == null || playerTransform.position.x < 250f;
        currentStoryStep = startInHutan ? KarthuliaStoryStep.Step1_Hutan_Prolog : KarthuliaStoryStep.Step2_Desa_BertemuPetani;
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
        else
        {
            // Safety grounding: pastikan Player berdiri tepat di atas permukaan Terrain_Desa agar tidak jatuh
            GroundPlayerToTerrain(terrainDesa);

            // Jika langsung mulai testing di Desa, tampilkan objektif awal Desa agar alur Bagian 2 mudah dicek
            ShowObjective("[!] " + missionObjective2);
        }
    }

    /// <summary>
    /// Memindahkan game langsung ke Step cerita tertentu lengkap dengan posisi, siang/malam,
    /// NPC, alat/item (senter/lentera), GlobalStoryFlags, dan objektif misi yang dibutuhkan.
    /// Bisa dipanggil dari Inspector (startStoryStep), Save/Load Checkpoint, atau UnityEvent.
    /// </summary>
    public void JumpToStoryStep(KarthuliaStoryStep step)
    {
        if (step == KarthuliaStoryStep.Auto_SesuaiPosisiPlayer)
            step = KarthuliaStoryStep.Step1_Hutan_Prolog;
        StartCoroutine(ApplyStoryStepRoutine(step));
    }

    private IEnumerator ApplyStoryStepRoutine(KarthuliaStoryStep step)
    {
        currentStoryStep = step;

        // Tunggu 1 frame agar Awake/Start dari GameControll, Inventory, dan UI sudah siap
        yield return null;

        // Reset flag dasar terlebih dahulu lalu aktifkan sesuai prasyarat step
        GlobalStoryFlags.SetFlag(GlobalStoryFlags.HasTalkedToVillageFarmer, false);
        GlobalStoryFlags.SetFlag(GlobalStoryFlags.HasTalkedToVillageHead, false);
        GlobalStoryFlags.SetFlag("HasFinishedVillageDinner", false);
        GlobalStoryFlags.SetFlag("HasVillageNightLantern", false);
        GlobalStoryFlags.SetFlag("HasFoundDroppedHT", false);

        if (step == KarthuliaStoryStep.Step1_Hutan_Prolog)
        {
            SetZoneActive(true);

            // Jika posisi Player masih di Desa, kembalikan ke tenda/api unggun awal di Hutan
            if (playerTransform != null && playerTransform.position.x >= 250f)
            {
                Vector3 forestPos = shelterObject != null
                    ? shelterObject.transform.position + new Vector3(0f, 0f, -2.2f)
                    : (campfireObject != null
                        ? campfireObject.transform.position + new Vector3(2.8f, 0f, -1.8f)
                        : new Vector3(59.1f, 1.0f, 6.95f));
                Vector3 lookTarget = campfireObject != null ? campfireObject.transform.position : forestPos + Vector3.forward;
                TeleportPlayerSafely(forestPos, lookTarget, terrainHutan);
            }

            if (enableCliffChildGhostScare && !hasTriggeredCliff)
            {
                GameObject initialGhostGirl = FindGameObjectIncludingInactive("Ghost girl");
                if (initialGhostGirl != null) initialGhostGirl.SetActive(false);
            }

            StartCoroutine(PlayPrologueSequence());
            yield break;
        }

        // Untuk Step 1B ke atas: lewati StartCutscenePrint awal agar langsung bisa main/test di step tujuan
        if (autoSkipOpeningPrintOnLaterSteps)
        {
            SkipOpeningCutsceneForCheckpoint();
        }

        if (step == KarthuliaStoryStep.Step1B_Hutan_BukaPagarRantai)
        {
            SetZoneActive(true);

            // Sembunyikan Ghost girl agar jumpscare bibir jurang tetap berjalan normal saat Player sampai di tebing
            if (enableCliffChildGhostScare && !hasTriggeredCliff)
            {
                GameObject initialGhostGirl = FindGameObjectIncludingInactive("Ghost girl");
                if (initialGhostGirl != null) initialGhostGirl.SetActive(false);
            }

            // Tandai event hutan sebelum pagar besi sudah selesai (sudah dapat senter, sudah longsor Pak Bayu, sudah dapat gunting cutter)
            hasPickedUpFlashlight = true;
            hasTriggeredPakBayuAppearance = true;
            hasPakBayuSpawned = true;
            hasTriggeredPartnerLandslide = true;

            if (pakBayuAppearanceTrigger != null) pakBayuAppearanceTrigger.gameObject.SetActive(false);
            if (partnerShiftNpc != null) partnerShiftNpc.gameObject.SetActive(false);
            if (landslideBlockerObject != null) landslideBlockerObject.SetActive(true);

            // Berikan Senter (ID 6) & aktifkan lampu tangan + fill light semak
            if (flashlightItemObject != null) flashlightItemObject.SetActive(false);
            ActivateHandLanternFromInventory(addToInventory: true);

            // Berikan Gunting Cutter (ID 4) ke Inventory & sembunyikan pickup di tanah
            if (cutterItemObject == null) cutterItemObject = FindGameObjectIncludingInactive("Item_Cutter_Kemah");
            if (cutterItemObject != null)
            {
                GrantStoryItemToInventory(cutterItemObject);
            }
            else if (GameControll.Instance != null && GameControll.Instance.inventory != null)
            {
                GameControll.Instance.inventory.AddItem(4, 1);
            }

            // Cari pagar besi / gembok rantai (InteractObject dengan m_itemToInteractId == 4) & teleport Player tepat di depannya
            InteractObject gateLock = null;
            InteractObject[] allInteractables = FindObjectsByType<InteractObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < allInteractables.Length; i++)
            {
                if (allInteractables[i] != null && allInteractables[i].m_itemToInteractId == 4)
                {
                    gateLock = allInteractables[i];
                    break;
                }
            }

            if (gateLock != null)
            {
                Vector3 gatePos = gateLock.transform.position;
                Vector3 campRef = campfireObject != null ? campfireObject.transform.position : new Vector3(56.31f, gatePos.y, 8.75f);
                Vector3 toCamp = campRef - gatePos;
                toCamp.y = 0f;
                if (toCamp.sqrMagnitude < 0.01f) toCamp = -gateLock.transform.forward;
                Vector3 spawnPos = gatePos + toCamp.normalized * 2.6f;
                TeleportPlayerSafely(spawnPos, gatePos, terrainHutan);
            }

            SetPlayerMovementActive(true);
            ShowObjective("[!] " + missionObjectiveCutGate);
            yield break;
        }

        // Prasyarat umum semua step di Desa: sudah melewati prolog hutan & senter ikut hilang saat jatuh dari tebing
        hasTriggeredStorm = true;
        hasTriggeredCliff = true;
        hasPickedUpFlashlight = true;
        RemoveFlashlightAfterCliffFall();

        GameObject headHouse = FindKepalaDesaHouse();

        switch (step)
        {
            case KarthuliaStoryStep.Step2_Desa_BertemuPetani:
            {
                SetZoneActive(false);
                SetNightItemsActive(false, false);

                GameObject farmerObj = villageStoryNPC != null
                    ? villageStoryNPC.gameObject
                    : FindGameObjectIncludingInactive("NPC_Interactive_Character_petani");
                if (farmerObj != null)
                {
                    Vector3 spawnPos = farmerObj.transform.position + farmerObj.transform.forward * 3.0f;
                    TeleportPlayerSafely(spawnPos, farmerObj.transform.position, terrainDesa);
                }
                else if (villageSpawnPoint != null)
                {
                    TeleportPlayerSafely(villageSpawnPoint.position, villageSpawnPoint.position + villageSpawnPoint.forward, terrainDesa);
                }

                SetPlayerMovementActive(true);
                ShowObjective("[!] " + missionObjective2);
                break;
            }

            case KarthuliaStoryStep.Step3_Desa_RumahKepalaDesa_Siang:
            {
                SetZoneActive(false);
                SetNightItemsActive(false, false);

                hasTalkedToVillageNPC = true;
                GlobalStoryFlags.SetFlag(GlobalStoryFlags.HasTalkedToVillageFarmer, true);

                if (villageHeadNPC != null)
                {
                    Vector3 headPos = villageHeadNPC.transform.position;
                    Vector3 spawnPos = headPos + villageHeadNPC.transform.forward * 2.8f;
                    TeleportPlayerSafely(spawnPos, headPos, terrainDesa);
                }
                else if (headHouse != null)
                {
                    Vector3 frontWorld = headHouse.transform.TransformPoint(new Vector3(-5.0f, 0.2f, -10.5f));
                    Vector3 doorWorld = headHouse.transform.TransformPoint(new Vector3(-5.0f, 0.6f, -7.25f));
                    TeleportPlayerSafely(frontWorld, doorWorld, terrainDesa);
                }

                SetPlayerMovementActive(true);
                ShowObjective("[!] " + missionObjectiveTalkVillageHead);
                break;
            }

            case KarthuliaStoryStep.Step4_Desa_Malam_DialogKepalaDesa:
            {
                SetZoneActive(false);
                SetNightItemsActive(false, false);

                hasTalkedToVillageNPC = true;
                hasTalkedToVillageHead = true;
                hasFinishedVillageDinner = true;
                GlobalStoryFlags.SetFlag(GlobalStoryFlags.HasTalkedToVillageFarmer, true);
                GlobalStoryFlags.SetFlag(GlobalStoryFlags.HasTalkedToVillageHead, true);
                GlobalStoryFlags.SetFlag("HasFinishedVillageDinner", true);

                ApplyNightVillageLightingRuntime();
                HideAllVillageNPCsForNight();

                if (headHouse != null)
                {
                    Transform houseTr = headHouse.transform;
                    Vector3 playerInside = houseTr.TransformPoint(new Vector3(-5.0f, 0.60f, -4.0f));
                    Vector3 headInside = houseTr.TransformPoint(new Vector3(-5.0f, 0.60f, -1.4f));
                    TeleportPlayerSafely(playerInside, headInside, null);

                    if (villageHeadNPC != null)
                    {
                        UnityEngine.AI.NavMeshAgent nav = villageHeadNPC.GetComponent<UnityEngine.AI.NavMeshAgent>();
                        if (nav != null && nav.enabled) nav.enabled = false;
                        villageHeadNPC.skipSnapToGround = true;
                        villageHeadNPC.stayInPlace = true;
                        villageHeadNPC.transform.position = headInside;
                        Vector3 lookP = playerInside - headInside;
                        lookP.y = 0f;
                        if (lookP.sqrMagnitude > 0.001f)
                            villageHeadNPC.transform.rotation = Quaternion.LookRotation(lookP.normalized, Vector3.up);
                    }
                }

                if (villageHeadNPC != null)
                {
                    villageHeadNPC.onDialogueEnd.RemoveListener(OnVillageHeadDialogueCompleted);
                    villageHeadNPC.onDialogueEnd.RemoveListener(OnVillageHeadNightDialogueCompleted);
                    villageHeadNPC.onDialogueEnd.AddListener(OnVillageHeadNightDialogueCompleted);
                    yield return new WaitForSeconds(0.25f);
                    villageHeadNPC.TriggerDialogue();
                }
                else
                {
                    OnVillageHeadNightDialogueCompleted();
                }
                break;
            }

            case KarthuliaStoryStep.Step5_Desa_Malam_CariLentera:
            {
                SetZoneActive(false);

                hasTalkedToVillageNPC = true;
                hasTalkedToVillageHead = true;
                hasFinishedVillageDinner = true;
                hasCompletedVillageHeadNightDialogue = true;
                GlobalStoryFlags.SetFlag(GlobalStoryFlags.HasTalkedToVillageFarmer, true);
                GlobalStoryFlags.SetFlag(GlobalStoryFlags.HasTalkedToVillageHead, true);
                GlobalStoryFlags.SetFlag("HasFinishedVillageDinner", true);

                ApplyNightVillageLightingRuntime();
                HideAllVillageNPCsForNight();

                if (headHouse != null)
                {
                    Transform houseTr = headHouse.transform;
                    Vector3 playerInside = houseTr.TransformPoint(new Vector3(-5.0f, 0.60f, -4.0f));
                    Vector3 frontDoor = houseTr.TransformPoint(new Vector3(-5.0f, 0.60f, -7.25f));
                    TeleportPlayerSafely(playerInside, frontDoor, null);

                    // Pak Kepala Desa sudah berada di dalam Kamar 2 & pintu terkunci
                    PlaceVillageHeadInsideLockedBedroom(houseTr);
                }

                SetPlayerMovementActive(true);
                StartCoroutine(WaitForNightLanternAndHTRoutine());
                break;
            }

            case KarthuliaStoryStep.Step6_Desa_Malam_BawaLentera_CariHT:
            {
                SetZoneActive(false);

                hasTalkedToVillageNPC = true;
                hasTalkedToVillageHead = true;
                hasFinishedVillageDinner = true;
                hasCompletedVillageHeadNightDialogue = true;
                hasPickedUpVillageLantern = true;
                GlobalStoryFlags.SetFlag(GlobalStoryFlags.HasTalkedToVillageFarmer, true);
                GlobalStoryFlags.SetFlag(GlobalStoryFlags.HasTalkedToVillageHead, true);
                GlobalStoryFlags.SetFlag("HasFinishedVillageDinner", true);
                GlobalStoryFlags.SetFlag("HasVillageNightLantern", true);

                ApplyNightVillageLightingRuntime();
                HideAllVillageNPCsForNight();

                if (headHouse != null)
                {
                    Transform houseTr = headHouse.transform;
                    PlaceVillageHeadInsideLockedBedroom(houseTr);

                    Vector3 outsidePos = houseTr.TransformPoint(new Vector3(-5.0f, 0.2f, -10.5f));
                    Vector3 lookDir = villageSpawnPoint != null
                        ? villageSpawnPoint.position
                        : houseTr.TransformPoint(new Vector3(-5.0f, 0.2f, -18.0f));
                    TeleportPlayerSafely(outsidePos, lookDir, terrainDesa);
                }

                // Pasang lentera tangan (itemID = 6, sama seperti Gua_Jepang) & sembunyikan pickup lentera
                ActivateHandLanternFromInventory(addToInventory: true);
                SetNightItemsActive(false, true);

                SetPlayerMovementActive(true);
                StartCoroutine(WaitForNightLanternAndHTRoutine());
                break;
            }
        }
    }

    private void SkipOpeningCutsceneForCheckpoint()
    {
        if (GameControll.Instance != null && !GameControll.IsGameStarted)
        {
            GameControll.Instance.SkipCutscene();
        }
        GameObject startCutscene = FindGameObjectIncludingInactive("StartCutscenePrint");
        if (startCutscene != null && startCutscene.activeSelf)
        {
            startCutscene.SetActive(false);
        }
        if (fadeBlackPanel != null)
        {
            fadeBlackPanel.alpha = 0f;
            fadeBlackPanel.gameObject.SetActive(false);
        }
    }

    private void RemoveFlashlightAfterCliffFall()
    {
        if (flashlightItemObject == null)
        {
            flashlightItemObject = FindGameObjectIncludingInactive("Flashlight Item");
        }

        if (GameControll.Instance != null && GameControll.Instance.inventory != null)
        {
            // Hapus item ID 6 (senter/lentera) dari inventory & matikan m_handLantern di tangan Player tanpa memicu tip "Gunakan Senter"
            GameControll.Instance.inventory.RemoveItem(6, 99, showTip: false);
            if (GameControll.Instance.inventory.m_handLantern != null)
            {
                GameControll.Instance.inventory.m_handLantern.SetActive(false);
            }
        }

        if (flashlightItemObject != null)
        {
            Item itemComp = flashlightItemObject.GetComponent<Item>();
            if (itemComp != null && itemComp.itemID != 6 && GameControll.Instance != null && GameControll.Instance.inventory != null)
            {
                GameControll.Instance.inventory.RemoveItem(itemComp.itemID, 99, showTip: false);
            }
            flashlightItemObject.SetActive(false);
        }

        // Matikan lampu senter pada Player/Camera jika sebelumnya menyala
        Transform root = playerTransform != null ? playerTransform : (playerCamera != null ? playerCamera.transform : null);
        if (root != null)
        {
            Light[] playerLights = root.GetComponentsInChildren<Light>(true);
            for (int i = 0; i < playerLights.Length; i++)
            {
                Light l = playerLights[i];
                if (l == null) continue;
                if (l.type == LightType.Spot || l.gameObject.name.IndexOf("Flashlight", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    l.enabled = false;
                }
            }
        }
    }

    private void ActivateHandLanternFromInventory(bool addToInventory)
    {
        if (GameControll.Instance != null && GameControll.Instance.inventory != null)
        {
            if (addToInventory)
            {
                GameControll.Instance.inventory.AddItem(6, 1);
            }
            if (GameControll.Instance.inventory.m_handLantern != null)
            {
                GameControll.Instance.inventory.m_handLantern.SetActive(true);
                EnsureHandLanternFoliageFillLight();
                Light[] lanternLights = GameControll.Instance.inventory.m_handLantern.GetComponentsInChildren<Light>(true);
                for (int i = 0; i < lanternLights.Length; i++)
                {
                    Light ll = lanternLights[i];
                    if (ll == null) continue;
                    ll.gameObject.SetActive(true);
                    ll.enabled = true;
                    ll.shadows = LightShadows.None;
                    if (ll.gameObject.name == "HandLantern_FoliageFillLight")
                    {
                        ll.renderMode = LightRenderMode.ForceVertex;
                        ll.intensity = 3.2f;
                        ll.range = 14f;
                    }
                    else
                    {
                        // ForcePixel wajib agar lentera tangan tidak kalah prioritas oleh lampu tiang desa (sama seperti senter di Terrain Hutan!)
                        ll.renderMode = LightRenderMode.ForcePixel;
                        if (ll.intensity < 2.5f) ll.intensity = 2.5f;
                        if (ll.range < 30f) ll.range = 30f;
                    }
                }
            }
        }
    }

    /// <summary>
    /// Menambahkan 1 PointLight ringan sebagai child di dalam m_handLantern (ikut nyala/mati bersama senter/lentera).
    /// Di Unity Built-in RP, Terrain Detail Mesh (Detail_Bush01/02/dll) menerima PointLight dengan baik tetapi
    /// mengabaikan SpotLight ForcePixel sehingga semak jadi hitam di luar jangkauan api unggun.
    /// </summary>
    private void EnsureHandLanternFoliageFillLight()
    {
        if (GameControll.Instance == null || GameControll.Instance.inventory == null || GameControll.Instance.inventory.m_handLantern == null)
            return;

        Transform handTr = GameControll.Instance.inventory.m_handLantern.transform;
        Transform existing = handTr.Find("HandLantern_FoliageFillLight");
        Light fillLight = existing != null ? existing.GetComponent<Light>() : null;
        if (fillLight == null)
        {
            GameObject fillObj = new GameObject("HandLantern_FoliageFillLight");
            fillObj.transform.SetParent(handTr, false);
            // Posisi sedikit di depan kamera/senter agar tepat menerangi semak di jalur sorotan senter
            fillObj.transform.localPosition = new Vector3(0f, 0.1f, 2.6f);
            fillLight = fillObj.AddComponent<Light>();
        }

        fillLight.type = LightType.Point;
        fillLight.color = new Color(1.0f, 0.96f, 0.88f, 1f);
        fillLight.intensity = 3.2f;
        fillLight.range = 14f;
        fillLight.shadows = LightShadows.None;
        // WAJIB ForceVertex (sama persis seperti 'Latern Point Light' m_RenderMode: 2) agar VertexLit Terrain Detail (Detail_Bush01/02) tersorot jelas!
        fillLight.renderMode = LightRenderMode.ForceVertex;
        fillLight.enabled = true;
    }

    private void GrantStoryItemToInventory(GameObject itemObj)
    {
        if (itemObj == null) return;
        Item itemComp = itemObj.GetComponent<Item>();
        if (itemComp != null && GameControll.Instance != null && GameControll.Instance.inventory != null)
        {
            GameControll.Instance.inventory.AddItem(itemComp.itemID, Mathf.Max(1, itemComp.itemCount));
        }
        itemObj.SetActive(false);
    }

    private void SetNightItemsActive(bool lanternActive, bool htActive)
    {
        if (villageNightLanternObject == null)
            villageNightLanternObject = FindGameObjectIncludingInactive("Item_Lentera_Malam_Desa");
        if (villageDroppedHTObject == null)
            villageDroppedHTObject = FindGameObjectIncludingInactive("Item_HT_Terjatuh_Desa");

        if (villageNightLanternObject != null)
            villageNightLanternObject.SetActive(lanternActive);
        if (villageDroppedHTObject != null)
            villageDroppedHTObject.SetActive(htActive);
    }

    private void PlaceVillageHeadInsideLockedBedroom(Transform houseTr)
    {
        if (houseTr == null) return;

        if (villageHeadNPC != null)
        {
            UnityEngine.AI.NavMeshAgent nav = villageHeadNPC.GetComponent<UnityEngine.AI.NavMeshAgent>();
            if (nav != null && nav.enabled) nav.enabled = false;
            villageHeadNPC.skipSnapToGround = true;
            villageHeadNPC.stayInPlace = true;
            villageHeadNPC.transform.position = houseTr.TransformPoint(new Vector3(-3.75f, 0.60f, 3.60f));
        }

        Transform door2Tr = FindDeepChild(houseTr, "Pintu_Kamar_2");
        if (door2Tr != null)
        {
            AutomaticDoor room2Door = door2Tr.GetComponentInChildren<AutomaticDoor>(true);
            if (room2Door != null)
            {
                room2Door.m_locked = true;
                room2Door.m_jamned = true;
                room2Door.m_keyId = -1;
                if (room2Door.m_triggersParent != null)
                    room2Door.m_triggersParent.SetActive(false);
            }
        }
    }

    private void GroundPlayerToTerrain(GameObject terrainObj)
    {
        if (playerTransform == null || terrainObj == null) return;
        Terrain t = terrainObj.GetComponent<Terrain>();
        if (t == null) return;

        float groundY = t.SampleHeight(playerTransform.position) + t.transform.position.y;
        CharacterController cc = playerTransform.GetComponent<CharacterController>();
        float footOffset = cc != null ? Mathf.Max(0f, (cc.height * 0.5f) - cc.center.y) : 1.0f;
        float minSafeY = groundY + footOffset + 0.15f;
        if (playerTransform.position.y < minSafeY || playerTransform.position.y > groundY + 6f)
        {
            if (cc != null) cc.enabled = false;
            Vector3 p = playerTransform.position;
            p.y = minSafeY;
            playerTransform.position = p;
            Physics.SyncTransforms();
            if (cc != null) cc.enabled = true;
        }
    }

    private void TeleportPlayerSafely(Vector3 targetWorldPos, Vector3 lookAtWorldPos, GameObject groundTerrainObj)
    {
        if (playerTransform == null) return;

        CharacterController cc = playerTransform.GetComponent<CharacterController>();
        float footOffset = cc != null ? Mathf.Max(0f, (cc.height * 0.5f) - cc.center.y) : 1.0f;

        Vector3 finalPos = targetWorldPos;
        if (groundTerrainObj != null)
        {
            Terrain t = groundTerrainObj.GetComponent<Terrain>();
            if (t != null)
            {
                finalPos.y = t.SampleHeight(finalPos) + t.transform.position.y + footOffset + 0.12f;
            }
        }
        else
        {
            finalPos.y = targetWorldPos.y + footOffset + 0.08f;
        }

        if (cc != null) cc.enabled = false;
        playerTransform.position = finalPos;

        Vector3 lookDir = lookAtWorldPos - finalPos;
        lookDir.y = 0f;
        if (lookDir.sqrMagnitude > 0.001f)
        {
            playerTransform.rotation = Quaternion.LookRotation(lookDir.normalized, Vector3.up);
        }

        Physics.SyncTransforms();
        if (cc != null) cc.enabled = true;
    }

    /// <summary>
    /// BAGIAN 2 (Revisi Dunia Arwah):
    /// 1. Petani (NPC_Interactive_Character) -> Dialog kanonikal menyebut "Ratih" -> Mengantar Anwar ke rumah Pak Kepala Desa.
    /// 2. Pak Kepala Desa (di depan Rumah_Warga_Desa (1)) -> Perkenalan, foreshadowing "Pak Bayu akan selamat", menyuruh tidur.
    /// 3. Task Tidur (playable) -> Mimpi Buruk Ratih menangis di tengah kobaran api -> Bangun siap Bagian 3 (5 Barang Warga).
    /// </summary>
    private void EnsureVillageStoryDialogue()
    {
        if (!autoConfigureVillageNPCDialogue) return;

        // 1. Cari NPC Petani
        if (villageStoryNPC == null)
        {
            villageStoryNPC = ResolveFarmerNPC();
        }

        if (villageStoryNPC == null) return;

        // Konfigurasi Petani agar duduk santai di atas Gubuk_Sawah_Petani menunggu Anwar, lalu memakai sistem cutscene dialog
        villageStoryNPC.useCutsceneDialogueSystem = true;
        villageStoryNPC.disableDialogueModal = true;
        villageStoryNPC.stayInPlace = true;
        villageStoryNPC.skipSnapToGround = true;
        villageStoryNPC.lookAtPlayerWhileTalking = true;
        villageStoryNPC.sequenceMode = NPCWandererDialogue.DialogueSequence.Sequential;
        if (villageStoryNPC.playerTransform == null && playerTransform != null)
        {
            villageStoryNPC.playerTransform = playerTransform;
        }

        // Samakan tinggi Petani dengan Pak Bayu & pastikan Animator aktif,
        // TANPA mengubah posisi/rotasi Petani yang sudah diatur user di dalam gubuk!
        float pakBayuHeight = MeasurePakBayuHeight();
        ApplyVillageCharacterScaleAndAnimator(villageStoryNPC, pakBayuHeight, false);

        // Aktifkan animasi Sitting Idle pada Petani di posisinya saat ini
        ApplyFarmerSittingIdlePose();

        // Prioritaskan dialog yang diatur langsung di Inspector NPC_Interactive_Character_petani;
        // hanya gunakan farmerDialogues sebagai fallback jika Dialogues di NPC masih kosong.
        bool farmerHasInspectorDialogues = villageStoryNPC.dialogues != null && villageStoryNPC.dialogues.Count > 0;
        if (!farmerHasInspectorDialogues && farmerDialogues != null && farmerDialogues.Count > 0)
        {
            villageStoryNPC.dialogues = new List<NPCWandererDialogue.DialogueLine>(farmerDialogues);
        }

        villageStoryNPC.onDialogueEnd.RemoveListener(OnVillageNPCDialogueCompleted);
        villageStoryNPC.onDialogueEnd.AddListener(OnVillageNPCDialogueCompleted);

        // 2. Siapkan Pak Kepala Desa di depan Rumah_Warga_Desa (1) & Waypoints Petani -> Kepala Desa
        EnsureVillageHeadNPC(pakBayuHeight);
        EnsureFarmerEscortWaypoints();
    }

    private float MeasurePakBayuHeight()
    {
        GameObject bayuObj = FindGameObjectIncludingInactive("NPC_Pak_Bayu");
        if (bayuObj != null)
        {
            bool wasActive = bayuObj.activeSelf;
            if (!wasActive) bayuObj.SetActive(true);
            Renderer[] rends = bayuObj.GetComponentsInChildren<Renderer>(true);
            float h = 0f;
            if (rends.Length > 0)
            {
                Bounds b = rends[0].bounds;
                for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                h = b.size.y;
            }
            if (!wasActive) bayuObj.SetActive(false);
            if (h >= 1.2f && h <= 2.6f) return h;
        }
        return Mathf.Clamp(villageNPCFallbackHeight, 1.4f, 2.3f);
    }

    private void ApplyVillageCharacterScaleAndAnimator(NPCWandererDialogue npc, float targetHeight, bool groundToTerrain = true)
    {
        if (npc == null) return;

        // Pastikan SkinnedMeshRenderer & Animator siap seperti Pak Bayu
        Renderer[] rends = npc.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < rends.Length; i++)
        {
            if (rends[i] == null) continue;
            rends[i].shadowCastingMode = ShadowCastingMode.Off;
            rends[i].receiveShadows = false;
            if (rends[i] is SkinnedMeshRenderer smr)
            {
                smr.updateWhenOffscreen = true;
            }
        }

        Animator anim = npc.animator != null ? npc.animator : npc.GetComponentInChildren<Animator>(true);
        if (anim != null)
        {
            npc.animator = anim;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            anim.applyRootMotion = false;
            SetAnimatorBoolSafe(anim, "Sit", false);
        }

        // Ukur tinggi aktual NPC saat ini dan samakan persis dengan tinggi Pak Bayu
        if (rends.Length > 0)
        {
            bool wasActive = npc.gameObject.activeSelf;
            if (!wasActive) npc.gameObject.SetActive(true);

            Bounds combined = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) combined.Encapsulate(rends[i].bounds);

            if (combined.size.y > 0.1f && Mathf.Abs(combined.size.y - targetHeight) > 0.03f)
            {
                float ratio = targetHeight / combined.size.y;
                npc.transform.localScale *= ratio;
            }

            // Grounding kaki agar tetap pas di permukaan Terrain_Desa (kecuali NPC yang posisinya di-set manual di atas gubuk)
            if (groundToTerrain)
            {
                Terrain desaT = terrainDesa != null ? terrainDesa.GetComponent<Terrain>() : null;
                if (desaT != null)
                {
                    Vector3 p = npc.transform.position;
                    p.y = desaT.SampleHeight(p) + desaT.transform.position.y;
                    npc.transform.position = p;
                }
            }

            if (!wasActive) npc.gameObject.SetActive(false);
        }
    }

    private static void SetAnimatorBoolSafe(Animator anim, string paramName, bool value)
    {
        if (anim == null || string.IsNullOrEmpty(paramName)) return;
        AnimatorControllerParameter[] parameters = anim.parameters;
        for (int i = 0; i < parameters.Length; i++)
        {
            if (parameters[i].type == AnimatorControllerParameterType.Bool && parameters[i].name == paramName)
            {
                anim.SetBool(paramName, value);
                return;
            }
        }
    }

    private NPCWandererDialogue ResolveFarmerNPC()
    {
        if (villageStoryNPC != null) return villageStoryNPC;
        GameObject npcObj = FindGameObjectIncludingInactive("NPC_Interactive_Character_petani");
        if (npcObj == null) npcObj = FindGameObjectIncludingInactive("NPC_Interactive_Character");
        if (npcObj != null) return npcObj.GetComponent<NPCWandererDialogue>();

        NPCWandererDialogue[] allNpcs = FindObjectsByType<NPCWandererDialogue>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < allNpcs.Length; i++)
        {
            NPCWandererDialogue n = allNpcs[i];
            if (n == null) continue;
            string nm = n.name;
            if (nm.Contains("Pak_Bayu") || nm.Contains("Rekan_Shift") || nm.Contains("Kepala_Desa") || nm.StartsWith("NPC_Warga_"))
                continue;
            return n;
        }
        return null;
    }

    private void ApplyFarmerSittingIdlePose()
    {
        if (villageStoryNPC == null) villageStoryNPC = ResolveFarmerNPC();
        GameObject farmerObj = villageStoryNPC != null
            ? villageStoryNPC.gameObject
            : FindGameObjectIncludingInactive("NPC_Interactive_Character_petani");
        if (farmerObj == null) farmerObj = FindGameObjectIncludingInactive("NPC_Interactive_Character");
        if (farmerObj == null) return;

        // Pastikan NavMeshAgent & NPCWandererDialogue tidak menarik Petani kembali ke tanah
        UnityEngine.AI.NavMeshAgent navAgent = farmerObj.GetComponent<UnityEngine.AI.NavMeshAgent>();
        if (navAgent != null && navAgent.enabled)
        {
            navAgent.enabled = false;
        }
        if (villageStoryNPC != null)
        {
            villageStoryNPC.stayInPlace = true;
            villageStoryNPC.skipSnapToGround = true;
            villageStoryNPC.lookAtPlayerWhileTalking = true;
        }

        // Pertahankan posisi & rotasi Petani 100% sesuai yang diatur USER di Edit Mode (jangan teleport ke gubuk)
        Animator farmerAnim = (villageStoryNPC != null && villageStoryNPC.animator != null)
            ? villageStoryNPC.animator
            : farmerObj.GetComponentInChildren<Animator>(true);
        if (farmerAnim != null)
        {
            farmerAnim.enabled = true;
            farmerAnim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            farmerAnim.applyRootMotion = false;
            SetAnimatorBoolSafe(farmerAnim, "Walk", false);
            SetAnimatorBoolSafe(farmerAnim, "Sit", true);
            if (farmerObj.activeInHierarchy)
            {
                farmerAnim.Play("SittingIdle", 0, 0f);
            }
        }
    }

    private Transform FindNearestGubukNear(Vector3 origin, float maxDistance)
    {
        Transform[] allTransforms = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Transform best = null;
        float bestDistSqr = maxDistance * maxDistance;
        for (int i = 0; i < allTransforms.Length; i++)
        {
            Transform t = allTransforms[i];
            if (t == null) continue;
            string n = t.name;
            if (string.IsNullOrEmpty(n)) continue;
            // Cocokkan objek induk gubuk (bukan child seperti Lentera_Gubuk)
            if (n.IndexOf("Gubuk", System.StringComparison.OrdinalIgnoreCase) >= 0
                && n.IndexOf("Lentera", System.StringComparison.OrdinalIgnoreCase) < 0)
            {
                Vector3 d = t.position - origin;
                d.y = 0f;
                float sqr = d.sqrMagnitude;
                if (sqr < bestDistSqr)
                {
                    bestDistSqr = sqr;
                    best = t;
                }
            }
        }
        return best;
    }

    private static Transform FindDeepChild(Transform parent, string childName)
    {
        if (parent == null) return null;
        Transform direct = parent.Find(childName);
        if (direct != null) return direct;
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform found = FindDeepChild(parent.GetChild(i), childName);
            if (found != null) return found;
        }
        return null;
    }

    private void EnsureFarmerEscortWaypoints()
    {
        if (farmerEscortWaypoints != null && farmerEscortWaypoints.Count > 0)
        {
            // Bersihkan slot null jika ada
            farmerEscortWaypoints.RemoveAll(t => t == null);
            if (farmerEscortWaypoints.Count > 0) return;
        }

        GameObject existingRoot = FindGameObjectIncludingInactive("Waypoints_Petani_Ke_KepalaDesa");
        if (existingRoot != null && existingRoot.transform.childCount > 0)
        {
            farmerEscortWaypoints = new List<Transform>();
            for (int i = 0; i < existingRoot.transform.childCount; i++)
            {
                farmerEscortWaypoints.Add(existingRoot.transform.GetChild(i));
            }
            return;
        }

        GameObject farmerObj = villageStoryNPC != null ? villageStoryNPC.gameObject : FindGameObjectIncludingInactive("NPC_Interactive_Character");
        GameObject headObj = villageHeadNPC != null ? villageHeadNPC.gameObject : FindGameObjectIncludingInactive("NPC_Pak_Kepala_Desa");
        GameObject headHouse = FindGameObjectIncludingInactive("Rumah_Warga_Desa (1)");
        if (headHouse == null) headHouse = FindGameObjectIncludingInactive("Rumah_Warga_Desa");

        if (farmerObj == null && headObj == null && headHouse == null) return;

        GameObject root = existingRoot != null ? existingRoot : new GameObject("Waypoints_Petani_Ke_KepalaDesa");
        root.transform.SetParent(transform, true);
        if (!cachedDesaObjects.Contains(root)) cachedDesaObjects.Add(root);

        Vector3 startP = farmerObj != null ? farmerObj.transform.position : new Vector3(397f, 6.5f, 72f);
        Vector3 endP = headObj != null
            ? headObj.transform.position + headObj.transform.right * 1.6f + headObj.transform.forward * 1.2f
            : (headHouse != null ? headHouse.transform.position + new Vector3(1.8f, 0f, -6.0f) : startP + new Vector3(-8f, 0f, 8f));
        Terrain desaT = terrainDesa != null ? terrainDesa.GetComponent<Terrain>() : null;

        farmerEscortWaypoints = new List<Transform>();
        int wpCount = Mathf.Max(2, defaultPartnerWaypointCount);
        for (int i = 1; i <= wpCount; i++)
        {
            float t = (float)i / wpCount;
            Vector3 wpPos = Vector3.Lerp(startP, endP, t);
            if (desaT != null) wpPos.y = desaT.SampleHeight(wpPos) + desaT.transform.position.y;
            GameObject wpObj = new GameObject("WP_Petani_" + i);
            wpObj.transform.SetParent(root.transform, false);
            wpObj.transform.position = wpPos;
            farmerEscortWaypoints.Add(wpObj.transform);
        }
    }

    /// <summary>
    /// Mendeteksi tinggi permukaan pijakan tertinggi di posisi NPC:
    /// menggabungkan Terrain.SampleHeight dengan Raycast ke lantai/jembatan/ramp di atas tanah
    /// agar Petani berjalan naik di atas papan jembatan (tidak turun menembus ke dasar sungai).
    /// </summary>
    private static float SampleWalkableSurfaceY(Vector3 pos, Terrain activeTerrain, Transform selfRoot, float fallbackY)
    {
        float bestY = activeTerrain != null
            ? activeTerrain.SampleHeight(pos) + activeTerrain.transform.position.y
            : fallbackY;

        // Mulai raycast dari setinggi pinggang (+1.15m) agar TIDAK pernah menabrak atap gubuk/gapura di atas kepala
        float maxStepUpY = pos.y + 0.85f;
        Vector3 rayOrigin = new Vector3(pos.x, pos.y + 1.15f, pos.z);
        RaycastHit[] hits = Physics.RaycastAll(rayOrigin, Vector3.down, 4.5f, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < hits.Length; i++)
        {
            Collider col = hits[i].collider;
            if (col == null) continue;
            if (selfRoot != null && (col.transform == selfRoot || col.transform.IsChildOf(selfRoot))) continue;
            if (col.CompareTag("Player")) continue;
            if (hits[i].normal.y < 0.55f) continue; // Abaikan dinding/pegangan vertikal, ambil lantai & ramp
            if (hits[i].point.y > maxStepUpY) continue; // Abaikan atap/overhang di atas kepala agar NPC tidak meloncat

            if (hits[i].point.y > bestY)
            {
                bestY = hits[i].point.y;
            }
        }

        return bestY;
    }

#if UNITY_EDITOR
    private bool editorFarmerWpQueued = false;

    [UnityEditor.InitializeOnLoadMethod]
    private static void AutoEnsureVillageNPCsOnEditorLoad()
    {
        UnityEditor.EditorApplication.delayCall += () =>
        {
            if (Application.isPlaying) return;
            KarhutlaStoryPrologue[] instances = FindObjectsByType<KarhutlaStoryPrologue>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < instances.Length; i++)
            {
                if (instances[i] != null && instances[i].gameObject.scene.IsValid() && instances[i].gameObject.scene.isLoaded)
                {
                    instances[i].EnsureAllVillageNPCsInEditor();
                }
            }
        };
    }

    private void OnValidate()
    {
        if (Application.isPlaying)
        {
            if (isVillageNightActive)
            {
                ApplyNightVillageLightingRuntime();
                return;
            }

            bool isDesaActive = (terrainDesa != null && terrainDesa.activeInHierarchy)
                || (KarthuliaAtmosphereController.Instance != null
                    && KarthuliaAtmosphereController.Instance.currentMode == KarthuliaAtmosphereController.AtmosphereMode.Day_Desa);
            if (isDesaActive)
            {
                RenderSettings.fog = enableDesaPeatFog;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = hasSetupPart3Village ? desaClimaxFogColor : desaPeatFogColor;
                RenderSettings.fogDensity = enableDesaPeatFog
                    ? (hasSetupPart3Village ? desaClimaxFogDensity : desaPeatFogDensity)
                    : 0f;

                if (RenderSettings.skybox != null)
                {
                    ApplyDesaSkyboxHazeParams(RenderSettings.skybox, hasSetupPart3Village);
                }

                if (KarthuliaAtmosphereController.Instance != null)
                {
                    KarthuliaAtmosphereController.Instance.enableDayPeatFog = enableDesaPeatFog;
                    KarthuliaAtmosphereController.Instance.dayFogColor = desaPeatFogColor;
                    KarthuliaAtmosphereController.Instance.dayFogDensity = desaPeatFogDensity;
                    KarthuliaAtmosphereController.Instance.climaxDayFogColor = desaClimaxFogColor;
                    KarthuliaAtmosphereController.Instance.climaxDayFogDensity = desaClimaxFogDensity;
                    KarthuliaAtmosphereController.Instance.daySkyboxExposure = desaSkyboxExposure;
                    KarthuliaAtmosphereController.Instance.dayAtmosphereThickness = desaAtmosphereThickness;
                }
            }
            else
            {
                // Live preview kabut malam Hutan saat Play Mode
                RenderSettings.fog = enableHutanNightFog;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = hutanNightFogColor;
                RenderSettings.fogDensity = enableHutanNightFog ? hutanNightFogDensity : 0f;
            }
            return;
        }

        if (editorFarmerWpQueued) return;
        if (!gameObject.scene.IsValid() || !gameObject.scene.isLoaded) return;

        editorFarmerWpQueued = true;
        UnityEditor.EditorApplication.delayCall += () =>
        {
            editorFarmerWpQueued = false;
            if (this == null || Application.isPlaying) return;
            if (!gameObject.scene.IsValid() || !gameObject.scene.isLoaded) return;
            EnsureAllVillageNPCsInEditor();
        };
    }

    public void EnsureAllVillageNPCsInEditor()
    {
        if (Application.isPlaying) return;
        bool changed = false;

        if (villageStoryNPC == null)
        {
            villageStoryNPC = ResolveFarmerNPC();
            if (villageStoryNPC != null)
            {
                changed = true;
            }
        }

        if (terrainDesa == null)
        {
            terrainDesa = FindGameObjectIncludingInactive("Terrain_Desa");
        }

        float targetHeight = MeasurePakBayuHeight();

        // 1. Pastikan NPC_Pak_Kepala_Desa muncul di Edit Mode (model Character_32)
        if (villageHeadNPC == null && FindGameObjectIncludingInactive("NPC_Pak_Kepala_Desa") == null)
        {
            EnsureVillageHeadNPC(targetHeight);
            changed = true;
        }
        else if (villageHeadNPC == null)
        {
            GameObject existingHead = FindGameObjectIncludingInactive("NPC_Pak_Kepala_Desa");
            if (existingHead != null)
            {
                villageHeadNPC = existingHead.GetComponent<NPCWandererDialogue>();
                changed = true;
            }
        }

        // 2. Pastikan 4 NPC Warga Desa (Ibu Siti, Pak Darma, Budi, Mbah Karto) muncul di Edit Mode
        GameObject rumahUtama = FindGameObjectIncludingInactive("Rumah_Warga_Desa");
        Vector3 villageCenter = rumahUtama != null ? rumahUtama.transform.position : new Vector3(400f, 6.3f, 85f);
        Terrain desaT = terrainDesa != null ? terrainDesa.GetComponent<Terrain>() : null;
        Transform charsParent = villageStoryNPC != null ? villageStoryNPC.transform.parent : null;

        var questSpecs = new (string name, Vector3 offset, string fbxPath)[]
        {
            ("NPC_Warga_IbuSiti",   new Vector3(6.5f, 0f, -10.0f), "Assets/CUSTOM/Character Global/Characters_PSX_Library/Models/Female/Character_Female_01.fbx"),
            ("NPC_Warga_PakDarma",  new Vector3(-16.0f, 0f, -6.0f), "Assets/CUSTOM/Character Global/Characters_PSX_Library/Models/Male/Character_06.fbx"),
            ("NPC_Warga_Budi",      new Vector3(13.0f, 0f, 4.0f),   "Assets/CUSTOM/Character Global/Characters_PSX_Library/Models/Male/Character_10.fbx"),
            ("NPC_Warga_MbahKarto", new Vector3(-9.0f, 0f, 12.0f),  "Assets/CUSTOM/Character Global/Characters_PSX_Library/Models/Male/Character_30.fbx"),
        };

        for (int i = 0; i < questSpecs.Length; i++)
        {
            var spec = questSpecs[i];
            if (FindGameObjectIncludingInactive(spec.name) != null) continue;
            if (villageStoryNPC == null) continue;

            Vector3 pos = villageCenter + spec.offset;
            if (desaT != null) pos.y = desaT.SampleHeight(pos) + desaT.transform.position.y;

            GameObject npcObj = Instantiate(villageStoryNPC.gameObject, pos, Quaternion.Euler(0f, 180f, 0f), charsParent);
            npcObj.name = spec.name;
            npcObj.SetActive(true);

            NPCWandererDialogue npcComp = npcObj.GetComponent<NPCWandererDialogue>();
            GameObject modelPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(spec.fbxPath);
            if (modelPrefab != null)
            {
                RuntimeAnimatorController animCtrl = null;
                Animator existingAnim = npcObj.GetComponentInChildren<Animator>(true);
                if (existingAnim != null) animCtrl = existingAnim.runtimeAnimatorController;

                Vector3 oldScale = new Vector3(0.35363078f, 0.35363078f, 0.35363078f);
                for (int c = npcObj.transform.childCount - 1; c >= 0; c--)
                {
                    Transform child = npcObj.transform.GetChild(c);
                    if (child.GetComponentInChildren<SkinnedMeshRenderer>(true) != null || child.GetComponent<Animator>() != null)
                    {
                        oldScale = child.localScale;
                        DestroyImmediate(child.gameObject);
                    }
                }

                GameObject newModel = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(modelPrefab, npcObj.transform);
                if (newModel == null) newModel = Instantiate(modelPrefab, npcObj.transform);
                newModel.transform.localPosition = Vector3.zero;
                newModel.transform.localRotation = Quaternion.identity;
                newModel.transform.localScale = oldScale;

                Animator newAnim = newModel.GetComponentInChildren<Animator>(true);
                if (newAnim == null) newAnim = newModel.AddComponent<Animator>();
                if (animCtrl != null) newAnim.runtimeAnimatorController = animCtrl;
                newAnim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                newAnim.applyRootMotion = false;
                if (npcComp != null) npcComp.animator = newAnim;
            }

            if (npcComp != null)
            {
                ApplyVillageCharacterScaleAndAnimator(npcComp, targetHeight, true);
                npcComp.stayInPlace = true;
                npcComp.skipSnapToGround = false;
                npcComp.useCutsceneDialogueSystem = true;
                npcComp.disableDialogueModal = true;
                npcComp.enableTypingEffect = true;
                npcComp.lookAtPlayerWhileTalking = true;
            }
            changed = true;
        }

        // 3. Pastikan Waypoints Petani -> Kepala Desa muncul di Edit Mode
        if (farmerEscortWaypoints == null || farmerEscortWaypoints.Count == 0 || !farmerEscortWaypoints.TrueForAll(t => t != null))
        {
            EnsureFarmerEscortWaypoints();
            changed = true;
        }

        if (changed)
        {
            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
        }
    }
#endif

    private GameObject FindKepalaDesaHouse()
    {
        GameObject headHouse = FindGameObjectIncludingInactive("Rumah_Warga_Kepala_Desa");
        if (headHouse == null) headHouse = FindGameObjectIncludingInactive("Rumah_Warga_Desa (1)");
        if (headHouse == null) headHouse = FindGameObjectIncludingInactive("Rumah_Warga_Desa");
        return headHouse;
    }

    private Transform FindPlayerSleepBedInKepalaDesaHouse()
    {
        GameObject headHouse = FindKepalaDesaHouse();
        if (headHouse == null) return null;

        // Prioritas 1: Dipan di dalam kamar tidur yang tidak terkunci (Interior_Kamar_1/Dipan_Kayu)
        Transform kamar1 = FindDeepChild(headHouse.transform, "Interior_Kamar_1");
        if (kamar1 != null)
        {
            Transform dipan1 = FindDeepChild(kamar1, "Dipan_Kayu");
            if (dipan1 != null) return dipan1;
        }

        // Prioritas 2: Dipan_Kayu_Warga atau objek bernama Dipan di dalam Rumah_Warga_Kepala_Desa
        Transform direct = headHouse.transform.Find("Dipan_Kayu_Warga");
        if (direct != null) return direct;

        Transform[] children = headHouse.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < children.Length; i++)
        {
            if (children[i] != null && children[i].name.Contains("Dipan"))
                return children[i];
        }
        return null;
    }

    /// <summary>
    /// Mengubah Terrain_Desa menjadi suasana Malam Hari dengan lampu menyala di Rumah_Warga_Kepala_Desa
    /// dan di beberapa titik lentera/lampu di desa.
    /// </summary>
    public void ApplyNightVillageLightingRuntime()
    {
        isVillageNightActive = true;

        if (KarthuliaAtmosphereController.Instance != null)
        {
            KarthuliaAtmosphereController.Instance.SetStormFog(false, 0.1f);
        }

        // 1. Skybox Malam Hari (bisa diatur live via Inspector: nightVillageSkyboxExposure)
        if (cachedDaySkybox != null && cachedDaySkybox.HasProperty("_Exposure"))
        {
            cachedDaySkybox.SetFloat("_Exposure", nightVillageSkyboxExposure);
            if (cachedDaySkybox.HasProperty("_AtmosphereThickness"))
                cachedDaySkybox.SetFloat("_AtmosphereThickness", 0.78f);
            if (cachedDaySkybox.HasProperty("_SkyTint"))
                cachedDaySkybox.SetColor("_SkyTint", new Color(0.08f, 0.11f, 0.20f, 1f));
            if (cachedDaySkybox.HasProperty("_GroundColor"))
                cachedDaySkybox.SetColor("_GroundColor", new Color(0.04f, 0.05f, 0.08f, 1f));
            RenderSettings.skybox = cachedDaySkybox;
        }

        // 2. Ambient Malam (bisa diatur live via Inspector: nightVillageAmbientIntensity)
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.11f, 0.14f, 0.22f, 1f);
        RenderSettings.ambientEquatorColor = new Color(0.08f, 0.10f, 0.15f, 1f);
        RenderSettings.ambientGroundColor = new Color(0.04f, 0.05f, 0.07f, 1f);
        RenderSettings.ambientIntensity = nightVillageAmbientIntensity;

        // 3. Kabut malam (bisa diatur live via Inspector: nightVillageFogDensity)
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.045f, 0.06f, 0.10f, 1f);
        RenderSettings.fogDensity = nightVillageFogDensity;

        // Izinkan beberapa pixel light agar lentera tiang & lampu rumah di desa menyala bersamaan
#if UNITY_ANDROID || UNITY_IOS
        if (QualitySettings.pixelLightCount < 2) QualitySettings.pixelLightCount = 2;
#else
        if (QualitySettings.pixelLightCount < 6) QualitySettings.pixelLightCount = 6;
#endif

        // 4. Directional Light -> Cahaya bulan & pulihkan semua lampu rumah/desa!
        Light[] allLights = FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < allLights.Length; i++)
        {
            Light l = allLights[i];
            if (l == null) continue;

            if (l.type == LightType.Directional)
            {
                l.enabled = true;
                l.color = new Color(0.62f, 0.74f, 0.96f, 1f);
                l.intensity = nightVillageMoonIntensity;
                l.shadows = LightShadows.None;
            }
            else if (l.transform.position.x >= 250f)
            {
                string ln = l.gameObject.name.ToLowerInvariant();
                string pn = l.transform.parent != null ? l.transform.parent.name.ToLowerInvariant() : "";
                if (ln.Contains("lentera") || ln.Contains("lampu") || ln.Contains("light") || ln.Contains("beacon") || ln.Contains("glow") || ln.Contains("led")
                    || pn.Contains("lentera") || pn.Contains("lampu") || pn.Contains("tiang"))
                {
                    l.gameObject.SetActive(true);
                    l.enabled = true;
                    if (l.type == LightType.Point && !ln.Contains("led") && !ln.Contains("glow"))
                    {
                        l.intensity = nightVillageLampIntensity;
                        l.range = nightVillageLampRange;
                        // ForceVertex mencegah lampu tiba-tiba melonjak terang (popping Auto -> Pixel) saat didekati & lebih ringan di HP!
                        l.renderMode = LightRenderMode.ForceVertex;
                    }
                }
            }
        }

        // 5. Pastikan lampu di dalam Rumah_Warga_Kepala_Desa menyala hangat
        GameObject headHouse = FindKepalaDesaHouse();
        if (headHouse != null)
        {
            Light[] houseLights = headHouse.GetComponentsInChildren<Light>(true);
            for (int i = 0; i < houseLights.Length; i++)
            {
                if (houseLights[i] == null) continue;
                houseLights[i].gameObject.SetActive(true);
                houseLights[i].enabled = true;
                houseLights[i].intensity = nightVillageLampIntensity;
                houseLights[i].range = nightVillageLampRange;
                houseLights[i].renderMode = LightRenderMode.ForceVertex;
            }

            // Tambahkan lampu teras depan rumah kepala desa jika belum ada
            Transform porchTr = FindDeepChild(headHouse.transform, "Lampu_Teras_Malam_KepalaDesa");
            Light pl = porchTr != null ? porchTr.GetComponent<Light>() : null;
            if (pl == null)
            {
                GameObject porchLightObj = new GameObject("Lampu_Teras_Malam_KepalaDesa");
                porchLightObj.transform.SetParent(headHouse.transform, false);
                porchLightObj.transform.localPosition = new Vector3(-5.0f, 3.6f, -8.2f);
                pl = porchLightObj.AddComponent<Light>();
                pl.type = LightType.Point;
                pl.color = new Color(1.0f, 0.78f, 0.44f);
                pl.shadows = LightShadows.None;
            }
            pl.intensity = nightVillageLampIntensity;
            pl.range = nightVillageLampRange;
            pl.renderMode = LightRenderMode.ForceVertex;
        }

        // 6. Nyalakan / sesuaikan cahaya hangat pada semua lentera tiang & rumah warga di area desa
        Transform[] allTr = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < allTr.Length; i++)
        {
            Transform t = allTr[i];
            if (t == null || t.position.x < 250f) continue;
            string n = t.name;
            if (n.StartsWith("Lentera TIANG") || n.StartsWith("Lentera_Kamar_Warga") || n.StartsWith("Lentera_Tiang_Desa_"))
            {
                Light existingL = t.GetComponentInChildren<Light>(true);
                if (existingL != null)
                {
                    existingL.gameObject.SetActive(true);
                    existingL.enabled = true;
                    existingL.color = new Color(1.0f, 0.76f, 0.40f);
                    existingL.intensity = nightVillageLampIntensity;
                    existingL.range = nightVillageLampRange;
                    existingL.shadows = LightShadows.None;
                    existingL.renderMode = LightRenderMode.ForceVertex;
                }
                else
                {
                    GameObject lampObj = new GameObject("Night_Village_LampLight");
                    lampObj.transform.SetParent(t, false);
                    lampObj.transform.localPosition = Vector3.up * 2.4f;
                    Light nl = lampObj.AddComponent<Light>();
                    nl.type = LightType.Point;
                    nl.color = new Color(1.0f, 0.76f, 0.40f);
                    nl.intensity = nightVillageLampIntensity;
                    nl.range = nightVillageLampRange;
                    nl.shadows = LightShadows.None;
                    nl.renderMode = LightRenderMode.ForceVertex;
                }
            }
        }

        DynamicGI.UpdateEnvironment();
    }

    private void EnsureVillageHeadNPC(float targetHeight)
    {
        GameObject headHouse = FindKepalaDesaHouse();

        // Cari dipan di dalam kamar tidak terkunci Rumah_Warga_Kepala_Desa untuk Task Tidur nanti
        villageHeadHouseBed = FindPlayerSleepBedInKepalaDesaHouse();

        if (villageHeadNPC == null)
        {
            GameObject existingHead = FindGameObjectIncludingInactive("NPC_Pak_Kepala_Desa");
            if (existingHead != null)
            {
                villageHeadNPC = existingHead.GetComponent<NPCWandererDialogue>();
            }
        }

        if (villageHeadNPC == null && villageStoryNPC != null && headHouse != null)
        {
            Vector3 headPos = headHouse.transform.position + new Vector3(0.5f, 0f, -5.2f);
            Terrain desaT = terrainDesa != null ? terrainDesa.GetComponent<Terrain>() : null;
            if (desaT != null)
            {
                headPos.y = desaT.SampleHeight(headPos) + desaT.transform.position.y;
            }
            else
            {
                headPos.y = headHouse.transform.position.y;
            }

            GameObject headObj = Instantiate(villageStoryNPC.gameObject, headPos, Quaternion.Euler(0f, 180f, 0f));
            headObj.name = "NPC_Pak_Kepala_Desa";
            if (villageStoryNPC.transform.parent != null)
            {
                headObj.transform.SetParent(villageStoryNPC.transform.parent, true);
            }

            // Ganti model visual Pak Kepala Desa dengan Character_32 (jika tersedia)
            GameObject headModelPrefab = villageHeadModelPrefab;
#if UNITY_EDITOR
            if (headModelPrefab == null)
            {
                headModelPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/CUSTOM/Character Global/Characters_PSX_Library/Models/Male/Character_32.fbx");
            }
#endif
            villageHeadNPC = headObj.GetComponent<NPCWandererDialogue>();
            if (headModelPrefab != null)
            {
                RuntimeAnimatorController npcAnimCtrl = null;
                Animator existingHeadAnim = headObj.GetComponentInChildren<Animator>(true);
                if (existingHeadAnim != null)
                {
                    npcAnimCtrl = existingHeadAnim.runtimeAnimatorController;
                }

                // Hapus child model hasil clone dari Petani
                Vector3 oldLocalScale = new Vector3(0.35363078f, 0.35363078f, 0.35363078f);
                for (int i = headObj.transform.childCount - 1; i >= 0; i--)
                {
                    Transform child = headObj.transform.GetChild(i);
                    if (child.GetComponentInChildren<SkinnedMeshRenderer>(true) != null || child.GetComponent<Animator>() != null)
                    {
                        oldLocalScale = child.localScale;
                        if (Application.isPlaying) Destroy(child.gameObject);
                        else DestroyImmediate(child.gameObject);
                    }
                }

                GameObject newModel = Instantiate(headModelPrefab, headObj.transform);
                newModel.name = "Character_32";
                newModel.transform.localPosition = Vector3.zero;
                newModel.transform.localRotation = Quaternion.identity;
                newModel.transform.localScale = oldLocalScale;

                Animator newAnim = newModel.GetComponentInChildren<Animator>(true);
                if (newAnim == null) newAnim = newModel.AddComponent<Animator>();
                if (npcAnimCtrl != null) newAnim.runtimeAnimatorController = npcAnimCtrl;
                newAnim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                newAnim.applyRootMotion = false;
                if (villageHeadNPC != null) villageHeadNPC.animator = newAnim;
            }
            if (!cachedDesaObjects.Contains(headObj))
            {
                cachedDesaObjects.Add(headObj);
            }
        }

        if (villageHeadNPC == null) return;

        ApplyVillageCharacterScaleAndAnimator(villageHeadNPC, targetHeight);

        villageHeadNPC.stayInPlace = true;
        villageHeadNPC.skipSnapToGround = false;
        villageHeadNPC.useCutsceneDialogueSystem = true;
        villageHeadNPC.disableDialogueModal = true;
        villageHeadNPC.lookAtPlayerWhileTalking = true;
        villageHeadNPC.sequenceMode = NPCWandererDialogue.DialogueSequence.Sequential;
        villageHeadNPC.triggerDistance = 3.5f;
        villageHeadNPC.triggerOnProximity = false; // Baru aktif setelah Petani mengantar Anwar tiba di rumah Kepala Desa
        villageHeadNPC.triggerOnTouch = false;
        villageHeadNPC.triggerOnClick = false;
        if (villageHeadNPC.playerTransform == null && playerTransform != null)
        {
            villageHeadNPC.playerTransform = playerTransform;
        }

        // Prioritaskan dialog yang diatur langsung di Inspector NPC_Pak_Kepala_Desa;
        // hanya gunakan villageHeadDialogues sebagai fallback jika Dialogues di NPC masih kosong.
        bool headHasInspectorDialogues = villageHeadNPC.dialogues != null && villageHeadNPC.dialogues.Count > 0;
        if (!headHasInspectorDialogues && villageHeadDialogues != null && villageHeadDialogues.Count > 0)
        {
            villageHeadNPC.dialogues = new List<NPCWandererDialogue.DialogueLine>(villageHeadDialogues);
        }

        villageHeadNPC.onDialogueEnd.RemoveListener(OnVillageHeadDialogueCompleted);
        villageHeadNPC.onDialogueEnd.AddListener(OnVillageHeadDialogueCompleted);
    }

    private void OnVillageNPCDialogueCompleted()
    {
        if (hasTalkedToVillageNPC) return;
        hasTalkedToVillageNPC = true;
        GlobalStoryFlags.SetFlag(GlobalStoryFlags.HasTalkedToVillageFarmer, true);

        ShowObjective("[!] " + missionObjectiveFollowFarmer);
        // Suara dalam hati setelah dialog Petani dikelola langsung dari Inspector NPC_Interactive_Character_petani (postDialogueMonologue).
        // Jika dikosongkan di Inspector NPC, biarkan kosong (tanpa fallback default).

        StartCoroutine(FarmerEscortToVillageHeadRoutine());
    }

    private IEnumerator FarmerEscortToVillageHeadRoutine()
    {
        if (villageStoryNPC == null) yield break;

        // PENTING: Matikan sementara komponen NPCWandererDialogue agar UpdateAnimation()-nya tidak
        // menimpa Animator.SetBool("Walk", true) kembali menjadi false saat Petani berjalan!
        villageStoryNPC.stayInPlace = true;
        villageStoryNPC.triggerOnProximity = false;
        villageStoryNPC.triggerOnTouch = false;
        villageStoryNPC.triggerOnClick = false;
        villageStoryNPC.enabled = false;

        Terrain desaT = terrainDesa != null ? terrainDesa.GetComponent<Terrain>() : null;
        Vector3 farmerStartPos = villageStoryNPC.transform.position;
        Quaternion farmerStartRot = villageStoryNPC.transform.rotation;
        Animator farmerAnim = villageStoryNPC.animator != null
            ? villageStoryNPC.animator
            : villageStoryNPC.GetComponentInChildren<Animator>(true);

        if (farmerAnim != null)
        {
            farmerAnim.enabled = true;
            farmerAnim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            farmerAnim.applyRootMotion = false;
            farmerAnim.speed = 1.0f;
            SetAnimatorBoolSafe(farmerAnim, "Sit", false);
            farmerAnim.SetBool(villageStoryNPC.walkBoolParameter, true);
        }

        // Bangun daftar titik rute: semua Waypoint yang di-set di Inspector + posisi TERBARU Pak Kepala Desa!
        List<Vector3> routePoints = new List<Vector3>();
        if (farmerEscortWaypoints != null)
        {
            for (int i = 0; i < farmerEscortWaypoints.Count; i++)
            {
                if (farmerEscortWaypoints[i] != null)
                {
                    routePoints.Add(farmerEscortWaypoints[i].position);
                }
            }
        }

        // Titik tujuan akhir SELALU mengikuti posisi terbaru Pak Kepala Desa (fleksibel jika user memindahkan Kepala Desa)
        if (villageHeadNPC != null)
        {
            Vector3 finalHeadTarget = villageHeadNPC.transform.position + villageHeadNPC.transform.right * 1.6f + villageHeadNPC.transform.forward * 1.2f;
            if (routePoints.Count == 0 || Vector3.Distance(routePoints[routePoints.Count - 1], finalHeadTarget) > 1.5f)
            {
                routePoints.Add(finalHeadTarget);
            }
        }
        else if (routePoints.Count == 0)
        {
            routePoints.Add(villageStoryNPC.transform.position + new Vector3(-8f, 0f, 8f));
        }

        float moveSpeed = 1.9f;
        for (int wpIdx = 0; wpIdx < routePoints.Count; wpIdx++)
        {
            Vector3 targetPos = routePoints[wpIdx];
            float legElapsed = 0f;
            float maxLegTime = 14f;

            while (legElapsed < maxLegTime && villageStoryNPC != null)
            {
                legElapsed += Time.deltaTime;
                // Jika ini leg terakhir dan Pak Kepala Desa dipindahkan saat runtime, selalu kejar posisi terbarunya
                if (wpIdx == routePoints.Count - 1 && villageHeadNPC != null)
                {
                    targetPos = villageHeadNPC.transform.position + villageHeadNPC.transform.right * 1.6f + villageHeadNPC.transform.forward * 1.2f;
                }

                Vector3 cur = villageStoryNPC.transform.position;
                Vector3 toTarget = targetPos - cur;
                toTarget.y = 0f;

                if (toTarget.magnitude <= 0.6f) break;

                Vector3 dir = toTarget.normalized;
                Vector3 nextPos = cur + dir * (moveSpeed * Time.deltaTime);
                float groundY = SampleWalkableSurfaceY(nextPos, desaT, villageStoryNPC.transform, cur.y);
                nextPos.y = Mathf.MoveTowards(cur.y, groundY, Time.deltaTime * 6.0f);
                villageStoryNPC.transform.position = nextPos;

                Quaternion targetRot = Quaternion.LookRotation(dir, Vector3.up);
                villageStoryNPC.transform.rotation = Quaternion.Slerp(villageStoryNPC.transform.rotation, targetRot, Time.deltaTime * 6f);
                yield return null;
            }
        }

        if (farmerAnim != null)
        {
            farmerAnim.SetBool(villageStoryNPC.walkBoolParameter, false);
        }

        // Hadapkan Petani langsung ke arah Pak Kepala Desa saat melapor & menunggu dialog selesai
        if (villageStoryNPC != null && villageHeadNPC != null)
        {
            Vector3 toHead = villageHeadNPC.transform.position - villageStoryNPC.transform.position;
            toHead.y = 0f;
            if (toHead.sqrMagnitude > 0.01f)
            {
                villageStoryNPC.transform.rotation = Quaternion.LookRotation(toHead.normalized, Vector3.up);
            }
        }

        // Petani melapor singkat ke Kepala Desa, lalu tetap menunggu menghadap Kepala Desa hingga dialog Kepala Desa & Anwar selesai
        ShowMonologueAuto(dialogueFarmerIntroduceToHead, 4.0f);
        ShowObjective("[!] " + missionObjectiveTalkVillageHead);

        // Aktifkan interaksi Pak Kepala Desa
        if (villageHeadNPC != null)
        {
            villageHeadNPC.triggerOnProximity = true;
            villageHeadNPC.triggerOnTouch = true;
            villageHeadNPC.triggerOnClick = true;
        }

        // Tunggu sampai Pak Kepala Desa & Anwar selesai berdialog sambil tetap menghadap Kepala Desa
        while (!hasTalkedToVillageHead && villageStoryNPC != null)
        {
            if (villageHeadNPC != null)
            {
                Vector3 toHead = villageHeadNPC.transform.position - villageStoryNPC.transform.position;
                toHead.y = 0f;
                if (toHead.sqrMagnitude > 0.01f)
                {
                    Quaternion headLook = Quaternion.LookRotation(toHead.normalized, Vector3.up);
                    villageStoryNPC.transform.rotation = Quaternion.Slerp(villageStoryNPC.transform.rotation, headLook, Time.unscaledDeltaTime * 6f);
                }
            }
            yield return null;
        }

        yield return new WaitForSeconds(0.6f);

        // Setelah Kepala Desa & Player selesai berdialog, Petani berjalan kembali ke gubuk melewati Waypoints secara terbalik (WP terakhir -> WP 1 -> gubuk)
        if (villageStoryNPC != null)
        {
            List<Vector3> returnRoute = new List<Vector3>();
            if (farmerEscortWaypoints != null && farmerEscortWaypoints.Count > 0)
            {
                for (int i = farmerEscortWaypoints.Count - 1; i >= 0; i--)
                {
                    if (farmerEscortWaypoints[i] != null)
                    {
                        returnRoute.Add(farmerEscortWaypoints[i].position);
                    }
                }
            }
            // Titik akhir kembali ke posisi awal Petani di gubuk
            if (returnRoute.Count == 0 || Vector3.Distance(returnRoute[returnRoute.Count - 1], farmerStartPos) > 0.8f)
            {
                returnRoute.Add(farmerStartPos);
            }

            if (farmerAnim != null)
            {
                SetAnimatorBoolSafe(farmerAnim, "Sit", false);
                farmerAnim.SetBool(villageStoryNPC.walkBoolParameter, true);
            }

            for (int rIdx = 0; rIdx < returnRoute.Count; rIdx++)
            {
                Vector3 retTarget = returnRoute[rIdx];
                bool isFinalGubukLeg = (rIdx == returnRoute.Count - 1);
                float retElapsed = 0f;
                while (retElapsed < 14f && villageStoryNPC != null)
                {
                    retElapsed += Time.deltaTime;
                    Vector3 cur = villageStoryNPC.transform.position;
                    Vector3 toRet = retTarget - cur;
                    toRet.y = 0f;
                    if (toRet.magnitude <= 0.55f) break;

                    Vector3 dir = toRet.normalized;
                    Vector3 nextPos = cur + dir * (1.75f * Time.deltaTime);
                    if (isFinalGubukLeg)
                    {
                        nextPos.y = Mathf.MoveTowards(cur.y, farmerStartPos.y, Time.deltaTime * 4.0f);
                    }
                    else
                    {
                        float gY = SampleWalkableSurfaceY(nextPos, desaT, villageStoryNPC.transform, cur.y);
                        nextPos.y = Mathf.MoveTowards(cur.y, gY, Time.deltaTime * 6.0f);
                    }
                    villageStoryNPC.transform.position = nextPos;
                    villageStoryNPC.transform.rotation = Quaternion.Slerp(
                        villageStoryNPC.transform.rotation,
                        Quaternion.LookRotation(dir, Vector3.up),
                        Time.deltaTime * 6f
                    );
                    yield return null;
                }
            }

            // Duduk kembali di gubuk pada posisi & rotasi awal
            villageStoryNPC.transform.position = farmerStartPos;
            villageStoryNPC.transform.rotation = farmerStartRot;
            if (farmerAnim != null)
            {
                farmerAnim.SetBool(villageStoryNPC.walkBoolParameter, false);
                SetAnimatorBoolSafe(farmerAnim, "Sit", true);
            }
        }
    }

    private void OnVillageHeadDialogueCompleted()
    {
        if (hasTalkedToVillageHead) return;
        hasTalkedToVillageHead = true;
        GlobalStoryFlags.SetFlag(GlobalStoryFlags.HasTalkedToVillageHead, true);
        HideObjective();

        if (villageHeadNPC != null)
        {
            villageHeadNPC.dialogueCooldown = 10f;
            villageHeadNPC.triggerOnProximity = false;
            villageHeadNPC.triggerOnTouch = false;
            villageHeadNPC.triggerOnClick = false;
        }

        // Jalankan Cutscene Narasi Hitam (Anwar mandi, makan & menceritakan semuanya di rumah Pak Kepala Desa)
        // -> Desa berubah menjadi Malam Hari + lampu menyala -> Dialog ke-2 di dalam ruang tamu -> Kepala Desa masuk kamar lain -> Player bebas & tujuan tidur!
        if (!hasFinishedVillageDinner)
        {
            hasFinishedVillageDinner = true;
            StartCoroutine(VillageHeadDinnerAndNightTransitionRoutine());
        }
    }

    private IEnumerator VillageHeadDinnerAndNightTransitionRoutine()
    {
        SetPlayerMovementActive(false);

        // 1. Fade to Black penuh (seperti transisi cutscene pembuka game)
        if (fadeBlackPanel != null)
        {
            fadeBlackPanel.gameObject.SetActive(true);
            float t = 0f;
            while (t < 1.2f)
            {
                t += Time.deltaTime;
                fadeBlackPanel.alpha = Mathf.Clamp01(t / 1.2f);
                yield return null;
            }
            fadeBlackPanel.alpha = 1f;
        }

        // 2. Jalankan cutscene bergaya StartCutscenePrint (StartCutscenePrint_MakanKepalaDesa) agar teks & background bisa diedit di Inspector
        if (villageDinnerPrintCutscene == null)
        {
            GameObject printObj = FindGameObjectIncludingInactive("StartCutscenePrint_MakanKepalaDesa");
            if (printObj != null) villageDinnerPrintCutscene = printObj.GetComponent<StoryPrintCutscene>();
        }

        if (villageDinnerPrintCutscene != null)
        {
            villageDinnerPrintCutscene.PlayCutscene();
            // Sembunyikan fadeBlackPanel sementara agar tidak menutupi Canvas StartCutscenePrint_MakanKepalaDesa
            if (fadeBlackPanel != null)
            {
                fadeBlackPanel.alpha = 0f;
                fadeBlackPanel.gameObject.SetActive(false);
            }
            while (villageDinnerPrintCutscene.IsPlaying)
            {
                yield return null;
            }
            // Kembalikan layar hitam mulus sebelum transisi malam & teleport ke dalam ruang tamu
            if (fadeBlackPanel != null)
            {
                fadeBlackPanel.gameObject.SetActive(true);
                fadeBlackPanel.alpha = 1f;
            }
        }
        else if (villageDinnerCutsceneLines != null && villageDinnerCutsceneLines.Count > 0)
        {
            float slideDur = Mathf.Max(1.8f, villageDinnerSlideDuration);
            for (int i = 0; i < villageDinnerCutsceneLines.Count; i++)
            {
                string line = villageDinnerCutsceneLines[i];
                if (string.IsNullOrEmpty(line)) continue;
                ShowMonologue(line);

                float elapsed = 0f;
                while (elapsed < slideDur)
                {
                    elapsed += Time.deltaTime;
                    if (elapsed > 0.6f && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetMouseButtonDown(0)))
                        break;
                    yield return null;
                }
            }
            HideMonologue();
        }

        // 3. Saat layar masih hitam: ubah Desa menjadi Malam Hari + nyalakan lampu rumah & desa + SEMBUNYIKAN semua warga desa
        ApplyNightVillageLightingRuntime();
        HideAllVillageNPCsForNight();

        // 4. Pindahkan Player & NPC_Pak_Kepala_Desa ke dalam Ruang Tamu Besar Rumah_Warga_Kepala_Desa
        GameObject headHouse = FindKepalaDesaHouse();
        if (headHouse != null)
        {
            Transform houseTr = headHouse.transform;
            // Ruang Tamu Besar berada di local x: -15..+5, z: -7.25..+0.50, floorTopY = 0.60
            Vector3 playerInsideWorld = houseTr.TransformPoint(new Vector3(-5.0f, 0.60f, -4.0f));
            Vector3 headInsideWorld = houseTr.TransformPoint(new Vector3(-5.0f, 0.60f, -1.4f));

            if (playerTransform != null)
            {
                CharacterController cc = playerTransform.GetComponent<CharacterController>();
                float footOffset = cc != null ? Mathf.Max(0f, (cc.height * 0.5f) - cc.center.y) : 1.0f;
                if (cc != null) cc.enabled = false;
                playerTransform.position = new Vector3(playerInsideWorld.x, playerInsideWorld.y + footOffset + 0.08f, playerInsideWorld.z);
                Vector3 lookToHead = headInsideWorld - playerTransform.position;
                lookToHead.y = 0f;
                if (lookToHead.sqrMagnitude > 0.001f)
                    playerTransform.rotation = Quaternion.LookRotation(lookToHead.normalized, Vector3.up);
                if (cc != null) cc.enabled = true;
            }

            if (villageHeadNPC != null)
            {
                UnityEngine.AI.NavMeshAgent nav = villageHeadNPC.GetComponent<UnityEngine.AI.NavMeshAgent>();
                if (nav != null && nav.enabled) nav.enabled = false;

                villageHeadNPC.skipSnapToGround = true;
                villageHeadNPC.stayInPlace = true;
                villageHeadNPC.transform.position = headInsideWorld;
                Vector3 lookToPlayer = playerInsideWorld - headInsideWorld;
                lookToPlayer.y = 0f;
                if (lookToPlayer.sqrMagnitude > 0.001f)
                    villageHeadNPC.transform.rotation = Quaternion.LookRotation(lookToPlayer.normalized, Vector3.up);
            }
        }

        // Set flag selesai makan & bercerita agar NPC_Pak_Kepala_Desa memutar Event Dialogue Set Malam Hari
        GlobalStoryFlags.SetFlag("HasFinishedVillageDinner", true);

        yield return new WaitForSeconds(0.4f);

        // 5. Fade In di dalam Ruang Tamu (Malam Hari)
        if (fadeBlackPanel != null)
        {
            float t = 0f;
            while (t < 1.2f)
            {
                t += Time.deltaTime;
                fadeBlackPanel.alpha = Mathf.Lerp(1f, 0f, t / 1.2f);
                yield return null;
            }
            fadeBlackPanel.alpha = 0f;
            fadeBlackPanel.gameObject.SetActive(false);
        }

        // 6. Langsung mulai dialog ke-2 antara Player & Pak Kepala Desa (menyuruh tidur karena sudah malam)
        if (villageHeadNPC != null)
        {
            // Fallback jika NPC_Pak_Kepala_Desa belum punya Event Dialogue Set di Inspector
            bool hasNightEventSet = false;
            if (villageHeadNPC.eventDialogueSets != null)
            {
                for (int i = 0; i < villageHeadNPC.eventDialogueSets.Count; i++)
                {
                    var set = villageHeadNPC.eventDialogueSets[i];
                    if (set != null && set.requiredFlag == "HasFinishedVillageDinner" && set.dialogues != null && set.dialogues.Count > 0)
                    {
                        hasNightEventSet = true;
                        break;
                    }
                }
            }
            if (!hasNightEventSet && villageHeadAfterTalkDialogues != null && villageHeadAfterTalkDialogues.Count > 0)
            {
                villageHeadNPC.dialogues = new List<NPCWandererDialogue.DialogueLine>(villageHeadAfterTalkDialogues);
            }

            villageHeadNPC.onDialogueEnd.RemoveListener(OnVillageHeadDialogueCompleted);
            villageHeadNPC.onDialogueEnd.RemoveListener(OnVillageHeadNightDialogueCompleted);
            villageHeadNPC.onDialogueEnd.AddListener(OnVillageHeadNightDialogueCompleted);

            yield return new WaitForSeconds(0.25f);
            villageHeadNPC.TriggerDialogue();
        }
        else
        {
            OnVillageHeadNightDialogueCompleted();
        }
    }

    private void OnVillageHeadNightDialogueCompleted()
    {
        if (hasCompletedVillageHeadNightDialogue) return;
        hasCompletedVillageHeadNightDialogue = true;

        if (villageHeadNPC != null)
        {
            villageHeadNPC.onDialogueEnd.RemoveListener(OnVillageHeadNightDialogueCompleted);
        }

        // 1. Berikan kontrol penuh kembali kepada Player (bebas bergerak & berinteraksi!)
        SetPlayerMovementActive(true);

        // 2. Pak Kepala Desa berjalan (dengan animasi jalan) masuk ke kamarnya sendiri (Interior_Kamar_2) lalu menguncinya
        StartCoroutine(VillageHeadWalkToOwnRoomRoutine());

        // 3. Tujuan BARU (bukan tidur): Cari Lentera di luar rumah -> Cari HT yang terjatuh di tempat jatuh (spawn desa)
        StartCoroutine(WaitForNightLanternAndHTRoutine());
    }

    /// <summary>
    /// Menyembunyikan semua NPC warga desa (Petani & 4 NPC Warga) saat malam hari tiba
    /// sehingga suasana Desa Sei Gambut di malam hari terasa sepi dan mencekam.
    /// </summary>
    private void HideAllVillageNPCsForNight()
    {
        if (villageStoryNPC != null)
        {
            villageStoryNPC.gameObject.SetActive(false);
        }

        NPCWandererDialogue[] allNpcs = FindObjectsByType<NPCWandererDialogue>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < allNpcs.Length; i++)
        {
            NPCWandererDialogue npc = allNpcs[i];
            if (npc == null) continue;
            if (villageHeadNPC != null && npc == villageHeadNPC) continue;
            if (npc.name == "NPC_Pak_Kepala_Desa") continue;
            if (partnerShiftNpc != null && npc == partnerShiftNpc) continue;
            if (npc.name.Contains("Pak_Bayu")) continue;

            // Sembunyikan Petani dan semua warga desa
            if (npc.name == "NPC_Interactive_Character_petani" ||
                npc.name == "NPC_Interactive_Character" ||
                npc.name.StartsWith("NPC_Warga_") ||
                npc.transform.position.x >= 250f)
            {
                npc.gameObject.SetActive(false);
            }
        }
    }

    private IEnumerator WaitForNightLanternAndHTRoutine()
    {
        // Cari object Lentera & HT di scene jika belum ter-assign di Inspector
        if (villageNightLanternObject == null)
            villageNightLanternObject = FindGameObjectIncludingInactive("Item_Lentera_Malam_Desa");
        if (villageDroppedHTObject == null)
            villageDroppedHTObject = FindGameObjectIncludingInactive("Item_HT_Terjatuh_Desa");

        if (villageNightLanternObject != null)
        {
            villageNightLanternObject.SetActive(!hasPickedUpVillageLantern);

            if (!hasPickedUpVillageLantern)
            {
                // Pastikan di runtime lentera selalu memiliki Tag "Interact", BoxCollider, dan Item (itemID = 6) agar pasti bisa diambil
                villageNightLanternObject.layer = 0;
                try { villageNightLanternObject.tag = "Interact"; } catch { }

                BoxCollider bc = villageNightLanternObject.GetComponent<BoxCollider>();
                if (bc == null)
                {
                    bc = villageNightLanternObject.AddComponent<BoxCollider>();
                    bc.size = new Vector3(0.45f, 0.45f, 0.55f);
                }
                bc.isTrigger = false;
                bc.enabled = true;

                Item lanternItem = villageNightLanternObject.GetComponent<Item>();
                if (lanternItem == null)
                {
                    lanternItem = villageNightLanternObject.AddComponent<Item>();
                }
                lanternItem.itemID = 6;
                lanternItem.itemCount = 1;
                if (string.IsNullOrEmpty(lanternItem.itemName)) lanternItem.itemName = "Latern";

                Light[] glowLights = villageNightLanternObject.GetComponentsInChildren<Light>(true);
                for (int i = 0; i < glowLights.Length; i++)
                {
                    if (glowLights[i] == null) continue;
                    glowLights[i].gameObject.SetActive(true);
                    glowLights[i].enabled = true;
                    if (glowLights[i].intensity < 2.0f) glowLights[i].intensity = 2.6f;
                    if (glowLights[i].range < 8f) glowLights[i].range = 9f;
                }
            }
        }
        // HT hanya boleh muncul SETELAH player mendapatkan lentera (bukan sebelumnya!)
        if (villageDroppedHTObject != null)
            villageDroppedHTObject.SetActive(hasPickedUpVillageLantern && !hasFoundDroppedHT);

        if (!hasPickedUpVillageLantern)
        {
            currentStoryStep = KarthuliaStoryStep.Step5_Desa_Malam_CariLentera;
            ShowObjective("[!] " + missionObjectiveFindVillageLantern);
        }

        float needLanternHintCooldown = 0f;

        // Fase A: Tunggu Player mengambil Lentera di luar rumah via mekanisme Interact + Item (itemID = 6, sama seperti Gua_Jepang)
        while (!hasPickedUpVillageLantern)
        {
            if (needLanternHintCooldown > 0f) needLanternHintCooldown -= Time.deltaTime;

            bool pickedUpByInteract = (villageNightLanternObject == null || !villageNightLanternObject.activeInHierarchy);
            if (pickedUpByInteract)
            {
                hasPickedUpVillageLantern = true;
                GlobalStoryFlags.SetFlag("HasVillageNightLantern", true);
                ActivateHandLanternFromInventory(addToInventory: false);

                if (!string.IsNullOrEmpty(monologuePickedUpVillageLantern))
                    ShowMonologueAuto(monologuePickedUpVillageLantern, 4.8f);
                break;
            }

            // Jika Player datang ke titik spawn desa tanpa lentera, beri petunjuk butuh lentera dulu
            if (needLanternHintCooldown <= 0f && playerTransform != null)
            {
                Vector3 targetSpot = villageSpawnPoint != null
                    ? villageSpawnPoint.position
                    : (villageDroppedHTObject != null ? villageDroppedHTObject.transform.position : Vector3.zero);
                if (targetSpot != Vector3.zero)
                {
                    Vector3 p = playerTransform.position;
                    p.y = 0f;
                    targetSpot.y = 0f;
                    if (Vector3.Distance(p, targetSpot) <= 3.5f)
                    {
                        needLanternHintCooldown = 6f;
                        if (!string.IsNullOrEmpty(monologueNeedLanternForHT))
                            ShowMonologueAuto(monologueNeedLanternForHT, 4.0f);
                    }
                }
            }

            yield return null;
        }

        // Fase B: Dengan lentera menyala, BARU munculkan HT di titik spawn desa (Target_DesaSpawnPoint)
        currentStoryStep = KarthuliaStoryStep.Step6_Desa_Malam_BawaLentera_CariHT;
        if (villageDroppedHTObject != null && !hasFoundDroppedHT)
        {
            if (villageSpawnPoint != null)
            {
                Vector3 htPos = villageSpawnPoint.position;
                Terrain tDesa = terrainDesa != null ? terrainDesa.GetComponent<Terrain>() : null;
                if (tDesa != null)
                    htPos.y = tDesa.SampleHeight(htPos) + tDesa.transform.position.y + 0.08f;
                villageDroppedHTObject.transform.position = htPos;
            }
            villageDroppedHTObject.SetActive(true);
        }
        ShowObjective("[!] " + missionObjectiveFindDroppedHT);

        while (!hasFoundDroppedHT)
        {
            if (playerTransform != null && villageDroppedHTObject != null && villageDroppedHTObject.activeInHierarchy)
            {
                Vector3 p = playerTransform.position;
                Vector3 h = villageDroppedHTObject.transform.position;
                p.y = 0f;
                h.y = 0f;
                if (Vector3.Distance(p, h) <= 2.6f)
                {
                    hasFoundDroppedHT = true;
                    GlobalStoryFlags.SetFlag("HasFoundDroppedHT", true);
                    villageDroppedHTObject.SetActive(false);
                    HideObjective();

                    yield return StartCoroutine(PlayVillageHTCallAndHumanGirlRoutine());

                    onDroppedHTFound?.Invoke();
                    break;
                }
            }

            yield return null;
        }
    }

    /// <summary>
    /// Sekuens setelah player mengambil HT di tempat spawn desa:
    /// 1. Player mencoba menghubungi Komandan / dunia luar via HT, tapi tidak ada jawaban (hanya suara kresek-kresek).
    /// 2. Setelah dialog selesai, "Ghost girl" versi manusia normal (bukan hantu) muncul di belakang player.
    /// 3. Saat player berbalik menghadap ke arahnya, ia menyapa: "Hai kaka..."
    /// </summary>
    private IEnumerator PlayVillageHTCallAndHumanGirlRoutine()
    {
        AudioClip staticClip = pakBayuHTStaticClip != null ? pakBayuHTStaticClip : CreateProceduralRadioStaticClip();

        // 1. Mencoba menghubungi Komandan / dunia luar via HT
        if (audioSource != null && staticClip != null)
            audioSource.PlayOneShot(staticClip, 0.65f);

        ShowMonologueAuto("[Anwar - HT] \"Komandan... Pos Induk... ini Anwar, monitor! Ganti!\"", 3.4f);
        yield return new WaitForSeconds(3.5f);

        if (audioSource != null && staticClip != null)
            audioSource.PlayOneShot(staticClip, 0.80f);

        ShowMonologueAuto("[HT] \"Krrssshhh... kresek... krrssshhh...\"", 2.6f);
        yield return new WaitForSeconds(2.7f);

        ShowMonologueAuto("[Anwar - HT] \"Halo?! Komandan! Siapa saja di luar sana, tolong jawab! Saya terjebak di sebuah desa!\"", 3.8f);
        yield return new WaitForSeconds(3.9f);

        if (audioSource != null && staticClip != null)
            audioSource.PlayOneShot(staticClip, 0.75f);

        ShowMonologueAuto("[HT] \"Krrssshhh... kresek... ...\"", 2.5f);
        yield return new WaitForSeconds(2.6f);

        ShowMonologueAuto("Sial... tidak ada jawaban sama sekali, cuma suara kresek-kresek...", 3.2f);
        yield return new WaitForSeconds(3.3f);

        // 2. Munculkan "Ghost girl" versi MANUSIA NORMAL (bukan hantu) tepat di belakang player
        GameObject humanGirl = SpawnOrReuseHumanGirlBehindPlayer();
        if (humanGirl == null) yield break;

        // 3. Tunggu player berbalik melihat ke arah perempuan tersebut
        bool hasGreeted = false;
        while (!hasGreeted && humanGirl != null && humanGirl.activeInHierarchy)
        {
            if (playerTransform != null)
            {
                Vector3 toPlayer = playerTransform.position - humanGirl.transform.position;
                toPlayer.y = 0f;
                if (toPlayer.sqrMagnitude > 0.01f)
                {
                    Quaternion targetRot = Quaternion.LookRotation(toPlayer.normalized, Vector3.up);
                    humanGirl.transform.rotation = Quaternion.Slerp(humanGirl.transform.rotation, targetRot, Time.deltaTime * 4f);
                }

                Transform viewTr = playerCamera != null ? playerCamera.transform : playerTransform;
                Vector3 lookFwd = viewTr.forward;
                lookFwd.y = 0f;
                Vector3 toGirl = humanGirl.transform.position - playerTransform.position;
                toGirl.y = 0f;

                if (lookFwd.sqrMagnitude > 0.001f && toGirl.sqrMagnitude > 0.001f)
                {
                    float dot = Vector3.Dot(lookFwd.normalized, toGirl.normalized);
                    // Player sudah berbalik menghadap ke arahnya (sudut < ~48 derajat)
                    if (dot >= 0.67f)
                    {
                        hasGreeted = true;
                        if (audioSource != null && humanGirlGreetingAudio != null)
                            audioSource.PlayOneShot(humanGirlGreetingAudio, 0.85f);

                        ShowMonologueAuto(humanGirlGreetingText, 4.0f);
                        yield return new WaitForSeconds(4.2f);

                        if (!string.IsNullOrEmpty(monologueAfterHumanGirlGreeting))
                        {
                            ShowMonologueAuto(monologueAfterHumanGirlGreeting, 4.2f);
                            yield return new WaitForSeconds(2.5f);
                        }
                        break;
                    }
                }
            }
            yield return null;
        }
    }

    private GameObject SpawnOrReuseHumanGirlBehindPlayer()
    {
        if (playerTransform == null) return null;

        GameObject girl = FindGameObjectIncludingInactive("Ghost girl");
        if (girl == null && cliffChildGhostPrefab != null)
        {
            girl = Instantiate(cliffChildGhostPrefab);
            girl.name = "Ghost girl";
        }
        if (girl == null)
        {
            Debug.LogWarning("[KarhutlaPrologue] Objek 'Ghost girl' tidak ditemukan untuk event sapaan setelah HT.");
            return null;
        }

        // Hitung posisi di belakang arah pandang player
        Transform viewTr = playerCamera != null ? playerCamera.transform : playerTransform;
        Vector3 fwd = viewTr.forward;
        fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.001f) fwd = playerTransform.forward;
        fwd.Normalize();

        float dist = Mathf.Clamp(humanGirlSpawnBehindDistance, 1.8f, 6.0f);
        Vector3 spawnPos = playerTransform.position - fwd * dist;

        Terrain tDesa = terrainDesa != null ? terrainDesa.GetComponent<Terrain>() : null;
        if (tDesa != null)
        {
            // Pastikan tidak keluar batas terrain desa (300..500, 0..200)
            Vector3 tPos = tDesa.transform.position;
            Vector3 tSize = tDesa.terrainData != null ? tDesa.terrainData.size : new Vector3(200f, 35f, 200f);
            spawnPos.x = Mathf.Clamp(spawnPos.x, tPos.x + 4f, tPos.x + tSize.x - 4f);
            spawnPos.z = Mathf.Clamp(spawnPos.z, tPos.z + 4f, tPos.z + tSize.z - 4f);
            spawnPos.y = tDesa.SampleHeight(spawnPos) + tPos.y;
        }
        else
        {
            spawnPos.y = playerTransform.position.y;
        }

        girl.transform.SetParent(null, true);
        girl.transform.position = spawnPos;
        girl.transform.rotation = Quaternion.LookRotation(fwd, Vector3.up);
        girl.transform.localScale = Vector3.one * 0.78f;

        // Pastikan tidak ada efek horor / jumpscare yang ikut menyala
        ApplyHumanAppearanceToGhostGirl(girl);

        girl.SetActive(true);

        // Grounding akurat berdasarkan Renderer bounds agar kaki menapak pas di tanah
        Renderer[] rends = girl.GetComponentsInChildren<Renderer>(true);
        if (rends.Length > 0)
        {
            Bounds b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++)
                if (rends[i] != null) b.Encapsulate(rends[i].bounds);
            float footDelta = spawnPos.y - b.min.y;
            if (Mathf.Abs(footDelta) < 3.0f)
                girl.transform.position += new Vector3(0f, footDelta, 0f);
        }

        // Pastikan Animator aktif dengan idle pose (tanpa root motion)
        Animator anim = girl.GetComponentInChildren<Animator>(true);
        if (anim != null)
        {
            anim.applyRootMotion = false;
            anim.enabled = true;
        }

        return girl;
    }

    private void ApplyHumanAppearanceToGhostGirl(GameObject girl)
    {
        if (girl == null) return;

        // Nonaktifkan komponen efek hantu jika ada
        MonoBehaviour[] scripts = girl.GetComponentsInChildren<MonoBehaviour>(true);
        for (int i = 0; i < scripts.Length; i++)
        {
            if (scripts[i] == null) continue;
            string tName = scripts[i].GetType().Name;
            if (tName.Contains("Ghost") || tName.Contains("JumpScare"))
                scripts[i].enabled = false;
        }

        Material headHuman = humanGhostGirlHeadMaterial;
        Material bodyHuman = humanGhostGirlBodyMaterial;
#if UNITY_EDITOR
        if (headHuman == null)
            headHuman = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/CUSTOM/Scenes/Karthulia/Character/YoungMarceline_Horror/Materials/M_YMr_Head_Human.mat");
        if (bodyHuman == null)
            bodyHuman = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/CUSTOM/Scenes/Karthulia/Character/YoungMarceline_Horror/Materials/M_YMr_Body_Human.mat");
#endif

        Renderer[] renderers = girl.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r == null) continue;
            Material[] mats = r.sharedMaterials;
            bool changed = false;
            for (int m = 0; m < mats.Length; m++)
            {
                if (mats[m] == null) continue;
                string mName = mats[m].name.ToLower();
                if (mName.Contains("head") && headHuman != null)
                {
                    mats[m] = headHuman;
                    changed = true;
                }
                else if (mName.Contains("body") && bodyHuman != null)
                {
                    mats[m] = bodyHuman;
                    changed = true;
                }
            }
            if (changed)
            {
                r.sharedMaterials = mats;
            }
            else if (headHuman == null && bodyHuman == null)
            {
                // Fallback jika material manusia belum ter-assign: beri tint warna hangat natural (tidak pucat)
                Material[] instMats = r.materials;
                for (int m = 0; m < instMats.Length; m++)
                {
                    if (instMats[m] == null) continue;
                    if (instMats[m].HasProperty("_Color"))
                        instMats[m].color = new Color(1.0f, 0.88f, 0.78f, 1.0f);
                    if (instMats[m].HasProperty("_EmissionColor"))
                        instMats[m].SetColor("_EmissionColor", Color.black);
                }
            }
        }

        // Lampu fill hangat sangat lembut agar wajah manusianya terlihat jelas saat player berbalik membawa lentera
        Transform fillTr = girl.transform.Find("HumanGirl_WarmFillLight");
        if (fillTr == null)
        {
            GameObject lightObj = new GameObject("HumanGirl_WarmFillLight");
            lightObj.transform.SetParent(girl.transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 1.15f, 0.55f);
            Light l = lightObj.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1.0f, 0.88f, 0.72f, 1f);
            l.intensity = 0.75f;
            l.range = 3.2f;
            l.shadows = LightShadows.None;
        }
    }

    private void AttachPlayerNightLanternLight()
    {
        if (playerNightLanternLight != null)
        {
            playerNightLanternLight.gameObject.SetActive(true);
            playerNightLanternLight.enabled = true;
            return;
        }

        Transform attachParent = playerCamera != null ? playerCamera.transform : playerTransform;
        if (attachParent == null) return;

        GameObject lightObj = new GameObject("Player_Carried_NightLanternLight");
        lightObj.transform.SetParent(attachParent, false);
        lightObj.transform.localPosition = new Vector3(0.35f, -0.25f, 0.55f);

        playerNightLanternLight = lightObj.AddComponent<Light>();
        playerNightLanternLight.type = LightType.Point;
        playerNightLanternLight.color = new Color(1.0f, 0.76f, 0.42f);
        playerNightLanternLight.intensity = 2.4f;
        playerNightLanternLight.range = 18f;
        playerNightLanternLight.shadows = LightShadows.None;
    }

    private IEnumerator VillageHeadWalkToOwnRoomRoutine()
    {
        if (villageHeadNPC == null) yield break;
        GameObject headHouse = FindKepalaDesaHouse();
        if (headHouse == null) yield break;

        Transform houseTr = headHouse.transform;
        Animator headAnim = villageHeadNPC.animator != null
            ? villageHeadNPC.animator
            : villageHeadNPC.GetComponentInChildren<Animator>(true);

        // Rute berjalan di lantai dalam rumah (floorTopY = 0.60):
        //   WP 1: Depan Pintu_Kamar_2 (-3.75, 0.60, -0.45)
        //   WP 2: Melewati ambang Pintu_Kamar_2 (-3.75, 0.60, +1.20)
        //   WP 3: Di dalam Interior_Kamar_2 (-3.75, 0.60, +3.60)
        Vector3[] route =
        {
            houseTr.TransformPoint(new Vector3(-3.75f, 0.60f, -0.45f)),
            houseTr.TransformPoint(new Vector3(-3.75f, 0.60f,  1.20f)),
            houseTr.TransformPoint(new Vector3(-3.75f, 0.60f,  3.60f))
        };

        // Cari pintu Pintu_Kamar_2 agar terbuka halus saat Pak Kepala Desa mendekat
        AutomaticDoor room2Door = null;
        Transform door2Tr = FindDeepChild(houseTr, "Pintu_Kamar_2");
        if (door2Tr != null)
            room2Door = door2Tr.GetComponentInChildren<AutomaticDoor>(true);

        if (headAnim != null)
        {
            headAnim.enabled = true;
            headAnim.applyRootMotion = false;
            headAnim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            SetAnimatorBoolSafe(headAnim, "Sit", false);
            SetAnimatorBoolSafe(headAnim, villageHeadNPC.walkBoolParameter, true);
            SetAnimatorBoolSafe(headAnim, "Walk", true);
        }

        // Nonaktifkan sementara NPCWandererDialogue agar UpdateAnimation() tidak menimpa animasi jalan
        bool prevNpcEnabled = villageHeadNPC.enabled;
        villageHeadNPC.enabled = false;

        bool openedDoor2 = false;
        const float walkSpeed = 1.65f;

        for (int i = 0; i < route.Length; i++)
        {
            Vector3 target = route[i];
            float timeout = 8f;

            while (timeout > 0f && villageHeadNPC != null)
            {
                timeout -= Time.deltaTime;
                Vector3 cur = villageHeadNPC.transform.position;
                Vector3 toTarget = target - cur;
                toTarget.y = 0f;
                float dist = toTarget.magnitude;

                if (!openedDoor2 && i == 0 && dist < 1.8f && room2Door != null)
                {
                    openedDoor2 = true;
                    room2Door.ActorEnterOnTrigger(1); // Buka Pintu_Kamar_2 ke arah dalam
                }

                if (dist <= 0.18f)
                    break;

                Vector3 dir = toTarget.normalized;
                villageHeadNPC.transform.position = new Vector3(
                    cur.x + dir.x * walkSpeed * Time.deltaTime,
                    target.y,
                    cur.z + dir.z * walkSpeed * Time.deltaTime
                );
                villageHeadNPC.transform.rotation = Quaternion.Slerp(
                    villageHeadNPC.transform.rotation,
                    Quaternion.LookRotation(dir, Vector3.up),
                    Time.deltaTime * 7f
                );

                if (headAnim != null)
                {
                    SetAnimatorBoolSafe(headAnim, "Walk", true);
                    SetAnimatorBoolSafe(headAnim, villageHeadNPC.walkBoolParameter, true);
                }

                yield return null;
            }
        }

        if (headAnim != null)
        {
            SetAnimatorBoolSafe(headAnim, "Walk", false);
            SetAnimatorBoolSafe(headAnim, villageHeadNPC.walkBoolParameter, false);
        }

        if (villageHeadNPC != null)
        {
            villageHeadNPC.enabled = prevNpcEnabled;
        }

        // Tutup kembali & KUNCI Pintu_Kamar_2 setelah Pak Kepala Desa masuk ke dalam kamarnya
        if (room2Door != null)
        {
            if (openedDoor2)
            {
                yield return new WaitForSeconds(0.45f);
                room2Door.ActorExitTrigger(1);
                yield return new WaitForSeconds(0.6f);
            }

            room2Door.m_locked = true;
            room2Door.m_jamned = true;
            room2Door.m_keyId = -1;
            if (room2Door.m_triggersParent != null)
            {
                room2Door.m_triggersParent.SetActive(false);
            }
        }
    }

    private IEnumerator WaitForPlayerAtVillageBedRoutine()
    {
        if (villageHeadHouseBed == null)
        {
            villageHeadHouseBed = FindPlayerSleepBedInKepalaDesaHouse();
        }
        if (villageHeadHouseBed == null)
        {
            GameObject bedObj = FindGameObjectIncludingInactive("Dipan_Kayu_Warga");
            if (bedObj != null) villageHeadHouseBed = bedObj.transform;
        }

        if (villageHeadHouseBed == null)
        {
            Debug.LogWarning("[KarhutlaPrologue] Dipan di dalam kamar Rumah_Warga_Kepala_Desa tidak ditemukan untuk Task Tidur.");
            yield break;
        }

        // Tambahkan cahaya hangat penanda lembut di atas dipan agar player mudah menemukan tempat tidur
        if (tempBedBeaconLight == null)
        {
            GameObject beacon = new GameObject("Temp_SleepBed_WarmBeacon");
            beacon.transform.position = villageHeadHouseBed.position + Vector3.up * 1.0f;
            tempBedBeaconLight = beacon.AddComponent<Light>();
            tempBedBeaconLight.type = LightType.Point;
            tempBedBeaconLight.color = new Color(1.0f, 0.78f, 0.42f);
            tempBedBeaconLight.range = 4.5f;
            tempBedBeaconLight.intensity = 1.6f;
            tempBedBeaconLight.shadows = LightShadows.None;
        }

        // Tunggu sampai Anwar berjalan mendekati dipan (kontrol penuh di tangan player!)
        while (isWaitingForSleepTask && !hasPlayedNightmare)
        {
            if (playerTransform != null && villageHeadHouseBed != null)
            {
                Vector3 p = playerTransform.position;
                Vector3 b = villageHeadHouseBed.position;
                p.y = 0f;
                b.y = 0f;
                if (Vector3.Distance(p, b) <= 2.2f)
                {
                    break;
                }
            }
            yield return new WaitForSeconds(0.15f);
        }

        if (tempBedBeaconLight != null)
        {
            Destroy(tempBedBeaconLight.gameObject);
            tempBedBeaconLight = null;
        }

        isWaitingForSleepTask = false;
        if (!hasPlayedNightmare)
        {
            hasPlayedNightmare = true;
            StartCoroutine(PlayRatihFireNightmareSequence());
        }
    }

    /// <summary>
    /// Step 9: Mimpi Buruk Malam Hari — Ratih menangis di dalam kobaran api,
    /// Anwar berusaha menyelamatkannya namun gagal, lalu tersentak bangun dari tidur.
    /// </summary>
    private IEnumerator PlayRatihFireNightmareSequence()
    {
        SetPlayerMovementActive(false);
        ShowMonologue(monologueBeforeSleep);

        // 1. Mata terpejam tidur (fade to black)
        if (fadeBlackPanel != null)
        {
            fadeBlackPanel.gameObject.SetActive(true);
            float t = 0f;
            while (t < 1.4f)
            {
                t += Time.deltaTime;
                fadeBlackPanel.alpha = Mathf.Clamp01(t / 1.4f);
                yield return null;
            }
            fadeBlackPanel.alpha = 1f;
        }
        HideMonologue();
        yield return new WaitForSeconds(0.9f);

        // Simpan state atmosfer desa siang & posisi player untuk dipulihkan saat terbangun
        Color savedAmbient = RenderSettings.ambientLight;
        Color savedSky = RenderSettings.ambientSkyColor;
        Color savedEquator = RenderSettings.ambientEquatorColor;
        Color savedGround = RenderSettings.ambientGroundColor;
        bool savedFog = RenderSettings.fog;
        Color savedFogColor = RenderSettings.fogColor;
        float savedFogDensity = RenderSettings.fogDensity;

        Vector3 savedPlayerPos = playerTransform != null ? playerTransform.position : Vector3.zero;
        Quaternion savedPlayerRot = playerTransform != null ? playerTransform.rotation : Quaternion.identity;
        Vector3 savedCamLocalPos = playerCamera != null ? playerCamera.transform.localPosition : Vector3.zero;
        Quaternion savedCamLocalRot = playerCamera != null ? playerCamera.transform.localRotation : Quaternion.identity;

        // 2. Masuk ke suasana Mimpi Malam Berkobar Api
        RenderSettings.ambientLight = new Color(0.28f, 0.08f, 0.03f);
        RenderSettings.ambientSkyColor = new Color(0.22f, 0.06f, 0.02f);
        RenderSettings.ambientEquatorColor = new Color(0.35f, 0.12f, 0.03f);
        RenderSettings.ambientGroundColor = new Color(0.10f, 0.03f, 0.01f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.18f, 0.05f, 0.02f);
        RenderSettings.fogDensity = 0.065f;

        // Tempatkan Anwar di area terbuka mimpi menghadap Ratih di tengah lingkaran api
        Vector3 dreamForward = playerTransform != null ? playerTransform.forward : Vector3.forward;
        dreamForward.y = 0f;
        if (dreamForward.sqrMagnitude < 0.001f) dreamForward = Vector3.forward;
        dreamForward.Normalize();

        Vector3 ratihPos = (playerTransform != null ? playerTransform.position : Vector3.zero) + dreamForward * 4.5f;
        Terrain desaT = terrainDesa != null ? terrainDesa.GetComponent<Terrain>() : null;
        if (desaT != null) ratihPos.y = desaT.SampleHeight(ratihPos) + desaT.transform.position.y;

        GameObject ratihObj = FindGameObjectIncludingInactive("Ghost girl");
        Vector3 savedRatihScale = ratihObj != null ? ratihObj.transform.localScale : Vector3.one;
        if (ratihObj != null)
        {
            ratihObj.SetActive(true);
            ratihObj.transform.position = ratihPos;
            ratihObj.transform.rotation = Quaternion.LookRotation(-dreamForward, Vector3.up);
        }

        // Buat cincin api & cahaya oranye berkedip di sekeliling Ratih
        GameObject fireRingRoot = new GameObject("Temp_Nightmare_FireRing");
        fireRingRoot.transform.position = ratihPos;
        Light fireLight = fireRingRoot.AddComponent<Light>();
        fireLight.type = LightType.Point;
        fireLight.color = new Color(1.0f, 0.42f, 0.10f);
        fireLight.range = 14f;
        fireLight.intensity = 4.5f;
        fireLight.shadows = LightShadows.None;

        GameObject campfireTemplate = FindGameObjectIncludingInactive("Campfire_ApiUnggun_Besar");
        if (campfireTemplate != null)
        {
            for (int f = 0; f < 5; f++)
            {
                float angle = (f / 5f) * Mathf.PI * 2f;
                Vector3 offset = new Vector3(Mathf.Cos(angle) * 1.45f, 0f, Mathf.Sin(angle) * 1.45f);
                GameObject flame = Instantiate(campfireTemplate, ratihPos + offset, Quaternion.identity, fireRingRoot.transform);
                flame.SetActive(true);
                flame.transform.localScale = Vector3.one * 0.85f;
            }
        }

        // Putar suara tangisan anak kecil di tengah api
        AudioSource nightmareCrySrc = fireRingRoot.AddComponent<AudioSource>();
        nightmareCrySrc.spatialBlend = 0f;
        nightmareCrySrc.loop = true;
        nightmareCrySrc.pitch = Mathf.Clamp(childWeepingPitch, 0.75f, 1.6f);
        if (weepingSound != null)
        {
            nightmareCrySrc.clip = weepingSound;
            nightmareCrySrc.volume = 0.75f;
            nightmareCrySrc.Play();
        }

        // 3. Buka mata di dalam mimpi (fade from black)
        if (fadeBlackPanel != null)
        {
            float t = 0f;
            while (t < 0.8f)
            {
                t += Time.deltaTime;
                fadeBlackPanel.alpha = Mathf.Lerp(1f, 0f, t / 0.8f);
                yield return null;
            }
            fadeBlackPanel.alpha = 0f;
        }

        ShowMonologue(monologueNightmareRatihFire);

        // 4. Anwar berusaha berlari/meraih ke arah Ratih, namun api membesar & gagal menyelamatkan!
        float rushDuration = 3.2f;
        float rushElapsed = 0f;
        Vector3 rushStartPos = playerTransform != null ? playerTransform.position : Vector3.zero;
        Vector3 rushEndPos = rushStartPos + dreamForward * 2.2f;

        while (rushElapsed < rushDuration)
        {
            rushElapsed += Time.deltaTime;
            float t = rushElapsed / rushDuration;

            if (playerTransform != null)
            {
                Vector3 pos = Vector3.Lerp(rushStartPos, rushEndPos, Mathf.SmoothStep(0f, 1f, t));
                playerTransform.position = pos;
            }

            if (fireLight != null)
            {
                fireLight.intensity = 4.2f + Mathf.Sin(rushElapsed * 22f) * 1.4f + t * 3.0f;
            }

            if (playerCamera != null)
            {
                float shake = (0.04f + t * 0.12f);
                playerCamera.transform.localPosition = savedCamLocalPos + new Vector3(
                    (Mathf.PerlinNoise(rushElapsed * 35f, 1f) - 0.5f) * shake,
                    (Mathf.PerlinNoise(2f, rushElapsed * 35f) - 0.5f) * shake,
                    0f
                );
            }
            yield return null;
        }

        // Puncak gagal menyelamatkan: kilatan terang + suara kaget + blackout
        ShowMonologue(monologueNightmareRatihScream);
        StartCoroutine(DoLightningFlash());
        if (cliffChildScareSfx != null && audioSource != null)
        {
            audioSource.PlayOneShot(cliffChildScareSfx, 0.75f);
        }

        if (fadeBlackPanel != null)
        {
            fadeBlackPanel.gameObject.SetActive(true);
            float t = 0f;
            while (t < 0.45f)
            {
                t += Time.deltaTime;
                fadeBlackPanel.alpha = Mathf.Clamp01(t / 0.45f);
                yield return null;
            }
            fadeBlackPanel.alpha = 1f;
        }

        // 5. Bersihkan elemen mimpi & pulihkan suasana Desa Siang Hari
        Destroy(fireRingRoot);
        if (ratihObj != null)
        {
            ratihObj.transform.localScale = savedRatihScale;
            ratihObj.SetActive(false);
        }

        RenderSettings.ambientLight = savedAmbient;
        RenderSettings.ambientSkyColor = savedSky;
        RenderSettings.ambientEquatorColor = savedEquator;
        RenderSettings.ambientGroundColor = savedGround;
        RenderSettings.fog = savedFog;
        RenderSettings.fogColor = savedFogColor;
        RenderSettings.fogDensity = savedFogDensity;

        if (playerTransform != null)
        {
            playerTransform.position = savedPlayerPos;
            playerTransform.rotation = savedPlayerRot;
        }
        if (playerCamera != null)
        {
            playerCamera.transform.localPosition = savedCamLocalPos;
            playerCamera.transform.localRotation = savedCamLocalRot;
        }

        HideMonologue();
        yield return new WaitForSeconds(0.9f);

        // 6. Tersentak bangun dari tidur (fade from black cepat + monolog & objektif Bagian 3!)
        if (fadeBlackPanel != null)
        {
            float t = 0f;
            while (t < 0.75f)
            {
                t += Time.deltaTime;
                fadeBlackPanel.alpha = Mathf.Lerp(1f, 0f, t / 0.75f);
                yield return null;
            }
            fadeBlackPanel.alpha = 0f;
            fadeBlackPanel.gameObject.SetActive(false);
        }

        SetPlayerMovementActive(true);
        ShowMonologueAuto(monologueAfterNightmare, 5.5f);
        SetupVillagePart3CollectiblesAndNPCs();
    }

    /// <summary>
    /// BAGIAN 3: Menyiapkan 4 Karakter NPC Warga Desa + 4 Barang Warga (urutan bebas) +
    /// 1 Final Usable Object terkunci (`isObjectUnlocked = false`: Boneka dari Ibu Ratih).
    /// Sepenuhnya terpisah dari sistem Paper bawaan HorrorEyes!
    /// </summary>
    private void SetupVillagePart3CollectiblesAndNPCs()
    {
        if (hasSetupPart3Village) return;
        hasSetupPart3Village = true;

        // Tebalkan kabut asap gambut secara halus pasca mimpi api Ratih (meningkatkan tensi Bagian 3)
        if (enableDesaPeatFog)
        {
            if (KarthuliaAtmosphereController.Instance != null)
            {
                KarthuliaAtmosphereController.Instance.SetVillagePeatFog(true, 3.0f);
            }
            else
            {
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = desaClimaxFogColor;
                RenderSettings.fogDensity = desaClimaxFogDensity;
            }
            if (RenderSettings.skybox != null)
            {
                ApplyDesaSkyboxHazeParams(RenderSettings.skybox, true);
            }
        }

        if (storyCollectibleManager == null)
        {
            storyCollectibleManager = GetComponent<StoryCollectibleManager>();
            if (storyCollectibleManager == null)
            {
                storyCollectibleManager = gameObject.AddComponent<StoryCollectibleManager>();
            }
        }

        storyCollectibleManager.isObjectUnlocked = false;
        storyCollectibleManager.hasFinalUsableObject = false;

        GameObject rumahUtama = FindGameObjectIncludingInactive("Rumah_Warga_Desa");
        Vector3 villageCenter = rumahUtama != null ? rumahUtama.transform.position : new Vector3(400f, 6.3f, 85f);
        Terrain desaT = terrainDesa != null ? terrainDesa.GetComponent<Terrain>() : null;

        GameObject questRoot = new GameObject("Desa_Part3_StoryObjects");
        if (!cachedDesaObjects.Contains(questRoot)) cachedDesaObjects.Add(questRoot);

        // 1. Spawn 4 Karakter NPC Warga Desa yang masing-masing meminta tolong mencari barangnya (dialog dari Inspector)
        villageQuestNPCs.Clear();
        NPCWandererDialogue npcIbuSiti = SpawnVillageQuestNPC(
            "NPC_Warga_IbuSiti", ibuSitiDialogue.speakerName,
            villageCenter + new Vector3(6.5f, 0f, -10.0f), desaT, questRoot.transform,
            new Color(0.95f, 0.78f, 0.82f, 1f),
            ibuSitiDialogue.speechText,
            ibuSitiDialogue.choiceAText,
            ibuSitiDialogue.choiceAReply,
            ibuSitiDialogue.choiceBText,
            ibuSitiDialogue.choiceBReply
        );

        NPCWandererDialogue npcPakDarma = SpawnVillageQuestNPC(
            "NPC_Warga_PakDarma", pakDarmaDialogue.speakerName,
            villageCenter + new Vector3(-16.0f, 0f, -6.0f), desaT, questRoot.transform,
            new Color(0.78f, 0.88f, 0.78f, 1f),
            pakDarmaDialogue.speechText,
            pakDarmaDialogue.choiceAText,
            pakDarmaDialogue.choiceAReply,
            pakDarmaDialogue.choiceBText,
            pakDarmaDialogue.choiceBReply
        );

        NPCWandererDialogue npcBudi = SpawnVillageQuestNPC(
            "NPC_Warga_Budi", budiDialogue.speakerName,
            villageCenter + new Vector3(13.0f, 0f, 4.0f), desaT, questRoot.transform,
            new Color(0.76f, 0.82f, 0.96f, 1f),
            budiDialogue.speechText,
            budiDialogue.choiceAText,
            budiDialogue.choiceAReply,
            budiDialogue.choiceBText,
            budiDialogue.choiceBReply
        );

        NPCWandererDialogue npcMbahKarto = SpawnVillageQuestNPC(
            "NPC_Warga_MbahKarto", mbahKartoDialogue.speakerName,
            villageCenter + new Vector3(-9.0f, 0f, 12.0f), desaT, questRoot.transform,
            new Color(0.90f, 0.86f, 0.74f, 1f),
            mbahKartoDialogue.speechText,
            mbahKartoDialogue.choiceAText,
            mbahKartoDialogue.choiceAReply,
            mbahKartoDialogue.choiceBText,
            mbahKartoDialogue.choiceBReply
        );

        // 2. Buat 4 Regular StoryCollectibleItem (Urutan bebas)
        StoryCollectibleItem itemCincin = CreateStoryPropItem(
            "Item_CincinKawin", "cincin_kawin", "Cincin Kawin",
            "Ini Cincin Kawin milik Ibu Siti! Semoga beliau bisa tenang sekarang.",
            villageCenter + new Vector3(11.5f, 0f, -15.5f), desaT, questRoot.transform,
            PrimitiveType.Cylinder, new Vector3(0.22f, 0.06f, 0.22f), new Color(1.0f, 0.84f, 0.25f),
            new Color(1.0f, 0.88f, 0.35f), false
        );
        if (npcIbuSiti != null)
        {
            itemCincin.onCollected.AddListener(() =>
            {
                GlobalStoryFlags.SetFlag("ItemCollected_cincin_kawin", true);
                SetNPCGratefulDialogue(npcIbuSiti, ibuSitiDialogue.speakerName, ibuSitiDialogue.gratefulSpeechText);
            });
        }

        StoryCollectibleItem itemObat = CreateStoryPropItem(
            "Item_Obat", "obat", "Obat",
            "Ini Obat yang dicari Pak Darma! Satu urusan warga lagi sudah selesai.",
            villageCenter + new Vector3(-22.0f, 0f, 2.0f), desaT, questRoot.transform,
            PrimitiveType.Cube, new Vector3(0.28f, 0.32f, 0.20f), new Color(0.92f, 0.96f, 0.95f),
            new Color(0.45f, 1.0f, 0.72f), false
        );
        if (npcPakDarma != null)
        {
            itemObat.onCollected.AddListener(() =>
            {
                GlobalStoryFlags.SetFlag("ItemCollected_obat", true);
                SetNPCGratefulDialogue(npcPakDarma, pakDarmaDialogue.speakerName, pakDarmaDialogue.gratefulSpeechText);
            });
        }

        StoryCollectibleItem itemSepeda = CreateStoryPropItem(
            "Item_Sepeda", "sepeda", "Sepeda",
            "Ini Sepeda milik Budi! Akhirnya ketemu juga.",
            villageCenter + new Vector3(18.0f, 0f, 12.0f), desaT, questRoot.transform,
            PrimitiveType.Cube, new Vector3(0.95f, 0.65f, 0.28f), new Color(0.25f, 0.55f, 0.85f),
            new Color(0.45f, 0.78f, 1.0f), false
        );
        if (npcBudi != null)
        {
            itemSepeda.onCollected.AddListener(() =>
            {
                GlobalStoryFlags.SetFlag("ItemCollected_sepeda", true);
                SetNPCGratefulDialogue(npcBudi, budiDialogue.speakerName, budiDialogue.gratefulSpeechText);
            });
        }

        StoryCollectibleItem itemSurat = CreateStoryPropItem(
            "Item_SuratWasiat", "surat_wasiat", "Surat Wasiat",
            "Ini Surat Wasiat milik Mbah Karto! Semoga beliau tenang sekarang.",
            villageCenter + new Vector3(-14.0f, 0f, 19.0f), desaT, questRoot.transform,
            PrimitiveType.Cube, new Vector3(0.36f, 0.04f, 0.48f), new Color(0.96f, 0.91f, 0.76f),
            new Color(1.0f, 0.86f, 0.52f), false
        );
        if (npcMbahKarto != null)
        {
            itemSurat.onCollected.AddListener(() =>
            {
                GlobalStoryFlags.SetFlag("ItemCollected_surat_wasiat", true);
                SetNPCGratefulDialogue(npcMbahKarto, mbahKartoDialogue.speakerName, mbahKartoDialogue.gratefulSpeechText);
            });
        }

        // 3. Buat Item #5 (Task Akhir & Usable: Boneka dari Ibu Ratih — terkunci sampai isObjectUnlocked == true!)
        StoryCollectibleItem itemBonekaRatih = CreateStoryPropItem(
            "Item_BonekaIbuRatih", "boneka_ibu_ratih", "Boneka dari Ibu Ratih",
            "Ini Boneka dari Ibu Ratih! Aku harus segera menemui Ratih dan menyadarkannya!",
            villageCenter + new Vector3(2.5f, 0f, 22.0f), desaT, questRoot.transform,
            PrimitiveType.Capsule, new Vector3(0.28f, 0.36f, 0.28f), new Color(0.88f, 0.65f, 0.78f),
            new Color(0.65f, 0.85f, 1.0f), true
        );

        storyCollectibleManager.RegisterRegularItem(itemCincin);
        storyCollectibleManager.RegisterRegularItem(itemObat);
        storyCollectibleManager.RegisterRegularItem(itemSepeda);
        storyCollectibleManager.RegisterRegularItem(itemSurat);
        storyCollectibleManager.RegisterFinalLockedItem(itemBonekaRatih);

        storyCollectibleManager.onAnyItemCollected.RemoveListener(OnAnyStoryItemCollected);
        storyCollectibleManager.onAnyItemCollected.AddListener(OnAnyStoryItemCollected);

        storyCollectibleManager.onAllRegularItemsCollected.RemoveListener(OnAllFourVillageItemsCollected);
        storyCollectibleManager.onAllRegularItemsCollected.AddListener(OnAllFourVillageItemsCollected);

        storyCollectibleManager.onFinalObjectCollected.RemoveListener(OnRatihDollCollected);
        storyCollectibleManager.onFinalObjectCollected.AddListener(OnRatihDollCollected);

        ShowObjective("[!] " + missionObjectiveHelp4Villagers);
    }

    private NPCWandererDialogue SpawnVillageQuestNPC(
        string objName, string speakerName, Vector3 pos, Terrain desaT, Transform parent, Color tint,
        string speech, string choiceA, string replyA, string choiceB, string replyB)
    {
        GameObject clone = FindGameObjectIncludingInactive(objName);
        bool reusedExisting = clone != null;

        if (!reusedExisting)
        {
            if (villageStoryNPC == null) return null;
            if (desaT != null) pos.y = desaT.SampleHeight(pos) + desaT.transform.position.y;
            clone = Instantiate(villageStoryNPC.gameObject, pos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), parent);
            clone.name = objName;

            Renderer[] rends = clone.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rends.Length; i++)
            {
                if (rends[i].material != null && rends[i].material.HasProperty("_Color"))
                {
                    rends[i].material.color = tint;
                }
            }
        }

        clone.SetActive(true);
        if (!cachedDesaObjects.Contains(clone)) cachedDesaObjects.Add(clone);

        NPCWandererDialogue npc = clone.GetComponent<NPCWandererDialogue>();
        if (npc != null)
        {
            ApplyVillageCharacterScaleAndAnimator(npc, MeasurePakBayuHeight(), !reusedExisting);
            npc.stayInPlace = true;
            npc.skipSnapToGround = reusedExisting;
            npc.useCutsceneDialogueSystem = true;
            npc.disableDialogueModal = true;
            npc.enableTypingEffect = true;
            npc.lookAtPlayerWhileTalking = true;
            npc.triggerOnProximity = true;
            npc.triggerOnTouch = true;
            npc.triggerOnClick = true;
            npc.triggerDistance = 3.0f;
            npc.dialogueCooldown = 6f;
            npc.playerTransform = playerTransform;
            npc.onDialogueStart = new UnityEngine.Events.UnityEvent();
            npc.onDialogueEnd = new UnityEngine.Events.UnityEvent();
            // Pertahankan dialog yang sudah diatur di Inspector NPC jika ada (tidak menimpa edit user di Unity Editor)
            bool hasInspectorDialogues = reusedExisting && npc.dialogues != null && npc.dialogues.Count > 0;
            if (!hasInspectorDialogues)
            {
                npc.dialogues = new List<NPCWandererDialogue.DialogueLine>
                {
                    new NPCWandererDialogue.DialogueLine
                    {
                        speakerName = speakerName,
                        speechText = speech,
                        hasChoices = true,
                        choiceAText = choiceA,
                        choiceAReply = replyA,
                        choiceBText = choiceB,
                        choiceBReply = replyB
                    }
                };
            }
            villageQuestNPCs.Add(npc);
        }
        return npc;
    }

    private void SetNPCGratefulDialogue(NPCWandererDialogue npc, string speakerName, string gratefulLine)
    {
        if (npc == null) return;
        // Jika NPC sudah memiliki Event Dialogue Sets di Inspector (berbasis GlobalStoryFlags), biarkan sistem itu yang memilih dialognya
        if (npc.eventDialogueSets != null && npc.eventDialogueSets.Count > 0) return;

        npc.dialogues = new List<NPCWandererDialogue.DialogueLine>
        {
            new NPCWandererDialogue.DialogueLine
            {
                speakerName = speakerName,
                speechText = gratefulLine,
                hasChoices = true,
                choiceAText = npcGratefulChoiceAText,
                choiceAReply = npcGratefulChoiceAReply,
                choiceBText = npcGratefulChoiceBText,
                choiceBReply = npcGratefulChoiceBReply
            }
        };
    }

    private StoryCollectibleItem CreateStoryPropItem(
        string objName, string id, string displayName, string monologue,
        Vector3 pos, Terrain desaT, Transform parent,
        PrimitiveType shape, Vector3 scale, Color matColor, Color beaconColor, bool isFinalLocked)
    {
        // Prioritas: pakai objek StoryCollectibleItem yang sudah ditempatkan di Scene View / Unity Editor!
        GameObject existingObj = FindGameObjectIncludingInactive(objName);
        if (existingObj != null)
        {
            StoryCollectibleItem existingItem = existingObj.GetComponent<StoryCollectibleItem>();
            if (existingItem != null)
            {
                existingObj.SetActive(true);
                if (!cachedDesaObjects.Contains(existingObj)) cachedDesaObjects.Add(existingObj);
                return existingItem;
            }
        }

        if (desaT != null) pos.y = desaT.SampleHeight(pos) + desaT.transform.position.y + scale.y * 0.5f + 0.15f;

        GameObject go = GameObject.CreatePrimitive(shape);
        go.name = objName;
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = scale;

        Collider col = go.GetComponent<Collider>();
        if (col != null) col.isTrigger = true;

        Renderer r = go.GetComponent<Renderer>();
        if (r != null)
        {
            Shader sh = Shader.Find("Standard") ?? Shader.Find("Diffuse");
            Material mat = new Material(sh);
            mat.color = matColor;
            r.sharedMaterial = mat;
        }

        StoryCollectibleItem item = go.AddComponent<StoryCollectibleItem>();
        item.itemId = id;
        item.displayName = displayName;
        item.pickupMonologue = monologue;
        item.isFinalLockedObject = isFinalLocked;
        item.isUsableObject = isFinalLocked;
        item.autoPickupOnProximity = true;
        item.interactDistance = 2.5f;
        item.beaconColor = beaconColor;
        return item;
    }

    private void OnAnyStoryItemCollected(StoryCollectibleItem item)
    {
        if (item == null || storyCollectibleManager == null) return;

        if (!string.IsNullOrEmpty(item.pickupMonologue))
        {
            ShowMonologueAuto(item.pickupMonologue, 4.2f);
        }

        if (!item.isFinalLockedObject)
        {
            int done = storyCollectibleManager.GetCollectedRegularCount();
            int total = storyCollectibleManager.regularItems.Count;
            if (done < total)
            {
                ShowObjective($"[!] Bantu 4 warga desa & kumpulkan barang mereka ({done}/{total})");
            }
        }
    }

    private void OnAllFourVillageItemsCollected()
    {
        StartCoroutine(PlayDukunPersuadeRatihVisionSequence());
    }

    /// <summary>
    /// Fase 3B: Adegan kilas balik (Vision) saat Ratih dibujuk Sang Dukun membakar hutan
    /// dengan imbalan akan bertemu ibunya -> lalu membuka `isObjectUnlocked = true` (Boneka Ibu Ratih)
    /// dan memulai fase Ratih (Marah) mengejar Anwar!
    /// </summary>
    private IEnumerator PlayDukunPersuadeRatihVisionSequence()
    {
        SetPlayerMovementActive(false);

        if (fadeBlackPanel != null)
        {
            fadeBlackPanel.gameObject.SetActive(true);
            float t = 0f;
            while (t < 0.7f)
            {
                t += Time.deltaTime;
                fadeBlackPanel.alpha = Mathf.Clamp01(t / 0.7f);
                yield return null;
            }
            fadeBlackPanel.alpha = 1f;
        }

        ShowMonologue(monologueVisionIntro);
        yield return new WaitForSeconds(1.8f);

        ShowMonologue(monologueVisionDukun);
        yield return new WaitForSeconds(4.2f);

        ShowMonologue(monologueVisionRatih);
        yield return new WaitForSeconds(3.6f);

        ShowMonologue(monologueVisionAnwar);
        yield return new WaitForSeconds(3.4f);

        HideMonologue();

        // Buka item akhir via flag generik isObjectUnlocked = true!
        if (storyCollectibleManager != null)
        {
            storyCollectibleManager.UnlockFinalObject();
        }

        if (fadeBlackPanel != null)
        {
            float t = 0f;
            while (t < 0.65f)
            {
                t += Time.deltaTime;
                fadeBlackPanel.alpha = Mathf.Lerp(1f, 0f, t / 0.65f);
                yield return null;
            }
            fadeBlackPanel.alpha = 0f;
            fadeBlackPanel.gameObject.SetActive(false);
        }

        SetPlayerMovementActive(true);
        ShowObjective("[!] " + missionObjectiveFindRatihDoll);
        ShowMonologueAuto(monologueRatihChaseStart, 4.5f);

        // Mulai fase Ratih (Marah) mengejar Anwar
        StartCoroutine(RatihAngryChaseRoutine());
    }

    private void OnRatihDollCollected()
    {
        ShowObjective("[!] " + missionObjectiveCalmRatih);
        ShowMonologueAuto(monologueRatihDollFound, 4.5f);
    }

    /// <summary>
    /// Fase 3C: Ratih dalam wujud marah mengejar Anwar di desa sampai Anwar membawa Boneka Ibu Ratih
    /// dan mendekatinya untuk memicu Cutscene Penyadaran & Pengampunan Semua Warga.
    /// </summary>
    private IEnumerator RatihAngryChaseRoutine()
    {
        if (isRatihChasing || hasCompletedRatihEnding) yield break;
        isRatihChasing = true;

        GameObject ratihObj = FindGameObjectIncludingInactive("Ghost girl");
        if (ratihObj == null || playerTransform == null)
        {
            isRatihChasing = false;
            yield break;
        }

        Terrain desaT = terrainDesa != null ? terrainDesa.GetComponent<Terrain>() : null;
        Vector3 spawnPos = playerTransform.position - playerTransform.forward * 14f;
        if (desaT != null) spawnPos.y = desaT.SampleHeight(spawnPos) + desaT.transform.position.y;
        ratihObj.transform.position = spawnPos;
        ratihObj.SetActive(true);

        float scareCooldown = 0f;

        while (isRatihChasing && !hasCompletedRatihEnding && ratihObj != null && playerTransform != null)
        {
            if (scareCooldown > 0f) scareCooldown -= Time.deltaTime;

            Vector3 toPlayer = playerTransform.position - ratihObj.transform.position;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;

            if (dist > 0.2f)
            {
                Vector3 dir = toPlayer.normalized;
                Vector3 nextPos = ratihObj.transform.position + dir * (ratihChaseSpeed * Time.deltaTime);
                if (desaT != null) nextPos.y = desaT.SampleHeight(nextPos) + desaT.transform.position.y;
                ratihObj.transform.position = nextPos;
                ratihObj.transform.rotation = Quaternion.Slerp(ratihObj.transform.rotation, Quaternion.LookRotation(dir, Vector3.up), Time.deltaTime * 6f);
            }

            bool hasDoll = storyCollectibleManager != null && storyCollectibleManager.hasFinalUsableObject;

            if (hasDoll && dist <= 3.2f)
            {
                // Anwar menyerahkan Boneka Ibu Ratih -> Picu Klimaks Penyadaran & Kedatangan Semua Warga!
                isRatihChasing = false;
                StartCoroutine(PlayRatihForgivenessEndingSequence(ratihObj));
                yield break;
            }
            else if (!hasDoll && dist <= 1.75f && scareCooldown <= 0f)
            {
                // Terkena kejaran sebelum dapat boneka: sentakan kaget + Ratih mundur sedikit agar player tetap bisa lari
                scareCooldown = 3.5f;
                if (cliffChildScareSfx != null && audioSource != null) audioSource.PlayOneShot(cliffChildScareSfx, 0.8f);
                StartCoroutine(DoLightningFlash());
                ShowMonologueAuto(monologueRatihTooClose, 3.0f);

                Vector3 pushBack = ratihObj.transform.position - toPlayer.normalized * 6.5f;
                if (desaT != null) pushBack.y = desaT.SampleHeight(pushBack) + desaT.transform.position.y;
                ratihObj.transform.position = pushBack;
            }

            yield return null;
        }
    }

    /// <summary>
    /// BAGIAN 4: Klimaks Penyadaran Ratih dengan dialog Anwar + Kedatangan Semua Warga Desa Sei Gambut
    /// yang memberi tahu bahwa Ratih sudah dimaafkan, membebaskan Ratih & warga dari tumbal Sang Dukun.
    /// </summary>
    private IEnumerator PlayRatihForgivenessEndingSequence(GameObject ratihObj)
    {
        if (hasCompletedRatihEnding) yield break;
        hasCompletedRatihEnding = true;

        SetPlayerMovementActive(false);

        Terrain desaT = terrainDesa != null ? terrainDesa.GetComponent<Terrain>() : null;

        // Arahkan Ratih & Anwar saling berhadapan dengan jarak nyaman
        if (ratihObj != null && playerTransform != null)
        {
            Vector3 dirToRatih = ratihObj.transform.position - playerTransform.position;
            dirToRatih.y = 0f;
            if (dirToRatih.sqrMagnitude < 0.01f) dirToRatih = playerTransform.forward;
            dirToRatih.Normalize();

            Vector3 calmPos = playerTransform.position + dirToRatih * 2.6f;
            if (desaT != null) calmPos.y = desaT.SampleHeight(calmPos) + desaT.transform.position.y;
            ratihObj.transform.position = calmPos;
            ratihObj.transform.rotation = Quaternion.LookRotation(-dirToRatih, Vector3.up);
            playerTransform.rotation = Quaternion.LookRotation(dirToRatih, Vector3.up);
        }

        // 1. Dialog Anwar menyadarkan Ratih sambil menyerahkan Boneka Ibunya
        ShowMonologue(monologueClimaxAnwar1);
        yield return new WaitForSeconds(3.4f);

        ShowMonologue(monologueClimaxAnwar2);
        yield return new WaitForSeconds(4.2f);

        // 2. Kumpulkan seluruh warga Desa Sei Gambut datang mengelilingi Ratih!
        List<Transform> allVillagers = new List<Transform>();
        if (villageStoryNPC != null) allVillagers.Add(villageStoryNPC.transform);
        if (villageHeadNPC != null) allVillagers.Add(villageHeadNPC.transform);
        for (int i = 0; i < villageQuestNPCs.Count; i++)
        {
            if (villageQuestNPCs[i] != null) allVillagers.Add(villageQuestNPCs[i].transform);
        }

        if (ratihObj != null && allVillagers.Count > 0)
        {
            Vector3 center = ratihObj.transform.position;
            for (int i = 0; i < allVillagers.Count; i++)
            {
                float angle = Mathf.Lerp(-110f, 110f, allVillagers.Count > 1 ? (float)i / (allVillagers.Count - 1) : 0.5f);
                Vector3 dirFromRatih = Quaternion.Euler(0f, angle, 0f) * (-ratihObj.transform.forward);
                Vector3 vPos = center + dirFromRatih * 3.4f;
                if (desaT != null) vPos.y = desaT.SampleHeight(vPos) + desaT.transform.position.y;
                allVillagers[i].gameObject.SetActive(true);
                allVillagers[i].position = vPos;
                Animator vAnim = allVillagers[i].GetComponentInChildren<Animator>(true);
                if (vAnim != null)
                {
                    SetAnimatorBoolSafe(vAnim, "Sit", false);
                    SetAnimatorBoolSafe(vAnim, "Walk", false);
                }
                Vector3 lookDir = center - vPos;
                lookDir.y = 0f;
                if (lookDir.sqrMagnitude > 0.01f) allVillagers[i].rotation = Quaternion.LookRotation(lookDir.normalized, Vector3.up);
            }
        }

        // 3. Dialog pengampunan dari Pak Kepala Desa & seluruh warga desa
        ShowMonologue(monologueClimaxVillageHead);
        yield return new WaitForSeconds(4.2f);

        ShowMonologue(monologueClimaxVillagers);
        yield return new WaitForSeconds(4.2f);

        ShowMonologue(monologueClimaxRatih);
        yield return new WaitForSeconds(4.0f);

        // 4. Transisi hangat selesai desa (siap disambungkan ke Tahap 4: Epilog Ruangan Ritual!)
        if (fadeBlackPanel != null)
        {
            fadeBlackPanel.gameObject.SetActive(true);
            float t = 0f;
            while (t < 1.5f)
            {
                t += Time.deltaTime;
                fadeBlackPanel.alpha = Mathf.Clamp01(t / 1.5f);
                yield return null;
            }
            fadeBlackPanel.alpha = 1f;
        }

        HideObjective();
        ShowMonologue(monologueEndingReturnRealWorld);
        yield return new WaitForSeconds(3.5f);
        HideMonologue();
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
        // Reset flag global sesi chapter saat scene baru dimulai
        GlobalStoryFlags.SetFlag(GlobalStoryFlags.HasTalkedToVillageHead, false);
        GlobalStoryFlags.SetFlag("HasFinishedVillageDinner", false);
        GlobalStoryFlags.SetFlag("HasVillageNightLantern", false);
        GlobalStoryFlags.SetFlag("HasFoundDroppedHT", false);
        GlobalStoryFlags.SetFlag(GlobalStoryFlags.HasTalkedToVillageFarmer, false);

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
                ShowObjective("[!] " + missionObjectiveMeetPakBayuAtTent);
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
                    if (!sawCheckDialogue) HideObjective();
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
        if (pakBayuDialogues != null && pakBayuDialogues.Count > 0)
        {
            return new List<NPCWandererDialogue.DialogueLine>(pakBayuDialogues);
        }
        return new List<NPCWandererDialogue.DialogueLine>();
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

                // Pertahankan steps yang sudah diedit di Unity Inspector; hanya isi default jika masih kosong
                if (pakBayuCheckCutscene.steps == null || pakBayuCheckCutscene.steps.Count == 0)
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
                bool partnerHasInspectorDialogues = partnerShiftNpc.dialogues != null && partnerShiftNpc.dialogues.Count > 0;
                if (!partnerHasInspectorDialogues && pakBayuDialogues != null && pakBayuDialogues.Count > 0)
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
            pakBayuHTCutscene.audioSource.pitch = 1f;
            pakBayuHTCutscene.audioSource.mute = false;
            pakBayuHTCutscene.audioSource.bypassReverbZones = true;
            pakBayuHTCutscene.lockPlayer = lockPlayerDuringPakBayuHT;
            if (pakBayuHTCutscene.steps == null || pakBayuHTCutscene.steps.Count == 0)
            {
                pakBayuHTCutscene.steps = BuildPakBayuHTSteps();
            }

            AudioClip staticClip = pakBayuHTStaticClip != null ? pakBayuHTStaticClip : CreateProceduralRadioStaticClip();
            for (int i = 0; i < pakBayuHTCutscene.steps.Count; i++)
            {
                var st = pakBayuHTCutscene.steps[i];
                if (st != null && IsAudioClipMissingOrEmpty(st.audioClip))
                {
                    st.audioClip = staticClip;
                    st.audioVolume = i == 0 ? 0.85f : (st.isNpcSpeaker ? 0.68f : 0.50f);
                }
            }
            if (IsAudioClipMissingOrEmpty(pakBayuHTCutscene.choiceSelectAudio))
            {
                pakBayuHTCutscene.choiceSelectAudio = staticClip;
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
        HideObjective();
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

        // Pastikan kontrol player & fokus UI selalu pulih sempurna setelah dialog HT Pak Bayu selesai
        SetPlayerMovementActive(true);
        if (playerController != null)
        {
            playerController.locked = false;
            playerController.lockMovementOnly = false;
            playerController.enabled = true;
        }
        if (UnityEngine.EventSystems.EventSystem.current != null)
        {
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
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
        HideObjective();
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

        // Aktifkan gundukan longsor (beserta Trigger_Cek_PakBayu_Longsor), munculkan Gunting Rantai, & sembunyikan Pak Bayu yang tertimbun
        if (landslideBlockerObject != null)
        {
            landslideBlockerObject.SetActive(true);
        }
        if (cutterItemObject == null)
        {
            cutterItemObject = FindGameObjectIncludingInactive("Item_Cutter_Kemah");
        }
        if (cutterItemObject != null)
        {
            cutterItemObject.SetActive(true);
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

    /// <summary>
    /// Menonaktifkan AudioReverbZone preset Psychotic (decay 7.56 detik) yang menempel di Main Camera
    /// serta pre-warm audio SFX & procedural clip agar tidak pernah telat/delay saat event terpicu.
    /// </summary>
    private void FixSceneAudioLatencyAndReverb()
    {
        AudioReverbZone[] reverbZones = FindObjectsByType<AudioReverbZone>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < reverbZones.Length; i++)
        {
            AudioReverbZone rz = reverbZones[i];
            if (rz == null) continue;
            bool attachedToCamera = playerCamera != null && rz.transform.IsChildOf(playerCamera.transform);
            if (attachedToCamera || rz.reverbPreset == AudioReverbPreset.Psychotic || rz.reverbPreset == AudioReverbPreset.Dizzy || rz.decayTime > 3.0f)
            {
                rz.enabled = false;
                rz.gameObject.SetActive(false);
            }
        }

        if (audioSource != null)
        {
            audioSource.pitch = 1f;
            audioSource.spatialBlend = 0f;
            audioSource.bypassReverbZones = true;
        }

        // Preload audio data agar SFX MP3 tidak mengalami delay saat pertama kali diputar
        AudioClip[] clipsToPreload = { weepingSound, cliffChildScareSfx, partnerScreamSound, partnerGroanSound, thunderSound, rainLoopSound, landslideSound, chainUnlockSound, pakBayuHTStaticClip };
        for (int i = 0; i < clipsToPreload.Length; i++)
        {
            AudioClip c = clipsToPreload[i];
            if (c != null && c.loadState == AudioDataLoadState.Unloaded)
            {
                c.LoadAudioData();
            }
        }

        // Pre-generate fallback procedural clips di awal agar tidak bikin lag/telat saat badai atau jurang terpicu
        if (thunderSound == null) thunderSound = CreateProceduralThunderClip();
        if (landslideSound == null) landslideSound = CreateProceduralLandslideClip();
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

        // Pertahankan posisi & rotasi Flashlight Item 100% sesuai yang diatur USER di Scene View (jangan dipindahkan paksa ke atas Box_Senter_PosBlok2!)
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
        cachedDesaObjects.Remove(kunti3D);
        // Sementara diparkir & dinonaktifkan terlebih dahulu — nantinya menjadi Ratih (Marah) yang mengejar Anwar
        // SETELAH 4 barang warga terkumpul dan SEBELUM Anwar mendapatkan item ke-5 (Boneka Ibu Ratih).
        kunti3D.SetActive(false);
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

        // Beri suara kresek HT (pakBayuHTStaticClip atau kresek prosedural 8kHz) di setiap baris transmisi HT & saat membalas pilihan
        if (openingHTCutscene != null && openingHTCutscene.steps != null)
        {
            if (openingHTCutscene.audioSource != null)
            {
                openingHTCutscene.audioSource.spatialBlend = 0f;
                openingHTCutscene.audioSource.pitch = 1f;
                openingHTCutscene.audioSource.mute = false;
                openingHTCutscene.audioSource.bypassReverbZones = true;
            }
            AudioClip staticClip = pakBayuHTStaticClip != null ? pakBayuHTStaticClip : CreateProceduralRadioStaticClip();
            for (int i = 0; i < openingHTCutscene.steps.Count; i++)
            {
                var st = openingHTCutscene.steps[i];
                if (st != null && IsAudioClipMissingOrEmpty(st.audioClip))
                {
                    st.audioClip = staticClip;
                    st.audioVolume = (i == 0 || i == 3) ? 0.82f : (st.isNpcSpeaker ? 0.62f : 0.48f);
                }
            }
            if (IsAudioClipMissingOrEmpty(openingHTCutscene.choiceSelectAudio))
            {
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

        // Pertahankan steps Opening HT yang sudah diedit di Unity Inspector; hanya isi default jika masih kosong
        if (ctrl.steps != null && ctrl.steps.Count > 0)
            return;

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
                fallingCreditsSubText.alignment = TextAnchor.UpperCenter;
                fallingCreditsSubText.horizontalOverflow = HorizontalWrapMode.Wrap;
                fallingCreditsSubText.verticalOverflow = VerticalWrapMode.Overflow;
                fallingCreditsSubText.color = new Color(0.88f, 0.88f, 0.88f, 1f);
                fallingCreditsSubText.raycastTarget = false;

                RectTransform rt = fallingCreditsSubText.rectTransform;
                rt.anchorMin = new Vector2(0.08f, 0.14f);
                rt.anchorMax = new Vector2(0.92f, 0.55f);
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
        float speedMult = Mathf.Max(0.5f, cliffFallSpeedMultiplier);
        float speedFactor = Mathf.Lerp(1f, Mathf.Clamp(cliffCreditsSlowMoFactor, 0.05f, 1f), slowMoBlend) * speedMult;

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
        float speedMult = Mathf.Max(0.5f, cliffFallSpeedMultiplier);
        float impactDur = Mathf.Max(0.35f, cliffInitialImpactDuration / speedMult);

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

        // 1. Kilat petir + suara guntur menggelegar (persis seperti Trigger Hujan/Badai, tanpa suara screamer)
        StartCoroutine(DoLightningFlash());
        if (thunderSound == null) thunderSound = CreateProceduralThunderClip();
        if (thunderSound != null && audioSource != null)
        {
            audioSource.spatialBlend = 0f;
            audioSource.volume = 1f;
            audioSource.PlayOneShot(thunderSound, 1.0f);
        }

        // Kunci pose animator agar Ghost Girl berdiri diam membeku (tidak bergoyang)
        float prevAnimSpeed = 1f;
        if (ghostAnim != null)
        {
            prevAnimSpeed = ghostAnim.speed;
            ghostAnim.speed = 0f;
        }

        ShowMonologue(monologueCliff);

        // 2. Muncul dekat tepat di depan wajah Anwar dalam posisi diam kaku (tanpa goyangan)
        Quaternion shockBaseLocalRot = camTr.localRotation;
        Vector3 finalGhostPos = (camPos + camForward * closeDist) - faceOffsetFromRoot;
        spawnedCliffChildGhost.transform.position = finalGhostPos;
        spawnedCliffChildGhost.transform.rotation = facingAnwarRot;
        camTr.localPosition = camOriginalLocalPos;
        camTr.localRotation = shockBaseLocalRot;

        // 3. Tahan wajah Ghost Girl diam membeku diterangi kilatan petir sebelum lenyap & jatuh ke jurang
        float holdDuration = Mathf.Max(0.45f, cliffChildScareDuration);
        float holdElapsed = 0f;
        while (holdElapsed < holdDuration)
        {
            holdElapsed += Time.deltaTime;
            float fadeT = holdElapsed / holdDuration;

            spawnedCliffChildGhost.transform.position = finalGhostPos;
            spawnedCliffChildGhost.transform.rotation = facingAnwarRot;

            if (cliffChildTempFaceLight != null)
            {
                cliffChildTempFaceLight.intensity = Mathf.Lerp(4.8f, 1.5f, fadeT);
            }
            yield return null;
        }

        // 4. Lenyapkan hantu, pulihkan animator & nearClipPlane, & matikan lampu sesaat tepat sebelum jatuh ke jurang
        if (ghostAnim != null)
        {
            ghostAnim.speed = prevAnimSpeed;
        }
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
        HideObjective();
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

        // 3. Kamera menunduk cepat melihat jurang sesaat setelah jumpscare (default 0.50 detik) sambil tanah mulai amblas
        if (playerCamera != null)
        {
            initialCameraRotation = playerCamera.transform.localRotation;
            Quaternion targetLookDown = Quaternion.Euler(lookDownAngle, initialCameraRotation.eulerAngles.y, 0f);

            float lookElapsed = 0f;
            float quickLookDuration = Mathf.Clamp(cliffLookDownDuration, 0.15f, 2.0f);
            float speedMult = Mathf.Max(0.5f, cliffFallSpeedMultiplier);
            while (lookElapsed < quickLookDuration)
            {
                lookElapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, lookElapsed / quickLookDuration);
                playerCamera.transform.localRotation = Quaternion.Slerp(initialCameraRotation, targetLookDown, t);

                // Mulai meluncur sedikit di paruh akhir menunduk agar transisi ke jatuh terasa langsung & mendadak
                if (t > 0.55f && playerTransform != null)
                {
                    float slip = (t - 0.55f) / 0.45f;
                    playerTransform.position += (Vector3.down * (cliffFallSpeed * 0.45f * slip * speedMult) +
                                                 playerTransform.forward * (cliffFallForwardSpeed * 0.45f * slip * speedMult)) * Time.deltaTime;
                }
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
            // Mode klasik: jatuh lebih cepat (~2.6 detik) lalu blackout
            float speedMult = Mathf.Max(0.5f, cliffFallSpeedMultiplier);
            float fallDuration = Mathf.Max(1.6f, 4.4f / speedMult);
            float fadeStart = fallDuration * 0.55f;
            float fadeLen = Mathf.Max(0.4f, fallDuration - fadeStart);
            float fallElapsed = 0f;

            while (fallElapsed < fallDuration)
            {
                fallElapsed += Time.deltaTime;
                float tFall = fallElapsed / fallDuration;

                if (playerTransform != null)
                {
                    playerTransform.position += (Vector3.down * (cliffFallSpeed * speedMult) + playerTransform.forward * (cliffFallForwardSpeed * speedMult)) * Time.deltaTime;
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

                if (fallElapsed >= fadeStart && fadeBlackPanel != null)
                {
                    if (!fadeBlackPanel.gameObject.activeSelf) fadeBlackPanel.gameObject.SetActive(true);
                    fadeBlackPanel.alpha = Mathf.Clamp01((fallElapsed - fadeStart) / fadeLen);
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
        RemoveFlashlightAfterCliffFall(); // Senter ikut hilang/rusak saat jatuh dari tebing
        currentStoryStep = KarthuliaStoryStep.Step2_Desa_BertemuPetani;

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
        ShowMonologue(monologueWakeUpHouse);
        yield return StartCoroutine(FadeBlack(0.22f, 0.50f, 0.6f)); // Flutter kedip cepat
        yield return new WaitForSeconds(0.3f);

        // --- KEDIPAN 3 & BANGKIT PERLAHAN: Mata membuka penuh dan kamera tegak secara lembut ---
        Coroutine camRiseRoutine = StartCoroutine(SmoothCameraRise(2.2f));
        yield return StartCoroutine(FadeBlack(0.50f, 0f, 1.8f)); // Terbuka jernih sempurna!
        yield return camRiseRoutine;

        // Bersihkan monolog manual ("Kepalaku sakit sekali...") agar teks berikutnya otomatis hilang setelah beberapa detik
        HideMonologue();
        ShowMonologueAuto(monologueWakeUpSaved, 4.5f);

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
        if (string.IsNullOrEmpty(text))
        {
            HideObjective();
            return;
        }
        if (objectiveText != null)
        {
            string localized = text;
            if (text.StartsWith("[!] "))
            {
                localized = "[!] " + LocalizationManager.Get(text.Substring(4));
            }
            else
            {
                localized = LocalizationManager.Get(text);
            }
            objectiveText.text = localized;
            objectiveText.gameObject.SetActive(true);
        }
    }

    private void HideObjective()
    {
        if (objectiveText != null)
        {
            objectiveText.text = "";
            objectiveText.gameObject.SetActive(false);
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
        clip.hideFlags = HideFlags.DontSave;
        clip.SetData(samples, 0);
        return clip;
    }

    private static bool IsAudioClipMissingOrEmpty(AudioClip clip)
    {
        return clip == null || clip.samples <= 0 || clip.length <= 0.01f;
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
        if (pts.Count >= 2)
        {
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

        // Gambar juga Gizmos jalur Waypoints_Petani_Ke_KepalaDesa (Hijau Zamrud)
        List<Vector3> farmerPts = new List<Vector3>();
        if (villageStoryNPC != null) farmerPts.Add(villageStoryNPC.transform.position);
        if (farmerEscortWaypoints != null)
        {
            for (int i = 0; i < farmerEscortWaypoints.Count; i++)
            {
                if (farmerEscortWaypoints[i] != null) farmerPts.Add(farmerEscortWaypoints[i].position);
            }
        }
        if (villageHeadNPC != null) farmerPts.Add(villageHeadNPC.transform.position);

        if (farmerPts.Count >= 2)
        {
            Color farmerLineColor = new Color(0.25f, 0.95f, 0.45f, 0.95f);
            for (int i = 0; i < farmerPts.Count; i++)
            {
                Vector3 p = farmerPts[i] + Vector3.up * 0.5f;
                bool isEndpoint = (i == 0 || i == farmerPts.Count - 1);
                Gizmos.color = isEndpoint ? new Color(1f, 0.85f, 0.15f, 0.95f) : farmerLineColor;
                Gizmos.DrawSphere(p, isEndpoint ? 0.36f : 0.28f);
                if (i + 1 < farmerPts.Count)
                {
                    Vector3 next = farmerPts[i + 1] + Vector3.up * 0.5f;
                    Gizmos.color = farmerLineColor;
                    Gizmos.DrawLine(p, next);
                }
            }
        }
    }
    #endregion
}
