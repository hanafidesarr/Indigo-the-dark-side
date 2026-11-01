using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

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

    [Header("=== RANDOM WANDER (Jika useWaypoints = False) ===")]
    public float wanderRadius = 6f;

    [Header("=== MOVEMENT SETTINGS ===")]
    public float moveSpeed = 1.6f;
    public float waitTimeAtPoint = 2.5f;
    public float rotationSpeed = 6f;

    [Header("=== ANIMATION ===")]
    public Animator animator;
    public string walkBoolParameter = "Walk";

    [Header("=== PLAYER INTERACTION / TRIGGER ===")]
    [Tooltip("Jarak deteksi otomatis pemain (mendekat / menyentuh).")]
    public float triggerDistance = 2.5f;
    public bool triggerOnProximity = true;
    public bool triggerOnTouch = true;
    public bool triggerOnClick = true;
    public float dialogueCooldown = 4f;
    public float leaveDistanceToResume = 4.5f;
    public Transform playerTransform;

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
    private float pathCheckDelay = 0f;
    private bool isTalking = false;
    private bool isWaiting = false;
    private Vector3 currentDestination;
    private Vector3 initialSpawnPosition;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
        initialSpawnPosition = transform.position;

        if (agent != null)
        {
            agent.speed = moveSpeed;
            agent.stoppingDistance = waypointStoppingDistance;
            agent.angularSpeed = rotationSpeed * 60f;
        }
    }

    void Start()
    {
        FindPlayerReference();

        // Snap firmly to NavMesh if available
        if (agent != null && agent.isActiveAndEnabled && !agent.isOnNavMesh)
        {
            NavMeshHit hit;
            if (NavMesh.SamplePosition(transform.position, out hit, 5f, NavMesh.AllAreas))
            {
                agent.Warp(hit.position);
                initialSpawnPosition = transform.position;
            }
        }

        // Seed default dialogue if empty
        if (dialogues.Count == 0)
        {
            dialogues.Add(new DialogueLine
            {
                speakerName = "Sosok Misterius",
                speechText = "Tolong... tempat ini sangat dingin dan membingungkan...",
                playerThought = "Ada orang lain di sini? Bagaimana dia bisa selamat?"
            });
            dialogues.Add(new DialogueLine
            {
                speakerName = "Sosok Misterius",
                speechText = "Ada yang berdiri di balik pintu... dia tidak punya wajah...",
                playerThought = "Bicara apa dia... suasananya makin mengerikan."
            });
        }

        isWaiting = false;
        PickNextDestination();
    }

    void Update()
    {
        if (cooldownTimer > 0f)
        {
            cooldownTimer -= Time.deltaTime;
        }

        if (playerTransform == null)
        {
            FindPlayerReference();
        }

        // Check proximity trigger
        if (!isTalking && cooldownTimer <= 0f && triggerOnProximity && playerTransform != null)
        {
            float distToPlayer = Vector3.Distance(transform.position, playerTransform.position);
            if (distToPlayer <= triggerDistance)
            {
                TriggerDialogue();
            }
        }

        if (isTalking)
        {
            UpdateTalkingState();
        }
        else
        {
            UpdateMovement();
        }

        UpdateAnimation();
    }

    void FindPlayerReference()
    {
        // 1. Tag Player
        GameObject p = GameObject.FindWithTag("Player");
        if (p != null)
        {
            playerTransform = p.transform;
            return;
        }

        // 2. PlayerController
        var pc = Object.FindFirstObjectByType<PlayerController>();
        if (pc != null)
        {
            playerTransform = pc.transform;
            return;
        }

        // 3. Camera Main
        if (Camera.main != null)
        {
            playerTransform = Camera.main.transform;
        }
    }

    #region Movement Logic
    void UpdateMovement()
    {
        if (isWaiting)
        {
            waitTimer -= Time.deltaTime;
            if (waitTimer <= 0f)
            {
                isWaiting = false;
                PickNextDestination();
            }
            return;
        }

        if (pathCheckDelay > 0f)
        {
            pathCheckDelay -= Time.deltaTime;
            MoveTowardsDestination();
            return;
        }

        if (useWaypoints)
        {
            HandleWaypointMovement();
        }
        else
        {
            HandleRandomWander();
        }
    }

    void PickNextDestination()
    {
        if (useWaypoints)
        {
            if (waypoints == null || waypoints.Length == 0)
            {
                currentDestination = initialSpawnPosition;
                return;
            }

            Transform wp = waypoints[currentWaypointIndex];
            if (wp != null)
            {
                currentDestination = wp.position;
                SetAgentDestination(currentDestination);
            }
        }
        else
        {
            // Pick a point around initial spawn position within wanderRadius
            bool foundValid = false;
            Vector3 center = initialSpawnPosition;

            for (int attempt = 0; attempt < 15; attempt++)
            {
                Vector2 circle = Random.insideUnitCircle.normalized * Random.Range(Mathf.Max(2.0f, wanderRadius * 0.35f), wanderRadius);
                Vector3 candidate = center + new Vector3(circle.x, 0f, circle.y);

                NavMeshHit hit;
                if (NavMesh.SamplePosition(candidate, out hit, 4.0f, NavMesh.AllAreas))
                {
                    if (Vector3.Distance(hit.position, transform.position) >= 1.5f)
                    {
                        currentDestination = hit.position;
                        foundValid = true;
                        break;
                    }
                }
            }

            if (!foundValid)
            {
                Vector2 fallbackCircle = Random.insideUnitCircle.normalized * Random.Range(2.0f, wanderRadius);
                currentDestination = center + new Vector3(fallbackCircle.x, 0f, fallbackCircle.y);
            }

            isWaiting = false;
            SetAgentDestination(currentDestination);
        }
    }

    void HandleWaypointMovement()
    {
        if (waypoints == null || waypoints.Length == 0) return;

        float remainingDist = GetRemainingDistance();
        if (remainingDist <= waypointStoppingDistance)
        {
            // Reach waypoint
            isWaiting = true;
            waitTimer = waitTimeAtPoint;

            if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh)
            {
                agent.isStopped = true;
                agent.velocity = Vector3.zero;
            }

            currentWaypointIndex++;
            if (currentWaypointIndex >= waypoints.Length)
            {
                currentWaypointIndex = loopWaypoints ? 0 : waypoints.Length - 1;
            }
        }
        else
        {
            MoveTowardsDestination();
        }
    }

    void HandleRandomWander()
    {
        float remainingDist = GetRemainingDistance();
        if (remainingDist <= waypointStoppingDistance)
        {
            isWaiting = true;
            waitTimer = waitTimeAtPoint;

            if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh)
            {
                agent.isStopped = true;
                agent.velocity = Vector3.zero;
            }
        }
        else
        {
            MoveTowardsDestination();
        }
    }

    float GetRemainingDistance()
    {
        if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh)
        {
            if (agent.pathPending) return 999f;
            if (!agent.hasPath) return 0f;
            return agent.remainingDistance;
        }

        Vector3 diff = currentDestination - transform.position;
        diff.y = 0;
        return diff.magnitude;
    }

    void SetAgentDestination(Vector3 dest)
    {
        pathCheckDelay = 0.35f;
        if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh)
        {
            agent.isStopped = false;
            agent.SetDestination(dest);
        }
    }

    void MoveTowardsDestination()
    {
        // Fallback smooth movement if NavMeshAgent is not active/available
        if (agent == null || !agent.isActiveAndEnabled || !agent.isOnNavMesh)
        {
            Vector3 dir = (currentDestination - transform.position);
            dir.y = 0;
            if (dir.sqrMagnitude > 0.01f)
            {
                Quaternion targetRot = Quaternion.LookRotation(dir);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
                transform.position = Vector3.MoveTowards(transform.position, currentDestination, moveSpeed * Time.deltaTime);
            }
        }
    }
    #endregion

    #region Interaction & Dialogue Logic
    public void TriggerDialogue()
    {
        if (isTalking) return;
        if (dialogues == null || dialogues.Count == 0) return;

        isTalking = true;
        if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }

        DialogueLine line = GetNextDialogueLine();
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

    void ShowDialogueUI(DialogueLine line)
    {
        if (line == null) return;

        UIObjectPopup popup = UIObjectPopup.instance;
        if (popup == null)
        {
            popup = Object.FindFirstObjectByType<UIObjectPopup>(FindObjectsInactive.Include);
            if (popup != null) UIObjectPopup.instance = popup;
        }

        if (popup != null)
        {
            popup.gameObject.SetActive(true);
            popup.Show(line.speakerName, line.speechText, line.playerThought, line.portraitImage);
        }
        else
        {
            Debug.Log($"[{line.speakerName}]: {line.speechText} (Player: {line.playerThought})");
        }
    }

    void UpdateTalkingState()
    {
        // Face Player horizontally
        if (lookAtPlayerWhileTalking && playerTransform != null)
        {
            Vector3 lookDirection = playerTransform.position - transform.position;
            lookDirection.y = 0f;
            if (lookDirection.sqrMagnitude > 0.01f)
            {
                Quaternion targetRot = Quaternion.LookRotation(lookDirection);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, lookAtTurnSpeed * Time.deltaTime);
            }
        }

        // Close dialogue when player walks away or popup closed
        UIObjectPopup popup = UIObjectPopup.instance;
        bool popupInactive = (popup != null && !popup.isShowing);

        bool playerLeft = false;
        if (playerTransform != null)
        {
            float dist = Vector3.Distance(transform.position, playerTransform.position);
            if (dist > leaveDistanceToResume)
            {
                playerLeft = true;
            }
        }

        if (popupInactive || playerLeft)
        {
            EndDialogue();
        }
    }

    public void EndDialogue()
    {
        if (!isTalking) return;

        isTalking = false;
        cooldownTimer = dialogueCooldown;

        if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh)
        {
            agent.isStopped = false;
        }
        PickNextDestination();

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

    // Called if inspected by PlayerInteract raycast
    public void InteractWithPlayer()
    {
        if (triggerOnClick && !isTalking && cooldownTimer <= 0f)
        {
            TriggerDialogue();
        }
    }
    #endregion

    #region Animation
    void UpdateAnimation()
    {
        if (animator == null) return;

        bool moving = false;
        if (!isTalking && !isWaiting)
        {
            if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh)
            {
                moving = agent.velocity.sqrMagnitude > 0.05f;
            }
            else
            {
                Vector3 diff = currentDestination - transform.position;
                diff.y = 0f;
                moving = diff.sqrMagnitude > (waypointStoppingDistance * waypointStoppingDistance);
            }
        }

        if (!string.IsNullOrEmpty(walkBoolParameter))
        {
            animator.SetBool(walkBoolParameter, moving);
        }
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
