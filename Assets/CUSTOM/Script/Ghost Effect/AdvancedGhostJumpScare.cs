using UnityEngine;
using System.Collections;

public class AdvancedGhostJumpScare : MonoBehaviour
{
    // Referensi ke player
    public Transform pemain;

    // Kamera player
    public Transform kameraPemain;

    [Header("Pengaturan Arah Muncul")]
    public ArahMuncul arahMuncul = ArahMuncul.Depan;

    [Header("Efek Animasi JumpScare")]
    public float zoomSpeed = 8f;
    public float shakeDuration = 0.3f;
    public float shakeIntensity = 0.1f;

    // Jarak dari kamera saat muncul
    public float jarakMuncul = 0.5f;

    // Object yang menjadi pemicu jarak
    public Transform objekPemicu;

    // Jarak agar event mulai aktif
    public float jarakPemicu = 5f;

    // Status apakah sudah aktif
    bool sudahAktif = false;

    // Delay sebelum jumpscare terjadi
    public float delayScare = 3f;

    // Jarak teleport hantu di belakang player
    public float jarakTeleport = 2f;

    // Sprite jumpscare
    public GameObject spriteJumpScare;

    // Lama jumpscare muncul
    public float durasiJumpScare = 2f;

    // Audio untuk jumpscare
    public AudioSource sumberAudio;

    // Sound effect jumpscare
    public AudioClip suaraScare;

    // Timer internal
    float timer = 0f;

    // Status apakah jumpscare sudah dipicu
    bool sudahDipicu = false;

    void Start()
    {
        Debug.Log("JumpScare System Dimulai");

        // Pastikan sprite jumpscare tidak terlihat saat game mulai
        if (spriteJumpScare != null)
        {
            spriteJumpScare.SetActive(false);
            Debug.Log("Sprite JumpScare disembunyikan saat Start");
        }
    }

    void Update() 
    {
        // Jika kamera atau objek pemicu tidak ada, hentikan proses
        if (kameraPemain == null || objekPemicu == null) 
        {
            Debug.Log("Kamera pemain atau objek pemicu tidak ditemukan");
            return;
        }

        // Hitung jarak pemain ke objek pemicu
        float jarak = Vector3.Distance(pemain.position, objekPemicu.position);

        // Jika pemain sudah cukup dekat, aktifkan sistem
        if (!sudahAktif && jarak <= jarakPemicu)
        {
            sudahAktif = true;
            Debug.Log("Pemain memasuki jarak pemicu. JumpScare diaktifkan.");
        }

        // Sistem hanya berjalan sekali
        if (sudahAktif && !sudahDipicu)
        {
            timer += Time.deltaTime;

            // Jika timer sudah melewati delay
            if (timer >= delayScare)
            {
                Debug.Log("Delay selesai. Hantu teleport dan jumpscare dimulai.");

                TeleportKeBelakangPemain();
                PicuJumpScare();
            }
        }

        // Jika sprite jumpscare aktif, selalu menghadap kamera player
        if (spriteJumpScare != null && spriteJumpScare.activeSelf)
        {
            spriteJumpScare.transform.LookAt(kameraPemain);
            spriteJumpScare.transform.Rotate(0,180,0);
        }
    }

    void TeleportKeBelakangPemain()
    {
        // Hitung posisi di belakang pemain
        Vector3 posisi = pemain.position - pemain.forward * jarakTeleport;

        // Pindahkan hantu ke posisi tersebut
        transform.position = posisi;

        Debug.Log("Hantu teleport ke belakang pemain");
    }

    void PicuJumpScare()
    {
        // Tandai bahwa jumpscare sudah dipicu
        sudahDipicu = true;

        Debug.Log("JumpScare dipicu");

        if (spriteJumpScare != null)
        {
            // Tempatkan sprite tepat di depan kamera pemain
            Vector3 arah = Vector3.forward;

            switch (arahMuncul)
            {
                case ArahMuncul.Depan:
                    arah = kameraPemain.forward;
                    break;

                case ArahMuncul.Belakang:
                    arah = -kameraPemain.forward;
                    break;

                case ArahMuncul.Kiri:
                    arah = -kameraPemain.right;
                    break;

                case ArahMuncul.Kanan:
                    arah = kameraPemain.right;
                    break;

                case ArahMuncul.Atas:
                    arah = kameraPemain.up;
                    break;

                case ArahMuncul.Bawah:
                    arah = -kameraPemain.up;
                    break;
            }

            // Set posisi berdasarkan arah
            spriteJumpScare.transform.position =
                kameraPemain.position + arah * jarakMuncul;

            // Jadikan anak dari kamera agar selalu mengikuti kamera
            spriteJumpScare.transform.SetParent(kameraPemain);

            // Aktifkan sprite jumpscare
            spriteJumpScare.SetActive(true);
            StartCoroutine(AnimasiMasuk());

            Debug.Log("Sprite JumpScare ditampilkan");

            // Jalankan coroutine untuk menyembunyikan setelah beberapa detik
            StartCoroutine(SembunyikanJumpScare());
        }

        // Mainkan suara jumpscare
        if (sumberAudio != null && suaraScare != null)
        {
            sumberAudio.PlayOneShot(suaraScare);
            Debug.Log("Suara JumpScare dimainkan");
        }
    }

    IEnumerator SembunyikanJumpScare()
    {
        // Tunggu sesuai durasi jumpscare
        yield return new WaitForSeconds(durasiJumpScare);

        if (spriteJumpScare != null)
        {
            spriteJumpScare.SetActive(false);
            Debug.Log("Sprite JumpScare disembunyikan");
        }

        // Hancurkan object hantu setelah jumpscare selesai
        Destroy(gameObject);

        Debug.Log("Object hantu dihancurkan setelah jumpscare selesai");
    }

    public enum ArahMuncul
    {
        Depan,
        Belakang,
        Kiri,
        Kanan,
        Atas,
        Bawah
    }

    IEnumerator AnimasiMasuk()
    {
        float waktu = 0f;

        Vector3 posisiAwal = spriteJumpScare.transform.localPosition;
        Vector3 posisiTarget = Vector3.zero; // tepat di depan kamera

        while (waktu < 1f)
        {
            waktu += Time.deltaTime * zoomSpeed;

            // Zoom ke kamera
            spriteJumpScare.transform.localPosition =
                Vector3.Lerp(posisiAwal, posisiTarget, waktu);

            // Shake kamera
            Vector3 randomShake = Random.insideUnitSphere * shakeIntensity;
            kameraPemain.localPosition += randomShake;

            yield return null;
        }
    }
}