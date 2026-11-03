using UnityEngine;
using System.Collections;

public class CutsceneAutoStart : MonoBehaviour
{
    [Header("Cutscene")]
    public GlobalCutsceneController cutsceneController;

    [Header("Player")]
    public Transform player;

    [Header("Target Position")]
    public Transform targetPosition;

    [Header("Transition Fade")]
    [Tooltip("CanvasGroup fade yang digunakan oleh SceneTransitionTrigger.")]
    public CanvasGroup transitionFadeCanvas;

    [Header("Timing")]
    [Tooltip("Waktu tunggu setelah transition selesai sebelum cutscene dimulai.")]
    public float startDelay = 0.5f;

    [Tooltip("Jarak maksimum player dari target.")]
    public float detectDistance = 0.5f;

    [Header("Settings")]
    public bool playOnce = true;

    private bool hasPlayed = false;
    private bool waitingForFade = false;

    public bool IsPendingPlay()
    {
        if (playOnce && hasPlayed) return false;
        if (cutsceneController == null) return false;
        if (player == null)
        {
            PlayerController pc = Object.FindFirstObjectByType<PlayerController>();
            if (pc != null) player = pc.transform;
        }
        if (player == null || targetPosition == null) return false;
        return Vector3.Distance(player.position, targetPosition.position) <= detectDistance;
    }

    private void Start()
    {
        if (player == null)
        {
            PlayerController pc = Object.FindFirstObjectByType<PlayerController>();
            if (pc != null) player = pc.transform;
        }

        // HANYA kunci gameplay jika player benar-benar berada di titik transisi ini (jarak <= detectDistance)
        // Jika scene dibuka normal / editor play tanpa melalui teleport trigger, JANGAN kunci gameplay!
        if (!IsPendingPlay())
        {
            return;
        }

        if (GameControll.Instance != null)
        {
            GameControll.Instance.LockGameplayForCutscene();
        }
        else if (player != null)
        {
            PlayerController pc = player.GetComponent<PlayerController>();
            if (pc != null) pc.locked = true;
        }

        StartCoroutine(WaitForTransition());
    }

    private IEnumerator WaitForTransition()
    {
        // Tunggu satu frame agar semua object selesai initialize
        yield return null;

        while (true)
        {
            if (playOnce && hasPlayed)
                yield break;

            if (cutsceneController == null)
            {
                yield return null;
                continue;
            }

            if (player == null)
            {
                yield return null;
                continue;
            }

            if (targetPosition == null)
            {
                yield return null;
                continue;
            }

            // =====================================================
            // CEK PLAYER SUDAH DI TARGET
            // =====================================================

            float distance = Vector3.Distance(
                player.position,
                targetPosition.position
            );

            if (distance > detectDistance)
            {
                yield return null;
                continue;
            }

            // =====================================================
            // CEK TRANSITION FADE SUDAH SELESAI
            // =====================================================

            if (transitionFadeCanvas != null)
            {
                // Jika alpha masih > 0.05 berarti masih fade / hitam
                if (transitionFadeCanvas.alpha > 0.05f)
                {
                    yield return null;
                    continue;
                }
            }

            // =====================================================
            // JANGAN MULAI JIKA CUTSCENE SEDANG BERJALAN
            // =====================================================

            if (cutsceneController.IsPlaying())
            {
                yield return null;
                continue;
            }

            // =====================================================
            // TRANSITION SUDAH SELESAI
            // =====================================================

            if (!waitingForFade)
            {
                waitingForFade = true;

                Debug.Log(
                    "[CutsceneAutoStart] Transition selesai. Menunggu sebelum cutscene..."
                );

                yield return new WaitForSeconds(startDelay);

                // Cek ulang posisi player
                distance = Vector3.Distance(
                    player.position,
                    targetPosition.position
                );

                // Cek ulang fade
                bool fadeFinished = true;

                if (transitionFadeCanvas != null)
                {
                    fadeFinished =
                        transitionFadeCanvas.alpha <= 0.05f;
                }

                if (distance <= detectDistance &&
                    fadeFinished &&
                    !cutsceneController.IsPlaying())
                {
                    Debug.Log(
                        "[CutsceneAutoStart] Memulai cutscene."
                    );

                    hasPlayed = true;

                    cutsceneController.PlayCutscene();

                    yield break;
                }

                waitingForFade = false;
            }

            yield return null;
        }
    }
}