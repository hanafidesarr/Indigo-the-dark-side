# 08 — Trail Waypoint Path (Generator Jalur & Pagar Modular)

## 1. Judul & Ringkasan Fungsi

**Trail Waypoint Path** adalah tool *editor-time* (`[ExecuteAlways]`) untuk merancang jalur jalan setapak berbasis titik-titik **Waypoint** yang dapat digeser langsung di Scene View, lalu secara otomatis men-generate pagar modular rapat bersambung (*tiled*) di sisi **Kiri** dan **Kanan** jalur beserta `BoxCollider` solidnya.

Fitur utama:
- **Menempel ke Terrain (Multi-Terrain Aware)**: Menggunakan `Physics.RaycastAll` ke `TerrainCollider`/mesh tanah (dengan fallback `Terrain.SampleHeight`) untuk menempelkan titik waypoint dan ketinggian pagar.
- **Sistem Pertigaan / Cabang Jalan (`PathBranch`)**: Membuka celah (*gap*) otomatis pada pagar di sisi Kanan atau Kiri di titik waypoint percabangan dan membuat jalur cabang `TrailWaypointPath` baru.
- **Perlindungan Bukit/Tebing Tinggi (`autoHideFenceOnHighGround`)**: Jika tanah di samping jalur lebih tinggi dari permukaan tengah jalur (`>= highGroundThreshold`), model visual pagar otomatis dihilangkan agar tidak menembus tebing dan digantikan **BoxCollider dinding tak terlihat** (*Invisible Wall*) setinggi `wallColliderHeight + heightDiff`.
- **Fallback Pagar Prosedural**: Jika `fencePrefab` tidak diisi, script otomatis mencari `Assets/CUSTOM/prefab/Pagar_TrailA.prefab`; jika tetap tidak ditemukan, script membangun pagar kayu prosedural (2 tiang silinder + 2 palang kayu).
- **Custom Inspector & Scene Handles**: Dilengkapi tombol aksi cepat di Inspector dan handle geser berlabel (`WP 1`, `WP 2`, ...) di Scene View.

### Daftar Script Terkait
1. **`TrailWaypointPath.cs`** — `Assets/CUSTOM/Script/Trail/TrailWaypointPath.cs`
   - Komponen utama generator jalur, pagar, pertigaan, deteksi terrain, dan visualisasi Gizmo.
   - Berisi enum **`BranchSide`** (`Kanan`, `Kiri`) dan class serializable **`PathBranch`**.
2. **`TrailWaypointPathEditor.cs`** — `Assets/CUSTOM/Script/Editor/TrailWaypointPathEditor.cs`
   - Custom Inspector dengan panel status, tombol tambah waypoint, snap ke tanah, buat cabang, bangun semua pagar, hapus pagar, serta `PositionHandle` + label `WP #` langsung di Scene View.

---

## 2. Prasyarat di Scene

- **Terrain atau Permukaan Tanah ber-Collider**:
  - Diperlukan jika `snapToTerrain = true` agar fungsi `GetGroundY()` bisa mendeteksi ketinggian tanah (prioritas `TerrainCollider` / GameObject bernama mengandung `"Terrain"`, lalu collider non-trigger lain, lalu `Terrain.activeTerrains`).
- **Prefab Pagar Modular** *(opsional, direkomendasikan)*:
  - Default proyek: `Assets/CUSTOM/prefab/Pagar_TrailA.prefab` dengan panjang dasar `3.0` meter pada sumbu **Z** lokal (forward).
  - *Penting*: Saat generate, script mengubah skala sumbu **Z** (`localScale.z = actualStep / unitLength`) dan menambahkan/menyesuaikan komponen `BoxCollider` pada root prefab pagar.
- **Konvensi Penamaan Child**:
  - Script mengenali semua child langsung sebagai titik **Waypoint**, **KECUALI** child yang:
    - Merupakan `leftBoundaryContainer` / `rightBoundaryContainer`, atau
    - Namanya diawali `"Batas_"`, `"Pagar_"`, atau `"Cabang_"`, atau
    - Memiliki komponen `TrailWaypointPath`.
  - Pastikan jangan menamai titik waypoint dengan awalan `"Batas_"`, `"Pagar_"`, atau `"Cabang_"`.

---

## 3. Cara Menggunakan (Step-by-Step di Unity Editor)

### A. Membuat Jalur Utama
1. Buat Empty GameObject di Hierarchy, beri nama misalnya `Trail_JalanHutan`.
2. Klik **Add Component** → tambahkan **`TrailWaypointPath`**.
3. Di Inspector, atur **`pathWidth`** (lebar jalan setapak, misal `4.2` meter) dan drag prefab pagar ke **`fencePrefab`** *(atau kosongkan untuk memakai `Pagar_TrailA.prefab` secara otomatis)*.
4. Klik tombol biru **`+ Tambah Titik Waypoint`** minimal 2 kali (akan membuat child `Waypoint_1`, `Waypoint_2`, dst. berjarak 5m ke depan).
5. Geser setiap titik waypoint langsung di Scene View menggunakan **Position Handle** (setiap titik berlabel kuning `WP 1`, `WP 2`, ...).
   - **Garis Kuning**: Garis tengah jalan.
   - **Garis Biru Muda**: Batas pagar kiri.
   - **Garis Merah Muda**: Batas pagar kanan.
   - **Garis Ungu**: Segmen tebing tinggi (pagar visual otomatis hilang, diganti collider tinggi).
   - **Garis Hijau Neon**: Celah bukaan pertigaan (*branch opening*).
6. Klik tombol kuning **`Snap Waypoint ke Tanah`** agar semua titik menempel rata ke permukaan Terrain.
7. *(Opsional)* Klik **`Setel Kaki Pagar Pas Menempel Tanah (+0.55m)`** jika ingin mengembalikan `fenceHeightOffset = 0.55f` dan `snapToTerrain = true`.
8. Klik tombol hijau besar **`★ BANGUN SEMUA PAGAR (JALUR UTAMA & CABANG) ★`**.
   - Script otomatis membuat container `Batas_Kiri_Container` dan `Batas_Kanan_Container` lalu mengisi seluruh pagar modular (`Pagar_Kiri_1`, `Pagar_Kanan_1`, atau `Pagar_Kiri_Tebing_Collider_1` di area tebing).

### B. Membuat Pertigaan / Jalur Cabang (`PathBranch`)
1. Pastikan jalur utama sudah memiliki minimal 3 waypoint.
2. Pada Inspector jalur utama, klik tombol oranye **`+ Buat Jalur Cabang / Pertigaan dari Waypoint Terdekat`** *(jika tidak memilih waypoint tertentu, default akan dibuat di `atWaypointIndex = 1`, sisi `BranchSide.Kanan`)*.
3. Sesuaikan pengaturan cabang di list **`branches`** pada Inspector jalur utama:
   - Ubah `branchName`, `atWaypointIndex` (indeks mulai dari `0`, jadi `WP 2` = indeks `1`), dan `side` (`Kanan` atau `Kiri`).
4. Pilih child GameObject `Cabang_...` di Hierarchy, lalu tambahkan & atur posisi `Waypoint_1`, `Waypoint_2`, dst. milik jalur cabang tersebut.
5. Kembali pilih jalur utama, lalu klik **`★ BANGUN SEMUA PAGAR (JALUR UTAMA & CABANG) ★`** untuk men-generate ulang jalur utama (dengan celah pertigaan terbuka) sekaligus semua jalur cabangnya.

### C. Membersihkan / Mengubah Ulang Pagar
- Setiap kali posisi waypoint atau parameter diubah, cukup klik **`★ BANGUN SEMUA PAGAR (JALUR UTAMA & CABANG) ★`** lagi (script otomatis membersihkan pagar lama sebelum membangun ulang).
- Untuk menghapus pagar saja tanpa membangun ulang, klik tombol merah **`Bersihkan Pagar Hasil Generate`**.

---

## 4. Referensi Lengkap Variabel Inspector

### A. `TrailWaypointPath`

#### Header: `=== PENGATURAN LEBAR JALUR ===`
| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :--- | :--- |
| `pathWidth` | `float` (`Range 2.0–15.0`) | `4.2f` | Wajib | Total lebar jalan setapak (meter) antara batas pagar kiri dan batas pagar kanan. Contoh: `4.5`. |

#### Header: `=== MODULAR FENCE & COLLIDER ===`
| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :--- | :--- |
| `fencePrefab` | `GameObject` | `null` | Opsional *(otomatis fallback ke `Pagar_TrailA.prefab`)* | Prefab 1 modul pagar yang disusun rapat sepanjang jalur. Jika null dan prefab default tidak ada, akan dibangun pagar kayu prosedural. |
| `fenceUnitLength` | `float` (`Range 1.0–6.0`) | `3.0f` | Wajib | Panjang dasar 1 modul prefab pagar (meter) pada sumbu Z. Digunakan menghitung jumlah modul dan skala Z per segmen. Contoh: `3.0`. |

#### Header: `=== KETINGGIAN & OFFSET TANAH ===`
| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :--- | :--- |
| `snapToTerrain` | `bool` | `true` | Opsional | Jika `true`, posisi Y waypoint baru, titik batas pagar, dan deteksi tinggi bukit otomatis mengambil ketinggian permukaan Terrain. |
| `fenceHeightOffset` | `float` (`Range -1.0–2.0`) | `0.55f` | Opsional | Offset vertikal (meter) untuk mengkompensasi pivot prefab pagar agar kaki tiang menapak pas di tanah. Contoh: `0.55` untuk `Pagar_TrailA.prefab`, `0.0` bila pivot prefab sudah di dasar kaki. |

#### Header: `=== PERLINDUNGAN BUKIT TINGGI (AUTO-HIDE PAGAR & WALL COLLIDER) ===`
| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :--- | :--- |
| `autoHideFenceOnHighGround` | `bool` | `true` | Opsional | Jika `true`, model visual pagar tidak ditampilkan saat tanah sisi samping lebih tinggi dari tengah jalan (`>= highGroundThreshold`), diganti BoxCollider dinding tak terlihat. |
| `highGroundThreshold` | `float` (`Range 0.1–3.0`) | `0.5f` | Opsional | Ambang beda tinggi tanah (meter) antara sisi pagar dan tengah jalan untuk mengaktifkan mode auto-hide tebing. Contoh: `0.5`. |
| `wallColliderHeight` | `float` (`Range 2.0–8.0`) | `4.0f` | Opsional | Tinggi dasar BoxCollider penahan tebing (meter); tinggi aktualnya adalah `wallColliderHeight + heightDiff`. Contoh: `4.5`. |
| `colliderThickness` | `float` (`Range 0.2–2.0`) | `0.6f` | Opsional | Ketebalan BoxCollider (sumbu X lokal, dalam meter) untuk pagar tanah datar maupun dinding tebing. Contoh: `0.6`. |

#### Header: `=== SISTEM PERTIGAAN / CABANG JALUR ===`
| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :--- | :--- |
| `branches` | `List<PathBranch>` | `[]` | Opsional | Daftar percabangan (pertigaan) yang bermula dari jalur ini. |

#### Header: `=== VISUAL GIZMO SCENE VIEW ===`
| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :--- | :--- |
| `showGizmos` | `bool` | `true` | Opsional | Menampilkan atau menyembunyikan garis & bola Gizmo jalur di Scene View. |
| `pathCenterColor` | `Color` | `RGBA(1.0, 0.85, 0.2, 0.95)` *(Kuning)* | Opsional | Warna bola waypoint & garis tengah jalur. |
| `leftBoundaryColor` | `Color` | `RGBA(0.2, 0.8, 1.0, 0.9)` *(Biru Muda)* | Opsional | Warna garis batas pagar sisi kiri. |
| `rightBoundaryColor` | `Color` | `RGBA(1.0, 0.3, 0.3, 0.9)` *(Merah Muda)* | Opsional | Warna garis batas pagar sisi kanan. |
| `branchOpeningColor` | `Color` | `RGBA(0.2, 1.0, 0.3, 0.95)` *(Hijau Neon)* | Opsional | Warna garis batas pada ruas yang menjadi celah bukaan pertigaan. |
| `waypointNodeRadius` | `float` | `0.5f` | Opsional | Radius bola Gizmo pada setiap titik Waypoint di Scene View. |

#### Header: `=== KONTAINER HASIL GENERATE ===`
| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :--- | :--- |
| `leftBoundaryContainer` | `Transform` (`[SerializeField]`) | `null` *(otomatis dibuat)* | Opsional (Otomatis) | Child container penampung pagar sisi kiri (`Batas_Kiri_Container`). Otomatis dibuat oleh `EnsureContainers()`. |
| `rightBoundaryContainer` | `Transform` (`[SerializeField]`) | `null` *(otomatis dibuat)* | Opsional (Otomatis) | Child container penampung pagar sisi kanan (`Batas_Kanan_Container`). Otomatis dibuat oleh `EnsureContainers()`. |

---

### B. Elemen `PathBranch` (Di dalam List `branches`) & Enum `BranchSide`

**Enum `BranchSide`**: `Kanan`, `Kiri`.

| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :--- | :--- |
| `branchName` | `string` | `"Cabang_Baru"` | Opsional | Nama identifikasi cabang. Contoh: `"Pos_Kemah_Barat"`. |
| `atWaypointIndex` | `int` | `1` | Wajib | Indeks berbasis-0 dari waypoint utama tempat pertigaan dibuka (`0` = `WP 1`, `1` = `WP 2`, dst.). *Catatan*: Ruas sebelum dan sesudah indeks ini (`i == atWaypointIndex || i + 1 == atWaypointIndex`) akan dilewati pagarnya pada sisi `side`. |
| `side` | `BranchSide` | `BranchSide.Kanan` | Wajib | Sisi pagar yang dibuka sebagai mulut pertigaan (`Kanan` atau `Kiri`). |
| `openingWidth` | `float` (`Range 2.0–10.0`) | `4.2f` | Opsional | Nilai referensi lebar bukaan (meter) saat membuat cabang. *(Catatan kode: celah aktual pada `IsBranchGapSegment` membuka penuh segmen di sekitar `atWaypointIndex`, sehingga jarak antar waypoint di sekitar pertigaan menentukan lebar celah fisik).* |
| `branchPath` | `TrailWaypointPath` | `null` | Wajib | Referensi komponen `TrailWaypointPath` pada GameObject cabang agar ikut ter-generate saat `GenerateAllPathsAndBranches()` dijalankan. |

---

## 5. Contoh Kasus & Contoh Pengisian Nyata

### Kasus 1: Jalur Pendakian Hutan dengan 1 Pertigaan ke Area Kemah (Di Samping Tebing)
**Skenario**: Membuat jalan setapak hutan selebar `4.2m` sepanjang 6 titik waypoint. Di `WP 3` (indeks `2`), ada pertigaan ke kanan menuju area tenda/kotak cutter. Di sisi kiri terdapat tebing curam sehingga pagar visual harus otomatis hilang tetapi player tetap tidak bisa memanjat tebing.

**Pengisian pada Jalur Utama (`Trail_HutanUtama`)**:
- Waypoints (child): `Waypoint_1` s.d. `Waypoint_6` (rapatkan jarak `Waypoint_2`–`Waypoint_3`–`Waypoint_4` sekitar `2.5m`–`3m` agar lebar bukaan mulut pertigaan pas!).
- `pathWidth`: `4.2`
- `fencePrefab`: `Assets/CUSTOM/prefab/Pagar_TrailA.prefab`
- `fenceUnitLength`: `3.0`
- `snapToTerrain`: `true`
- `fenceHeightOffset`: `0.55`
- `autoHideFenceOnHighGround`: `true`
- `highGroundThreshold`: `0.5`
- `wallColliderHeight`: `4.5`
- `colliderThickness`: `0.6`
- `branches` (1 elemen):
  - **Element 0**:
    - `branchName`: `"Menuju_Kemah"`
    - `atWaypointIndex`: `2` *(membuka sisi kanan di sekitar `WP 3`)*
    - `side`: `BranchSide.Kanan`
    - `openingWidth`: `4.2`
    - `branchPath`: `Trail_HutanUtama/Cabang_Menuju_Kemah`

**Langkah Akhir**:
1. Atur `Waypoint_1` pada `Cabang_Menuju_Kemah` tepat di mulut pertigaan kanan `WP 3`, lalu tambahkan `Waypoint_2`, `Waypoint_3` menuju area kemah.
2. Pilih `Trail_HutanUtama` → klik **`Snap Waypoint ke Tanah`** → klik **`★ BANGUN SEMUA PAGAR (JALUR UTAMA & CABANG) ★`**.

---

## 6. Troubleshooting Umum

| Masalah | Penyebab Umum | Solusi |
| :--- | :--- | :--- |
| **Muncul warning `"Dibutuhkan minimal 2 titik Waypoint..."`** | Child waypoint kurang dari 2, atau nama child diawali `"Batas_"`, `"Pagar_"`, atau `"Cabang_"` sehingga diabaikan oleh `GetWaypoints()`. | Tambahkan minimal 2 waypoint menggunakan tombol `+ Tambah Titik Waypoint` dan jangan ubah awalan namanya menjadi kata-kata terlarang tersebut. |
| **Celah pertigaan terlalu lebar atau terlalu sempit** | `IsBranchGapSegment()` melompati 2 ruas sekaligus (sebelum dan sesudah `atWaypointIndex`), sehingga lebar celah mengikuti jarak antara `WP[index-1]` ke `WP[index+1]`, bukan hanya angka `openingWidth`. | Tambahkan titik waypoint pengapit lebih dekat di sebelum dan sesudah titik pertigaan (misal jarak `2.2m` sebelum dan `2.2m` sesudah `atWaypointIndex`) agar lebar celah pas dengan lebar cabang. |
| **Pagar melayang atau amblas masuk ke tanah** | Nilai `fenceHeightOffset` tidak cocok dengan titik pivot prefab pagar, atau `snapToTerrain = false`. | Aktifkan `snapToTerrain = true`. Untuk `Pagar_TrailA.prefab` gunakan `0.55f`; untuk prefab custom dengan pivot di dasar, turunkan ke `0.0f` lalu generate ulang. |
| **Pagar visual mendadak hilang di beberapa bagian jalan** | Beda tinggi tanah di sisi samping jalur terhadap tengah jalur mencapai `>= highGroundThreshold` (terlihat garis **Ungu** di Scene View), sehingga mode Auto-Hide Tebing aktif dan menggantinya dengan `BoxCollider` tak terlihat. | Jika memang bukan tebing dan ingin pagar tetap terlihat, naikkan `highGroundThreshold` (misal ke `1.2f`–`2.0f`) atau matikan `autoHideFenceOnHighGround = false`, lalu generate ulang. |
| **Pagar berputar/melintang miring atau memanjang tidak wajar** | Prefab pagar custom orientasi panjangnya berada di sumbu X (bukan sumbu Z), atau `fenceUnitLength` tidak sesuai ukuran asli prefab. | Pastikan panjang model prefab menghadap sumbu **Z** lokal (forward) dan samakan `fenceUnitLength` dengan panjang sebenarnya 1 modul prefab. |
| **Waypoint tidak mau menempel saat klik `Snap Waypoint ke Tanah`** | Terrain tidak memiliki `TerrainCollider` atau posisi waypoint lebih dari 80m di bawah/atas tanah (jarak raycast `+80f` ke bawah sepanjang `160f`). | Pastikan Terrain memiliki `TerrainCollider` aktif dan posisikan awal waypoint kira-kira dekat dengan ketinggian tanah sebelum menekan tombol Snap. |
