using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Komponen reusable untuk alur "NPC 1 mengantar Player bertemu NPC 2":
/// 1. Player selesai berdialog dengan NPC 1 -> NPC 1 berdiri (Sit=false) dan berjalan mengikuti Waypoints ke NPC 2.
/// 2. Tiba di depan NPC 2 -> NPC 1 berhenti dan menghadap ke NPC 2, lalu membuka interaksi dialog NPC 2.
/// 3. NPC 1 tetap menunggu sambil menghadap NPC 2 selama NPC 2 & Player berdialog.
/// 4. Setelah dialog NPC 2 selesai -> GlobalStoryFlags[completionFlagKey] di-set true, dan NPC 1 berjalan pergi.
/// Dapat di-generate 1 klik melalui: Horror Tools/Fitur/A. UI, Dialog & Interaksi/4. NPC 1 Mengantar ke NPC 2.
/// </summary>
public class NPCEscortMeetController : MonoBehaviour
{
    [Header("=== NPC REFERENSI ===")]
    [Tooltip("NPC 1 (Pengantar, misal Petani) yang berjalan mengantar Player setelah dialog pertamanya selesai.")]
    public NPCWandererDialogue npc1;

    [Tooltip("NPC 2 (Tujuan, misal Pak Kepala Desa) yang ditemui oleh NPC 1 & Player.")]
    public NPCWandererDialogue npc2;

    [Header("=== GLOBAL STORY FLAG ===")]
    [Tooltip("Nama flag global di GlobalStoryFlags yang otomatis di-set true saat NPC 2 selesai berdialog dengan Player.")]
    public string completionFlagKey = GlobalStoryFlags.HasTalkedToVillageHead;

    [Tooltip("Reset flag global menjadi false saat scene mulai (cocok untuk testing / ulang chapter).")]
    public bool resetFlagOnStart = false;

    [Header("=== RUTE & POSISI PERTEMUAN ===")]
    [Tooltip("Daftar Waypoint jalur NPC 1 menuju NPC 2 (opsional; titik akhir selalu mengikuti posisi terbaru NPC 2).")]
    public List<Transform> escortWaypoints = new List<Transform>();

    [Tooltip("Offset posisi berhenti NPC 1 relatif terhadap NPC 2 (lokal kanan & depan NPC 2).")]
    public Vector3 meetOffsetFromNPC2 = new Vector3(1.6f, 0f, 1.2f);

    [Tooltip("Kecepatan berjalan NPC 1 saat mengantar Player.")]
    public float walkSpeed = 1.9f;

    [Tooltip("Terrain opsional untuk grounding kaki NPC 1 saat berjalan (kosongkan untuk deteksi otomatis).")]
    public Terrain groundTerrain;

    [Header("=== PERILAKU SAAT BERTEMU & PERGI ===")]
    [Tooltip("Kunci interaksi NPC 2 di awal dan baru aktifkan setelah NPC 1 tiba di depan NPC 2.")]
    public bool unlockNPC2OnArrival = true;

    [Tooltip("NPC 1 menghadap ke NPC 2 saat melapor dan selama NPC 2 berdialog dengan Player.")]
    public bool faceNPC2WhileWaiting = true;

    [Tooltip("Teks laporan singkat saat NPC 1 tiba di depan NPC 2 (kosongkan jika tidak perlu).")]
    public string arrivalReportText = "";

    [Tooltip("NPC 1 berjalan kembali / pergi setelah dialog NPC 2 & Player selesai.")]
    public bool npc1LeavesAfterNPC2Dialogue = true;

    [Tooltip("Default aktif: NPC 1 kembali ke posisi awal/gubuk melewati Waypoints secara terbalik (WP terakhir -> WP 1 -> posisi awal). Nonaktifkan untuk memakai Leave Target Point / Offset.")]
    public bool returnToStartViaWaypoints = true;

    [Tooltip("Titik tujuan pergi NPC 1 jika Return To Start Via Waypoints nonaktif (jika kosong, memakai Leave Offset).")]
    public Transform leaveTargetPoint;

    [Tooltip("Offset tujuan pergi NPC 1 jika Leave Target Point kosong.")]
    public Vector3 leaveOffset = new Vector3(14f, 0f, -12f);

    [Tooltip("Kecepatan berjalan NPC 1 saat pergi.")]
    public float leaveSpeed = 1.6f;

    [Header("=== EVENTS ===")]
    public UnityEvent onNPC1ArrivedAtNPC2 = new UnityEvent();
    public UnityEvent onNPC2DialogueCompleted = new UnityEvent();
    public UnityEvent onNPC1Left = new UnityEvent();

    private bool escortStarted = false;
    private bool npc2Completed = false;

    public bool IsNPC2DialogueCompleted =>
        npc2Completed || (!string.IsNullOrEmpty(completionFlagKey) && GlobalStoryFlags.GetFlag(completionFlagKey));

    private void Start()
    {
        if (resetFlagOnStart && !string.IsNullOrEmpty(completionFlagKey))
        {
            GlobalStoryFlags.SetFlag(completionFlagKey, false);
        }

        if (npc1 != null)
        {
            npc1.onDialogueEnd.RemoveListener(HandleNPC1DialogueEnd);
            npc1.onDialogueEnd.AddListener(HandleNPC1DialogueEnd);
        }

        if (npc2 != null)
        {
            if (unlockNPC2OnArrival)
            {
                npc2.triggerOnProximity = false;
                npc2.triggerOnTouch = false;
                npc2.triggerOnClick = false;
            }
            npc2.onDialogueEnd.RemoveListener(HandleNPC2DialogueEnd);
            npc2.onDialogueEnd.AddListener(HandleNPC2DialogueEnd);
        }
    }

    private void OnDestroy()
    {
        if (npc1 != null) npc1.onDialogueEnd.RemoveListener(HandleNPC1DialogueEnd);
        if (npc2 != null) npc2.onDialogueEnd.RemoveListener(HandleNPC2DialogueEnd);
    }

    public void TriggerEscortManually()
    {
        HandleNPC1DialogueEnd();
    }

    private void HandleNPC1DialogueEnd()
    {
        if (escortStarted || npc1 == null) return;
        escortStarted = true;
        StartCoroutine(EscortMeetRoutine());
    }

    private void HandleNPC2DialogueEnd()
    {
        if (npc2Completed) return;
        npc2Completed = true;

        if (!string.IsNullOrEmpty(completionFlagKey))
        {
            GlobalStoryFlags.SetFlag(completionFlagKey, true);
        }

        onNPC2DialogueCompleted?.Invoke();
    }

    private IEnumerator EscortMeetRoutine()
    {
        Vector3 npc1StartPos = npc1.transform.position;
        Quaternion npc1StartRot = npc1.transform.rotation;

        // Matikan sementara NPCWandererDialogue agar tidak menimpa Animator Walk=true
        npc1.stayInPlace = true;
        npc1.triggerOnProximity = false;
        npc1.triggerOnTouch = false;
        npc1.triggerOnClick = false;
        npc1.enabled = false;

        UnityEngine.AI.NavMeshAgent nav = npc1.GetComponent<UnityEngine.AI.NavMeshAgent>();
        if (nav != null && nav.enabled) nav.enabled = false;

        Animator anim = npc1.animator != null ? npc1.animator : npc1.GetComponentInChildren<Animator>(true);
        bool wasSittingInitially = GetAnimatorBoolSafe(anim, "Sit");
        if (anim != null)
        {
            anim.enabled = true;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            anim.applyRootMotion = false;
            anim.speed = 1f;
            SetAnimatorBoolSafe(anim, "Sit", false);
            SetAnimatorBoolSafe(anim, npc1.walkBoolParameter, true);
        }

        Terrain activeTerrain = ResolveTerrain(npc1.transform.position);

        List<Vector3> route = new List<Vector3>();
        if (escortWaypoints != null)
        {
            for (int i = 0; i < escortWaypoints.Count; i++)
            {
                if (escortWaypoints[i] != null) route.Add(escortWaypoints[i].position);
            }
        }

        if (npc2 != null)
        {
            Vector3 meetPos = GetNPC2MeetPosition();
            if (route.Count == 0 || Vector3.Distance(route[route.Count - 1], meetPos) > 1.2f)
            {
                route.Add(meetPos);
            }
        }

        for (int i = 0; i < route.Count; i++)
        {
            Vector3 target = route[i];
            float elapsed = 0f;
            while (elapsed < 16f && npc1 != null)
            {
                elapsed += Time.deltaTime;
                if (i == route.Count - 1 && npc2 != null)
                {
                    target = GetNPC2MeetPosition();
                }

                Vector3 cur = npc1.transform.position;
                Vector3 toTarget = target - cur;
                toTarget.y = 0f;
                if (toTarget.magnitude <= 0.6f) break;

                Vector3 dir = toTarget.normalized;
                Vector3 next = cur + dir * (walkSpeed * Time.deltaTime);
                float gY = SampleWalkableGroundY(next, activeTerrain, npc1.transform, cur.y);
                next.y = Mathf.MoveTowards(cur.y, gY, Time.deltaTime * 6.0f);
                npc1.transform.position = next;
                npc1.transform.rotation = Quaternion.Slerp(
                    npc1.transform.rotation,
                    Quaternion.LookRotation(dir, Vector3.up),
                    Time.deltaTime * 6f
                );
                yield return null;
            }
        }

        if (anim != null) SetAnimatorBoolSafe(anim, npc1.walkBoolParameter, false);

        // Hadapkan NPC 1 ke NPC 2 saat tiba
        if (faceNPC2WhileWaiting && npc1 != null && npc2 != null)
        {
            Vector3 toNpc2 = npc2.transform.position - npc1.transform.position;
            toNpc2.y = 0f;
            if (toNpc2.sqrMagnitude > 0.01f)
            {
                npc1.transform.rotation = Quaternion.LookRotation(toNpc2.normalized, Vector3.up);
            }
        }

        if (!string.IsNullOrEmpty(arrivalReportText) && UnifiedSubtitleUI.Instance != null)
        {
            UnifiedSubtitleUI.Instance.EnqueuePlayerSubtitle(arrivalReportText, 4.0f);
        }

        if (unlockNPC2OnArrival && npc2 != null)
        {
            npc2.triggerOnProximity = true;
            npc2.triggerOnTouch = true;
            npc2.triggerOnClick = true;
        }

        onNPC1ArrivedAtNPC2?.Invoke();

        // Tunggu sampai dialog NPC 2 & Player selesai (via local event atau GlobalStoryFlags)
        while (!IsNPC2DialogueCompleted && npc1 != null)
        {
            if (faceNPC2WhileWaiting && npc2 != null)
            {
                Vector3 toNpc2 = npc2.transform.position - npc1.transform.position;
                toNpc2.y = 0f;
                if (toNpc2.sqrMagnitude > 0.01f)
                {
                    npc1.transform.rotation = Quaternion.Slerp(
                        npc1.transform.rotation,
                        Quaternion.LookRotation(toNpc2.normalized, Vector3.up),
                        Time.unscaledDeltaTime * 6f
                    );
                }
            }
            yield return null;
        }

        if (!npc1LeavesAfterNPC2Dialogue || npc1 == null) yield break;

        yield return new WaitForSeconds(0.6f);

        if (anim != null)
        {
            SetAnimatorBoolSafe(anim, "Sit", false);
            SetAnimatorBoolSafe(anim, npc1.walkBoolParameter, true);
        }

        if (returnToStartViaWaypoints)
        {
            // Berjalan balik melalui waypoints (WP terakhir -> WP 1) lalu kembali ke posisi awal
            List<Vector3> returnRoute = new List<Vector3>();
            if (escortWaypoints != null && escortWaypoints.Count > 0)
            {
                for (int i = escortWaypoints.Count - 1; i >= 0; i--)
                {
                    if (escortWaypoints[i] != null) returnRoute.Add(escortWaypoints[i].position);
                }
            }
            if (returnRoute.Count == 0 || Vector3.Distance(returnRoute[returnRoute.Count - 1], npc1StartPos) > 0.8f)
            {
                returnRoute.Add(npc1StartPos);
            }

            for (int rIdx = 0; rIdx < returnRoute.Count; rIdx++)
            {
                Vector3 retTarget = returnRoute[rIdx];
                bool isFinalStartLeg = (rIdx == returnRoute.Count - 1);
                float retElapsed = 0f;
                while (retElapsed < 14f && npc1 != null)
                {
                    retElapsed += Time.deltaTime;
                    Vector3 cur = npc1.transform.position;
                    Vector3 toRet = retTarget - cur;
                    toRet.y = 0f;
                    if (toRet.magnitude <= 0.55f) break;

                    Vector3 dir = toRet.normalized;
                    Vector3 next = cur + dir * (leaveSpeed * Time.deltaTime);
                    if (isFinalStartLeg)
                    {
                        next.y = Mathf.MoveTowards(cur.y, npc1StartPos.y, Time.deltaTime * 4.0f);
                    }
                    else
                    {
                        float gY = SampleWalkableGroundY(next, activeTerrain, npc1.transform, cur.y);
                        next.y = Mathf.MoveTowards(cur.y, gY, Time.deltaTime * 6.0f);
                    }
                    npc1.transform.position = next;
                    npc1.transform.rotation = Quaternion.Slerp(
                        npc1.transform.rotation,
                        Quaternion.LookRotation(dir, Vector3.up),
                        Time.deltaTime * 6f
                    );
                    yield return null;
                }
            }

            if (npc1 != null)
            {
                npc1.transform.position = npc1StartPos;
                npc1.transform.rotation = npc1StartRot;
            }
            if (anim != null)
            {
                SetAnimatorBoolSafe(anim, npc1.walkBoolParameter, false);
                if (wasSittingInitially) SetAnimatorBoolSafe(anim, "Sit", true);
            }
        }
        else
        {
            Vector3 leavePos = leaveTargetPoint != null
                ? leaveTargetPoint.position
                : npc1.transform.position + leaveOffset;

            float leaveElapsed = 0f;
            while (leaveElapsed < 10f && npc1 != null)
            {
                leaveElapsed += Time.deltaTime;
                Vector3 cur = npc1.transform.position;
                Vector3 toLeave = leavePos - cur;
                toLeave.y = 0f;
                if (toLeave.magnitude <= 0.6f) break;

                Vector3 dir = toLeave.normalized;
                Vector3 next = cur + dir * (leaveSpeed * Time.deltaTime);
                next.y = SampleWalkableGroundY(next, activeTerrain, npc1.transform, cur.y);
                npc1.transform.position = next;
                npc1.transform.rotation = Quaternion.Slerp(
                    npc1.transform.rotation,
                    Quaternion.LookRotation(dir, Vector3.up),
                    Time.deltaTime * 5f
                );
                yield return null;
            }

            if (anim != null) SetAnimatorBoolSafe(anim, npc1.walkBoolParameter, false);
        }

        onNPC1Left?.Invoke();
    }

    private Vector3 GetNPC2MeetPosition()
    {
        if (npc2 == null) return transform.position;
        return npc2.transform.position
            + npc2.transform.right * meetOffsetFromNPC2.x
            + Vector3.up * meetOffsetFromNPC2.y
            + npc2.transform.forward * meetOffsetFromNPC2.z;
    }

    private Terrain ResolveTerrain(Vector3 pos)
    {
        if (groundTerrain != null) return groundTerrain;
        Terrain[] terrains = Terrain.activeTerrains;
        for (int i = 0; i < terrains.Length; i++)
        {
            Terrain t = terrains[i];
            if (t == null || t.terrainData == null) continue;
            Vector3 tp = t.transform.position;
            Vector3 ts = t.terrainData.size;
            if (pos.x >= tp.x && pos.x <= tp.x + ts.x && pos.z >= tp.z && pos.z <= tp.z + ts.z)
            {
                return t;
            }
        }
        return Terrain.activeTerrain;
    }

    /// <summary>
    /// Mendeteksi tinggi permukaan pijakan tertinggi di posisi NPC:
    /// menggabungkan Terrain.SampleHeight dan Raycast ke lantai/jembatan/ramp di atas tanah
    /// agar NPC otomatis naik ke atas jembatan (tidak menembus ke dasar sungai).
    /// </summary>
    private static float SampleWalkableGroundY(Vector3 pos, Terrain activeTerrain, Transform selfRoot, float fallbackY)
    {
        float bestY = activeTerrain != null
            ? activeTerrain.SampleHeight(pos) + activeTerrain.transform.position.y
            : fallbackY;

        // Mulai raycast dari setinggi pinggang (+1.15m) agar tidak menabrak atap/overhang di atas kepala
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
            if (hits[i].point.y > maxStepUpY) continue; // Abaikan atap agar NPC tidak meloncat

            if (hits[i].point.y > bestY)
            {
                bestY = hits[i].point.y;
            }
        }

        return bestY;
    }

    private static bool GetAnimatorBoolSafe(Animator anim, string paramName)
    {
        if (anim == null || string.IsNullOrEmpty(paramName)) return false;
        AnimatorControllerParameter[] parameters = anim.parameters;
        for (int i = 0; i < parameters.Length; i++)
        {
            if (parameters[i].type == AnimatorControllerParameterType.Bool && parameters[i].name == paramName)
            {
                return anim.GetBool(paramName);
            }
        }
        return false;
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

    private void OnDrawGizmos()
    {
        List<Vector3> pts = new List<Vector3>();
        if (npc1 != null) pts.Add(npc1.transform.position);
        if (escortWaypoints != null)
        {
            for (int i = 0; i < escortWaypoints.Count; i++)
            {
                if (escortWaypoints[i] != null) pts.Add(escortWaypoints[i].position);
            }
        }
        if (npc2 != null) pts.Add(GetNPC2MeetPosition());

        Gizmos.color = new Color(0.2f, 0.95f, 0.55f, 0.9f);
        for (int i = 0; i < pts.Count; i++)
        {
            Gizmos.DrawSphere(pts[i] + Vector3.up * 0.25f, 0.22f);
            if (i + 1 < pts.Count)
            {
                Gizmos.DrawLine(pts[i] + Vector3.up * 0.25f, pts[i + 1] + Vector3.up * 0.25f);
            }
        }

        if (leaveTargetPoint != null && npc2 != null)
        {
            Gizmos.color = new Color(1f, 0.7f, 0.2f, 0.85f);
            Gizmos.DrawLine(GetNPC2MeetPosition() + Vector3.up * 0.25f, leaveTargetPoint.position + Vector3.up * 0.25f);
            Gizmos.DrawWireSphere(leaveTargetPoint.position + Vector3.up * 0.25f, 0.28f);
        }
    }
}
