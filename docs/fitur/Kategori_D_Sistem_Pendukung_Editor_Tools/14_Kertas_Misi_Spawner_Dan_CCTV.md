# 14. Sistem Kertas Misi (PicturePaper), Random Spawner & CCTV (Security Computer)

## Ringkasan Fungsi

Dokumen ini mencakup tiga sistem inti gameplay horor pada arsitektur *HorrorEyes*:
1. **Kertas Misi (`PicturePaper`)**: Kolektibel utama yang harus dikumpulkan pemain (`m_currenPicturestCount / m_needPicturesCount`). Setiap kertas dapat menampilkan animasi 3D saat diambil, membuka UI bacaan terlokalisasi (`paperUI`), mengunci pergerakan pemain selama membaca, serta memicu efek khusus (`effectType`) seperti memanggil musuh, menambah Eye Pills, atau stamina tak terbatas.
2. **Item & Paper Random Spawner (`ItemsSpawner` & `ItemSpawnPlace`)**: Sistem penempatan acak otomatis saat level dimulai (`GameControll.Start()`), yang mendistribusikan prefab kertas misi dan *Eye Pills* ke titik-titik spawn (`ItemSpawnPlace`) yang tersebar di seluruh map.
3. **Sistem Kamera Pengawas / CCTV (`SecurityComputer` & `Videcam`)**: Memungkinkan pemain berinteraksi dengan komputer keamanan untuk melihat sudut pandang seluruh kamera CCTV aktif di scene, berpindah antar kamera (`Next`/`Prev`), serta melihat nama ruangan yang terlokalisasi.

### Daftar Script Terkait

| Script | Path Relatif | Peran Utama |
| :--- | :--- | :--- |
| `PicturePaper.cs` | `Assets/HorrorEyes/HE Project/Scripts/Items/PicturePaper.cs` | Mengatur efek kertas (`effectType`), layer rendering saat dilihat, animasi show/read, suara baca, tampilan `paperUI` terlokalisasi, penguncian pemain, dan penutupan lewat `closeButton`. |
| `ItemsSpawner.cs` | `Assets/HorrorEyes/HE Project/Scripts/General/ItemsSpawner.cs` | Memindai seluruh `ItemSpawnPlace` di scene (`RefreshSpawnPoints()`) lalu melakukan spawn acak kertas misi (`SpawnPictures(int)`) dan Eye Pills (`SpawnPills()`). |
| `ItemSpawnPlace.cs` | `Assets/HorrorEyes/HE Project/Scripts/General/ItemSpawnPlace.cs` | Penanda posisi & rotasi titik spawn di scene (apakah titik untuk kertas misi atau Eye Pills). |
| `SecurityComputer.cs` | `Assets/HorrorEyes/HE Project/Scripts/Interact/Videcam/SecurityComputer.cs` | Komponen penanda (*marker component*) untuk objek komputer CCTV agar dikenali oleh raycast `Interact.cs` dan membuka tampilan CCTV via `GameControll.SetSecurityCameras()`. |
| `Videcam.cs` | `Assets/HorrorEyes/HE Project/Scripts/Interact/Videcam/Videcam.cs` | Menyimpan referensi GameObject kamera CCTV (`m_camera`) dan nama ruangan (`m_cameraRoonName`) yang otomatis dikumpulkan oleh `GameControll.Awake()`. |
| *(Terkait)* `Interact.cs` & `GameControll.cs` | `Assets/HorrorEyes/HE Project/Scripts/Interact/Interact.cs` & `.../General/GameControll.cs` | Menangani raycast interaksi, transisi Slerp kertas, eksekusi `SetEffect()`, penghitung kertas, serta perpindahan kamera CCTV (`SetSecurityCameras()`, `SetSecurityCamerasChange(int)`). |

---

## Prasyarat di Scene

1. **`GameManager` (`GameControll` + `ItemsSpawner`)**:
   - Komponen `ItemsSpawner` **wajib terpasang pada GameObject yang sama** dengan `GameControll` karena `GameControll.Awake()` mengambilnya melalui `GetComponent<ItemsSpawner>()`.
   - `GameControll.m_needPicturesCount` diisi sesuai target jumlah kertas yang harus dikumpulkan di level.
2. **Pemain (`Player`) & `Interact.cs`**:
   - Memiliki script `Interact` dengan `interactTag` (biasanya `"Interact"`), `interactLayers` mencakup layer kertas & komputer CCTV, serta referensi transform `m_examineTransform` (posisi depan kamera saat kertas dibaca) dan `m_paperScreenTransform` (posisi tujuan kertas sebelum masuk ke counter).
3. **Tag & Collider pada Objek Interaktif**:
   - Setiap prefab **`PicturePaper`** dan objek **`SecurityComputer`** wajib memiliki **Collider** serta **Tag** yang sama persis dengan `Interact.interactTag` (umumnya `"Interact"`).
4. **Hirarki Prefab `PicturePaper`**:
   - Wajib memiliki komponen Legacy **`Animation`** (dengan klip `m_showAnimationName` dan `m_readAnimationName`).
   - Wajib memiliki minimal 1 child (`transform.GetChild(0)`) karena `ShowPaper()` melakukan loop `foreach (Transform child in transform.GetChild(0))` untuk mengganti `layer` ke `pictureLayer` (default `12`).
   - Wajib memiliki tombol `closeButton` pada `paperUI` karena timer otomatis `WaitForPaperShow()` di `Interact.cs` sudah dinonaktifkan (dikomentari) sehingga penutupan kertas sepenuhnya bergantung pada klik `closeButton`.
5. **UI Panel CCTV di `GameControll`**:
   - `videcamControllPanel` (nonaktif di awal) yang berisi tombol **Next** (panggil `GameControll.SetSecurityCamerasChange(1)`), tombol **Prev** (panggil `GameControll.SetSecurityCamerasChange(-1)`), tombol **Close/Exit** (panggil `GameControll.SetSecurityCameras()`), dan komponen `Text` yang dihubungkan ke `GameControll.m_videcamRoomNameText`.

---

## Cara Menggunakan (Langkah Step-by-Step di Unity Editor)

### A. Membuat Prefab Kertas Misi (`PicturePaper`)

1. Buat GameObject prefab kertas (misalnya `Paper_Lore_01`) dengan struktur:
   - Root: `Paper_Lore_01` (Tag: `"Interact"`, punya `BoxCollider`, komponen Legacy `Animation`, dan script **`PicturePaper`**).
   - Child 0: `MeshContainer` -> di dalamnya terdapat mesh/visual kertas.
   - Child Canvas/UI: `PaperCanvas` (nonaktif di awal) berisi `Text` cerita dan `Button` bertuliskan *Close/Tutup*.
2. Di Inspector komponen **`PicturePaper`**:
   - Pilih **`m_pictureEffectType`** (misal `Null` untuk kertas cerita biasa, `AddEyePills` untuk bonus pil, atau `EnemyCall` untuk memancing hantu datang).
   - Biarkan `pictureLayer = 12` (sesuai layer *Examine/Overlay* kamera proyek).
   - Isi nama klip animasi `m_showAnimationName` dan `m_readAnimationName` sesuai klip pada komponen `Animation`.
   - Isi `m_pickupSound` (1 clip) dan **`m_readSound`** (minimal 1 clip agar tidak error *IndexOutOfRange* saat `Random.Range(0, m_readSound.Length)`).
   - Drag sprite ikon kertas ke `m_pictureIconUI`.
   - Drag objek Canvas bacaan ke **`paperUI`** dan tombol tutup ke **`closeButton`**.
3. Simpan objek sebagai Prefab di folder Project.

### B. Menyiapkan Titik Spawn & `ItemsSpawner`

1. Di dalam scene, buat beberapa GameObject kosong (misal di dalam folder `SpawnPoints_PicturesAndPills`) di lokasi-lokasi meja, lantai, atau rak yang diinginkan.
2. Tambahkan komponen **`ItemSpawnPlace`** pada setiap titik:
   - Untuk titik spawn kertas misi: centang **`m_paperSpawnPoint = true`**, biarkan `m_eyePillsSpawnPoint = false`.
   - Untuk titik spawn Eye Pills: biarkan `m_paperSpawnPoint = false`, centang **`m_eyePillsSpawnPoint = true`**.
   - *(Penting: Jangan centang keduanya pada satu titik yang sama karena `m_paperSpawnPoint` diprioritaskan dengan `else if`.)*
3. Pilih **`GameManager`**, buka komponen **`ItemsSpawner`**:
   - Masukkan semua prefab `PicturePaper` ke list **`m_picturesPrefabs`**.
   - Drag prefab Eye Pills ke **`m_eyePillsPrefab`**.
   - Isi **`m_maxPillsCount`** (misalnya `3` atau `5`).
4. Pada komponen **`GameControll`** di objek yang sama, isi **`m_needPicturesCount`** (misal `5` atau `10`). Saat Play, `GameControll.Start()` otomatis memanggil `SpawnPictures(m_needPicturesCount)` dan `SpawnPills()`.

### C. Menyiapkan Komputer CCTV (`SecurityComputer`) & Kamera (`Videcam`)

1. **Setup Kamera CCTV (`Videcam`)**:
   - Di setiap ruangan yang ingin dipantau, buat objek CCTV (misal `CCTV_Koridor_Utama`) dalam kondisi **Aktif** di scene (karena `GameControll.Awake()` memakai `FindObjectsOfType<Videcam>()` yang hanya mendeteksi objek aktif).
   - Tambahkan komponen **`Videcam`** pada root objek tersebut.
   - Buat child **`Camera`** (sudut pandang CCTV, atur rotasi & *AudioListener* dimatikan agar tidak dobel), lalu **nonaktifkan (uncheck active)** GameObject child kamera tersebut di awal scene.
   - Drag child kamera tersebut ke field **`m_camera`** pada script `Videcam`.
   - Isi **`m_cameraRoonName`** dengan nama ruangan atau key lokalisasi (misal `"Left_Wing_Morgue"` atau `"Koridor Utama"`).
2. **Setup Komputer Keamanan (`SecurityComputer`)**:
   - Pilih model 3D meja/monitor komputer ruang keamanan di scene.
   - Pastikan memiliki **Collider** dan Tag **`"Interact"`** (sesuai `Interact.interactTag`).
   - Klik **Add Component** -> **`SecurityComputer`**.
3. **Verifikasi Referensi di `GameControll` (`Security Cameras System`)**:
   - Isi `m_videcamChangeSound`, `m_videcamOnSound`, `m_videcamOffSound`, `videcamControllPanel`, dan `m_videcamRoomNameText`.

---

## Referensi Lengkap Variabel Inspector

### 1. `PicturePaper.cs`

| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :--- | :--- |
| `m_pictureEffectType` | `PicturePaper.effectType` | `Null` | Wajib | Efek gameplay yang dipicu via `GameControll.SetEffect()` saat kertas dibaca. Pilihan enum: `Null`, `EnemyCall`, `EnemyAlwaysSeePlayer`, `UnlimitedStamina`, `AddEyePills`, `Random`, `RandomBad`. |
| `pictureLayer` | `int` | `12` | Wajib | Nomor index Layer Unity yang diterapkan ke semua child dari `transform.GetChild(0)` saat `ShowPaper()` dipanggil (agar kertas tidak clipping dengan dinding). |
| `m_idleAnimationName` | `string` | `""` | Opsional | Nama animasi idle kertas (disediakan untuk konfigurasi animasi bawaan). |
| `m_showAnimationName` | `string` | `""` | Wajib | Nama klip pada komponen Legacy `Animation` yang dimainkan saat kertas mulai diambil (`ShowPaper()`). Contoh: `"PaperShow"`. |
| `m_readAnimationName` | `string` | `""` | Wajib | Nama klip pada komponen Legacy `Animation` yang dimainkan saat kertas dibuka untuk dibaca (`ReadPaper()`). Contoh: `"PaperRead"`. |
| `m_pickupSound` | `AudioClip` | `null` | Wajib | Efek suara saat kertas pertama kali disentuh/diambil (diputar oleh `Interact.cs`). |
| `m_readSound` | `AudioClip[]` | *(kosong)* | Wajib (min. 1) | Array suara kertas dibuka/dibalik; dipilih acak saat `ReadPaper()`. **Wajib berisi minimal 1 elemen** agar tidak error saat runtime. |
| `m_pictureIconUI` | `Sprite` | `null` | Opsional | Sprite ikon/thumbnail kertas yang dikirim ke `GameControll.m_nextPicture` saat kertas selesai dibaca. |
| `paperUI` | `GameObject` | `null` | Wajib (untuk mode baca UI) | Canvas/Panel UI yang menampilkan isi catatan kertas (otomatis dinonaktifkan di `Awake()` dan teks child-nya otomatis diterjemahkan lewat `LocalizationManager`). |
| `closeButton` | `Button` | `null` | Wajib | Tombol tutup di dalam `paperUI`; memanggil `ClosePaper()` untuk membuka kunci pemain (`player.locked = false`) dan memberi sinyal `interact.ForceClosePaper(this)`. |

### 2. `ItemsSpawner.cs`

| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :--- | :--- |
| `m_maxPillsCount` | `int` | `0` | Wajib (jika spawn pills) | Jumlah maksimal Eye Pills yang di-spawn saat level dimulai (dibatasi oleh jumlah titik `ItemSpawnPlace` pills yang tersedia). Contoh: `3`. |
| `m_picturesPrefabs` | `List<GameObject>` | *(kosong)* | Wajib | Daftar prefab kertas (`PicturePaper`) yang akan di-spawn secara acak sebanyak `GameControll.m_needPicturesCount`. |
| `m_eyePillsPrefab` | `GameObject` | `null` | Opsional | Prefab item Eye Pills yang di-instantiate pada titik `m_eyePillsSpawnPoint`. |
| `m_picturesSpawnPoints` | `List<ItemSpawnPlace>` (`[HideInInspector]`) | *(otomatis)* | Runtime | Diisi otomatis oleh `RefreshSpawnPoints()` dari semua `ItemSpawnPlace` dengan `m_paperSpawnPoint = true`. |
| `m_eyePillsSpawnPoints` | `List<ItemSpawnPlace>` (`[HideInInspector]`) | *(otomatis)* | Runtime | Diisi otomatis oleh `RefreshSpawnPoints()` dari semua `ItemSpawnPlace` dengan `m_eyePillsSpawnPoint = true`. |

### 3. `ItemSpawnPlace.cs`

| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :--- | :--- |
| `m_paperSpawnPoint` | `bool` | `false` | Wajib (pilih salah satu) | Centang (`true`) untuk menandai posisi ini sebagai lokasi spawn kertas misi (`PicturePaper`). |
| `m_eyePillsSpawnPoint` | `bool` | `false` | Wajib (pilih salah satu) | Centang (`true`) untuk menandai posisi ini sebagai lokasi spawn Eye Pills. |

### 4. `SecurityComputer.cs`

- Tidak memiliki variabel Inspector. Berfungsi sebagai *marker component* pada objek interaktif bertag `Interact.interactTag` (`"Interact"`) agar memicu `GameControll.SetSecurityCameras()`.

### 5. `Videcam.cs`

| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :--- | :--- |
| `m_camera` | `GameObject` | `null` | Wajib | GameObject kamera CCTV yang akan diaktifkan/dinonaktifkan saat pemain melihat CCTV. **Harus nonaktif di awal scene.** |
| `m_cameraRoonName` | `string` | `""` | Wajib | Nama ruangan kamera CCTV *(perhatikan ejaan asli pada kode: `Roon`, bukan `Room`)*. Ditampilkan sebagai `LocalizationManager.Get("CAMERA") + " " + LocalizationManager.Get(m_cameraRoonName)`. Contoh: `"Left_Wing_Morgue"`. |

---

## Contoh Kasus & Contoh Pengisian Nyata

### Kasus 1: Level Rumah Sakit dengan 5 Kertas Misi, 12 Titik Spawn, & 3 Eye Pills

1. **Siapkan 5 Prefab Kertas** di `m_picturesPrefabs`:
   - `Paper_01_CatatanDokter`: `m_pictureEffectType = Null` (aman, hanya lore).
   - `Paper_02_Peringatan`: `m_pictureEffectType = EnemyCall` (hantu langsung mendatangi lokasi pemain setelah kertas dibuka).
   - `Paper_03_ResepObat`: `m_pictureEffectType = AddEyePills` (otomatis menambah +1 Eye Pill).
   - `Paper_04_Adrenalin`: `m_pictureEffectType = UnlimitedStamina` (stamina tak terbatas sampai kertas berikutnya dengan efek lain diambil).
   - `Paper_05_Kutukan`: `m_pictureEffectType = EnemyAlwaysSeePlayer` (musuh selalu tahu posisi pemain sampai efek dinonaktifkan oleh kertas berikutnya).
2. **Siapkan 12 GameObject `PaperSpawnPoint (1..12)`** dengan `ItemSpawnPlace.m_paperSpawnPoint = true`, dan **5 GameObject `PillsSpawnPoint (1..5)`** dengan `ItemSpawnPlace.m_eyePillsSpawnPoint = true`.
3. **Isi `GameManager`**:
   - `GameControll.m_needPicturesCount = 5`
   - `ItemsSpawner.m_maxPillsCount = 3`
   - Saat game mulai, 5 kertas akan tersebar acak di 5 dari 12 lokasi berbeda, dan 3 Eye Pills tersebar acak di 3 dari 5 lokasi pills.

### Kasus 2: Ruang Keamanan dengan 3 Kamera CCTV

1. Buat 3 objek CCTV aktif di Hierarchy:
   - `CCTV_01`: `Videcam` -> `m_camera = Cam_Lobby` (inactive), `m_cameraRoonName = "Lobby"`
   - `CCTV_02`: `Videcam` -> `m_camera = Cam_Morgue` (inactive), `m_cameraRoonName = "Left_Wing_Morgue"`
   - `CCTV_03`: `Videcam` -> `m_camera = Cam_Corridor` (inactive), `m_cameraRoonName = "Corridor"`
2. Pasang `SecurityComputer` + `BoxCollider` + Tag `"Interact"` pada objek `Monitor_Security_Desk`.
3. Saat pemain mengetuk monitor, kamera utama pemain mati, `player.locked = true`, `videcamControllPanel` tampil, `Cam_Lobby` menyala, dan teks judul menampilkan `"Kamera Lobby"` (atau `"Camera Lobby"` dalam Bahasa Inggris). Jika musuh menangkap pemain saat sedang menonton CCTV, `GameControll.ResetPlayerStates()` otomatis mematikan CCTV dan mengembalikan kamera pemain.

---

## Troubleshooting Umum

| Gejala / Masalah | Penyebab | Solusi |
| :--- | :--- | :--- |
| **Pemain macet (`locked = true`) selamanya setelah mengambil kertas** | `closeButton` pada `PicturePaper` belum di-assign di Inspector, atau `paperUI` kosong sehingga tombol tutup tidak pernah bisa diklik (`WaitForPaperShow()` dikomentari di `Interact.cs`). | Wajib pasang `paperUI` beserta tombol `closeButton` yang aktif dan bisa diklik di setiap prefab `PicturePaper`. |
| **Error `IndexOutOfRangeException` saat kertas dibuka (`ReadPaper`)** | Array `m_readSound` pada `PicturePaper` kosong (`Length == 0`). | Isi minimal 1 `AudioClip` pada array `m_readSound`. |
| **Error `UnityException: Transform child out of bounds` di `ShowPaper()`** | Prefab `PicturePaper` tidak memiliki child sama sekali (`transform.GetChild(0)` tidak ada). | Pastikan mesh kertas berada di dalam minimal 1 child container (misal `PaperMeshContainer/PaperMesh`) di bawah root `PicturePaper`. |
| **Efek `Random` tidak pernah menghasilkan `UnlimitedStamina`, dan `RandomBad` selalu `EnemyAlwaysSeePlayer`** | Perilaku kode asli di `GameControll.SetEffect()`: `Random.Range(0, 3)` hanya menghasilkan integer `0, 1, 2` (batas atas *exclusive*), dan `Random.Range(0, 1)` selalu menghasilkan `0`. | Jika ingin memberikan efek `UnlimitedStamina` atau `EnemyCall` secara pasti, pilih langsung enum `UnlimitedStamina` atau `EnemyCall` pada `m_pictureEffectType`. |
| **Kertas tidak muncul (0 kertas di scene) saat Play** | `ItemsSpawner` tidak berada di GameObject yang sama dengan `GameControll`, `m_picturesPrefabs` kosong, atau tidak ada `ItemSpawnPlace` dengan `m_paperSpawnPoint = true`. | Pasang `ItemsSpawner` di `GameManager` yang sama dengan `GameControll`, isi list prefab, dan pastikan ada titik `ItemSpawnPlace`. |
| **Komputer CCTV diklik tapi tidak terjadi apa-apa** | Objek `SecurityComputer` tidak memiliki `Collider`, Tag bukan `"Interact"` (tidak cocok dengan `Interact.interactTag`), Layer tidak masuk `interactLayers`, atau tidak ada objek `Videcam` yang aktif saat `Awake()`. | Periksa Collider, Tag, Layer pada komputer CCTV, dan pastikan minimal 1 objek `Videcam` dalam keadaan aktif (hanya child `m_camera`-nya saja yang dinonaktifkan di awal). |
| **Kertas muncul bertumpuk berdekatan di satu lokasi** | Jumlah `GameControll.m_needPicturesCount` lebih banyak daripada jumlah titik `ItemSpawnPlace` kertas di scene (memicu fallback offset acak radius `2f` meter di titik yang sama). | Buat titik `ItemSpawnPlace` (`m_paperSpawnPoint = true`) minimal sama atau lebih banyak daripada `m_needPicturesCount`. |
