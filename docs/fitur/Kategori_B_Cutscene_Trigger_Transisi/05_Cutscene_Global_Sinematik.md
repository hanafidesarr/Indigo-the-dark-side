# 05 — Cutscene Global & Sinematik

## 1. Judul & Ringkasan Fungsi

Sistem **Cutscene Global & Sinematik** berfungsi untuk menjalankan rangkaian cutscene in-game berbasis *step-by-step* (urutan langkah) secara terpusat: mengunci kontrol player & gameplay, menyembunyikan mobile controller, mengarahkan kamera secara halus ke target tertentu, memutar audio/narasi dengan efek *typing* (terintegrasi `LocalizationManager` & `HorrorUIThemeManager`), efek kedipan mata (*eye blink*) untuk memunculkan/menyembunyikan objek secara mendadak, mengembalikan rotasi kamera, hingga memindahkan (*spawn/teleport*) player ke lokasi baru lengkap dengan panel transisi khusus.

### Daftar Script Terkait
1. **`GlobalCutsceneController.cs`** — `Assets/CUSTOM/Script/Cutscene/GlobalCutsceneController.cs`
   - Pengendali utama cutscene yang mengeksekusi daftar `CutsceneStep` secara berurutan, mengatur lock/unlock gameplay (`GameControll`), fade layar, kamera, audio, teks, kedipan mata, dan teleportasi pasca-cutscene.
   - Berisi class serializable **`CutsceneStep`** untuk menyusun setiap adegan/langkah di Inspector.
2. **`CutsceneTrigger.cs`** — `Assets/CUSTOM/Script/Cutscene/CutsceneTrigger.cs`
   - Pemicu berbasis area (*trigger collider*) yang memanggil `GlobalCutsceneController.PlayCutscene()` ketika player memasuki collider.
3. **`CutsceneAutoStart.cs`** — `Assets/CUSTOM/Script/Cutscene/CutsceneAutoStart.cs`
   - Pemicu otomatis saat scene dimulai (misalnya setelah player masuk/teleport ke titik awal tertentu) yang menunggu layar fade transisi selesai (`alpha <= 0.05f`) lalu menjalankan cutscene setelah jeda waktu tertentu.

---

## 2. Prasyarat di Scene

Sebelum memasang fitur ini, pastikan elemen berikut sudah tersedia di Scene:

- **Player**:
  - Memiliki komponen `PlayerController` (untuk dikunci selama cutscene dan dipindahkan jika `spawnPlayerAfterCutscene` aktif).
  - Memiliki Tag **`Player`** (wajib untuk `CutsceneTrigger`).
  - Memiliki `Collider` + `CharacterController` / `Rigidbody` agar `OnTriggerEnter` dapat terdeteksi.
- **Kamera Utama**:
  - `Camera` yang dipakai oleh player (`playerCamera`), umumnya child dari Player.
- **UI Canvas Cutscene**:
  - Panel Fade utama dengan komponen `CanvasGroup` (opsional, jika `useFade = true`).
  - UI `UnityEngine.UI.Text` untuk menampilkan subtitle/narasi cutscene (`cutsceneText`).
  - Panel Spawn Transition terpisah dengan `CanvasGroup` dan `Text` (opsional, jika `useSpawnFadePanel = true`).
  - Panel Eye Blink Overlay dengan `CanvasGroup` (opsional, jika ada step dengan `useBlink = true`).
  - *Catatan Hierarki Canvas*: Jika UI berada di dalam root GameObject yang namanya mengandung `"CANVAS GLOBAL"`, script akan **otomatis mengaktifkan** seluruh parent hierarchy saat cutscene berjalan dan **menonaktifkannya kembali** saat cutscene selesai.
- **AudioSource**:
  - Komponen `AudioSource` untuk audio latar cutscene, audio per-step, atau audio spawn transition.
- **GameControll** *(opsional, direkomendasikan)*:
  - Jika `GameControll.Instance` ada di scene, `GlobalCutsceneController` otomatis memanggil `LockGameplayForCutscene()` saat mulai dan `StartGameGameplay()` saat selesai. `GameControll.Awake()` juga otomatis mendeteksi `CutsceneAutoStart.IsPendingPlay()` agar gameplay tidak terbuka sebelum cutscene auto-start berjalan.
- **Mobile Controller** *(opsional)*:
  - GameObject UI kontrol mobile yang ingin disembunyikan selama cutscene.

---

## 3. Cara Menggunakan (Step-by-Step di Unity Editor)

### A. Menyiapkan `GlobalCutsceneController`
1. Buat GameObject kosong di Hierarchy, beri nama misalnya `Cutscene_IntroArea`.
2. Klik **Add Component** → tambahkan **`GlobalCutsceneController`**.
3. Hubungkan referensi inti di Inspector:
   - **PLAYER** → drag objek Player yang memiliki `PlayerController` ke `playerController`.
   - **MOBILE CONTROLLER** → drag panel kontrol mobile ke `mobileController` (opsional).
   - **CAMERA** → drag Main Camera player ke `playerCamera`.
   - **CUTSCENE UI** → drag `CanvasGroup` fade utama ke `fadeCanvasGroup` dan UI `Text` ke `cutsceneText`.
   - **AUDIO** → tambahkan/drag `AudioSource` ke `audioSource`.
4. Atur opsi umum (`lockPlayer`, `useFade`, `restoreCameraAfterCutscene`, pengaturan audio, serta `spawnPlayerAfterCutscene` jika ingin memindahkan player setelah cutscene selesai).
5. Susun langkah-langkah sinematik pada list **`steps`** (klik `+` untuk menambah `CutsceneStep`):
   - Buat Empty GameObject di lokasi yang ingin dilihat kamera, lalu drag ke `cameraTarget` pada step terkait.
   - Isi `message` (mendukung key/teks `LocalizationManager`), atur `typingSpeed`, `holdDuration`, dan `clearText`.
   - Jika ingin efek menakutkan (objek muncul/hilang saat kedip), aktifkan `useBlink`, drag `CanvasGroup` hitam ke `eyeBlinkOverlay`, lalu masukkan objek ke `objectsToShow` / `objectsToHide`.

### B. Memicu Cutscene dengan Area Trigger (`CutsceneTrigger`)
1. Buat GameObject baru (misalnya `Trigger_CutsceneLorong`), tambahkan `BoxCollider` (atau collider lain).
2. **Wajib centang `Is Trigger`** pada komponen Collider.
3. Klik **Add Component** → tambahkan **`CutsceneTrigger`**.
4. Drag GameObject yang memiliki `GlobalCutsceneController` ke field `cutsceneController`.
5. Biarkan `playOnce = true` jika cutscene hanya boleh diputar 1 kali.

### C. Memicu Cutscene Otomatis Setelah Masuk/Transisi (`CutsceneAutoStart`)
1. Buat GameObject baru (misalnya `AutoStart_CutscenePos`), tambahkan komponen **`CutsceneAutoStart`**.
2. Drag `GlobalCutsceneController` ke `cutsceneController`.
3. Drag Transform Player ke `player` *(jika dikosongkan, script otomatis mencari `PlayerController` pertama di scene)*.
4. Buat/drag Transform titik posisi awal player ke `targetPosition` (posisi awal player saat scene dibuka harus berada dalam radius `detectDistance` dari titik ini).
5. Jika scene memiliki fade transisi dari `SceneTransitionTrigger`, drag `CanvasGroup` fade tersebut ke `transitionFadeCanvas` agar cutscene menunggu hingga layar terang (`alpha <= 0.05f`).
6. Atur `startDelay` (jeda setelah layar terang) dan `detectDistance`.

---

## 4. Referensi Lengkap Variabel Inspector

### A. `GlobalCutsceneController`

#### Header: `PLAYER`, `MOBILE CONTROLLER`, `CAMERA`, `CAMERA RESTORE`
| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :--- | :--- |
| `playerController` | `PlayerController` | `null` | Wajib *(jika `lockPlayer` / spawn aktif)* | Referensi controller player untuk mengunci pergerakan (`locked = true`, matikan `m_running` & `m_runArrownImage`) dan memindahkan posisi saat spawn. Contoh: `Player`. |
| `mobileController` | `GameObject` | `null` | Opsional | Panel kontrol layar sentuh yang otomatis disembunyikan saat cutscene dan ditampilkan kembali saat selesai. Contoh: `MobileControll`. |
| `playerCamera` | `Camera` | `null` | Wajib *(jika kamera diarahkan/restore)* | Kamera utama player yang rotasinya digerakkan ke `cameraTarget` dan dikembalikan setelah selesai. Contoh: `Main Camera`. |
| `restoreCameraAfterCutscene` | `bool` | `true` | Opsional | Jika `true`, rotasi kamera dikembalikan halus ke POV sebelum cutscene setelah semua step selesai (sebelum Spawn Transition). |
| `restoreCameraDuration` | `float` | `1f` | Opsional | Durasi (detik) rotasi kamera kembali ke POV awal. Nilai `<= 0` langsung instan. Contoh: `1.0`. |

#### Header: `CUTSCENE UI`, `GENERAL SETTINGS`, `FADE`, `TEXT`
| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :--- | :--- |
| `fadeCanvasGroup` | `CanvasGroup` | `null` | Opsional *(Wajib jika `useFade = true`)* | Panel `CanvasGroup` untuk efek Fade In (awal cutscene) dan Fade Out (akhir cutscene). Contoh: `FadePanel`. |
| `cutsceneText` | `UnityEngine.UI.Text` | `null` | Opsional *(Wajib jika step pakai teks)* | Komponen UI `Text` untuk menampilkan narasi/subtitle dari setiap `CutsceneStep`. Contoh: `CutsceneSubtitleText`. |
| `lockPlayer` | `bool` | `true` | Opsional | Jika `true`, mengunci input & menghentikan lari `playerController` selama cutscene berlangsung. |
| `allowLookAround` | `bool` | `false` | Opsional | Jika `true` bersama `lockPlayer`, hanya mengunci jalan (`PlayerController.lockMovementOnly = true`), tetapi pemain tetap bebas menoleh kanan-kiri (mode duduk ala *Fears to Fathom*, mendukung mouse Desktop & swipe layar Mobile). |
| `useSeatedCameraHeight` | `bool` | `false` | Opsional | Jika `true`, menurunkan tinggi lokal Y kamera secara halus saat cutscene dimulai dan mengangkatnya kembali ke posisi berdiri saat cutscene selesai. |
| `seatedCameraYOffset` | `float` | `0.25f` | Opsional | Tinggi lokal Y kamera saat posisi duduk. |
| `seatedTransitionDuration` | `float` | `0.8f` | Opsional | Durasi (detik) transisi duduk ↔ berdiri. |
| `choicePanelContainer` | `GameObject` | `null` | Opsional | Panel container 2 tombol pilihan dialog. Jika dikosongkan, sistem otomatis membuatnya saat runtime di Canvas cutscene. |
| `choiceAButton` / `choiceBButton` | `Button` | `null` | Opsional | Tombol UI Pilihan A & B (opsional; otomatis dibuat jika kosong). |
| `choiceAButtonText` / `choiceBButtonText` | `Text` | `null` | Opsional | Label teks untuk tombol Pilihan A & B. |
| `choiceSelectAudio` | `AudioClip` | `null` | Opsional | Audio klik opsional saat pemain memilih salah satu opsi dialog. |
| `useFade` | `bool` | `false` | Opsional | Jika `true`, layar akan fade ke hitam (`0 → 1`) sebelum step pertama dan fade kembali (`1 → 0`) setelah spawn/restore selesai. |
| `fadeDuration` | `float` | `0.5f` | Opsional | Durasi (detik) Fade In dan Fade Out utama. Contoh: `0.8`. |
| `defaultTypingSpeed` | `float` | `0.05f` | Opsional | Kecepatan ketik default (detik per karakter) bila `CutsceneStep.typingSpeed <= 0`. Contoh: `0.04`. |

#### Header: `AUDIO`
| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :--- | :--- |
| `audioSource` | `AudioSource` | `null` | Opsional *(Wajib jika memakai audio)* | AudioSource utama yang digunakan untuk audio cutscene, audio per-step, maupun audio Spawn Transition. |
| `stopAudioOnStart` | `bool` | `true` | Opsional | Jika `true`, memanggil `audioSource.Stop()` di `Start()` agar suara tidak langsung berbunyi sebelum cutscene. |
| `playAudioOnCutsceneStart` | `bool` | `true` | Opsional | Jika `true`, menyetel `volume = 1f` dan memanggil `audioSource.Play()` tepat saat cutscene dimulai. |
| `fadeOutAudioOnCutsceneEnd` | `bool` | `true` | Opsional | Jika `true`, mengecilkan volume `audioSource` secara halus (`SmoothStep`) saat cutscene berakhir. Jika `false`, audio langsung `Stop()`. |
| `audioFadeOutDuration` | `float` | `2f` | Opsional | Durasi (detik) fade out audio di akhir cutscene. Contoh: `1.5`. |
| `stopAudioAfterFadeOut` | `bool` | `true` | Opsional | Jika `true`, memanggil `audioSource.Stop()` setelah volume mencapai `0` (lalu memulihkan volume awal agar siap dipakai lagi). |

#### Header: `SPAWN AFTER CUTSCENE`
| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :--- | :--- |
| `spawnPlayerAfterCutscene` | `bool` | `false` | Opsional | Jika `true`, player akan di-teleport ke `spawnTargetAfterCutscene` setelah semua step selesai. |
| `spawnTargetAfterCutscene` | `Transform` | `null` | Wajib *(jika `spawnPlayerAfterCutscene = true`)* | Transform tujuan posisi & rotasi player pasca-cutscene. Contoh: `SpawnPoint_RuangTamu`. |
| `resetCameraAfterSpawn` | `bool` | `true` | Opsional | Jika `true`, rotasi `playerCamera` digerakkan halus mengikuti rotasi `spawnTargetAfterCutscene`. |
| `cameraResetAfterSpawnDuration` | `float` | `0.5f` | Opsional | Durasi (detik) penyesuaian rotasi kamera setelah teleport. Contoh: `0.5`. |

#### Header: `SPAWN TRANSITION`
| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :--- | :--- |
| `useSpawnFadePanel` | `bool` | `false` | Opsional | Mengaktifkan panel transisi hitam khusus sebelum & sesudah player di-teleport. Hanya berjalan jika `spawnPlayerAfterCutscene = true` dan `spawnTargetAfterCutscene != null`. |
| `spawnFadeCanvasGroup` | `CanvasGroup` | `null` | Wajib *(jika `useSpawnFadePanel = true`)* | `CanvasGroup` panel hitam untuk transisi spawn. **Harus terpisah** dari `fadeCanvasGroup`. Contoh: `SpawnFadePanel`. |
| `spawnFadeText` | `UnityEngine.UI.Text` | `null` | Opsional | UI `Text` yang menampilkan `spawnFadeMessage` di atas panel hitam Spawn Transition. |
| `spawnFadeMessage` | `string` (`TextArea(2,5)`) | `""` | Opsional | Teks narasi selama layar hitam Spawn Transition (diproses lewat `LocalizationManager.Get`). Contoh: `"Beberapa menit kemudian..."`. |
| `spawnFadeAudioClip` | `AudioClip` | `null` | Opsional | Klip audio (misalnya suara langkah/transisi) yang diputar sekali (`loop = false`) lewat `audioSource` saat Spawn Transition dimulai. |
| `spawnFadeAudioVolume` | `float` (`Range 0–1`) | `1f` | Opsional | Volume untuk `spawnFadeAudioClip`. Contoh: `0.8`. |
| `spawnFadeInDuration` | `float` | `1f` | Opsional | Durasi (detik) panel spawn berubah dari transparan (`0`) ke hitam (`1`). |
| `spawnFadeDisplayDuration` | `float` | `2f` | Opsional | Lama (detik) panel bertahan hitam setelah teks selesai diketik sebelum `SpawnPlayer()` dieksekusi. |
| `spawnFadeOutDuration` | `float` | `1f` | Opsional | Durasi (detik) panel spawn berubah dari hitam (`1`) kembali transparan (`0`) setelah player dipindahkan. |
| `spawnFadeUseTyping` | `bool` | `true` | Opsional | Jika `true`, `spawnFadeMessage` tampil dengan efek mengetik per karakter; jika `false`, tampil langsung sekaligus. |
| `spawnFadeTypingSpeed` | `float` | `0.05f` | Opsional | Kecepatan mengetik (detik per karakter) untuk `spawnFadeMessage`. |

#### Header: `CUTSCENE STEPS`
| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :--- | :--- |
| `steps` | `List<CutsceneStep>` | `[]` (kosong) | Wajib *(minimal 1 step)* | Daftar urutan adegan cutscene yang dieksekusi dari indeks 0 sampai terakhir. |

---

### B. Elemen `CutsceneStep` (Di dalam List `steps`)

Urutan eksekusi di dalam satu `CutsceneStep`:
`delay` → `audioClip` → `cameraTarget` → `message` → `useBlink` (+ `objectsToShow`/`objectsToHide`) → `holdDuration` → `stopAudio` → `clearText`.

| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :--- | :--- |
| `delay` | `float` | `0f` | Opsional | Waktu tunggu (detik) sebelum aksi di step ini dimulai. Contoh: `0.5`. |
| `cameraTarget` | `Transform` | `null` | Opsional | Target titik di dunia yang akan dilihat oleh `playerCamera` menggunakan `Quaternion.Slerp`. Kosongkan jika kamera diam. |
| `cameraMoveDuration` | `float` | `1f` | Opsional | Durasi (detik) kamera menoleh ke `cameraTarget`. Nilai `<= 0` menoleh instan. |
| `audioClip` | `AudioClip` | `null` | Opsional | Audio yang menggantikan klip di `audioSource` dan langsung dimainkan di awal step. |
| `audioVolume` | `float` (`Range 0–1`) | `1f` | Opsional | Volume untuk `audioClip` pada step ini. |
| `loopAudio` | `bool` | `false` | Opsional | Jika `true`, `audioClip` diputar berulang (`audioSource.loop = true`). |
| `stopAudio` | `bool` | `false` | Opsional | Jika `true`, menghentikan `audioSource` di akhir step (setelah `holdDuration`). |
| `message` | `string` (`TextArea(2,5)`) | `null` / `""` | Opsional | Teks narasi/dialog step ini (diproses melalui `LocalizationManager.Get`). Kosongkan jika tanpa teks. |
| `typingSpeed` | `float` | `0.05f` | Opsional | Kecepatan ketik khusus step ini (detik/karakter). Jika `<= 0`, memakai `defaultTypingSpeed`. |
| `clearText` | `bool` | `false` | Opsional | Jika `true`, mengosongkan dan menonaktifkan `cutsceneText` di akhir step. |
| `useBlink` | `bool` | `false` | Opsional | Mengaktifkan efek kedipan mata (*eye blink*) pada step ini. |
| `eyeBlinkOverlay` | `CanvasGroup` | `null` | Wajib *(jika `useBlink = true`)* | Panel `CanvasGroup` gelap penutup layar saat mata berkedip. Contoh: `EyeBlinkPanel`. |
| `blinkCloseDuration` | `float` | `0.8f` | Opsional | Durasi (detik) mata menutup (`alpha 0 → 1`) saat `smoothBlink = true`. |
| `eyesClosedDuration` | `float` | `0.3f` | Opsional | Durasi (detik) mata tetap tertutup setelah objek ditampilkan/disembunyikan. |
| `blinkOpenDuration` | `float` | `0.8f` | Opsional | Durasi (detik) mata terbuka kembali (`alpha 1 → 0`) saat `smoothBlink = true`. |
| `smoothBlink` | `bool` | `true` | Opsional | Jika `true`, transisi alpha halus (`SmoothStep`); jika `false`, alpha langsung `1` lalu `0` secara instan. |
| `objectsToShow` | `List<GameObject>` | `[]` | Opsional | Daftar GameObject yang di-`SetActive(true)` tepat saat mata tertutup penuh. *(Hanya berjalan bila `useBlink = true` dan `eyeBlinkOverlay != null`!)* |
| `objectsToHide` | `List<GameObject>` | `[]` | Opsional | Daftar GameObject yang di-`SetActive(false)` tepat saat mata tertutup penuh. *(Hanya berjalan bila `useBlink = true` dan `eyeBlinkOverlay != null`!)* |
| `hasChoices` | `bool` | `false` | Opsional | Jika `true`, menampilkan 2 tombol pilihan dialog setelah `message` selesai diketik (mendukung klik mouse, tap Mobile, dan tombol keyboard `1`/`2`). |
| `choiceAText` / `choiceBText` | `string` | `""` | Wajib *(jika `hasChoices = true`)* | Teks tombol Pilihan A dan Pilihan B (mendukung `LocalizationManager`). |
| `choiceAReply` / `choiceBReply` | `string` | `""` | Opsional | Teks balasan yang diketik setelah pemain memilih Pilihan A atau B. |
| `choiceReplyHoldDuration` | `float` | `2.5f` | Opsional | Lama (detik) teks balasan pilihan ditahan sebelum lanjut ke step berikutnya. |
| `holdDuration` | `float` | `0f` | Opsional | Durasi (detik) menahan step setelah teks & blink selesai sebelum lanjut ke `stopAudio`/`clearText` dan step berikutnya. |

---

### C. `CutsceneTrigger`

| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :--- | :--- |
| `cutsceneController` | `GlobalCutsceneController` | `null` | Wajib | Controller cutscene yang akan dipanggil (`PlayCutscene()`) saat player menyentuh collider. |
| `playOnce` | `bool` | `true` | Opsional | Jika `true`, trigger hanya aktif 1 kali sepanjang scene berjalan. |

---

### D. `CutsceneAutoStart`

| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :--- | :--- |
| `cutsceneController` | `GlobalCutsceneController` | `null` | Wajib | Controller cutscene yang otomatis diputar setelah kondisi posisi dan fade terpenuhi. |
| `player` | `Transform` | `null` | Opsional *(otomatis cari `PlayerController`)* | Transform player untuk diukur jaraknya terhadap `targetPosition`. |
| `targetPosition` | `Transform` | `null` | Wajib | Titik posisi acuan tempat player berada saat scene dimulai. |
| `transitionFadeCanvas` | `CanvasGroup` | `null` | Opsional | `CanvasGroup` fade dari `SceneTransitionTrigger`. Jika diisi, cutscene menunggu sampai `alpha <= 0.05f`. |
| `startDelay` | `float` | `0.5f` | Opsional | Jeda waktu (detik) setelah transisi fade selesai sebelum `PlayCutscene()` dipanggil. |
| `detectDistance` | `float` | `0.5f` | Opsional | Radius jarak maksimum (meter) antara `player.position` dan `targetPosition.position` agar auto-start aktif. |
| `playOnce` | `bool` | `true` | Opsional | Jika `true`, cutscene otomatis hanya dijalankan satu kali. |

---

## 5. Contoh Kasus & Contoh Pengisian Nyata

### Kasus 1: Cutscene Penampakan Sosok Saat Berkedip + Teleport ke Ruang Aman
**Skenario**: Player memasuki lorong gelap (`CutsceneTrigger`). Kamera otomatis menoleh ke ujung lorong, terdengar suara bisikan, narasi muncul, lalu player berkedip—saat mata terbuka sosok hantu mendadak menghilang—dan player dipindahkan ke kamar dengan layar transisi hitam.

**Pengisian di `CutsceneTrigger` (`Trigger_LorongHantu`)**:
- `BoxCollider`: `Is Trigger = true`, Size `(3, 3, 2)`
- `cutsceneController`: `Cutscene_LorongHantu`
- `playOnce`: `true`

**Pengisian di `GlobalCutsceneController` (`Cutscene_LorongHantu`)**:
- `playerController`: `Player`
- `mobileController`: `MobileControll`
- `playerCamera`: `Main Camera`
- `restoreCameraAfterCutscene`: `false` *(karena akan teleport dan reset kamera ke spawn target)*
- `cutsceneText`: `CANVAS GLOBAL/CutsceneText`
- `lockPlayer`: `true`
- `useFade`: `false`
- `audioSource`: `Audio_CutsceneLorong`
- `playAudioOnCutsceneStart`: `false` *(audio diatur per step)*
- `fadeOutAudioOnCutsceneEnd`: `true`, `audioFadeOutDuration`: `1.5`
- `spawnPlayerAfterCutscene`: `true`
- `spawnTargetAfterCutscene`: `SpawnPoint_Kamar`
- `resetCameraAfterSpawn`: `true`, `cameraResetAfterSpawnDuration`: `0.5`
- `useSpawnFadePanel`: `true`
- `spawnFadeCanvasGroup`: `CANVAS GLOBAL/SpawnFadePanel`
- `spawnFadeText`: `CANVAS GLOBAL/SpawnFadePanel/SpawnText`
- `spawnFadeMessage`: `"Aku berlari menjauh dan mengunci pintu..."`
- `spawnFadeInDuration`: `0.8`, `spawnFadeDisplayDuration`: `2.0`, `spawnFadeOutDuration`: `1.0`
- **`steps`** (2 elemen):
  - **Element 0 (Melihat Sosok)**:
    - `delay`: `0.2`
    - `cameraTarget`: `Point_SosokLorong`
    - `cameraMoveDuration`: `1.2`
    - `audioClip`: `SFX_BisikanLorong` (`audioVolume`: `0.9`, `loopAudio`: `false`)
    - `message`: `"Tunggu... siapa yang berdiri di ujung lorong itu?"`
    - `typingSpeed`: `0.045`, `holdDuration`: `1.5`, `clearText`: `true`
  - **Element 1 (Berkedip & Sosok Hilang)**:
    - `useBlink`: `true`
    - `eyeBlinkOverlay`: `CANVAS GLOBAL/EyeBlinkOverlay`
    - `blinkCloseDuration`: `0.25`, `eyesClosedDuration`: `0.4`, `blinkOpenDuration`: `0.35`, `smoothBlink`: `true`
    - `objectsToHide`: `[Hantu_Lorong]`
    - `objectsToShow`: `[Lampu_DaruratMerah]`
    - `message`: `"Hilang?! Tidak mungkin..."`
    - `holdDuration`: `1.5`, `stopAudio`: `true`, `clearText`: `true`

### Kasus 2: Auto-Start Cutscene di Awal Scene / Pasca Transisi
**Pengisian di `CutsceneAutoStart` (`AutoStart_PosJaga`)**:
- `cutsceneController`: `Cutscene_IntroPosJaga`
- `player`: `Player`
- `targetPosition`: `PosAwal_Player` *(diletakkan tepat di posisi spawn awal Player)*
- `transitionFadeCanvas`: `CANVAS GLOBAL/TransitionFade`
- `startDelay`: `0.5`
- `detectDistance`: `1.0`
- `playOnce`: `true`

---

## 6. Troubleshooting Umum

| Masalah | Penyebab Umum | Solusi |
| :--- | :--- | :--- |
| **`objectsToShow` / `objectsToHide` tidak berjalan sama sekali** | Di kode `GlobalCutsceneController`, kedua list tersebut hanya dipanggil di dalam `ExecuteBlink()`. | Pastikan **`useBlink = true`** DAN **`eyeBlinkOverlay`** sudah diisi `CanvasGroup` yang valid pada step tersebut. |
| **Cutscene tidak terpancing saat melewati `CutsceneTrigger`** | 1. Tag Player bukan `"Player"`.<br>2. Collider tidak dicentang `Is Trigger`.<br>3. `cutsceneController` kosong atau sedang `IsPlaying()`. | Cek Tag Player (`"Player"`), aktifkan `Is Trigger`, pastikan `cutsceneController` terhubung di Inspector, dan cek Console untuk warning `"Cutscene Controller belum diisi."`. |
| **`CutsceneAutoStart` tidak pernah jalan ketika player berjalan ke `targetPosition`** | `CutsceneAutoStart.Start()` langsung keluar (`return`) bila jarak awal `> detectDistance` (dirancang khusus untuk posisi spawn awal/teleport, bukan area berjalan biasa). | Untuk area yang dimasuki saat gameplay berjalan, gunakan **`CutsceneTrigger`**. Untuk auto-start awal, pastikan player memang berada di dalam radius `detectDistance` saat `Start()` (perbesar `detectDistance`, misal `1.0`–`1.5`). |
| **Spawn Transition tidak muncul padahal `useSpawnFadePanel = true`** | Salah satu syarat di baris 476 tidak terpenuhi: `spawnPlayerAfterCutscene` masih `false`, `spawnTargetAfterCutscene` kosong, atau `spawnFadeCanvasGroup` kosong. | Pastikan keempatnya sudah aktif/terisi, dan gunakan `CanvasGroup` berbeda dari `fadeCanvasGroup`. |
| **UI tidak bisa diklik / input terblokir setelah cutscene** | `fadeCanvasGroup` atau `spawnFadeCanvasGroup` memiliki `fadeDuration <= 0` pada fade out atau tertinggal `blocksRaycasts = true`. | Pastikan durasi fade `> 0` (misal `0.5`–`1.0`) dan jangan share `CanvasGroup` yang sama antara fade utama dan spawn fade. |
| **Teks cutscene tidak tampil atau font berubah aneh** | `cutsceneText` kosong atau `CANVAS GLOBAL` dinonaktifkan script lain; untuk bahasa non-Jepang, script memakai `HorrorUIThemeManager.BodyHorrorFont`. | Pastikan `cutsceneText` terisi dan cek apakah key teks terdaftar di `LocalizationManager`. |
