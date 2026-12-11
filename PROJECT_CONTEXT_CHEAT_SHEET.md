# PROJECT CONTEXT CHEAT SHEET — NIGHTMARE SIDE NUSANTARA
> **DOKUMEN RUJUKAN CEPAT UNTUK AI AGENT & DEVELOPER**  
> Gunakan dokumen ini sebagai peta jalan instan untuk menemukan scene, script, prefab, dan aturan performa tanpa perlu melakukan pencarian teks (*grep*) yang berat.

---

## 1. Quick Tech Stack & Performance Profile

* **Game Engine:** Unity 6 (`6000.0.58f2`)
* **Active Render Pipeline:** **Built-in Render Pipeline** (`m_CustomRenderPipeline: {fileID: 0}`).
  * ⚠️ **DILARANG:** Memasang shader URP (`Universal Render Pipeline/*`) seperti `Terrain/Lit` atau `Particles/Unlit` karena akan membuat material pink dan APK freeze saat build.
* **Target FPS:** 60 FPS stabil di Mobile (RAM 3GB) & Desktop.
* **Lighting & Shadow Rules:**
  * **Senter Player (`Spot Light`):** WAJIB menyalakan bayangan (`ShadowQuality.HardOnly` di mobile). JANGAN pernah matikan shadow senter agar cahaya tidak tembus dinding/lantai.
  * **Jarak Bayangan (`shadowDistance`):** Dibatasi maksimal `20m - 25m` (Mobile) dan `40m - 50m` (Desktop).
  * **Shadow Cascades:** `1 Cascade` di Mobile untuk memangkas overdraw render texture bayangan.
  * **Pixel Lights:** Maksimal 2 realtime lights (Senter + 1 lampu terdekat).
  * **MSAA:** Dimatikan total (`antiAliasing = 0`) di Mobile untuk menekan konsumsi fillrate GPU.
  * **Texture Mipmaps:** `streamingMipmapsActive = true` (Budget 256MB di Mobile / 512MB di Desktop).
  * **Manager Pengatur:** Ditangani secara otomatis oleh [`HorrorGraphicsManager.cs`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/CUSTOM/Script/Graphics/HorrorGraphicsManager.cs).

---

## 2. Tabel Pemetaan Cepat Scene (Scene Quick-Lookup)

Gunakan tabel ini untuk langsung mengetahui lokasi file scene, naskah cerita, dan script pembangunnya:

| Nama Scene / Prompt User | File Scene Unity (`.unity`) | Naskah Cerita / Lore | Script Builder / Fitur Kunci | Objek Penting di Scene |
| :--- | :--- | :--- | :--- | :--- |
| **Karthulia / Karhutla** | [`Assets/CUSTOM/Scenes/Karthulia/Karthulia.unity`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/CUSTOM/Scenes/Karthulia/Karthulia.unity) | [`Story_Karhutla.md`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/CUSTOM/Story/Story_Karhutla.md) | `KarthuliaCampfireBuilder.cs`<br>`KarhutlaStoryPrologue.cs`<br>`KarthuliaAtmosphereController.cs` | `Campfire_ApiUnggun_Besar`<br>`Terrain_Hutan` (Malam)<br>`Terrain_Desa` (Siang)<br>`Flames_Api_Besar`<br>`Cube_Jurang_Trigger` |
| **Kampung Gajah** | [`Assets/CUSTOM/Scenes/Kampung_Gajah/Kampung_Gajah.unity`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/CUSTOM/Scenes/Kampung_Gajah/Kampung_Gajah.unity) | `Assets/CUSTOM/Story/` | `HorrorSceneCreatorWindow.cs` | Bangunan terbengkalai, patung gajah, wahana berhantu. |
| **School Demo** | [`Assets/CUSTOM/Scenes/School_Demo/School_Demo.unity`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/CUSTOM/Scenes/School_Demo/School_Demo.unity) | `Assets/CUSTOM/Story/` | `HorrorSceneCreatorWindow.cs` | Koridor sekolah tua, ruang kelas, loker, meja guru. |
| **Gua Jepang** | [`Assets/CUSTOM/Scenes/Gua_Jepang/Gua_Jepang.unity`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/CUSTOM/Scenes/Gua_Jepang/Gua_Jepang.unity) | `Assets/CUSTOM/Story/` | `HorrorSceneCreatorWindow.cs` | Lorong bunker tanah berbatu, gerbang terowongan militer. |
| **Morgue** | [`Assets/CUSTOM/Scenes/Morgue/Morgue.unity`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/CUSTOM/Scenes/Morgue/Morgue.unity) | `Assets/CUSTOM/Story/` | `HorrorSceneCreatorWindow.cs` | Ruang otopsi mayat, lemari pendingin jenazah, lampu neon berkedip. |
| **Sleep Paralysis** | [`Assets/CUSTOM/Scenes/Sleep_Paralysis/Sleep_Paralysis.unity`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/CUSTOM/Scenes/Sleep_Paralysis/Sleep_Paralysis.unity) | `docs/STORY_AND_SLEEP_PARALYSIS_FLOW.md` | `CatMeow.cs`<br>`GlobalCutsceneController.cs` | Kamar tidur gelap, kasur player, entitas penindih tidur. |
| **Base Template** | [`Assets/CUSTOM/Scenes/Templates/Base_Horror_Template.unity`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/CUSTOM/Scenes/Templates/Base_Horror_Template.unity) | `AI_RULES.md` | Blueprint generator | Master 7 kategori untuk membuat level baru. |
| **Boot: Start Game** | [`Assets/HorrorEyes/HE Project/Scenes/GameStartScene.unity`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/HorrorEyes/HE%20Project/Scenes/GameStartScene.unity) | - | `AssetBundleSkyboxShaderFixer.cs` | `Dummy_Terrain_APK_Fix` (ringan, 0 draw calls). |
| **Boot: Main Menu** | [`Assets/HorrorEyes/HE Project/Scenes/MainMenu.unity`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/HorrorEyes/HE%20Project/Scenes/MainMenu.unity) | - | Template Core | UI menu pembuka, tombol Play & Pengaturan. |
| **Boot: Scene Loader**| [`Assets/HorrorEyes/HE Project/Scenes/LoadScene.unity`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/HorrorEyes/HE%20Project/Scenes/LoadScene.unity) | - | Template Core | Layar transisi loading antar level. |

---

## 3. Kamus Komponen & Script Utama (Reuse First)

Sebelum menulis skrip baru, gunakan sistem yang telah teruji berikut:

| Kebutuhan Fitur | Komponen / Script | Lokasi File | Catatan Cara Pakai |
| :--- | :--- | :--- | :--- |
| **Dialog / Dokumen Surat** | `InspectableObject`<br>`UIObjectPopup` | `Assets/CUSTOM/Script/` | Beri Tag `"Interact"`. Isi `title`, `description`, `playerDialog`. Otomatis memunculkan popup teks saat ditekan tombol tangan. |
| **NPC / Monster Jalan Acak** | `RandomWalker` | `Assets/CUSTOM/Script/RandomWalker.cs` | Menggunakan `NavMeshAgent`. Otomatis menggerakkan animasi `anim.SetBool("Walk", true)`. |
| **Patroli Titik Hantu** | `Enemy.wayPoints` | `Assets/HorrorEyes/HE Project/Scripts/Enemy/` | Menggunakan container tunggal `WayPoints` per scene. Titik patroli dijadikan child transforms. |
| **Cutscene Teks & Kamera** | `GlobalCutsceneController`<br>`CutsceneTrigger` | `Assets/CUSTOM/Script/Cutscene/` | Terpasang pada `-----CANVAS GLOBAL--------------------`. Mendukung lock kontrol, teks typewriter, kedipan mata, & fade hitam. |
| **Kamera Hantu (POV Ghost)** | `EnemyEyesCamera` | `Assets/HorrorEyes/HE Project/Scripts/` | Pasang di kepala hantu. Ikon mata di HUD memanggil `GameControll.SetEnemyEyes()`. |
| **Jumpscare & Kamera Goyang**| `AdvancedGhostJumpScare`<br>`CameraShake` | `Assets/CUSTOM/Script/Ghost Effect/` | Trigger yang memutar hantu menghadap pemain, audio teriak, dan screen shake. |
| **Efek Tetesan Hujan di Layar**| `CameraRainDropsOverlay` | `Assets/CUSTOM/Script/Environment/` | Efek tetes air & kondensasi pada Canvas Overlay tanpa membebani GPU di HP RAM 3GB. |
| **Hujan Mengikuti Pemain** | `RainFollowPlayer` | `Assets/CUSTOM/Script/Environment/` | Partikel jarum hujan tipis yang melayang mengikuti posisi player. |
| **Cahaya Api Unggun Berkedip** | `FireLightFlicker` | `Assets/CUSTOM/Script/Environment/` | Variasi intensitas lembut acak pada `Point Light` api unggun. |
| **Generator Jalur & Pembatas Pagar** | `TrailWaypointPath`<br>`TrailWaypointPathEditor` | `Assets/CUSTOM/Script/Trail/`<br>`Assets/CUSTOM/Script/Editor/` | Sistem Waypoint balap untuk jalur jalan setapak. Menghasilkan pagar & continuous collider di kiri & kanan jalur. Mendukung gizmo visual realtime, drag point di Scene View, dan tombol 1-klik generate. |
| **Iklan Interstitial & Reward** | `InterstitialAds`<br>`RewardedAds` | `Assets/CUSTOM/Script/Ads/` | Interstitial saat Game Over / Win. Rewarded video untuk pil mata / stamina. |

---

## 4. Standar Hierarki 7 Kategori Scene (Wajib Konsisten)

Setiap scene gameplay harus disusun ke dalam 7 root folder hierarki berikut:

```
Hierarki Scene:
  ├── --- [1. SYSTEMS & MANAGERS] ---      -> GameManager, NavMesh Surface, EventSystem, Ads
  ├── --- [2. CHARACTERS & ENEMIES] ---    -> Player, Flashlight, Ghost_Main, NPC
  ├── --- [3. PUZZLES, KEYS & PICTURES] - -> WinTrigger, Locked Doors, Items, Pictures, Spawners
  ├── --- [4. CUTSCENES & UI POPUP] ---    -> GlobalCutsceneController, UIObjectPopup, Triggers
  ├── --- [5. JUMPSCARE TRIGGERS] ---      -> GhostFade2D, AdvancedGhostJumpScare
  ├── --- [6. LIGHTING & ATMOSPHERE] ---   -> Directional Light, Skybox, Fog, Point Lights
  └── --- [7. ENVIRONMENT (EDIT HERE)] --- -> Dinding, lantai, pohon, jalan, bebatuan, furnitur
```

---

## 5. Protokol Kerja & Komunikasi AI (Consultative Decision & Quick-Choice Protocol)

1. **Konsultasi dengan Quotation & Pilihan (Consultative Decision):**
   * Ketika ada keputusan desain, koordinat penempatan, ide baru, atau keraguan terkait requirements, AI WAJIB mengajukan pertanyaan ber-tanda kutip (*quotations*) disertai opsi pilihan berganda terstruktur.
   * Setiap opsi harus siap-pilih (*enter-ready*) dengan opsi **(Rekomendasi)** di urutan pertama, sehingga pengguna bisa langsung memilih atau menekan Enter.
2. **Immediate Execution Upon Selection:**
   * Begitu pengguna memilih opsi (misal: "1", "A", atau menekan Enter pada opsi rekomendasi), AI LANGSUNG mengeksekusi implementasi pada scene/kode tanpa menunda atau melempar pertanyaan konfirmasi berulang.
3. **Targeted Lookup:** Gunakan tabel di Bagian 2 untuk langsung melompat ke file scene/script yang relevan (hindari full-repo grep).
4. **Preserve Coordinates:** Saat memindahkan objek di hierarki, gunakan selalu `transform.SetParent(target, true)` atau `worldPositionStays = true`.
5. **Validasi Cepat:** Pastikan tidak ada syntax error C# dan periksa `git status` sebelum menyelesaikan tugas.
6. **Cek Gudang Aset Pusat Sebelum Menambah Objek Baru:** Sebelum mencari aset eksternal atau membuat mesh/prop baru, **WAJIB** cek dulu aset yang sudah ada di `Assets/` dan di Master Asset Library lokal `/Users/hanafidesar/Axeonsoft_AssetLibrary/` (katalog: `/Users/hanafidesar/Axeonsoft_AssetLibrary/CATALOG_&_LICENSES.md`), lalu copy selektif dari folder `GameReady/`.

---

## 6. Standar Desain Pembatas Jalur & Tabrakan (Boundary & Collision Standard)

Untuk memastikan pengalaman eksplorasi horor yang imersif, rapi, dan bebas bug di seluruh scene (terutama Karthulia/outdoor level):
1. **Natural Barrier First (Hemat Draw Call & Realistis):**
   * Gunakan kontur lereng bukit/tebing alami yang curam (>45 derajat) sebagai pembatas alami.
   * DILARANG memasang pagar di lereng tinggi/terjal yang sudah mustahil dipanjat oleh *PlayerController*. Pagar hanya dipasang di area jalan terbuka/landai di mana pemain rentan menyimpang atau keluar batas (*out-of-bounds*).
2. **Desain Pagar Modular Seragam (`Pagar_TrailA`):**
   * Seluruh pagar di scene outdoor hutan/jalur setapak harus menggunakan modul seragam yang identik dengan `Pagar_TrailA_Kiri_1` (2 tiang silinder, 2 palang horizontal kayu kubus).
   * Spasi antar palang/tiang dibuat agak renggang secara visual (nuansa alami hutan), tetapi collider dasarnya saling bersambung.
3. **Anti-Stuck Collider (Continuous Sliding):**
   * `BoxCollider` induk pagar dibuat saling bertumpuk (*overlap*) $10 - 20\text{ cm}$ di setiap belokan dan sambungan, membentuk dinding tak terlihat yang rata dan licin tanpa celah tajam.
   * Ujung akhir pagar (sebelum tebing/bukit) WAJIB ditanam masuk (*embedded*) minimal $0.5 - 1.0\text{ meter}$ ke dalam dinding tebing batu atau lereng tanah. DILARANG menyisakan celah sempit berjarak $30 - 50\text{ cm}$ antara ujung pagar dan tebing agar kapsul pemain tidak terjepit (*stuck*).
   * Lebar jalur jalan setapak antara pagar kiri dan kanan dijaga lapang minimal $3.5 - 4.5\text{ meter}$.
4. **Anti-Softlock Jurang (Funnel Pagar & Dual-Safety Fall Trigger):**
   * Pagar memandu dan menyempitkan jalur pemain (*funneling*) menuju celah bibir jurang tepat sebelum `Cube_Jurang_Trigger`.
   * Pagar berakhir tepat $1.5 - 2.5\text{ meter}$ sebelum bibir jurang.
   * Collider `Cube_Jurang_Trigger` harus diperlebar mencakup seluruh bentang bibir tebing ($40 - 50\text{ meter}$) sehingga pemain dijamin pasti memicu transisi cutscene desa dan tidak pernah jatuh ke ruang kosong (*void/softlock*).
5. **Sistem Waypoint Tiled & Pertigaan Jalan (`TrailWaypointPath`):**
   * Menggunakan pengulangan modul pagar rapat (*tiled*) setiap 3 meter (`fenceUnitLength = 3.0f`) menyusuri titik-titik waypoint. Collider bersumber langsung dari `BoxCollider` prefab pagar itu sendiri tanpa collider terpisah.
   * Untuk pertigaan jalan (seperti cabang ke area box cutter perkemahan), gunakan sistem **Branch Path**: Titik cabang otomatis membuka celah (*gap*) pada pagar utama di sisi yang dipilih dan menumbuhkan sub-jalur cabang baru tanpa tabrakan collider.
6. **Auto-Hide Pagar pada Tebing/Daratan Tinggi (Invisible Wall Collider):**
   * Ketika sisi jalur waypoint bersinggungan dengan bukit/tebing yang tingginya $\ge 1.0\text{m}$ dibanding jalan setapak (`highGroundThreshold = 1.0f`), **objek visual pagar otomatis dihilangkan (tidak di-spawn)** agar dinding tebing bukit berfungsi sebagai batas visual alami dan menghemat draw calls.
   * Dinding collider (`BoxCollider`) di ruas tersebut **TETAP dipasang dan ditinggikan ke atas ($3.5 - 4.5\text{m}$)** sebagai *invisible barrier* agar pemain tidak bisa mendaki atau melompati tebing.
   * Di Scene View Gizmo, ruas tebing ini ditandai dengan garis batas berwarna ungu terang.

