using UnityEngine;

public class LanternFlicker : MonoBehaviour
{
    public Light lanternLight;
    public float minIntensity = 1f;
    public float maxIntensity = 2f;
    public float flickerSpeed = 0.1f;

    private void Start()
    {
        if (lanternLight == null)
            lanternLight = GetComponent<Light>();

        InvokeRepeating(nameof(Flicker), 0f, flickerSpeed);
    }

    void Flicker()
    {
        lanternLight.intensity = Random.Range(minIntensity, maxIntensity);
    }
}
