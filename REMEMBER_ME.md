# Remember Me — Daftar Ide & Catatan Pengembangan

File ini menyimpan ide-ide fitur, otomasi, dan rencana pengembangan yang ingin diingat & dikerjakan di kemudian hari.

- Tanya **"apa ide saya?"** → Agent akan membaca dan merangkum daftar dari file ini.
- Katakan **"simpan ide ini"** → Agent akan menambahkan ide baru ke bagian bawah daftar di file ini.

---

## Daftar Ide

### 1. [ ] Membuat Antigravity Skill Auto-Builder untuk Fitur Reusable Unity
- **Tanggal dicatat:** 2026-12-03
- **Ide:** Membuat Skill khusus project (di `.agents/skills/.../SKILL.md` + `scripts/`) agar fitur-fitur reusable yang sudah didokumentasikan di `docs/fitur/` (contohnya `01_Inspectable_Object_Dan_UIObjectPopup`, NPC dialog, jumpscare, pintu & kunci, dll.) bisa dibuat otomatis oleh Agent dengan konfigurasi **default** hanya lewat 1 perintah singkat di chat.
- **Opsi bentuk yang sempat dibahas:**
  1. **1 Skill Khusus per Fitur** (misal `spawn-inspectable-object`, `spawn-npc-dialogue`, `spawn-jumpscare`) untuk fitur yang paling sering dipakai.
  2. **1 Skill Master** (misal `nightmare-feature-builder`) yang merujuk ke seluruh 15 dokumen di `docs/fitur/` dan memiliki script helper di `scripts/`.
  3. Opsional: dipadukan dengan menu 1-klik di Unity Editor (`GameObject > Nightmare Side > ...`).
- **Referensi:** `docs/fitur/README.md`
