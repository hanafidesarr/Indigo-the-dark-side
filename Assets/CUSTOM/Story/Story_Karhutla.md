# STORYLINE & SCENE SCRIPT: KARHUTLA (SCENE: KARTHULIA)
**Nightmare Side Nusantara**

> **Catatan Sinkronisasi:** Dokumen ini adalah acuan resmi kanonikal untuk level **Karhutla** yang ada di scene Unity [`Assets/CUSTOM/Scenes/Karthulia/Karthulia.unity`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/CUSTOM/Scenes/Karthulia/Karthulia.unity).

---

## 1. Premis Utama
Seorang **Petugas Patroli Kehutanan (Perhutani)** sedang piket malam di **Pos Blok 2** di **Pedalaman Rimba Nusantara (Oktober 2024)** bersama rekannya, **Pak Bayu**. Melalui radio HT, **Komandan Pos Induk** memerintahkan agar Pak Bayu segera turun melapor ke Pos Induk di bawah malam itu juga untuk verifikasi laporan shift dan berkas cutinya—sekaligus melarang keras membuka **gerbang besi Blok Timur** dengan alasan banyak **binatang buas** berkeliaran di sektor sana.

Saat pemain menyusul Pak Bayu yang sedang izin buang air kecil di persimpangan untuk menyampaikan perintah Komandan, Pak Bayu bercerita penuh haru tentang istri dan anaknya yang sudah **1 tahun penuh** tidak ia temui serta janji pulang besok pagi membawa mainan pesawat. Namun sesaat setelah Pak Bayu berpamitan turun melewati jalur area tong, **longsor besar** menimbunnya dan menutup jalan keluar utama. Setelah hanya sempat mengerang lalu terdiam hening (`"..."`), pemain panik dan terpaksa melanggar larangan Komandan: mencari gunting rantai untuk membuka gerbang besi Blok Timur demi mencari pertolongan.

Di balik gerbang besi itulah pemain mendengar suara tangisan wanita lirih, terjebak badai petir dahsyat, dan terperosok ke dalam jurang terjal 13 meter.

Saat terbangun, ia bukan hanya mendarat di sebuah pemukiman di bawah sinar matahari siang yang remang tertutup kabut asap—melainkan **terlempar kembali ke masa lalu (Oktober 1997)**, tepat sebelum tragedi kebakaran hutan meluluhlantakkan **Desa Sei Gambut**.

Penduduk desa hidup bersahaja tanpa sinyal seluler maupun perangkat modern, dan mereka mengira pemain adalah **petugas bantuan Perhutani** yang akhirnya datang menolong mereka. Sementara itu, sosok gaib utama yang mengintai di balik kabut asap adalah **Kuntilanak Merah (Arwah Korban Hutan)** yang bersuara tawa dan tangisan lirih di antara pepohonan mati.

---

## 2. Struktur Episode Karhutla / Karthulia (Multi-Bagian)
Alur cerita Karhutla dipecah menjadi beberapa babak modular agar rapi dan mudah diimplementasikan per bagian:
* **BAGIAN 1: Prologue (Cutscene Teks Bawaan, Opening HT Duduk Bebas Menoleh & Pilihan Dialog 2 Opsi di Depan Api Unggun, Ambil Senter, Cari Cutter, Buka Gerbang Besi Terantai, Badai Kilat & Hujan Deras, Jurang, & Transisi ke Desa)** *(Revisi Flow Aktif)*
* **BAGIAN 2: Memasuki Desa Tersembunyi (Siang Hari Asap Gambut) & Bertemu Warga Gaib** *(Tahap Selanjutnya)*
* **BAGIAN 3: Eksplorasi Rumah Panggung & Pengumpulan Sobekan Catatan (Lore 1–5/10)**
* **BAGIAN 4: Teror Kuntilanak Merah & Pelarian Menuju Gerbang Evakuasi**

---

## 3. Detail Skenario BAGIAN 1: PROLOGUE (REVISI FLOW)

### 3.1 Karakter & Objek Lingkungan
* **Player:** Petugas Perhutani / Tim Patroli Karhutla (POV First-Person).
* **Topografi Terrain 200x200m:**
  * **Terrain Hutan (200x200m):** Dataran shelter perkemahan tinggi (Z: 0-84m, ketinggian ~18m), pembatas gerbang besi berantai (Z: ~65m), jurang tebing curam sedalam 15m (Z: 84-114m), dan dasar lembah jurang (Z: 114-200m).
  * **Terrain Desa (200x200m):** Berada di samping hutan (offset X: 300-500m, Z: 0-200m) dengan lembah pemukiman bertingkat, kanal sungai gambut kering, dan pegunungan pembatas alami.
* **Shelter Pendakian & Api Unggun:**
  * Rangka kayu shelter (`Cube_Shelter_Placeholder`) dan perkemahan di titik awal (X: 100, Z: 40).
  * Api Unggun Besar (`Campfire_ApiUnggun_Besar`) di depan shelter (X: 100, Z: 48) dengan pencahayaan hangat berkedip dan audio 3D gemertak kayu.
* **Item: Cutter / Pemotong Rantai (`Cutter`):**
  * Terletak di sekitar area perkemahan/shelter (misal: di atas meja kayu atau kotak perkakas pendaki).
  * Menggunakan prefab template [`Assets/HorrorEyes/HE Project/Prefabs/Items/Cutter.prefab`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/HorrorEyes/HE%20Project/Prefabs/Items/Cutter.prefab) (`itemID = 4`, Tag `"Interact"`).
  * Diambil oleh pemain dan tersimpan di Inventory untuk memotong rantai.
* **Gerbang Besi Berantai (`Gerbang_Besi_Terantai`):**
  * Terletak melintang di jalan setapak (X: 100, Z: 60) sebelum akses menuju bibir jurang.
  * Dililit rantai besi berkarat (`Rantai_Gembok`) dengan komponen [`InteractObject`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/HorrorEyes/HE%20Project/Scripts/Interact/InteractObject.cs) bertarget `m_itemToInteractId = 4` (Cutter).
  * Ketika pemain menggunakan Cutter: memicu animasi rantai putus/terlepas ([`ChainBreak.anim`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/HorrorEyes/HE%20Project/Animation/Interact/Items/ChainBreak.anim)), efek audio logam putus, dan daun gerbang besi berderit terbuka membuka jalan ke depan.
* **Trigger 1: Cuaca Buruk Badai Hujan (`Cube_Storm_Trigger`):**
  * Terletak persis beberapa langkah **setelah melewati gerbang besi** (X: 100, Z: 68).
  * Memiliki komponen [`StormWeatherTrigger.cs`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/CUSTOM/Script/Story/StormWeatherTrigger.cs).
  * Memicu sambaran kilat petir, guntur meledak, hujan deras jarum tipis ([`RainFollowPlayer.cs`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/CUSTOM/Script/Nature/RainFollowPlayer.cs)), tetesan air di layar kaca POV ([`CameraRainDropsOverlay.cs`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/CUSTOM/Script/Graphics/CameraRainDropsOverlay.cs)), dan penebalan kabut badai.
* **Trigger 2: Jurang Tebing Terjal (`Cube_Jurang_Trigger`):**
  * Terletak di bibir tebing curam (X: 100, Z: 86).
  * Memiliki komponen [`CliffFallTrigger.cs`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/CUSTOM/Script/Story/CliffFallTrigger.cs).
  * Memicu kontrol terkunci, suara tanah longsor, kamera menunduk (1.6s), guncangan jatuh terperosok dramatis (~4.8s), blackout pingsan, dan transisi pemindahan spawn ke dipan rumah desa.
* **Skybox & Suasana Hutan:**
  * Langit mendung tanpa bintang (`night_sky.mat`), kabut lantai gambut (`Environment_ForestGroundMist`), dan pegunungan tinggi pembatas 50–75m.

---

### 3.2 Standar Level Design Pembatas Jalur, Pagar & Anti-Stuck (Fase 1 Hutan)
Untuk menjaga alur eksplorasi terarah, mengoptimalkan draw calls, dan mencegah bug pemain tersangkut atau jatuh ke void:
1. **Prioritas Batas Alami (Natural Boundary First):**
   * Lereng bukit terjal (>45 derajat) di sekeliling area perkemahan dan hutan berfungsi sebagai pembatas alami tanpa perlu ditambahkan pagar buatan.
   * Pagar kayu buatan hanya dipasang di sepanjang koridor jalan tanah coklat yang relatif datar/landai, memandu pemain dari campsite menuju gerbang besi hingga bibir jurang.
2. **Struktur Pagar Modular Seragam & Tool Waypoint (`TrailWaypointPath`):**
   * Seluruh jalur jalan setapak dipandu menggunakan sistem Waypoint interaktif (`TrailWaypointPath.cs` & `TrailWaypointPathEditor.cs`).
   * Titik-titik waypoint dapat digeser bebas di Scene View dengan garis gizmo tengah (kuning) serta garis batas kiri (biru) dan kanan (merah).
   * Lebar jalan (`pathWidth`) dapat disesuaikan fleksibel, dan dengan 1-klik tombol di Inspector akan otomatis men-spawn modular pagar `Pagar_TrailA` (material `M_Bark_Mahoni`) beserta continuous sliding colliders di kiri & kanan.
   * Palang pagar visual dibuat sedikit renggang untuk estetika hutan alami, namun memiliki `BoxCollider` induk yang kokoh.
3. **Pencegahan Bug Kapsul Karakter Terjebak (Anti-Stuck):**
   * `BoxCollider` antar ruas pagar dibuat saling bertumpuk (*overlap*) $10 - 20\text{ cm}$ di setiap belokan jalan untuk menjamin dinding kolisi rata tanpa celah sudut lancip (*anti-hitching*).
   * Ujung akhir pagar yang berbatasan dengan tebing/lereng tanah WAJIB ditanam masuk (*embedded*) minimal $0.5 - 1.0\text{ meter}$ ke dalam dinding tebing. DILARANG menyisakan celah sempit $30 - 50\text{ cm}$ antara ujung pagar dan tebing.
   * Lebar koridor jalan antara pagar kiri dan kanan dijaga lapang minimal $3.5 - 4.5\text{ meter}$.
   * Pagar terhubung rapat tanpa celah samping ke tiang kiri & kanan `Gerbang_Besi_Terantai`, sehingga pemain tidak bisa melewati gerbang sebelum membuka rantainya.
4. **Pencegahan Jatuh Tanpa Trigger (Anti-Softlock Bibir Jurang):**
   * Pagar di kiri dan kanan jalan menyempit secara bertahap membentuk corong (*funneling*) menuju celah bibir tebing jurang.
   * Pagar berakhir tepat $1.5 - 2.5\text{ meter}$ sebelum bibir jurang.
   * BoxCollider `Cube_Jurang_Trigger` diperlebar mencakup seluruh bentang bibir tebing ($40 - 50\text{ meter}$) dengan `isTrigger = true` sehingga di titik mana pun pemain jatuh/melompat di area tebing, cutscene jatuh dan transisi ke desa dijamin 100% selalu terpicu.

---

### 3.3 Sekuens Alur Bagian 1 (Step-by-Step Baru)

#### Beat 1.0: Cutscene Pembuka & Opening HT di Depan Api Unggun Pos Blok 2 (Gaya Fears to Fathom)
* **Cutscene Teks Pembuka (`StartCutscenePrint` → `karhutla_opening_cutscene`):** Menampilkan latar umum **"Pedalaman Rimba Nusantara, Oktober 2024"** (tanpa menyebut daerah spesifik dan tanpa membocorkan misteri 1997 di awal).
* **Pemicu HT:** Berjalan otomatis tepat setelah cutscene teks pembuka selesai, melalui `Cutscene_Opening_HT_Karthulia` (`GlobalCutsceneController`) yang dikendalikan oleh [`KarhutlaStoryPrologue.cs`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/CUSTOM/Script/Story/KarhutlaStoryPrologue.cs).
* **Posisi & Kamera:** Pemain berada pada posisi **duduk di depan `Campfire_ApiUnggun_Besar`** (`useSeatedCameraHeight = true`, `allowLookAround = false`, kamera terkunci dengan tombol **Skip Dialog**).
* **Warna Teks:** Header `[Nama]` berwarna **Putih**, isi dialog **Komandan Pos / HT** berwarna **Oranye** (`npcTextColor`), sedangkan monolog **Player** berwarna **Putih** (`playerTextColor`).
* **Percakapan HT (Pilihan Dialog 2 Opsi):**
  1. **Static HT Masuk:** *"[HT - Pos Induk] Kresek... Pos Induk memanggil Pos Blok 2... monitor, ganti."*
  2. **Pilihan Dialog #1 (Perintah Turun untuk Pak Bayu):** Komandan Pos meminta pemain menyampaikan kepada **Pak Bayu** agar segera turun melapor ke Pos Induk di bawah malam ini juga untuk verifikasi laporan shift dan berkas cutinya:
     * `[1]` *"Siap Komandan, Pak Bayu tadi izin buang air kecil ke arah persimpangan. Saya susul sekarang."* → Komandan meminta segera disampaikan sebelum kabut makin tebal.
     * `[2]` *"Monitor Komandan, Pak Bayu sedang di sekitar persimpangan. Saya panggilkan sekarang juga."* → Komandan berpesan agar Pak Bayu turun lewat jalur utama dekat area tong.
  3. **Pilihan Dialog #2 (Larangan Gerbang Besi — Alasan Binatang Buas):** Komandan melarang keras membuka **gerbang besi Blok Timur** karena laporan terakhir banyak **binatang buas** berkeliaran di dalam sektor sana:
     * `[1]` *"Siap Komandan, saya tidak akan mendekati gerbang besi Blok Timur."* → Komandan berpesan membawa senter dinas saat menyusul Pak Bayu sebelum sinyal terputus.
     * `[2]` *"Binatang buas? Memangnya ada laporan serangan di Blok Timur, Komandan?"* → Komandan menegaskan gerbang itu dirantai demi keselamatan sebelum sinyal terputus.
  4. **Sinyal Terputus:** *"[HT - Sinyal Terputus] KRESEK KERAS... BEEP..."*.
  5. **Berdiri:** Monolog putih (*"Sial, HT-nya putus... Aku harus ambil senter dinas di atas box pos dulu, lalu susul Pak Bayu di persimpangan untuk menyampaikan pesan Komandan."*), kamera terangkat halus ke posisi berdiri, dan kontrol bebas terbuka.

#### Beat 1.1: Ambil Senter Dinas di Atas Box Pos Blok 2
* **Kondisi Awal:** Kontrol pemain aktif bebas di Pos Blok 2 dengan objektif: `[!] Ambil senter dinas di atas box Pos Blok 2`.
* Begitu `Flashlight Item` (`itemID: 6`) diambil, objektif diperbarui ke **`[!] Temui rekan shift di pertigaan bukit`**.

#### Beat 1.2: Pak Bayu di Pertigaan Bukit → Longsor Area Tong → Dialog di Depan Longsoran → Mencari Gunting Rantai
* **Dialog Persimpangan (`Event_Rekan_Shift_Longsor` → `NPC_Pak_Bayu`, model `police-officer`, dekat `Lentera TIANG 1 (1)`):**
  * Pak Bayu berdiri santai (`PoliceOfficer_Idle_Standing.anim`) setelah buang air kecil dan kaget disusul pemain (*"Waduh, bikin kaget saja! Habis buang air kecil, gelap banget malam ini..."*).
  * **Pilihan #1:** Pemain menyampaikan perintah Komandan agar Pak Bayu segera turun melapor ke Pos Induk untuk verifikasi laporan & cuti → Pak Bayu gembira karena sudah **1 tahun penuh** bertugas di rimba tanpa pulang dan sangat merindukan istri & anaknya.
  * **Pilihan #2:** Pak Bayu bercerita tentang **anaknya yang sempat menelpon** sebelum sinyal mati dan minta dibelikan **mainan pesawat** besok pagi → pemain mengingatkan hati-hati di jalan turun → Pak Bayu pamit turun lewat jalur area tong (`Walk == true` aktif setelah dialog selesai).
* **Tragedi Longsor:**
  * Pak Bayu berjalan sampai ke titik longsor (3.5 m sebelum `Tong_Minyak_1`, di sisi pertigaan). Tiba-tiba terdengar **teriakan (`male-scream-85294.mp3`) + gemuruh longsor + guncangan kamera**; `Gundukan_Longsor_Area_Tong` (mesh melengkung + `Wall_Blocker_Longsor`) muncul menutup jalan keluar dan Pak Bayu tertimbun.
  * Monolog panik pemain + objektif: **`[!] Dekati longsoran & periksa kondisi Pak Bayu!`**
* **Dialog di Depan Longsoran (`Trigger_Cek_PakBayu_Longsor`, hanya aktif setelah longsor):** dialog interaktif **2 opsi balasan player** (kamera menoleh ke gundukan):
  1. Player memanggil panik: *"Pak Bayu! Pak, apa Bapak baik-baik saja?!"* → Pak Bayu **hanya mengerang** (*"Ughh... ahh... uhuk..."* + audio erangan).
  2. **Pilihan #1:** Player memanggil / berusaha menenangkan → Pak Bayu **hanya mengerang makin lemah** (*"Hhh... uhuk... ughh..."* / *"Ughh... hhh..."*).
  3. **Pilihan #2:** Player memanggil lagi dengan panik (*"Pak Bayu?! Tolong jawab saya, Pak!"*) → **hening total tanpa suara erangan, hanya `[Pak Bayu] "..."`**.
  4. **Monolog Penutup:** *"Tidak ada jawaban lagi... Jalan keluar tertutup total oleh longsor. Mau tidak mau aku harus lewat gerbang besi Blok Timur meski Komandan melarang karena binatang buas... Aku harus cari gunting rantai!"*
* **Baru setelah dialog selesai** objektif berubah ke **`[!] Cari gunting rantai untuk membuka gerbang Blok Timur`** → setelah `Item_Cutter_Kemah` diambil: **`[!] Potong rantai gerbang Blok Timur untuk mencari pertolongan!`**
* Saat menuju gerbang melewati persimpangan (`Event_Tangisan_Persimpangan`), terdengar **suara tangisan wanita lirih** yang mengarahkan pemain ke gerbang besi tua Blok Timur.

#### Beat 1.3: Memotong Rantai & Membuka Gerbang Besi
* Pemain berjalan mendekati gerbang besi dan berinteraksi dengan rantai menggunakan Cutter.
* **Aksi Interaksi:**
  1. Suara derit logam tajam terpotong (*Metal Snip SFX*).
  2. Rantai jatuh ke tanah atau terlepas dengan animasi `ChainBreak`.
  3. Daun gerbang besi berayun terbuka perlahan dengan suara deritan engsel besi berkarat (*Heavy Gate Creak SFX*).
  4. Jalan menuju lereng tebing di depan kini terbuka bebas.

#### Beat 1.4: Melewati Gerbang & Trigger 1 Aktif (Tangisan Lenyap, Badai Petir & Hujan Deras)
* Pemain melangkah melewati gerbang besi yang terbuka (menyentuh `Cube_Storm_Trigger` di Z: 68).
* **Momen Ketegangan:** Begitu gerbang terlewati, suara tangisan tadi mendadak lenyap ditelan kesunyian ganjil—sebuah jebakan gaib (*supernatural bait*).
* **Aksi Sekuens Badai:**
  1. **Kilatan Petir Mendadak:** Flash putih terang di layar, intensitas cahaya melonjak sesaat.
  2. **Guntur Menggelegar:** Suara petir keras meledak disusul gemuruh badai dahsyat.
  3. **Hujan Deras Mengguyur Tiba-Tiba:** Partikel jarum air hujan deras aktif serentak dengan audio *downpour*.
  4. **Tetesan Air Hujan di Layar:** Layar POV kamera dipenuhi bulir dan lelehan air hujan (`CameraRainDropsOverlay`).
  5. **Kabut Badai Menebal:** Jarak pandang menyempit drastis (`fogDensity: 0.055`).
  6. **Monolog Panik:**
     > *"Sial! Tangisan tadi hilang, dan sekarang petir menyambar deras sekali! Aku harus cepat cari tempat berteduh!"*
  7. **Pembaruan Misi:**
     * **MISI:** `[!] Lari mencari tempat berteduh dari hujan badai!`

#### Beat 1.5: Berlari Panik, Trigger 2 Aktif (Jatuh ke Jurang & Pingsan)
* Dalam kepanikan terhalang kabut tebal dan hujan lebat, pemain berlari maju hingga menginjak `Cube_Jurang_Trigger` di bibir tebing (Z: 86).
* **Aksi Sekuens Jatuh:**
  1. Kontrol dikunci seketika.
  2. Monolog: *"Tunggu... tanahnya amblas?! JURAANG...!! AARGH!"*
  3. Suara gemuruh tebing amblas (*Landslide SFX*).
  4. Kamera menunduk pelan ke jurang dalam (1.6 detik).
  5. Karakter terperosok jatuh ke bawah jurang dengan getaran kamera dahsyat berguling miring (*tumbling roll* $\pm 20^\circ$, durasi ~4.8 detik).
  6. Layar meredup halus ke hitam pekat total (*blackout* pingsan). Suara hujan dan badai padam seketika.
  7. Jeda hening dalam kegelapan (1.8 detik).

#### Beat 1.6: Transisi Dual-Terrain & Terbangun di Dipan Rumah Desa
* Saat layar hitam gulita:
  * `Terrain_Hutan` dinonaktifkan, `Terrain_Desa` diaktifkan.
  * Suasana beralih ke Siang Hari Desa via [`KarthuliaAtmosphereController`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/CUSTOM/Script/Graphics/KarthuliaAtmosphereController.cs) (kabut hutan dimatikan, langit desa siang gambut aktif).
  * Pemain diposisikan berbaring di atas dipan kayu (`Dipan_Kayu_Warga`) di dalam rumah panggung warga (`Rumah_Warga_Desa`).
* **Efek Kedipan Mata Perlahan (Slow Eye Blinks):**
  * **Kedipan 1 (1.5s):** Mata sayu membuka pelan lalu terpejam kembali karena pening: *"Unghh... Di mana... aku...?"*.
  * **Kedipan 2 (1.5s):** Mata membuka lebih lebar, ruangan kamar rumah panggung terlihat jelas dengan cahaya lentera: *"Kepalaku sakit sekali... Ini di dalam rumah warga...?"*.
  * **Kedipan 3 & Bangkit (2.2s):** Mata terbuka sempurna, kamera terangkat tegak lembut ke posisi berdiri: *"Seseorang pasti telah menolongku dari jurang itu... Aku harus berterima kasih."*.
* Kontrol pemain dibuka kembali, dan misi diperbarui:
  * **MISI:** `[!] Bangkit dari dipan dan cari pemilik rumah desa ini`

---

## 4. Konsep Lembaran Lore untuk Bagian Lanjutan (Kertas 1–5)
Setelah terbangun di desa (Bagian 2 & 3), pemain mencari lembaran dokumen:
1. **Lembar 1 (Papan Informasi Pendakian):** Peringatan bahaya kebakaran hutan musim kemarau tahun 1997.
2. **Lembar 2 (Buku Tamu Desa):** Catatan nama-nama warga desa Sei Gambut yang tidak pernah dievakuasi.
3. **Lembar 3 (Surat Warga):** Surat permohonan bantuan masker dan helikopter air yang tak kunjung datang.
4. **Lembar 4 (Peta Lahan Gambut):** Peta jalur sungai yang kini telah mengering dan dipenuhi asap.
5. **Lembar 5 (Sobekan Doa Adat):** Ritual adat tolak bala meminta hujan padamkan api rimba.

---

## 5. Implementasi & Referensi Kode Unity
* **Menu Satu-Klik:**
  * `Horror Tools -> Storyline -> Setup Karhutla Prologue (Bagian 1) in Active Scene`
  * `Horror Tools -> Storyline -> Setup Opening HT + Pak Bayu (Karthulia)`
  * `Horror Tools -> Storyline -> Setup Pak Bayu & Longsor Pertigaan (Karthulia)`
* **Skrip Pengendali Alur Cerita:**
  [`Assets/CUSTOM/Script/Story/KarhutlaStoryPrologue.cs`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/CUSTOM/Script/Story/KarhutlaStoryPrologue.cs)
* **Trigger Cuaca Buruk (Trigger 1):**
  [`Assets/CUSTOM/Script/Story/StormWeatherTrigger.cs`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/CUSTOM/Script/Story/StormWeatherTrigger.cs)
* **Trigger Jurang (Trigger 2):**
  [`Assets/CUSTOM/Script/Story/CliffFallTrigger.cs`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/CUSTOM/Script/Story/CliffFallTrigger.cs)
* **Efek Tetesan Air Hujan di POV Layar:**
  [`Assets/CUSTOM/Script/Graphics/CameraRainDropsOverlay.cs`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/CUSTOM/Script/Graphics/CameraRainDropsOverlay.cs)
* **Pembangun Api Unggun Besar & Sistem Hujan:**
  [`Assets/CUSTOM/Script/Editor/KarthuliaCampfireBuilder.cs`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/CUSTOM/Script/Editor/KarthuliaCampfireBuilder.cs)
* **Pembangun Sistem 2 Terrain (Hutan Malam & Desa Siang):**
  [`Assets/CUSTOM/Script/Editor/KarthuliaTerrainDualZoneBuilder.cs`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/CUSTOM/Script/Editor/KarthuliaTerrainDualZoneBuilder.cs)
* **Pengendali Atmosfer Pencahayaan Dinamis:**
  [`Assets/CUSTOM/Script/Graphics/KarthuliaAtmosphereController.cs`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/CUSTOM/Script/Graphics/KarthuliaAtmosphereController.cs)
