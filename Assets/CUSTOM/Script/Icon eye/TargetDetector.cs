using UnityEngine;

public class TargetDetector : MonoBehaviour
{
    public Camera playerCamera;
    public float detectDistance = 5f;

    public GameObject targetDot;
    public GameObject eyeIcon;

    private GameObject currentObject;

    void Start()
    {
        if (eyeIcon != null) eyeIcon.SetActive(false);
        if (targetDot != null) targetDot.SetActive(true);
    }

    void Update()
    {
        // 🚫 Jika UI sedang terbuka
        if (UIObjectPopup.instance != null && UIObjectPopup.instance.isShowing)
        {
            if (targetDot != null) targetDot.SetActive(false);
            if (eyeIcon != null) eyeIcon.SetActive(false);
            return;
        }

        if (playerCamera == null)
        {
            playerCamera = Camera.main;
            if (playerCamera == null) return;
        }

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, detectDistance))
        {
            InspectableObject obj = hit.collider.GetComponentInParent<InspectableObject>();
            NPCWandererDialogue npc = hit.collider.GetComponentInParent<NPCWandererDialogue>();

            if (hit.collider.CompareTag("object_info") || obj != null || npc != null)
            {
                currentObject = obj != null ? obj.gameObject : (npc != null ? npc.gameObject : hit.collider.gameObject);

                if (targetDot != null) targetDot.SetActive(false);
                if (eyeIcon != null) eyeIcon.SetActive(true);

                return;
            }
        }

        currentObject = null;
        if (targetDot != null) targetDot.SetActive(true);
        if (eyeIcon != null) eyeIcon.SetActive(false);
    }

    public void TryInteract()
    {
        if (currentObject != null)
        {
            NPCWandererDialogue npc = currentObject.GetComponentInParent<NPCWandererDialogue>();
            if (npc != null)
            {
                npc.InteractWithPlayer();
                return;
            }

            InspectableObject obj = currentObject.GetComponentInParent<InspectableObject>();
            if (obj != null)
            {
                obj.ShowDescription();
            }
        }
    }
}
