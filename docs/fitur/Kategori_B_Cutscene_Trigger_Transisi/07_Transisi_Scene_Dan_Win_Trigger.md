# 07 — Transisi Area (Scene Transition Trigger) & Win Trigger

## 1. Judul & Ringkasan Fungsi

Dokumen ini membahas dua script pemicu perpindahan/akhir permainan:

### Daftar Script Terkait
1. **`SceneTransitionTrigger.cs`** — `Assets/CUSTOM/Script/Trigger/SceneTransitionTrigger.cs`
   - Pemicu transisi sinematik & **teleportasi player antar lokasi dalam satu scene** (bukan `SceneManager.LoadScene`). Saat disentuh player, script memutar audio trigger, menyalakan & menggerakkan lampu mendekat (*approaching light*, misalnya lampu lokomotif kereta) dengan kurva intensitas, menampilkan pesan *pre-trigger*, mengunci player, melakukan fade ke layar hitam, menyembunyikan objek kucing (`catObject`), mengetik pesan pertama, memindahkan posisi & rotasi player ke `targetPosition`, melakukan fade kembali terang, mengetik pesan kedua, lalu membuka kontrol player kembali.
2. **`GameEndTrigger.cs`** — `Assets/HorrorEyes/HE Project/Scripts/General/GameEndTrigger.cs`
   - Pemicu zona kemenangan (*exit/escape zone*). Ketika player memasuki collider trigger ini, script mengecek ke `GameControll` apakah jumlah gambar/kertas yang dikumpulkan (`m_currenPicturestCount`) sudah sama dengan target (`m_needPicturesCount`). Jika lengkap → memanggil `GameWin()`; jika belum → menampilkan tip `"TIP_FIND_PAPERS"` (`ShowTip(-1, 3)`).

---

## 2. Prasyarat di Scene

### Untuk `SceneTransitionTrigger`
- **Collider Trigger**: GameObject ini wajib memiliki `Collider` dengan **`Is Trigger = true`**.
- **Player**:
  - Memiliki Tag **`Player`**.
  - Memiliki komponen `PlayerController` (dengan `m_runArrownImage` terisi di Inspector `PlayerController` karena diakses langsung tanpa null-check!).
- **Objek Wajib Terisi (Tanpa Null-Check di Kode)**:
  - `playerController`, `player`, `targetPosition`, `fadeCanvasGroup`, `transitionText`, dan **`cameraLight`** **WAJIB diisi** di Inspector! *(Jika kosong, script akan melempar `NullReferenceException` di `Start()` atau saat `Transition()` berjalan).*
- **UI Canvas**: `fadeCanvasGroup` dan `transitionText`. Jika berada dalam root yang namanya mengandung `"CANVAS GLOBAL"`, root akan otomatis diaktifkan saat transisi dan dinonaktifkan saat selesai.
- **Audio & Lampu** *(opsional, aman jika `null`)*: `triggerAudio`, `triggerLight`, `locomotivePointLight`, `catObject`.

### Untuk `GameEndTrigger`
- **GameControll**: Harus ada 1 instance aktif `GameControll` di scene dengan:
  - `m_needPicturesCount` terisi (target jumlah kertas/gambar).
  - `gameControllPanel` dan `gameWinPanel` terhubung.
  - `player` terdeteksi dan `m_TipText` (atau `UnifiedSubtitleUI`) tersedia untuk menampilkan peringatan jika kertas belum lengkap.
- **Collider Trigger**: GameObject exit memiliki `Collider` dengan **`Is Trigger = true`**.
- **Player**: Memiliki Tag **`Player`** dan Collider + CharacterController/Rigidbody.

---

## 3. Cara Menggunakan (Step-by-Step di Unity Editor)

### A. Menyiapkan `SceneTransitionTrigger`
1. Buat GameObject baru di area pemicu (misalnya `Trigger_TransisiKereta`), tambahkan `BoxCollider` dan centang **`Is Trigger = true`**.
2. Tambahkan komponen **`SceneTransitionTrigger`**.
3. Buat Empty GameObject di lokasi tujuan (misalnya `Target_SpawnRuangBaru`) dan arahkan sumbu biru (**Z / Forward**) ke arah hadap player yang diinginkan setelah teleport.
4. Isi semua field wajib di Inspector:
   - **PLAYER**: drag `Player` (komponen `PlayerController`) ke `playerController`, Transform `Player` ke `player`, dan `Target_SpawnRuangBaru` ke `targetPosition`.
   - **UI TRANSITION**: drag `CanvasGroup` panel hitam ke `fadeCanvasGroup` dan UI `Text` ke `transitionText`.
   - **OBJECT CONTROL**: drag lampu kamera ke `cameraLight` *(wajib diisi!)*; drag objek kucing ke `catObject` jika ada.
5. Konfigurasi efek lampu mendekat & audio (opsional):
   - Drag `AudioSource` (suara klakson/kereta mendekat) ke `triggerAudio`.
   - Centang `useTriggerLight`, drag `Light` ke `triggerLight`, atur `triggerLightStartIntensity`, `triggerLightEndIntensity`, `triggerLightDuration`, `moveTriggerLight`, dan `triggerLightStopDistance`.
   - Drag Point Light kereta ke `locomotivePointLight` jika dipakai.
6. Atur timing (`preFadeDelay`, `triggerDelay`, `fadeDuration`, `blackScreenDuration`, `afterTeleportTextDuration`, `typingSpeed`) dan isi 3 pesan (`preTriggerMessage`, `firstMessage`, `secondMessage`).

### B. Menyiapkan `GameEndTrigger`
1. Letakkan GameObject zona keluar (misalnya `Trigger_ExitWin`) di pintu keluar/gerbang akhir level.
2. Tambahkan `BoxCollider` (atau collider lain) dan centang **`Is Trigger = true`**.
3. Tambahkan komponen **`GameEndTrigger`** (tidak ada variabel Inspector yang perlu diisi).
4. Pastikan di objek **`GameControll`** nilai `m_needPicturesCount` sesuai dengan jumlah gambar/kertas yang harus dikumpulkan di level tersebut, dan `gameWinPanel` sudah terpasang.

---

## 4. Referensi Lengkap Variabel Inspector

### A. `SceneTransitionTrigger`

#### Header: `PLAYER`, `UI TRANSITION`, `OBJECT CONTROL`
| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :--- | :--- |
| `playerController` | `PlayerController` | `null` | **Wajib** | Mengunci kontrol (`locked`), mematikan lari (`m_running = false`), dan menyembunyikan `m_runArrownImage` selama transisi. |
| `player` | `Transform` | `null` | **Wajib** | Transform player yang posisi dan rotasinya dipindahkan ke `targetPosition` saat layar hitam. |
| `targetPosition` | `Transform` | `null` | **Wajib** | Titik tujuan posisi & arah hadap (`position` & `rotation`) player pasca-teleport. Contoh: `Spawn_Area2`. |
| `fadeCanvasGroup` | `CanvasGroup` | `null` | **Wajib** | `CanvasGroup` layar hitam untuk Fade In (`0 → 1`) dan Fade Out (`1 → 0`). Otomatis dinonaktifkan di `Start()` dan di akhir transisi. |
| `transitionText` | `UnityEngine.UI.Text` | `null` | **Wajib** | UI `Text` untuk menampilkan `preTriggerMessage`, `firstMessage`, dan `secondMessage` (terintegrasi `LocalizationManager`). |
| `cameraLight` | `GameObject` | `null` | **Wajib** *(tanpa null-check di `Start()`)* | Objek lampu kamera yang otomatis dimatikan di `Start()` dan diaktifkan (`SetActive(true)`) saat `Transition()` dimulai. |
| `catObject` | `GameObject` | `null` | Opsional | Objek kucing yang dinonaktifkan (`SetActive(false)`) setelah layar sepenuhnya hitam. |

#### Header: `Trigger Settings` & `Fade & Delay Settings`
| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :--- | :--- |
| `triggerDelay` | `float` | `5f` | Opsional | Waktu tunggu (detik) setelah `preTriggerMessage` hilang sebelum `Transition()` (lock player + fade hitam) dimulai. Cocok diselaraskan dengan `triggerLightDuration`. |
| `fadeDuration` | `float` | `1f` | Opsional | Durasi (detik) proses Fade ke hitam maupun Fade kembali terang. |
| `blackScreenDuration` | `float` | `1.5f` | Opsional | Durasi (detik) layar tetap hitam setelah `firstMessage` selesai diketik sebelum player di-teleport. |
| `afterTeleportTextDuration` | `float` | `2f` | Opsional | Durasi (detik) `secondMessage` tetap tampil setelah selesai diketik, sebelum kontrol player dibuka kembali. |
| `typingSpeed` | `float` | `0.05f` | Opsional | Jeda (detik) antar karakter untuk efek ketik pada `firstMessage` dan `secondMessage`. |
| `preFadeDelay` | `float` | `0.5f` | Opsional | Lama (detik) `preTriggerMessage` ditampilkan sebelum disembunyikan dan masuk ke `triggerDelay`. |

#### Header: `Trigger Audio`
| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :--- | :--- |
| `triggerAudio` | `AudioSource` | `null` | Opsional | AudioSource yang dinonaktifkan saat `Start()` lalu langsung diaktifkan & diputar saat player menyentuh trigger. Contoh: `SFX_KeretaMendekat`. |

#### Header: `Trigger Light`, `Trigger Light Movement`, `Locomotive Light`
| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :--- | :--- |
| `useTriggerLight` | `bool` | `true` | Opsional | Mengaktifkan animasi lampu mendekat (*approaching light*) saat trigger disentuh. |
| `triggerLight` | `Light` | `null` | Opsional *(Wajib jika `useTriggerLight = true`)* | Lampu yang menyala, intensitasnya naik, dan bergerak mendekati player. Otomatis mati di `Start()` dan setelah teleport. |
| `triggerLightStartIntensity` | `float` | `0.05f` | Opsional | Intensitas awal `triggerLight` sebelum membesar. |
| `triggerLightEndIntensity` | `float` | `12f` | Opsional | Intensitas maksimum `triggerLight` di akhir animasi. |
| `triggerLightDuration` | `float` | `4f` | Opsional | Durasi (detik) pergerakan dan peningkatan intensitas `triggerLight`. |
| `triggerLightIntensityCurve` | `AnimationCurve` | `EaseInOut(0,0,1,1)` | Opsional | Kurva interpolasi pergerakan posisi dan perubahan intensitas `triggerLight`. |
| `moveTriggerLight` | `bool` | `true` | Opsional | Jika `true`, posisi `triggerLight` bergerak mendekati posisi player; jika `false`, lampu diam dan hanya intensitasnya yang naik. |
| `triggerLightStopDistance` | `float` | `1f` | Opsional | Jarak berhenti (meter) antara posisi akhir `triggerLight` dan posisi player. |
| `locomotivePointLight` | `Light` | `null` | Opsional | Point Light tambahan (lampu kereta) yang otomatis menyala bersamaan dengan `triggerLight` dan mati setelah teleport. |

#### Header: `Messages`
| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :--- | :--- |
| `preTriggerMessage` | `string` (`TextArea`) | `"Aku mendekati sesuatu..."` | Opsional | Pesan instan (tanpa typing) yang tampil tepat saat trigger tersentuh selama `preFadeDelay`. Kosongkan jika tidak perlu. |
| `firstMessage` | `string` (`TextArea`) | `"Beberapa jam kemudian..."` | Opsional | Pesan yang diketik (`TypeText`) ketika layar sudah hitam penuh sebelum teleport. |
| `secondMessage` | `string` (`TextArea`) | `"Aku terkejut! Dimana aku sekarang...?"` | Opsional | Pesan yang diketik (`TypeText`) setelah teleport dan layar kembali terang. |

---

### B. `GameEndTrigger`

| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :--- | :--- |
| *(Tidak ada variabel Inspector)* | — | — | — | Script mencari `GameControll` secara otomatis lewat `FindObjectOfType<GameControll>()` pada `Awake()`. |

---

## 5. Contoh Kasus & Contoh Pengisian Nyata

### Kasus 1: Transisi Terowongan Kereta Menuju Area Perkampungan
**Skenario**: Player berjalan menyusuri rel gelap, menyentuh trigger, lalu suara klakson kereta terdengar dan cahaya lampu lokomotif meluncur kencang mendekat hingga menyilaukan. Layar berubah hitam, kucing pendamping menghilang, dan player terbangun di lokasi baru.

**Pengisian di `SceneTransitionTrigger` (`Trigger_RelKereta`)**:
- `playerController`: `Player`
- `player`: `Player`
- `targetPosition`: `SpawnPoint_KampungMalam`
- `fadeCanvasGroup`: `CANVAS GLOBAL/TransitionFadePanel`
- `transitionText`: `CANVAS GLOBAL/TransitionFadePanel/TransitionText`
- `cameraLight`: `Player/Main Camera/Flashlight_Transition`
- `catObject`: `NPC_KucingHitam`
- `triggerDelay`: `3.5`
- `fadeDuration`: `1.0`, `blackScreenDuration`: `2.0`, `afterTeleportTextDuration`: `2.5`, `typingSpeed`: `0.045`, `preFadeDelay`: `1.2`
- `triggerAudio`: `Audio_KlaksonKereta`
- `useTriggerLight`: `true`, `triggerLight`: `SpotLight_Lokomotif`, `triggerLightStartIntensity`: `0.1`, `triggerLightEndIntensity`: `15`, `triggerLightDuration`: `4.0`, `moveTriggerLight`: `true`, `triggerLightStopDistance`: `1.5`
- `locomotivePointLight`: `PointLight_Lokomotif`
- `preTriggerMessage`: `"Cahaya apa itu di depan?!"`
- `firstMessage`: `"Beberapa jam kemudian..."`
- `secondMessage`: `"Aku masih hidup... tapi di mana ini?"`

*(Bila dipadukan dengan `CutsceneAutoStart` di `SpawnPoint_KampungMalam`, drag `CANVAS GLOBAL/TransitionFadePanel` ke `CutsceneAutoStart.transitionFadeCanvas`.)*

### Kasus 2: Pintu Keluar Kemenangan Level (Kumpulkan 6 Kertas)
**Skenario**: Player harus mengumpulkan 6 kertas/gambar sebelum dapat keluar dari gerbang utama.

1. Di objek `GameControll`:
   - `m_needPicturesCount`: `6`
   - `gameWinPanel`: `Canvas_UI/WinPanel`
   - `gameControllPanel`: `Canvas_UI/HUD_Gameplay`
2. Di objek `Trigger_GerbangKeluar`:
   - `BoxCollider`: `Is Trigger = true`, Size `(4, 3, 2)`
   - Komponen: `GameEndTrigger`
3. **Alur Runtime**:
   - Player masuk dengan `m_currenPicturestCount = 4` → muncul subtitle/tip `"TIP_FIND_PAPERS"` selama `m_TipShowTime`.
   - Player masuk dengan `m_currenPicturestCount = 6` → `GameWin()` menutup HUD, membuka `gameWinPanel`, mengunci player, mematikan semua musuh, dan memanggil `interstitialAds.ShowInterstitial()` (jika tersedia).

---

## 6. Troubleshooting Umum

| Masalah | Penyebab Umum | Solusi |
| :--- | :--- | :--- |
| **`NullReferenceException` langsung saat Play pada `SceneTransitionTrigger.Start()`** | Field `cameraLight` dibiarkan kosong (`null`). Baris 265 memanggil `cameraLight.SetActive(false)` tanpa cek null. | Isi `cameraLight` dengan objek lampu kamera (atau buat Empty GameObject dummy jika memang tidak menggunakan lampu kamera). |
| **`NullReferenceException` saat player menyentuh `SceneTransitionTrigger`** | Salah satu dari `playerController`, `playerController.m_runArrownImage`, `player`, `targetPosition`, `fadeCanvasGroup`, atau `transitionText` masih kosong (`null`). | Pastikan seluruh field wajib tersebut sudah di-assign di Inspector `SceneTransitionTrigger` dan `PlayerController`. |
| **Player sempat bergerak menjauh sebelum layar menjadi hitam** | `playerController.locked = true` baru dijalankan di dalam `Transition()`, yaitu **setelah** `preFadeDelay + triggerDelay` selesai. | Ini perilaku desain agar player bisa melihat cahaya mendekat; jika ingin player lebih cepat terkunci, kecilkan `triggerDelay` (misal `1.0`–`2.0`). |
| **Lampu `triggerLight` tidak terlihat bergerak menuju player** | `useTriggerLight` atau `moveTriggerLight` nonaktif, atau posisi awal `triggerLight` sudah tepat di posisi player. | Pastikan keduanya `true`, dan letakkan `triggerLight` agak jauh di depan trigger (misal 20–40 meter). |
| **`GameEndTrigger` tidak memicu `GameWin()` meski semua kertas sudah diambil** | 1. Tag Player bukan `"Player"`.<br>2. Collider tidak dicentang `Is Trigger`.<br>3. `m_currenPicturestCount` melebihi atau kurang dari `m_needPicturesCount` (pengecekan memakai `==`, bukan `>=`). | Pastikan Tag Player adalah `"Player"`, `Is Trigger = true`, dan jumlah kertas yang di-spawn sesuai dengan `m_needPicturesCount` di `GameControll`. |
| **Peringatan kertas kurang tidak muncul saat masuk `GameEndTrigger`** | `m_TipText` di `GameControll` kosong dan `UnifiedSubtitleUI` tidak ada di scene, atau `m_TipShowTime = 0`. | Pastikan `UnifiedSubtitleUI` aktif di scene atau hubungkan `m_TipText` serta isi `m_TipShowTime` (misal `3f`) di `GameControll`. |
