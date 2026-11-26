# STORYLINE & SCENE SCRIPT: KARHUTLA (SCENE: KARTHULIA)
**Nightmare Side Nusantara**

> **Catatan Sinkronisasi:** Dokumen ini adalah acuan resmi kanonikal untuk level **Karhutla** yang ada di scene Unity [`Assets/CUSTOM/Scenes/Karthulia/Karthulia.unity`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/CUSTOM/Scenes/Karthulia/Karthulia.unity).

---

## 1. Premis Utama
Seorang pendaki solo tersesat di tengah rimba pedalaman Kalimantan saat malam menjelang badai. 
Dalam kepanikan mencari perlindungan dari hujan badai yang tiba-tiba mengguyur dahsyat, ia terperosok ke dalam jurang terjal 13 meter dan mendarat di sebuah pemukiman yang anehnya masih berdiri utuh di bawah sinar matahari siang yang remang tertutup kabut asap. 

Penduduknya hidup bersahaja namun waktu seolah membeku: tidak ada sinyal seluler, tidak ada alat elektronik modern, dan jalan keluar tertutup kabut tebal berbau abu gambut. 

Tanpa disadari, desa tersebut adalah pemukiman yang telah musnah puluhan tahun silam dalam tragedi kebakaran hutan hebat (Karhutla), dan seluruh penghuni yang ditemuinya adalah arwah para korban yang terjebak dalam lingkaran waktu.
Sosok gaib utama yang mengintai di balik kabut pekat adalah **Kuntilanak Merah (Arwah Korban Hutan)** yang bersuara tawa dan tangisan lirih di antara pepohonan mati.

---

## 2. Struktur Episode Karhutla / Karthulia (Multi-Bagian)
Alur cerita Karhutla dipecah menjadi beberapa babak modular agar rapi dan mudah diimplementasikan per bagian:
* **BAGIAN 1: Prologue (Shelter Awal, Api Unggun Besar, Badai Kilat & Hujan Deras POV Screen, Jurang, & Transisi Dual-Terrain)** *(Aktif & Terpasang di Scene)*
* **BAGIAN 2: Memasuki Desa Tersembunyi (Siang Hari Asap Gambut) & Bertemu Warga Gaib** *(Tahap Selanjutnya)*
* **BAGIAN 3: Eksplorasi Rumah Panggung & Pengumpulan Sobekan Catatan (Lore 1–5/10)**
* **BAGIAN 4: Teror Kuntilanak Merah & Pelarian Menuju Gerbang Evakuasi**

---

## 3. Detail Skenario BAGIAN 1: PROLOGUE

### 3.1 Karakter & Objek Lingkungan
* **Player:** Pendaki gunung (POV First-Person).
* **Topografi Terrain 200x200m:**
  * **Terrain Hutan (200x200m):** Dataran shelter tinggi (Z: 0-84m, ketinggian ~18m), jurang tebing terjal curam sedalam 15m (Z: 84-114m), dan dasar lembah jurang (Z: 114-200m).
  * **Terrain Desa (200x200m):** Berada di samping hutan (offset X: 300-500m, Z: 0-200m) dengan lembah pemukiman bertingkat, kanal sungai gambut kering, dan pegunungan pembatas alami.
* **Shelter Pendakian (Placeholder):** Rangka kubus kayu (`Cube_Shelter_Placeholder`) dengan 4 tiang di titik awal pemain (X: 100, Z: 40).
* **Api Unggun Besar (`Campfire_ApiUnggun_Besar`):**
  * Terletak di depan shelter (X: 100, Z: 48).
  * Dibangun dengan 12 batu pelindung melingkar, dasar abu arang pekat, dan susunan 8 kayu bakar kerucut (*teepee bonfire*).
  * Menghasilkan kobaran api besar (*Particle System*) berukuran 2.0 – 3.2m, percikan bara beterbangan (*flying embers*), dan kepulan asap tebal ke langit malam.
  * Disertai pencahayaan dinamis oranye hangat berkedip ([`FireLightFlicker`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/CUSTOM/Script/FireLightFlicker.cs)) dengan radius 16m dan audio gemertak api 3D.
* **Trigger 1: Cuaca Buruk (`Cube_Storm_Trigger`):**
  * Terletak di tengah jalan setapak tanah (X: 100, Z: 65, ~25m dari shelter). Kubus transparan biru/cyan berpendar (20x5x5m) terlihat jelas di scene.
  * Memiliki komponen [`StormWeatherTrigger.cs`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/CUSTOM/Script/Story/StormWeatherTrigger.cs).
* **Trigger 2: Jurang Tebing Terjal (`Cube_Jurang_Trigger`):**
  * Terletak tepat di bibir tebing curam (X: 100, Z: 86, ~46m dari shelter). Kubus transparan merah/amber bahaya berpendar (24x5x5m) terlihat jelas di scene.
  * Memiliki komponen [`CliffFallTrigger.cs`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/CUSTOM/Script/Story/CliffFallTrigger.cs).
* **Skybox Langit Mendung Tanpa Bintang (`mountain_night_sky.png` & `night_sky.mat`):**
  * Pemandangan langit malam pegunungan liar alami bersuasana **mendung pekat (overcast) tanpa bintang**: gumpalan awan badai tebal bergulung, gelap, dingin, dan suram.
  * **100% bebas dari bintang** (tanpa taburan bintang malam) dan **100% bebas dari siluet perkotaan**.
  * Dilengkapi barisan 3D puncak pegunungan raksasa (`Perimeter_Gunung_Tinggi`) setinggi 50–75 meter yang memagari batas cakrawala lembah hutan 200x200m.
* **Rumah Warga Desa & Titik Terbangun:**
  * Bangunan rumah panggung kayu tradisional (`Rumah_Warga_Desa`) di desa pada koordinat (X: 400, Z: 85) lengkap dengan dinding papan, jendela berangin, atap pelana kayu, meja, kursi, dan lentera minyak tanah hangat.
  * Di dalam kamar terdapat dipan tempat tidur kayu (`Dipan_Kayu_Warga`), tempat pemain terbaring saat sadar (`Target_DesaSpawnPoint`).
* **Pintu Keluar Desa (`Locked_Door_To_Exit`) & WinTrigger:**
  * Gerbang keluar desa dengan dinding pembatas kokoh (`Door_Wall_Left` & `Door_Wall_Right`) terletak di koordinat (X: 400, Z: 165).
  * Di balik pintu terdapat `WinTrigger` (X: 400, Z: 171) untuk menyelesaikan episode.
  * Kunci pintu (`Key_School_Exit`) dan lemari interaktif (`Interact_Cupboard`) diletakkan di dekat area rumah warga (X: 404, Z: 92).
* **Ghost (Musuh) & Patroli Waypoints:**
  * Ghost musuh aktif (`Enemy`) berpatroli di antara rumah warga dan pintu keluar desa (X: 390, Z: 125).
  * Dilengkapi 5 titik waypoint patroli mengitari pemukiman desa pada terrain 200x200m.
  * Trigger Jumpscare (`GhostFade2D JUMPSCARE (Template)`) diletakkan di tikungan jalan desa (X: 400, Z: 115).
* **Sistem Kabut Khusus Hanya di Hutan:**
  * **Kabut Atmosferik Hutan:** Global fog disetel pekat khusus saat di hutan (`fogDensity = 0.038f`) dan melonjak menjadi kabut badai lebat (`0.055f`) saat hujan tiba-tiba mengguyur.
  * **Kabut Melayang di Lantai Hutan (`Environment_ForestGroundMist`):** Lapisan kabut partikel putih kebiruan halus yang merayap melayang setinggi 0.5 – 2.0m di atas tanah gambut di antara pepohonan rimba.
  * **Eksklusif Hutan (Tidak Masuk ke Desa):** Begitu player jatuh ke jurang dan berpindah ke Desa Siang Hari, seluruh kabut hutan otomatis dimatikan (`RenderSettings.fog = false`), sehingga desa tampak terang benderang siang hari.
* **Sistem Partikel Hujan Tipis:**
  * Partikel air hujan tipis dan halus berbentuk jarum air (`0.014f - 0.024f`), meluncur kencang dan miring mengikuti hadap POV kamera via [`RainFollowPlayer.cs`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/CUSTOM/Script/Nature/RainFollowPlayer.cs).
* **Sistem Efek Kamera POV (Tetesan Hujan di Layar):**
  * [`CameraRainDropsOverlay.cs`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/CUSTOM/Script/Graphics/CameraRainDropsOverlay.cs) menampilkan tetesan air realistis (*beads* & *drips*) yang memercik dan mengalir turun di kaca kamera player.
  * Ringan untuk smartphone RAM 3GB (0 overhead GPU fillrate).
* **Rumah Warga Desa & Titik Terbangun:**
  * Bangunan rumah panggung kayu tradisional (`Rumah_Warga_Desa`) lengkap dengan dinding papan, jendela berangin, atap pelana kayu, meja, kursi, dan lentera minyak tanah hangat.
  * Di dalam kamar terdapat dipan tempat tidur kayu (`Dipan_Kayu_Warga`), tempat pemain terbaring saat sadar.
  * `Target_DesaSpawnPoint` terletak di atas dipan tersebut.

---

### 3.2 Sekuens Alur Bagian 1 (Step-by-Step)

#### Beat 1.1: Selesai Cutscene Pembuka & Kontrol Langsung Bebas
* **State Kontrol:** Begitu teks cutscene selesai, **player langsung bisa dikontrol bergerak bebas** (pergerakan, kamera POV, dan HUD aktif seketika).
* **Suasana:** Malam hari di hutan berkabut tebal, angin dingin bertiup, cahaya hangat membara dari api unggun besar menerangi sekitar shelter.
* **HUD Aktif:** Objektif misi pertama muncul di pojok kiri atas:
  * **MISI:** `[!] Susuri jalan setapak di hutan`
* **Subtitle Monolog 1 (Auto-hide 4 detik):**
  > *"Malam semakin larut... Aku harus segera menyusuri jalan setapak ini mencari jalan keluar."*

#### Beat 1.2: Menyusuri Jalan Setapak Menuju Trigger Cuaca Buruk
* Pemain berjalan melewati api unggun besar dan melangkah maju menyusuri jalan setapak tanah gambut berkabut.

#### Beat 1.3: Trigger 1 Tersentuh (Kilat Menyambar, Hujan Tipis Deras & Kabut Menebal)
* **Kondisi:** Player menyentuh `Cube_Storm_Trigger`.
* **Aksi Sekuens:**
  1. **Kilatan Petir Terang:** Layar mengalami flash putih mendadak, intensitas cahaya bulan melonjak hingga 4.0.
  2. **Guntur Dahsyat:** Suara petir keras meledak lalu bergemuruh.
  3. **Hujan Rintik Tipis Deras Tiba-tiba:** Sistem partikel hujan jarum tipis (1.600 butir/detik menyapu ke arah kamera POV) dan audio *heavy rain downpour* aktif serentak.
  4. **Penebalan Kabut Badai Otomatis:** Kabut hutan menebal dari 0.038 menjadi 0.055, menciptakan atmosfer badai malam mencekam.
  5. **Tetesan Air di Layar (Camera Rain Drops):** Layar kamera player seketika dipenuhi tetesan air hujan realistis yang memercik dan mengalir turun di POV kamera.
  6. **Teks Monolog 2:**
     > *"Sial! Petir dan hujan tiba-tiba turun deras sekali! Aku harus cepat mencari tempat berteduh!"*
  7. **Pembaruan Misi:**
     * **MISI:** `[!] Cari tempat berteduh dari hujan badai!`

#### Beat 1.4: Lari Menuju Ujung Tebing, Terjatuh Lama ke Jurang & Pingsan (Trigger 2)
* **Kondisi:** Dalam kepanikan di tengah hujan lebat, player menyentuh `Cube_Jurang_Trigger` di bibir tebing curam.
* **Aksi Sekuens Jatuh Dramatis:**
  1. Kontrol player dikunci seketika.
  2. Monolog panik:
     > *"Tunggu... tanahnya amblas?! JURAANG...!! AARGH!"*
  3. Suara gemuruh tanah & bebatuan longsor diputar (*Landslide SFX*).
  4. **Menunduk Perlahan ke Jurang (1.6 detik):** Kamera menunduk pelan ke kedalaman jurang tebing yang gelap.
  5. **Guncangan Kamera Jatuh Cukup Lama (~4.8 detik):**
     * Karakter meluncur terperosok ke bawah jurang.
     * Kamera bergetar hebat multi-sumbu dengan efek berguling miring (*tumbling roll* $\pm 20^\circ$) dan tremor benturan batu.
  6. **Pingsan dalam Kegelapan Total:**
     * Layar meredup halus menuju hitam gulita pekat.
     * Suara badai dan hujan berhenti seketika.
     * Jeda hening dalam kegelapan total (1.8 detik).
  7. **Transisi ke Rumah Warga Desa (Saat Layar Masih Hitam):**
     * `Terrain_Hutan_Karthulia` dinonaktifkan (`SetActive(false)`).
     * `Terrain_Desa_Karthulia` diaktifkan (`SetActive(true)`).
     * Suasana pencahayaan beralih ke Siang Hari Desa via [`KarthuliaAtmosphereController`](file:///Users/hanafidesar/Nightmare%20Side%20Nusantara/Assets/CUSTOM/Script/Graphics/KarthuliaAtmosphereController.cs).
     * Player ditempatkan berbaring di atas dipan tempat tidur kayu (`Dipan_Kayu_Warga`) di dalam `Rumah_Warga_Desa`.
     * Kamera berada pada sudut miring tidur menyamping menghadap langit-langit kayu dan jendela kamar.
  8. **Efek Kedipan Mata Perlahan (Slow Eye Blinks) & Monolog "Di Mana Aku?":**
     * **Kedipan 1 (1.5s):** Mata sayu membuka perlahan (alpha 1.0 $\to$ 0.45), lalu terpejam kembali karena pening (alpha 0.45 $\to$ 0.92). Monolog muncul:
       > *"Unghh... Di mana... aku...?"*
     * **Kedipan 2 (1.5s):** Mata membuka lebih lebar, ruangan kamar rumah panggung kayu terlihat semakin jelas dengan cahaya lentera meja. Monolog:
       > *"Kepalaku sakit sekali... Ini di dalam rumah warga...?"*
     * **Kedipan 3 & Bangkit Perlahan (2.2s):** Mata terbuka jernih sempurna (alpha $\to$ 0.0), kamera secara lembut berputar tegak dari posisi tidur ke posisi duduk/berdiri normal. Monolog:
       > *"Seseorang pasti telah menolongku dari jurang itu... Aku harus berterima kasih."*
  9. Kontrol player dibuka kembali secara lembut, dan misi diperbarui:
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
  `Horror Tools -> Storyline -> Setup Karhutla Prologue (Bagian 1) in Active Scene`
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
