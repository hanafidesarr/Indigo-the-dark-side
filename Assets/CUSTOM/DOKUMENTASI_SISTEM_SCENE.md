# Dokumentasi Lengkap Sistem Level Horror & Scene Creator

Dokumentasi ini mencakup seluruh arsitektur, panduan penggunaan tool generator, hierarki scene, mekanisme gameplay, dan integrasi fitur pada proyek **Nightmare Side Nusantara**.

---

## Daftar Isi
1. [Arsitektur & Struktur Direktori](#1-arsitektur--struktur-direktori)
2. [Standar Hierarki 7 Kategori](#2-standar-hierarki-7-kategori)
3. [Panduan Tool: Horror Scene Creator](#3-panduan-tool-horror-scene-creator)
4. [Master Blueprint: Base Horror Template](#4-master-blueprint-base-horror-template)
5. [Mekanisme Gameplay Inti](#5-mekanisme-gameplay-inti)
6. [Sistem Iklan (LevelPlay / IronSource)](#6-sistem-iklan-levelplay--ironsource)
7. [Panduan Alur Kerja Developer (How-To)](#7-panduan-alur-kerja-developer-how-to)

---

## 1. Arsitektur & Struktur Direktori

Seluruh pengembangan kustom, scene baru, dan aset tambahan ditata secara terpusat di dalam folder [`Assets/CUSTOM/`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/CUSTOM/):

```
Assets/
  ├── CUSTOM/
  │     ├── Scenes/
  │     │     ├── Templates/
  │     │     │     └── Base_Horror_Template.unity      <-- Master Blueprint acuan generator
  │     │     ├── Backups/                              <-- Lokasi auto-backup sebelum upgrade
  │     │     └── <NamaScene>/                          <-- Folder terisolasi untuk tiap scene baru
  │     │           ├── <NamaScene>.unity
  │     │           └── (Aset / prefab khusus scene)
  │     ├── Script/
  │     │     ├── Editor/
  │     │     │     └── HorrorSceneCreatorWindow.cs     <-- Tool generator, manager & upgrade
  │     │     ├── Ads/                                  <-- Integrasi IronSource Ads
  │     │     ├── Cutscene/                             <-- GlobalCutsceneController
  │     │     └── Ghost Effect/                         <-- AdvancedGhostJumpScare & GhostFade2D
  │     └── ... (Material, Mesh, Terrain, Prefab, Sfx)
  └── HorrorEyes/HE Project/Scenes/                     <-- Scene inti bawaan (Sleep_Paralysis, MainMenu, dll)
```

> [!IMPORTANT]
> Scene inti seperti [`MainMenu.unity`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/HorrorEyes/HE%20Project/Scenes/MainMenu.unity) dan [`LoadScene.unity`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/HorrorEyes/HE%20Project/Scenes/LoadScene.unity) tetap dipertahankan di folder aslinya agar sistem pemuatan scene bawaan tidak terputus.

---

## 2. Standar Hierarki 7 Kategori

Setiap scene gameplay (baik hasil generate baru maupun hasil upgrade) menggunakan format pengelompokan hierarki 7 root kategori yang bersih:

| Kategori Hierarki | Isi Objek & Komponen |
| :--- | :--- |
| **`--- [1. SYSTEMS & MANAGERS] ---`** | `GameManager` (`GameControll`, `ItemsSpawner`, `Inventory`), `ADS Interstitial`, `Audio Click Button`, `NavMesh Surface`, `EventSystem`. |
| **`--- [2. CHARACTERS & ENEMIES] ---`** | `Player` (`PlayerController`, Flashlight, Kamera), `Ghost_Main` (`Enemy`, `NavMeshAgent`, `EnemyEyesCamera`). |
| **`--- [3. PUZZLES, KEYS & PICTURES] ---`** | `WinTrigger` (`GameEndTrigger`), `Locked_Door_To_Exit` (`AutomaticDoor`), `Key_School_Exit` (`Item`), `Interact_Cupboard`, `SpawnPoints_PicturesAndPills`, `InspectableDocument_Example`. |
| **`--- [4. CUTSCENES & UI OBJECT POPUP] ---`** | `-----CANVAS GLOBAL--------------------` (`GlobalCutsceneController`, `CutsceneCanvas`), `Panel Show Object` (`UIObjectPopup`), `Cutscene Trigger Collider`. |
| **`--- [5. JUMPSCARE TRIGGERS] ---`** | `GhostFade2D JUMPSCARE (Template)` (`AdvancedGhostJumpScare`, trigger box). |
| **`--- [6. LIGHTING & ATMOSPHERE] ---`** | `Directional Light`, Volume Post-Processing, Fog Settings, Ambient Presets. |
| **`--- [7. ENVIRONMENT (EDIT HERE)] ---`** | **Tempat Anda menaruh seluruh ruangan, lorong, dinding, lantai, furnitur, dan dekorasi level.** Posisi objek di kategori ini 100% aman dan terkunci. |

```mermaid
graph TD
    Root["Hierarchy Scene"]
    Root --> C1["[1. SYSTEMS & MANAGERS]"]
    Root --> C2["[2. CHARACTERS & ENEMIES]"]
    Root --> C3["[3. PUZZLES, KEYS & PICTURES]"]
    Root --> C4["[4. CUTSCENES & UI POPUP]"]
    Root --> C5["[5. JUMPSCARE TRIGGERS]"]
    Root --> C6["[6. LIGHTING & ATMOSPHERE]"]
    Root --> C7["[7. ENVIRONMENT (EDIT HERE)]"]
```

---

## 3. Panduan Tool: Horror Scene Creator

Akses tool melalui menu Unity: **`Tools > Nightmare Side > Horror Scene Creator`**.

Window ini terbagi menjadi 3 Tab utama:

### Tab 1: Buat Scene Baru
Digunakan untuk men-generate level gameplay baru dari awal:
- **Nama Scene:** Menentukan nama scene dan membuat folder otomatis di `Assets/CUSTOM/Scenes/<NamaScene>/`.
- **Base Template Acuan:** Memanfaatkan [`Base_Horror_Template.unity`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/CUSTOM/Scenes/Templates/Base_Horror_Template.unity) sebagai blueprint master.
- **Pilihan Hantu Utama:** Kuntilanak, Genderuwo, Pocong, atau DeadWoman.
- **Objektif:** Menentukan target kertas yang dicari (default: 5) dan jumlah titik spawn.
- **Props Interaktif:** Opsi menyertakan pintu terkunci, kunci, lemari, titik obat mata (pills), dan dokumen interaktif.
- **Suasana / Lighting Preset:** *SleepParalysis_Indoor*, *HauntedForest_Foggy*, atau *PitchBlack*.
- **Auto Bake NavMesh:** Otomatis membake NavMeshSurface saat scene selesai dibuat.

### Tab 2: Kelola / Hapus Scene
Digunakan untuk menghapus scene custom yang tidak lagi dipakai:
- Menghapus file `.unity` beserta folder khusus scene tersebut tanpa meninggalkan file `.meta` rusak.
- Otomatis mencabut scene dari *EditorBuildSettings*.
- **Aman:** Aset bersama (*shared assets* seperti 3D model, audio, material) **TIDAK** ikut terhapus.
- **Proteksi:** Scene sistem bawaan (`Sleep_Paralysis`, `MainMenu`, `LoadScene`, `GameStartScene`) diproteksi dari penghapusan tidak sengaja.

### Tab 3: Upgrade Scene Aktif & Batch Upgrade
Digunakan untuk memperbarui scene lama (seperti `Morgue`, `Kampung_Gajah`, `School_Demo`, `Gua_Jepang`, `Hutan`):
- **100% Preserved World Transform:** Mengelompokkan semua objek yang ada ke dalam 7 Kategori dengan flag `worldPositionStays = true` (koordinat ruangan morgue, dinding, meja, pintu, dan kunci tidak bergeser sama sekali).
- **Injeksi Fitur:** Menyuntikkan `GlobalCutsceneController`, `UIObjectPopup`, `GhostFade2D JUMPSCARE`, dan `POV Ghost Camera` jika sebelumnya belum ada.
- **Auto-Backup:** Otomatis mencadangkan scene ke `Assets/CUSTOM/Scenes/Backups/` sebelum perubahan dieksekusi.
- **Shortcut Menu Bar:** Dapat dijalankan langsung via **`Tools > Nightmare Side > Upgrade All Gameplay Scenes`**.

---

## 4. Master Blueprint: Base Horror Template

File: [`Assets/CUSTOM/Scenes/Templates/Base_Horror_Template.unity`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/CUSTOM/Scenes/Templates/Base_Horror_Template.unity)

### Cara Menambah Fitur Baru Secara Global:
1. Klik tombol **`Buka Base Template`** pada window Horror Scene Creator.
2. Tambahkan komponen atau fitur baru yang Anda inginkan (misal: sistem baterai senter, stamina bar UI, suara detak jantung).
3. Simpan scene (**Cmd + S** / **Ctrl + S**).
4. Setiap scene baru yang dibuat setelahnya akan **otomatis mewarisi fitur baru tersebut** tanpa perlu konfigurasi ulang.

---

## 5. Mekanisme Gameplay Inti

### A. Misi Kertas Gambar (Picture Paper) & WinTrigger
1. [`ItemsSpawner`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/HorrorEyes/HE%20Project/Scripts/General/ItemsSpawner.cs) mengambil prefab kertas dan menaruhnya secara acak di titik `ItemSpawnPlace` (`m_paperSpawnPoint = true`).
2. Saat pemain mengumpulkan kertas hingga mencapai target `gc.m_needPicturesCount` (default: 5), WinTrigger akan aktif.
3. Pemain berlari menabrak `WinTrigger` untuk menyelesaikan level.

### B. Obat Mata (Eye Pills) & POV Ghost (Kamera Hantu)
1. `ItemsSpawner.SpawnPills()` menyebarkan obat mata di titik `ItemSpawnPlace` (`m_eyePillsSpawnPoint = true`).
2. Pemain mengambil obat mata -> `Inventory` menambah jumlah pil (+1).
3. Pemain menekan **Ikon Mata (Eye)** pada UI HUD:
   - Memanggil [`GameControll.SetEnemyEyes()`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/HorrorEyes/HE%20Project/Scripts/General/GameControll.cs#L752).
   - Kamera berpindah ke kepala hantu (`m_enemyHeadCamera`).
   - Panel penglihatan hantu (`enemyEyesControllPanel`) aktif di layar.
   - Durasi selesai -> pandangan otomatis kembali ke pemain.

### C. Dokumen Interaktif (UIObjectPopup)
1. Objek di dunia memiliki script [`InspectableObject`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/CUSTOM/Script/InspectableObject.cs) dengan tag `"Interact"`.
2. Saat pemain menekan tombol interaksi tangan di dekat dokumen:
   - Panel dokumen terbuka menampilkan judul, teks deskripsi bahasa Indonesia, dan monolog batin karakter.
   - Mendukung lokalisasi multibahasa otomatis.

### D. Cutscene Canvas & Intro Text
1. Dikelola oleh [`GlobalCutsceneController.cs`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/CUSTOM/Script/Cutscene/GlobalCutsceneController.cs) pada GameObject `CANVAS GLOBAL`.
2. Di awal permainan, teks prolog muncul dengan efek pengetikan (*typewriter*) atau fade transisi layar hitam.
3. Pemain dapat menekan tombol **Skip** untuk langsung mulai bermain.

---

## 6. Sistem Iklan (LevelPlay / IronSource)

Terintegrasi di [`Assets/CUSTOM/Script/Ads/`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/CUSTOM/Script/Ads/):
- **Interstitial Ads ([`InterstitialAds.cs`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/CUSTOM/Script/Ads/InterstitialAds.cs)):** Muncul saat pemain menang (Win) atau kalah (Game Over).
- **Rewarded Video ([`RewardedAds.cs`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/CUSTOM/Script/Ads/RewardedAds.cs)):** Memberi reward stamina atau pil mata tambahan. Dilengkapi mode simulasi instan saat dijalankan di Unity Editor.
- **Banner Ads ([`BannerAds.cs`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/CUSTOM/Script/Ads/BannerAds.cs)):** Banner promosi di bagian atas layar.
- **Inisialisasi ([`IronSourceInit.cs`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/CUSTOM/Script/Ads/IronSourceInit.cs)):** Inisialisasi SDK dengan `DontDestroyOnLoad`.

> [!TIP]
> Sebelum melakukan build APK / iOS, ganti string `androidAppKey` dan `iosAppKey` di inspector `IronSourceInit` dengan App Key resmi dari akun LevelPlay Anda.

---

## 7. Panduan Alur Kerja Developer (How-To)

```mermaid
flowchart LR
    A["Buka Horror Scene Creator"] --> B{"Tindakan?"}
    B -->|"Level Baru"| C["Isi Nama -> Klik Generate"]
    B -->|"Level Lama"| D["Buka Scene -> Klik Upgrade"]
    B -->|"Tambah Fitur Global"| E["Buka Base Template -> Tambah Fitur -> Save"]
    C --> F["Bangun Ruangan di [7. ENVIRONMENT]"]
    D --> F
    E --> C
```

### Cara Membuat Level Baru dari Nol:
1. Buka **`Tools > Nightmare Side > Horror Scene Creator`**.
2. Masukkan nama scene (misal: `Rumah_Sakit_Angker`).
3. Sesuaikan target kertas, suasana, dan hantu.
4. Klik **`BUAT SCENE BARU BERSIH`**.
5. Mulai taruh aset 3D ruangan/lorong Anda di folder `--- [7. ENVIRONMENT (EDIT HERE)] ---`.

### Cara Meng-upgrade Scene Lama:
1. Buka scene lama Anda (misal `Morgue.unity`).
2. Klik menu: **`Tools > Nightmare Side > Upgrade All Gameplay Scenes`** (atau via tab *Upgrade Scene Aktif*).
3. Seluruh fitur baru langsung terpasang dan hierarki tertata rapi tanpa mengubah posisi environment.

---

## 8. Optimasi Grafis & Fitur Terrain (Mobile & Desktop)

Sistem grafis permainan dikendalikan secara otomatis oleh [`HorrorGraphicsManager.cs`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/CUSTOM/Script/Graphics/HorrorGraphicsManager.cs) dan [`TerrainOptimizer.cs`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/CUSTOM/Script/Editor/TerrainOptimizer.cs):

### A. Pengaturan Performa Otomatis:
- **Mobile (Android / iOS):**
  - Target 60 FPS stabil dengan `vSync = 0`.
  - Bayangan `HardOnly`, dibatasi 25 meter (cahaya senter tidak tembus tembok, namun GPU sangat ringan).
  - Anti-aliasing MSAA dinonaktifkan (`antiAliasing = 0`).
  - Maksimal 2 pixel lights realtime.
  - Texture streaming aktif (budget 256MB).
- **Desktop (PC / Mac):**
  - Mengikuti refresh rate native (`-1`), `vSync = 1`.
  - Bayangan `Soft Shadows` 45 meter, 2 Cascades.
  - 4 Pixel lights realtime, 2x MSAA, streaming budget 512MB.

### B. Fitur & Standar Terrain Ringan:
- **Resolusi Ringan:** Heightmap diset pada `129` atau `257` (menghindari lag memori bawaan Unity 513/1025).
- **Pixel Error:** `5.0 - 6.0` (meringankan render poligon hingga 70%).
- **Jarak Transisi Cepat:** BaseMap 80-90m, Billboard pohon 30-35m, Shadow pohon dimatikan.
- **Menu Cepat di Unity Editor:**
  - `Tools > Nightmare Side > Terrain > Optimize All Terrains in Active Scene`: Mengoptimalkan seluruh terrain yang ada di scene aktif saat ini.
  - `Tools > Nightmare Side > Terrain > Add Lightweight Terrain to Active Scene`: Membuat terrain 100x100m siap pakai dengan layer lantai hutan.
  - Di Tab 1 *Horror Scene Creator*: Opsi centang *"Gunakan Terrain Ringan (Outdoor)"* jika ingin membuat scene bernuansa alam/hutan terbuka.

---

## 9. Protokol Wajib AI Coding Assistant (Aturan Bertanya)

> [!IMPORTANT]
> **PROTOKOL WAJIB KONFIRMASI CAKUPAN PERUBAHAN SCENE:**  
> Setiap kali AI Assistant (Gemini, Claude, Codex, dll.) membuat, memodifikasi, atau memperbaiki fitur/mekanik/script di sebuah scene:  
> **AI WAJIB SECARA PROAKTIF BERTANYA DAN MEMINTA KONFIRMASI KEPADA USER SEBELUM/SETELAH MENGEKSEKUSI PERUBAHAN:**  
> 1. *"Apakah perubahan/fitur ini perlu diperbarui juga ke Base Scene (`Base_Horror_Template.unity`) agar otomatis diwarisi semua scene baru di masa depan?"*  
> 2. *"Apakah perubahan ini perlu di-sync/di-deploy juga ke seluruh scene gameplay lainnya (Morgue, Kampung Gajah, School Demo, Gua Jepang, Hutan, Sleep Paralysis)?"*  
> 3. *"Atau apakah perubahan ini HANYA khusus untuk scene yang sedang dikerjakan saat ini?"*  
> AI dilarang keras berasumsi sendiri atau langsung menyebarkan perubahan ke seluruh scene tanpa persetujuan eksplisit dari user!
