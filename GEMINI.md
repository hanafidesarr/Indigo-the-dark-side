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
