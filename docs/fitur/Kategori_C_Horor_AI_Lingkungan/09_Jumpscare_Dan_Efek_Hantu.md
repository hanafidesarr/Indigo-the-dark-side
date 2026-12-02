# 09. Jumpscare & Efek Hantu (Ghost Visual Effects & Camera Shake)

## 1. Judul & Ringkasan Fungsi

Modul **Jumpscare & Efek Hantu** menyediakan serangkaian skrip siap pakai untuk membangun momen kaget (*jumpscare*), penampakan hantu 3D/2D yang menghilang perlahan saat didekati atau dilihat pemain, serta efek getaran kamera (*camera shake*) untuk memperkuat atmosfer horor.

### Daftar Script Terkait

| No | Nama File | Nama Class | Path | Fungsi Utama |
| :-: | :--- | :--- | :--- | :--- |
| 1 | `AdvancedGhostJumpScare.cs` | `AdvancedGhostJumpScare` | `Assets/CUSTOM/Script/Ghost Effect/AdvancedGhostJumpScare.cs` | Pemicu jumpscare berbasis jarak objek pemicu + delay, teleport hantu ke belakang pemain, memunculkan sprite jumpscare dari 6 arah ke depan kamera dengan efek zoom, getaran kamera, dan audio, lalu menghancurkan objek hantu setelah selesai. |
| 2 | `GhostFade.cs` | `GhostHorrorFade` *(lihat catatan penting di bawah)* | `Assets/CUSTOM/Script/Ghost Effect/GhostFade.cs` | Membuat hantu 3D (Mesh/Renderer) maupun 2D (SpriteRenderer) memutar suara bisikan, berkedip (*flicker*), lalu memudar (*fade out*) hingga tak terlihat ketika pemain mendekat di bawah jarak tertentu. |
| 3 | `GhostFade2D.cs` | `GhostFade2D` | `Assets/CUSTOM/Script/Ghost Effect/GhostFade2D.cs` | Penampakan hantu 2D dengan *auto-billboard* ke kamera utama. Mendukung 2 mode pemicu (hilang saat **dilihat** dengan cek sudut pandang & Raycast, atau hilang saat **didekati**), 7 variasi animasi gerak + fade, suara menghilang dengan delay, dan menonaktifkan objek secara otomatis. |
| 4 | `CameraShake.cs` | `CameraShake` | `Assets/CUSTOM/Script/Ghost Effect/CameraShake.cs` | Utilitas ringan berbasis *Coroutine* untuk menggetarkan posisi lokal kamera (sumbu X & Y) lalu mengembalikannya persis ke posisi awal. Digunakan oleh AI Musuh (`Enemy.cs`) maupun skrip event horor lainnya. |

> **Catatan Audit Penting (`GhostFade.cs`)**: Nama file di proyek adalah `GhostFade.cs`, namun nama class di dalam kode adalah `GhostHorrorFade`. Di Unity, nama file `.cs` dan nama class `MonoBehaviour` harus sama agar skrip dapat ditambahkan lewat *Add Component*. Lihat bagian **Troubleshooting Umum** untuk detail dan solusinya.

---

## 2. Prasyarat di Scene

Sebelum memasang dan menjalankan skrip-skrip pada kategori ini, pastikan elemen berikut tersedia di Scene:

1. **Objek Pemain & Kamera Utama (`MainCamera`)**:
   - Objek Player (`Transform`) aktif di scene.
   - Kamera utama diberi Tag **`MainCamera`** (wajib untuk `GhostFade2D` agar billboard dan auto-fallback target bekerja).
2. **Aset Visual Jumpscare / Hantu**:
   - Untuk `AdvancedGhostJumpScare`: sebuah GameObject berisi `SpriteRenderer` (atau visual jumpscare) yang disiapkan di scene/hierarchy untuk di-assign ke `spriteJumpScare`.
   - Untuk `GhostFade` (`GhostHorrorFade`): objek hantu memiliki minimal satu `Renderer` (3D Mesh dengan Material mode **Transparent** atau **Fade**, bukan Opaque) dan/atau `SpriteRenderer` pada dirinya atau child-nya.
   - Untuk `GhostFade2D`: objek hantu (atau child-nya) **wajib** memiliki komponen `SpriteRenderer`.
3. **Aset Audio & AudioSource**:
   - Siapkan `AudioClip` suara kaget (`suaraScare`), bisikan (`whisperSound`), atau suara menghilang (`disappearSound`).
   - Pastikan ada komponen `AudioSource` untuk `AdvancedGhostJumpScare` dan `GhostHorrorFade` (khusus `GhostFade2D`, audio diputar otomatis lewat `AudioSource.PlayClipAtPoint` sehingga tidak perlu komponen `AudioSource`).
4. **Collider Penghalang (Khusus `GhostFade2D` Mode Dilihat)**:
   - Tembok/pohon/pintu harus memiliki `Collider` agar `Physics.Raycast` pada `IsGhostVisible()` bisa mendeteksi apakah hantu tertutup dinding.

---

## 3. Cara Menggunakan (Langkah Step-by-Step di Unity Editor)

### A. Memasang Jumpscare Otomatis (`AdvancedGhostJumpScare`)

1. Buat sebuah GameObject kosong di Hierarchy (misal: `Trigger_Jumpscare_Lorong`) atau pilih GameObject model hantu yang ingin diteleport ke belakang pemain.
2. Tambahkan komponen **`AdvancedGhostJumpScare`** melalui *Add Component*.
3. Tambahkan komponen **`AudioSource`** pada GameObject yang sama (matikan centang **Play On Awake**).
4. Siapkan GameObject visual jumpscare (misal: `Sprite_WajahKuntilanak` yang berisi `SpriteRenderer` dengan gambar hantu). Biarkan aktif/nonaktif (skrip akan otomatis menyembunyikannya saat `Start()`).
5. Siapkan titik pemicu (`objekPemicu`), misalnya sebuah Empty GameObject di tengah pintu atau benda yang didekati pemain (bisa juga GameObject hantu itu sendiri).
6. Isi Inspector `AdvancedGhostJumpScare`:
   - Drag **Player** ke `pemain` dan **Main Camera** ke `kameraPemain`.
   - Drag titik lokasi pemicu ke `objekPemicu` dan atur `jarakPemicu` (misal `4`).
   - Pilih `arahMuncul` (misal `Depan` agar muncul lurus dari depan wajah kamera).
   - Atur `jarakMuncul` (misal `0.6`), `zoomSpeed` (`8`), `shakeIntensity` (`0.08`), `delayScare` (`2`), dan `durasiJumpScare` (`2`).
   - Drag `Sprite_WajahKuntilanak` ke `spriteJumpScare`.
   - Drag komponen `AudioSource` ke `sumberAudio` dan file suara ke `suaraScare`.
7. Tekan **Play**, gerakkan pemain mendekati `objekPemicu` dalam jarak `<= jarakPemicu`. Setelah `delayScare` detik, hantu akan teleport ke belakang pemain dan sprite jumpscare akan melesat ke kamera diiringi suara kaget, lalu hilang otomatis.

### B. Memasang Hantu 3D/2D Memudar Saat Didekati (`GhostHorrorFade` / `GhostFade.cs`)

1. Pilih GameObject hantu 3D (dengan `MeshRenderer` / `SkinnedMeshRenderer`) atau 2D (`SpriteRenderer`).
2. Jika menggunakan model 3D, pastikan **Material** hantu menggunakan **Rendering Mode = Fade** atau **Transparent** (pada Standard Shader / URP Transparent) agar perubahan nilai Alpha terlihat.
3. Pasang komponen `GhostHorrorFade` (pastikan nama file dan class sudah sinkron apabila menambahkan baru di proyek).
4. Tambahkan `AudioSource` (opsional, untuk suara bisikan), lalu matikan **Play On Awake**.
5. Isi Inspector:
   - Drag objek Player ke `player`.
   - Atur `disappearDistance` (misal `6`), `fadeSpeed` (misal `1.5`).
   - Jika ingin efek kedip sebelum hilang, isi `flickerDuration` (misal `0.6`) **dan WAJIB isi `flickerInterval` > 0** (misal `0.08`). Jika tidak ingin kedip, biarkan `flickerDuration = 0`.
   - Assign `audioSource` dan `whisperSound`.

### C. Memasang Penampakan Hantu 2D Pintar (`GhostFade2D`)

1. Buat Empty GameObject (misal `Penampakan_Pocong_2D`) lalu buat child berisi komponen **`SpriteRenderer`** dengan gambar hantu 2D.
2. Pada parent `Penampakan_Pocong_2D`, tambahkan komponen **`GhostFade2D`**.
3. Isi Inspector:
   - `player`: Bisa diisi Transform kamera/player, atau biarkan kosong (otomatis menggunakan `Camera.main.transform`).
   - **Untuk Mode Hilang Saat Dilihat**:
     - Centang `disappearWhenLooked = true`.
     - Atur `lookDotThreshold` (misal `0.85`–`0.92`; makin mendekati `1`, pemain harus melihat makin tepat ke tengah hantu).
     - Atur `lookDisappearDelay` (misal `0.5` detik).
   - **Untuk Mode Hilang Saat Didekati**:
     - Biarkan `disappearWhenLooked = false`.
     - Atur `disappearDistance` (misal `5` meter).
   - Pilih `fadeMode` (misal `ToBack` atau `ToLeft` agar seperti bersembunyi ke balik tembok) dan atur `moveAmount` (`1.5`) serta `fadeSpeed` (`2`).
   - Masukkan `disappearSound`, atur `soundVolume`, dan `disappearSoundDelay`.

### D. Memasang Efek Getar Kamera (`CameraShake`)

1. Pilih GameObject **Main Camera** (biasanya child dari Player, misalnya `Player/CameraHolder/Main Camera`).
2. Klik **Add Component** > cari dan tambahkan **`CameraShake`**.
3. Tidak ada variabel yang perlu diisi pada komponen `CameraShake`.
4. Untuk memakainya:
   - **Dari AI Musuh (`Enemy.cs`)**: Drag Main Camera yang sudah memiliki `CameraShake` ke slot `camShake` di Inspector `Enemy`.
   - **Dari skrip kustom lain**: Panggil dengan `StartCoroutine(cameraShake.Shake(0.5f, 0.1f));` (parameter pertama = durasi detik, parameter kedua = intensitas/magnitudo getaran).

---

## 4. Referensi Lengkap Variabel Inspector

### 4.1. `AdvancedGhostJumpScare` (`AdvancedGhostJumpScare.cs`)

| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :---: | :--- |
| `pemain` | `Transform` | `null` | **Wajib** | Transform objek Player untuk menghitung jarak ke `objekPemicu` dan titik referensi teleport di belakang pemain. Contoh: `Player`. |
| `kameraPemain` | `Transform` | `null` | **Wajib** | Transform kamera utama pemain. Sprite jumpscare akan dijadikan child dari transform ini dan digetarkan posisinya. Contoh: `Main Camera`. |
| `arahMuncul` | `ArahMuncul` (Enum) | `Depan` | Opsional | Arah awal kemunculan sprite jumpscare relatif terhadap kamera. Pilihan: `Depan`, `Belakang`, `Kiri`, `Kanan`, `Atas`, `Bawah`. Contoh: `Depan` atau `Bawah`. |
| `zoomSpeed` | `float` | `8f` | Opsional | Kecepatan interpolasi (`Lerp`) sprite bergerak dari posisi awal menuju titik `(0, 0, 0)` lokal kamera (makin besar makin cepat melesat). Contoh: `8` (cepat) atau `4` (sedang). |
| `shakeDuration` | `float` | `0.3f` | Opsional | Properti durasi getaran di Inspector. *(Catatan audit kode: saat ini getaran kamera pada `AnimasiMasuk()` berjalan sepanjang loop zoom `waktu < 1f` yang ditentukan oleh `zoomSpeed`, bukan variabel ini).* |
| `shakeIntensity` | `float` | `0.1f` | Opsional | Besaran acak pergeseran posisi kamera (`Random.insideUnitSphere * shakeIntensity`) saat animasi masuk. Contoh: `0.05`–`0.1`. |
| `jarakMuncul` | `float` | `0.5f` | Opsional | Jarak awal kemunculan sprite dari posisi kamera sesuai `arahMuncul` sebelum melakukan zoom ke kamera (dalam meter). Contoh: `0.8`. |
| `objekPemicu` | `Transform` | `null` | **Wajib** | Transform objek/titik acuan untuk mengecek apakah pemain sudah cukup dekat untuk mengaktifkan timer jumpscare. Contoh: `Titik_Pintu_KamarMandi`. |
| `jarakPemicu` | `float` | `5f` | Opsional | Radius jarak (meter) antara `pemain` dan `objekPemicu` agar sistem jumpscare mulai aktif (hitung mundur `delayScare`). Contoh: `3.5`. |
| `delayScare` | `float` | `3f` | Opsional | Waktu tunggu (detik) setelah pemain masuk area pemicu sebelum hantu teleport dan jumpscare muncul. Contoh: `1.5`. |
| `jarakTeleport` | `float` | `2f` | Opsional | Jarak (meter) di belakang punggung pemain (`pemain.position - pemain.forward * jarakTeleport`) tempat GameObject hantu dipindahkan saat jumpscare terpicu. Contoh: `2.0`. |
| `spriteJumpScare` | `GameObject` | `null` | **Wajib** | GameObject visual jumpscare (otomatis disembunyikan di `Start()`, lalu ditampilkan dan di-parent ke `kameraPemain` saat aktif). Contoh: `Jumpscare_Face_Sprite`. |
| `durasiJumpScare` | `float` | `2f` | Opsional | Lama (detik) sprite jumpscare tampil sebelum disembunyikan dan GameObject pemilik skrip dihancurkan (`Destroy(gameObject)`). Contoh: `1.8`. |
| `sumberAudio` | `AudioSource` | `null` | Opsional* | Komponen `AudioSource` pemutar suara jumpscare (*wajib diisi jika `suaraScare` ingin berbunyi*). Contoh: `AudioSource` pada objek ini. |
| `suaraScare` | `AudioClip` | `null` | Opsional* | Klip audio teriakan/efek jumpscare yang diputar lewat `PlayOneShot`. Contoh: `SFX_GhostScream_01`. |

### 4.2. `GhostHorrorFade` (`GhostFade.cs`)

| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :---: | :--- |
| `player` | `Transform` | `null` | **Wajib** | Transform pemain sebagai acuan perhitungan jarak (`Vector3.Distance`). Jika kosong, skrip tidak berjalan. Contoh: `Player`. |
| `disappearDistance` | `float` | `5f` | Opsional | Jarak (meter) saat pemain mendekati hantu hingga memicu animasi flicker dan fade out. Contoh: `6.0`. |
| `fadeSpeed` | `float` | `2f` | Opsional | Kecepatan penurunan nilai alpha dari `1` ke `0` per detik (`alpha -= Time.deltaTime * fadeSpeed`). Contoh: `1.5` (memudar ~0,67 detik). |
| `flickerDuration` | `float` | `0f` | Opsional | Durasi (detik) efek kedip-kedip alpha acak (`0.2`–`1.0`) sebelum mulai fade out. Set `0` untuk langsung fade. Contoh: `0.6`. |
| `flickerInterval` | `float` | `0f` | Opsional* | Jeda waktu antar kedipan (detik). **WAJIB > 0 jika `flickerDuration > 0`** agar tidak terjadi *infinite loop*! Contoh: `0.08`. |
| `audioSource` | `AudioSource` | `null` | Opsional | Komponen `AudioSource` untuk memutar suara bisikan saat hantu mulai menghilang. Contoh: `AudioSource` pada objek hantu. |
| `whisperSound` | `AudioClip` | `null` | Opsional | Klip audio bisikan/desisan yang diputar via `PlayOneShot` tepat saat proses menghilang dimulai. Contoh: `SFX_GhostWhisper`. |

### 4.3. `GhostFade2D` (`GhostFade2D.cs`)

| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :---: | :--- |
| `player` | `Transform` | `null` | Opsional | Target pemain/kamera untuk hitung jarak & arah pandang (`player.forward`). Jika kosong, otomatis diisi `Camera.main.transform` saat `Start()`. **Tip**: Untuk mode lihat (`disappearWhenLooked`), sebaiknya isi dengan **Camera Transform** agar `player.forward` mengikuti arah dongak/tunduk kamera. |
| `disappearWhenLooked` | `bool` | `false` | Opsional | `true` = hantu hilang ketika dilihat pemain; `false` = hantu hilang ketika didekati pemain (`disappearDistance`). Contoh: `true`. |
| `lookDotThreshold` | `float` `[Range(0,1)]` | `0.9f` | Opsional | Ambang batas *Dot Product* antara arah pandang `player.forward` dengan arah ke hantu. `0.9` ≈ kerucut ~25° dari tengah layar; `0.7` ≈ ~45°. Contoh: `0.85`. |
| `lookDisappearDelay` | `float` | `0.5f` | Opsional | Waktu (detik) pemain harus terus menatap hantu sebelum proses menghilang dimulai. Jika menoleh sebelum waktu habis, timer direset ke `0`. Contoh: `0.4`. |
| `obstacleMask` | `LayerMask` | `Nothing (0)` | Opsional | Pengaturan layer penghalang di Inspector. *(Catatan audit kode: saat ini `Physics.Raycast` di `IsGhostVisible()` belum menggunakan argumen `obstacleMask`, sehingga seluruh collider penghalang non-IgnoreRaycast di depan hantu akan otomatis dianggap menghalangi pandangan).* |
| `disappearSound` | `AudioClip` | `null` | Opsional | Klip suara yang diputar via `AudioSource.PlayClipAtPoint` setelah hantu selesai memudar + `disappearSoundDelay`. Contoh: `SFX_CreepyGasp`. |
| `soundVolume` | `float` `[Range(0,1)]` | `1f` | Opsional | Volume pemutaran `disappearSound` (`0` = bisu, `1` = penuh). Contoh: `0.8`. |
| `disappearSoundDelay` | `float` | `0.5f` | Opsional | Jeda tambahan (detik) setelah `fadeValue <= 0.01f` sebelum suara diputar dan GameObject di-`SetActive(false)`. Contoh: `0.2`. |
| `disappearDistance` | `float` | `5f` | Opsional | Jarak (meter) pemicu menghilang jika `disappearWhenLooked = false`. Contoh: `7.0`. |
| `fadeSpeed` | `float` | `2f` | Opsional | Kecepatan perubahan `fadeValue` dari `1` menuju `0` (`Mathf.MoveTowards`). Contoh: `2.5`. |
| `moveAmount` | `float` | `1f` | Opsional | Jarak pergeseran posisi (meter, sumbu dunia X/Y/Z) saat hantu memudar (berlaku untuk semua `fadeMode` selain `Alpha`). Contoh: `1.5`. |
| `fadeMode` | `FadeMode` (Enum) | `Alpha` | Opsional | Jenis efek visual menghilang: `Alpha` (diam ditempat), `ToLeft` (`-X`), `ToRight` (`+X`), `ToBack` (`-Z`), `ToFront` (`+Z`), `ToBottom` (`-Y`), `ToTop` (`+Y`). Contoh: `ToLeft`. |

### 4.4. `CameraShake` (`CameraShake.cs`)

Script `CameraShake` **tidak memiliki variabel Inspector publik**. Konfigurasi dilakukan lewat parameter saat memanggil Coroutine dari kode:

| Method Publik | Parameter | Tipe | Fungsi & Contoh Pemanggilan |
| :--- | :--- | :--- | :--- |
| `Shake(float duration, float magnitude)` | `duration` | `float` | Lama efek getaran kamera (detik). Contoh: `0.5f`. |
| | `magnitude` | `float` | Amplitudo/kekuatan getaran lokal sumbu X dan Y (meter). Contoh: `0.1f`. |

---

## 5. Contoh Kasus & Contoh Pengisian Nyata

### Kasus 1: Jumpscare Mendadak di Balik Pintu Gudang (`AdvancedGhostJumpScare`)
*Skenario: Saat pemain mendekati pintu gudang sejauh 3 meter, ada jeda 1,5 detik yang menegangkan sebelum hantu teleport ke belakang pemain dan wajah hantu melesat cepat dari bawah layar disertai teriakan.*

- **GameObject**: `Event_Jumpscare_Gudang` (komponen: `AdvancedGhostJumpScare`, `AudioSource`)
- **Pengisian Inspector**:
  - `pemain`: `Player`
  - `kameraPemain`: `Main Camera`
  - `arahMuncul`: `Bawah`
  - `zoomSpeed`: `10`
  - `shakeDuration`: `0.3`
  - `shakeIntensity`: `0.06`
  - `jarakMuncul`: `0.7`
  - `objekPemicu`: `Pintu_Gudang_TriggerPoint`
  - `jarakPemicu`: `3.0`
  - `delayScare`: `1.5`
  - `jarakTeleport`: `2.0`
  - `spriteJumpScare`: `Sprite_Jumpscare_Genderuwo`
  - `durasiJumpScare`: `1.8`
  - `sumberAudio`: `Event_Jumpscare_Gudang (AudioSource)`
  - `suaraScare`: `SFX_Jumpscare_HighPitch`

### Kasus 2: Bayangan Hantu 2D Mengintip di Ujung Lorong (`GhostFade2D`)
*Skenario: Pemain melihat sosok hantu 2D di ujung lorong gelap. Begitu pemain menatapnya selama 0,4 detik, sosok tersebut langsung bergeser ke kiri seolah masuk ke tembok sambil memudar lalu terdengar suara bisikan lirih.*

- **GameObject**: `Ghost2D_IntipLorong` (child: `VisualSprite` dengan `SpriteRenderer`)
- **Pengisian Inspector**:
  - `player`: `Main Camera`
  - `disappearWhenLooked`: `true` (Centang)
  - `lookDotThreshold`: `0.88`
  - `lookDisappearDelay`: `0.4`
  - `disappearSound`: `SFX_Whisper_Quick`
  - `soundVolume`: `0.85`
  - `disappearSoundDelay`: `0.1`
  - `disappearDistance`: `5` *(tidak dipakai karena `disappearWhenLooked = true`)*
  - `fadeSpeed`: `3.0`
  - `moveAmount`: `1.2`
  - `fadeMode`: `ToLeft`

### Kasus 3: Sosok 3D Berkedip dan Menghilang Saat Didekati (`GhostHorrorFade` / `GhostFade.cs`)
*Skenario: Hantu 3D berdiri di tengah jalan setapak hutan. Ketika pemain melangkah hingga berjarak 7 meter, hantu membisik, berkedip-kedip cepat selama 0,5 detik, lalu memudar habis.*

- **GameObject**: `Ghost3D_JalanSetapak` (Material mode **Fade**, komponen: `GhostHorrorFade`, `AudioSource`)
- **Pengisian Inspector**:
  - `player`: `Player`
  - `disappearDistance`: `7.0`
  - `fadeSpeed`: `1.8`
  - `flickerDuration`: `0.5`
  - `flickerInterval`: `0.07`
  - `audioSource`: `Ghost3D_JalanSetapak (AudioSource)`
  - `whisperSound`: `SFX_ForestWhisper`

---

## 6. Troubleshooting Umum

| Gejala / Masalah | Penyebab | Solusi |
| :--- | :--- | :--- |
| **Error *"Can't add script behaviour GhostHorrorFade"* saat memasang `GhostFade.cs`** | Nama file adalah `GhostFade.cs` sedangkan nama class di baris 4 adalah `GhostHorrorFade`. Unity mengharuskan nama file dan class sama persis. | Pastikan di tahap development kode, nama file disamakan menjadi `GhostHorrorFade.cs` (atau ubah nama class menjadi `GhostFade`). Untuk objek yang sudah terpasang di prefab/scene lama, jangan ubah sebelum mengecek referensi GUID. |
| **Unity Freeze / Hang saat `GhostHorrorFade` terpicu** | `flickerDuration` diisi lebih besar dari `0`, tetapi `flickerInterval` dibiarkan nilai default `0f`. Loop `while (timer < flickerDuration)` tidak pernah bertambah nilainya. | Selalu isi `flickerInterval` minimal `0.05` (misal `0.08`) kapan pun `flickerDuration > 0`. Jika tidak ingin efek flicker, biarkan `flickerDuration = 0`. |
| **Hantu 3D pada `GhostHorrorFade` tidak kunjung transparan** | Material pada `MeshRenderer` menggunakan Rendering Mode **Opaque**, sehingga perubahan `material.color.a` diabaikan oleh shader. | Ubah Rendering Mode Material hantu menjadi **Fade** atau **Transparent** (Standard Shader) atau Surface Type **Transparent** (URP). |
| **`GhostFade2D` langsung nonaktif dan muncul log `"SpriteRenderer tidak ditemukan!"`** | GameObject dan seluruh child-nya tidak memiliki komponen `SpriteRenderer`. | Pastikan ada komponen `SpriteRenderer` pada objek tersebut atau pada salah satu child-nya. |
| **`GhostFade2D` mode dilihat tidak mau hilang padahal sudah ditatap** | 1) `lookDotThreshold` terlalu tinggi (misal `0.99`), 2) `player` diisi badan Player (bukan Camera) sehingga saat melihat ke atas/bawah `player.forward` tetap lurus horizontal, 3) Ada collider transparan/trigger di antara kamera dan hantu yang terdeteksi `Physics.Raycast`. | 1) Turunkan `lookDotThreshold` ke `0.85`–`0.9`, 2) Assign `Main Camera` ke field `player`, 3) Pindahkan collider penghalang yang tidak seharusnya memblokir pandangan ke layer `Ignore Raycast`. |
| **Kamera miring atau posisinya bergeser permanen setelah `AdvancedGhostJumpScare`** | Di `AnimasiMasuk()`, `kameraPemain.localPosition += randomShake` menambah offset acak tanpa mengembalikan posisi awal lokal kamera. | Gunakan `shakeIntensity` kecil (`0.03`–`0.06`), atau pastikan skrip pengontrol kamera player mereset/menjaga `localPosition` kamera setiap frame. |
| **NullReferenceException di `AdvancedGhostJumpScare.Update()`** | Field `pemain` belum diisi di Inspector (hanya `kameraPemain` dan `objekPemicu` yang dicek `null`). | Wajib mengisi ketiga field referensi utama: `pemain`, `kameraPemain`, dan `objekPemicu`. |
| **`GhostFade2D` bergeser ke arah yang salah (`ToLeft`/`ToRight`)** | `ApplyFade` menggeser objek berdasarkan sumbu **World Space** (`-X`, `+X`, `-Z`, `+Z`), bukan arah relatif dari kamera pemain. | Sesuaikan pilihan `fadeMode` (`ToLeft`, `ToRight`, `ToFront`, `ToBack`) dengan arah orientasi lorong/tembok di koordinat World Scene Anda. |
