# 01. Inspectable Object & UI Object Popup

## 1. Ringkasan Fungsi

Fitur **Inspectable Object & UI Object Popup** memungkinkan pemain membidik dan memeriksa objek 3D tertentu di dalam scene (seperti surat, barang peninggalan, papan petunjuk, atau properti cerita) untuk menampilkan jendela informasi (**judul**, **deskripsi**, **gambar objek**) sekaligus memunculkan **pikiran/monolog pemain (`playerDialog`)** secara instan di subtitle terpadu (`UnifiedSubtitleUI`).

Sistem ini mendukung kontrol **PC (klik mouse)** maupun **Mobile (tap layar)** serta dilengkapi indikator crosshair dinamis yang berubah dari titik biasa (`targetDot`) menjadi ikon mata (`eyeIcon`) saat pemain mengarahkan pandangan ke objek yang dapat diperiksa.

### Daftar Script Terkait
| Script | Lokasi File | Peran Utama |
|---|---|---|
| `InspectableObject.cs` | `Assets/CUSTOM/Script/InspectableObject.cs` | Menyimpan data konten objek yang bisa diperiksa (`title`, `description`, `playerDialog`, `objectImage`) dan memicu popup. |
| `UIObjectPopup.cs` | `Assets/CUSTOM/Script/UIObjectPopup.cs` | Mengatur tampilan popup panel (fade in/out, audio, lokalisasi bahasa) dan meneruskan `playerDialog` ke `UnifiedSubtitleUI`. |
| `TargetDetector.cs` | `Assets/CUSTOM/Script/Icon eye/TargetDetector.cs` | Melakukan raycast dari tengah kamera untuk mengganti crosshair (`targetDot` ↔ `eyeIcon`) dan mengeksekusi interaksi (`TryInteract()`). |
| `PlayerInteract.cs` | `Assets/CUSTOM/Script/PlayerInteract.cs` | Menangani klik kiri mouse di PC untuk berinteraksi langsung dengan `InspectableObject` atau `NPCWandererDialogue`. |
| `MobileInputHandler.cs` | `Assets/CUSTOM/Script/Icon eye/MobileInputHandler.cs` | Menangani sentuhan layar (*touch tap*) pada perangkat Mobile dan meneruskannya ke `TargetDetector.TryInteract()`. |

> **Integrasi Terbaru:**
> - Field `playerDialog` kini ditampilkan **secara instan** (tanpa delay typewriter) di **`UnifiedSubtitleUI`** pada elemen **`Text_Player_White`** (di dalam `CANVAS_NPC_SUBTITLE`), bukan lagi di `playerText` bawaan popup. Jika `UnifiedSubtitleUI` tidak ada di scene, sistem otomatis fallback ke `UIObjectPopup.playerText`.
> - Komponen **`BoxCollider`** (atau collider lain) dan script **`InspectableObject`** **WAJIB dipasang pada GameObject yang sama** serta diberi **Tag `object_info`** agar bekerja konsisten baik melalui klik mouse (`PlayerInteract`), crosshair (`TargetDetector`), maupun tap mobile (`MobileInputHandler`).

---

## 2. Prasyarat di Scene

Sebelum memasang objek inspectable baru, pastikan elemen-elemen berikut sudah tersedia di dalam scene:

1. **Tag `object_info` Terdaftar di Unity**
   - Pastikan Tag `object_info` sudah ada di `Edit > Project Settings > Tags and Layers`.
2. **Objek `UIObjectPopup` Aktif di Hierarchy UI**
   - Harus ada 1 GameObject yang memiliki komponen `UIObjectPopup` beserta referensi `panelGroup`, `titleText`, `descriptionText`, dan `objectImage` yang sudah terhubung.
   - Sediakan tombol **Close / Tutup** pada panel popup yang memanggil `UIObjectPopup.Hide()` di event `Button.OnClick()`.
3. **`CANVAS_NPC_SUBTITLE` + `UnifiedSubtitleUI` (Sangat Disarankan)**
   - Agar `playerDialog` tampil konsisten di subtitle putih bawah (`Text_Player_White`) dan tidak bertabrakan dengan dialog NPC atau notifikasi item. (Lihat dokumen [02_Unified_Subtitle_UI.md](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/docs/fitur/Kategori_A_UI_Dialog_Interaksi/02_Unified_Subtitle_UI.md)).
4. **Sistem Deteksi & Input pada Player / Manager**
   - **`TargetDetector`** terpasang di scene dengan referensi `playerCamera`, `targetDot`, dan `eyeIcon`.
   - **`PlayerInteract`** terpasang pada GameObject Player (idealnya satu GameObject dengan `PlayerController` agar pengecekan `pc.locked` bekerja).
   - **`MobileInputHandler`** terpasang di scene dengan referensi `detector` menunjuk ke `TargetDetector`.
   - **`EventSystem`** ada di scene agar `MobileInputHandler` dapat mengabaikan tap yang mengenai tombol UI.
5. **Kamera Utama bertag `MainCamera`**
   - Digunakan sebagai fallback otomatis jika field `playerCamera` di `TargetDetector` atau `PlayerInteract` dikosongkan.

---

## 3. Cara Menggunakan (Step-by-Step di Unity Editor)

### A. Membuat Objek 3D Baru yang Bisa Diperiksa (Inspectable)

1. **Pilih GameObject 3D di Hierarchy / Scene**
   - Pilih objek 3D yang ingin diperiksa (misalnya `Surat_Warga`, `Foto_Keluarga`, atau `Papan_Pengumuman`).
   - *Catatan:* Jika model 3D berupa prefab dengan banyak child mesh, tentukan satu GameObject utama (atau buat child khusus collider) tempat **Collider dan `InspectableObject` dipasang bersamaan**.
2. **Atur Tag menjadi `object_info`**
   - Di bagian atas Inspector, ubah **Tag** menjadi `object_info`.
3. **Tambahkan `BoxCollider` (atau Collider lain) di GameObject yang SAMA**
   - Klik **Add Component** → pilih **Box Collider** (sesuaikan ukuran `Center` dan `Size` agar mudah dibidik dan diklik).
   - Pastikan `Is Trigger` **tidak dicentang** (atau pastikan physics setting mengizinkan raycast mengenai trigger, namun disarankan collider solid atau sesuai kebutuhan).
   - **Penting:** `PlayerInteract.cs` menggunakan `hit.collider.GetComponent<InspectableObject>()` (bukan `GetComponentInParent`). Jika `BoxCollider` berada di child sementara `InspectableObject` di parent, klik mouse di PC **tidak akan memicu popup**.
4. **Tambahkan Komponen `InspectableObject` di GameObject yang SAMA**
   - Klik **Add Component** → ketik `InspectableObject`.
5. **Isi Data di Inspector `InspectableObject`**
   - **Centang `Has Description` (`true`)** — **WAJIB**, karena jika `false` fungsi `ShowDescription()` langsung berhenti tanpa membuka popup.
   - Isi **`Title`** dengan judul objek (bisa berupa teks langsung atau key `LocalizationManager`).
   - Isi **`Description`** dengan teks penjelasan lengkap objek.
   - Isi **`Player Dialog`** dengan kalimat pikiran/reaksi pemain (akan tampil instan di `UnifiedSubtitleUI` bagian `Text_Player_White`).
   - Isi **`Object Image`** dengan Sprite ilustrasi/foto objek.

### B. Menghubungkan `UIObjectPopup` di Canvas UI

1. Buat atau pilih panel popup di dalam Canvas UI (misalnya `Panel_InspectPopup`).
2. Pastikan panel memiliki komponen **`CanvasGroup`** (pada root panel yang ingin di-fade).
3. Pasang script **`UIObjectPopup`** pada parent atau panel tersebut.
4. Hubungkan referensi berikut di Inspector `UIObjectPopup`:
   - `Panel Group` → `CanvasGroup` milik panel popup.
   - `Title Text` → Komponen `UnityEngine.UI.Text` untuk judul.
   - `Description Text` → Komponen `UnityEngine.UI.Text` untuk isi deskripsi.
   - `Player Text` → Opsional (hanya digunakan sebagai fallback jika `UnifiedSubtitleUI` tidak ditemukan; otomatis disembunyikan saat `UnifiedSubtitleUI` ada).
   - `Object Image` → Komponen `UnityEngine.UI.Image` untuk gambar objek.
   - `Audio Source` & `Popup Sound` → Opsional, untuk efek suara saat popup terbuka.
5. Pada tombol **Close (X)** di dalam panel popup, tambahkan event `OnClick()` → drag objek `UIObjectPopup` → pilih **`UIObjectPopup.Hide()`**.

### C. Menyiapkan Crosshair & Input (`TargetDetector`, `PlayerInteract`, `MobileInputHandler`)

1. **Pada GameObject dengan `TargetDetector`:**
   - Isi `Player Camera` dengan kamera First-Person pemain (atau kosongkan agar otomatis memakai `Camera.main`).
   - Atur `Detect Distance` (default `5`).
   - Hubungkan `Target Dot` (UI titik tengah layar) dan `Eye Icon` (UI ikon mata).
2. **Pada GameObject Player (`PlayerInteract`):**
   - Pastikan script `PlayerInteract` berada di GameObject yang sama dengan `PlayerController` agar interaksi otomatis terkunci ketika `pc.locked == true`.
   - Atur `Player Camera` dan `Interact Distance` (default `5`, samakan dengan `TargetDetector.detectDistance`).
3. **Pada GameObject Input Manager (`MobileInputHandler`):**
   - Pasang `MobileInputHandler` dan drag komponen `TargetDetector` ke field `Detector`.

---

## 4. Referensi Lengkap Variabel Inspector

### A. `InspectableObject.cs`
| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
|---|---|---|---|---|
| `title` | `string` | `""` | Wajib (jika dipakai) | Judul objek pada popup. Otomatis diterjemahkan lewat `LocalizationManager.Get(title)`. Contoh: `"Catatan Penjaga Hutan"` atau key `"INSPECT_NOTE_TITLE"`. |
| `isShowing` | `bool` | `false` | Opsional (Internal) | Flag publik status; tidak diubah otomatis oleh script ini (status aktif popup dikelola di `UIObjectPopup.isShowing`). Biarkan `false`. |
| `hasDescription` | `bool` | `false` | **Wajib (`true`)** | Saklar pengaktif popup. Jika `false`, `ShowDescription()` langsung `return` dan popup tidak akan pernah muncul. |
| `description` | `string` (`[TextArea]`) | `""` | Wajib | Deskripsi panjang objek pada `descriptionText`. Mendukung lokalisasi lewat `LocalizationManager.Get(description)`. |
| `playerDialog` | `string` (`[TextArea]`) | `""` | Opsional | Kalimat pikiran/monolog pemain. Ditampilkan **instan** di `UnifiedSubtitleUI` (`Text_Player_White`) selama popup terbuka, dan otomatis hilang saat popup ditutup (`Hide()`). |
| `objectImage` | `Sprite` | `null` | Opsional | Gambar/foto ilustrasi objek yang ditampilkan di `UIObjectPopup.objectImage`. |

### B. `UIObjectPopup.cs`
| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
|---|---|---|---|---|
| `panelGroup` | `CanvasGroup` | `null` | **Wajib** | `CanvasGroup` panel popup untuk animasi fade in/out, `interactable`, dan `blocksRaycasts`. Otomatis disembunyikan (`alpha = 0`, `SetActive(false)`) saat `Awake()`. |
| `titleText` | `UnityEngine.UI.Text` | `null` | Wajib | Teks UI legacy untuk menampilkan `title`. Mendukung perubahan font bahasa CJK/Jepang secara otomatis. |
| `descriptionText` | `UnityEngine.UI.Text` | `null` | Wajib | Teks UI legacy untuk menampilkan `description`. |
| `playerText` | `UnityEngine.UI.Text` | `null` | Opsional (Fallback) | Teks UI legacy cadangan untuk `playerDialog`. Jika `UnifiedSubtitleUI` ada di scene, GameObject ini otomatis dinonaktifkan (`SetActive(false)`). |
| `objectImage` | `UnityEngine.UI.Image` | `null` | Opsional | Elemen `Image` UI untuk menampilkan sprite `objectImage`. |
| `fadeDuration` | `float` | `0.8f` | Opsional | Durasi animasi fade in dan fade out (dalam detik). Contoh: `0.35f` untuk transisi lebih responsif. |
| `typeSpeed` | `float` | `0.05f` | Opsional (Legacy) | Kecepatan ketik per karakter pada coroutine lama `TypePlayerText` (header *Typewriter Settings*). Saat ini `Show()` menampilkan `playerDialog` secara **instan** melalui `UnifiedSubtitleUI`. |
| `audioSource` | `AudioSource` | `null` | Opsional | Komponen `AudioSource` untuk memutar suara saat popup dibuka (header *Sound*). |
| `popupSound` | `AudioClip` | `null` | Opsional | Klip audio (misalnya suara kertas dibuka) yang diputar lewat `PlayOneShot` ketika `Show()` dipanggil. |
| `isShowing` | `bool` | `false` | Read-only (Runtime) | Menandakan popup sedang tampil. Dibaca oleh `TargetDetector` (untuk menyembunyikan crosshair) dan `NPCWandererDialogue`. |

### C. `TargetDetector.cs`
| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
|---|---|---|---|---|
| `playerCamera` | `Camera` | `null` | Opsional (Auto-fallback) | Kamera pemain sebagai asal raycast tengah layar. Jika `null`, otomatis mencari `Camera.main` saat `Update()`. |
| `detectDistance` | `float` | `5f` | Opsional | Jarak maksimum raycast deteksi dalam meter. Contoh: `4f` atau `5f`. |
| `targetDot` | `GameObject` | `null` | Wajib | UI crosshair titik standar yang tampil saat tidak membidik objek interaktif. Otomatis mati saat `UIObjectPopup.isShowing == true`. |
| `eyeIcon` | `GameObject` | `null` | Wajib | UI ikon mata yang menyala saat membidik collider bertag `object_info`, memiliki `InspectableObject`, atau memiliki `NPCWandererDialogue`. |

### D. `PlayerInteract.cs`
| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
|---|---|---|---|---|
| `playerCamera` | `Camera` | `null` | Opsional (Auto-fallback) | Kamera untuk `ScreenPointToRay(Input.mousePosition)`. Jika `null`, otomatis memakai `Camera.main`. |
| `interactDistance` | `float` | `5f` | Opsional | Jarak maksimum klik mouse di PC (meter). Pastikan nilainya tidak lebih kecil dari `TargetDetector.detectDistance`. |

### E. `MobileInputHandler.cs`
| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
|---|---|---|---|---|
| `detector` | `TargetDetector` | `null` | **Wajib** | Referensi ke `TargetDetector` di scene untuk memanggil `detector.TryInteract()` saat layar disentuh di luar elemen UI. |

---

## 5. Contoh Kasus & Pengisian Nyata

### Kasus: Membuat Papan Pengumuman Pos Kehutanan di Desa Karhutla

**Struktur GameObject:**
- Nama GameObject: `Prop_PapanPengumuman_Pos1`
- **Tag:** `object_info`
- **Layer:** `Default`
- **Komponen pada GameObject yang SAMA:**
  1. `MeshFilter` & `MeshRenderer` (atau parent dengan child mesh)
  2. `BoxCollider` (`Is Trigger = false`, `Size = (1.4, 1.8, 0.25)`)
  3. `InspectableObject`

**Pengisian Inspector `InspectableObject`:**
- `Title`: `Papan Peringatan Karhutla`
- `Is Showing`: `[ ]` *(biarkan tidak dicentang)*
- `Has Description`: `[✓]` *(WAJIB dicentang)*
- `Description`:
  > PERINGATAN DARURAT: Kabut asap pekat mulai menyelimuti sektor selatan desa. Seluruh warga harap segera mengungsi ke posko timur dan dilarang memasuki hutan tanpa lentera.
- `Player Dialog`:
  > "Jadi benar desa ini sudah dikosongkan sejak kebakaran kemarin... Aku harus segera mencari jalan keluar sebelum gelap total."
- `Object Image`: `Sprite_PapanPeringatan_Karhutla`

**Hasil di Game:**
1. Pemain mendekat dalam jarak ≤ `5` meter dan mengarahkan kamera ke papan → `targetDot` hilang, `eyeIcon` muncul.
2. Pemain klik kiri (PC) atau tap layar (Mobile) → `UIObjectPopup` muncul dengan animasi fade in selama `0.8` detik menampilkan judul, gambar, dan deskripsi papan, disertai suara `popupSound`.
3. Pada saat bersamaan, kalimat `"Jadi benar desa ini sudah dikosongkan..."` langsung tampil **instan** berwarna putih di bagian bawah layar melalui `UnifiedSubtitleUI` (`Text_Player_White`).
4. Crosshair (`targetDot` & `eyeIcon`) otomatis tersembunyi selama popup terbuka.
5. Saat pemain menekan tombol **Close** (`UIObjectPopup.Hide()`), panel melakukan fade out dan `UnifiedSubtitleUI.HideInspectPlayerDialog()` langsung membersihkan teks putih di bawah layar.

---

## 6. Troubleshooting Umum

| Gejala / Masalah | Penyebab | Solusi |
|---|---|---|
| Ikon mata (`eyeIcon`) muncul saat dibidik, tetapi diklik tidak terjadi apa-apa. | 1. Checkbox **`hasDescription`** pada `InspectableObject` belum dicentang (`false`).<br>2. Di PC, `BoxCollider` berada di child object sedangkan `InspectableObject` ada di parent (`PlayerInteract` memakai `GetComponent`, bukan `GetComponentInParent`). | 1. Centang **`Has Description = true`** di Inspector.<br>2. Pindahkan `BoxCollider` dan `InspectableObject` ke **GameObject yang sama**. |
| Ikon mata tidak pernah muncul saat membidik objek. | 1. Objek tidak memiliki Collider.<br>2. Jarak pemain melebihi `TargetDetector.detectDistance` (`5f`).<br>3. Objek terhalang collider lain (misalnya trigger zone besar atau tembok).<br>4. Tag bukan `object_info` dan tidak ada komponen `InspectableObject` di parent/diri sendiri. | Pastikan ada `BoxCollider` di objek, atur Tag ke `object_info`, periksa apakah ada collider penghalang di depan objek (ubah collider trigger non-interaktif ke layer `Ignore Raycast`), dan sesuaikan `detectDistance`. |
| Popup muncul tetapi `playerDialog` tidak terlihat di layar. | 1. `playerDialog` dibiarkan kosong.<br>2. Sedang ada dialog NPC aktif (`UnifiedSubtitleUI` memberi prioritas lebih tinggi ke NPC Dialogue).<br>3. `CANVAS_NPC_SUBTITLE` belum ada dan `UIObjectPopup.playerText` juga `null`. | Pastikan `playerDialog` terisi, pastikan tidak sedang dalam dialog NPC, dan pastikan `CANVAS_NPC_SUBTITLE` dengan `UnifiedSubtitleUI` sudah di-bake di scene. |
| Di Mobile, tap layar memunculkan `NullReferenceException` di `MobileInputHandler`. | Field `detector` di `MobileInputHandler` belum diisi, atau tidak ada `EventSystem` di scene (`EventSystem.current` bernilai `null`). | Hubungkan komponen `TargetDetector` ke field `detector` dan pastikan ada objek `EventSystem` aktif di Hierarchy scene. |
| Klik di PC tetap tidak merespons walau semua sudah benar. | `GameControll.IsGameStarted` masih `false` atau `PlayerController.locked` sedang `true`. | Pastikan game sudah dimulai (bukan masih di cutscene/menu start) dan status player tidak sedang terkunci. |
| Popup tidak bisa ditutup setelah terbuka. | Tombol Close di panel UI belum dihubungkan ke `UIObjectPopup.Hide()`, atau `fadeDuration` belum selesai sehingga `panelGroup.interactable` masih `false`. | Hubungkan `OnClick()` tombol Close ke `UIObjectPopup.Hide()` dan pastikan `fadeDuration` bernilai wajar (mis. `0.3`–`0.8` detik). |
