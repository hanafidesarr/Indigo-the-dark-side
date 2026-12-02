# 13. Sistem Lokalisasi Multi-Bahasa (JSON & Auto-Localize)

## Ringkasan Fungsi

Dokumen ini menjelaskan arsitektur dan cara penggunaan **Sistem Lokalisasi Multi-Bahasa** yang mendukung **3 bahasa bawaan** (`English`, `Indonesian`, `Japanese`) dengan penyimpanan kamus berbasis file **JSON hierarkis** di folder `Resources/Localization/`.

Sistem dirancang agar **minim konfigurasi manual**:
- **`LocalizationManager`** berjalan otomatis sebelum scene pertama dimuat (`RuntimeInitializeOnLoadMethod`), memuat preferensi bahasa pemain dari `PlayerPrefs`, dan melakukan **`AutoLocalizeScene()`** setiap kali scene berpindah.
- **`LocalizedText`** menerjemahkan teks komponen `UnityEngine.UI.Text` secara reaktif ketika bahasa diganti, termasuk mengganti font secara otomatis ke **CJK Fallback Font** untuk Bahasa Jepang serta fallback ke `AutoTranslateService` jika key belum terdaftar.
- **`LanguageSelectorUI`** menyediakan UI *Select Box* + *Modal Dialog* pemilih bahasa yang bahkan dapat **membangun dirinya sendiri secara otomatis** di dalam panel `Options/Settings` atau `Options02/Settings` pada semua scene.

### Daftar Script & Aset Terkait

| File | Path Relatif | Peran Utama |
| :--- | :--- | :--- |
| `LocalizationManager.cs` | `Assets/CUSTOM/Script/Localization/LocalizationManager.cs` | Static manager pusat: memuat JSON, zero-dependency recursive JSON parser, lookup 6 tingkat (termasuk fallback English & konteks scene), auto-localize seluruh scene, pengelolaan font CJK Jepang, serta helper `LocalizationExtensions` dan alias `L`. |
| `LocalizedText.cs` | `Assets/CUSTOM/Script/Localization/LocalizedText.cs` | Komponen `MonoBehaviour` untuk komponen `UnityEngine.UI.Text` agar terjemahan & font diperbarui otomatis saat `OnEnable()` dan event `OnLanguageChanged`. |
| `LanguageSelectorUI.cs` | `Assets/CUSTOM/Script/Localization/LanguageSelectorUI.cs` | Komponen UI pemilih bahasa berbentuk tombol *Select Box* + *Modal Popup* (`LanguageSelectModal`) yang mudah diskalakan untuk 5+ bahasa. |
| `id.json` (serta `en.json`, `ja.json`) | `Assets/Resources/Localization/id.json` | Kamus terjemahan terstruktur per scene (`"scene"`) dan global (`"default"`). |

---

## Prasyarat di Scene

1. **File Kamus JSON di `Resources`**:
   - File `en.json`, `id.json`, dan `ja.json` **wajib berada** di folder `Assets/Resources/Localization/` agar bisa dimuat via `Resources.Load<TextAsset>("Localization/" + code)`.
   - File `en.json` wajib lengkap karena berfungsi sebagai **`_fallbackDictionary`** apabila sebuah key belum diterjemahkan di bahasa lain.
2. **Komponen `UnityEngine.UI.Text` (Legacy UI Text)**:
   - Sistem `LocalizedText` dan `AutoLocalizeScene()` bekerja pada `UnityEngine.UI.Text` (bukan TextMeshPro).
3. **Panel Options untuk Auto-Inject `LanguageSelectorUI` (Opsional)**:
   - Jika scene memiliki objek bernama **`Options`**, **`Options02`**, atau **`Option`** yang di dalamnya terdapat child bernama **`Settings`**, `LocalizationManager.EnsureAllScenesLanguageUI()` akan otomatis menambahkan `LanguageSelectorUI` dan membangun tombol *Select Box* serta modalnya di Root `Canvas`.
4. **Audio Klik (Opsional)**:
   - `LanguageSelectorUI` akan mencari GameObject bernama `"Audio Click Button"` (dengan komponen `AudioSource`) untuk memainkan efek suara saat tombol bahasa diklik.

---

## Cara Menggunakan (Langkah Step-by-Step di Unity Editor)

### A. Menambahkan Teks Terjemahan Baru ke JSON

1. Buka ketiga file berikut secara bersamaan:
   - `Assets/Resources/Localization/en.json`
   - `Assets/Resources/Localization/id.json`
   - `Assets/Resources/Localization/ja.json`
2. Tentukan apakah teks tersebut berlaku **khusus satu scene** atau **global**:
   - **Khusus Scene**: masukkan di bawah `"scene" -> "<NamaScenePersis>" -> "<kategori>"` (misal `"scene" -> "MainMenu" -> "panels"` atau `"Sleep_Paralysis" -> "narratives"`).
   - **Global (semua scene)**: masukkan di bawah `"default" -> "<kategori>"` (misal `"buttons"`, `"tips"`, `"items"`, `"hud"`, `"prologue"`, `"lore"`).
3. Tambahkan pasangan `"KEY": "Nilai Terjemahan"`. Pastikan sintaks JSON valid (tanda kutip ganda, koma antarentri, tidak ada *trailing comma* di akhir blok).
   - Gunakan `\n` untuk baris baru, `\"` untuk tanda kutip di dalam teks, dan `{0}`, `{1}` untuk teks berformat dinamis (`GetFormatted`).

### B. Memasang `LocalizedText` pada Elemen UI di Unity Editor

Ada dua cara agar komponen `Text` diterjemahkan:

1. **Cara Eksplisit (Direkomendasikan untuk Key Abstrak seperti `WARNING_DESC`)**:
   - Pilih GameObject yang memiliki komponen `UnityEngine.UI.Text`.
   - Klik **Add Component** -> **`LocalizedText`**.
   - Isi field **`localizationKey`** dengan key JSON (misal: `WARNING_DESC`, `REWARD_STAMINA_DESC`, atau full path `scene.MainMenu.panels.WARNING_DESC`).
2. **Cara Otomatis (Auto-Localize)**:
   - Biarkan `localizationKey` kosong (atau bahkan tanpa menambahkan komponen `LocalizedText`).
   - Pastikan teks awal pada komponen `Text` di Inspector sama persis dengan key yang ada di JSON (misal `"OPTIONS"` atau `"PLAY"`).
   - Saat scene dimuat, `LocalizationManager.AutoLocalizeScene()` akan mendeteksinya, otomatis memasang `LocalizedText`, dan mengganti teks sesuai bahasa aktif.
   - **Pengecualian Penting:** `AutoLocalizeScene()` secara sengaja **melewati** objek `Text` yang namanya mengandung `printtext`, `cutscene`, `objectivemisi`, `monologuesubtitle`, `text_warga`, atau `text_player` agar styling/font Editor pada prolog & subtitle tetap terjaga (hanya font CJK yang disesuaikan jika berbahasa Jepang). Untuk objek-objek tersebut, terjemahan dipanggil langsung dari script melalui `LocalizationManager.Get(...)`.

### C. Memasang / Kustomisasi `LanguageSelectorUI`

1. **Mode Otomatis (Tanpa Setup Manual)**:
   - Cukup pastikan hierarki menu pengaturan mengikuti pola `Options/Settings` (MainMenu) atau `Options02/Settings` (scene gameplay). `LocalizationManager` akan otomatis memasang `LanguageSelectorUI` saat scene dibuka.
2. **Mode Manual / Kustomisasi Warna**:
   - Pilih objek `Settings` di dalam panel Options, tambahkan komponen **`LanguageSelectorUI`**.
   - Jika ingin memakai tombol/modal buatan sendiri, drag referensi elemen UI ke bagian `Select Box Elements` dan `Modal Dialog Elements`. Jika dibiarkan kosong (`null`), script akan meng-generate `LanguageSelectBox` dan `LanguageSelectModal` secara prosedural saat `Awake()`.
   - Sesuaikan warna tampilan pada bagian **`Modal Item Styling`** dan **`Styling`** di Inspector.

### D. Mengambil Terjemahan dari Kode C#

```csharp
// Cara standar
string label = LocalizationManager.Get("PLAY");
string withFallback = LocalizationManager.Get("CUSTOM_KEY", "Default Text");

// Teks dengan parameter format ({0}, {1})
string info = LocalizationManager.GetFormatted("YOU_COLLECT_PICTURES", 10);

// Cara singkat via Extension Method atau alias 1-huruf 'L'
string s1 = "PLAY".Localize();
string s2 = "PLAY"._();
string s3 = "YOU_COLLECT_PICTURES".Localize(5);
string s4 = L.Get("OPTIONS");
string s5 = L._("EXIT");

// Mengganti bahasa secara programatik (otomatis menyimpan ke PlayerPrefs & refresh scene)
LocalizationManager.SetLanguage(GameLanguage.Indonesian);
```

---

## Referensi Lengkap Variabel Inspector

### 1. `LocalizedText.cs`

| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :--- | :--- |
| `localizationKey` (`[SerializeField]`) | `string` | `""` | Opsional | Key kamus JSON yang digunakan untuk menerjemahkan `Text`. Jika kosong, otomatis memakai teks awal (`uiText.text.Trim()`). Contoh: `"WARNING_DESC"` atau `"scene.MainMenu.buttons.PLAY"`. |

### 2. `LanguageSelectorUI.cs`

| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :--- | :--- |
| `languageTitleText` | `Text` | `null` | Opsional (Auto-build) | Label judul `"LANGUAGE"` / `"BAHASA"` di panel Settings (diduplikasi dari `Title/VolumeTitle` pada scene non-MainMenu/Karthulia). |
| `selectBoxButton` | `Button` | `null` | Opsional (Auto-build) | Tombol dropdown/select box yang membuka modal pilihan bahasa (`OpenModal()`). |
| `selectBoxButtonText` | `Text` | `null` | Opsional (Auto-build) | Teks di dalam tombol select box, otomatis diformat menjadi `"🌐  INDONESIA   ▼"`. |
| `modalBackdropObj` | `GameObject` | `null` | Opsional (Auto-build) | Objek backdrop layar penuh (`LanguageSelectModal`) di bawah Root `Canvas`; klik backdrop akan menutup modal. |
| `modalOptionsContainer` | `Transform` | `null` | Opsional (Auto-build) | Container `VerticalLayoutGroup` tempat item tombol bahasa (`Item_EN`, `Item_ID`, `Item_JA`) dibuat/diisi. |
| `modalTitleText` | `Text` | `null` | Opsional (Auto-build) | Teks judul di bagian atas kotak modal (diisi `LocalizationManager.Get("LANGUAGE")`). |
| `modalCloseButton` | `Button` | `null` | Opsional (Auto-build) | Tombol `"CLOSE"` untuk menutup modal (`CloseModal()`). |
| `selectedItemBgColor` | `Color` | `(0.83, 0.83, 0.83, 1)` | Opsional | Warna background item opsi bahasa yang sedang aktif/terpilih di modal. |
| `normalItemBgColor` | `Color` | `(0.18, 0.18, 0.2, 1)` | Opsional | Warna background item opsi bahasa yang tidak terpilih di modal. |
| `selectedTextColor` | `Color` | `Color.black` | Opsional | Warna teks item opsi bahasa yang sedang aktif/terpilih. |
| `normalTextColor` | `Color` | `Color.white` | Opsional | Warna teks item opsi bahasa yang tidak terpilih. |
| `activeGoldColor` | `Color` | `(1, 0.85, 0.2, 1)` | Opsional | Warna emas untuk outline tombol/modal dan judul modal (kecuali di scene `Sleep_Paralysis` yang memakai putih). |
| `normalWhiteColor` | `Color` | `Color.white` | Opsional | Warna teks putih standar (misal label tombol `CLOSE`). |
| `inactiveDimColor` | `Color` | `(0.7, 0.7, 0.7, 1)` | Opsional | Warna redup untuk elemen tidak aktif. |

### 3. Enum & Konstanta Penting pada `LocalizationManager.cs` (Non-Inspector)

| Simbol | Tipe / Nilai | Keterangan |
| :--- | :--- | :--- |
| `GameLanguage.English` | `0` (kode `"en"`) | Bahasa default saat game pertama kali dijalankan. |
| `GameLanguage.Indonesian` | `1` (kode `"id"`) | Bahasa Indonesia (`Resources/Localization/id.json`). |
| `GameLanguage.Japanese` | `2` (kode `"ja"`) | Bahasa Jepang (`Resources/Localization/ja.json`) dengan dukungan `CJKFallbackFont`. |
| `LANGUAGE_PREF_KEY` | `"SelectedLanguage"` | Key `PlayerPrefs` untuk menyimpan pilihan bahasa secara permanen. |
| `OnLanguageChanged` | `static event Action` | Event yang dipanggil setiap kali bahasa berubah atau di-reload. |

---

## Contoh Kasus & Contoh Pengisian Nyata

### Kasus 1: Struktur File JSON (`Assets/Resources/Localization/id.json`)

Berikut contoh potongan struktur JSON yang valid dan cara alias key dihasilkan otomatis oleh `LocalizationManager.ParseJsonDictionary()`:

```json
{
  "scene": {
    "MainMenu": {
      "panels": {
        "WARNING!": "PERINGATAN!",
        "WARNING_DESC": "Game ini mengandung konten horor, adegan menegangkan, dan darah."
      },
      "popups": {
        "YOU_COLLECT_PICTURES": "Kamu mengumpulkan {0} foto!"
      }
    },
    "Sleep_Paralysis": {
      "narratives": {
        "REWARD_STAMINA_DESC": "Tonton iklan untuk mendapatkan stamina tambahan!",
        "REWARD_EYEPILLS_DESC": "Tonton iklan untuk mendapatkan Pil Mata!"
      }
    }
  },
  "default": {
    "buttons": {
      "PLAY": "Play",
      "OPTIONS": "PENGATURAN",
      "CLOSE": "TUTUP"
    },
    "tips": {
      "TIP_YOU_NEED": "Kamu membutuhkan ",
      "TIP_FIND_PAPERS": "Kamu harus menemukan semua kertas sebelum pergi!",
      "CAMERA": "Kamera"
    }
  }
}
```

Dari entri `"WARNING_DESC"` di atas, parser secara otomatis mendaftarkan alias berikut (tidak peka huruf besar/kecil):
1. `scene.MainMenu.panels.WARNING_DESC` (full hierarchical key)
2. `MainMenu.WARNING_DESC` dan `MainMenu.panels.WARNING_DESC` (scene alias)
3. `panels.WARNING_DESC` (category alias)
4. `WARNING_DESC` (leaf key; key di dalam `"scene"` otomatis menimpa key yang sama di `"default"`).

### Kasus 2: Menambah Bahasa Keempat (Misalnya Bahasa Korea / Spanyol)

1. Tambahkan nilai enum baru di `LocalizationManager.cs` pada `GameLanguage` (misal `Korean = 3`) dan tambahkan `case GameLanguage.Korean: return "ko";` di `GetLanguageCode()`.
2. Buat file `Assets/Resources/Localization/ko.json` dengan menyalin struktur dari `en.json` lalu terjemahkan nilainya.
3. Tambahkan entri baru ke daftar `LanguageSelectorUI.SupportedLanguages`:
   ```csharp
   new LanguageOption(GameLanguage.Korean, "KO", "한국어", "Korean")
   ```
4. Modal `LanguageSelectModal` akan otomatis menampilkan opsi bahasa baru tersebut tanpa perlu mengedit prefab UI.

---

## Troubleshooting Umum

| Gejala / Masalah | Penyebab | Solusi |
| :--- | :--- | :--- |
| **Teks Bahasa Jepang muncul sebagai kotak-kotak (`□□□`) atau hilang** | Font kustom horor (seperti `ImpactLabelReversed`) tidak memiliki glyph Hiragana/Katakana/Kanji, dan komponen tidak memanggil `EnsureFontForLanguage`. | Pastikan teks memakai `LocalizedText`, atau panggil `LocalizationManager.EnsureFontForLanguage(txt)` setiap kali mengisi teks lewat script. |
| **Terjemahan tetap keluar Bahasa Inggris padahal sudah memilih Bahasa Indonesia** | Key tidak ditemukan di `id.json` (sehingga jatuh ke `_fallbackDictionary` yaitu `en.json`), atau file `id.json` memiliki kesalahan sintaks JSON sehingga gagal diparsing sebagian. | Cek Console Unity untuk warning `Failed to load JSON asset`, validasi format JSON `id.json`, dan pastikan nama key cocok (ingat lookup bersifat *case-insensitive*, tetapi spasi/tanda baca tetap berpengaruh). |
| **Teks prolog / subtitle NPC tidak ikut diterjemahkan otomatis saat scene mulai** | `AutoLocalizeScene()` sengaja mengecualikan GameObject yang namanya mengandung `printtext`, `cutscene`, `objectivemisi`, `monologuesubtitle`, `text_warga`, atau `text_player`. | Terjemahkan langsung dari script pemanggilnya dengan `LocalizationManager.Get(teks)` atau tambahkan komponen `LocalizedText` secara eksplisit jika memang teks statis. |
| **Perubahan teks di file JSON belum terlihat saat Play Mode sedang berjalan** | Kamus JSON hanya dimuat saat inisialisasi atau saat ganti bahasa. | Panggil `LocalizationManager.ReloadCurrentLanguage()` atau hentikan lalu mulai ulang Play Mode. |
| **Tombol pilih bahasa tidak muncul di panel Options scene baru** | Nama panel bukan `Options`, `Options02`, atau `Option`, atau di dalamnya tidak ada child bernama `Settings`. | Samakan struktur hierarki menjadi `Options/Settings` atau `Options02/Settings`, atau tambahkan komponen `LanguageSelectorUI` secara manual pada panel Settings Anda. |
| **Teks di modal `LanguageSelectModal` tertutup panel UI lain** | `LanguageSelectModal` terpasang di Canvas dengan *Sort Order* lebih rendah dari Canvas lain. | `OpenModal()` sudah memanggil `SetAsLastSibling()` pada Root Canvas. Pastikan Canvas tempat `Settings` berada memiliki *Sort Order* yang tepat (atau buat modal di Canvas paling atas). |
