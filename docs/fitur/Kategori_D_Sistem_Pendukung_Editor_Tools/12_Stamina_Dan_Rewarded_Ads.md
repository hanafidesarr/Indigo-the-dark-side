# 12. Sistem Stamina, Manajemen Iklan (IronSource) & Rewarded Ads

## Ringkasan Fungsi

Dokumen ini menjelaskan seluruh sistem **Stamina Pemain** (konsumsi saat berlari, fase kelelahan/pemulihan, tampilan bar & teks HUD) serta integrasinya dengan **Sistem Monetisasi Iklan IronSource** (*Banner*, *Interstitial*, dan *Rewarded Video Ads*) yang memungkinkan pemain menonton iklan untuk meningkatkan kecepatan pemulihan stamina (*Stamina Upgrade*) atau menambah jumlah *Eye Pills*.

Sistem iklan juga dilengkapi **Master Test Mode (`enableAds`)** pada `IronSourceInit` serta dukungan otomatis **`UNITY_EDITOR`**, sehingga developer dapat menguji seluruh alur pemberian reward tanpa harus memuat iklan sungguhan saat pengujian di Editor maupun saat build APK testing.

### Daftar Script Terkait

| Script | Path Relatif | Peran Utama |
| :--- | :--- | :--- |
| `PlayerController.cs` | `Assets/HorrorEyes/HE Project/Scripts/Player/PlayerController.cs` | Mengatur pergerakan pemain (`walkSpeed`, `runSpeed`, `crouchSpeed`), konsumsi stamina saat lari, fase kelelahan (*exhaustion*), pemulihan stamina, serta update `fillAmount` & warna `m_staminaBar`. |
| `StaminaUI.cs` | `Assets/CUSTOM/Script/Ads/StaminaUI.cs` | Menampilkan nilai `m_staminaRecoverySpeed` milik pemain secara real-time di HUD dalam format persen (misal `20%`). |
| `IronSourceInit.cs` | `Assets/CUSTOM/Script/Ads/IronSourceInit.cs` | Singleton `DontDestroyOnLoad` untuk inisialisasi IronSource SDK (`androidAppKey`/`iosAppKey`) sekaligus sakelar global `enableAds` (`AreAdsEnabled`). |
| `RewardedAds.cs` | `Assets/CUSTOM/Script/Ads/RewardedAds.cs` | Mengelola pemutaran iklan *Rewarded Video* dan mengeksekusi efek reward (`RewardType.Stamina` atau `RewardType.EyePills`) berdasarkan `RewardConfig`. |
| `RewardPanelController.cs` | `Assets/CUSTOM/Script/Ads/RewardPanelController.cs` | Mengontrol UI popup penawaran reward (Panel Stamina & Panel Eye Pills), melokalisasi teks deskripsi, dan menghubungkan tombol UI ke `RewardedAds.ShowRewardedAd()`. |
| `BannerAds.cs` | `Assets/CUSTOM/Script/Ads/BannerAds.cs` | Memuat dan menampilkan iklan *Banner* IronSource di bagian atas layar (`TOP`) saat scene aktif dan menghancurkannya saat `OnDestroy()`. |
| `InterstitialAds.cs` | `Assets/CUSTOM/Script/Ads/InterstitialAds.cs` | Memuat dan menampilkan iklan *Interstitial* layar penuh (biasanya dipanggil oleh `GameControll.GameOver()` dan `GameControll.GameWin()`). |

---

## Prasyarat di Scene

Sebelum mengonfigurasi sistem Stamina & Ads, pastikan komponen berikut sudah ada di scene:

1. **Objek `Player`**:
   - Memiliki komponen `CharacterController`, `PlayerController`, dan `AudioSource`.
   - Nilai `runSpeed` **harus lebih besar dari `3.5f`** agar deteksi lari (`characterController.velocity.magnitude > 3.5f`) memicu pengurangan stamina.
2. **Objek `GameManager` (`GameControll`)**:
   - Diperlukan oleh `RewardedAds` untuk memberikan reward `EyePills` (`gameControll.AddEyePills(...)`) dan memanggil `interstitialAds.ShowInterstitial()` saat Game Over / Game Win.
3. **Objek `IronSourceInit` (Scene Awal / MainMenu)**:
   - Dipasang di scene pertama yang dimuat (misalnya `MainMenu` atau `GameStartScene`) karena menggunakan `DontDestroyOnLoad`. Pastikan hanya ada 1 instance aktif (duplikat akan otomatis dihancurkan).
4. **Canvas HUD & Panel Reward**:
   - Elemen `Image` bertipe **Filled** (`RunBar`) untuk bar/cincin stamina.
   - Elemen `GameObject` indikator lari (`RunArrows`, opsional).
   - Elemen `Text` (`STAMINA AMOUNT TEXT`) untuk `StaminaUI`.
   - Tombol lari (`RunButton`) yang memanggil `PlayerController.SetRun()` atau input CrossPlatform `"Run"`.
   - Dua panel popup UI: **Panel Reward Stamina** dan **Panel Reward Eye Pills**, masing-masing memiliki teks deskripsi, tombol konfirmasi tonton iklan, dan tombol tutup (*Close*).
5. **IronSource SDK Plugin & Localization JSON**:
   - Plugin IronSource/LevelPlay terpasang di proyek.
   - Key lokalisasi `"REWARD_STAMINA_DESC"` dan `"REWARD_EYEPILLS_DESC"` tersedia di `Assets/Resources/Localization/id.json`, `en.json`, dan `ja.json`.

---

## Cara Menggunakan (Langkah Step-by-Step di Unity Editor)

### A. Mengatur Stamina & HUD di `PlayerController` dan `StaminaUI`

1. Pilih GameObject **`Player`** di Hierarchy, lalu buka bagian **`PlayerSettings`** dan **`Stamina Settings`** pada komponen `PlayerController` di Inspector.
2. Isi kecepatan gerak: misalnya `walkSpeed = 3`, `runSpeed = 6` (wajib `> 3.5f`), dan `crouchSpeed = 1.5`.
3. Isi parameter stamina awal:
   - `m_stamina = 100`, `m_maxStamina = 100`.
   - `m_staminaConsumptionSpeed = 15` (kecepatan berkurang per detik saat berlari).
   - `m_staminaRecoverySpeed = 20` (kecepatan pulih per detik saat berhenti berlari).
4. Drag komponen `Image` milik bar stamina (misalnya `RunBar` bertipe *Filled — Radial 360* atau *Horizontal*) ke field **`m_staminaBar`**.
   - *Catatan:* Jika dibiarkan kosong, `PlayerController.Awake()` akan otomatis mencari GameObject bernama persis `"RunBar"` dan `"RunArrows"`.
5. Pilih GameObject HUD teks stamina (misalnya `STAMINA AMOUNT TEXT` atau parent-nya), tambahkan komponen **`StaminaUI`**, lalu drag `Player` ke `playerController` dan komponen `Text` ke `staminaText`.

### B. Menginisialisasi IronSource SDK (`IronSourceInit`)

1. Buka scene awal game (misal `MainMenu.unity`).
2. Buat GameObject kosong bernama **`IronSourceManager`** dan tambahkan komponen **`IronSourceInit`**.
3. Isi `androidAppKey` dan `iosAppKey` sesuai App Key dari dashboard IronSource/LevelPlay.
4. Atur checkbox **`enableAds`**:
   - **Centang (`true`)** untuk build rilis/staging yang menampilkan iklan sungguhan.
   - **Hapus centang (`false`)** untuk build APK testing tanpa iklan (Banner & Interstitial dilewati, Rewarded Ads langsung memberi hadiah secara instan).

### C. Mengatur Rewarded Ads & Panel UI (`RewardedAds` + `RewardPanelController`)

1. Di scene gameplay, buat GameObject kosong (misal **`AdsManager`**) lalu tambahkan komponen **`RewardedAds`** dan **`InterstitialAds`** (serta **`BannerAds`** jika ingin banner aktif di scene tersebut).
2. Pada komponen **`RewardedAds`**:
   - Drag objek `Player` ke `playerController`.
   - Drag objek `GameManager` ke `gameControll`.
3. Pada komponen **`GameControll`** (bagian Header `ADS`), drag komponen `InterstitialAds` ke field **`interstitialAds`** agar iklan tampil saat kalah/menang.
4. Tambahkan komponen **`RewardPanelController`** pada Canvas/Controller UI reward:
   - Isi referensi `staminaRewardPanel`, `eyePillsRewardPanel`, `staminaDescriptionText`, dan `eyePillsDescriptionText`.
   - Isi 4 tombol: `openStaminaPanelButton` (tombol badge `^` di HUD), `openEyePillsPanelButton`, `staminaRewardButton` (tombol "Tonton Iklan" di dalam panel stamina), dan `eyePillsRewardButton` (tombol "Tonton Iklan" di dalam panel Eye Pills).
   - Drag objek yang memiliki script `RewardedAds` ke `rewardedAdsScript`.
   - Konfigurasikan struct **`staminaConfig`** (`rewardType = Stamina`, isi `staminaConsumptionReward` dan `staminaRecoveryReward`) dan **`eyePillsConfig`** (`rewardType = EyePills`, isi `amountEyePills`).
5. Untuk tombol **Close / Batal** di dalam masing-masing panel popup, hubungkan event `Button.OnClick()` secara manual di Inspector ke `RewardPanelController.CloseStaminaPanel()` dan `RewardPanelController.CloseEyePillsPanel()`.

---

## Referensi Lengkap Variabel Inspector

### 1. `PlayerController.cs` (Bagian Pergerakan & Stamina Settings)

| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :--- | :--- |
| `walkSpeed` | `float` | `0` | Wajib | Kecepatan berjalan normal pemain. Contoh: `3.0`. |
| `runSpeed` | `float` | `0` | Wajib | Kecepatan berlari pemain. **Wajib `> 3.5f`** agar konsumsi stamina aktif. Contoh: `6.0`. |
| `crouchSpeed` | `float` | `0` | Wajib | Kecepatan saat jongkok (tidak mengonsumsi stamina). Contoh: `1.5`. |
| `m_staminaBar` | `Image` | `null` | Opsional (Auto-find) | Image UI bertipe *Filled* untuk visualisasi stamina (`fillAmount = m_stamina / 100f`). Auto-find objek bernama `"RunBar"` jika kosong. |
| `m_runArrownImage` | `GameObject` | `null` | Opsional (Auto-find) | Ikon/indikator panah saat status lari aktif. Auto-find objek bernama `"RunArrows"` jika kosong. |
| `m_stamina` | `float` | `100` | Wajib | Nilai stamina awal / berjalan pemain. Contoh: `100`. |
| `m_maxStamina` | `float` | `100` | Wajib | Batas maksimum stamina saat pulih. Pertahankan `100` agar sinkron dengan rumus `fillAmount = m_stamina / 100f`. |
| `m_staminaConsumptionSpeed` | `float` | `0` | Wajib | Laju pengurangan stamina per detik saat berlari (`velocity > 3.5f`). Contoh: `18`. |
| `m_staminaRecoverySpeed` | `float` | `0` | Wajib | Laju pemulihan stamina per detik saat tidak berlari; juga nilai yang ditampilkan `StaminaUI` (`{recoverySpeed}%`). Contoh: `20`. |
| `baseStaminaRecoverySpeed` | `float` | `100f` | Opsional | Nilai baseline referensi kecepatan pemulihan stamina di Inspector. Contoh: `100`. |
| `m_unlimitedStamina` | `bool` (`[HideInInspector]`) | `false` | Runtime | Jika `true` (misal dari efek `PicturePaper`), stamina tidak berkurang saat berlari. |
| `m_running` | `bool` (`[HideInInspector]`) | `false` | Runtime | Status apakah pemain sedang dalam mode lari. |

### 2. `StaminaUI.cs`

| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :--- | :--- |
| `playerController` | `PlayerController` | `null` | Wajib | Referensi ke `PlayerController` pemain untuk membaca `m_staminaRecoverySpeed`. |
| `staminaText` | `Text` | `null` | Wajib | Komponen UI `Text` yang akan diperbarui setiap frame menjadi `"{recoverySpeed}%"` (contoh: `20%`). |

### 3. `IronSourceInit.cs`

| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :--- | :--- |
| `enableAds` | `bool` | `true` | Opsional | Master switch iklan (`IronSourceInit.AreAdsEnabled`). Uncheck (`false`) untuk build APK testing tanpa iklan. |
| `androidAppKey` | `string` | `"ISI_APP_KEY_ANDROID_KAMU"` | Wajib (Android) | App Key proyek dari dashboard IronSource / LevelPlay untuk platform Android. |
| `iosAppKey` | `string` | `"ISI_APP_KEY_IOS_KAMU"` | Wajib (iOS) | App Key proyek dari dashboard IronSource / LevelPlay untuk platform iOS. |

### 4. `RewardedAds.cs`

| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :--- | :--- |
| `playerController` | `PlayerController` | `null` | Wajib (untuk Stamina) | Target pemain yang nilai `m_staminaConsumptionSpeed` dan `m_staminaRecoverySpeed`-nya akan di-upgrade. |
| `gameControll` | `GameControll` | `null` | Wajib (untuk EyePills) | Target `GameControll` yang method `AddEyePills(int)`-nya akan dipanggil. |

**Struktur `RewardedAds.RewardConfig` (digunakan di `RewardPanelController`):**

| Nama Field | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :--- | :--- |
| `rewardType` | `RewardedAds.RewardType` | `Stamina` | Wajib | Pilihan enum: `Stamina` atau `EyePills`. |
| `staminaConsumptionReward` | `float` | `0` | Opsional (jika Stamina) | Pengurangan `m_staminaConsumptionSpeed` (dibatasi minimal `0` via `Mathf.Max(0, ...)`). Contoh: `3`. |
| `staminaRecoveryReward` | `float` | `0` | Opsional (jika Stamina) | Penambahan `m_staminaRecoverySpeed` (dibatasi maksimal `100` via `Mathf.Min(100, ...)`). Contoh: `15`. |
| `amountEyePills` | `int` | `0` | Wajib (jika EyePills) | Jumlah Eye Pills yang ditambahkan ke pemain. Contoh: `2`. |

### 5. `RewardPanelController.cs`

| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :--- | :--- |
| `staminaRewardPanel` | `GameObject` | `null` | Wajib | Panel popup UI untuk penawaran upgrade stamina (otomatis dinonaktifkan saat `Start()`). |
| `eyePillsRewardPanel` | `GameObject` | `null` | Wajib | Panel popup UI untuk penawaran bonus Eye Pills (otomatis dinonaktifkan saat `Start()`). |
| `staminaDescriptionText` | `Text` | `null` | Opsional | Teks deskripsi di panel stamina; diisi otomatis dengan `LocalizationManager.Get("REWARD_STAMINA_DESC")`. |
| `eyePillsDescriptionText` | `Text` | `null` | Opsional | Teks deskripsi di panel Eye Pills; diisi otomatis dengan `LocalizationManager.Get("REWARD_EYEPILLS_DESC")`. |
| `staminaRewardButton` | `Button` | `null` | Wajib | Tombol "Tonton Iklan" di dalam panel stamina; memanggil `ShowRewardedAd(staminaConfig)` lalu menutup panel. |
| `eyePillsRewardButton` | `Button` | `null` | Wajib | Tombol "Tonton Iklan" di dalam panel Eye Pills; memanggil `ShowRewardedAd(eyePillsConfig)` lalu menutup panel. |
| `openStaminaPanelButton` | `Button` | `null` | Wajib | Tombol HUD (misal badge `^` di sebelah `RunButton`) untuk membuka panel stamina. |
| `openEyePillsPanelButton` | `Button` | `null` | Wajib | Tombol HUD (misal ikon `+` di dekat counter Eye Pills) untuk membuka panel Eye Pills. |
| `rewardedAdsScript` | `RewardedAds` | `null` | Wajib | Referensi komponen `RewardedAds` yang mengeksekusi iklan & hadiah. |
| `staminaConfig` | `RewardedAds.RewardConfig` | *(default struct)* | Wajib | Konfigurasi reward untuk panel stamina. |
| `eyePillsConfig` | `RewardedAds.RewardConfig` | *(default struct)* | Wajib | Konfigurasi reward untuk panel Eye Pills. |

### 6. `BannerAds.cs` & `InterstitialAds.cs`

- **`BannerAds.cs`**: Tidak memiliki variabel Inspector. Otomatis memuat ukuran `IronSourceBannerSize.BANNER` di posisi `IronSourceBannerPosition.TOP` begitu `IronSourceInit.IsInitialized` bernilai `true` (selama `AreAdsEnabled == true`), dan menghancurkan banner di `OnDestroy()`.
- **`InterstitialAds.cs`**: Tidak memiliki variabel Inspector. Memuat interstitial saat `Start()`. Memiliki flag internal `hasShown` agar iklan hanya tampil satu kali per sesi hingga `ResetInterstitial()` dipanggil.

---

## Contoh Kasus & Contoh Pengisian Nyata

### Kasus 1: Konfigurasi Standar Level Horor (Upgrade Stamina & Bonus Eye Pills)

Skenario: Pemain memiliki stamina awal standar (cepat habis, pulih 20%/detik). Setiap kali menonton iklan Stamina, pemulihan meningkat `+20%` (maks 100%) dan konsumsi berkurang `-2` poin/detik. Setiap kali menonton iklan Eye Pills, pemain mendapat `+3` Eye Pills.

1. **`Player` -> `PlayerController`**:
   - `walkSpeed`: `3.2`
   - `runSpeed`: `6.0`
   - `crouchSpeed`: `1.6`
   - `m_stamina`: `100`
   - `m_maxStamina`: `100`
   - `m_staminaConsumptionSpeed`: `16`
   - `m_staminaRecoverySpeed`: `20`
   - `m_staminaBar`: `RunBar` (Image: *Filled*, *Radial 360*, *Origin: Top*, *Clockwise: true*)
2. **`STAMINA AMOUNT TEXT` -> `StaminaUI`**:
   - `playerController`: `Player`
   - `staminaText`: `STAMINA AMOUNT TEXT (Text)` -> tampil `"20%"` di awal, menjadi `"40%"` setelah 1x tonton iklan.
3. **`RewardPanelController`**:
   - `staminaConfig`:
     - `rewardType`: `Stamina`
     - `staminaConsumptionReward`: `2`
     - `staminaRecoveryReward`: `20`
     - `amountEyePills`: `0`
   - `eyePillsConfig`:
     - `rewardType`: `EyePills`
     - `staminaConsumptionReward`: `0`
     - `staminaRecoveryReward`: `0`
     - `amountEyePills`: `3`

### Kasus 2: Build APK QA / Testing Tanpa Iklan

1. Buka `MainMenu.unity`, pilih objek `IronSourceManager` (`IronSourceInit`).
2. **Hapus centang `enableAds`** (`false`).
3. Hasil saat APK dijalankan:
   - SDK IronSource tidak melakukan inisialisasi jaringan.
   - `BannerAds` dan `InterstitialAds` tidak tampil sama sekali.
   - Saat tester menekan tombol reward di `RewardPanelController`, `RewardedAds` mencetak log `"[Test Mode] Ads Disabled di Inspector"` dan langsung menjalankan `SimulateReward()` sehingga tester tetap bisa menguji upgrade stamina & tambahan Eye Pills.

---

## Troubleshooting Umum

| Gejala / Masalah | Penyebab | Solusi |
| :--- | :--- | :--- |
| **Stamina tidak pernah berkurang saat tombol Run ditekan** | `runSpeed` bernilai `<= 3.5f`, atau pemain sedang `crouch = true`, atau `m_unlimitedStamina == true`. | Pastikan `runSpeed` pada `PlayerController` diisi lebih besar dari `3.5` (disarankan `5.5` – `6.5`) dan pemain berdiri (tidak jongkok). |
| **Pemain tidak bisa lari lagi meskipun bar stamina sudah hampir penuh** | Mekanisme *exhaustion* (`m_staminaRecovery = true`) aktif saat stamina menyentuh `<= 0` (bar berubah merah). Pemain baru bisa berlari lagi setelah `m_stamina >= m_maxStamina` (bar berubah hijau). | Ini perilaku bawaan. Pastikan `m_staminaRecoverySpeed > 0` agar bar bisa pulih hingga `m_maxStamina`. |
| **Bar stamina terlihat penuh padahal belum selesai pulih, atau tidak pernah penuh** | `m_staminaBar.fillAmount` dihitung dengan rumus `m_stamina / 100f` (pembagi `100f` di-hardcode). | Selalu atur `m_maxStamina = 100` dan `m_stamina = 100`. |
| **NullReferenceException di `RewardPanelController.Start()`** | Salah satu dari 6 referensi wajib (`staminaRewardPanel`, `eyePillsRewardPanel`, atau 4 tombol `Button`) belum di-assign di Inspector. | Isi seluruh slot panel dan tombol di Inspector `RewardPanelController` karena `Start()` langsung memanggil `.SetActive(false)` dan `.onClick.AddListener(...)` tanpa pengecekan null. |
| **Reward langsung masuk tanpa iklan saat testing di Unity Editor** | Di `RewardedAds.ShowRewardedAd()`, blok `#if UNITY_EDITOR` memang memanggil `SimulateReward()` secara langsung. | Perilaku normal untuk mempercepat testing di Editor. Untuk menguji iklan sungguhan, lakukan build ke perangkat Android/iOS dengan `enableAds = true`. |
| **Iklan Interstitial hanya muncul sekali saat kalah/menang pertama, lalu tidak muncul lagi di scene yang sama** | `InterstitialAds` menggunakan flag `hasShown = true` setelah iklan tampil. | Panggil `interstitialAds.ResetInterstitial()` jika ingin mengizinkan penayangan ulang tanpa memuat ulang scene. |
| **Teks deskripsi panel reward menampilkan `"REWARD_STAMINA_DESC"` mentah** | Key tidak ditemukan di file JSON lokalisasi aktif maupun fallback `en.json`. | Tambahkan key `"REWARD_STAMINA_DESC"` dan `"REWARD_EYEPILLS_DESC"` di `Assets/Resources/Localization/en.json`, `id.json`, dan `ja.json`. |
