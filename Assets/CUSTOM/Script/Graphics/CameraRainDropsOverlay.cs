using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Menampilkan efek tetesan air hujan & bekas rintik air mengalir pada POV kamera / layar screen player:
/// - Sangat realistis: Tetesan air memercik ke kaca kamera, beberapa mengalir turun ke bawah (drip), dan beberapa mengembun di tepi layar.
/// - Sangat ringan untuk HP Android RAM 3GB: Menggunakan Canvas UI Screen Space Overlay dengan 20-25 elemen teroptimasi (0 draw call overhead).
/// - Fading halus saat hujan mulai dan saat hujan berhenti.
/// </summary>
public class CameraRainDropsOverlay : MonoBehaviour
{
    public static CameraRainDropsOverlay Instance { get; private set; }

    [Header("=== SPRITES & MATERIALS ===")]
    public Sprite beadSprite;
    public Sprite dripSprite;

    [Header("=== DROPLET CONFIGURATION ===")]
    [Range(10, 40)]
    public int totalDrops = 24;
    public float minDropSize = 25f;
    public float maxDropSize = 65f;

    [Header("=== RUNTIME STATE ===")]
    [Range(0f, 1f)]
    public float currentAlpha = 0f;
    public bool isRainActive = false;

    private CanvasGroup canvasGroup;
    private RectTransform panelRect;
    private List<DropletItem> droplets = new List<DropletItem>();
    private Coroutine fadeRoutine;

    private class DropletItem
    {
        public RectTransform rect;
        public Image img;
        public bool isDripping;
        public float slideSpeed;
        public float baseAlpha;
        public float currentLife;
        public float maxLife;
        public float initialScale;
    }

    private void Awake()
    {
        Instance = this;
        EnsurePanelAndSprites();
    }

    private void Start()
    {
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
        }
    }

    private void EnsurePanelAndSprites()
    {
        // 1. Cari atau muat sprite (Resources -> Fallback Editor -> Fallback Prosedural Anti-Hitam)
        if (beadSprite == null)
        {
            beadSprite = Resources.Load<Sprite>("RainDrops/tex_raindrop_bead");
            if (beadSprite == null) beadSprite = Resources.Load<Sprite>("tex_raindrop_bead");
#if UNITY_EDITOR
            if (beadSprite == null)
            {
                beadSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/CUSTOM/Texture/tex_raindrop_bead.png");
            }
#endif
            if (beadSprite == null)
            {
                beadSprite = CreateProceduralDropSprite(false);
            }
        }

        if (dripSprite == null)
        {
            dripSprite = Resources.Load<Sprite>("RainDrops/tex_raindrop_drip");
            if (dripSprite == null) dripSprite = Resources.Load<Sprite>("tex_raindrop_drip");
#if UNITY_EDITOR
            if (dripSprite == null)
            {
                dripSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/CUSTOM/Texture/tex_raindrop_drip.png");
            }
#endif
            if (dripSprite == null)
            {
                dripSprite = CreateProceduralDropSprite(true);
            }
        }

        // 2. Pastikan berada di dalam Canvas
        Canvas parentCanvas = GetComponentInParent<Canvas>();
        if (parentCanvas == null)
        {
            GameObject canvasObj = GameObject.Find("CANVAS_STORY_PROLOGUE");
            if (canvasObj != null)
            {
                parentCanvas = canvasObj.GetComponent<Canvas>();
                transform.SetParent(canvasObj.transform, false);
            }
        }

        panelRect = GetComponent<RectTransform>();
        if (panelRect == null) panelRect = gameObject.AddComponent<RectTransform>();

        // Rentangkan penuh ke seluruh layar
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = Vector2.zero;
        panelRect.anchoredPosition = Vector2.zero;

        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;
        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;

        // 3. Inisialisasi pool droplet jika belum ada
        if (droplets.Count == 0 && transform.childCount == 0)
        {
            GenerateDroplets();
        }
        else if (droplets.Count == 0 && transform.childCount > 0)
        {
            for (int i = 0; i < transform.childCount; i++)
            {
                Transform child = transform.GetChild(i);
                Image img = child.GetComponent<Image>();
                RectTransform rt = child.GetComponent<RectTransform>();
                if (img != null && rt != null)
                {
                    bool isDrip = child.name.Contains("Drip");
                    if (img.sprite == null)
                    {
                        img.sprite = isDrip ? dripSprite : beadSprite;
                    }
                    img.color = new Color(0.92f, 0.96f, 1.0f, 0.85f);

                    DropletItem item = new DropletItem
                    {
                        rect = rt,
                        img = img,
                        isDripping = isDrip,
                        slideSpeed = isDrip ? Random.Range(35f, 95f) : 0f,
                        baseAlpha = Random.Range(0.6f, 0.95f),
                        maxLife = Random.Range(3f, 7f),
                        currentLife = Random.Range(0f, 5f),
                        initialScale = Random.Range(0.85f, 1.25f)
                    };
                    droplets.Add(item);
                }
            }
        }
        else
        {
            // Jika sudah ada droplets di list, pastikan spritenya tidak ada yang null
            for (int i = 0; i < droplets.Count; i++)
            {
                if (droplets[i].img != null && droplets[i].img.sprite == null)
                {
                    droplets[i].img.sprite = droplets[i].isDripping ? dripSprite : beadSprite;
                    droplets[i].img.color = new Color(0.92f, 0.96f, 1.0f, 0.85f);
                }
            }
        }
    }

    private static Sprite CreateProceduralDropSprite(bool isDrip)
    {
        int width = 64;
        int height = isDrip ? 128 : 64;
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        Color[] pixels = new Color[width * height];
        Vector2 center = new Vector2((width - 1) * 0.5f, (height - 1) * (isDrip ? 0.35f : 0.5f));
        float maxRadius = (width - 1) * 0.48f;

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float dist;
                if (isDrip)
                {
                    float dy = y - center.y;
                    float dx = x - center.x;
                    float stretch = dy > 0 ? (1.0f + dy / (height * 0.6f)) : 1.0f;
                    dist = Mathf.Sqrt((dx * stretch) * (dx * stretch) + dy * dy);
                }
                else
                {
                    dist = Vector2.Distance(new Vector2(x, y), center);
                }

                float normDist = Mathf.Clamp01(dist / maxRadius);
                if (normDist < 1.0f)
                {
                    float alpha = Mathf.SmoothStep(1.0f, 0.0f, normDist) * 0.8f;
                    float hDist = Vector2.Distance(new Vector2(x, y), center + new Vector2(-maxRadius * 0.25f, maxRadius * 0.25f));
                    float highlight = Mathf.Clamp01(1.0f - (hDist / (maxRadius * 0.4f)));
                    pixels[y * width + x] = new Color(0.94f + highlight * 0.06f, 0.97f + highlight * 0.03f, 1.0f, Mathf.Clamp01(alpha + highlight * 0.35f));
                }
                else
                {
                    pixels[y * width + x] = Color.clear;
                }
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f));
    }

    private void GenerateDroplets()
    {
        droplets.Clear();
        int dripCount = Mathf.RoundToInt(totalDrops * 0.45f);

        for (int i = 0; i < totalDrops; i++)
        {
            bool isDrip = i < dripCount;
            GameObject dropGO = new GameObject(isDrip ? $"RainDrop_Drip_{i + 1}" : $"RainDrop_Bead_{i + 1}");
            dropGO.transform.SetParent(transform, false);

            RectTransform rt = dropGO.AddComponent<RectTransform>();
            Image img = dropGO.AddComponent<Image>();
            img.raycastTarget = false;

            if (isDrip && dripSprite != null)
            {
                img.sprite = dripSprite;
            }
            else if (beadSprite != null)
            {
                img.sprite = beadSprite;
            }

            img.color = new Color(0.92f, 0.96f, 1.0f, 0.85f);

            float size = Random.Range(minDropSize, maxDropSize);
            if (isDrip)
            {
                rt.sizeDelta = new Vector2(size * 0.75f, size * 1.8f);
            }
            else
            {
                rt.sizeDelta = new Vector2(size, size);
            }

            DropletItem item = new DropletItem
            {
                rect = rt,
                img = img,
                isDripping = isDrip,
                slideSpeed = isDrip ? Random.Range(40f, 110f) : 0f,
                baseAlpha = Random.Range(0.65f, 0.95f),
                maxLife = Random.Range(3.5f, 8.0f),
                currentLife = Random.Range(0f, 4f),
                initialScale = Random.Range(0.85f, 1.2f)
            };

            ResetDropletPosition(item, true);
            droplets.Add(item);
        }
    }

    private void ResetDropletPosition(DropletItem item, bool initialSpawn)
    {
        // Posisi acak di layar (normalisasi -0.45 sampai 0.45 dari parent)
        float screenW = Screen.width > 0 ? Screen.width : 1920;
        float screenH = Screen.height > 0 ? Screen.height : 1080;

        float posX = Random.Range(-screenW * 0.46f, screenW * 0.46f);
        float posY;

        if (initialSpawn)
        {
            posY = Random.Range(-screenH * 0.42f, screenH * 0.44f);
        }
        else
        {
            // Jika respawn tetesan yang menetes ke bawah, munculkan dari atas
            posY = item.isDripping ? Random.Range(screenH * 0.30f, screenH * 0.48f) : Random.Range(-screenH * 0.42f, screenH * 0.44f);
        }

        item.rect.anchoredPosition = new Vector2(posX, posY);
        item.currentLife = 0f;
        item.maxLife = Random.Range(3.5f, 7.5f);
        item.rect.localScale = Vector3.one * item.initialScale;

        // Sedikit rotasi acak untuk tetesan bulat agar highlight bervariasi
        if (!item.isDripping)
        {
            item.rect.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        }
        else
        {
            // Tetesan drip menetes lurus atau sedikit miring mengikuti angin (-5 sampai +5 derajat)
            item.rect.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-5f, 5f));
        }
    }

    private void Update()
    {
        if (canvasGroup == null) return;

        // Hanya hitung animasi saat efek aktif / sedang terlihat
        if (canvasGroup.alpha <= 0.001f) return;

        float dt = Time.deltaTime;
        float screenH = Screen.height > 0 ? Screen.height : 1080;
        float bottomLimit = -screenH * 0.52f;

        for (int i = 0; i < droplets.Count; i++)
        {
            DropletItem item = droplets[i];
            item.currentLife += dt;

            // Jika tetesan menetes ke bawah (drip)
            if (item.isDripping)
            {
                Vector2 pos = item.rect.anchoredPosition;
                pos.y -= item.slideSpeed * dt;
                // Sedikit getaran mikroskopis saat mengalir
                pos.x += Mathf.Sin(Time.time * 8f + i) * 0.25f;
                item.rect.anchoredPosition = pos;

                // Jika sudah melewati dasar layar atau habis usia
                if (pos.y < bottomLimit || item.currentLife >= item.maxLife)
                {
                    ResetDropletPosition(item, false);
                }
            }
            else
            {
                // Tetesan bulat (bead): mengembun lalu perlahan memudar
                float lifeRatio = item.currentLife / item.maxLife;
                if (lifeRatio >= 1.0f)
                {
                    ResetDropletPosition(item, false);
                }
                else
                {
                    // Efek napas / shimmer lembut pada tetesan
                    float pulse = 1f + 0.04f * Mathf.Sin(Time.time * 5f + i);
                    item.rect.localScale = Vector3.one * (item.initialScale * pulse);
                }
            }
        }
    }

    /// <summary>
    /// Mengaktifkan atau menonaktifkan efek tetesan air hujan di kamera layar
    /// </summary>
    public void SetRainActive(bool active, float duration = 1.5f)
    {
        isRainActive = active;
        if (fadeRoutine != null)
        {
            StopCoroutine(fadeRoutine);
        }
        fadeRoutine = StartCoroutine(DoFade(active ? 1.0f : 0.0f, duration));
    }

    private IEnumerator DoFade(float targetAlpha, float duration)
    {
        if (canvasGroup == null) yield break;

        float startAlpha = canvasGroup.alpha;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
            canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, t);
            currentAlpha = canvasGroup.alpha;
            yield return null;
        }

        canvasGroup.alpha = targetAlpha;
        currentAlpha = targetAlpha;
        fadeRoutine = null;
    }
}
