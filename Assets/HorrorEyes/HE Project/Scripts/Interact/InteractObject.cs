using UnityEngine;
using UnityEngine.Events;

public class InteractObject : MonoBehaviour
{
    public UnityEvent Interact_Event;
    public int m_itemToInteractId = -1;
    [Tooltip("Opsional: Teks kustom saat item yang dibutuhkan belum dimiliki (kosongkan untuk memakai teks default 'Kamu membutuhkan ...').")]
    [TextArea(1, 3)]
    public string m_customNeedItemText;
    public bool m_useOneTime;
    public bool m_removeItemAfterUse;
    [HideInInspector]
    public bool m_used;

    public void Interact()
    {
        if (!m_used)
        {
            if (m_useOneTime)
            {
                m_used = true;
            }
            Interact_Event.Invoke();
        }
    }

}
