using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class NPCWandererDialogue : MonoBehaviour
{
    [System.Serializable]
    public class DialogueLine
    {
        public string speakerName = "Sosok Misterius";
        [TextArea(2, 4)]
        public string speechText = "Tolong... jangan tinggalkan aku sendirian di sini...";
        [TextArea(2, 4)]
        public string playerThought = "Siapa orang ini? Kenapa dia bisa berada di tempat terkutuk seperti ini...?";
        public Sprite portraitImage;
        public AudioClip voiceClip;

        [Header("Pilihan Dialog Player (2 Opsi)")]
        public bool hasChoices = false;
        public string choiceAText = "";
        [TextArea(2, 4)]
        public string choiceAReply = "";
        public string choiceBText = "";
        [TextArea(2, 4)]
        public string choiceBReply = "";
    }

    public enum DialogueSequence
    {
        Sequential,
        Random,
        OnceOnly
    }

    [Header("=== MOVEMENT MODE ===")]
    [Tooltip("Centang untuk rute Waypoint teratur. Kosongkan untuk jalan acak (Random Walk).")]
    public bool useWaypoints = false;

    [Tooltip("Daftar titik waypoint jika useWaypoints dicentang.")]
    public Transform[] waypoints;
    public bool loopWaypoints = true;
    public float waypointStoppingDistance = 0.8f;

    [Header("=== MODE WARGA DESA ===")]
    [Tooltip("Centang jika ingin NPC berdiri diam di posisinya. Kosongkan jika ingin NPC berjalan santai di sekitar area.")]
    public bool stayInPlace = false;
    [Tooltip("Jangan tarik Y ke terrain saat Start (berguna untuk NPC yang duduk di atas gubuk/kursi)")]
    public bool skipSnapToGround = false;

    [Header("=== RANDOM WANDER (Jika useWaypoints = False) ===")]
    [Tooltip("Radius area jalan santai di sekitar titik awal.")]
    public float wanderRadius = 3.0f;

    [Header("=== MOVEMENT SETTINGS ===")]
    [Tooltip("Kecepatan jalan santai.")]
    public float moveSpeed = 0.8f;
    [Tooltip("Waktu berdiri santai di tiap titik sebelum melangkah lagi.")]
    public float waitTimeAtPoint = 4.0f;
    public float rotationSpeed = 3.0f;

    [Header("=== WARGA / INTERACTION SETTINGS ===")]
    [Tooltip("Jika dicentang, warga berhenti sejenak saat pemain sangat dekat. Kosongkan agar warga tetap berjalan seperti biasa.")]
    public bool stopWhenPlayerNear = false;
    public float stopNearPlayerDistance = 2.5f;

    [Header("=== ANIMATION ===")]
    public Animator animator;
    public string walkBoolParameter = "Walk";

    [Header("=== MODAL / SUBTITLE TANPA MODAL ===")]
    [Tooltip("Jika aktif, dialog NPC dijalankan lewat GlobalCutsceneController (box pilihan 100% sama dengan dialog HT Komandan Pos).")]
    public bool useCutsceneDialogueSystem = true;
    [Tooltip("Aktifkan efek mengetik (typewriter) pada dialog NPC. Default nonaktif agar teks langsung tampil penuh.")]
    public bool enableTypingEffect = false;
    [Tooltip("Kecepatan efek mengetik per karakter (detik), hanya dipakai jika Enable Typing Effect aktif.")]
    public float typingSpeed = 0.03f;

    [Tooltip("Centang agar kotak modal tidak muncul (HANYA TEKS SAJA: Warga Desa warna Kuning Jeruk, Player warna Putih).")]
    public bool disableDialogueModal = true;
    public Color npcTextColor = new Color(1f, 0.58f, 0.0f, 1f);
    public Color playerTextColor = Color.white;

    [Header("=== PLAYER INTERACTION / TRIGGER ===")]
    [Tooltip("Jarak deteksi otomatis pemain (mendekat / menyentuh).")]
    public float triggerDistance = 3.2f;
    public bool triggerOnProximity = true;
    public bool triggerOnTouch = true;
    public bool triggerOnClick = true;
    public float dialogueCooldown = 4f;
    public float leaveDistanceToResume = 5.5f;
    public Transform playerTransform;

    [SerializeField, HideInInspector]
    private bool proximityDefaultApplied = false;
    [SerializeField, HideInInspector]
    private bool mabokSetupApplied_v4 = false;
    [SerializeField, HideInInspector]
    private bool subtitleModeDefaultApplied_v5 = false;

    [Header("=== LOOK AT PLAYER ===")]
    public bool lookAtPlayerWhileTalking = true;
    public float lookAtTurnSpeed = 5f;

    [Header("=== DYNAMIC DIALOGUE ===")]
    public DialogueSequence sequenceMode = DialogueSequence.Sequential;
    public List<DialogueLine> dialogues = new List<DialogueLine>();

    [Header("=== AUDIO ===")]
    public AudioSource audioSource;

    [Header("=== EVENTS ===")]
    public UnityEvent onDialogueStart;
    public UnityEvent onDialogueEnd;

    // Internal State
    private NavMeshAgent agent;
    private int currentWaypointIndex = 0;
    private int currentDialogueIndex = 0;
    private float waitTimer = 0f;
    private float cooldownTimer = 0f;
    private bool isTalking = false;
    private bool isWaiting = false;
    [HideInInspector] public Vector3 currentDestination;
    [HideInInspector] public Vector3 initialSpawnPosition;

    [Header("=== GROUND WALK (tanpa NavMesh) ===")]
    [Tooltip("Kecepatan animasi jalan (1 = normal). Turunkan jika kaki terlihat 'meluncur'.")]
    public float walkAnimSpeed = 1.0f;
    [Tooltip("Jarak minimum titik tujuan baru dari posisi NPC.")]
    public float minStepDistance = 1.0f;

    // true = pakai NavMeshAgent (jika scene punya NavMesh). false = jalan manual mengikuti tanah Terrain.
    private bool useNavMesh = false;
    private bool isMovingThisFrame = false;
    private Collider[] ownColliders;

    // UI Subtitle Tanpa Modal (Warga Desa = Kuning Jeruk, Player = Putih)
    private Canvas subtitleCanvas;
    private GameObject subtitleContainerObj;
    private Text npcSubtitleText;
    private Text playerSubtitleText;
    private Text nextSubtitleText;
    private GameObject nextButtonObj;
    private Coroutine pulseNextCoroutine;
    private int dialogueStartFrame = -1;
    private int lastAdvanceFrame = -1;
    private bool waitingForChoice = false;
    private bool showingChoiceReply = false;
    private Coroutine choiceReplyCoroutine;
    private bool cursorUnlockedForChoice = false;
    private CursorLockMode prevCursorLockState;
    private bool prevCursorVisible;
    private PlayerController cachedPlayerController;
    private GlobalCutsceneController npcCutsceneController;
    private Coroutine npcCutsceneWatchCoroutine;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (audioSource == null) audioSource = GetComponent<AudioSource>();

        if (!proximityDefaultApplied || !mabokSetupApplied_v4 || !subtitleModeDefaultApplied_v5)
        {
            disableDialogueModal = true; // Default: Tanpa kotak modal, hanya teks subtitle
            npcTextColor = new Color(1f, 0.58f, 0.0f, 1f); // Kuning Jeruk
            playerTextColor = Color.white;                 // Putih
            triggerOnProximity = true;
            triggerOnTouch = true;
            triggerOnClick = true;
            if (triggerDistance < 3.0f) triggerDistance = 3.2f;
            if (leaveDistanceToResume <= triggerDistance + 1.0f) leaveDistanceToResume = triggerDistance + 2.3f;
            stayInPlace = false;
            stopWhenPlayerNear = false;
            wanderRadius = 5.0f;
            moveSpeed = 0.9f;
            waitTimeAtPoint = 0.2f;
            minStepDistance = 2.0f;
            proximityDefaultApplied = true;
            mabokSetupApplied_v4 = true;
            subtitleModeDefaultApplied_v5 = true;
        }

        NormalizeChildHierarchy();
        ownColliders = GetComponentsInChildren<Collider>(true);
        initialSpawnPosition = transform.position;

        EnsureWargaDialogues();
    }

    // Pastikan visual mabok-man terpasang dan berada tepat di pusat pivot NPC (0,0,0),
    // bukan terpaut puluhan meter dari parent yang menyebabkan efek mengayun/menghindar saat rotasi.
    public void NormalizeChildHierarchy()
    {
#if UNITY_EDITOR
        if (GetComponentInChildren<SkinnedMeshRenderer>(true) == null)
        {
            GameObject psxPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CUSTOM/Scenes/Karthulia/Character/PSX_NPCs/Character_01.fbx");
            Material psxMat = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/CUSTOM/Scenes/Karthulia/Character/PSX_NPCs/Materials/M_PSX_Warga.mat");
            RuntimeAnimatorController humanoidCtrl = UnityEditor.AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/CUSTOM/Scenes/Karthulia/Character/PSX_NPCs/PSX_NPC_Humanoid.controller");
            if (psxPrefab != null)
            {
                Transform[] oldChildren = GetComponentsInChildren<Transform>(true);
                for (int i = oldChildren.Length - 1; i >= 0; i--)
                {
                    Transform c = oldChildren[i];
                    if (c == null || c == transform) continue;
                    if (c.name == "Capsule" || c.name == "Model_Character" || c.name == "Model_Character_Placeholder" || c.name == "mabok-man")
                    {
                        if (Application.isPlaying) Destroy(c.gameObject);
                        else DestroyImmediate(c.gameObject);
                    }
                }

                GameObject inst = Instantiate(psxPrefab, transform);
                inst.name = "Character_01";
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.identity;
                inst.transform.localScale = Vector3.one;

                if (psxMat != null)
                {
                    foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
                    {
                        if (r != null) r.sharedMaterial = psxMat;
                    }
                }

                animator = inst.GetComponent<Animator>();
                if (animator == null) animator = inst.AddComponent<Animator>();
                if (humanoidCtrl != null) animator.runtimeAnimatorController = humanoidCtrl;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.applyRootMotion = false;
            }
        }
#endif

        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (animator != null && animator.transform != transform)
        {
            if (animator.transform.localPosition.sqrMagnitude > 0.25f)
            {
                animator.transform.localPosition = Vector3.zero;
                animator.transform.localRotation = Quaternion.identity;
            }
        }
    }

    void IgnorePlayerCollisions()
    {
        if (playerTransform == null || ownColliders == null) return;
        Collider[] playerCols = playerTransform.GetComponentsInChildren<Collider>(true);
        if (playerCols == null) return;

        foreach (var myCol in ownColliders)
        {
            if (myCol == null || !myCol.enabled) continue;
            foreach (var pCol in playerCols)
            {
                if (pCol == null || !pCol.enabled || myCol == pCol) continue;
                Physics.IgnoreCollision(myCol, pCol, true);
            }
        }
    }

    public void EnsureWargaDialogues()
    {
        if (dialogues == null) dialogues = new List<DialogueLine>();
        bool needsWarga = dialogues.Count == 0 ||
                          dialogues[0].speakerName.Contains("Misterius") ||
                          dialogues[0].speakerName.Contains("Anak Kecil");

        // Upgrade otomatis dialog default Warga Desa lama agar sinkron dengan alur Petugas Perhutani & Time-Slip 1997
        bool needsChoiceUpgrade = !needsWarga &&
                                  dialogues.Count == 4 &&
                                  dialogues[0].speakerName == "Warga Desa" &&
                                  (dialogues[0].speechText.Contains("Karthulia") || dialogues[0].speechText.Contains("tebing hutan tadi"));

        if (needsWarga || needsChoiceUpgrade)
        {
            dialogues.Clear();
            dialogues.Add(new DialogueLine
            {
                speakerName = "Warga Desa",
                speechText = "Syukurlah! Bapak dari Perhutani akhirnya datang juga! Tadi kami menemukan Bapak pingsan di bawah tebing dekat ladang gambut.",
                playerThought = "Tunggu... kenapa mereka mengira aku petugas bantuan yang mereka tunggu?",
                hasChoices = true,
                choiceAText = "Terima kasih sudah menolong saya. Sebenarnya ini desa apa, Pak?",
                choiceAReply = "Ini Desa Sei Gambut, Pak Petugas. Sudah seminggu kami mengirim surat minta bantuan masker dan pemadam ke kecamatan, tapi baru Bapak yang sampai kemari.",
                choiceBText = "Tunggu... sekarang tanggal dan tahun berapa, Pak? Kenapa di sini siang hari?",
                choiceBReply = "Bapak pasti masih pusing habis jatuh... ini bulan Oktober 1997. Langit memang terasa aneh sejak asap kebakaran gambut menutupi lembah ini."
            });
            dialogues.Add(new DialogueLine
            {
                speakerName = "Warga Desa",
                speechText = "Api di sisi barat rimba makin mendekat tiap sore, Pak. Anak-anak mulai sesak napas, tapi jalan keluar lewat hutan sudah tertutup asap tebal.",
                playerThought = "Oktober 1997?! Berarti... aku benar-benar terlempar ke masa lalu sebelum desa ini habis terbakar!",
                hasChoices = true,
                choiceAText = "Pak, semua warga harus segera dievakuasi! Kebakaran besar akan melanda desa ini!",
                choiceAReply = "Kami juga ingin pergi, Pak Petugas... tapi gerbang utama keluar desa dikunci sejak semalam, dan truk evakuasi yang dijanjikan tidak pernah datang.",
                choiceBText = "Apa ada radio komunikasi atau telepon di desa ini untuk menghubungi Pos Induk?",
                choiceBReply = "Di desa ini tidak ada listrik maupun telepon, Pak. Surat terakhir kami ke kecamatan pun tidak pernah dibalas."
            });
            dialogues.Add(new DialogueLine
            {
                speakerName = "Warga Desa",
                speechText = "Kalau Bapak mau memeriksa gerbang keluar desa, tolong hati-hati. Sejak kabut asap menebal, sering terdengar suara tangisan wanita dari balik pepohonan mati.",
                playerThought = "Aku harus mencari kunci gerbang keluar dan mengungkap apa yang sebenarnya terjadi di sini.",
                hasChoices = true,
                choiceAText = "Di mana kunci gerbang keluar desa itu disimpan, Pak?",
                choiceAReply = "Coba Bapak periksa rumah panggung dan lemari tua di sekitar pemukiman. Biasanya kepala desa menaruh kunci dan catatan warga di sana.",
                choiceBText = "Baik Pak, saya akan cari jalan keluar dan periksa dokumen di desa ini.",
                choiceBReply = "Hati-hati di jalan, Pak Petugas... dan jangan pernah menoleh ke belakang kalau mendengar suara tawa di antara kabut asap."
            });
            dialogues.Add(new DialogueLine
            {
                speakerName = "Warga Desa",
                speechText = "Semoga Bapak bisa menemukan jalan keluar sebelum api rimba mencapai desa ini...",
                playerThought = "Aku harus segera menemukan kunci dan catatan desa sebelum semuanya terlambat."
            });
        }
    }


    void Start()
    {
        NormalizeChildHierarchy();
        ownColliders = GetComponentsInChildren<Collider>(true);
        FindPlayerReference();
        IgnorePlayerCollisions();

        // Tentukan mode gerak: NavMesh (jika scene punya NavMesh) atau jalan manual di atas Terrain.
        useNavMesh = false;
        if (agent != null && agent.enabled)
        {
            NavMeshHit hit;
            if (NavMesh.SamplePosition(transform.position, out hit, 3f, NavMesh.AllAreas))
            {
                if (!agent.isOnNavMesh) agent.Warp(hit.position);
                useNavMesh = agent.isOnNavMesh;
            }

            if (useNavMesh)
            {
                agent.speed = moveSpeed;
                agent.stoppingDistance = waypointStoppingDistance;
                agent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
            }
            else
            {
                // Scene ini TIDAK punya NavMesh -> NavMeshAgent tidak bisa menggerakkan NPC sama sekali.
                // Matikan agar tidak bentrok, lalu NPC berjalan manual mengikuti permukaan tanah.
                agent.enabled = false;
                Debug.Log($"[NPCWandererDialogue] '{name}': NavMesh tidak ditemukan di scene, memakai mode jalan manual di atas Terrain.");
            }
        }

        if (!skipSnapToGround)
        {
            SnapToGround();
        }
        initialSpawnPosition = transform.position;

        EnsureWargaDialogues();

        isWaiting = true;
        waitTimer = Random.Range(0.5f, 1.5f);
    }

    void Update()
    {
        isMovingThisFrame = false;

        if (useNavMesh && agent != null && agent.isActiveAndEnabled)
        {
            agent.speed = moveSpeed; // nilai Inspector selalu dipakai
        }

        if (cooldownTimer > 0f) cooldownTimer -= Time.deltaTime;
        if (playerTransform == null) FindPlayerReference();

        float distToPlayer = GetDistanceToPlayer();

        if (!isTalking && cooldownTimer <= 0f && triggerOnProximity && distToPlayer <= triggerDistance)
        {
            TriggerDialogue();
        }

        if (isTalking)
        {
            StopMoving();
            UpdateTalkingState();
        }
        else if (stayInPlace)
        {
            StopMoving();
            if (lookAtPlayerWhileTalking && !skipSnapToGround && distToPlayer <= stopNearPlayerDistance) FacePlayer();
        }
        else
        {
            // Warga desa tetap bergerak berjalan santai seperti biasa walaupun didekati pemain (tidak menghindar)
            UpdateMovement();
        }

        UpdateAnimation();
    }

    float GetDistanceToPlayer()
    {
        Vector3 npcPos = (animator != null) ? animator.transform.position : transform.position;
        float bestDist = 999f;

        if (playerTransform != null)
        {
            Vector3 d = playerTransform.position - npcPos;
            d.y = 0f;
            bestDist = Mathf.Min(bestDist, d.magnitude);
        }

        if (Camera.main != null)
        {
            Vector3 dc = Camera.main.transform.position - npcPos;
            dc.y = 0f;
            bestDist = Mathf.Min(bestDist, dc.magnitude);
        }

        return bestDist;
    }

    void FindPlayerReference()
    {
        var pc = Object.FindFirstObjectByType<PlayerController>();
        if (pc != null) { playerTransform = pc.transform; IgnorePlayerCollisions(); return; }

        GameObject p = GameObject.FindWithTag("Player");
        if (p != null) { playerTransform = p.transform; IgnorePlayerCollisions(); return; }

        if (Camera.main != null) { playerTransform = Camera.main.transform; IgnorePlayerCollisions(); }
    }

    #region Movement Logic
    void StopMoving()
    {
        if (useNavMesh && agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }
    }

    void UpdateMovement()
    {
        if (isWaiting)
        {
            StopMoving();
            waitTimer -= Time.deltaTime;
            if (waitTimer <= 0f)
            {
                isWaiting = false;
                PickNextDestination();
            }
            return;
        }

        if (useNavMesh) UpdateNavMeshMovement();
        else UpdateGroundMovement();
    }

    void UpdateNavMeshMovement()
    {
        if (agent == null || !agent.isActiveAndEnabled || !agent.isOnNavMesh) return;

        if (agent.isStopped) agent.isStopped = false;
        if (agent.pathPending) { isMovingThisFrame = true; return; }

        if (!agent.hasPath || agent.remainingDistance <= waypointStoppingDistance)
        {
            ArriveAtDestination();
            return;
        }

        isMovingThisFrame = agent.velocity.sqrMagnitude > 0.01f;
    }

    void UpdateGroundMovement()
    {
        Vector3 toTarget = currentDestination - transform.position;
        toTarget.y = 0f;
        float dist = toTarget.magnitude;

        if (dist <= Mathf.Max(0.2f, waypointStoppingDistance * 0.5f))
        {
            ArriveAtDestination();
            return;
        }

        Vector3 dir = toTarget / dist;

        // Ada penghalang di depan (pohon/rumah/batu)? -> berhenti dan pilih arah lain.
        if (IsBlocked(transform.position, dir, 0.7f))
        {
            isWaiting = true;
            waitTimer = 0.8f;
            return;
        }

        Quaternion targetRot = Quaternion.LookRotation(dir, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);

        // Melangkah hanya saat badan sudah cukup menghadap tujuan (jalan natural, tidak menyamping)
        float facing = Vector3.Dot(transform.forward, dir);
        if (facing > 0.5f)
        {
            float step = Mathf.Min(moveSpeed * Time.deltaTime, dist);
            Vector3 next = transform.position + dir * step;
            next.y = GetGroundHeight(next, transform.position.y);
            transform.position = next;
            isMovingThisFrame = true;
        }
    }

    void ArriveAtDestination()
    {
        isWaiting = true;
        waitTimer = waitTimeAtPoint;
        StopMoving();

        if (useWaypoints && waypoints != null && waypoints.Length > 0)
        {
            currentWaypointIndex++;
            if (currentWaypointIndex >= waypoints.Length)
                currentWaypointIndex = loopWaypoints ? 0 : waypoints.Length - 1;
        }
    }

    void PickNextDestination()
    {
        if (stayInPlace) { isWaiting = true; waitTimer = waitTimeAtPoint; return; }

        // Mode waypoint (hanya jika user mengisinya sendiri di Inspector)
        if (useWaypoints && waypoints != null && waypoints.Length > 0)
        {
            Transform wp = waypoints[Mathf.Clamp(currentWaypointIndex, 0, waypoints.Length - 1)];
            if (wp != null)
            {
                GoTo(wp.position);
                return;
            }
        }

        // Mode jalan santai acak di sekitar titik rumah (initialSpawnPosition).
        // Tidak ada aturan "menjauhi pemain" -> NPC tidak menghindar.
        Vector3 center = initialSpawnPosition;
        float radius = Mathf.Max(0.5f, wanderRadius);

        for (int attempt = 0; attempt < 25; attempt++)
        {
            Vector2 c = Random.insideUnitCircle * radius;
            Vector3 candidate = center + new Vector3(c.x, 0f, c.y);

            Vector3 flat = candidate - transform.position;
            flat.y = 0f;
            if (flat.magnitude < minStepDistance) continue;

            if (useNavMesh)
            {
                NavMeshHit hit;
                if (!NavMesh.SamplePosition(candidate, out hit, 2f, NavMesh.AllAreas)) continue;
                GoTo(hit.position);
                return;
            }

            candidate.y = GetGroundHeight(candidate, transform.position.y);
            if (IsBlocked(transform.position, flat.normalized, flat.magnitude)) continue;

            GoTo(candidate);
            return;
        }

        // Tidak ada titik bebas -> diam sebentar lalu coba lagi.
        isWaiting = true;
        waitTimer = 1.5f;
    }

    void GoTo(Vector3 dest)
    {
        currentDestination = dest;
        isWaiting = false;

        if (useNavMesh && agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh)
        {
            agent.isStopped = false;
            agent.SetDestination(dest);
        }
    }

    private readonly RaycastHit[] sphereCastHitsBuffer = new RaycastHit[12];

    // Cek penghalang fisik di depan NPC (abaikan trigger, terrain, diri sendiri & pemain) tanpa alokasi memori GC.
    bool IsBlocked(Vector3 from, Vector3 dir, float distance)
    {
        if (dir.sqrMagnitude < 0.0001f) return false;
        Vector3 origin = from + Vector3.up * 0.8f;
        int hitCount = Physics.SphereCastNonAlloc(origin, 0.25f, dir, sphereCastHitsBuffer, distance, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < hitCount; i++)
        {
            var h = sphereCastHitsBuffer[i];
            if (h.collider == null) continue;
            if (h.collider is TerrainCollider) continue;
            if (IsOwnCollider(h.collider)) continue;
            if (playerTransform != null && h.collider.transform.IsChildOf(playerTransform)) continue;
            if (h.collider.GetComponentInParent<PlayerController>() != null) continue;
            return true;
        }
        return false;
    }

    bool IsOwnCollider(Collider c)
    {
        if (ownColliders == null) return false;
        for (int i = 0; i < ownColliders.Length; i++)
            if (ownColliders[i] == c) return true;
        return false;
    }

    float GetGroundHeight(Vector3 pos, float fallbackY)
    {
        Terrain t = Terrain.activeTerrain;
        if (Terrain.activeTerrains != null)
        {
            foreach (var tr in Terrain.activeTerrains)
            {
                if (tr == null || tr.terrainData == null) continue;
                Vector3 tp = tr.transform.position;
                Vector3 size = tr.terrainData.size;
                if (pos.x >= tp.x && pos.x <= tp.x + size.x && pos.z >= tp.z && pos.z <= tp.z + size.z)
                {
                    t = tr;
                    break;
                }
            }
        }
        if (t != null && t.terrainData != null)
        {
            return t.SampleHeight(pos) + t.transform.position.y;
        }

        RaycastHit hit;
        if (Physics.Raycast(pos + Vector3.up * 3f, Vector3.down, out hit, 10f, ~0, QueryTriggerInteraction.Ignore))
        {
            return hit.point.y;
        }
        return fallbackY;
    }

    void SnapToGround()
    {
        if (useNavMesh) return;
        Vector3 p = transform.position;
        p.y = GetGroundHeight(p, p.y);
        transform.position = p;
    }
    #endregion

    #region Interaction & Dialogue Logic
    void FacePlayer()
    {
        Transform target = playerTransform != null ? playerTransform : (Camera.main != null ? Camera.main.transform : null);
        if (target == null) return;
        Vector3 dir = target.position - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.01f)
        {
            Quaternion rot = Quaternion.LookRotation(dir);
            transform.rotation = Quaternion.Slerp(transform.rotation, rot, Mathf.Max(lookAtTurnSpeed, 8f) * Time.unscaledDeltaTime);
        }
    }

    void FacePlayerImmediate()
    {
        if (playerTransform == null) FindPlayerReference();
        Transform target = playerTransform != null ? playerTransform : (Camera.main != null ? Camera.main.transform : null);
        if (target == null) return;
        Vector3 dir = target.position - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.01f)
        {
            transform.rotation = Quaternion.LookRotation(dir);
        }
    }

    public void TriggerDialogue()
    {
        if (isTalking)
        {
            return;
        }

        EnsureWargaDialogues();
        if (dialogues == null || dialogues.Count == 0) return;

        isTalking = true;
        waitingForChoice = false;
        showingChoiceReply = false;
        currentDialogueIndex = 0;
        dialogueStartFrame = Time.frameCount;
        lastAdvanceFrame = Time.frameCount;

        if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }

        // Langsung hadapkan NPC ke Player / Anwar begitu dialog dimulai
        if (lookAtPlayerWhileTalking)
        {
            FacePlayerImmediate();
        }

        // Gunakan sistem GlobalCutsceneController agar ritme typewriter & box pilihan 100% sama dengan dialog HT Komandan Pos
        if (useCutsceneDialogueSystem)
        {
            StartCutsceneStyleDialogue();
            onDialogueStart?.Invoke();
            return;
        }

        DialogueLine line = dialogues[0];
        ShowDialogueUI(line);

        if (line.voiceClip != null && audioSource != null)
        {
            audioSource.PlayOneShot(line.voiceClip);
        }

        onDialogueStart?.Invoke();
    }

    DialogueLine GetNextDialogueLine()
    {
        if (dialogues.Count == 0) return null;

        DialogueLine selected;
        switch (sequenceMode)
        {
            case DialogueSequence.Random:
                int randIndex = Random.Range(0, dialogues.Count);
                selected = dialogues[randIndex];
                break;

            case DialogueSequence.OnceOnly:
                selected = dialogues[Mathf.Clamp(currentDialogueIndex, 0, dialogues.Count - 1)];
                currentDialogueIndex = Mathf.Min(currentDialogueIndex + 1, dialogues.Count);
                break;

            case DialogueSequence.Sequential:
            default:
                selected = dialogues[currentDialogueIndex % dialogues.Count];
                currentDialogueIndex = (currentDialogueIndex + 1) % dialogues.Count;
                break;
        }

        return selected;
    }

    void EnsureSubtitleUI()
    {
        if (subtitleCanvas == null)
        {
            GameObject canvasObj = GameObject.Find("CANVAS_NPC_SUBTITLE");
            if (canvasObj == null)
            {
                Canvas[] allCanvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var c in allCanvases)
                {
                    if (c != null && c.gameObject.name == "CANVAS_NPC_SUBTITLE")
                    {
                        canvasObj = c.gameObject;
                        break;
                    }
                }
            }
            if (canvasObj == null)
            {
                canvasObj = new GameObject("CANVAS_NPC_SUBTITLE");
                subtitleCanvas = canvasObj.AddComponent<Canvas>();
                subtitleCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                subtitleCanvas.sortingOrder = 1005;
                CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;
                canvasObj.AddComponent<GraphicRaycaster>();
            }
            else
            {
                subtitleCanvas = canvasObj.GetComponent<Canvas>();
            }
        }

        if (subtitleContainerObj == null)
        {
            Transform existing = subtitleCanvas.transform.Find("Subtitle_TextOnly_Container");
            if (existing != null)
            {
                subtitleContainerObj = existing.gameObject;
                Transform npcT = subtitleContainerObj.transform.Find("Text_Warga_Orange");
                if (npcT != null) npcSubtitleText = npcT.GetComponent<Text>();
                Transform plyT = subtitleContainerObj.transform.Find("Text_Player_White");
                if (plyT != null) playerSubtitleText = plyT.GetComponent<Text>();
                Transform nxtT = subtitleContainerObj.transform.Find("Button_Next_Dialogue");
                if (nxtT != null)
                {
                    nextButtonObj = nxtT.gameObject;
                    Button nextBtn = nextButtonObj.GetComponent<Button>();
                    if (nextBtn != null)
                    {
                        nextBtn.onClick.RemoveListener(AdvanceDialogue);
                        nextBtn.onClick.AddListener(AdvanceDialogue);
                    }
                    Transform nxtTxt = nxtT.Find("Text_Next");
                    if (nxtTxt != null) nextSubtitleText = nxtTxt.GetComponent<Text>();
                }
            }
        }

        if (subtitleContainerObj == null)
        {
            subtitleContainerObj = new GameObject("Subtitle_TextOnly_Container");
            subtitleContainerObj.transform.SetParent(subtitleCanvas.transform, false);
            RectTransform rt = subtitleContainerObj.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.08f, 0.04f);
            rt.anchorMax = new Vector2(0.92f, 0.32f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = Vector2.zero;

            // Area klik container dinonaktifkan raycastTarget-nya agar HANYA tombol 'Next' yang bisa diklik
            Image clickArea = subtitleContainerObj.AddComponent<Image>();
            clickArea.color = new Color(0f, 0f, 0f, 0.001f);
            clickArea.raycastTarget = false;

            Font uiFont = null;
            if (UIObjectPopup.instance != null && UIObjectPopup.instance.descriptionText != null)
            {
                uiFont = UIObjectPopup.instance.descriptionText.font;
            }
            if (uiFont == null) uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (uiFont == null) uiFont = Resources.GetBuiltinResource<Font>("Arial.ttf");

            // 1. Teks Warga Desa / Lawan Bicara (Warna Kuning Jeruk)
            GameObject npcObj = new GameObject("Text_Warga_Orange");
            npcObj.transform.SetParent(subtitleContainerObj.transform, false);
            npcSubtitleText = npcObj.AddComponent<Text>();
            npcSubtitleText.font = uiFont;
            npcSubtitleText.fontSize = 32;
            npcSubtitleText.fontStyle = FontStyle.Bold;
            npcSubtitleText.alignment = TextAnchor.LowerCenter;
            npcSubtitleText.color = npcTextColor;
            npcSubtitleText.horizontalOverflow = HorizontalWrapMode.Wrap;
            npcSubtitleText.verticalOverflow = VerticalWrapMode.Overflow;
            npcSubtitleText.raycastTarget = false;
            Outline npcOut = npcObj.AddComponent<Outline>();
            npcOut.effectColor = new Color(0f, 0f, 0f, 0.95f);
            npcOut.effectDistance = new Vector2(1.5f, -1.5f);
            Shadow npcShad = npcObj.AddComponent<Shadow>();
            npcShad.effectColor = new Color(0f, 0f, 0f, 0.9f);
            npcShad.effectDistance = new Vector2(2.5f, -2.5f);
            RectTransform npcRt = npcObj.GetComponent<RectTransform>();
            npcRt.anchorMin = new Vector2(0f, 0.54f);
            npcRt.anchorMax = new Vector2(1f, 1f);
            npcRt.sizeDelta = Vector2.zero;

            // 2. Teks Player (Warna Putih)
            GameObject plyObj = new GameObject("Text_Player_White");
            plyObj.transform.SetParent(subtitleContainerObj.transform, false);
            playerSubtitleText = plyObj.AddComponent<Text>();
            playerSubtitleText.font = uiFont;
            playerSubtitleText.fontSize = 32;
            playerSubtitleText.fontStyle = FontStyle.Normal;
            playerSubtitleText.alignment = TextAnchor.UpperCenter;
            playerSubtitleText.color = playerTextColor;
            playerSubtitleText.horizontalOverflow = HorizontalWrapMode.Wrap;
            playerSubtitleText.verticalOverflow = VerticalWrapMode.Overflow;
            playerSubtitleText.raycastTarget = false;
            Outline plyOut = plyObj.AddComponent<Outline>();
            plyOut.effectColor = new Color(0f, 0f, 0f, 0.95f);
            plyOut.effectDistance = new Vector2(1.5f, -1.5f);
            Shadow plyShad = plyObj.AddComponent<Shadow>();
            plyShad.effectColor = new Color(0f, 0f, 0f, 0.9f);
            plyShad.effectDistance = new Vector2(2.5f, -2.5f);
            RectTransform plyRt = plyObj.GetComponent<RectTransform>();
            plyRt.anchorMin = new Vector2(0f, 0.20f);
            plyRt.anchorMax = new Vector2(1f, 0.52f);
            plyRt.sizeDelta = Vector2.zero;

            // 3. Tombol & Teks "Next ▶" di TENGAH (Hanya tombol ini yang dapat diklik untuk lanjut)
            nextButtonObj = new GameObject("Button_Next_Dialogue");
            nextButtonObj.transform.SetParent(subtitleContainerObj.transform, false);
            RectTransform nextRt = nextButtonObj.AddComponent<RectTransform>();
            nextRt.anchorMin = new Vector2(0.5f, 0f);
            nextRt.anchorMax = new Vector2(0.5f, 0f);
            nextRt.pivot = new Vector2(0.5f, 0f);
            nextRt.anchoredPosition = new Vector2(0f, 0f);
            nextRt.sizeDelta = new Vector2(180f, 44f);

            Image nextBg = nextButtonObj.AddComponent<Image>();
            nextBg.color = new Color(0f, 0f, 0f, 0.65f);

            Button nextBtn = nextButtonObj.AddComponent<Button>();
            nextBtn.transition = Selectable.Transition.ColorTint;
            ColorBlock cb = nextBtn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1f, 1f, 0.5f, 1f);
            cb.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            nextBtn.colors = cb;
            nextBtn.onClick.AddListener(AdvanceDialogue);

            GameObject nextTxtObj = new GameObject("Text_Next");
            nextTxtObj.transform.SetParent(nextButtonObj.transform, false);
            RectTransform nextTxtRt = nextTxtObj.AddComponent<RectTransform>();
            nextTxtRt.anchorMin = Vector2.zero;
            nextTxtRt.anchorMax = Vector2.one;
            nextTxtRt.sizeDelta = Vector2.zero;

            nextSubtitleText = nextTxtObj.AddComponent<Text>();
            nextSubtitleText.font = uiFont;
            nextSubtitleText.fontSize = 22;
            nextSubtitleText.fontStyle = FontStyle.Bold;
            nextSubtitleText.alignment = TextAnchor.MiddleCenter;
            nextSubtitleText.color = new Color(1f, 0.88f, 0.25f, 1f); // Kuning Emas Cerah
            nextSubtitleText.text = "Next ▶";
            nextSubtitleText.raycastTarget = false;

            Outline nextOut = nextTxtObj.AddComponent<Outline>();
            nextOut.effectColor = new Color(0f, 0f, 0f, 0.95f);
            nextOut.effectDistance = new Vector2(1.5f, -1.5f);
        }
        else if (nextButtonObj == null)
        {
            // Jika container sudah ada dari scene sebelumnya tapi belum punya tombol Next, buatkan otomatis di TENGAH
            Font uiFont = npcSubtitleText != null ? npcSubtitleText.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            nextButtonObj = new GameObject("Button_Next_Dialogue");
            nextButtonObj.transform.SetParent(subtitleContainerObj.transform, false);
            RectTransform nextRt = nextButtonObj.AddComponent<RectTransform>();
            nextRt.anchorMin = new Vector2(0.5f, 0f);
            nextRt.anchorMax = new Vector2(0.5f, 0f);
            nextRt.pivot = new Vector2(0.5f, 0f);
            nextRt.anchoredPosition = new Vector2(0f, 0f);
            nextRt.sizeDelta = new Vector2(180f, 44f);

            Image nextBg = nextButtonObj.AddComponent<Image>();
            nextBg.color = new Color(0f, 0f, 0f, 0.65f);

            Button nextBtn = nextButtonObj.AddComponent<Button>();
            nextBtn.transition = Selectable.Transition.ColorTint;
            nextBtn.onClick.AddListener(AdvanceDialogue);

            GameObject nextTxtObj = new GameObject("Text_Next");
            nextTxtObj.transform.SetParent(nextButtonObj.transform, false);
            RectTransform nextTxtRt = nextTxtObj.AddComponent<RectTransform>();
            nextTxtRt.anchorMin = Vector2.zero;
            nextTxtRt.anchorMax = Vector2.one;
            nextTxtRt.sizeDelta = Vector2.zero;

            nextSubtitleText = nextTxtObj.AddComponent<Text>();
            nextSubtitleText.font = uiFont;
            nextSubtitleText.fontSize = 22;
            nextSubtitleText.fontStyle = FontStyle.Bold;
            nextSubtitleText.alignment = TextAnchor.MiddleCenter;
            nextSubtitleText.color = new Color(1f, 0.88f, 0.25f, 1f);
            nextSubtitleText.text = "Next ▶";
            nextSubtitleText.raycastTarget = false;

            Outline nextOut = nextTxtObj.AddComponent<Outline>();
            nextOut.effectColor = new Color(0f, 0f, 0f, 0.95f);
            nextOut.effectDistance = new Vector2(1.5f, -1.5f);
        }
    }

    string CleanPlayerText(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return "";
        string s = raw.Trim();
        if (s.StartsWith("Player:", System.StringComparison.OrdinalIgnoreCase))
        {
            s = s.Substring(7).Trim();
        }
        else if (s.StartsWith("Player :", System.StringComparison.OrdinalIgnoreCase))
        {
            s = s.Substring(8).Trim();
        }
        if (s.StartsWith("Tanya:", System.StringComparison.OrdinalIgnoreCase))
        {
            s = s.Substring(6).Trim();
        }
        else if (s.StartsWith("Tanya :", System.StringComparison.OrdinalIgnoreCase))
        {
            s = s.Substring(7).Trim();
        }
        if ((s.StartsWith("'") && s.EndsWith("'")) || (s.StartsWith("\"") && s.EndsWith("\"")))
        {
            s = s.Substring(1, s.Length - 2).Trim();
        }
        return s;
    }

    void ShowSubtitleOnlyUI(DialogueLine line)
    {
        if (UIObjectPopup.instance != null && UIObjectPopup.instance.isShowing)
        {
            UIObjectPopup.instance.Hide();
        }

        EnsureSubtitleUI();

        string speaker = LocalizationManager.Get(string.IsNullOrEmpty(line.speakerName) ? "Warga Desa" : line.speakerName);
        string npcFormatted = $"<color=#FFFFFF>[{speaker}]</color>\n\"{LocalizationManager.Get(line.speechText)}\"";
        string pText = CleanPlayerText(line.playerThought);
        string playerFormatted = string.IsNullOrEmpty(pText) ? "" : $"\"{LocalizationManager.Get(pText)}\"";
        bool isLast = (dialogues != null && currentDialogueIndex >= dialogues.Count - 1);
        string nextLabel = isLast ? "Selesai ✕" : "Next ▶";

        UnifiedSubtitleUI unified = UnifiedSubtitleUI.GetOrFind();
        if (unified != null)
        {
            // Selalu tampilkan jawaban player di dalam box tombol (seperti dialog HT Komandan Pos, tanpa tombol Next)
            waitingForChoice = true;
            SetChoiceInputState(true);

            if (line.hasChoices)
            {
                string cA = LocalizationManager.Get(string.IsNullOrEmpty(line.choiceAText) ? "Pilihan 1" : line.choiceAText);
                string cB = LocalizationManager.Get(string.IsNullOrEmpty(line.choiceBText) ? "Pilihan 2" : line.choiceBText);
                unified.ShowNpcChoices(
                    npcFormatted,
                    cA,
                    cB,
                    () => OnNpcChoiceSelected(0),
                    () => OnNpcChoiceSelected(1)
                );
            }
            else
            {
                string singleChoice = !string.IsNullOrEmpty(pText)
                    ? LocalizationManager.Get(pText)
                    : LocalizationManager.Get(isLast ? "Baik Pak, terima kasih." : "Lanjutkan percakapan.");
                unified.ShowNpcChoices(
                    npcFormatted,
                    singleChoice,
                    "",
                    () => OnNpcChoiceSelected(0),
                    null
                );
            }
            return;
        }

        if (subtitleCanvas != null && !subtitleCanvas.gameObject.activeSelf)
        {
            subtitleCanvas.gameObject.SetActive(true);
        }
        if (subtitleContainerObj != null && !subtitleContainerObj.activeSelf)
        {
            subtitleContainerObj.SetActive(true);
        }

        // Pertahankan fontSize, font, warna, dan posisi yang sudah diedit user di Unity Editor
        if (npcSubtitleText != null)
        {
            npcSubtitleText.gameObject.SetActive(true);
            npcSubtitleText.text = npcFormatted;
        }

        if (playerSubtitleText != null)
        {
            playerSubtitleText.gameObject.SetActive(true);
            playerSubtitleText.text = playerFormatted;
        }

        if (nextSubtitleText != null)
        {
            nextSubtitleText.text = nextLabel;
        }
        if (nextButtonObj != null && !nextButtonObj.activeSelf)
        {
            nextButtonObj.SetActive(true);
        }

        if (pulseNextCoroutine != null) StopCoroutine(pulseNextCoroutine);
        pulseNextCoroutine = StartCoroutine(PulseNextIndicator());
    }

    private IEnumerator PulseNextIndicator()
    {
        if (nextSubtitleText == null) yield break;
        CanvasGroup cg = nextSubtitleText.GetComponent<CanvasGroup>();
        if (cg == null) cg = nextSubtitleText.gameObject.AddComponent<CanvasGroup>();

        while (isTalking)
        {
            float alpha = 0.55f + Mathf.PingPong(Time.time * 2.2f, 0.45f);
            if (cg != null) cg.alpha = alpha;
            yield return null;
        }
        if (cg != null) cg.alpha = 1f;
    }

    void HideSubtitleOnlyUI()
    {
        if (pulseNextCoroutine != null)
        {
            StopCoroutine(pulseNextCoroutine);
            pulseNextCoroutine = null;
        }

        UnifiedSubtitleUI unified = UnifiedSubtitleUI.GetOrFind();
        if (unified != null)
        {
            unified.HideNpcDialogue();
            return;
        }

        if (subtitleContainerObj != null && subtitleContainerObj.activeSelf)
        {
            subtitleContainerObj.SetActive(false);
        }
    }

    void ShowDialogueUI(DialogueLine line)
    {
        if (line == null) return;

        // Mode Tanpa Modal (Hanya Teks Subtitle: Warga Desa = Kuning Jeruk, Player = Putih)
        if (disableDialogueModal)
        {
            ShowSubtitleOnlyUI(line);
            return;
        }

        HideSubtitleOnlyUI();

        UIObjectPopup popup = UIObjectPopup.instance;
        if (popup == null)
        {
            popup = Object.FindFirstObjectByType<UIObjectPopup>(FindObjectsInactive.Include);
            if (popup != null) UIObjectPopup.instance = popup;
        }

        if (popup != null)
        {
            Transform p = popup.transform;
            while (p != null)
            {
                if (!p.gameObject.activeSelf) p.gameObject.SetActive(true);
                p = p.parent;
            }
            if (popup.objectImage != null)
            {
                popup.objectImage.gameObject.SetActive(line.portraitImage != null);
            }
            popup.Show(line.speakerName, line.speechText, line.playerThought, line.portraitImage);
            if (popup.panelGroup != null)
            {
                if (!popup.panelGroup.gameObject.activeSelf) popup.panelGroup.gameObject.SetActive(true);
                popup.panelGroup.alpha = 1f;
                popup.panelGroup.interactable = true;
                popup.panelGroup.blocksRaycasts = true;
            }
        }
        else
        {
            ShowSubtitleOnlyUI(line);
        }
    }

    void UpdateTalkingState()
    {
        // Face Player horizontally (tetap aktif meski Time.timeScale == 0 saat cutscene dialog)
        if (lookAtPlayerWhileTalking)
        {
            FacePlayer();
        }

        // Jika memakai GlobalCutsceneController, seluruh alur typewriter & tombol pilihan dikelola penuh oleh GlobalCutsceneController
        if (useCutsceneDialogueSystem && npcCutsceneController != null && npcCutsceneController.IsPlaying())
        {
            return;
        }

        // Saat menunggu pilihan di box tombol, dukung shortcut [1] / [2]
        if (waitingForChoice)
        {
            if (Time.frameCount > dialogueStartFrame)
            {
                DialogueLine curLine = (dialogues != null && currentDialogueIndex >= 0 && currentDialogueIndex < dialogues.Count)
                    ? dialogues[currentDialogueIndex]
                    : null;
                if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1))
                {
                    OnNpcChoiceSelected(0);
                    return;
                }
                if (curLine != null && curLine.hasChoices && (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)))
                {
                    OnNpcChoiceSelected(1);
                    return;
                }
            }
        }
        else if (showingChoiceReply && Time.frameCount > dialogueStartFrame)
        {
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
            {
                if (choiceReplyCoroutine != null)
                {
                    StopCoroutine(choiceReplyCoroutine);
                    choiceReplyCoroutine = null;
                }
                AdvanceDialogue();
                return;
            }
        }

        UIObjectPopup popup = UIObjectPopup.instance;
        bool popupInactive = false;
        if (!disableDialogueModal)
        {
            if (popup != null && popup.isShowing && popup.panelGroup != null)
            {
                if (!popup.panelGroup.gameObject.activeSelf) popup.panelGroup.gameObject.SetActive(true);
                if (popup.panelGroup.alpha < 1f) popup.panelGroup.alpha = 1f;
            }
            popupInactive = (popup != null && !popup.isShowing);
        }

        float dist = GetDistanceToPlayer();
        float resumeDist = Mathf.Max(leaveDistanceToResume, triggerDistance + 1.5f);
        bool playerLeft = dist > resumeDist;

        if (popupInactive || playerLeft)
        {
            if (playerLeft && popup != null && popup.isShowing)
            {
                popup.Hide();
            }
            EndDialogue();
        }
    }

    public void EndDialogue()
    {
        if (!isTalking) return;

        isTalking = false;
        waitingForChoice = false;
        showingChoiceReply = false;
        if (choiceReplyCoroutine != null)
        {
            StopCoroutine(choiceReplyCoroutine);
            choiceReplyCoroutine = null;
        }
        if (npcCutsceneWatchCoroutine != null)
        {
            StopCoroutine(npcCutsceneWatchCoroutine);
            npcCutsceneWatchCoroutine = null;
        }
        SetChoiceInputState(false);
        cooldownTimer = dialogueCooldown;

        HideSubtitleOnlyUI();
        if (UIObjectPopup.instance != null && UIObjectPopup.instance.isShowing)
        {
            UIObjectPopup.instance.Hide();
        }

        // Lanjut berjalan santai setelah selesai bicara
        isWaiting = true;
        waitTimer = waitTimeAtPoint;

        if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }

        // Langsung hadapkan NPC ke Player / Anwar begitu dialog dimulai
        if (lookAtPlayerWhileTalking)
        {
            FacePlayerImmediate();
        }

        onDialogueEnd?.Invoke();
    }
    #endregion

    #region Triggers & Collisions
    private void OnTriggerEnter(Collider other)
    {
        if (!triggerOnTouch || isTalking || cooldownTimer > 0f) return;

        if (other.CompareTag("Player") || other.GetComponent<PlayerController>() != null)
        {
            if (playerTransform == null) playerTransform = other.transform;
            TriggerDialogue();
        }
    }

    // Called if inspected by PlayerInteract raycast or TargetDetector
    public void InteractWithPlayer()
    {
        if (!triggerOnClick) return;

        if (!isTalking)
        {
            if (cooldownTimer <= 0f)
            {
                TriggerDialogue();
            }
        }
        // Jika sedang bicara, tap layar / klik collider NPC tidak melanjutkan dialog (hanya tombol Next yang boleh)
    }

    public void OnNpcChoiceSelected(int choiceIndex)
    {
        if (!isTalking || !waitingForChoice || dialogues == null || currentDialogueIndex < 0 || currentDialogueIndex >= dialogues.Count)
            return;

        waitingForChoice = false;
        SetChoiceInputState(false);

        DialogueLine line = dialogues[currentDialogueIndex];
        if (!line.hasChoices)
        {
            AdvanceDialogue();
            return;
        }

        string speaker = LocalizationManager.Get(string.IsNullOrEmpty(line.speakerName) ? "Warga Desa" : line.speakerName);
        string npcReplyText = choiceIndex == 0 ? line.choiceAReply : line.choiceBReply;

        if (string.IsNullOrEmpty(npcReplyText))
        {
            AdvanceDialogue();
            return;
        }

        showingChoiceReply = true;
        string npcFormatted = $"<color=#FFFFFF>[{speaker}]</color>\n\"{LocalizationManager.Get(npcReplyText)}\"";

        UnifiedSubtitleUI unified = UnifiedSubtitleUI.GetOrFind();
        if (unified != null)
        {
            unified.ShowNpcReplyOnly(npcFormatted);
        }

        if (choiceReplyCoroutine != null) StopCoroutine(choiceReplyCoroutine);
        choiceReplyCoroutine = StartCoroutine(AutoAdvanceAfterChoiceReply(2.8f));
    }

    private IEnumerator AutoAdvanceAfterChoiceReply(float duration)
    {
        yield return new WaitForSeconds(duration);
        choiceReplyCoroutine = null;
        if (isTalking && showingChoiceReply)
        {
            AdvanceDialogue();
        }
    }

    private void SetChoiceInputState(bool choosing)
    {
        if (Application.isMobilePlatform) return;

        if (cachedPlayerController == null && playerTransform != null)
        {
            cachedPlayerController = playerTransform.GetComponent<PlayerController>();
        }
        if (cachedPlayerController == null)
        {
            cachedPlayerController = FindFirstObjectByType<PlayerController>();
        }

        if (choosing && !cursorUnlockedForChoice)
        {
            prevCursorLockState = Cursor.lockState;
            prevCursorVisible = Cursor.visible;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (cachedPlayerController != null) cachedPlayerController.locked = true;
            cursorUnlockedForChoice = true;
        }
        else if (!choosing && cursorUnlockedForChoice)
        {
            Cursor.lockState = prevCursorLockState;
            Cursor.visible = prevCursorVisible;
            if (cachedPlayerController != null) cachedPlayerController.locked = false;
            cursorUnlockedForChoice = false;
        }
    }

    private void StartCutsceneStyleDialogue()
    {
        if (npcCutsceneController == null)
        {
            npcCutsceneController = GetComponent<GlobalCutsceneController>();
            if (npcCutsceneController == null)
            {
                npcCutsceneController = gameObject.AddComponent<GlobalCutsceneController>();
            }
        }

        if (cachedPlayerController == null && playerTransform != null)
            cachedPlayerController = playerTransform.GetComponent<PlayerController>();
        if (cachedPlayerController == null)
            cachedPlayerController = FindFirstObjectByType<PlayerController>();

        npcCutsceneController.playerController = cachedPlayerController;
        if (cachedPlayerController != null && npcCutsceneController.playerCamera == null)
            npcCutsceneController.playerCamera = cachedPlayerController.GetComponentInChildren<Camera>(true);
        if (npcCutsceneController.playerCamera == null)
            npcCutsceneController.playerCamera = Camera.main;

        if (npcCutsceneController.mobileController == null)
        {
            GameObject mc = GameObject.Find("MobileControll");
            if (mc != null) npcCutsceneController.mobileController = mc;
        }

        if (npcCutsceneController.cutsceneText == null)
        {
            npcCutsceneController.cutsceneText = FindOrCreateCutsceneSubtitleText();
        }

        if (npcCutsceneController.audioSource == null)
        {
            npcCutsceneController.audioSource = audioSource != null ? audioSource : GetComponent<AudioSource>();
            if (npcCutsceneController.audioSource == null)
                npcCutsceneController.audioSource = gameObject.AddComponent<AudioSource>();
        }

        npcCutsceneController.stopAudioOnStart = false;
        npcCutsceneController.playAudioOnCutsceneStart = false;
        npcCutsceneController.fadeOutAudioOnCutsceneEnd = false;
        npcCutsceneController.lockPlayer = true;
        npcCutsceneController.allowLookAround = false;
        npcCutsceneController.useSeatedCameraHeight = false;
        npcCutsceneController.restoreCameraAfterCutscene = false;
        npcCutsceneController.useFade = false;
        npcCutsceneController.enableTypingEffect = enableTypingEffect;
        npcCutsceneController.defaultTypingSpeed = typingSpeed;
        npcCutsceneController.npcTextColor = npcTextColor;
        npcCutsceneController.playerTextColor = playerTextColor;

        List<CutsceneStep> convertedSteps = new List<CutsceneStep>();
        for (int i = 0; i < dialogues.Count; i++)
        {
            DialogueLine line = dialogues[i];
            if (line == null) continue;

            bool isLast = (i == dialogues.Count - 1);
            string speaker = LocalizationManager.Get(string.IsNullOrEmpty(line.speakerName) ? "Warga Desa" : line.speakerName);
            string speech = LocalizationManager.Get(line.speechText);
            string pText = CleanPlayerText(line.playerThought);

            CutsceneStep step = new CutsceneStep
            {
                delay = (i == 0) ? 0.1f : 0.2f,
                audioClip = line.voiceClip,
                audioVolume = 1f,
                message = $"[{speaker}]\n\"{speech}\"",
                isNpcSpeaker = true,
                typingSpeed = typingSpeed,
                hasChoices = true,
                isChoiceReplyNpc = true,
                clearText = isLast
            };

            if (line.hasChoices)
            {
                step.choiceAText = string.IsNullOrEmpty(line.choiceAText) ? "Pilihan 1" : line.choiceAText;
                step.choiceBText = string.IsNullOrEmpty(line.choiceBText) ? "Pilihan 2" : line.choiceBText;
                step.choiceAReply = string.IsNullOrEmpty(line.choiceAReply)
                    ? ""
                    : $"[{speaker}]\n\"{LocalizationManager.Get(line.choiceAReply)}\"";
                step.choiceBReply = string.IsNullOrEmpty(line.choiceBReply)
                    ? ""
                    : $"[{speaker}]\n\"{LocalizationManager.Get(line.choiceBReply)}\"";
                step.choiceReplyHoldDuration = 2.5f;
                step.holdDuration = 0.2f;
            }
            else
            {
                step.choiceAText = !string.IsNullOrEmpty(pText)
                    ? pText
                    : (isLast ? "Baik Pak, terima kasih." : "Lanjutkan percakapan.");
                step.choiceBText = "";
                step.choiceAReply = "";
                step.choiceBReply = "";
                step.choiceReplyHoldDuration = 0f;
                step.holdDuration = 0f;
            }

            convertedSteps.Add(step);
        }

        npcCutsceneController.steps = convertedSteps;
        npcCutsceneController.PlayCutscene();

        if (npcCutsceneWatchCoroutine != null) StopCoroutine(npcCutsceneWatchCoroutine);
        npcCutsceneWatchCoroutine = StartCoroutine(WaitForCutsceneDialogueEnd());
    }

    private IEnumerator WaitForCutsceneDialogueEnd()
    {
        yield return null;
        while (npcCutsceneController != null && npcCutsceneController.IsPlaying())
        {
            yield return null;
        }
        npcCutsceneWatchCoroutine = null;
        EndDialogue();
    }

    private Text FindOrCreateCutsceneSubtitleText()
    {
        // Prioritas 1: pakai Text_HT_CutsceneSubtitle yang sama persis dengan dialog HT Komandan Pos
        Text[] allTexts = FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < allTexts.Length; i++)
        {
            if (allTexts[i] != null && allTexts[i].name == "Text_HT_CutsceneSubtitle")
            {
                return allTexts[i];
            }
        }

        // Prioritas 2: buat di CANVAS_STORY_PROLOGUE atau CANVAS_NPC_SUBTITLE dengan style identik
        Canvas targetCanvas = null;
        Canvas[] allCanvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < allCanvases.Length; i++)
        {
            if (allCanvases[i] != null && (allCanvases[i].name == "CANVAS_STORY_PROLOGUE" || allCanvases[i].name == "CANVAS_NPC_SUBTITLE"))
            {
                targetCanvas = allCanvases[i];
                break;
            }
        }
        if (targetCanvas == null)
        {
            GameObject cObj = new GameObject("CANVAS_STORY_PROLOGUE");
            targetCanvas = cObj.AddComponent<Canvas>();
            targetCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            targetCanvas.sortingOrder = 10;
            CanvasScaler scaler = cObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            cObj.AddComponent<GraphicRaycaster>();
        }

        GameObject txtObj = new GameObject("Text_HT_CutsceneSubtitle");
        txtObj.transform.SetParent(targetCanvas.transform, false);
        Text txt = txtObj.AddComponent<Text>();
        txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        txt.fontSize = 32;
        txt.fontStyle = FontStyle.Bold;
        txt.alignment = TextAnchor.LowerCenter;
        txt.color = npcTextColor;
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

    public void AdvanceDialogue()
    {
        if (!isTalking || waitingForChoice || dialogues == null || dialogues.Count == 0) return;
        if (Time.frameCount <= lastAdvanceFrame) return;
        lastAdvanceFrame = Time.frameCount;

        showingChoiceReply = false;
        currentDialogueIndex++;
        if (currentDialogueIndex >= dialogues.Count)
        {
            EndDialogue();
            currentDialogueIndex = 0;
            return;
        }

        DialogueLine line = dialogues[currentDialogueIndex];
        if (line != null)
        {
            ShowDialogueUI(line);
            if (line.voiceClip != null && audioSource != null)
            {
                audioSource.PlayOneShot(line.voiceClip);
            }
        }
        else
        {
            EndDialogue();
            currentDialogueIndex = 0;
        }
    }
    #endregion

    #region Animation
    void UpdateAnimation()
    {
        if (animator == null) return;

        bool moving = isMovingThisFrame && !isTalking && !isWaiting;

        if (!string.IsNullOrEmpty(walkBoolParameter) && HasAnimatorParameter(animator, walkBoolParameter))
        {
            animator.SetBool(walkBoolParameter, moving);
            animator.speed = moving ? walkAnimSpeed : 1.0f;
        }
        else
        {
            // Untuk controller Generic 1-state seperti mabok-man.controller (tanpa parameter "Walk"):
            // Saat tidak bicara -> animasi jalan berputar normal; saat berhenti bicara -> animasi jeda.
            animator.speed = (!isTalking && !stayInPlace) ? walkAnimSpeed : 0.0f;
        }
    }

    bool HasAnimatorParameter(Animator anim, string paramName)
    {
        if (anim == null || anim.runtimeAnimatorController == null || string.IsNullOrEmpty(paramName)) return false;
        foreach (var p in anim.parameters)
        {
            if (p.name == paramName) return true;
        }
        return false;
    }
    #endregion

    #region Gizmos
    private void OnDrawGizmosSelected()
    {
        // Draw Wander Radius
        Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.35f);
        Vector3 center = Application.isPlaying ? initialSpawnPosition : transform.position;
        if (!useWaypoints)
        {
            Gizmos.DrawWireSphere(center, wanderRadius);
        }

        // Draw Trigger Distance
        Gizmos.color = new Color(0.2f, 1f, 0.3f, 0.5f);
        Gizmos.DrawWireSphere(transform.position, triggerDistance);

        // Draw Waypoints
        if (useWaypoints && waypoints != null && waypoints.Length > 0)
        {
            Gizmos.color = Color.yellow;
            for (int i = 0; i < waypoints.Length; i++)
            {
                if (waypoints[i] != null)
                {
                    Gizmos.DrawSphere(waypoints[i].position, 0.3f);
                    int next = (i + 1) % waypoints.Length;
                    if (waypoints[next] != null && (loopWaypoints || i < waypoints.Length - 1))
                    {
                        Gizmos.DrawLine(waypoints[i].position, waypoints[next].position);
                    }
                }
            }
        }
    }
    #endregion
}
