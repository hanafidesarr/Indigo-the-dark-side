using UnityEngine;

[ExecuteAlways]
public class BillboardFaceCamera : MonoBehaviour
{
    private Camera m_cam;

    private void OnEnable()
    {
        FindActiveCamera();
    }

    private void Update()
    {
        if (m_cam == null || !m_cam.isActiveAndEnabled)
        {
            FindActiveCamera();
            if (m_cam == null) return;
        }

        Vector3 dir = transform.position - m_cam.transform.position;
        dir.y = 0; // Kunci rotasi pitch/roll agar pohon tetap berdiri tegak lurus
        if (dir.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.LookRotation(dir);
        }
    }

    private void FindActiveCamera()
    {
        m_cam = Camera.main;
        if (m_cam == null)
        {
            Camera[] cams = Camera.allCameras;
            for (int i = 0; i < cams.Length; i++)
            {
                if (cams[i] != null && cams[i].isActiveAndEnabled)
                {
                    m_cam = cams[i];
                    break;
                }
            }
        }
    }
}
