# 11. Efek Cahaya, Cuaca & Lingkungan (Lighting, Nature, Clock & Ambient NPC)

## 1. Judul & Ringkasan Fungsi

Modul **Efek Cahaya & Lingkungan** menghimpun skrip atmosfer dan *polish* dunia permainan: kedipan api obor/unggun, lentera minyak realistis, *billboard* vegetasi 2D, goyangan rumput tertiup angin, sistem hujan tipis mengikuti kamera yang hemat RAM mobile, status skrip kabut hutan lama (*stub* nonaktif), jam dinding berjalan mundur bernuansa mistis, serta pergerakan NPC/hewan acak di atas NavMesh.

### Daftar Script Terkait

| No | Nama File | Nama Class | Path | Fungsi Utama |
| :-: | :--- | :--- | :--- | :--- |
| 1 | `FireLightFlicker.cs` | `FireLightFlicker` | `Assets/CUSTOM/Script/FireLightFlicker.cs` | Membuat intensitas `Light` berkedip alami menggunakan *Perlin Noise* (cocok untuk api unggun, obor, lilin). |
| 2 | `LanternFlicker.cs` | `LanternFlicker` | `Assets/CUSTOM/Script/LanternFlicker.cs` | Kedipan lentera minyak 2-lapis (gelombang angin lambat + kedipan sumbu halus), modulasi radius cahaya ±3%, dan opsi pergeseran warna api hangat. |
| 3 | `BillboardFaceCamera.cs` | `BillboardFaceCamera` | `Assets/CUSTOM/Script/BillboardFaceCamera.cs` | Memutar objek agar selalu menghadap kamera pada sumbu Y saja (tetap tegak lurus). Aktif di Edit Mode & Play Mode (`[ExecuteAlways]`). |
| 4 | `GrassWindSway.cs` | `GrassWindSway` | `Assets/CUSTOM/Script/Nature/GrassWindSway.cs` | Menggoyangkan rumput/semak tertiup angin dengan *Distance Culling* otomatis dan auto-disable di Android/iOS demi 60 FPS. |
| 5 | `RainFollowPlayer.cs` | `RainFollowPlayer` | `Assets/CUSTOM/Script/Nature/RainFollowPlayer.cs` | Mengatur emitor hujan tipis hemat memori (maks 65 partikel) dan memposisikannya mengikuti atas & depan arah pandang kamera pemain. |
| 6 | `ForestAreaFogZone.cs` | `ForestAreaFogZone` | `Assets/CUSTOM/Script/Nature/ForestAreaFogZone.cs` | **Status: Stub Nonaktif (Deprecated)**. Otomatis mematikan `RenderSettings.fog`, menghapus objek kabut lama, lalu menghancurkan dirinya sendiri saat `Awake()`. |
| 7 | `PlayerFollowFog.cs` | `PlayerFollowFog` | `Assets/CUSTOM/Script/Nature/PlayerFollowFog.cs` | **Status: Stub Nonaktif (Deprecated)**. Otomatis mematikan `RenderSettings.fog` lalu menghancurkan dirinya sendiri saat `Awake()`. |
| 8 | `ReverseManualClock.cs` | `ReverseManualClock` | `Assets/CUSTOM/Script/Clock/ReverseManualClock.cs` | Menggerakkan jarum jam, menit, dan detik pada sumbu Z lokal dengan dukungan waktu berjalan mundur (*reverse*) atau maju, mulai dari jam kustom. |
| 9 | `RandomWalker.cs` | `RandomWalker` | `Assets/CUSTOM/Script/RandomWalker.cs` | Menggerakkan NPC/makhluk latar berjalan acak di dalam radius tertentu di atas NavMesh dengan jeda diam dan sinkronisasi animasi `"Walk"`. |

---

## 2. Prasyarat di Scene

Sesuaikan prasyarat berdasarkan komponen yang ingin digunakan:

1. **Cahaya (`FireLightFlicker` & `LanternFlicker`)**:
   - GameObject memiliki komponen **`Light`** (Point Light / Spot Light; `FireLightFlicker` otomatis menambahkannya via `[RequireComponent(typeof(Light))]`).
2. **Billboard & Vegetasi (`BillboardFaceCamera` & `GrassWindSway`)**:
   - Terdapat kamera aktif di scene (disarankan bertag **`MainCamera`**).
   - Untuk `GrassWindSway`, pivot mesh rumput sebaiknya berada di pangkal bawah agar goyangan tidak membuat akar rumput melayang.
3. **Hujan (`RainFollowPlayer`)**:
   - Objek memiliki komponen **`ParticleSystem`** (otomatis dikonfigurasi ulang oleh skrip saat `Awake()` dan `OnEnable()`).
   - Terdapat `PlayerController` atau `Camera.main` di scene agar emitor otomatis menemukan target.
   - Pastikan `ParticleSystem` dalam keadaan **Playing** (centang *Play On Awake* atau panggil `rainParticleSystem.Play()` lewat skrip cuaca), karena `LateUpdate()` tidak memindahkan posisi saat partikel tidak sedang bermain.
4. **Jam Dinding (`ReverseManualClock`)**:
   - Model jam memiliki 3 child Transform terpisah untuk jarum jam (`hourHand`), menit (`minuteHand`), dan detik (`secondHand`) dengan pivot tepat di poros tengah jam.
5. **NPC Berjalan Acak (`RandomWalker`)**:
   - Area lantai sudah memiliki **NavMesh** yang di-bake pada area default (*Walkable* / area mask `1`).
   - GameObject memiliki **`NavMeshAgent`** dan **`Animator`** dengan parameter **Bool bernama `"Walk"`**.

---

## 3. Cara Menggunakan (Langkah Step-by-Step di Unity Editor)

### A. Memasang Kedipan Api & Lentera (`FireLightFlicker` / `LanternFlicker`)

1. **Untuk Api Unggun / Obor Sederhana (`FireLightFlicker`)**:
   - Pilih objek `Point Light` milik api unggun/obor.
   - Klik **Add Component** > **`FireLightFlicker`**.
   - Atur `minIntensity` (misal `1.2`), `maxIntensity` (`2.8`), dan `flickerSpeed` (`7.0`).
2. **Untuk Lentera Minyak Realistis (`LanternFlicker`)**:
   - Pilih objek lentera atau objek `Light`-nya, lalu tambahkan **`LanternFlicker`**.
   - Drag komponen `Light` ke `lanternLight` (atau biarkan kosong jika skrip berada di objek yang sama dengan `Light`).
   - Atur `minIntensity` (`3.0`), `maxIntensity` (`4.0`), `flickerSpeed` (`3.5`).
   - Centang `enableWarmColorShift = true` jika ingin warna cahaya ikut berubah hangat antara `coolFlameColor` dan `warmFlameColor`.

### B. Memasang Billboard Pohon/Sprite (`BillboardFaceCamera`)

1. Pilih GameObject Quad/Sprite pohon atau objek 2D yang harus selalu menghadap kamera.
2. Klik **Add Component** > **`BillboardFaceCamera`**.
3. Tidak ada variabel Inspector yang perlu diatur. Perubahan arah hadap langsung terlihat di Edit Mode maupun Play Mode.

### C. Memasang Goyangan Rumput (`GrassWindSway`)

1. Pilih prefab atau GameObject rumput/semak.
2. Klik **Add Component** > **`GrassWindSway`** (maksimal 1 komponen per objek karena `[DisallowMultipleComponent]`).
3. Atur `swaySpeed` (`1.8`), `maxSwayAngle` (`3.5`), `sideSwayStrength` (`1.2`), dan jarak aktif `maxDistance` (`14`).
4. *Catatan*: Saat build target adalah **Android atau iOS**, komponen ini otomatis menonaktifkan dirinya saat `Start()` untuk menjaga performa CPU 60 FPS.

### D. Memasang Sistem Hujan Mengikuti Pemain (`RainFollowPlayer`)

1. Buat GameObject baru dengan komponen **`ParticleSystem`** (misal: `Weather_RainSystem`).
2. Tambahkan komponen **`RainFollowPlayer`** pada objek yang sama.
3. Isi Inspector:
   - `playerTransform` & `playerCamera`: Boleh dibiarkan kosong (skrip otomatis mencari `PlayerController` dan child `Camera`-nya, atau fallback ke `Camera.main`).
   - `rainParticleSystem`: Boleh dikosongkan (otomatis mengambil `GetComponent<ParticleSystem>()`).
   - `rainMaterial`: Assign material partikel hujan kustom, atau biarkan kosong agar skrip otomatis membuat material aman (`Mobile/Particles/Alpha Blended`).
   - Atur `heightAbovePlayer` (`8`), `forwardOffset` (`2`), dan `fallSpeed` (`26`).
4. Pastikan `ParticleSystem` diaktifkan (`Play()`) saat hujan turun.

### E. Mengenai Sistem Kabut Lama (`ForestAreaFogZone` & `PlayerFollowFog`)

> **PERINGATAN PENTING (Hasil Audit Source Code)**:
> Baik `ForestAreaFogZone` maupun `PlayerFollowFog` saat ini **sengaja dinonaktifkan permanen (berbentuk Stub)** di dalam kode. Saat scene dimulai (`Awake()`), kedua skrip ini langsung menjalankan:
> - `RenderSettings.fog = false;` dan `RenderSettings.fogDensity = 0f;`
> - Khusus `ForestAreaFogZone`: langsung menghancurkan objek kabut bernama `Environment_ForestGroundMist`, `Sistem_Kabut_Hutan_Karthulia`, `Zone_ForestAreaFog`, `Kabut_Basecamp_Dan_Tenda`, `Kabut_Jalur_Hutan_Badai`, `Kabut_Lembah_Tebing_Jurang`, dan `Kabut_Mengikuti_Player`.
> - Keduanya lalu langsung menjalankan **`Destroy(gameObject)`**!
>
> **Jangan gunakan kedua skrip ini untuk membuat kabut baru.** Keduanya dipertahankan hanya agar referensi di scene/skrip lama tidak menyebabkan *Missing Script* atau *compile error*. Jika Anda ingin mengatur kabut standar Unity, pastikan tidak ada GameObject berskrip `ForestAreaFogZone` atau `PlayerFollowFog` di dalam scene karena akan otomatis mematikan `RenderSettings.fog`.

### F. Memasang Jam Dinding Berjalan Mundur (`ReverseManualClock`)

1. Tempatkan model jam dinding di scene yang memiliki 3 child jarum (`HourHand`, `MinuteHand`, `SecondHand`).
2. Pada parent jam dinding, tambahkan komponen **`ReverseManualClock`**.
3. Drag masing-masing Transform jarum ke `hourHand`, `minuteHand`, dan `secondHand`.
4. Atur waktu awal (`startHour`, `startMinute`, `startSecond`) — misal `03:00:00`.
5. Centang `reverseTime = true` agar jarum berputar mundur (atau `false` untuk normal).

### G. Memasang NPC / Hewan Berjalan Acak (`RandomWalker`)

1. Tempatkan model NPC/hewan (misal ayam kampung, warga, sosok latar) di atas permukaan NavMesh.
2. Tambahkan komponen **`NavMeshAgent`**, **`Animator`** (yang memiliki parameter Bool **`"Walk"`**), dan **`RandomWalker`**.
3. Atur `walkRadius` (misal `10` meter) dan `waitTime` (misal `2` detik).
4. Tekan **Play**: NPC akan otomatis memilih titik acak di NavMesh, berjalan dengan animasi `Walk = true`, berhenti `waitTime` detik dengan `Walk = false`, lalu memilih titik baru.

---

## 4. Referensi Lengkap Variabel Inspector

### 4.1. `FireLightFlicker` (`FireLightFlicker.cs`)

| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :---: | :--- |
| `minIntensity` | `float` | `1.2f` | Opsional | Intensitas terendah cahaya saat berkedip redup. Contoh: `1.0`. |
| `maxIntensity` | `float` | `2.8f` | Opsional | Intensitas tertinggi cahaya saat api menyala terang. Contoh: `3.0`. |
| `flickerSpeed` | `float` | `7.0f` | Opsional | Kecepatan sampling *Perlin Noise* (makin tinggi, kedipan api makin cepat/gelisah). Contoh: `6.5`. |

### 4.2. `LanternFlicker` (`LanternFlicker.cs`)

| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :---: | :--- |
| `lanternLight` | `Light` | `null` | Opsional | Komponen `Light` target. Jika dikosongkan, otomatis mengambil `GetComponent<Light>()` saat `Awake()`. |
| `minIntensity` | `float` | `3.0f` | Opsional | Intensitas minimum cahaya lentera. Contoh: `2.5`. |
| `maxIntensity` | `float` | `4.0f` | Opsional | Intensitas maksimum cahaya lentera. Contoh: `4.2`. |
| `flickerSpeed` | `float` | `3.5f` | Opsional | Kecepatan kedipan sumbu & angin (dibatasi minimal `0.25f` di runtime). Contoh: `3.0`. |
| `enableWarmColorShift` | `bool` | `false` | Opsional | Jika `true`, warna `lanternLight` ikut di-`Lerp` antara `coolFlameColor` dan `warmFlameColor` mengikuti ritme kedipan. Contoh: `true` (untuk lentera minyak). |
| `coolFlameColor` | `Color` | `(1.0, 0.56, 0.18, 1)` | Opsional | Warna api saat intensitas sedang rendah (oranye tua hangat). Aktif jika `enableWarmColorShift = true`. |
| `warmFlameColor` | `Color` | `(1.0, 0.72, 0.32, 1)` | Opsional | Warna api saat intensitas sedang tinggi (kuning keemasan hangat). Aktif jika `enableWarmColorShift = true`. |

### 4.3. `BillboardFaceCamera` (`BillboardFaceCamera.cs`)

Script `BillboardFaceCamera` **tidak memiliki variabel Inspector publik**. Komponen bekerja otomatis mencari `Camera.main` (atau kamera aktif pertama di `Camera.allCameras`) dan memutar objek di sumbu Y saja.

### 4.4. `GrassWindSway` (`GrassWindSway.cs`)

| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :---: | :--- |
| `swaySpeed` | `float` | `1.8f` | Opsional | Kecepatan gelombang sinus goyangan angin. Contoh: `2.2` (angin agak kencang). |
| `maxSwayAngle` | `float` | `3.5f` | Opsional | Sudut kemiringan maksimal sumbu X/pitch (dalam derajat). Contoh: `4.0`. |
| `sideSwayStrength` | `float` | `1.2f` | Opsional | Sudut goyangan samping sumbu Z/roll (dalam derajat, bergerak pada frekuensi `0.7x`). Contoh: `1.5`. |
| `maxDistance` | `float` | `14f` | Opsional | Jarak maksimal (meter) dari `Camera.main` agar perhitungan rotasi dijalankan (*Distance Culling*). Contoh: `16`. |

### 4.5. `RainFollowPlayer` (`RainFollowPlayer.cs`)

| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :---: | :--- |
| `playerTransform` | `Transform` | `null` | Opsional | Transform player. Otomatis dicari via `FindFirstObjectByType<PlayerController>()` atau `Camera.main` jika kosong. |
| `playerCamera` | `Camera` | `null` | Opsional | Kamera player sebagai acuan posisi & arah pandang horizontal. Otomatis ditemukan jika kosong. |
| `rainParticleSystem` | `ParticleSystem` | `null` | Opsional | Komponen `ParticleSystem` hujan. Otomatis mengambil `GetComponent<ParticleSystem>()` jika kosong. |
| `rainMaterial` | `Material` | `null` | Opsional | Material partikel hujan. Jika kosong/error, skrip otomatis membuat material runtime `M_Runtime_Rain_Safe` memakai shader `Mobile/Particles/Alpha Blended`. |
| `heightAbovePlayer` | `float` | `8.0f` | Opsional | Ketinggian emitor hujan di atas posisi kamera player (meter). Contoh: `8.0`. |
| `forwardOffset` | `float` | `2.0f` | Opsional | Jarak maju emitor di depan arah pandang horizontal kamera agar rintik padat di layar (meter). Contoh: `2.5`. |
| `fallSpeed` | `float` | `26.0f` | Opsional | Kecepatan jatuh vertikal partikel (`velocityOverLifetime.y = -fallSpeed`). Contoh: `28.0`. |
| `drivingWindTowardsPOV` | `float` | `6.5f` | Opsional | Properti kekuatan angin di Inspector. *(Catatan audit kode: saat ini `ApplyThinRainSettings()` menyetel kecepatan angin lateral tetap `vel.x = -2.0f` dan `vel.z = -3.5f` dan belum mengalikan nilai variabel ini).* |

### 4.6. `ForestAreaFogZone` (`ForestAreaFogZone.cs`) — *Status: Stub Nonaktif*

| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi (Status Saat Ini) |
| :--- | :--- | :--- | :---: | :--- |
| `playerTransform` | `Transform` | `null` | Nonaktif | Referensi legacy (tidak dipakai karena objek langsung di-`Destroy` di `Awake()`). |
| `forestFogDensity` | `float` | `0f` | Nonaktif | Nilai legacy densitas kabut hutan (tidak diterapkan; `RenderSettings.fog` dipaksa `false`). |
| `stormFogDensity` | `float` | `0f` | Nonaktif | Nilai legacy densitas kabut badai (tidak diterapkan). |
| `forestFogColor` | `Color` | `Color.black` | Nonaktif | Nilai legacy warna kabut hutan (tidak diterapkan). |
| `stormFogColor` | `Color` | `Color.black` | Nonaktif | Nilai legacy warna kabut badai (tidak diterapkan). |
| `isInsideForest` | `bool` | `true` | Nonaktif | Flag status legacy (tidak diproses). |
| `isStormActive` | `bool` | `false` | Nonaktif | Flag status badai legacy (tidak diproses). |
| `maxForestX` | `float` | `250f` | Nonaktif | Batas koordinat X hutan legacy (tidak diproses). |
| `forestMistRoot` | `GameObject` | `null` | Nonaktif | Referensi root partikel kabut legacy (tidak diproses). |
| `groundMistParticles` | `ParticleSystem[]` | Kosong | Nonaktif | Daftar partikel kabut tanah legacy (tidak diproses). |
| `playerFollowFog` | `PlayerFollowFog` | `null` | Nonaktif | Referensi komponen `PlayerFollowFog` legacy. |

### 4.7. `PlayerFollowFog` (`PlayerFollowFog.cs`) — *Status: Stub Nonaktif*

| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi (Status Saat Ini) |
| :--- | :--- | :--- | :---: | :--- |
| `playerTransform` | `Transform` | `null` | Nonaktif | Referensi legacy player (objek langsung di-`Destroy` di `Awake()`). |
| `playerCamera` | `Camera` | `null` | Nonaktif | Referensi legacy kamera (tidak diproses). |
| `fogParticleSystem` | `ParticleSystem` | `null` | Nonaktif | Referensi legacy partikel kabut (tidak diproses). |
| `forwardOffset` | `float` | `5.0f` | Nonaktif | Offset depan legacy (tidak diproses). |
| `groundYOffset` | `float` | `0.85f` | Nonaktif | Offset ketinggian legacy (tidak diproses). |
| `maxForestX` | `float` | `250f` | Nonaktif | Batas X hutan legacy (tidak diproses). |
| `isInsideForest` | `bool` | `false` | Nonaktif | Flag status legacy (tidak diproses). |

### 4.8. `ReverseManualClock` (`ReverseManualClock.cs`)

| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :---: | :--- |
| `hourHand` | `Transform` | `null` | Opsional* | Transform jarum jam (berputar `totalHours * 30°` pada sumbu Z lokal). *Wajib diisi jika model jam punya jarum jam.* |
| `minuteHand` | `Transform` | `null` | Opsional* | Transform jarum menit (berputar `totalMinutes * 6°` pada sumbu Z lokal). *Wajib diisi jika model jam punya jarum menit.* |
| `secondHand` | `Transform` | `null` | Opsional* | Transform jarum detik (berputar `seconds * 6°` pada sumbu Z lokal). *Wajib diisi jika model jam punya jarum detik.* |
| `startHour` | `int` `[Range(0,23)]` | `12` | Opsional | Jam awal (format 24 jam). Contoh: `3` (pukul 03:00). |
| `startMinute` | `int` `[Range(0,59)]` | `0` | Opsional | Menit awal. Contoh: `15`. |
| `startSecond` | `int` `[Range(0,59)]` | `0` | Opsional | Detik awal. Contoh: `0`. |
| `reverseTime` | `bool` | `true` | Opsional | `true` = jam berjalan mundur 1 detik setiap tick; `false` = berjalan maju normal. |
| `timeSpeed` | `float` | `1f` | Opsional | Properti pengali kecepatan di Inspector. *(Catatan audit kode: saat ini `Update()` memakai `secondTimer += Time.deltaTime;` secara langsung tanpa mengalikan `timeSpeed`, sehingga detak tetap 1 detik real-time).* |

### 4.9. `RandomWalker` (`RandomWalker.cs`)

| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :---: | :--- |
| `walkRadius` | `float` | `10f` | Opsional | Radius (meter) pencarian titik acak baru dari posisi NPC saat ini di atas NavMesh. Contoh: `8.0`. |
| `waitTime` | `float` | `2f` | Opsional | Lama waktu diam (detik) setelah sampai tujuan (`remainingDistance < 0.5f`) sebelum berjalan ke titik acak berikutnya. Contoh: `3.5`. |

---

## 5. Contoh Kasus & Contoh Pengisian Nyata

### Kasus 1: Suasana Pos Ronda Malam Hujan (`LanternFlicker` + `FireLightFlicker` + `RainFollowPlayer`)

1. **Lentera Minyak Pos Ronda** (`Lantern_PosRonda` — `Point Light` dengan `Range = 8`, `LanternFlicker`):
   - `lanternLight`: `Lantern_PosRonda (Light)`
   - `minIntensity`: `2.4` | `maxIntensity`: `3.8` | `flickerSpeed`: `3.2`
   - `enableWarmColorShift`: `true`
   - `coolFlameColor`: `#FF8F2E` | `warmFlameColor`: `#FFB852`
2. **Api Unggun di Halaman** (`Fire_Light` — `Point Light` dengan `FireLightFlicker`):
   - `minIntensity`: `1.5` | `maxIntensity`: `3.2` | `flickerSpeed`: `8.0`
3. **Hujan Deras Mengikuti Pemain** (`Weather_Rain` — `ParticleSystem` + `RainFollowPlayer`):
   - `playerTransform`: *(kosong — auto-find)* | `playerCamera`: *(kosong — auto-find)*
   - `rainParticleSystem`: `Weather_Rain (ParticleSystem)` | `rainMaterial`: *(kosong — auto-safe material)*
   - `heightAbovePlayer`: `8.5` | `forwardOffset`: `2.5` | `fallSpeed`: `28`

### Kasus 2: Jam Dinding Mistis Berputar Mundur dari Pukul 03:00 (`ReverseManualClock`)

- **GameObject**: `Prop_JamDinding_Mistis` (`ReverseManualClock`)
- **Pengisian Inspector**:
  - `hourHand`: `Prop_JamDinding_Mistis/Jarum_Jam`
  - `minuteHand`: `Prop_JamDinding_Mistis/Jarum_Menit`
  - `secondHand`: `Prop_JamDinding_Mistis/Jarum_Detik`
  - `startHour`: `3` | `startMinute`: `0` | `startSecond`: `0`
  - `reverseTime`: `true`

### Kasus 3: Sosok Latar / Hewan Berkeliaran di Pekarangan (`RandomWalker`)

- **GameObject**: `Ambient_Kambing` (`NavMeshAgent` speed `1.5`, `Animator` dengan parameter Bool `Walk`, `RandomWalker`)
- **Pengisian Inspector**:
  - `walkRadius`: `12`
  - `waitTime`: `4`

---

## 6. Troubleshooting Umum

| Gejala / Masalah | Penyebab | Solusi |
| :--- | :--- | :--- |
| **Kabut (`RenderSettings.fog`) selalu mati sendiri dan objek kabut hilang saat Play** | Di scene masih ada objek yang memakai `ForestAreaFogZone` atau `PlayerFollowFog`. Kedua skrip ini merupakan *stub* yang sengaja mematikan `RenderSettings.fog` dan menghapus objek kabut pada `Awake()`. | Hapus GameObject yang memiliki komponen `ForestAreaFogZone` atau `PlayerFollowFog` dari scene apabila Anda memang ingin menggunakan Unity Fog bawaan. |
| **Rumput (`GrassWindSway`) tidak bergoyang saat dijalankan di HP Android/iOS** | Perilaku desain sengaja oleh blok `#if UNITY_ANDROID || UNITY_IOS` yang menonaktifkan komponen saat `Start()` demi menjaga 60 FPS dan hemat baterai. | Ini normal untuk build Mobile. Pengujian goyangan rumput dilakukan di Unity Editor (Standalone/PC target) dan pastikan jarak kamera `<= maxDistance`. |
| **Hujan (`RainFollowPlayer`) tidak mengikuti pemain** | `ParticleSystem` sedang tidak berjalan (`isPlaying == false`), sehingga `LateUpdate()` langsung `return;`. | Centang **Play On Awake** pada komponen `ParticleSystem`, atau pastikan skrip pengontrol cuaca memanggil `rainParticleSystem.Play()`. |
| **Setting `ParticleSystem` hujan berubah kembali setelah Play** | `RainFollowPlayer.ApplyThinRainSettings()` otomatis menimpa parameter `main`, `shape`, `emission`, `velocityOverLifetime`, dan `renderer` saat `Awake()` dan `OnEnable()` demi optimasi HP RAM 3GB. | Gunakan parameter Inspector `heightAbovePlayer`, `forwardOffset`, dan `fallSpeed` untuk penyesuaian. Jika butuh perubahan kepadatan partikel permanen, ubah melalui source code. |
| **Mengubah `timeSpeed` di `ReverseManualClock` tidak mempercepat jam** | Pada `Update()` baris 56, timer dihitung dari `secondTimer += Time.deltaTime;` tanpa mengalikan `timeSpeed`. | Saat ini jam selalu berdetak 1 detik waktu nyata per tick. Atur `startHour/Minute/Second` dan `reverseTime` sesuai kebutuhan; perubahan kecepatan membutuhkan modifikasi kode. |
| **Arah putar jarum jam `ReverseManualClock` terbalik dari yang diharapkan** | Skrip memutar jarum pada sumbu **+Z lokal** (`Quaternion.Euler(0, 0, angle)`). Tergantung apakah mesh muka jam menghadap `+Z` atau `-Z`, arah putaran visual bisa tampak terbalik. | Balik status centang `reverseTime` (`true` <-> `false`) atau putar objek parent jam 180° pada sumbu Y sesuai orientasi model 3D. |
| **`RandomWalker` diam di tempat atau muncul error `SetDestination can only be called on an active agent`** | 1) Lantai belum memiliki NavMesh atau NPC diletakkan di luar NavMesh. 2) Area NavMesh tidak termasuk area mask `1` (*Walkable*). 3) Komponen `Animator` tidak ada atau tidak memiliki parameter Bool `"Walk"`. | 1) Bake NavMesh dan letakkan NPC tepat di atasnya. 2) Pastikan area lantai memakai tipe *Walkable*. 3) Pastikan komponen `Animator` terpasang dengan parameter Bool persis bernama `"Walk"`. |
| **Objek `BillboardFaceCamera` terlihat terbalik (punggungnya menghadap pemain)** | `Quaternion.LookRotation(transform.position - cam.position)` mengarahkan sumbu **`+Z`** objek menjauhi kamera (bagian belakang Quad/Sprite biasa terlihat jika tekstur ada di sisi `-Z`). | Untuk Quad/Sprite yang menghadap `+Z`, putar child visual 180° pada sumbu Y di dalam parent yang memakai `BillboardFaceCamera`. |
