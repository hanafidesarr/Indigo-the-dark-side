using UnityEngine;
using System.Collections;

public class GhostHorrorFade : MonoBehaviour
{
    public Transform player;

    [Header("Distance")]
    public float disappearDistance = 5f;

    [Header("Fade")]
    public float fadeSpeed = 2f;

    [Header("Flicker")]
    public float flickerDuration = 0f;
    public float flickerInterval = 0f;

    [Header("Sound")]
    public AudioSource audioSource;
    public AudioClip whisperSound;

    private Renderer[] meshRenderers;
    private SpriteRenderer[] spriteRenderers;

    private float alpha = 1f;
    private bool disappearing = false;

    void Start()
    {
        meshRenderers = GetComponentsInChildren<Renderer>();
        spriteRenderers = GetComponentsInChildren<SpriteRenderer>();
    }

    void Update()
    {
        if (player == null || disappearing) return;

        float dist = Vector3.Distance(player.position, transform.position);

        if (dist < disappearDistance)
        {
            StartCoroutine(Disappear());
        }
    }

    IEnumerator Disappear()
    {
        disappearing = true;

        // Play whisper
        if (audioSource && whisperSound)
        {
            audioSource.PlayOneShot(whisperSound);
        }

        // Flicker effect
        float timer = 0;

        while (timer < flickerDuration)
        {
            SetAlpha(Random.Range(0.2f, 1f));
            timer += flickerInterval;
            yield return new WaitForSeconds(flickerInterval);
        }

        // Fade out
        while (alpha > 0)
        {
            alpha -= Time.deltaTime * fadeSpeed;
            SetAlpha(alpha);
            yield return null;
        }

        SetAlpha(0);
    }

    void SetAlpha(float a)
    {
        alpha = Mathf.Clamp01(a);

        foreach (Renderer r in meshRenderers)
        {
            Color c = r.material.color;
            c.a = alpha;
            r.material.color = c;
        }

        foreach (SpriteRenderer sr in spriteRenderers)
        {
            Color c = sr.color;
            c.a = alpha;
            sr.color = c;
        }
    }
}