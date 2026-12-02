# 15. Modern Horror HUD Generator, Horror Scene Creator, UI Theme Manager & Build Automation Tools

## Ringkasan Fungsi

Dokumen ini menjelaskan 4 perangkat produktivitas (*Editor Tools* dan *Runtime Theme Manager*) yang mempercepat pembuatan level baru, penyeragaman visual horor modern, upgrade scene lama secara aman, hingga otomatisasi build Android (AssetBundle + APK) dalam satu klik.

1. **`HorrorModernHUDGenerator`**: Utilitas Editor 1-klik untuk menerapkan tampilan **Modern Horror HUD** minimalis (visual-only, **0 logika gameplay diubah**, mendukung *Undo*) sekaligus utilitas *Bake* `CANVAS_STORY_PROLOGUE` & `CANVAS_NPC_SUBTITLE` agar dapat diedit secara visual di Scene View.
2. **`HorrorSceneCreatorWindow`**: Jendela Editor 3-tab (*Buat Scene Baru*, *Kelola / Hapus Scene*, *Upgrade Scene Aktif & Batch Upgrade*) berbasis `Base_Horror_Template.unity` (atau `Sleep_Paralysis.unity`) yang otomatis menyusun hierarki ke 7 kategori rapi, mendaftarkan scene ke Build Settings, men-generate dokumen cerita `.md`, serta menyediakan auto-backup sebelum upgrade.
3. **`HorrorUIThemeManager`**: Sistem *Runtime Auto-Theming* (`DontDestroyOnLoad`) yang otomatis memberi nuansa horor konsisten (palet *Obsidian*, *Blood Red*, *Antique Gold*, font `ImpactLabelReversed` / `CreepyBlood`, shadow & outline) di seluruh scene gameplay tanpa menghapus sprite asli.
4. **`HorrorBuildAutomationEditor`**: Utilitas Editor & CLI Batchmode untuk menjalankan optimasi terrain/scene otomatis, membangun **AssetBundle Android**, dan mem-build **`indigo.apk`** dalam 1 klik.

### Daftar Script Terkait

| Script | Path Relatif | Menu Path di Unity Editor |
| :--- | :--- | :--- |
| `HorrorModernHUDGenerator.cs` | `Assets/CUSTOM/Script/Editor/HorrorModernHUDGenerator.cs` | • `Horror Tools/UI/Terapkan Modern Horror HUD (Active Scene)`<br>• `Horror Tools/UI/Bake CANVAS_STORY_PROLOGUE & CANVAS_NPC_SUBTITLE (Visual Edit)` |
| `HorrorSceneCreatorWindow.cs` | `Assets/CUSTOM/Script/Editor/HorrorSceneCreatorWindow.cs` | • `Tools/Horror Scene Creator`<br>• `Tools/Nightmare Side/Upgrade All Gameplay Scenes`<br>• `Tools/Nightmare Side/Create or Rebuild Base Template Scene` |
| `HorrorUIThemeManager.cs` | `Assets/CUSTOM/Script/Graphics/HorrorUIThemeManager.cs` | *(Otomatis saat runtime via `[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]`)* |
| `HorrorBuildAutomationEditor.cs` | `Assets/CUSTOM/Script/Editor/HorrorBuildAutomationEditor.cs` | • `Horror Tools/Build/★ BUILD ALL (AssetBundle + APK) ★`<br>• `Horror Tools/Build/1. Build AssetBundle (All - Android)`<br>• `Horror Tools/Build/2. Build APK Android (indigo.apk)` |

---

## Prasyarat di Proyek & Scene

1. **Aset Sprite & Prefab Modern Horror HUD** (wajib untuk `HorrorModernHUDGenerator`):
   - Folder `Assets/CUSTOM/Texture/UI_HUD/` berisi 12 sprite PNG:
     `HUD_ArrowLeft.png`, `HUD_ArrowRight.png`, `HUD_JoystickMoveBG.png`, `HUD_JoystickLookBG.png`, `HUD_JoystickKnob.png`, `HUD_CircleButtonBG.png`, `HUD_StaminaRing.png`, `HUD_IconRun.png`, `HUD_ButtonCrouch.png`, `HUD_UpgradeBadge.png`, `HUD_IconSettings.png`, `HUD_IconEye.png`.
   - Prefab slot: `Assets/CUSTOM/Prefabs/UI/ItemSlot_HorrorHUD.prefab`.
2. **Master Scene & Base Template** (wajib untuk `HorrorSceneCreatorWindow`):
   - Master acuan: `Assets/CUSTOM/Scenes/Sleep_Paralysis/Sleep_Paralysis.unity`.
   - Base template (dapat dibuat dari window): `Assets/CUSTOM/Scenes/Templates/Base_Horror_Template.unity`.
3. **Font Horor di `Resources`** (untuk `HorrorUIThemeManager`):
   - `Assets/Resources/HorrorFonts/ImpactLabelReversed` (`BodyHorrorFont`).
   - `Assets/Resources/HorrorFonts/CreepyBlood` (`HeaderHorrorFont`, fallback ke `ImpactLabelReversed`).
4. **Konfigurasi Build Android** (wajib untuk `HorrorBuildAutomationEditor`):
   - Platform aktif / modul **Android Build Support** terpasang di Unity Editor.
   - Daftar scene yang ingin dibuild sudah dicentang di `File > Build Settings` / `Build Profiles`.

---

## Cara Menggunakan (Langkah Step-by-Step di Unity Editor)

### A. Menerapkan Modern Horror HUD & Bake Canvas Dialog (`HorrorModernHUDGenerator`)

1. Buka scene gameplay yang memiliki elemen HUD standar (`Inventory`, `MenuButton`, `PicturesCount`, `JoystickMovement`, `JoystickLook`, `CrouchButton`, `RunButtonBG`, `Icon Eye`).
2. Klik menu **`Horror Tools > UI > Terapkan Modern Horror HUD (Active Scene)`**.
3. Generator akan memperbarui 5 modul HUD secara otomatis (dengan dukungan penuh *Undo*):
   - **Inventory (Kiri Atas)**: Container menjadi transparan, menambahkan tombol panah `InventoryArrowLeft` & `InventoryArrowRight` yang dihubungkan ke komponen `InventoryScrollButtons`, menyembunyikan scrollbar horizontal lama, serta mengganti `Inventory.m_slotPrefab` ke `ItemSlot_HorrorHUD.prefab`.
   - **MenuButton & PicturesCount (Kanan Atas)**: Mengganti ikon gear putih bersih (menonaktifkan `MenuButton_BlackBG`) dan merapikan counter kertas `0/10`.
   - **Dual Joystick (Bawah Kiri & Kanan)**: Mengatur ulang ukuran `JoystickMovement` & `JoystickLook` (`250x250`) beserta knob `GetChild(0)` (`86x86`) agar tetap kompatibel dengan `JoystickControll.cs`.
   - **Crouch & Run Button (Diagonal Kanan)**: Mengubah `RunBar` menjadi ring tipis *Radial 360*, memasang ikon lari putih, badge upgrade `^` (`openStaminaPanelButton`), merapikan `STAMINA AMOUNT TEXT`, dan menyembunyikan ikon petir lama (`Image`).
   - **Icon Eye (Tengah Layar)**: Menata ulang ikon mata berukuran `46x46`.
4. Untuk mengedit tampilan prolog & subtitle NPC secara visual di Scene View, klik **`Horror Tools > UI > Bake CANVAS_STORY_PROLOGUE & CANVAS_NPC_SUBTITLE (Visual Edit)`**.
   - Menu ini akan memastikan `CANVAS_STORY_PROLOGUE` (`Panel_LightningFlash`, `Panel_FadeBlack`, `Text_ObjectiveMisi`) terhubung ke `KarhutlaStoryPrologue`, serta `CANVAS_NPC_SUBTITLE` (`Subtitle_TextOnly_Container`, `Text_Warga_Orange`, `Text_Player_White`, `Button_Next_Dialogue`) terpasang dan ter-wire ke `UnifiedSubtitleUI`.
5. Tekan **`Ctrl+S` / `Cmd+S`** untuk menyimpan perubahan scene.

### B. Membuat, Mengelola, & Meng-upgrade Scene (`HorrorSceneCreatorWindow`)

1. Buka menu **`Tools > Horror Scene Creator`**.
2. **Tab 1 — Buat Scene Baru**:
   - *(Opsional pertama kali)* Klik **Buat Base Template Sekarang** (atau via menu `Tools > Nightmare Side > Create or Rebuild Base Template Scene`) untuk membuat `Base_Horror_Template.unity`.
   - Isi **Nama Scene Baru** (spasi otomatis diubah menjadi `_`), target folder akan otomatis ke `Assets/CUSTOM/Scenes/<NamaScene>/`.
   - Pilih **Pilihan Hantu Utama**, atur jumlah **Target Kertas** (`1–20`), **Jumlah Titik Spawn Kertas**, centang props interaktif (pintu terkunci, kunci, lemari, win trigger, jumpscare, inspectable, NPC interaktif, pills), pilih **Preset Suasana**, opsi Terrain 50x50, Bake NavMesh, Modern HUD, dan teks Intro Cutscene.
   - Klik **`BUAT SCENE BARU BERSIH (DI CUSTOM/SCENES/)`**.
   - Scene baru otomatis disusun ke **7 folder root hierarki**, didaftarkan ke *Build Settings*, di-bake NavMesh-nya, dan dibuatkan kerangka cerita di `Assets/CUSTOM/Story/Story_<NamaScene>.md`.
3. **Tab 2 — Kelola / Hapus Scene**:
   - Menampilkan seluruh scene di bawah `Assets/CUSTOM/Scenes/`.
   - Klik **Buka Scene** untuk langsung membuka, atau **HAPUS SCENE & FOLDER** untuk menghapus folder khusus level sekaligus mencabutnya dari *Build Settings* (scene sistem seperti `Sleep_Paralysis`, `MainMenu`, `LoadScene`, dan `GameStartScene` diproteksi dan tidak bisa dihapus).
4. **Tab 3 — Upgrade Scene Aktif & Batch Upgrade**:
   - Buka scene lama yang sudah disimpan ke disk (bukan `Sleep_Paralysis`).
   - Centang modul upgrade yang diinginkan (Auto-Backup ke `Assets/CUSTOM/Scenes/Backups/`, Susun 7 Kategori Hierarki tanpa mengubah posisi dunia environment, injeksi `CANVAS GLOBAL`, `Panel Show Object`, `GhostFade2D JUMPSCARE`, NPC Interaktif, Terrain 50x50, Wiring Player & POV Ghost Camera, UI Theme, Modern HUD).
   - Klik **`UPGRADE & RAPIKAN SCENE '<NamaScene>' SEKARANG`**, atau gunakan tombol **Batch Upgrade** (bisa juga lewat `Tools > Nightmare Side > Upgrade All Gameplay Scenes`) untuk memproses seluruh scene dalam `GameplayScenesToUpgrade` sekaligus.

### C. Menggunakan `HorrorUIThemeManager`

1. **Tidak perlu dipasang manual di scene!** Script memiliki atribut `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]` yang otomatis membuat GameObject `[HorrorUIThemeManager]` (`DontDestroyOnLoad`) dan menjalankan `ApplyHorrorThemeToScene()` setiap kali scene selesai dimuat.
2. **Aturan Pengecualian Bawaan**:
   - Di scene **`MainMenu`** (`IsMainMenuScene`): warna & font tidak ditimpa otomatis (hanya menjalankan `SettingsLayoutController.ApplyLayoutToScene()`).
   - Elemen di bawah **`CANVAS_STORY_PROLOGUE`**, **`CANVAS_NPC_SUBTITLE`**, **`TipText`**, dan **`PrintText` / `Cutscene`** dilindungi agar tetap sesuai desain visual Editor (hanya font Jepang CJK yang disesuaikan bila bahasa Jepang aktif).
   - Tombol `MenuButton` yang memakai sprite Modern HUD (`HUD_IconSettings*`) tidak akan dipasangi kotak hitam `MenuButton_BlackBG`.
3. Jika ingin memanggil ulang secara manual dari script atau Editor tool, panggil `HorrorUIThemeManager.ApplyHorrorThemeToScene();`.

### D. Melakukan Build Otomatis (`HorrorBuildAutomationEditor`)

1. **Lewat Menu Unity Editor**:
   - **`Horror Tools > Build > 1. Build AssetBundle (All - Android)`**: Menjalankan optimasi terrain/scene Karthulia (`KarthuliaTerrainHutanOptimizerOnly`, `KarthuliaMobileOptimizer`), memastikan tag bundle `karthulia` pada `Karthulia.unity`, lalu mem-build seluruh AssetBundle ke folder `AssetBundles/Android`.
   - **`Horror Tools > Build > 2. Build APK Android (indigo.apk)`**: Membaca seluruh scene yang dicentang di *Build Settings* dan menghasilkan `indigo.apk` di root proyek, lalu membuka folder hasil di Finder/Explorer.
   - **`Horror Tools > Build > ★ BUILD ALL (AssetBundle + APK) ★`**: Menjalankan langkah 1 diikuti langkah 2 secara berurutan.
2. **Lewat CLI / Batchmode (CI/CD)**:
   - Jalankan Unity dengan argumen `-executeMethod HorrorBuildAutomationEditor.BuildAllBatch` atau `HorrorBuildAutomationEditor.BuildAndroidAPKBatch`.
   - Set environment variable `UNITY_KEYSTORE_PASS` (dan opsional `UNITY_KEYALIAS_PASS`) untuk release signing; jika kosong, tool otomatis fallback sementara ke debug signing (`useCustomKeystore = false`) lalu mengembalikannya di blok `finally`.

---

## Referensi Lengkap Variabel, Parameter Window & Konstanta

> **Catatan:** Karena 3 dari 4 script merupakan *Editor Tools* (`static class` / `EditorWindow`) dan 1 script adalah *Static/Singleton Runtime Theme Manager*, tabel berikut mendokumentasikan seluruh opsi UI EditorWindow, properti statis, dan konstanta konfigurasi yang tepat sesuai kode sumber.

### 1. `HorrorSceneCreatorWindow.cs` — Tab "Buat Scene Baru"

| Nama Variabel (UI Label) | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :--- | :--- |
| `sceneName` (*Nama Scene Baru*) | `string` | `"Level_Baru_01"` | Wajib | Nama scene & folder tujuan di `Assets/CUSTOM/Scenes/<NamaScene>/`. |
| `selectedGhost` (*Pilihan Hantu Utama*) | `GhostTemplateType` | `Kuntilanak` | Wajib | Enum: `Kuntilanak`, `Genderuwo`, `Pocong`, `DeadWoman_Bawaan`. |
| `requiredPapersCount` (*Target Kertas Dicari*) | `int` (Slider 1–20) | `5` | Wajib | Mengisi `GameControll.m_needPicturesCount`. |
| `paperSpawnCount` (*Jumlah Titik Spawn Kertas*) | `int` (Slider `required`–30) | `12` | Wajib | Jumlah `ItemSpawnPlace` (`m_paperSpawnPoint = true`) yang disebar acak di radius 8–22m. |
| `includeLockedDoor` | `bool` | `true` | Opsional | Memasang `Locked_Door_To_Exit` (`AutomaticDoor`, `m_locked = true`, `m_keyId = 5`) beserta dinding kiri-kanan. |
| `includeKey` | `bool` | `true` | Opsional | Memasang `Key_School_Exit` (`Item`, `itemID = 5`, `itemName = "Kunci Pintu Keluar"`). |
| `includeCupboard` | `bool` | `true` | Opsional | Memasang lemari interaktif `Interact_Cupboard`. |
| `includeWinTrigger` | `bool` | `true` | Opsional | Mempertahankan `WinTrigger` (`GameEndTrigger`) di grup Puzzle. |
| `includeJumpscareTemplate` | `bool` | `true` | Opsional | Menyertakan `GhostFade2D JUMPSCARE (Template)` yang otomatis di-wire ke Player & kamera. |
| `includeInspectableExample` | `bool` | `true` | Opsional | Membuat contoh dokumen `InspectableDocument_Example` (`InspectableObject`). |
| `includeNPCInteractive` | `bool` | `true` | Opsional | Memasang prefab `NPC_Interactive_Wanderer` di depan Player. |
| `includePillsSpawnPoints` | `bool` | `true` | Opsional | Mengaktifkan pembuatan titik spawn Eye Pills. |
| `pillsSpawnCount` (*Jumlah Titik Pills*) | `int` (Slider 1–10) | `3` | Opsional | Jumlah `ItemSpawnPlace` (`m_eyePillsSpawnPoint = true`) di radius 7m. |
| `selectedAtmosphere` (*Preset Suasana*) | `AtmosphereType` | `SleepParalysis_Indoor` | Wajib | Enum: `SleepParalysis_Indoor` (tanpa kabut), `HauntedForest_Foggy` (fog density `0.025`), `PitchBlack` (fog hitam `0.04`, light `0.01`). |
| `includeStarterFloor` | `bool` | `true` | Opsional | Menyertakan lantai awal di grup Environment. |
| `useTerrainInsteadOfPlane` | `bool` | `true` | Opsional | Jika `true`, membuat Terrain 50x50 teroptimasi; jika `false`, memakai `NavmeshPlane` / Plane biasa. |
| `autoBakeNavMesh` | `bool` | `true` | Opsional | Menjalankan auto-bake `NavMeshSurface` / `NavMeshBuilder` setelah scene selesai dibuat. |
| `includeModernHUD` | `bool` | `true` | Opsional | Langsung menerapkan `HorrorModernHUDGenerator.ApplyToActiveScene(false)` ke scene baru. |
| `setStartCutsceneText` | `bool` | `true` | Opsional | Mengaktifkan pengisian teks prolog awal pada `GameControll.m_cutsceneText`. |
| `cutsceneIntroText` | `string` | `"Lorem ipsum..."` | Opsional | Teks prolog ketikan awal saat scene dimulai. |

### 2. `HorrorSceneCreatorWindow.cs` — Tab "Upgrade Scene Aktif"

| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi |
| :--- | :--- | :--- | :--- | :--- |
| `upgradeBackupScene` | `bool` | `true` | Opsional (Disarankan) | Menyimpan salinan backup ke `Assets/CUSTOM/Scenes/Backups/<Nama>_Backup_<timestamp>.unity`. |
| `upgradeOrganizeHierarchy` | `bool` | `true` | Opsional | Mengelompokkan objek root ke 7 kategori rapi tanpa mengubah *world position*. |
| `upgradeInjectCutsceneCanvas` | `bool` | `true` | Opsional | Menyalin `CANVAS GLOBAL` (`GlobalCutsceneController`) dari `Sleep_Paralysis` jika belum ada. |
| `upgradeInjectUIObjectPopup` | `bool` | `true` | Opsional | Menyalin `Panel Show Object` (`UIObjectPopup`) jika belum ada. |
| `upgradeInjectJumpscare` | `bool` | `true` | Opsional | Menyalin `GhostFade2D JUMPSCARE (Template)` jika belum ada. |
| `upgradeInjectNPCInteractive` | `bool` | `true` | Opsional | Memasang `NPC_Interactive_Character` jika belum ada `NPCWandererDialogue`. |
| `upgradeEnsureTerrain` | `bool` (`static`) | `true` | Opsional | Memastikan scene punya Terrain 50x50 teroptimasi (`TerrainOptimizer.EnsureSceneHasOptimizedTerrain`). |
| `upgradeWirePlayerAndGhost` | `bool` | `true` | Opsional | Menghubungkan `GameControll.player`, `enemy`, `m_enemyModes`, `m_enemyHeadCamera`, dan jumpscare. |
| `upgradeApplyUITheme` | `bool` | `true` | Opsional | Menjalankan `HorrorUIThemeManager.ApplyHorrorThemeToScene()`. |
| `upgradeApplyModernHUD` | `bool` | `true` | Opsional | Menjalankan `HorrorModernHUDGenerator.ApplyToActiveScene(false)`. |

### 3. `HorrorUIThemeManager.cs` (Konfigurasi Statis & Palet Warna)

| Nama Variabel Statis | Tipe | Nilai Default | Fungsi |
| :--- | :--- | :--- | :--- |
| `ForceImpactLabelInAllParts` | `bool` | `true` | Memaksa penggunaan font `ImpactLabelReversed` (`BodyHorrorFont`) di seluruh UI teks gameplay (kecuali teks CJK Jepang & elemen yang dikecualikan). |
| `PanelObsidianColor` | `Color` | `(0.08, 0.07, 0.10, 0.94)` | Warna tint gelap untuk panel/window standar. |
| `PanelVignetteBorder` | `Color` | `(0.18, 0.05, 0.07, 0.95)` | Warna border vignette darah halus. |
| `HeaderBloodRed` | `Color` | `(0.85, 0.14, 0.14, 1)` | Warna judul bahaya (`Warning`, `You Die`, `Lose`). |
| `HeaderAntiqueGold` | `Color` | `(0.88, 0.72, 0.25, 1)` | Warna judul standar, XP, dan harga. |
| `TextBoneWhite` | `Color` | `(0.89, 0.86, 0.82, 1)` | Warna teks deskripsi/lore (parchment). |
| `TextWeatheredGray` | `Color` | `(0.68, 0.65, 0.62, 1)` | Warna teks abu-abu sekunder. |
| `TextDangerCrimson` | `Color` | `(0.92, 0.18, 0.18, 1)` | Warna teks peringatan/merah. |
| `TextVictoryMint` | `Color` | `(0.55, 0.90, 0.70, 1)` | Warna judul kemenangan (`Free`, `Win`, `Escape`). |
| `BtnNormalColor` / `BtnHighlightColor` / `BtnPressedColor` / `BtnSelectedColor` / `BtnDisabledColor` | `Color` | Obsidian / Merah Darah / Darah Kering / Crimson / Abu Transparan | Palet `ColorBlock` untuk tombol UI standar (tombol ikon mobile tetap dipaksa putih tajam). |
| `SliderBgColor` / `SliderFillColor` / `SliderHandleColor` | `Color` | Obsidian / Blood Red / Brass Gold | Palet otomatis untuk seluruh komponen `Slider` (`Background`, `fillRect`, `handleRect`). |

### 4. `HorrorModernHUDGenerator.cs` & `HorrorBuildAutomationEditor.cs` (Konstanta Jalur Aset)

| Script | Konstanta | Nilai | Keterangan |
| :--- | :--- | :--- | :--- |
| `HorrorModernHUDGenerator` | `SpriteRoot` | `"Assets/CUSTOM/Texture/UI_HUD/"` | Folder wajib berisi 12 sprite PNG Modern HUD. |
| `HorrorModernHUDGenerator` | `SlotPrefabPath` | `"Assets/CUSTOM/Prefabs/UI/ItemSlot_HorrorHUD.prefab"` | Prefab slot inventory kotak gelap yang otomatis di-assign ke `Inventory.m_slotPrefab`. |
| `HorrorBuildAutomationEditor` | `BUNDLE_OUTPUT_DIR` | `"AssetBundles/Android"` | Direktori keluaran AssetBundle Android. |
| `HorrorBuildAutomationEditor` | `APK_OUTPUT_PATH` | `"indigo.apk"` | Nama dan lokasi file APK hasil build di root proyek. |
| `HorrorBuildAutomationEditor` | `KARTHULIA_SCENE` | `"Assets/CUSTOM/Scenes/Karthulia/Karthulia.unity"` | Path scene Karthulia yang otomatis dioptimasi dan diberi tag bundle `karthulia`. |
| `HorrorBuildAutomationEditor` | `BUNDLE_NAME` | `"karthulia"` | Nama AssetBundle target untuk scene Karthulia. |

---

## Contoh Kasus & Contoh Pengisian Nyata

### Kasus 1: Membuat Level Baru "Desa_Terlarang" Siap Main dalam 1 Menit

1. Buka `Tools > Horror Scene Creator` -> tab **Buat Scene Baru**.
2. Isi konfigurasi:
   - `Nama Scene Baru`: `Desa Terlarang` (otomatis menjadi `Assets/CUSTOM/Scenes/Desa_Terlarang/Desa_Terlarang.unity`).
   - `Pilihan Hantu Utama`: `Genderuwo`.
   - `Target Kertas Dicari`: `8`, `Jumlah Titik Spawn Kertas`: `15`.
   - Centang seluruh props interaktif + `Jumlah Titik Pills`: `4`.
   - `Preset Suasana`: `HauntedForest_Foggy`.
   - Centang `Sertakan Lantai Dasar / Terrain` + `Gunakan Terrain 50x50 Teroptimasi` + `Bake NavMesh Otomatis` + `Terapkan Modern Horror HUD (Minimalis)`.
   - `Teks Cutscene`: `"Kabut malam menyelimuti Desa Terlarang. Aku harus mencari 8 catatan warga dan keluar dari sini sebelum fajar."`
3. Klik **`BUAT SCENE BARU BERSIH (DI CUSTOM/SCENES/)`**.
4. Setelah selesai, langsung buka `Assets/CUSTOM/Story/Story_Desa_Terlarang.md` untuk melengkapi naskah dan mulai menata bangunan di bawah folder `--- [7. ENVIRONMENT (EDIT HERE)] ---`.

### Kasus 2: Menyeragamkan Tampilan HUD & Build APK Rilis Android

1. Buka scene gameplay target -> jalankan `Horror Tools > UI > Terapkan Modern Horror HUD (Active Scene)` -> tekan `Cmd+S` / `Ctrl+S`.
2. Pastikan scene target sudah dicentang pada `File > Build Settings`.
3. Jalankan `Horror Tools > Build > ★ BUILD ALL (AssetBundle + APK) ★`.
4. Ambil hasil AssetBundle di `AssetBundles/Android/` untuk diunggah ke server aset, dan ambil file `indigo.apk` di root proyek untuk diuji di perangkat Android.

### Kasus 3: Menjalankan Build Otomatis via Terminal (Batchmode)

```bash
UNITY_KEYSTORE_PASS="password_keystore" \
UNITY_KEYALIAS_PASS="password_alias" \
/Applications/Unity/Hub/Editor/<VERSI>/Unity.app/Contents/MacOS/Unity \
  -batchmode -quit -projectPath "/Users/hanafidesar/Nightmare Side Nusantara" \
  -executeMethod HorrorBuildAutomationEditor.BuildAllBatch \
  -logFile build_android.log
```

---

## Troubleshooting Umum

| Gejala / Masalah | Penyebab | Solusi |
| :--- | :--- | :--- |
| **Dialog "Modern Horror HUD - Asset Hilang"** | Salah satu dari 4 sprite inti (`HUD_JoystickMoveBG.png`, `HUD_CircleButtonBG.png`, `HUD_StaminaRing.png`, `HUD_IconSettings.png`) tidak ada di `Assets/CUSTOM/Texture/UI_HUD/` atau Texture Type belum diatur ke **Sprite (2D and UI)**. | Pastikan seluruh 12 file PNG ada di `Assets/CUSTOM/Texture/UI_HUD/` dan ubah *Texture Type* masing-masing menjadi `Sprite (2D and UI)` lalu klik *Apply*. |
| **Sebagian elemen HUD tidak berubah setelah menjalankan Modern Horror HUD** | Nama GameObject di Hierarchy scene berbeda dari nama target yang dicari `FindSceneObjectByName` (`Inventory`, `MenuButton`, `PicturesCount`, `JoystickMovement`, `JoystickLook`, `CrouchButton`, `RunButtonBG`, `Icon Eye`). | Periksa ejaan persis (case-sensitive) nama GameObject HUD pada Canvas scene Anda. |
| **Error "Master scene acuan tidak ditemukan" saat membuat scene baru** | File `Assets/CUSTOM/Scenes/Sleep_Paralysis/Sleep_Paralysis.unity` dipindahkan atau diganti namanya. | Kembalikan scene master ke path tersebut, atau buat terlebih dahulu `Base_Horror_Template.unity`. |
| **Teks kustom di scene gameplay berubah warna/font secara otomatis saat Play** | `HorrorUIThemeManager` berjalan otomatis di `AfterSceneLoad` dan mengubah font semua `Text` ke `ImpactLabelReversed`. | Letakkan elemen teks yang ingin bebas dari tema otomatis di bawah `CANVAS_STORY_PROLOGUE` atau `CANVAS_NPC_SUBTITLE`, atau beri nama mengandung `TipText` / `Cutscene` / `PrintText`. |
| **Build APK gagal dengan pesan "Tidak ada scene yang di-centang"** | Daftar `EditorBuildSettings.scenes` kosong atau semua scene dalam kondisi *unchecked*. | Buka `File > Build Settings` (atau `Build Profiles`), tambahkan dan centang minimal `MainMenu` serta scene gameplay yang dibutuhkan. |
| **Build batchmode gagal karena dialog password Keystore** | Environment variable `UNITY_KEYSTORE_PASS` tidak diisi dan ada keystore custom yang error, atau password salah. | Pastikan `UNITY_KEYSTORE_PASS` dan `UNITY_KEYALIAS_PASS` benar. Jika hanya ingin build debug APK via batchmode, kosongkan kedua variabel tersebut agar tool otomatis beralih ke debug signing. |
| **Musuh di scene hasil Upgrade berpindah ke koordinat `(18, 0, 18)`** | `UpgradeSceneByPath()` memiliki pengaman otomatis: jika jarak musuh dengan Player `< 15f` meter, musuh dipindahkan ke `(18, 0, 18)` agar pemain tidak langsung mati saat spawn. | Sesuaikan kembali posisi awal musuh di dalam folder `--- [2. CHARACTERS & ENEMIES] ---` jika level Anda menggunakan layout ruangan sempit. |
