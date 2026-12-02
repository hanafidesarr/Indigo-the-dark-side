# 06 — Event Start/Stop Trigger & Sistem Trigger Event

## 1. Judul & Ringkasan Fungsi

Dokumen ini mencakup empat script pemicu event (*trigger & collision event*) yang digunakan untuk mengendalikan suasana horor, memunculkan/menyembunyikan objek, memutar audio/teks/fade, memanggil musuh akibat suara benda jatuh, serta menghubungkan interaksi dengan `UnityEvent`:

### Daftar Script Terkait
1. **`EventStartStopTrigger.cs`** — `Assets/CUSTOM/Script/Trigger/EventStartStopTrigger.cs`
   - Sistem event berpasangan **Start Trigger → Stop Trigger** (atau berhenti otomatis berdasarkan `eventDuration`) yang mengontrol aktivasi daftar `GameObject`, audio, teks typing (`LocalizationManager`), dan fade layar tanpa mengunci kontrol player.
2. **`TriggerEvents.cs`** — `Assets/HorrorEyes/HE Project/Scripts/Interact/TriggerEvents.cs`
   - Pemicu area *one-shot* (sekali pakai) berbasis `OnTriggerEnter` yang menjalankan `UnityEvent` (`interactEvent`) saat player masuk, dilengkapi dukungan `LoadState()` (`OnSaveEvent`).
3. **`CollideEvent.cs`** — `Assets/HorrorEyes/HE Project/Scripts/Interact/CollideEvent.cs`
   - Pemicu tumbukan fisik (`OnCollisionEnter`) untuk benda jatuh/terlempar: jika kecepatan tumbukan relatif `> 2`, memutar suara benturan dan memanggil seluruh musuh ke posisi benda lewat `EnemyCall`.
4. **`InteractCallEvent.cs`** — `Assets/HorrorEyes/HE Project/Scripts/Interact/InteractCallEvent.cs`
   - Komponen perantara (*relay*) sederhana yang menampung `UnityEvent interactEvent` dan mengeksekusinya saat method publik `InteractCall()` dipanggil oleh script, tombol UI, Animation Event, atau `UnityEvent` lain.

---

## 2. Prasyarat di Scene

### Untuk `EventStartStopTrigger`
- **Player**: Transform Player harus tersedia dan di-assign langsung ke field `player` *(script ini mengecek posisi `player.position` di dalam `Collider.bounds` pada `Update()`, bukan memakai `OnTriggerEnter` maupun Tag)*.
- **Dua Collider Trigger**:
  - `startTrigger` (Collider dengan **`Is Trigger = true`**).
  - `stopTrigger` (opsional jika memakai `eventDuration > 0`; jika digunakan, wajib **`Is Trigger = true`**).
- **UI & Audio** *(opsional sesuai kebutuhan)*: `AudioSource`, UI `Text`, dan `CanvasGroup` fade. Jika berada di dalam root bernama `"CANVAS GLOBAL"`, hierarki akan otomatis diaktifkan saat event berjalan dan dimatikan saat selesai.

### Untuk `TriggerEvents`
- GameObject trigger memiliki `Collider` dengan **`Is Trigger = true`**.
- Player memiliki Tag **`Player`** dan komponen `Collider` + `CharacterController` / `Rigidbody`.

### Untuk `CollideEvent`
- GameObject benda jatuh **WAJIB** memiliki:
  1. Komponen **`Collider`** dengan **`Is Trigger = false`**.
  2. Komponen **`Rigidbody`** (agar bisa jatuh/bertumbukan dengan `relativeVelocity.magnitude > 2`).
  3. Komponen **`EnemyCall`** pada GameObject yang sama *(wajib! Jika tidak ada akan menyebabkan `NullReferenceException`)*.
- Musuh di scene harus memiliki Tag **`Enemy`** dan komponen **`Enemy`** (dicari oleh `EnemyCall.Awake()`).

### Untuk `InteractCallEvent`
- Pemanggil eksternal (misalnya `InteractObject.Interact_Event`, `TriggerEvents.interactEvent`, UI `Button.onClick`, Animation Event, atau script custom) yang memanggil method `InteractCall()`.
  > **Catatan Audit**: Script `Interact.cs` secara bawaan hanya memanggil `InteractObject.Interact()`, bukan `InteractCallEvent.InteractCall()`. Oleh karena itu, bila ingin dipicu oleh klik/tap interaksi player, pasangkan bersama `InteractObject` lalu panggil `InteractCallEvent.InteractCall()` di `Interact_Event`.

---

## 3. Cara Menggunakan (Step-by-Step di Unity Editor)

### A. Memasang `EventStartStopTrigger`
1. Buat GameObject induk (misalnya `Event_KoridorMencekam`) dan tambahkan komponen **`EventStartStopTrigger`**.
2. Buat 2 child GameObject: `Trigger_Start` dan `Trigger_Stop`, masing-masing tambahkan `BoxCollider` dan **centang `Is Trigger = true`**.
3. Posisikan `Trigger_Start` di pintu masuk area event, dan `Trigger_Stop` di pintu keluar area event.
4. Pada Inspector `EventStartStopTrigger`:
   - Drag `Trigger_Start` ke `startTrigger` dan `Trigger_Stop` ke `stopTrigger`.
   - Drag objek Player ke `player`.
   - Masukkan objek-objek horor (lampu berkedip, penampakan, partikel kabut, dll.) ke list `objects` *(semua objek ini akan otomatis dinonaktifkan saat `Start()`, lalu aktif saat event mulai, dan nonaktif lagi saat event berhenti)*.
   - Isi konfigurasi `AUDIO`, `TEXT`, dan `FADE` sesuai kebutuhan.

### B. Memasang `TriggerEvents`
1. Buat GameObject baru (misalnya `Trigger_KunciPintuBelakang`), tambahkan `BoxCollider` dengan **`Is Trigger = true`**.
2. Tambahkan komponen **`TriggerEvents`**.
3. Pada panel **`Interact Event ()`**, klik `+`, drag target GameObject, lalu pilih fungsi yang ingin dijalankan (misal `AudioSource.Play`, `GameObject.SetActive`, `Animator.SetTrigger`, atau `InteractCallEvent.InteractCall`).

### C. Memasang `CollideEvent` (Benda Jatuh Pemanggil Musuh)
1. Pilih objek fisik (misalnya `Kaleng_Logam`, `Vas_Bunga`, atau `Piring`).
2. Pastikan objek memiliki `Collider` (`Is Trigger = false`) dan `Rigidbody` (`Use Gravity = true`).
3. Tambahkan komponen **`EnemyCall`** pada objek tersebut.
4. Tambahkan komponen **`CollideEvent`** pada objek yang sama.
5. Masukkan `AudioClip` suara benda jatuh ke field `collideSound`.

### D. Memasang `InteractCallEvent`
1. Tambahkan komponen **`InteractCallEvent`** pada GameObject pengelola event (misalnya `Relay_EventGenerator`).
2. Isi daftar aksi pada `interactEvent` di Inspector.
3. Dari pemicu (misalnya `InteractObject.Interact_Event` atau `TriggerEvents.interactEvent`), tambahkan listener dan pilih **`InteractCallEvent → InteractCall()`**.

---

## 4. Referensi Lengkap Variabel Inspector

### A. `EventStartStopTrigger`

#### Header: `EVENT TRIGGERS`, `PLAYER`, `EVENT SETTINGS`
| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :--- | :--- |
| `startTrigger` | `Collider` | `null` | Wajib | Collider dengan `isTrigger = true`. Saat `player.position` masuk ke `bounds` collider ini, `StartEvent()` dipanggil. |
| `stopTrigger` | `Collider` | `null` | Opsional *(Wajib jika `eventDuration = 0`)* | Collider dengan `isTrigger = true`. Saat `eventRunning = true` dan `player.position` masuk ke `bounds` ini, `StopEvent()` dipanggil. |
| `player` | `Transform` | `null` | Wajib | Transform player yang posisinya diperiksa setiap frame di `Update()`. Contoh: `Player`. |
| `triggerOnce` | `bool` | `true` | Opsional | Jika `true`, event hanya bisa dimulai 1 kali. Jika `false`, event dapat diulang setiap kali player menyentuh `startTrigger` kembali setelah berhenti. |
| `eventDuration` | `float` | `0f` | Opsional | Durasi otomatis (detik) sebelum `StopEvent()` dipanggil otomatis. Nilai `0` berarti event terus berjalan hingga `stopTrigger` disentuh. Contoh: `10f`. |

#### Header: `AUDIO`
| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :--- | :--- |
| `eventAudioSource` | `AudioSource` | `null` | Opsional | AudioSource untuk memutar suara event. Otomatis diset `playOnAwake = false` dan `Stop()` di `Start()`. |
| `eventAudioClip` | `AudioClip` | `null` | Opsional | Klip audio yang dimainkan saat `StartEvent()`. Contoh: `SFX_HeartbeatLoop`. |
| `audioVolume` | `float` (`Range 0–1`) | `1f` | Opsional | Volume pemutaran `eventAudioClip`. Contoh: `0.75`. |
| `loopAudio` | `bool` | `true` | Opsional | Jika `true`, audio diputar berulang terus selama event berlangsung. |
| `stopAudioOnStop` | `bool` | `true` | Opsional | Jika `true`, `eventAudioSource.Stop()` dipanggil saat `StopEvent()`. |

#### Header: `TEXT`
| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :--- | :--- |
| `eventText` | `UnityEngine.UI.Text` | `null` | Opsional | Komponen UI `Text` untuk menampilkan `startMessage` dan `stopMessage`. |
| `startMessage` | `string` (`TextArea(2,5)`) | `""` | Opsional | Pesan yang muncul saat `StartEvent()` (mendukung `LocalizationManager.Get`). Contoh: `"Suara apa itu dari belakang?"`. |
| `stopMessage` | `string` (`TextArea(2,5)`) | `""` | Opsional | Pesan opsional yang langsung muncul (tanpa typing) saat `StopEvent()`. Kosongkan jika ingin teks langsung hilang. |
| `useTyping` | `bool` | `true` | Opsional | Jika `true`, `startMessage` muncul karakter demi karakter; jika `false`, tampil langsung. |
| `typingSpeed` | `float` | `0.05f` | Opsional | Jeda (detik) per karakter saat efek typing berjalan. Contoh: `0.04`. |
| `textDuration` | `float` | `0f` | Opsional | Lama (detik) `startMessage` tetap tampil setelah selesai diketik. Nilai `0` berarti teks bertahan sampai `StopEvent()`. |

#### Header: `FADE`
| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :--- | :--- |
| `fadeCanvasGroup` | `CanvasGroup` | `null` | Opsional | `CanvasGroup` overlay untuk efek fade/vignette selama event. |
| `useFade` | `bool` | `false` | Opsional | Jika `true`, menjalankan Fade In (`alpha 0 → 1`) saat `StartEvent()`. |
| `fadeInDuration` | `float` | `1f` | Opsional | Durasi (detik) Fade In saat event dimulai. |
| `fadeOutOnStop` | `bool` | `true` | Opsional | Jika `true`, menjalankan Fade Out (`alpha saat ini → 0`) saat `StopEvent()`. |
| `fadeOutDuration` | `float` | `1f` | Opsional | Durasi (detik) Fade Out saat event dihentikan. |

#### Header: `OBJECT CONTROL`
| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :--- | :--- |
| `objects` | `List<GameObject>` | `[]` | Opsional | Daftar GameObject yang otomatis **OFF** di `Start()`, menjadi **ON** saat `StartEvent()`, dan kembali **OFF** saat `StopEvent()`. |

---

### B. `TriggerEvents`
| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :--- | :--- |
| `interactEvent` | `UnityEvent` | Kosong | Wajib | Daftar aksi yang dipanggil satu kali saat objek bertag `"Player"` memasuki trigger. Contoh: nyalakan lampu & putar SFX pintu terbanting. |
| `activated` | `bool` (`[HideInInspector]`) | `false` | Internal | Menandakan trigger sudah pernah aktif (tersembunyi di Inspector, bisa dibaca/diatur script save-load). |
| `OnSaveEvent` | `UnityEvent` (`[HideInInspector]`) | Kosong | Internal | Event yang dipanggil oleh `LoadState()` bila `activated == true`. |

---

### C. `CollideEvent`
| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :--- | :--- |
| `collideSound` | `AudioClip` | `null` | Wajib | Klip suara benturan yang diputar lewat `AudioSource.PlayClipAtPoint` saat `collision.relativeVelocity.magnitude > 2`. Contoh: `SFX_KalengJatuh`. |

---

### D. `InteractCallEvent`
| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
| :--- | :--- | :--- | :--- | :--- |
| `interactEvent` | `UnityEvent` | Kosong | Wajib | Daftar aksi yang dieksekusi saat method `InteractCall()` dipanggil. Contoh: memicu efek listrik padam & membuka pintu rahasia. |

---

## 5. Contoh Kasus & Contoh Pengisian Nyata

### Kasus 1: Event Hantu Mengikuti di Koridor (Mulai di Pintu Masuk, Berhenti di Ujung Koridor)
**Menggunakan `EventStartStopTrigger` (`Event_KoridorBerdarah`)**:
- `startTrigger`: `Trigger_MasukKoridor` (`BoxCollider`, `Is Trigger = true`)
- `stopTrigger`: `Trigger_KeluarKoridor` (`BoxCollider`, `Is Trigger = true`)
- `player`: `Player`
- `triggerOnce`: `true`
- `eventDuration`: `0` *(berhenti hanya saat player mencapai ujung koridor)*
- `eventAudioSource`: `Audio_KoridorEvent`
- `eventAudioClip`: `SFX_LangkahCepatLoop`, `audioVolume`: `0.85`, `loopAudio`: `true`, `stopAudioOnStop`: `true`
- `eventText`: `CANVAS GLOBAL/EventSubtitleText`
- `startMessage`: `"Cepat! Ada sesuatu mengejar di belakang!"`
- `stopMessage`: `""` *(langsung hilang saat keluar koridor)*
- `useTyping`: `true`, `typingSpeed`: `0.04`, `textDuration`: `3.5`
- `useFade`: `false`
- `objects`: `[LampuKoridor_Kedip, Bayangan_Belakang, Partikel_KabutGelap]`

### Kasus 2: Jebakan Pintu Terbanting Otomatis Sekali Pakai
**Menggunakan `TriggerEvents` (`Trigger_PintuBanting`)**:
- `BoxCollider`: `Is Trigger = true`
- `interactEvent`:
  1. `Pintu_RuangTamu` → `Animator.SetTrigger("Slam")`
  2. `Audio_PintuBanting` → `AudioSource.Play()`
  3. `Collider_BlokirPintu` → `GameObject.SetActive(true)`

### Kasus 3: Botol Kaca di Lantai yang Mengundang Musuh Jika Tertendang/Jatuh
**Menggunakan `CollideEvent` (`Prop_BotolKaca`)**:
- `MeshCollider` (`Convex = true`, `Is Trigger = false`) + `Rigidbody` (`Mass = 0.5`, `Use Gravity = true`)
- `EnemyCall` *(terpasang pada objek yang sama)*
- `CollideEvent`:
  - `collideSound`: `SFX_BotolPecah`

### Kasus 4: Menggabungkan Banyak Aksi pada Satu Objek Interaksi
**Menggunakan `InteractObject` + `InteractCallEvent` (`Saklar_Utama`)**:
- Pada `Saklar_Utama` pasang `InteractObject` (`m_itemToInteractId = -1`, `m_useOneTime = true`) dan `InteractCallEvent`.
- Di `InteractObject.Interact_Event`: panggil `Saklar_Utama → InteractCallEvent.InteractCall()`.
- Di `InteractCallEvent.interactEvent`:
  1. `Lampu_Gedung` → `GameObject.SetActive(true)`
  2. `Audio_SaklarListrik` → `AudioSource.Play()`
  3. `PintuOtomatis_Basement` → `AutomaticDoor.PowerOn()` *(atau fungsi terkait)*

---

## 6. Troubleshooting Umum

| Masalah | Penyebab Umum | Solusi |
| :--- | :--- | :--- |
| **`EventStartStopTrigger` tidak aktif saat player masuk collider** | 1. Field `player` belum di-assign.<br>2. `startTrigger.isTrigger` masih `false`.<br>3. Titik pivot `player.position` (sering di kaki) belum masuk ke dalam kotak `bounds` collider (misal collider terlalu melayang). | Assign Transform `player`, centang `Is Trigger = true`, dan pastikan box collider menyentuh lantai agar `player.position` berada di dalam `bounds`. |
| **`EventStartStopTrigger` menyala duluan atau objek yang dikontrol hilang saat start** | Di `Start()`, script memang memaksa `SetObjectsActive(false)` untuk semua isi `objects`. | Jangan masukkan objek permanen (seperti tembok atau player) ke dalam list `objects`. Hanya masukkan objek khusus event yang memang seharusnya OFF di awal. |
| **Saat `stopMessage` diisi di `EventStartStopTrigger`, pesan berhenti tidak kunjung hilang (atau hilang seketika jika `fadeOutOnStop = true`)** | `stopMessage` ditampilkan langsung tanpa timer auto-hide; namun jika `fadeOutOnStop = true` dan `fadeCanvasGroup != null`, selesai Fade Out akan memanggil `HideCanvasHierarchyIfFinished()` yang mengosongkan `eventText`. | Jika ingin `stopMessage` hilang otomatis setelah fade, gunakan `fadeCanvasGroup` + `fadeOutOnStop = true`; jika tidak memakai fade, kosongkan `stopMessage` atau tutup via script lain. |
| **`NullReferenceException` pada `CollideEvent.OnCollisionEnter`** | Komponen `EnemyCall` belum dipasang di GameObject yang sama, atau ada objek bertag `"Enemy"` yang tidak memiliki komponen `Enemy`. | Pasang komponen `EnemyCall` di GameObject tersebut dan pastikan semua objek bertag `"Enemy"` memiliki script `Enemy`. |
| **`CollideEvent` tidak berbunyi saat disentuh pelan** | Ambang batas di kode adalah `collision.relativeVelocity.magnitude > 2`. | Dorong/jatuhkan objek dari ketinggian cukup atau beri impuls fisik agar kecepatan relatif benturan melebihi `2`. |
| **`InteractCallEvent` tidak terpanggil saat player klik/tap objek** | `Interact.cs` hanya men-dispatch `InteractObject`, `Item`, `PicturePaper`, `Door`, `AutomaticDoor`, dan `SecurityComputer`. | Pasang `InteractObject` (dengan Tag & Layer sesuai pengaturan `Interact.cs`), lalu arahkan `Interact_Event` ke `InteractCallEvent.InteractCall()`. |
