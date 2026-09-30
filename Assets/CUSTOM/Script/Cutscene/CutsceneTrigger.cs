using UnityEngine;

public class CutsceneTrigger : MonoBehaviour
{
    [Header("Cutscene")]
    public GlobalCutsceneController cutsceneController;

    [Header("Trigger")]
    public bool playOnce = true;

    private bool hasTriggered = false;

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        if (playOnce && hasTriggered)
            return;

        if (cutsceneController == null)
        {
            Debug.LogWarning(
                "Cutscene Controller belum diisi.",
                this
            );

            return;
        }

        if (cutsceneController.IsPlaying())
            return;

        hasTriggered = true;

        cutsceneController.PlayCutscene();
    }
}