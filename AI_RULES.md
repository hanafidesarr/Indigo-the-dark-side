# ATURAN & STANDAR ARSITEKTUR KODING AI (AI_RULES)
> **PANDUAN WAJIB UNTUK SELURUH AI CODING ASSISTANT (GEMINI, CLAUDE, CODEX, CURSOR, COPILOT)**  
> Sebelum membuat script baru, memodifikasi scene, atau merombak sistem pada repositori ini, Anda **WAJIB** membaca dan mematuhi aturan di bawah ini.

---

## 1. Identitas & Informasi Proyek
- **Nama Game:** Nightmare Side Nusantara
- **Game Engine:** Unity 6 (`6000.0.58f2`), **Built-in Render Pipeline** (`m_CustomRenderPipeline: {fileID: 0}`). *(PENTING: Jangan gunakan shader/material URP seperti Universal Render Pipeline/Terrain/Lit atau URP Particles Unlit karena akan menyebabkan material pink / shader compile freeze)*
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
6. **Protokol Diskusi & Pengambilan Keputusan (Consultative & Quick-Choice Execution Protocol):**
   - User menginstruksikan mode kerja kolaboratif permanen: *"anda wajib bertanya dengan quatation jika ada yang bingung atau tidak sesuai dengan requirement atau ide baru, dan berikan saya pilihan agar bisa langsung saya enter dan anda eksekusi"*.
   - **Aturan Komunikasi:**
     1. Jika ada keputusan desain, ide baru, koordinat, atau hal yang perlu diklarifikasi, AI WAJIB menyajikan pertanyaan di dalam tanda kutip (*quotations*) disertai opsi pilihan terstruktur.
     2. Opsi pertama selalu diberi tanda **(Rekomendasi)** agar user bisa langsung menekan Enter / memilih opsi tersebut dengan cepat.
     3. Begitu user memilih/menekan Enter, AI LANGSUNG mengeksekusi implementasi ke scene/kode secara otonom tanpa bertele-tele atau konfirmasi berulang.
   - Perubahan dikerjakan **secara terfokus hanya pada scene/objek/skrip yang diminta user**. Jangan merombak scene lain tanpa instruksi eksplisit.
   - Selesai eksekusi, AI langsung melaporkan apa yang telah diubah secara ringkas, tepat sasaran, dan transparan.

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
| **Sistem Terjemahan (Multibahasa)** | `LocalizationManager` | `Assets/CUSTOM/Script/Localization/` | Terjemahan terpisah per file di `Assets/Resources/Localization/{en,id,ja}.json`. Bisa dipanggil sangat ringkas via `"KEY".Localize()`, `"KEY"._()`, `L.Get("KEY")`, atau pasang komponen `LocalizedText`. |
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
2. Gunakan material partikel dengan shader Built-in seperti `Mobile/Particles/Additive` atau `Legacy Shaders/Particles/Additive` (contoh acuan proyek: `Assets/CUSTOM/Material/Fire_Additive_Mat.mat`).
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

### C. Standar Optimasi Terrain & Model Alam (100x100m):
Terrain bawaan Unity seringkali sangat berat jika tidak dikonfigurasi dengan benar. Gunakan parameter standar ringan berikut:
- **Ukuran Terrain Standar:**
  - `50x50m` (Posisi `X: -25, Y: -0.05, Z: -25`) untuk area indoor/tertutup (*Morgue, Sleep Paralysis, Bunker*).
  - `100x100m` (Posisi `X: -50, Y: -0.05, Z: -50`) untuk area outdoor/hutan luas (*Karthulia, Kampung Gajah, Hutan*).
- **Heightmap Resolution:** `129` (JANGAN pernah memakai default `513` atau `1025` yang memboroskan memori).
- **Pixel Error:** `5.0 - 6.0` (memangkas jumlah poligon daratan hingga 70% tanpa merusak estetika).
- **BaseMap Distance:** `80m - 85m` (beralih cepat ke tekstur komposit jauh untuk menekan draw calls).
- **Detail Distance (Rumput):** `45m` (Runtime) / `150m` (Editor Scene View), `Detail Density = 1.0`, `Detail Resolution = 512` (agar jarak antar rumput berdekatan dan langsung muncul saat di-*brush*).
- **ATURAN MUTLAK PAINT TREES & PAINT DETAILS:** **DILARANG KERAS** otomatis menambahkan, menginjeksi, atau menimpa daftar `treePrototypes` (*Paint Trees*) maupun `detailPrototypes` (*Paint Details / Grass*) pada Terrain menggunakan `[InitializeOnLoad]`, `[InitializeOnLoadMethod]`, atau `Selection.selectionChanged`! Biarkan pengguna menambahkan/mengatur sendiri *Detail Mesh*, *Grass Texture*, dan *Tree Prefab* secara manual di Terrain Inspector.
- **Tree Distance:** `100m`.
- **Tree Billboard Distance:** `30m - 35m` (pohon langsung beralih ke 2D billboard di kejauhan).
- **Shadow Casting pada Pohon:** Matikan shadow casting pada billboard atau terrain (`shadowCastingMode = Off`).

### D. Standar 6 Model Pohon & 5 Elemen Alam (`Assets/CUSTOM/prefab/Nature/`):
Seluruh model alam menggunakan mesh low-poly gabungan yang ultra-ringan dengan batching material, dan didaftarkan langsung ke palette Terrain Inspector:
- **Tab 'Paint Trees' (`TreePrototype[]`)**:
  1. **Pohon 1 (Beringin Tinggi Lebat):** Tinggi ~11.5m, akar gantung melebar, tajuk kubah raksasa rimbun lebat berlapis.
  2. **Pohon 2 (Sedang Rimba):** Tinggi ~3.0m (sedikit di atas tinggi player 1.8m), kanopi bulat teduh.
  3. **Pohon 3 (Rendah Semai):** Tinggi ~0.65m (se-lutut player), bibit pohon muda hutan.
  4. **Pohon 4 (Tinggi Mati Ranting):** Tinggi ~9.8m, batang kering lapuk dengan banyak cabang ranting tanpa daun.
  5. **Pohon 5 (Tinggi Hangus Terbakar):** Tinggi ~8.8m, batang arang hitam legam bekas karhutla/kebakaran hutan.
  6. **Pohon 6 (Tumbang Tergeletak):** Panjang ~6.8m, batang rebah horizontal di tanah dengan bonggol akar patah.
- **Tab 'Paint Details' (`DetailPrototype[]`)**:
  1. **Semak Rimbun:** Semak dedaunan lebat hutan tropis (~1.8m x 1.1m).
  2. **Ranting Gugur:** Ranting-ranting patah berserakan di atas tanah.
  3. **Rumput Bergoyang:** Rumpun rumput dengan komponen `GrassWindSway.cs` (goyangan angin lembut hemat CPU).
  4. **Bunga Hutan Liar:** Tanaman bunga liar tropis warna-warni di antara dedaunan (dual submesh).
  5. **Batu Kecil Hutan:** Batu alam pipih/pebble alami di tanah.

### E. Standar Desain Pembatas Jalur, Pagar & Kolisi Anti-Stuck (Level Design Rules):
Untuk mencegah bug pemain tersangkut, out-of-bounds, atau jatuh ke jurang tanpa memicu trigger:
1. **Prioritas Pembatas Alami (Natural Boundary First):**
   - Area lereng terjal (>45 derajat) atau tebing tinggi yang mustahil dipanjat character controller TIDAK PERLU dipasangi pagar buatan. Ini menghemat draw call dan menjaga nuansa alami lingkungan.
   - Pagar hanya dipasang di sisi jalur setapak yang landai/terbuka di mana pemain rentan menyimpang keluar batas arena.
2. **Model Pagar Modular Seragam:**
   - Gunakan prefab/komposisi modular yang seragam di sepanjang scene (seperti `Pagar_TrailA` dengan 2 tiang silinder dan 2 palang horizontal kubus).
   - Jarak visual antar palang dibuat agak renggang sesuai nuansa pagar kayu hutan, namun fungsi fisika collidertetap rapat.
3. **Continuous Sliding Collider & Tanam Ujung Pagar (Anti-Stuck):**
   - BoxCollider induk pagar dibuat saling bertumpuk (*overlap*) $10 - 20\text{ cm}$ di setiap sambungan/belokan agar tidak timbul celah tajam yang membuat kapsul pemain tersendat (*hitching*).
   - Ujung pagar akhir WAJIB ditanam tembus (*embedded*) minimal $0.5 - 1.0\text{ meter}$ masuk ke dalam tebing/bukit tanah. DILARANG menyisakan celah sempit $30 - 50\text{ cm}$ antara ujung pagar dan tebing agar pemain tidak terjepit (*stuck* di celah V).
   - Lebar jalan setapak antara pagar kiri dan kanan dijaga lapang minimal $3.5 - 4.5\text{ meter}$.
4. **Anti-Softlock Jurang (Funnel Pagar & Dual-Safety Trigger):**
   - Pagar memandu dan menyempitkan jalur pemain (*funneling*) menuju celah bibir jurang tepat sebelum trigger jurang.
   - Pagar berakhir $1.5 - 2.5\text{ meter}$ sebelum bibir jurang.
   - BoxCollider trigger jurang (`Cube_Jurang_Trigger`) WAJIB diperlebar mencakup seluruh bentang bibir tebing ($40 - 50\text{ meter}$) agar pemain tidak pernah jatuh ke ruang hampa tanpa memicu transisi cutscene.
5. **Sistem Waypoint Tiled & Pertigaan Jalan (`TrailWaypointPath`):**
   - Menghasilkan pagar berulang (*tiled*) setiap 3 meter (`fenceUnitLength = 3.0f`) menyusuri titik-titik waypoint dengan collider murni dari prefab pagar.
   - Pertigaan jalan ditangani oleh sistem **Branch Path**: Titik cabang otomatis membuka celah bukaan pagar (*gap*) pada jalur utama dan menghasilkan sub-jalur terhubung.
6. **Auto-Hide Pagar pada Tebing/Daratan Tinggi (Invisible Wall Collider):**
   - Jika sisi jalur bersinggungan dengan bukit $\ge 1.0\text{m}$ dibanding jalan (`highGroundThreshold = 1.0f`), objek pagar otomatis ditiadakan (tebing menjadi visual alami).
   - BoxCollider tetap dipasang dan ditinggikan ke atas ($3.5 - 4.5\text{m}$) sebagai dinding tak terlihat agar pemain tidak bisa melompati bukit.

---

## 7. Tooling & Editor Automation yang Tersedia
- **Tool Utama:** `Assets/CUSTOM/Script/Editor/HorrorSceneCreatorWindow.cs`
- **Menu Shortcut Unity:**
  - `Horror Tools > Nature > Clear All Trees from Terrain & Scene` (Bersihkan bersih seluruh pohon di Terrain & Scene).
  - `Horror Tools > Nature > Force Inject Nature Palette into All Terrains` (Rebuild 11 prefab daun lebat & inject ke semua Terrain).
  - `Horror Tools > Nature > Fix All Pink Materials (Restore Standard Shader)` (Pulihkan seluruh material alam ke Standard Built-in).
  - `Horror Tools > Nature > Register 6 Trees & 5 Details to Active Terrain Palette` (Daftarkan 6 pohon ke Paint Trees & 5 detail ke Paint Details).
  - `Horror Tools > Nature > Build Nature & Populate Karthulia 100x100` (Generate 11 prefab alam, registrasi palette, & populasi map 100x100).
  - `Tools > Nightmare Side > Terrain > Resize Active Scene Terrain to 100x100 (Optimized)` (Resize instan terrain ke 100x100 teroptimasi).
  - `Tools > Nightmare Side > Terrain > Add Lightweight Terrain (100x100) to Active Scene`.
  - `Tools > Nightmare Side > Terrain > Optimize All Terrains in Active Scene`.
  - `Horror Tools > Storyline > Setup Karhutla Prologue (Bagian 1) in Active Scene` (Setup instan Prologue: Api Unggun Besar, Trigger Cuaca Kilat & Hujan Deras, POV Camera Rain Drops, Trigger Jurang).
  - `Horror Tools > Terrain > Generate Dual Terrains (Hutan Malam & Desa Siang)` (Generate 2 Terrain berbukit luas & jurang tebing 13 meter).

---

## 8. Standar Alur Narasi Bagian per Bagian & Wawancara Storyline Wajib

Setiap AI Coding Assistant (Claude, Cursor, Gemini, Copilot, Antigravity) **WAJIB** mematuhi alur teknis cerita berjenjang (Bagian per Bagian):

### A. Alur Teknis 4 Bagian (Wajib Diikuti pada Setiap Scene):
1. **Bagian 1 (Prologue):**
   - Player spawn di area pembuka (shelter/perkemahan dengan Api Unggun Besar).
   - Setelah cutscene pembuka selesai, **kontrol player langsung aktif** agar pemain leluasa bergerak.
   - Objektif misi pertama muncul (`[!] Susuri jalan setapak di hutan`) & monolog subtitle berjalan alami.
   - Hutan diselimuti kabut malam tebal atmosferik (`fogDensity = 0.038f`).
   - Pemicu lingkungan mendadak via Trigger 1 di jalan setapak: Sambaran petir full-screen flash, guntur menggelegar, kabut badai menebal (`0.055f`), hujan rintik jarum tipis kencang ke arah POV kamera (`RainFollowPlayer.cs`), dan **efek tetesan air hujan di POV kamera screen player (`CameraRainDropsOverlay.cs`)**.
   - Trigger 2 di bibir tebing jurang: Kamera menunduk perlahan (1.6s) ke arah jurang dalam, diikuti **guncangan kamera jatuh yang cukup lama (~4.8 detik)** dengan rotasi berguling (*tumbling roll* $\pm 20^\circ$) dan tremor tebing sebelum layar meredup halus ke hitam total (*blackout* pingsan).
   - Saat layar hitam gulita (jeda hening 1.8s), lakukan pergantian dinamis (Dual-Terrain swap & peralihan atmosfer ke Siang Hari Desa).
   - Pemain dipindahkan berbaring di atas dipan tempat tidur kayu (`Dipan_Kayu_Warga`) di dalam rumah panggung kayu warga desa (`Rumah_Warga_Desa`).
   - Kamera menampilkan **efek kedipan mata perlahan (*slow eye blinks*)**: membuka sayu, terpejam sejenak karena pusing dengan monolog *"Di mana... aku...?"*, membuka lebih lebar melihat ruangan kamar dan lentera meja, lalu mata terbuka jernih sempurna diiringi kamera terangkat tegak secara lembut dari posisi berbaring.
   - Kontrol player terbuka kembali secara lembut & HUD Misi Pojok Kiri Atas diperbarui (`[!] Bangkit dari dipan dan cari pemilik rumah desa ini`).
2. **Bagian 2 (Entry Area & Kontak Pertama):** Memasuki area utama (desa, bunker, wahana) & bertemu petunjuk atau NPC pertama.
3. **Bagian 3 (Investigasi & Dokumen Lore):** Mengumpulkan 5–10 lembar dokumen cerita, mencari kunci lemari/pintu.
4. **Bagian 4 (Klimaks, Hantu Utama & Pintu Keluar):** Pengejaran hantu di map 50x50 dan pelarian menuju gerbang keluar / Win Trigger.

### B. Protokol Wajib: Wawancara Storyline Pasca-Generate Scene
**SETIAP KALI SELESAI MEMBUAT ATAU MEN-GENERATE SCENE BARU**, AI **TIDAK BOLEH BERHENTI BEGITU SAJA**. AI **WAJIB SECARA PROAKTIF BERTANYA KEPADA USER** mengenai rancangan cerita scene tersebut:
1. *Premis & Latar Belakang:* Apa misteri dan sejarah masa lalu dari lokasi ini?
2. *Karakter Pemain:* Siapa pemain dan mengapa ia berada di lokasi tersebut?
3. *Sosok Gaib Utama:* Siapa hantu utama yang meneror (Kuntilanak / Pocong / Genderuwo / Suster / Arwah Militer)?
4. *Momen Pembuka Bagian 1 (Prologue):* Di mana pemain pertama kali berdiri dan apa teks monolog batin awalnya?
5. *Event Pemicu Lingkungan:* Apa peristiwa awal (petir, lampu padam, pintu terbanting, dll.)?
6. *Teks Misi Pertama:* Apa objektif yang muncul di pojok kiri atas layar?
7. *Trigger Transisi:* Apa rintangan yang membawa pemain ke area utama (jurang, pintu terkunci, lubang runtuh)?

Setelah user menjawab, AI wajib membuat dokumen `Assets/CUSTOM/Story/Story_<NamaScene>.md` dan skrip Bagian 1 untuk scene tersebut.

---

> [!TIP]
> Sebelum melakukan `git commit`, selalu periksa `git status` untuk memastikan file `.meta` sinkron dengan aset yang dibuat/dihapus, dan pastikan tidak ada syntax error CS pada script C#.
