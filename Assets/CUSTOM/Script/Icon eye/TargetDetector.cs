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
        eyeIcon.SetActive(false);
        targetDot.SetActive(true);
    }

    void Update()
    {
        // 🚫 Jika UI sedang terbuka
        if (UIObjectPopup.instance.isShowing)
        {
            targetDot.SetActive(false);
            eyeIcon.SetActive(false);
            return;
        }

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, detectDistance))
        {
            InspectableObject obj = hit.collider.GetComponentInParent<InspectableObject>();

            if (hit.collider.CompareTag("object_info") || obj != null)
            {
                currentObject = obj.gameObject;

                targetDot.SetActive(false);
                eyeIcon.SetActive(true);

                return;
            }
        }

        currentObject = null;
        targetDot.SetActive(true);
        eyeIcon.SetActive(false);
    }

    public void TryInteract()
    {
        if (currentObject != null)
        {
            InspectableObject obj = currentObject.GetComponent<InspectableObject>();

            if (obj != null)
            {
                obj.ShowDescription();
            }
        }
    }
}