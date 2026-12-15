# Project Guidelines & Rules

## Penamaan Chat / Sesi Percakapan
- **Wajib menamai chat**: Setiap kali mulai mengerjakan task baru atau sesi baru, otomatis beri judul chat dengan format `[Axeonsoft] Karhutla` (atau disesuaikan dengan topik yang dikerjakan via API `ConversationService/UpdateConversation`).

## Git & Version Control
- **DILARANG melakukan `git commit` atau `git push` secara otomatis/langsung.**
- Selalu tanyakan dan minta persetujuan kepada USER terlebih dahulu sebelum mengeksekusi perintah `git commit` atau `git push`.
- Tampilkan ringkasan file yang diubah dan minta konfirmasi apakah user ingin melakukan commit dan push.

## Daftar Ide & Catatan (`REMEMBER_ME.md`)
- File penyimpanan ide user berada di `REMEMBER_ME.md` di root project.
- Jika USER menanyakan **"apa ide saya?"** (atau sejenisnya seperti *"lihat remember me"*, *"ingatkan ide saya"*), WAJIB baca `REMEMBER_ME.md` terlebih dahulu dan jawab berdasarkan isi file tersebut.
- Jika USER berkata **"simpan ide ini"** (atau *"catat ke remember me"*), tambahkan ide tersebut dengan rapi (nomor urut, status `[ ]`, tanggal, ringkasan, dan detail singkat) ke `REMEMBER_ME.md`.

## Aturan Menu Unity Editor (`Horror Tools/`)
- **JANGAN membuat menu Unity Editor (`[MenuItem]`) untuk perbaikan satu kali (*one-off fix*) atau penyesuaian yang tidak bersifat fitur reusable.**
- Jika perbaikan dapat diselesaikan langsung melalui script runtime otomatis (misal `[RuntimeInitializeOnLoadMethod]`) atau edit langsung pada script/aset terkait, kerjakan langsung tanpa menambah tab/menu baru di Unity Editor.
- Menu di bawah `Horror Tools/` hanya boleh dibuat untuk **fitur reusable** yang memang akan dipakai berulang kali di banyak scene/level (misal spawner prefab/fitur yang perlu diposisikan manual di Scene View).

## Sumber Aset & Master Asset Library (`Axeonsoft_AssetLibrary`)
- **WAJIB cek lokal dulu sebelum mencari/membuat objek baru:** Setiap kali ada instruksi untuk menambah objek, props, bangunan, karakter, atau audio ke dalam game, **selalu periksa terlebih dahulu**:
  1. Aset yang sudah ada di dalam project (`Assets/CUSTOM/` & `Assets/HorrorEyes/`).
  2. Gudang aset pusat di `/Users/hanafidesar/Axeonsoft_AssetLibrary/` (baca katalognya di `/Users/hanafidesar/Axeonsoft_AssetLibrary/CATALOG_&_LICENSES.md`).
- **Copy selektif dari `GameReady/`:** Jika aset ditemukan di `Axeonsoft_AssetLibrary`, salin hanya file yang dibutuhkan dari folder `GameReady/` ke project (jangan di-symlink dan jangan import mentah folder `_Raw/`).

## Aturan Terrain Trees & Details (FIXED — DILARANG UBAH OTOMATIS)
- **Daftar objek pada `Paint Trees` (`treePrototypes`) dan `Paint Details` (`detailPrototypes`) di Terrain (`Terrain_Desa_Karthulia` & `Terrain_Hutan`) sudah FINAL / FIXED.**
- **DILARANG** menambah, menghapus, menimpa, atau memodifikasi `treePrototypes`, `detailPrototypes`, `treeInstances`, maupun `detailLayer` secara otomatis melalui script `[InitializeOnLoad]` atau Editor script apa pun.
- Perubahan daftar pohon maupun detail mesh/grass di Terrain **hanya boleh dilakukan manual oleh USER sendiri di Unity Inspector** (kecuali USER secara eksplisit meminta modifikasi spesifik).
