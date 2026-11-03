using UnityEngine;

public class CatMeow : MonoBehaviour
{
    public Transform player;
    public AudioSource audioSource;

    [Header("Jarak")]
    public float meowDistance = 5f;

    [Header("Volume")]
    public float maxVolume = 1f;

    [Header("Timing")]
    public float minDelay = 0.5f;
    public float maxDelay = 2f;

    private float nextMeowTime;

    void Start()
    {
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        if (player == null)
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null) player = p.transform;
            else if (Camera.main != null) player = Camera.main.transform;
        }

        if (audioSource != null)
            audioSource.volume = 0f;

        nextMeowTime = Time.time + Random.Range(minDelay, maxDelay);
    }

    void Update()
    {
        if (player == null)
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null) player = p.transform;
            else if (Camera.main != null) player = Camera.main.transform;
            if (player == null) return;
        }

        if (audioSource == null)
            return;

        float distance = Vector3.Distance(
            transform.position,
            player.position
        );

        // Volume berdasarkan jarak
        float targetVolume =
            1f - Mathf.Clamp01(distance / meowDistance);

        audioSource.volume = Mathf.Lerp(
            audioSource.volume,
            targetVolume * maxVolume,
            Time.deltaTime * 5f
        );

        // Player dekat
        if (distance <= meowDistance)
        {
            if (Time.time >= nextMeowTime &&
                !audioSource.isPlaying)
            {
                audioSource.Play();

                nextMeowTime =
                    Time.time +
                    Random.Range(minDelay, maxDelay);
            }
        }
    }
}
