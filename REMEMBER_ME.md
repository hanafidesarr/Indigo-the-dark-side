# Remember Me — Daftar Ide & Catatan Pengembangan

File ini menyimpan ide-ide fitur, otomasi, dan rencana pengembangan yang ingin diingat & dikerjakan di kemudian hari.

- Tanya **"apa ide saya?"** → Agent akan membaca dan merangkum daftar dari file ini.
- Katakan **"simpan ide ini"** → Agent akan menambahkan ide baru ke bagian bawah daftar di file ini.

---

## Daftar Ide

### 1. [x] Menu 1-Klik Fitur Reusable (`Horror Tools/Fitur/`) & Standar Menu Editor
- **Tanggal dicatat:** 2026-12-03
- **Status:** Menu 1-klik Unity Editor sudah terpasang rapi di **`Horror Tools/Fitur/`** (`HorrorReusableFeatureSpawner.cs`, mencakup seluruh kategori `A. UI, Dialog & Interaksi`, `B. Cutscene, Trigger & Transisi`, dan `C. Horor, AI & Lingkungan` dari `docs/fitur/`).
- **Aturan Permanen:** Seluruh menu custom Unity Editor **WAJIB** disimpan di bawah top-level tunggal **`Horror Tools/`** berdasarkan kategori (`Build/`, `Ads/`, `Scene/`, `UI/`, `Fitur/`, `Storyline/`, `Utility/`).
- **Lanjutan Opsional (Belum Dikerjakan):** `[ ]` Membuat Antigravity Skill Auto-Builder di `.agents/skills/` jika nanti ingin spawn fitur langsung lewat 1 perintah chat.
- **Referensi:** `docs/fitur/README.md`, `Assets/CUSTOM/Script/Editor/HorrorReusableFeatureSpawner.cs`, `agent.md`

### 2. [ ] Ide Lore Besar / Game Baru: Identitas "Makhluk Itu" = Rahwana (Dasamuka)
- **Tanggal dicatat:** 2026-12-12
- **Status:** `[ ]` Ide konsep *overarching universe* (potensi dikembangkan ke sekuel / game besar tersendiri).
- **Ringkasan:** Sosok villain terakhir **"Makhluk Itu"** yang sedang dipersiapkan kedatangannya oleh Sang Dukun ("Mbah") dan Pak Bayu direncanakan adalah **Rahwana (Dasamuka)** dari kisah pewayangan Nusantara.
- **Detail & Kaitan Lore:**
  - Sangat cocok dengan aturan tumbal **dendam & rasa bersalah** (Dasamuka = 10 wajah / simbol amarah, keserakahan, dan nafsu).
  - Karena skalanya sangat besar dan bisa melebar luas, di *Indigo: The Dark Side* Chapter 1 cukup disebut samar sebagai **"Makhluk Itu"** terlebih dahulu, sementara pengungkapan penuh & klimaks Rahwana bisa dikembangkan untuk kisah besar / game baru berikutnya.
- **Referensi:** `Assets/CUSTOM/Story/Story_Karhutla.md`

### 3. [x] Lock Permanen Daftar Tree & Detail Mesh di Terrain (`Paint Trees` & `Paint Details`)
- **Tanggal dicatat:** 2026-12-15
- **Status:** `[x]` Aktif permanen (dicatat juga di `GEMINI.md` dan semua auto-injector script telah dinonaktifkan).
- **Ringkasan:** Daftar objek di **Paint Trees** (`treePrototypes`) dan **Paint Details** (`detailPrototypes`) pada Terrain (terutama `Terrain_Desa_Karthulia`) sudah **FIXED**.
- **Aturan:** Dilarang menambah kembali tree yang sudah dihapus user atau mengubah daftar tree/detail mesh secara otomatis lewat script — perubahan hanya dilakukan oleh user sendiri di Inspector.
- **Referensi:** `GEMINI.md`, `Assets/CUSTOM/Script/Editor/NPCWandererDialogueEditor.cs`, `Assets/CUSTOM/Script/Editor/KarthuliaDesaGrassAndTreesAutoSetup.cs`
