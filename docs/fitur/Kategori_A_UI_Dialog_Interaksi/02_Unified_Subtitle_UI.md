# 02. Unified Subtitle UI (`CANVAS_NPC_SUBTITLE`)

## 1. Ringkasan Fungsi

**Unified Subtitle UI** adalah pengontrol subtitle terpusat yang dipasang pada **`CANVAS_NPC_SUBTITLE`**. Script ini menyatukan seluruh jenis teks dialog dan notifikasi pemain ke dalam satu sistem antarmuka yang rapi, bebas tumpang-tindih, dan tetap mempertahankan 100% tampilan visual (*font*, ukuran, warna, posisi, outline/shadow) yang diedit langsung di Unity Editor.

Sistem ini mengatur **4 mode tampilan** dengan **hierarki prioritas ketat** dan **antrean FIFO (First-In, First-Out)**, otomatis beradaptasi dengan lokalisasi bahasa (`LocalizationManager`, termasuk fallback font CJK/Jepang), serta otomatis menyembunyikan diri ketika game dalam keadaan **Pause**.

### Daftar Script Terkait
| Script | Lokasi File | Peran Utama |
|---|---|---|
| `UnifiedSubtitleUI.cs` | `Assets/CUSTOM/Script/UI/UnifiedSubtitleUI.cs` | Controller tunggal (`Singleton`) untuk seluruh mode subtitle pada `CANVAS_NPC_SUBTITLE`. |
| `HorrorModernHUDGenerator.cs` *(Editor Tool)* | `Assets/CUSTOM/Script/Editor/HorrorModernHUDGenerator.cs` | Menyediakan menu Unity Editor untuk membuat/me-bake `CANVAS_NPC_SUBTITLE` lengkap beserta wiring otomatis ke `UnifiedSubtitleUI`. |
| Integrasi Pemanggil | `NPCWandererDialogue.cs`, `UIObjectPopup.cs`, `GameControll.cs`, `KarhutlaStoryPrologue.cs` | Pemanggil resmi untuk masing-masing mode subtitle (NPC, Inspect, Item Tips, dan Monolog Cerita). |

---

## 2. Prasyarat di Scene

1. **Objek `CANVAS_NPC_SUBTITLE` di Hierarchy Scene**
   - Dapat dibuat otomatis melalui menu Unity Editor:
     **`Horror Tools > UI > Bake CANVAS_STORY_PROLOGUE & CANVAS_NPC_SUBTITLE (Visual Edit)`**
   - Jika belum dipasang manual, `UnifiedSubtitleUI.GetOrFind()` dapat menemukan `CANVAS_NPC_SUBTITLE` (baik aktif maupun nonaktif) dan otomatis menambahkan komponen `UnifiedSubtitleUI` serta menjalankan `AutoWireReferences()`.
2. **Struktur Hierarchy Wajib `CANVAS_NPC_SUBTITLE`**
   Agar fitur `AutoWireReferences()` bekerja otomatis tanpa error, pertahankan nama child exact berikut:
   ```text
   CANVAS_NPC_SUBTITLE              [Canvas (ScreenSpaceOverlay, Sort Order 1005), CanvasScaler (1920x1080, match 0.5), GraphicRaycaster, UnifiedSubtitleUI]
   └── Subtitle_TextOnly_Container  [RectTransform (anchor 0.08,0.04 → 0.92,0.32), Image (alpha 0.001, raycastTarget = false)]
       ├── Text_Warga_Orange        [Text (legacy), Outline, Shadow, raycastTarget = false]
       ├── Text_Player_White        [Text (legacy), Outline, Shadow, raycastTarget = false]
       └── Button_Next_Dialogue     [Image (hitam alpha 0.65), Button, size 180x44]
           └── Text_Next            [Text (legacy), Outline, CanvasGroup (auto-added untuk animasi pulse)]
   ```
3. **`EventSystem` Aktif di Scene**
   - Diperlukan agar tombol `Button_Next_Dialogue` pada mode dialog NPC dapat diklik/di-tap.

---

## 3. Arsitektur 4 Mode Tampilan, Prioritas & Antrean FIFO

`UnifiedSubtitleUI` membagi semua teks layar bawah menjadi **4 mode** dengan urutan prioritas dari tertinggi ke terendah:

| Prioritas | Mode Tampilan | Elemen UI yang Aktif | Method Pemanggil | Sumber Pengguna Utama |
|---|---|---|---|---|
| **1 (Tertinggi)** | **NPC Dialogue Mode** | `Text_Warga_Orange` + `Text_Player_White` + `Button_Next_Dialogue` (berkedip/pulse) | `ShowNpcDialogue(...)` / `HideNpcDialogue()` | `NPCWandererDialogue` |
| **2** | **Inspectable Object Player Thought** | `Text_Player_White` saja (tampil instan) | `ShowInspectPlayerDialog(...)` / `UpdateInspectPlayerDialogImmediate(...)` / `HideInspectPlayerDialog()` | `UIObjectPopup` (`InspectableObject`) |
| **3** | **Manual Player Monologue** | `Text_Player_White` saja (bertahan sampai `Hide` dipanggil) | `ShowPlayerMonologueImmediate(...)` / `HidePlayerMonologueImmediate()` | `KarhutlaStoryPrologue` (story beats ter-script) |
| **4 (Terendah)** | **Queued Player Subtitle (FIFO)** | `Text_Player_White` saja (otomatis bergantian sesuai durasi) | `EnqueuePlayerSubtitle(text, duration)` | `GameControll.ShowTip(...)` & monolog otomatis prolog |

### Aturan Prioritas & Mekanisme Antrean FIFO
1. **Proteksi Prioritas Ketat:**
   - **Mode 1 (NPC)** selalu menang. Selama `_isNpcActive == true`, panggilan Mode 2 (`ShowInspectPlayerDialog`), Mode 3 (`ShowPlayerMonologueImmediate`), maupun Mode 4 (antrean FIFO) **tidak akan menimpa** layar dialog NPC.
   - **Mode 2 (Inspect)** memblokir Mode 3 dan Mode 4 selama popup inspect terbuka (`_isInspectActive == true`).
   - **Mode 3 (Manual Monologue)** memblokir Mode 4 selama `_isManualMonologueActive == true`.
2. **Mekanisme Antrean FIFO (`EnqueuePlayerSubtitle`):**
   - Semua panggilan `EnqueuePlayerSubtitle(text, duration)` dimasukkan ke dalam `Queue<QueuedLine>` dan diputar satu per satu sesuai urutan masuk (First-In, First-Out).
   - **Durasi minimum:** Otomatis di-clamp minimal **`0.8f` detik** (`Mathf.Max(0.8f, duration)`).
   - **Jeda napas antar baris:** Ada jeda `0.15f` detik sebelum baris antrean berikutnya tampil.
   - **Anti-duplikat spam:** Jika teks yang masuk identik dengan teks yang sedang tampil (`_activeQueuedText`) atau sama dengan item terakhir dalam antrean (`_lastQueuedText`), teks tersebut diabaikan.
   - **Interupsi & Resume Otomatis:** Jika Mode 1, 2, atau 3 muncul di tengah antrean FIFO, antrean langsung berhenti sejenak (menunggu). Begitu `HideNpcDialogue()`, `HideInspectPlayerDialog()`, atau `HidePlayerMonologueImmediate()` dipanggil dan masih ada sisa baris di `_playerQueue`, pemroses antrean (`ProcessPlayerQueueRoutine`) **otomatis dilanjutkan**; jika antrean kosong, `containerObj` otomatis dimatikan (`SetActive(false)`).
3. **Auto-Hide Saat Pause:**
   - Di `Update()`, jika `Time.timeScale == 0f` atau `GameControll.Instance.pausePanel.activeInHierarchy == true`, komponen `subtitleCanvas.enabled` otomatis diatur ke `false` agar subtitle tidak menutupi menu Pause, lalu aktif kembali saat game dilanjutkan.

---

## 4. Cara Menggunakan & Mengedit Tampilan di Unity Editor

### A. Menyiapkan `CANVAS_NPC_SUBTITLE` di Scene Baru
1. Buka scene target di Unity Editor.
2. Di menu bar atas Unity, klik:
   **`Horror Tools > UI > Bake CANVAS_STORY_PROLOGUE & CANVAS_NPC_SUBTITLE (Visual Edit)`**
3. Pastikan di Hierarchy muncul **`CANVAS_NPC_SUBTITLE`** dengan komponen **`UnifiedSubtitleUI`** dan semua field referensi sudah terisi otomatis.
4. Simpan scene (`Cmd/Ctrl + S`).

### B. Mengedit Tampilan Visual Langsung di Unity Editor
`UnifiedSubtitleUI` **tidak menimpa** ukuran font, warna, posisi `RectTransform`, maupun style `Outline`/`Shadow` yang Anda atur di Editor (font awal disimpan lewat `CacheEditorFonts()` di `Awake()`).

Langkah mengedit visual secara langsung:
1. Di Hierarchy, pilih **`CANVAS_NPC_SUBTITLE > Subtitle_TextOnly_Container`**.
2. Centang sementara checkbox **Active** di kiri atas Inspector agar tampilan preview terlihat di Scene/Game View.
3. Edit elemen sesuai kebutuhan:
   - **`Text_Warga_Orange`**: Atur `Font`, `Font Size` (default `32`), `Color` (default kuning jeruk `#FF9400`), posisi `RectTransform`, `Outline`, dan `Shadow`.
   - **`Text_Player_White`**: Atur `Font`, `Font Size` (default `32`), `Color` (default putih `#FFFFFF`), serta area `Anchor Min/Max`.
   - **`Button_Next_Dialogue` & `Text_Next`**: Atur posisi tombol, warna background (`Image`), ukuran (`180x44`), dan gaya teks tombol `"Next ▶"`.
4. **Setelah selesai mengedit**, nonaktifkan kembali **`Subtitle_TextOnly_Container`** *(opsional, karena `Awake()` juga otomatis menonaktifkannya saat Play)*.
5. Pastikan **tidak mengubah nama** child object jika Anda mengandalkan `AutoWireReferences()`, atau hubungkan ulang referensinya secara manual di Inspector `UnifiedSubtitleUI`.

### C. Contoh Pemanggilan Lewat Script C#

Selalu gunakan `UnifiedSubtitleUI.GetOrFind()` agar aman meskipun `CANVAS_NPC_SUBTITLE` belum aktif saat awal scene:

```csharp
using UnityEngine;

public class ContohPemanggilSubtitle : MonoBehaviour
{
    // 1. Mode NPC Dialogue (Prioritas Tertinggi: Teks Oranye + Putih + Tombol Next)
    public void ContohDialogNPC()
    {
        UnifiedSubtitleUI ui = UnifiedSubtitleUI.GetOrFind();
        if (ui == null) return;

        ui.ShowNpcDialogue(
            npcLine: "Pak RT: \"Jangan lewat jembatan utara malam ini!\"",
            playerLine: "\"Kenapa, Pak? Memangnya ada apa di sana?\"",
            nextButtonLabel: "Next ▶",
            onNextClicked: () =>
            {
                Debug.Log("Pemain menekan tombol Next!");
                ui.HideNpcDialogue();
            }
        );
    }

    // 2. Mode Inspect Player Thought (Prioritas 2: Teks Putih Instan saat Inspect)
    public void ContohInspectObjek()
    {
        UnifiedSubtitleUI ui = UnifiedSubtitleUI.GetOrFind();
        if (ui == null) return;

        ui.ShowInspectPlayerDialog("Kunci ini sudah berkarat, mungkin cocok untuk pintu gudang.");
        // Saat popup ditutup, WAJIB panggil:
        // ui.HideInspectPlayerDialog();
    }

    // 3. Mode Manual Monologue (Prioritas 3: Tahan di layar sampai Hide dipanggil)
    public void ContohMonologStoryBeat()
    {
        UnifiedSubtitleUI ui = UnifiedSubtitleUI.GetOrFind();
        if (ui == null) return;

        ui.ShowPlayerMonologueImmediate("Suara langkah kaki itu... datang dari lantai atas.");
        // Setelah cutscene/event selesai, panggil:
        // ui.HidePlayerMonologueImmediate();
    }

    // 4. Mode Queued FIFO Subtitle (Prioritas 4: Antrean otomatis untuk tips/monolog singkat)
    public void ContohNotifikasiBerantrean()
    {
        UnifiedSubtitleUI ui = UnifiedSubtitleUI.GetOrFind();
        if (ui == null) return;

        ui.EnqueuePlayerSubtitle("Kamu mengambil Kunci Gudang.", 2.5f);
        ui.EnqueuePlayerSubtitle("Sebaiknya aku segera memeriksa pintu belakang.", 3.0f);
    }
}
```

---

## 5. Referensi Lengkap Variabel Inspector

### `UnifiedSubtitleUI.cs`
*(Header: `Scene UI References (Editable in Unity Editor)`)*

| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
|---|---|---|---|---|
| `subtitleCanvas` | `Canvas` | `null` *(auto-wire)* | Wajib | Referensi ke komponen `Canvas` milik `CANVAS_NPC_SUBTITLE`. Digunakan untuk menyembunyikan subtitle saat Pause (`enabled = false`). Auto-diisi dari `GetComponent<Canvas>()`. |
| `containerObj` | `GameObject` | `null` *(auto-wire)* | Wajib | Root container (`Subtitle_TextOnly_Container`) yang diaktifkan/dinonaktifkan untuk memunculkan atau menyembunyikan seluruh blok subtitle. |
| `npcSubtitleText` | `UnityEngine.UI.Text` | `null` *(auto-wire)* | Wajib | Komponen `Text` untuk dialog NPC (`Text_Warga_Orange`). Hanya tampil pada Mode 1 (NPC Dialogue). |
| `playerSubtitleText` | `UnityEngine.UI.Text` | `null` *(auto-wire)* | Wajib | Komponen `Text` untuk balasan/pikiran/monolog/notifikasi player (`Text_Player_White`). Digunakan oleh seluruh 4 mode. |
| `nextButtonObj` | `GameObject` | `null` *(auto-wire)* | Wajib | Objek tombol lanjut (`Button_Next_Dialogue`) yang memiliki komponen `Button`. Hanya tampil pada Mode 1 (NPC Dialogue). |
| `nextSubtitleText` | `UnityEngine.UI.Text` | `null` *(auto-wire)* | Wajib | Label teks di dalam tombol Next (`Text_Next`), misal `"Next ▶"` atau `"Selesai ✕"`. Otomatis diberi `CanvasGroup` untuk efek berkedip (`PulseNextRoutine`). |

### Properti & Method Publik Utama (Non-Inspector)
| Anggota | Signature | Fungsi |
|---|---|---|
| `Instance` | `public static UnifiedSubtitleUI Instance { get; private set; }` | Akses instance aktif saat ini. |
| `IsNpcDialogueActive` | `public bool IsNpcDialogueActive` | Bernilai `true` selama Mode 1 (NPC Dialogue) sedang aktif. |
| `GetOrFind()` | `public static UnifiedSubtitleUI GetOrFind()` | Mencari `UnifiedSubtitleUI` (termasuk yang inactive) atau otomatis memasangnya ke `CANVAS_NPC_SUBTITLE` jika ditemukan di scene. |
| `AutoWireReferences()` | `public void AutoWireReferences()` | Menghubungkan 6 referensi Inspector secara otomatis berdasarkan nama child standar. |

---

## 6. Contoh Kasus & Pengisian Nyata

### Kasus: Skenario Tabrakan 3 Sistem Sekaligus (Item Pickup + Inspect + NPC)

1. Pemain mengambil **Kunci Gudang** → `GameControll.ShowTip(itemId, 6)` memanggil `EnqueuePlayerSubtitle("Kamu mengambil Kunci Gudang", 3f)` → tampil di `Text_Player_White` (Mode 4).
2. Di detik ke-1, pemain mendekati **Warga Desa** → `NPCWandererDialogue` memanggil `ShowNpcDialogue(...)` (Mode 1).
   - `Text_Warga_Orange`, `Text_Player_White`, dan `Button_Next_Dialogue` langsung mengambil alih layar.
   - Jika selama ngobrol ada tips lain yang masuk via `EnqueuePlayerSubtitle`, tips tersebut **antre dengan tenang di `_playerQueue`** tanpa merusak dialog NPC.
3. Pemain menekan `Selesai ✕` → `HideNpcDialogue()` dipanggil.
   - `UnifiedSubtitleUI` mendeteksi masih ada sisa pesan di `_playerQueue` → `Text_Warga_Orange` & `Button_Next_Dialogue` disembunyikan (`SetPlayerOnlyVisualState`), lalu sisa pesan antrean langsung ditampilkan satu per satu di `Text_Player_White` hingga selesai, kemudian `Subtitle_TextOnly_Container` otomatis mati.

---

## 7. Troubleshooting Umum

| Gejala / Masalah | Penyebab | Solusi |
|---|---|---|
| Subtitle sama sekali tidak muncul di scene baru. | Tidak ada GameObject bernama persis `CANVAS_NPC_SUBTITLE` dan tidak ada komponen `UnifiedSubtitleUI` di scene. | Jalankan menu `Horror Tools > UI > Bake CANVAS_STORY_PROLOGUE & CANVAS_NPC_SUBTITLE (Visual Edit)` lalu simpan scene. |
| `EnqueuePlayerSubtitle` tidak tampil sama sekali. | 1. Mode prioritas lebih tinggi lupa ditutup (`HideNpcDialogue`, `HideInspectPlayerDialog`, atau `HidePlayerMonologueImmediate` belum dipanggil).<br>2. Teks yang dikirim sama persis dengan teks yang sedang tampil (terfilter anti-duplikat). | Pastikan setiap panggilan `Show...` pada Mode 1/2/3 selalu berpasangan dengan `Hide...` saat selesai. |
| Tombol `Next ▶` tidak bisa diklik atau di-tap. | 1. Tidak ada `EventSystem` di scene.<br>2. Canvas lain dengan `Sorting Order > 1005` memiliki panel transparan dengan `Raycast Target = true` yang menutupi layar. | Pastikan `EventSystem` ada di scene dan pastikan tidak ada panel UI lain di atas sorting order `1005` yang memblokir raycast. |
| Teks Bahasa Jepang/CJK tampil kotak-kotak (missing glyph). | `LocalizationManager.CJKFallbackFont` belum tersedia atau font custom Editor tidak mendukung karakter CJK. | `UnifiedSubtitleUI` sudah memanggil `LocalizationManager.EnsureFontForLanguage(txt, editorFont)`. Pastikan aset font fallback CJK pada `LocalizationManager` sudah terpasang dengan benar. |
| Perubahan ukuran font/posisi di Inspector hilang saat Play. | Referensi di `UnifiedSubtitleUI` menunjuk ke objek lama atau scene belum disimpan sebelum Play. | Cek ke-6 referensi di Inspector `UnifiedSubtitleUI`, pastikan semuanya menunjuk ke child di dalam `CANVAS_NPC_SUBTITLE` yang Anda edit, lalu simpan scene. |
