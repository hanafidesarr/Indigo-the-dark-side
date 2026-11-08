using UnityEngine;

public class ForestAreaFogZone : MonoBehaviour
{
    public static ForestAreaFogZone Instance { get; private set; }
    public Transform playerTransform;
    public float forestFogDensity = 0f;
    public float stormFogDensity = 0f;
    public Color forestFogColor = Color.black;
    public Color stormFogColor = Color.black;
    public bool isInsideForest = true;
    public bool isStormActive = false;
    public float maxForestX = 250f;
    public GameObject forestMistRoot;
    public ParticleSystem[] groundMistParticles;
    public PlayerFollowFog playerFollowFog;

    public ParticleSystem groundMistParticle
    {
        get { return null; }
        set { }
    }

    private void Awake()
    {
        RenderSettings.fog = false;
        RenderSettings.fogDensity = 0f;
        DestroyAllFogObjects();
        Destroy(gameObject);
    }

    public static void DestroyAllFogObjects()
    {
        RenderSettings.fog = false;
        RenderSettings.fogDensity = 0f;
        string[] fogNames = new string[]
        {
            "Environment_ForestGroundMist",
            "Sistem_Kabut_Hutan_Karthulia",
            "Zone_ForestAreaFog",
            "Kabut_Basecamp_Dan_Tenda",
            "Kabut_Jalur_Hutan_Badai",
            "Kabut_Lembah_Tebing_Jurang",
            "Kabut_Mengikuti_Player"
        };
        foreach (var n in fogNames)
        {
            GameObject go = GameObject.Find(n);
            if (go != null) Destroy(go);
        }
    }

    public void EnsureReferences() { }
    public void EnsureGroundMist() { }
    public void SetMistActive(bool active) { }
    public void SetStormActive(bool storm, float transitionDuration = 0f) { RenderSettings.fog = false; }
    public void ApplyForestFogInstant() { RenderSettings.fog = false; }
    public void ApplyForestFogSmooth(float duration) { RenderSettings.fog = false; }
    public void DisableFogForVillage(float duration) { RenderSettings.fog = false; }
}
