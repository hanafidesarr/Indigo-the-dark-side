# ATURAN & STANDAR ARSITEKTUR KODING AI (AI_RULES)
> **PANDUAN WAJIB UNTUK SELURUH AI CODING ASSISTANT (GEMINI, CLAUDE, CODEX, CURSOR, COPILOT)**  
> Sebelum membuat script baru, memodifikasi scene, atau merombak sistem pada repositori ini, Anda **WAJIB** membaca dan mematuhi aturan di bawah ini.

---

## 1. Identitas & Informasi Proyek
- **Nama Game:** Nightmare Side Nusantara
- **Game Engine:** Unity 6 (`6000.0.58f2`), Universal Render Pipeline (URP)
- **Target Platform:** Mobile (Android / iOS) & Desktop
- **Bahasa Utama Proyek:** C# (`.cs`), Teks Dialog/UI Bahasa Indonesia (dengan dukungan lokalisasi multibahasa)
- **Core Gameplay Loop:** Survival horor orang pertama (First-Person), mengumpulkan kertas gambar (`m_needPicturesCount`, default 5), mencari kunci untuk membuka pintu keluar, meminum obat mata (Eye Pills) untuk melihat dari sudut pandang hantu (POV Ghost), menghindari patroli monster/hantu, dan kabur menuju `WinTrigger`.

---

## 2. Aturan Mutlak & Pantangan Keras (Non-Negotiable Rules)

1. **Dilarang Menghapus / Merusak 3 Scene Inti Sistem Game:**
   - 3 Scene boot sistem berikut adalah fondasi build permainan dan **TIDAK BOLEH** dipindahkan atau dihapus:
     - `Assets/HorrorEyes/HE Project/Scenes/MainMenu.unity`
     - `Assets/HorrorEyes/HE Project/Scenes/LoadScene.unity`
     - `Assets/HorrorEyes/HE Project/Scenes/GameStartScene.unity`
   - Seluruh scene gameplay level (`Morgue`, `Kampung_Gajah`, `School_Demo`, `Gua_Jepang`, `Hutan`, `Sleep_Paralysis`) kini tersusun rapi di dalam `Assets/CUSTOM/Scenes/<NamaScene>/`.
2. **Dilarang Menggeser Posisi Objek Environment (Preserve World Coordinates):**
   - Saat merapikan, memindahkan parent, atau menyusun hierarki objek di scene yang sudah ada (seperti `Morgue`, `Kampung_Gajah`, dsb.), Anda **WAJIB** mempertahankan koordinat posisi, rotasi, dan skala dunia objek (`transform.SetParent(target, true)` / `worldPositionStays: true`). Jangan pernah memindahkan objek environment ke koordinat `Vector3.zero`!
3. **Dilarang Membuat Script Redundan / Duplikat (Reuse First):**
   - Sebelum membuat script baru, Anda **WAJIB** memeriksa [Bagian 4: Kamus Komponen & Fitur](#4-kamus-komponen--fitur-yang-sudah-ada). Jika fiturnya sudah ada atau mendekati (misal sistem popup teks, jalan acak, atau waypoint), Anda **WAJIB** menggunakan kembali (*reuse*) atau memperluas (*extend*) script yang ada.
4. **Standar Penempatan Scene Baru:**
   - Setiap scene level baru **WAJIB** dibuatkan subfolder khusus di:  
     `Assets/CUSTOM/Scenes/<NamaScene>/<NamaScene>.unity`
5. **Master Blueprint untuk Fitur Baru:**
   - Acuan pembuatan scene baru adalah:  
     `Assets/CUSTOM/Scenes/Templates/Base_Horror_Template.unity`  
     Jika user meminta penambahan fitur global yang harus ada di semua scene baru, pasang fitur tersebut di `Base_Horror_Template.unity`.
6. **Protokol Wajib Konfirmasi Cakupan Perubahan Scene (WAJIB BERTANYA KE USER):**
   - Setiap kali AI membuat, memodifikasi, atau memperbaiki fitur/mekanik/script di scene manapun (baik di base template maupun di scene tertentu), AI **WAJIB SECARA PROAKTIF BERTANYA DAN MEMINTA KONFIRMASI** kepada user:
     > *"Apakah perubahan/fitur ini perlu diperbarui juga ke Base Scene (`Base_Horror_Template.unity`) agar otomatis diwarisi semua scene baru di masa depan?"*  
     > *"Apakah perubahan ini perlu di-sync/di-deploy juga ke seluruh scene gameplay lainnya (Morgue, Kampung Gajah, School Demo, Gua Jepang, Hutan, Sleep Paralysis)?"*  
     > *"Atau apakah perubahan ini HANYA khusus untuk scene yang sedang dikerjakan saat ini?"*  
   - AI **DILARANG KERAS** berasumsi sendiri tanpa konfirmasi user.

---

## 3. Standar Hierarki 7 Kategori Scene (Wajib Dipatuhi)

Setiap scene gameplay di proyek ini ditata rapi ke dalam **7 Root GameObjects** sebagai berikut:

```
Hierarki Scene:
  ├── --- [1. SYSTEMS & MANAGERS] ---
  │     ├── GameManager (GameControll, ItemsSpawner, Inventory)
  │     ├── ADS Interstitial
  │     ├── Audio Click Button & Reverb Zone
  │     ├── NavMesh Surface
  │     └── EventSystem
  ├── --- [2. CHARACTERS & ENEMIES] ---
  │     ├── Player (PlayerController, Flashlight, Camera)
  │     └── Ghost_Main (Enemy, NavMeshAgent, EnemyEyesCamera)
  ├── --- [3. PUZZLES, KEYS & PICTURES] ---
  │     ├── WinTrigger (GameEndTrigger)
  │     ├── Locked_Door_To_Exit (AutomaticDoor, keyId = 5)
  │     ├── Key_School_Exit (Item, itemID = 5)
  │     ├── Interact_Cupboard
  │     ├── SpawnPoints_PicturesAndPills
  │     └── InspectableDocument_Example (InspectableObject)
  ├── --- [4. CUTSCENES & UI OBJECT POPUP] ---
  │     ├── -----CANVAS GLOBAL-------------------- (GlobalCutsceneController, CutsceneCanvas)
  │     ├── Panel Show Object (UIObjectPopup)
  │     └── Cutscene Trigger Collider
  ├── --- [5. JUMPSCARE TRIGGERS] ---
  │     └── GhostFade2D JUMPSCARE (AdvancedGhostJumpScare, GhostFade2D)
  ├── --- [6. LIGHTING & ATMOSPHERE] ---
  │     └── Directional Light, Skybox, Fog, Volume PostProcess
  └── --- [7. ENVIRONMENT (EDIT HERE)] ---
        └── Seluruh ruangan, koridor, dinding, lantai, furnitur, meja otopsi, dan dekorasi.
```

---

## 4. Kamus Komponen & Fitur yang Sudah Ada

| Kebutuhan Fitur | Komponen yang Sudah Tersedia | Lokasi Script | Cara Pakai yang Benar |
| :--- | :--- | :--- | :--- |
| **Panel Teks, Dialog & Dokumen** | `UIObjectPopup` & `InspectableObject` | `Assets/CUSTOM/Script/` | Tempel `InspectableObject` ke objek interaktif, beri tag `"Interact"`, isi `title` (nama NPC/dokumen), `description` (dialog/isi surat), dan `playerDialog`. Panel akan otomatis terbuka saat ditekan tombol interaksi tangan. |
| **Karakter Jalan Acak (Roaming)** | `RandomWalker` | `Assets/CUSTOM/Script/RandomWalker.cs` | Menggunakan `NavMeshAgent` dan `NavMesh.SamplePosition`. Otomatis mengendalikan parameter animasi `anim.SetBool("Walk")`. |
| **Patroli Titik (Waypoints)** | `Enemy.wayPoints` | `Assets/HorrorEyes/HE Project/Scripts/Enemy/` | Menggunakan array `Transform[] wayPoints` yang berpindah dari titik A ke B secara siklik. |
| **Menatap Pemain (Look-At)** | `AdvancedGhostJumpScare` | `Assets/CUSTOM/Script/Ghost Effect/` | Menggunakan `Quaternion.LookRotation(pemain.position - transform.position)` dengan sumbu Y terkunci (`y = 0`). |
| **Cutscene Teks & Transisi Hitam** | `GlobalCutsceneController` | `Assets/CUSTOM/Script/Cutscene/` | Terpasang pada `-----CANVAS GLOBAL--------------------`. Menampilkan prolog teks mesin tik dan tombol Skip. |
| **Pintu Terkunci & Kunci** | `AutomaticDoor` & `Item` | `Assets/HorrorEyes/HE Project/Scripts/` | Pasang `AutomaticDoor` (`m_locked = true`, `m_keyId = X`) pada pintu, dan buat item kunci dengan `Item.itemID = X`. |
| **Spawning Kertas & Pil** | `ItemsSpawner` & `ItemSpawnPlace` | `Assets/HorrorEyes/HE Project/Scripts/General/` | Tandai titik dengan `ItemSpawnPlace`: `m_paperSpawnPoint = true` untuk kertas, atau `m_eyePillsSpawnPoint = true` untuk pil mata. |
| **POV Ghost (Kamera Hantu)** | `Enemy.m_enemyHeadCamera` | `Assets/HorrorEyes/HE Project/Scripts/` | Pasang kamera `EnemyEyesCamera` pada kepala hantu. Ikon mata di HUD otomatis memanggil `GameControll.SetEnemyEyes()`. |
| **Jumpscare Trigger** | `AdvancedGhostJumpScare` | `Assets/CUSTOM/Script/Ghost Effect/` | Trigger collider yang memutar hantu ke kamera, memainkan audio jeritan, dan menggetarkan kamera via `CameraShake`. |
| **Tema UI & Font Horror** | `HorrorUIThemeManager` | `Assets/CUSTOM/Script/Graphics/` | Panggil `HorrorUIThemeManager.ApplyHorrorThemeToScene()` untuk menyeragamkan font dan tema grafis horror. |
| **Iklan (LevelPlay / IronSource)** | `InterstitialAds`, `RewardedAds` | `Assets/CUSTOM/Script/Ads/` | Interstitial muncul saat Win/Lose (`GameControll.cs`). Rewarded video memberi reward stamina/pil dengan simulasi instan di Unity Editor (`#if UNITY_EDITOR`). |

---

## 5. Panduan Implementasi Tugas Umum

### A. Jika Diminta Membuat Objek Interaktif (Misal: Patung / Dokumen Berisi Teks Petunjuk):
1. Buat atau pilih objek 3D patung / dokumen.
2. Tambahkan `BoxCollider` atau `MeshCollider`.
3. Set Tag GameObject menjadi `"Interact"`.
4. Tambahkan script `InspectableObject`:
   - `hasDescription = true;`
   - `title = "Nama Objek / Patung";`
   - `description = "Teks penjelasan atau petunjuk yang muncul di panel...";`
   - `playerDialog = "Monolog batin karakter...";`
5. Masukkan GameObject tersebut ke dalam hierarki `--- [3. PUZZLES, KEYS & PICTURES] ---`.

### B. Jika Diminta Membuat Karakter NPC Berjalan & Dialog:
1. Model karakter wajib memiliki `NavMeshAgent` dan `Animator`.
2. Gunakan komponen navigasi (perluas `RandomWalker` dengan opsi boolean `useWaypoints`).
3. Saat trigger interaksi tersentuh:
   - Hentikan agen: `agent.isStopped = true;`
   - Putar karakter menghadap pemain via `Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dirKePlayer), Time.deltaTime * 5f)`.
   - Buka panel dialog menggunakan `UIObjectPopup.instance.Show(namaNPC, teksDialog, responPemain, null)`.
4. Masukkan GameObject karakter ke dalam hierarki `--- [2. CHARACTERS & ENEMIES] ---`.

### C. Jika Diminta Menambah Partikel Efek (Misal: Api Besar):
1. Buat GameObject dengan `ParticleSystem` dan `ParticleSystemRenderer`.
2. Gunakan material partikel dengan shader `Universal Render Pipeline/Particles/Unlit` mode `Additive`.
3. Tambahkan `Point Light` dengan script `FireLightFlicker.cs` agar cahaya berkedip natural.
4. Masukkan GameObject ke dalam hierarki `--- [6. LIGHTING & ATMOSPHERE] ---` atau `--- [7. ENVIRONMENT] ---`.

---

## 6. Standar Optimasi Grafis & Terrain (Mobile & Desktop)

Proyek ini wajib mempertahankan performa stabil **60 FPS** baik di perangkat Mobile (Android/iOS) maupun Desktop. Seluruh pengaturan performa dikelola secara terpusat oleh [`HorrorGraphicsManager.cs`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/CUSTOM/Script/Graphics/HorrorGraphicsManager.cs) dan [`TerrainOptimizer.cs`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/CUSTOM/Script/Editor/TerrainOptimizer.cs):

### A. Konfigurasi Grafis Mobile (Ultra-Ringan & Bebas Lag):
- **Target FPS:** 60 FPS (`Application.targetFrameRate = 60`), `vSyncCount = 0`.
- **Bayangan (Shadows):** `ShadowQuality.HardOnly` (menghemat ~40% beban GPU dibanding Soft Shadows), resolusi `Low`, jarak bayangan dibatasi maksimal `25 meter` (fokus hanya pada senter player & lampu koridor terdekat).
- **Pixel Lights:** Maksimal 2 lampu realtime (Senter Player + 1 lampu ruangan).
- **Anti-Aliasing:** MSAA dinonaktifkan (`antiAliasing = 0`) untuk memangkas fillrate GPU layar beresolusi tinggi (FHD+/QHD+).
- **Tekstur Mipmaps:** `streamingMipmapsActive = true` dengan batas memori `256MB` untuk mencegah Out-Of-Memory (OOM crash).

### B. Konfigurasi Grafis Desktop (Smooth & Crisp):
- **Target FPS:** Mengikuti refresh rate monitor (`-1`), `vSyncCount = 1`.
- **Bayangan:** `ShadowQuality.All` (Soft Shadows), resolusi `Medium`, jarak bayangan `45 meter`, 2 Cascades.
- **Pixel Lights:** Maksimal 4 lampu realtime.
- **Anti-Aliasing:** `antiAliasing = 2` (2x MSAA).
- **Tekstur Mipmaps:** Batas memori `512MB`.

### C. Standar Optimasi Terrain (Fitur Lanskap / Alam):
Terrain bawaan Unity seringkali sangat berat jika tidak dikonfigurasi dengan benar. Gunakan parameter standar ringan berikut:
- **Heightmap Resolution:** `129` atau maksimal `257` (JANGAN pernah memakai default `513` atau `1025` yang memboroskan memori).
- **Pixel Error:** `5.0 - 6.0` (memangkas jumlah poligon daratan hingga 70% tanpa merusak estetika).
- **BaseMap Distance:** `80m - 90m` (beralih cepat ke tekstur komposit jauh untuk menekan draw calls).
- **Detail Distance (Rumput):** `35m`.
- **Tree Distance:** `100m - 110m` (objek pohon di kegelapan tidak perlu dirender).
- **Tree Billboard Distance:** `30m - 35m` (pohon langsung beralih ke 2D billboard di kejauhan).
- **Shadow Casting pada Pohon:** Matikan shadow casting pada billboard atau terrain (`shadowCastingMode = Off`).

---

## 7. Tooling & Editor Automation yang Tersedia
- **Tool Utama:** `Assets/CUSTOM/Script/Editor/HorrorSceneCreatorWindow.cs`
- **Menu Shortcut Unity:**
  - `Tools > Nightmare Side > Horror Scene Creator` (Membuka Window Pengelola Scene).
  - `Tools > Nightmare Side > Upgrade All Gameplay Scenes` (Batch upgrade 5 scene gameplay: Morgue, Kampung Gajah, School Demo, Gua Jepang, Hutan).
  - `Tools > Nightmare Side > Create or Rebuild Base Template Scene` (Membangun ulang Base Template bersih).
  - `Tools > Nightmare Side > Build NPC Interactive Prefab` (Build ulang prefab NPC Interaktif).
  - `Tools > Nightmare Side > Deploy NPC Interactive to Base & Sleep Paralysis` (Deploy instan NPC ke Base & Sleep Paralysis).
  - `Tools > Nightmare Side > Terrain > Optimize All Terrains in Active Scene` (Optimasi instan seluruh terrain di scene aktif).
  - `Tools > Nightmare Side > Terrain > Add Lightweight Terrain to Active Scene` (Membuat terrain ringan 100x100m dengan layer hutan).
  - `GameObject > Nightmare Side > NPC Interactive (Wanderer & Dialog)` (Klik kanan di hierarki untuk spawn NPC).

---

> [!TIP]
> Sebelum melakukan `git commit`, selalu periksa `git status` untuk memastikan file `.meta` sinkron dengan aset yang dibuat/dihapus, dan pastikan tidak ada syntax error CS pada script C#.
