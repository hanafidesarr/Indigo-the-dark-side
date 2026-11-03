# PANDUAN & PROMPT ACUAN PEMBUATAN STORYLINE SCENE
**Nightmare Side Nusantara**

Dokumen ini berisi panduan, daftar pertanyaan perancangan (kuesioner), dan *Reusable AI Prompt Template* untuk merancang alur cerita (storyline & gameplay sequence) pada setiap scene game (*Gua Jepang, Kampung Gajah, Morgue, School*, dan scene lainnya).

---

## 1. Kuesioner Perancangan Scene (Pertanyaan Kunci)
Saat Anda ingin membuat cerita untuk scene baru, cukup jawab pertanyaan-pertanyaan ringkas di bawah ini:

1. **Nama Scene & Lokasi:**
   * Di mana lokasi cerita berlangsung? (Contoh: Bunker Gua Jepang di Bandung / Taman Hiburan Terbengkalai Kampung Gajah / Kamar Jenazah RSUD Tua / Gedung Sekolah Kolonial).
2. **Siapa Karakter Pemain & Mengapa Ada di Sana?**
   * Siapa sosok pemain? (Contoh: Penjelajah urbex, jurnalis investigasi, penjaga malam baru, siswa yang terkunci).
3. **Sosok Gaib Utama (Antagonis):**
   * Hantu apa yang meneror? (Contoh: Arwah serdadu romusha, Kuntilanak Merah, Suster Ngesot, Pocong, Genderuwo).
   * Apa hubungannya hantu tersebut dengan tragedi masa lalu di lokasi ini?
4. **Momen Pembuka (Prolog / Intro):**
   * Di mana pemain pertama kali berdiri saat game dimulai?
   * Apa monolog batin pertama pemain?
   * Peristiwa apa yang memicu pemain harus mulai bergerak? (Contoh: Suara benturan pintu, kilatan petir, bisikan misterius).
5. **Objektif Awal (Misi Pertama):**
   * Teks misi apa yang muncul di kiri atas layar? (Contoh: "Temukan jalan keluar", "Cari sumber suara", "Periksa ruang kepala sekolah").
6. **Trigger / Twist Transisi:**
   * Apa rintangan pertama yang dihadapi? (Contoh: Terjatuh ke jurang, pintu terkunci otomatis di belakang pemain, lampu padam total).
7. **Dokumen Lore (Isi Kertas yang Dikumpulkan):**
   * Kertas apa yang dikumpulkan pemain? (Halaman buku harian, catatan militer, laporan otopsi, sobekan koran lama).

---

## 2. Reusable Prompt Template (Salin & Gunakan ke AI)

Salin teks prompt di bawah ini ke chat AI kapan pun Anda ingin membuat cerita scene baru:

```markdown
Kamu adalah Narrative Designer & Level Designer untuk game horor "Nightmare Side Nusantara" (Unity).

Tolong buatkan dokumen Storyline & Sequence Gameplay terstruktur dalam bahasa Indonesia untuk scene berikut:
- Nama Scene: [Gua_Jepang / Kampung_Gajah / Morgue / School_Demo / Lainnya]
- Karakter Pemain: [Jurnalis / Siswa / Penjelajah Urbex / Petugas]
- Tema Urban Legend / Latar Belakang: [Jelaskan latar belakang singkatnya]
- Sosok Gaib Utama: [Arwah Militer / Kuntilanak / Pocong / Genderuwo / Suster]
- Pemicu Awal: [Pintu terkunci / Kilat / Lampu mati / Suara misterius]

Format dokumen harus terdiri dari bagian-bagian berikut:
1. **Premis Utama**: Latar belakang sejarah/tragedi, misteri lokasi, dan nasib tempat tersebut.
2. **Struktur Multi-Bagian Scene (Episode Breakdown)**:
   - **Bagian 1 (Prologue)**: Momen pembuka, monolog batin awal, bahaya lingkungan, dan trigger transisi babak.
   - **Bagian 2 (Eksplorasi Area & Karakter)**: Area baru yang dimasuki pemain, pertemuan NPC/petunjuk awal.
   - **Bagian 3 (Investigasi & Pengumpulan Lore)**: Pencarian lembaran kertas/dokumen cerita (kertas 1–5/10) dan puzzle kunci/lemari.
   - **Bagian 4 (Klimaks, Teror Hantu & Pintu Keluar)**: Pengejaran hantu utama dan jalan keluar untuk menyelesaikan scene.
3. **Karakter & Placeholder Objek**: Daftar karakter (Player, Hantu, NPC) dan objek placeholder dasar (Cube trigger tebing/pintu, shelter, wadah kunci, dsb).
4. **Detail Sekuens Gameplay Bagian 1 (Step-by-Step Beat)**:
   - Beat 1.1 (Intro & Monolog Pembuka): Kondisi kontrol terkunci, suasana lingkungan, teks monolog batin tanpa suara.
   - Beat 1.2 (Objektif Misi Awal): Teks misi di pojok kiri atas layar (Objective HUD).
   - Beat 1.3 (Eksplorasi & Trigger Area): Objek trigger (Cube), jarak, dan interaksi yang harus dilakukan.
   - Beat 1.4 (Twist / Transisi Menuju Bagian 2): Event dramatis, penonaktifan kontrol, gerakan kamera dramatis, dan transisi layar Fade to Black.
5. **Daftar Dokumen Lore (Kertas yang Dikumpulkan)**: Ringkasan isi teks untuk 5–10 lembar kertas yang dicari pemain agar misteri terungkap bertahap.
6. **Catatan Teknis Unity & Menu Editor**: Penamaan menu `Horror Tools -> Storyline -> Setup [NamaScene] (Bagian 1) in Active Scene`, nama komponen skrip, dan instruksi peletakan objek placeholder.

Gunakan gaya bahasa narasi yang mencekam, khas horor urban legend Nusantara, dan monolog batin yang realistis tanpa suara (subtitle text).
```
