# 10. AI Hantu Musuh, Mode Kesulitan & Sistem Patroli

## 1. Judul & Ringkasan Fungsi

Modul **AI Hantu Musuh & Patroli** merupakan inti sistem kecerdasan buatan musuh (basis *HorrorEyes*) pada *Nightmare Side Nusantara*. Sistem ini mengatur seluruh siklus perilaku hantu: tidur saat jauh dari pemain (*optimization sleep*), berpatroli acak antar *waypoint*, berinteraksi dengan titik interaksi lingkungan, mendeteksi pemain melalui *Raycast*, melakukan efek transisi kedip horor (*Ghost Transition*), mengejar, menangkap & mengeksekusi animasi *kill*, bereaksi terhadap panggilan suara/event, hingga memicu efek getar/animasi pada properti ruangan saat hantu melintas.

### Daftar Script Terkait

| No | Nama File | Nama Class | Path | Fungsi Utama |
| :-: | :--- | :--- | :--- | :--- |
| 1 | `Enemy.cs` | `Enemy` | `Assets/HorrorEyes/HE Project/Scripts/Enemy/Enemy.cs` | Otak utama AI musuh: aktivasi jarak jauh (*sleep/wake*), patroli `WayPoints`, deteksi & pengejaran pemain via `NavMeshAgent`, interaksi objek (`EnemyInteractPoint`), efek *Ghost Transition*, dan urutan eksekusi *Kill Player*. |
| 2 | `EnemyModes.cs` | `EnemyModes`, `DifficultyModes` | `Assets/HorrorEyes/HE Project/Scripts/Enemy/EnemyModes.cs` | Dua class data `[System.Serializable]` yang dikonfigurasi di Inspector **`GameControll`** untuk memilih kombinasi hantu aktif (`EnemyMode`) dan mengatur tingkat kesulitan (`GameDifficulty`) secara dinamis. |
| 3 | `EnemyCall.cs` | `EnemyCall` | `Assets/HorrorEyes/HE Project/Scripts/Enemy/EnemyCall.cs` | Komponen pemicu untuk memanggil seluruh musuh bertag `"Enemy"` agar mendatangi lokasi objek ini (cocok untuk jebakan suara, pintu terbuka, atau objek jatuh). |
| 4 | `EnemyReactionTrigger.cs` | `EnemyReactionTrigger` | `Assets/HorrorEyes/HE Project/Scripts/Enemy/EnemyReactionTrigger.cs` | Trigger area yang memutar animasi *legacy* (`Animation`) dan efek suara ketika hantu masuk/berada di dekat objek lingkungan (misalnya lampu bergoyang, kursi bergetar, atau pintu berderit). |
| 5 | `WayPoints.cs` | `WayPoints` | `Assets/HorrorEyes/HE Project/Scripts/Helpers/WayPoints.cs` | Wadah (*parent*) titik-titik patroli hantu sekaligus penampil visualisasi Gizmo bola di Scene View. |

---

## 2. Prasyarat di Scene

Pastikan seluruh prasyarat berikut terpenuhi agar AI musuh bekerja tanpa error:

1. **NavMesh Sudah Di-Bake**:
   - Seluruh area lantai yang boleh dilalui hantu harus memiliki **NavMesh** yang valid (`Window > AI > Navigation` atau `NavMeshSurface`).
2. **Objek `WayPoints` di Scene (WAJIB)**:
   - Harus ada minimal **1 GameObject** berisikan komponen `WayPoints` di Scene.
   - GameObject `WayPoints` **wajib memiliki minimal 2 child Transform** yang diletakkan di atas permukaan NavMesh (karena `PatrolWayPoints()` memilih indeks acak `Random.Range(1, wayPoints.Length)` dan memindahkan waypoint yang baru dikunjungi ke sibling index `0`).
3. **Objek Player (`PlayerController`)**:
   - Harus ada GameObject pemain dengan komponen `PlayerController` (dicari otomatis via `FindObjectOfType<PlayerController>()`).
4. **Pengaturan GameObject Musuh (`Enemy`)**:
   - **Tag WAJIB diset ke `"Enemy"`** (dipakai oleh `EnemyCall` dan `EnemyReactionTrigger`).
   - Komponen wajib pada objek Enemy: `NavMeshAgent`, `Animator`, `AudioSource`, dan minimal 1 `Renderer` pada objek/child-nya.
   - **Animator Controller** milik Enemy wajib memiliki parameter:
     - `MoveSpeed` (**Float**) — mengontrol transisi animasi diam/jalan.
     - `IsSleeping` (**Bool**) — mengontrol animasi saat AI tidur (`SleepAI`/`WakeAI`).
     - `KillPlayer` (**Bool**) — memicu animasi eksekusi menangkap pemain.
     - `ActionId` (**Int**) — *(jika menggunakan `EnemyInteractPoint`)* menentukan ID animasi aksi interaksi.
   - Terdapat `CameraShake` pada Main Camera untuk dihubungkan ke `camShake` di `Enemy`.
5. **Pengaturan `GameControll` (untuk `EnemyModes` & `DifficultyModes`)**:
   - Objek `GameControll` di scene membaca `PlayerPrefs` key `"EnemyMode"` dan `"GameDifficulty"` (keduanya default `0` jika belum tersimpan) untuk mengaktifkan daftar musuh dan menimpa parameter kesulitan mereka.
6. **Objek Interaksi Opsional (`EnemyInteractPoint`)**:
   - Jika `m_useEnemyInteractPoints = true`, objek interaksi harus diberi Tag **`"Interact"`**, memiliki `Collider`, dan komponen `EnemyInteractPoint`.

---

## 3. Cara Menggunakan (Langkah Step-by-Step di Unity Editor)

### A. Membuat Jalur Patroli (`WayPoints`)

1. Buat Empty GameObject di Hierarchy dan beri nama `WayPoints_Patrol`.
2. Klik **Add Component** > tambahkan **`WayPoints`**.
3. Di Inspector `WayPoints`:
   - Isi `m_sphereDrawRadius` = `0.5` (agar mudah dilihat di Scene View).
   - Klik kotak warna `m_color`, pilih warna terang (misal hijau/kuning), dan **pastikan nilai Alpha (A) = 255** (default `Color32` adalah `0` / transparan).
4. Buat minimal **3–10 Empty GameObject sebagai child** di dalam `WayPoints_Patrol` (misal `WP_01`, `WP_02`, `WP_03`, dst.), lalu posisikan masing-masing di atas area NavMesh (koridor, persimpangan, ruangan).

### B. Menyiapkan Hantu Musuh (`Enemy`)

1. Tempatkan model/prefab hantu di atas NavMesh dan pastikan **Tag = `"Enemy"`**.
2. Pasang komponen: **`NavMeshAgent`**, **`Animator`**, **`AudioSource`**, dan **`Enemy`**.
3. Buat 2 Empty GameObject child pada hantu:
   - `HeadPoint`: posisikan tepat di wajah/mata hantu (target tatapan kamera saat pemain tertangkap).
   - `PlayerKillPos`: posisikan sekitar `1.0`–`1.5` meter tepat di depan hantu (posisi tubuh pemain akan ditarik ke sini saat animasi kill).
4. Di Inspector komponen **`Enemy`**:
   - **Activation Settings**: Centang `isActiveIfNearUser` jika ingin AI tidur otomatis saat pemain jauh (`distanceWithPlayer`, misal `25`). Drag seluruh mesh/visual hantu ke list `ghostVisuals`.
   - **Ghost Transition**: Drag Main Camera (yang sudah punya komponen `CameraShake`) ke `camShake`.
   - **General Settings**: Drag `HeadPoint` ke `head`, lalu pilih layer Player + tembok/lingkungan pada `searchLayers` (minimal pilih `Everything` atau gabungan layer `Player` + `Default` + `Interact`).
   - **AI Settings**: Isi `seeDistance` (`15`), `enemyFOV` (`-70, 70`), `closeDistance` (`3`), `lostTime` (`6`), `patrolTime` (`4`), `walkSpeed` (`3.5`).
   - **Kill Settings**: Isi `killDistance` (`1.8`), drag `PlayerKillPos` ke `playerKillPos`, isi `playerLookSpeed` (`400`).
   - **Eyes**: Jika memakai fitur kamera mata hantu (Pil Mata), drag objek kamera di kepala hantu ke `m_enemyHeadCamera`.
   - **Sound Settings**: Isi `catchSound`, `killSound`, dan `footSteps`.
   - **Patrol Settings**: Biarkan `wayPoints` kosong (otomatis terisi dari `WayPoints` saat `Awake()`).

### C. Mengatur Mode Musuh & Tingkat Kesulitan (`EnemyModes` & `DifficultyModes`)

1. Pilih GameObject yang memiliki komponen **`GameControll`** di Scene.
2. Buka bagian **`Enemy Settings > M_enemy Modes`**:
   - Tambahkan elemen (misal Size = `2`).
   - Element 0: `name = "Normal (1 Hantu)"`, `m_enemyModeId = 0`, drag 1 objek `Enemy` ke `m_enemys`.
   - Element 1: `name = "Double Terror (2 Hantu)"`, `m_enemyModeId = 1`, drag 2 objek `Enemy` ke `m_enemys`.
3. Buka bagian **`General parameters > M_difficulty Modes`**:
   - Tambahkan elemen (misal Easy `ID = 0`, Normal `ID = 1`, Hard `ID = 2`).
   - Isi `m_enemySeeDistance`, `m_enemyMoveSpeed`, `m_enemyLostTime`, `m_enemyFOV`, dan `m_XP_Multiplayer` untuk tiap tingkat kesulitan.

### D. Memanggil Hantu ke Lokasi Kejadian (`EnemyCall`)

1. Pilih objek pemicu suara/jebakan (misal: `Piring_Jatuh` atau `Trigger_PintuBerderit`).
2. Tambahkan komponen **`EnemyCall`**.
3. Hubungkan method **`EnemyCall.CallEnemy()`** ke `UnityEvent` (misal dari tombol, trigger pintu, atau skrip interaksi). Saat dipanggil, semua musuh yang sedang tidak melihat pemain akan langsung masuk status mencari (`searchPlayer = true`) dan berjalan ke posisi objek `EnemyCall`.

### E. Membuat Objek Lingkungan Bereaksi Saat Hantu Lewat (`EnemyReactionTrigger`)

1. Pilih objek properti ruangan (misal: `Lampu_Gantung_RuangTamu`) atau buat Empty Trigger di sekitarnya.
2. Tambahkan komponen **Collider** (misal `SphereCollider` radius `5`) dan centang **`Is Trigger = true`**.
3. Siapkan komponen **`Animation`** *(Legacy Animation Component, bukan Animator)* pada objek-objek yang akan bergerak, dan masukkan 2 klip animasi (klip Idle dan klip Reaksi/Bergetar).
4. Tambahkan komponen **`AudioSource`** (matikan **Play On Awake**, centang **Loop** jika ingin suara terus berbunyi selama hantu ada di area).
5. Tambahkan komponen **`EnemyReactionTrigger`**, lalu isi:
   - Drag komponen `Animation` ke array `m_reactor`.
   - Tulis persis nama klip animasi ke `m_idleAnimationName` dan `m_reactionAnimationName`.
   - Assign `m_reactionSound`, `m_AS` (`AudioSource`), dan atur `m_animationFade` (misal `0.3`).

---

## 4. Referensi Lengkap Variabel Inspector

### 4.1. `Enemy` (`Enemy.cs`)

| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :---: | :--- |
| `isActiveIfNearUser` | `bool` | `true` | Opsional | Jika `true`, AI otomatis masuk mode tidur (`SleepAI`) saat jarak dari pemain melebihi `distanceWithPlayer` dan bangun (`WakeAI`) saat mendekat. |
| `distanceWithPlayer` | `float` | `25f` | Opsional | Jarak aktivasi (meter) ketika `isActiveIfNearUser = true`. Di luar jarak ini `NavMeshAgent` dihentikan dan Animator `IsSleeping = true`. Contoh: `30`. |
| `ghostVisuals` | `List<GameObject>` | Kosong | **Wajib*** | Daftar GameObject visual/mesh hantu yang disembunyikan & dikedipkan selama coroutine `GhostTransition()` (*wajib diisi jika efek transisi kedip ingin terlihat; hindari elemen `null`*). |
| `isTransitionGhost` | `bool` | `false` | Opsional | Penanda mode transisi di Inspector. *(Catatan audit kode: saat ini `Update()` langsung menjalankan `GhostTransition()` ketika `seePlayer && !wasSeeingPlayer && !isTransitioning` tanpa mengecek boolean ini).* |
| `fadeDuration` | `float` | `0.3f` | Opsional | Parameter durasi fade di Inspector. *(Catatan audit kode: siklus kedip di `GhostTransition()` saat ini memakai nilai tetap 0,2 detik nyala / 0,2 detik mati selama total 5 detik).* |
| `invisibleTime` | `float` | `5.0f` | Opsional | Parameter durasi menghilang di Inspector. *(Catatan audit kode: waktu hilang pada `GhostTransition()` saat ini memakai nilai tetap `5f` detik).* |
| `camShake` | `CameraShake` | `null` | **Wajib** | Referensi komponen `CameraShake` pada kamera pemain. **Wajib diisi** karena `GhostTransition()` memanggil `camShake.Shake(0.5f, 0.1f)` tanpa null-check. |
| `head` | `Transform` | `null` | **Wajib** | Transform kepala/wajah hantu. Menjadi target arah pandang kamera pemain saat `KillPlayer()` berlangsung dan titik acuan `PlayerFOV()`. |
| `searchLayers` | `LayerMask` | `Nothing (0)` | **Wajib** | Masker layer untuk pencarian pemain (sertakan layer Player dan penghalang). *(Lihat catatan audit penting pada Troubleshooting mengenai `Physics.Raycast`).* |
| `seeDistance` | `float` | `0f` | **Wajib** | Jarak pandang maksimal (meter) hantu mendeteksi pemain. Dapat ditimpa oleh `DifficultyModes` di `GameControll`. Contoh: `15`. |
| `enemyFOV` | `Vector2` | `(0, 0)` | Opsional | Batas sudut pandang (`x` minimal, `y` maksimal) untuk `PlayerFOV()`, misal `(-70, 70)`. *(Catatan audit kode: pada `SearchPlayer()` baris 369 kondisi tertulis `if (true && PlayerRaycast())`, sehingga pengecekan sudut FOV sedang di-bypass).* |
| `closeDistance` | `float` | `0f` | Opsional | Jarak deteksi radius dekat di Inspector. Contoh: `3.0`. |
| `lostTime` | `float` | `0f` | **Wajib** | Waktu sebelum musuh berhenti melihat pemain saat pandangan terputus (di kode berkurang `2f * Time.deltaTime`, jadi durasi nyata = `lostTime / 2` detik). Dapat ditimpa `DifficultyModes`. Contoh: `6`. |
| `patrolTime` | `float` | `0f` | **Wajib** | Lama menunggu saat mencapai waypoint (`WaitPatrolTime()`) dan durasi mencari di titik terakhir pemain terlihat (`lastSawPoint`). Contoh: `4`. |
| `walkSpeed` | `float` | `0f` | **Wajib** | Kecepatan jalan hantu yang diterapkan ke `NavMeshAgent.speed` saat `Awake()`. Dapat ditimpa `DifficultyModes`. Contoh: `3.5`. |
| `killDistance` | `float` | `0f` | **Wajib** | Jarak (meter) musuh menangkap dan memulai sekuens `KillPlayer()`. Contoh: `1.8`. |
| `playerKillPos` | `Transform` | `null` | **Wajib** | Transform posisi di depan hantu tempat tubuh pemain ditarik (`Slerp`) selama animasi kill. |
| `playerLookSpeed` | `float` | `0f` | **Wajib** | Kecepatan rotasi (derajat/detik) kamera & tubuh pemain menghadap `head` saat tertangkap. Contoh: `400`. |
| `m_enemyHeadCamera` | `GameObject` | `null` | Opsional | Objek kamera di kepala hantu untuk fitur *Enemy Eyes* (mengintip dari sudut pandang hantu lewat `GameControll`). |
| `footSteps` | `AudioClip[]` | Kosong | Opsional | Kumpulan klip suara langkah kaki musuh. |
| `catchSound` | `AudioClip` | `null` | Opsional | Suara yang diputar lewat `PlayOneShot` saat hantu pertama kali menangkap pemain (`killState == 1`). |
| `killSound` | `AudioClip` | `null` | Opsional | Suara yang diputar lewat `PlayOneShot` tepat saat kamera pemain mengunci wajah hantu dan animasi `KillPlayer` dimulai (`killState == 2`). |
| `wayPoints` | `Transform[]` | Kosong | Otomatis | Array titik patroli. **Otomatis ditimpa saat `Awake()`** dari seluruh child objek `WayPoints` di scene. |
| `wayPointWaitTime` | `float` | `0f` | Opsional | Field waktu tunggu waypoint di Inspector *(catatan audit kode: `WaitPatrolTime()` membaca variabel `patrolTime`, bukan `wayPointWaitTime`)*. |
| `m_useEnemyInteractPoints` | `bool` | `false` | Opsional | Aktifkan jika hantu boleh mencari dan menjalankan aksi pada objek bertag `"Interact"` yang punya komponen `EnemyInteractPoint`. |
| `m_enemyHandsObjects` | `GameObject[]` | Kosong | Opsional | Daftar objek properti di tangan hantu yang diaktifkan oleh `EnemyInteractPoint` berdasarkan indeks `m_enemyHandItemId`. |
| `m_radiusToFindInteractObjects` | `float` | `0f` | Opsional | Radius maksimal `SphereCast` untuk mendeteksi `EnemyInteractPoint` di sekitar hantu. Contoh: `10`. |

*Variabel runtime `[HideInInspector]` (tidak tampil di Inspector): `agent`, `animator`, `seePlayer`, `searchPlayer`, `alwaysSeePlayer`, `m_interactPoint`, `m_enemyUsingPoint`.*

---

### 4.2. `EnemyModes` & `DifficultyModes` (`EnemyModes.cs`)

*(Tampil sebagai elemen List di dalam Inspector komponen **`GameControll`**)*

#### Class `EnemyModes` (`GameControll.m_enemyModes`)

| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :---: | :--- |
| `name` | `string` | `""` | Opsional | Nama deskriptif mode musuh untuk memudahkan identifikasi di Inspector. Contoh: `"Mode Hantu Kuntilanak"`. |
| `m_enemyModeId` | `int` | `0` | **Wajib** | ID numerik unik mode yang dicocokkan dengan `PlayerPrefs.GetInt("EnemyMode")` (default `0`). Contoh: `0`, `1`, `2`. |
| `m_enemys` | `Enemy[]` | Kosong | **Wajib** | Array referensi komponen `Enemy` di scene yang akan diaktifkan saat mode ini dipilih. Contoh: `[Enemy_Kuntilanak]`. |

#### Class `DifficultyModes` (`GameControll.m_difficultyModes`)

| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :---: | :--- |
| `name` | `string` | `""` | Opsional | Nama tingkat kesulitan. Contoh: `"Normal"`, `"Nightmare"`. |
| `m_DifficultyModeId` | `int` | `0` | **Wajib** | ID tingkat kesulitan yang dicocokkan dengan `PlayerPrefs.GetInt("GameDifficulty")` (default `0`). Contoh: `0` (Easy), `1` (Normal), `2` (Hard). |
| `m_XP_Multiplayer` | `float` | `0f` | Opsional | Pengali poin/skor/kesulitan yang disimpan ke `GameControll.m_gameHadrnesMultip`. Contoh: `1.5`. |
| `m_enemySeeDistance` | `float` | `0f` | **Wajib** | Nilai jarak pandang yang otomatis menimpa `enemy.seeDistance`. Contoh: `18`. |
| `m_enemyMoveSpeed` | `float` | `0f` | **Wajib** | Nilai kecepatan jalan yang otomatis menimpa `enemy.walkSpeed`. Contoh: `4.2`. |
| `m_enemyLostTime` | `float` | `0f` | **Wajib** | Nilai waktu hilang jejak yang otomatis menimpa `enemy.lostTime`. Contoh: `8`. |
| `m_enemyFOV` | `Vector2` | `(0, 0)` | Opsional | Nilai sudut pandang (`min, max`) yang otomatis menimpa `enemy.enemyFOV`. Contoh: `(-70, 70)`. |

---

### 4.3. `EnemyCall` (`EnemyCall.cs`)

Script `EnemyCall` **tidak memiliki variabel Inspector publik**.

| Method Publik | Fungsi |
| :--- | :--- |
| `CallEnemy()` | Memanggil `CallEnemy(transform.position)` pada seluruh GameObject bertag `"Enemy"` yang terdeteksi saat `Awake()`. |

---

### 4.4. `EnemyReactionTrigger` (`EnemyReactionTrigger.cs`)

| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :---: | :--- |
| `m_reactor` | `Animation[]` | Kosong | **Wajib** | Array komponen **`Animation` (Legacy)** pada objek yang akan bereaksi saat hantu berada di dalam trigger. Contoh: `[LampuGantung_Anim, Pintu_Anim]`. |
| `m_idleAnimationName` | `string` | `""` | **Wajib** | Nama klip animasi diam/normal yang diputar lewat `CrossFade` saat hantu keluar dari trigger. Contoh: `"Lamp_Idle"`. |
| `m_reactionAnimationName` | `string` | `""` | **Wajib** | Nama klip animasi reaksi/bergetar yang diputar lewat `CrossFade` saat hantu masuk trigger. Contoh: `"Lamp_Shake"`. |
| `m_reactionSound` | `AudioClip` | `null` | Opsional | Klip audio yang di-assign ke `m_AS.clip` dan diputar saat hantu masuk area trigger. Contoh: `SFX_LampFlickerCreak`. |
| `m_AS` | `AudioSource` | `null` | **Wajib** | Komponen `AudioSource` pemutar suara reaksi. **Wajib diisi** karena `Update()` memanggil `m_AS.Play()` dan `m_AS.Pause()` langsung tanpa null-check. |
| `m_animationFade` | `float` | `0f` | Opsional | Durasi transisi `CrossFade` antar animasi (detik). Contoh: `0.25`. |

---

### 4.5. `WayPoints` (`WayPoints.cs`)

| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :---: | :--- |
| `m_sphereDrawRadius` | `float` | `0f` | Opsional | Radius bola Gizmo (meter) yang digambar pada setiap posisi child di Scene View. Contoh: `0.5`. |
| `m_color` | `Color32` | `(0, 0, 0, 0)` | Opsional | Warna bola Gizmo di Scene View. **Atur Alpha = 255** agar bola terlihat. Contoh: `(0, 255, 100, 255)` (hijau neon). |

---

## 5. Contoh Kasus & Contoh Pengisian Nyata

### Kasus 1: Setup Hantu Patroli di Rumah Tua (`Enemy` + `WayPoints` + `DifficultyModes`)

1. **`WayPoints_RumahTua`** (`WayPoints`):
   - `m_sphereDrawRadius`: `0.4`
   - `m_color`: `RGBA(255, 200, 0, 255)` (Kuning)
   - Child Transforms: `WP_RuangTamu`, `WP_Dapur`, `WP_LorongUtara`, `WP_KamarUtama`, `WP_Gudang` (5 titik di atas NavMesh).

2. **`Enemy_Kuntilanak`** (Tag: `"Enemy"`, komponen: `NavMeshAgent`, `Animator`, `AudioSource`, `Enemy`):
   - `isActiveIfNearUser`: `true` | `distanceWithPlayer`: `28`
   - `ghostVisuals`: `[Mesh_Body, Mesh_Hair]`
   - `camShake`: `Main Camera (CameraShake)`
   - `head`: `Enemy_Kuntilanak/HeadPoint`
   - `searchLayers`: `Everything` *(atau kombinasi `Default`, `Player`, `Interact`)*
   - `seeDistance`: `16` | `enemyFOV`: `(-70, 70)` | `closeDistance`: `3` | `lostTime`: `6` | `patrolTime`: `4` | `walkSpeed`: `3.5`
   - `killDistance`: `1.8` | `playerKillPos`: `Enemy_Kuntilanak/PlayerKillPos` | `playerLookSpeed`: `420`
   - `m_enemyHeadCamera`: `Enemy_Kuntilanak/HeadCamera`
   - `catchSound`: `SFX_GhostCatch` | `killSound`: `SFX_GhostKill`
   - `m_useEnemyInteractPoints`: `false`

3. **`GameControll` (`m_difficultyModes`)**:
   - **Easy (`m_DifficultyModeId = 0`)**: `m_enemySeeDistance = 12`, `m_enemyMoveSpeed = 2.8`, `m_enemyLostTime = 4`, `m_enemyFOV = (-60, 60)`, `m_XP_Multiplayer = 1.0`.
   - **Hard (`m_DifficultyModeId = 2`)**: `m_enemySeeDistance = 22`, `m_enemyMoveSpeed = 4.6`, `m_enemyLostTime = 10`, `m_enemyFOV = (-85, 85)`, `m_XP_Multiplayer = 2.0`.

### Kasus 2: Lampu Gantung Bergetar Saat Hantu Mendekat (`EnemyReactionTrigger`)

- **GameObject**: `Zone_LampuRuangTamu` (`SphereCollider` dengan `Radius = 6`, `Is Trigger = true`, `AudioSource`, `EnemyReactionTrigger`)
- **Pengisian Inspector**:
  - `m_reactor`: `[LampuGantung_Mesh (Animation)]`
  - `m_idleAnimationName`: `"Lamp_Idle"`
  - `m_reactionAnimationName`: `"Lamp_ViolentSwing"`
  - `m_reactionSound`: `SFX_CreakingChain`
  - `m_AS`: `Zone_LampuRuangTamu (AudioSource)`
  - `m_animationFade`: `0.3`

---

## 6. Troubleshooting Umum

| Gejala / Masalah | Penyebab | Solusi |
| :--- | :--- | :--- |
| **`NullReferenceException` pada `Enemy.Awake()` saat scene mulai** | Tidak ada GameObject dengan komponen `WayPoints` yang aktif di scene. | Buat 1 GameObject dengan komponen `WayPoints` dan isi minimal 2 child Transform di atas NavMesh. |
| **Error `IndexOutOfRangeException` saat hantu mulai patroli** | `WayPoints` hanya memiliki 0 atau 1 child, sedangkan `PatrolWayPoints()` memanggil `Random.Range(1, wayPoints.Length)`. | Pastikan `WayPoints` selalu memiliki **minimal 2 child** (disarankan 4 atau lebih agar patroli variatif). |
| **`NullReferenceException` 5 detik setelah hantu melihat pemain** | Di `GhostTransition()` (baris 585), skrip memanggil `StartCoroutine(camShake.Shake(0.5f, 0.1f))` sementara slot `camShake` di Inspector `Enemy` masih `null`. | Pastikan `Main Camera` memiliki komponen `CameraShake` dan di-drag ke slot `camShake` pada komponen `Enemy`. |
| **Hantu menghilang selama 5 detik lalu berkedip setiap kali pertama kali melihat pemain** | Perilaku bawaan `GhostTransition()` di `Enemy.Update()` (baris 140) yang dipicu otomatis saat `seePlayer && !wasSeeingPlayer && !isTransitioning`. | Pastikan `ghostVisuals` sudah diisi dengan benar (tidak ada slot `null`). Jika tidak menginginkan visual hantu hilang selama 5 detik, kosongkan list `ghostVisuals` (tetap isi `camShake`). |
| **Hantu tidak mendeteksi pemain padahal jarak sudah dekat** | 1) `searchLayers` di Inspector diset `Nothing (0)` — **catatan audit**: pada `PlayerRaycast()` baris 477 `Physics.Raycast(..., out hit, searchLayers)`, nilai integer bitmask `searchLayers` diteruskan sebagai `maxDistance`; jika `0` maka panjang ray = `0`! 2) Ada collider penghalang di antara pivot `transform.position` hantu dan `player.transform.position`. | Pastikan `searchLayers` tidak dibiarkan `Nothing` (pilih layer yang sesuai seperti `Default` + `Player` agar nilai bitmask besar), dan pastikan titik pivot hantu/player tidak terpendam di dalam lantai atau terhalang collider lain. |
| **`EnemyCall.CallEnemy()` tidak memanggil hantu sama sekali** | 1) GameObject musuh belum diberi Tag **`"Enemy"`**, atau 2) `GameControll.Awake()` menonaktifkan GameObject `Enemy` sebelum `EnemyCall.Awake()` berjalan, sehingga `GameObject.FindGameObjectsWithTag("Enemy")` mengembalikan array kosong. | 1) Pastikan Tag objek musuh persis `"Enemy"`. 2) Pastikan objek musuh aktif saat `Awake()` atau atur *Script Execution Order* agar `EnemyCall` berjalan sebelum `GameControll` menonaktifkan musuh. |
| **`EnemyReactionTrigger` error `NullReferenceException` atau animasi tidak berjalan** | 1) `m_AS` (`AudioSource`) belum di-assign. 2) Objek reaksi memakai `Animator` (Mecanim) bukannya komponen `Animation` (Legacy). 3) Nama klip di `m_idleAnimationName` / `m_reactionAnimationName` salah ketik. 4) Musuh tidak bertag `"Enemy"` atau tidak memiliki Collider/Rigidbody untuk memicu `OnTriggerEnter`. | 1) Wajib assign `m_AS`. 2) Gunakan komponen `Animation` (Legacy) dan pastikan klip animasi berstatus *Legacy* di Debug Inspector. 3) Samakan ejaan nama klip. 4) Pastikan Tag musuh `"Enemy"` dan trigger memiliki `Is Trigger = true`. |
| **Gizmo bola `WayPoints` tidak terlihat di Scene View** | `m_sphereDrawRadius = 0` atau Alpha pada `m_color` bernilai `0` (transparan), atau tombol *Gizmos* di Scene View sedang mati. | Atur `m_sphereDrawRadius` ke `0.5`, naikkan Alpha `m_color` ke `255`, dan aktifkan ikon *Gizmos* di toolbar Scene View. |
| **Hantu diam di tempat (`IsSleeping = true`) terus-menerus** | `isActiveIfNearUser` aktif, namun posisi pemain masih lebih jauh dari `distanceWithPlayer` (default `25` meter), atau hantu tidak berada di atas NavMesh yang valid. | Perbesar `distanceWithPlayer` atau matikan `isActiveIfNearUser`, lalu pastikan posisi awal hantu berada tepat di atas permukaan NavMesh biru. |
