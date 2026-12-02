# 03. NPC Interaktif & Sistem Dialog (`NPCWandererDialogue`)

## 1. Ringkasan Fungsi

Fitur **NPC Interaktif & Sistem Dialog** mengelola perilaku NPC warga desa maupun karakter cerita yang dapat **berdiri diam**, **berjalan santai acak (Random Wander)**, atau **patroli mengikuti rute Waypoint**, baik menggunakan **NavMesh** maupun **mode jalan manual mengikuti permukaan Terrain** (otomatis jika scene belum memiliki NavMesh).

Ketika pemain mendekat, menyentuh trigger, atau mengklik/membidik NPC, NPC otomatis berhenti, menoleh menghadap pemain, memutar suara dialog (`voiceClip`), dan menampilkan percakapan melalui **`UnifiedSubtitleUI`** (mode tanpa modal: teks NPC kuning jeruk + teks player putih + tombol `Next ▶` / `Selesai ✕`) atau fallback ke **`UIObjectPopup`** jika mode modal diaktifkan.

### Daftar Script Terkait
| Script | Lokasi File | Peran Utama |
|---|---|---|
| `NPCWandererDialogue.cs` | `Assets/CUSTOM/Script/NPC/NPCWandererDialogue.cs` | Controller tunggal (`[DisallowMultipleComponent]`) untuk pergerakan (NavMesh & Ground Walk), animasi, trigger interaksi, audio, UnityEvent, dan tampilan dialog NPC. |
| `UnifiedSubtitleUI.cs` | `Assets/CUSTOM/Script/UI/UnifiedSubtitleUI.cs` | Tujuan utama tampilan dialog tanpa modal (`disableDialogueModal = true`). |
| `TargetDetector.cs` & `PlayerInteract.cs` | `Assets/CUSTOM/Script/Icon eye/TargetDetector.cs`, `Assets/CUSTOM/Script/PlayerInteract.cs` | Mendeteksi collider NPC untuk menampilkan ikon mata (`eyeIcon`) dan memanggil `npc.InteractWithPlayer()`. |

---

## 2. Prasyarat di Scene

1. **GameObject NPC dengan Model & Collider**
   - Pasang `NPCWandererDialogue` pada root GameObject NPC.
   - **Collider interaksi:** Wajib ada minimal satu Collider (misalnya `CapsuleCollider`) agar bisa dibidik `TargetDetector` / diklik `PlayerInteract` (dan/atau collider `Is Trigger = true` jika memakai `triggerOnTouch`).
   - *Catatan:* Script otomatis memanggil `IgnorePlayerCollisions()` sehingga collider NPC tidak akan mendorong/menyangkut dengan collider Player.
   - *Catatan Khusus Editor (`NormalizeChildHierarchy`):* Jika saat `Awake()` / `Start()` di Unity Editor NPC belum memiliki `SkinnedMeshRenderer` di child-nya, script otomatis meng-instantiate prefab `Assets/CUSTOM/SCHOOLL/Prefeb/Character/mabok-man/mabok-man.fbx` lengkap dengan material `redneck_tex.mat` dan `mabok-man.controller`. Jika Anda memakai model NPC custom, pastikan model ber-`SkinnedMeshRenderer` sudah dipasang sebagai child di posisi lokal `(0,0,0)`.
2. **Referensi Player**
   - GameObject pemain sebaiknya memiliki `PlayerController` atau bertag `Player` (fallback terakhir adalah `Camera.main`). Bisa juga di-assign manual ke `playerTransform`.
3. **NavMesh (Opsional)**
   - Jika ingin menggunakan `NavMeshAgent`: tambahkan komponen `NavMeshAgent` dan bake NavMesh pada scene.
   - Jika scene **tidak memiliki NavMesh**, `NPCWandererDialogue` otomatis mendeteksi hal tersebut di `Start()`, menonaktifkan `NavMeshAgent`, dan beralih ke **Ground Walk** mengikuti tinggi `Terrain` + deteksi halangan `SphereCastNonAlloc`.
4. **UI Subtitle (`CANVAS_NPC_SUBTITLE`)**
   - Disarankan `CANVAS_NPC_SUBTITLE` + `UnifiedSubtitleUI` sudah di-bake di scene. Jika tidak ada, `EnsureSubtitleUI()` di script ini tetap mampu membuat `CANVAS_NPC_SUBTITLE` secara otomatis di runtime.

---

## 3. Cara Menggunakan (Step-by-Step di Unity Editor)

### A. Membuat NPC Baru di Scene
1. Buat GameObject kosong di Hierarchy (misal `NPC_PakRT_Desa`) dan letakkan di atas tanah/terrain.
2. Masukkan prefab model 3D karakter NPC sebagai **child** di posisi lokal `(0, 0, 0)` dan rotasi `(0, 0, 0)`.
3. Pada root `NPC_PakRT_Desa`, tambahkan komponen:
   - **`NPCWandererDialogue`**
   - **`CapsuleCollider`** (untuk klik/raycast & touch; aktifkan `Is Trigger` jika ingin memicu `OnTriggerEnter` saat bersentuhan)
   - **`AudioSource`** *(opsional, jika memakai rekaman suara `voiceClip`)*
   - **`NavMeshAgent`** *(opsional, jika scene memiliki NavMesh; tidak perlu jika memakai Ground Walk)*
4. Atur **Animator** pada child model (pastikan `Apply Root Motion = false`). Drag komponen `Animator` ke field `Animator` di Inspector (atau biarkan kosong agar dicari otomatis lewat `GetComponentInChildren<Animator>()`).

### B. Memilih Mode Pergerakan NPC
Pilih salah satu dari 3 pola gerak berikut:
1. **NPC Berdiri Diam di Tempat:**
   - Centang **`Stay In Place = true`**.
   - Atur `Stop Near Player Distance` (default `2.5`) — NPC tetap diam dan akan menoleh ke pemain saat pemain berada dalam jarak tersebut.
2. **NPC Jalan Santai Acak (Random Wander):**
   - Pastikan **`Stay In Place = false`** dan **`Use Waypoints = false`**.
   - Atur **`Wander Radius`** (radius area jalan dari titik spawn awal, terlihat sebagai gizmo bola biru muda di Scene View).
   - Atur `Move Speed`, `Wait Time At Point`, dan `Min Step Distance`.
3. **NPC Patroli Mengikuti Rute Waypoint:**
   - Pastikan **`Stay In Place = false`** dan centang **`Use Waypoints = true`**.
   - Buat beberapa Empty GameObject sebagai titik rute (misal `WP_01`, `WP_02`, `WP_03`) di luar hirarki NPC (agar tidak ikut bergerak bersama NPC!).
   - Masukkan titik-titik tersebut ke array **`Waypoints`**.
   - Centang **`Loop Waypoints = true`** agar patroli berputar terus, dan atur **`Waypoint Stopping Distance`** (default `0.8`).

### C. Mengisi Daftar Dialog (`Dialogues`)
1. Buka lipatan **`Dialogues`** pada header `=== DYNAMIC DIALOGUE ===`.
2. Klik **`+`** untuk menambah elemen `DialogueLine` sebanyak jumlah percakapan yang diinginkan.
3. Isi tiap baris:
   - **`Speaker Name`**: Nama NPC (misal `"Pak RT"`).
   - **`Speech Text`**: Ucapan NPC (tampil kuning jeruk dengan format otomatis `SpeakerName: "SpeechText"`).
   - **`Player Thought`**: Balasan atau pikiran pemain (tampil putih dengan format `"..."`; awalan `"Player:"`, `"Tanya:"`, atau tanda kutip pembungkus otomatis dibersihkan oleh `CleanPlayerText()`).
   - **`Portrait Image`**: Opsional, hanya tampil jika `Disable Dialogue Modal = false`.
   - **`Voice Clip`**: Opsional, audio suara yang diputar via `AudioSource.PlayOneShot` ketika baris ini tampil.

> **PERHATIAN PENTING DARI SOURCE CODE (`EnsureWargaDialogues` & `Awake`):**
> 1. **`EnsureWargaDialogues()`**: Jika daftar `dialogues` kosong (`Count == 0`), **ATAU** `dialogues[0].speakerName` mengandung kata **`"Misterius"`** atau **`"Anak Kecil"`**, script otomatis menimpa seluruh isi `dialogues` dengan **4 dialog bawaan "Warga Desa"**! Pastikan `speakerName` baris pertama diisi nama spesifik Anda (bukan default `"Sosok Misterius"`).
> 2. **Preset Pertama Kali di `Awake()`**: Terdapat 3 flag internal tersembunyi (`proximityDefaultApplied`, `mabokSetupApplied_v4`, `subtitleModeDefaultApplied_v5`). Pada komponen yang benar-benar baru ditambahkan (saat ke-3 flag masih `false`), `Awake()` akan menerapkan nilai awal berikut satu kali: `disableDialogueModal = true`, `triggerOnProximity/Touch/Click = true`, `stayInPlace = false`, `wanderRadius = 5.0f`, `moveSpeed = 0.9f`, `waitTimeAtPoint = 0.2f`, `minStepDistance = 2.0f`. Setelah diserialisasi / disimpan di scene dengan flag sudah `true`, perubahan Inspector Anda tidak akan ditimpa lagi.
> 3. **Alur Tombol Lanjut:** Selama dialog aktif, hanya tombol **`Button_Next_Dialogue`** (`Next ▶` / `Selesai ✕`) atau tombol keyboard **`Space` / `Enter` (`Return`)** yang memajukan percakapan. Tap layar sembarang sengaja dinonaktifkan agar pemain tidak melewatkan dialog secara tidak sengaja. Jika pemain berjalan menjauh melebihi `Mathf.Max(leaveDistanceToResume, triggerDistance + 1.5f)`, dialog otomatis berakhir (`EndDialogue()`).

---

## 4. Referensi Lengkap Variabel Inspector

### A. Struct / Class `DialogueLine` (`[System.Serializable]`)
| Nama Field | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
|---|---|---|---|---|
| `speakerName` | `string` | `"Sosok Misterius"` | **Wajib** | Nama pembicara di awal teks oranye. **Jangan** biarkan mengandung `"Misterius"` atau `"Anak Kecil"` pada elemen index `0` jika tidak ingin ditimpa dialog default Warga Desa. Contoh: `"Pak Darman"`. |
| `speechText` | `string` (`[TextArea(2,4)]`) | `"Tolong... jangan tinggalkan aku sendirian di sini..."` | **Wajib** | Isi ucapan NPC (tampil di `Text_Warga_Orange`). |
| `playerThought` | `string` (`[TextArea(2,4)]`) | `"Siapa orang ini? Kenapa dia bisa berada di tempat terkutuk seperti ini...?"` | Opsional | Balasan atau batin pemain (tampil di `Text_Player_White`). Boleh dikosongkan jika tidak ada balasan pemain. |
| `portraitImage` | `Sprite` | `null` | Opsional | Gambar potret NPC. Hanya dipakai jika `disableDialogueModal = false` (mode `UIObjectPopup`). |
| `voiceClip` | `AudioClip` | `null` | Opsional | Klip suara NPC yang diputar sekali (`PlayOneShot`) saat baris dialog ini muncul. Membutuhkan `audioSource`. |

### B. Enum `DialogueSequence`
| Nilai Enum | Penjelasan di Kode |
|---|---|
| `Sequential` *(default)* | Memutar dialog berurutan dari index `0` hingga akhir lalu kembali ke awal. |
| `Random` | Memilih index dialog secara acak (tersedia pada helper `GetNextDialogueLine()`). |
| `OnceOnly` | Berhenti pada baris terakhir setelah semua baris selesai diputar (tersedia pada helper `GetNextDialogueLine()`). |

> **Catatan Audit Kode:** Pada implementasi `TriggerDialogue()` dan `AdvanceDialogue()` saat ini, percakapan selalu dimulai dari `dialogues[0]` dan berlanjut berurutan (`currentDialogueIndex++`) sampai selesai semua baris lalu reset ke `0` saat `EndDialogue()`. Method `GetNextDialogueLine()` yang memakai `sequenceMode` tersedia sebagai helper di kode namun belum dipanggil langsung dari `TriggerDialogue()`.

### C. Semua Variabel Inspector `NPCWandererDialogue.cs`

| Header | Nama Variabel | Tipe | Default Kode | Wajib/Opsional | Fungsi & Contoh Isi |
|---|---|---|---|---|---|
| **MOVEMENT MODE** | `useWaypoints` | `bool` | `false` | Opsional | `true` = patroli mengikuti array `waypoints`; `false` = jalan acak (*Random Walk*) dalam `wanderRadius`. |
| **MOVEMENT MODE** | `waypoints` | `Transform[]` | `null` | Wajib jika `useWaypoints = true` | Daftar titik `Transform` rute patroli NPC. Digambar sebagai garis kuning di Scene Gizmos. |
| **MOVEMENT MODE** | `loopWaypoints` | `bool` | `true` | Opsional | Jika `true`, setelah waypoint terakhir NPC kembali ke waypoint `0`. Jika `false`, berhenti di waypoint terakhir. |
| **MOVEMENT MODE** | `waypointStoppingDistance` | `float` | `0.8f` | Opsional | Jarak toleransi dianggap sudah tiba di titik tujuan (dipakai baik NavMesh maupun Ground Walk). |
| **MODE WARGA DESA** | `stayInPlace` | `bool` | `false` | Opsional | `true` = NPC berdiri diam di lokasi spawn dan menoleh bila pemain dekat. `false` = NPC berjalan santai. |
| **RANDOM WANDER** | `wanderRadius` | `float` | `3.0f` *(5.0f di preset Awake)* | Opsional | Radius area jalan santai acak di sekitar `initialSpawnPosition` (meter). |
| **MOVEMENT SETTINGS** | `moveSpeed` | `float` | `0.8f` *(0.9f di preset Awake)* | Opsional | Kecepatan jalan NPC (meter/detik). Selalu disinkronkan ke `agent.speed` tiap frame. |
| **MOVEMENT SETTINGS** | `waitTimeAtPoint` | `float` | `4.0f` *(0.2f di preset Awake)* | Opsional | Durasi berhenti/diam (detik) setiap kali tiba di tujuan atau selesai berbicara. |
| **MOVEMENT SETTINGS** | `rotationSpeed` | `float` | `3.0f` | Opsional | Kecepatan rotasi tubuh saat berbelok ke arah tujuan (mode Ground Walk). |
| **WARGA / INTERACTION SETTINGS** | `stopWhenPlayerNear` | `bool` | `false` | Opsional | Flag pengaturan interaksi saat pemain dekat (pada `Update()`, NPC tidak menghindar dari pemain dan hanya berhenti saat `isTalking` atau `stayInPlace`). |
| **WARGA / INTERACTION SETTINGS** | `stopNearPlayerDistance` | `float` | `2.5f` | Opsional | Jarak (meter) bagi NPC yang `stayInPlace = true` untuk mulai menoleh menghadap pemain (`FacePlayer()`). |
| **ANIMATION** | `animator` | `Animator` | `null` *(auto-find)* | Opsional | Komponen `Animator` milik model NPC. Jika kosong, dicari via `GetComponentInChildren<Animator>()`. |
| **ANIMATION** | `walkBoolParameter` | `string` | `"Walk"` | Opsional | Nama parameter `Bool` pada Animator Controller. Jika parameter tidak ada (misal controller 1-state seperti `mabok-man.controller`), script otomatis mengatur `animator.speed` (`walkAnimSpeed` vs `0.0f`). |
| **MODAL / SUBTITLE TANPA MODAL** | `disableDialogueModal` | `bool` | `true` | Opsional | `true` = tampil sebagai subtitle teks saja lewat `UnifiedSubtitleUI` (`CANVAS_NPC_SUBTITLE`). `false` = tampil sebagai kotak modal lewat `UIObjectPopup`. |
| **MODAL / SUBTITLE TANPA MODAL** | `npcTextColor` | `Color` | `(1, 0.58, 0, 1)` *(Kuning Jeruk)* | Opsional | Warna teks NPC saat membuat `CANVAS_NPC_SUBTITLE` otomatis di runtime. (Jika sudah di-bake di Editor, warna Editor dipertahankan). |
| **MODAL / SUBTITLE TANPA MODAL** | `playerTextColor` | `Color` | `Color.white` | Opsional | Warna teks player saat membuat `CANVAS_NPC_SUBTITLE` otomatis di runtime. |
| **PLAYER INTERACTION / TRIGGER** | `triggerDistance` | `float` | `3.2f` | Opsional | Jarak deteksi otomatis (meter) untuk memicu dialog saat `triggerOnProximity = true`. Ditampilkan sebagai gizmo bola hijau. |
| **PLAYER INTERACTION / TRIGGER** | `triggerOnProximity` | `bool` | `true` | Opsional | Jika `true`, dialog otomatis dimulai saat jarak horizontal pemain ≤ `triggerDistance`. |
| **PLAYER INTERACTION / TRIGGER** | `triggerOnTouch` | `bool` | `true` | Opsional | Jika `true`, dialog dimulai saat collider trigger NPC bersentuhan dengan pemain (`OnTriggerEnter`). |
| **PLAYER INTERACTION / TRIGGER** | `triggerOnClick` | `bool` | `true` | Opsional | Jika `true`, dialog dapat dimulai melalui `InteractWithPlayer()` (klik `PlayerInteract` / tap `TargetDetector`). |
| **PLAYER INTERACTION / TRIGGER** | `dialogueCooldown` | `float` | `4f` | Opsional | Waktu jeda (detik) setelah dialog selesai sebelum NPC bisa diajak bicara lagi. |
| **PLAYER INTERACTION / TRIGGER** | `leaveDistanceToResume` | `float` | `5.5f` | Opsional | Jarak pemain menjauh untuk otomatis mengakhiri dialog (`Mathf.Max(leaveDistanceToResume, triggerDistance + 1.5f)`). |
| **PLAYER INTERACTION / TRIGGER** | `playerTransform` | `Transform` | `null` *(auto-find)* | Opsional | Transform pemain. Jika kosong, dicari otomatis dari `PlayerController`, Tag `Player`, atau `Camera.main`. |
| **LOOK AT PLAYER** | `lookAtPlayerWhileTalking` | `bool` | `true` | Opsional | Jika `true`, NPC otomatis berputar menghadap pemain secara horizontal selama berbicara. |
| **LOOK AT PLAYER** | `lookAtTurnSpeed` | `float` | `5f` | Opsional | Kecepatan rotasi Slerp saat menoleh ke pemain. |
| **DYNAMIC DIALOGUE** | `sequenceMode` | `DialogueSequence` | `Sequential` | Opsional | Pilihan mode urutan dialog (`Sequential`, `Random`, `OnceOnly`). |
| **DYNAMIC DIALOGUE** | `dialogues` | `List<DialogueLine>` | `Empty` | **Wajib** | Daftar baris percakapan NPC & balasan player. |
| **AUDIO** | `audioSource` | `AudioSource` | `null` *(auto-find)* | Opsional | Komponen `AudioSource` untuk memutar `voiceClip` tiap baris dialog. Dicari otomatis lewat `GetComponent<AudioSource>()`. |
| **EVENTS** | `onDialogueStart` | `UnityEvent` | Empty | Opsional | Event yang dipanggil tepat saat dialog dimulai (`TriggerDialogue`). Contoh: menyalakan objektif baru atau memutar musik tegang. |
| **EVENTS** | `onDialogueEnd` | `UnityEvent` | Empty | Opsional | Event yang dipanggil tepat saat dialog berakhir (`EndDialogue`). Contoh: membuka gerbang, mengaktifkan trigger cerita, atau memunculkan item kunci. |
| **GROUND WALK (tanpa NavMesh)** | `walkAnimSpeed` | `float` | `1.0f` | Opsional | Pengali kecepatan animasi jalan (`animator.speed`). Turunkan (misal `0.7f`) jika gerakan kaki terlihat meluncur. |
| **GROUND WALK (tanpa NavMesh)** | `minStepDistance` | `float` | `1.0f` *(2.0f di preset Awake)* | Opsional | Jarak minimum titik tujuan acak baru dari posisi NPC saat ini (mencegah NPC berputar di tempat). |

---

## 5. Contoh Kasus & Pengisian Nyata

### Kasus: NPC Penjaga Pos Ronda yang Berpatroli 3 Titik & Memberikan Petunjuk Kunci

**Setup Scene:**
- Root GameObject: `NPC_PenjagaPos` dengan `NPCWandererDialogue`, `CapsuleCollider`, dan `AudioSource`.
- Child model: `Model_Penjaga` (`SkinnedMeshRenderer` + `Animator` dengan parameter Bool `"Walk"`).
- 3 Empty Object di luar hirarki NPC: `WP_PosDepan`, `WP_JalanSetapak`, `WP_GapuraDesa`.

**Pengisian Inspector `NPCWandererDialogue`:**
- **Movement Mode:**
  - `Use Waypoints`: `[✓]`
  - `Waypoints`: `[WP_PosDepan, WP_JalanSetapak, WP_GapuraDesa]`
  - `Loop Waypoints`: `[✓]`
  - `Waypoint Stopping Distance`: `0.8`
- **Mode Warga Desa:** `Stay In Place`: `[ ]`
- **Movement Settings:** `Move Speed = 1.0`, `Wait Time At Point = 3.0`, `Rotation Speed = 4.0`
- **Animation:** `Animator = Model_Penjaga`, `Walk Bool Parameter = "Walk"`
- **Modal / Subtitle:** `Disable Dialogue Modal = [✓]` *(pakai `UnifiedSubtitleUI`)*
- **Player Interaction:**
  - `Trigger On Proximity = [ ]` *(matikan jika ingin pemain klik/tap manual saja)*
  - `Trigger On Touch = [ ]`
  - `Trigger On Click = [✓]`
  - `Dialogue Cooldown = 5.0`
  - `Leave Distance To Resume = 6.0`
- **Dialogues (2 Baris):**
  1. **Element 0:**
     - `Speaker Name`: `Pak Sastro`
     - `Speech Text`: `Nak, gerbang utara dikunci sejak asap hutan makin tebal. Kuncinya tertinggal di meja pos ronda.`
     - `Player Thought`: `Baik Pak, saya akan cari kunci di pos ronda sekarang.`
  2. **Element 1:**
     - `Speaker Name`: `Pak Sastro`
     - `Speech Text`: `Bawa juga lentera kalau kamu menemukannya. Gelap di sana bukan gelap biasa.`
     - `Player Thought`: `Terima kasih atas peringatannya, Pak.`
- **Events:**
  - `On Dialogue End`: Panggil fungsi update objektif misi atau aktifkan highlight pada kunci pos ronda.

---

## 6. Troubleshooting Umum

| Gejala / Masalah | Penyebab | Solusi |
|---|---|---|
| Teks dialog yang sudah ditulis di Inspector malah berubah menjadi dialog "Warga Desa". | `dialogues` kosong **atau** `dialogues[0].speakerName` masih mengandung kata `"Misterius"` (default) atau `"Anak Kecil"`, sehingga tertimpa oleh `EnsureWargaDialogues()`. | Ubah `speakerName` pada elemen pertama (`Element 0`) menjadi nama karakter sebenarnya tanpa kata `"Misterius"` atau `"Anak Kecil"`. |
| NPC tidak bergerak sama sekali meskipun `stayInPlace = false`. | 1. Jika `useWaypoints = true`, array `waypoints` kosong atau berisi `null`.<br>2. Di mode Ground Walk, sekeliling NPC terhalang collider (dideteksi oleh `IsBlocked()`).<br>3. `moveSpeed` bernilai `0`. | Periksa array `waypoints`, pastikan tidak ada collider besar menutupi area sekitar NPC, dan pastikan `moveSpeed > 0`. Cek Console untuk log `[NPCWandererDialogue]`. |
| Model 3D NPC berubah otomatis menjadi `mabok-man` saat Play di Editor. | Model child NPC belum memiliki komponen `SkinnedMeshRenderer`, sehingga `NormalizeChildHierarchy()` menganggap NPC belum punya karakter dan memasang `mabok-man.fbx`. | Pastikan karakter Anda menggunakan `SkinnedMeshRenderer` sebagai child dari GameObject NPC sebelum Play. |
| Dialog langsung muncul sendiri setiap kali pemain lewat di dekat NPC. | `triggerOnProximity` bernilai `true` (default) dan pemain masuk ke dalam `triggerDistance` (`3.2` m). | Jika ingin dialog hanya muncul saat diklik/di-tap pemain, matikan centang `Trigger On Proximity` dan `Trigger On Touch`, sisakan `Trigger On Click = true`. |
| Kaki NPC terlihat meluncur (*sliding*) atau animasi jalan tidak berhenti saat NPC berbicara. | 1. `walkAnimSpeed` terlalu cepat/lambat dibanding `moveSpeed`.<br>2. Nama parameter di Animator Controller bukan `"Walk"`. | Sesuaikan nilai `walkAnimSpeed` (misal `0.7`–`1.2`) dan samakan `walkBoolParameter` dengan nama parameter Bool persis di Animator Controller. |
| Dialog langsung terputus padahal pemain belum selesai membaca. | Jarak pemain ke NPC melebihi `Mathf.Max(leaveDistanceToResume, triggerDistance + 1.5f)`. | Naikkan nilai `leaveDistanceToResume` (misal `7f` atau `8f`) agar pemain punya ruang gerak lebih leluasa saat membaca. |
