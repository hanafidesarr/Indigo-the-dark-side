using UnityEngine;

public class PlayerInteract : MonoBehaviour
{
    public Camera playerCamera;
    public float interactDistance = 5f;

    void Update()
    {
        if (GameControll.Instance != null && !GameControll.IsGameStarted)
            return;

        PlayerController pc = GetComponent<PlayerController>();
        if (pc != null && pc.locked)
            return;

        if (Input.GetMouseButtonDown(0))
        {
            if (playerCamera == null)
            {
                playerCamera = Camera.main;
            }

            if (playerCamera == null) return;

            Ray ray = playerCamera.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;

            if (Physics.Raycast(ray, out hit, interactDistance))
            {
                NPCWandererDialogue npc = hit.collider.GetComponentInParent<NPCWandererDialogue>();
                if (npc != null)
                {
                    npc.InteractWithPlayer();
                    return;
                }

                InspectableObject obj = hit.collider.GetComponent<InspectableObject>();
                if (obj != null)
                {
                    obj.ShowDescription();
                }
            }
        }
    }
}
