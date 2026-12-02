# 04. Inventory, Item Pickup & Drag-to-Interact (Pintu & Objek Terkunci)

## 1. Ringkasan Fungsi

Fitur **Inventory, Item Pickup & Drag-to-Interact** mengatur seluruh siklus barang di dalam game — mulai dari mendaftarkan item di **`ItemsDatabase`**, mengambil item 3D di dunia (`Item`) dengan animasi melayang ke depan kamera sebelum masuk ke HUD Inventory, menggulir slot inventory dengan tombol `<` dan `>` (`InventoryScrollButtons`), hingga **menyeret (*drag & drop*) item dari slot HUD langsung ke objek terkunci (`InteractObject`) atau pintu otomatis terkunci (`AutomaticDoor`)**.

Sistem ini juga menangani **item dengan perilaku khusus berdasarkan ID** (seperti `ID 0` untuk *Eye Pills* dan `ID 6` untuk *Hand Lantern / Flashlight*) serta terintegrasi dengan **`GameControll.ShowTip(...)` → `UnifiedSubtitleUI`** untuk menampilkan pesan notifikasi (*"Kamu mengambil..."*, *"Kamu butuh..."*, *"Menggunakan..."*, *"Pintu rusak"*, *"Tidak ada listrik"*).

### Daftar Script & Prefab Terkait
| File | Lokasi | Peran Utama |
|---|---|---|
| `ItemsDatabase.cs` & `Database.cs` | `Assets/HorrorEyes/HE Project/Scripts/Items/` | Menyimpan master daftar seluruh item (`id`, `name`, `m_description`, `m_itemIcon`). |
| `Inventory.cs` | `Assets/HorrorEyes/HE Project/Scripts/Items/Inventory.cs` | Mengelola penambahan (`AddItem`), pengurangan (`RemoveItem`), penumpukan (*stacking*), pembuatan slot HUD, serta logika ID khusus (`0` & `6`). |
| `Item.cs` | `Assets/HorrorEyes/HE Project/Scripts/Items/Item.cs` | Dipasang pada objek 3D yang bisa dipungut pemain di scene. |
| `Slot.cs` | `Assets/HorrorEyes/HE Project/Scripts/Items/Slot.cs` | Menyimpan data slot UI (`m_itemID`, `m_itemCount`, referensi `m_icon` & `m_countText`). |
| `ItemDrag.cs` | `Assets/HorrorEyes/HE Project/Scripts/Items/Inventory/ItemDrag.cs` | Menangani drag ikon item dari slot HUD (PC mouse & Mobile touch) lalu memanggil `Interact.DropItemCheck(itemID)` saat dilepas. |
| `InventoryScrollButtons.cs` | `Assets/CUSTOM/Script/UI/InventoryScrollButtons.cs` | Helper UI untuk menggeser `ScrollRect` inventory ke kiri/kanan menggunakan tombol `<` dan `>` tanpa mengubah logika gameplay. |
| `Interact.cs` | `Assets/HorrorEyes/HE Project/Scripts/Interact/Interact.cs` | Pusat raycast klik/tap & drag-drop untuk `Item`, `InteractObject`, `Door`, `AutomaticDoor`, `PicturePaper`, dan `SecurityComputer`. |
| `InteractObject.cs` | `Assets/HorrorEyes/HE Project/Scripts/Interact/InteractObject.cs` | Objek interaktif umum berbasis `UnityEvent` (bisa langsung diklik atau mewajibkan drag item ID tertentu). |
| `AutomaticDoor.cs` & `DoorTrigger.cs` | `Assets/HorrorEyes/HE Project/Scripts/Interact/Doors/` | Pintu otomatis berbasis trigger & animasi legacy yang mendukung status terkunci (`m_locked` + `m_keyId`), macet/rusak (`m_jamned`), dan butuh listrik (`m_needPower`). |
| `Door.cs` | `Assets/HorrorEyes/HE Project/Scripts/Interact/Doors/Door.cs` | Pintu manual sederhana yang langsung buka/tutup ketika diklik/di-tap tanpa kunci. |
| `ItemSlot_HorrorHUD.prefab` | `Assets/CUSTOM/Prefabs/UI/ItemSlot_HorrorHUD.prefab` | Prefab slot HUD modern (`96x96` px) berisi komponen `Image`, `ItemDrag`, `Slot`, child `Icon`, dan child `Text`. |

---

## 2. Prasyarat di Scene

1. **Objek `GameControll` + `Inventory` + `ItemsDatabase` pada GameObject yang SAMA**
   - Di `Inventory.Awake()`, script memanggil `GetComponent<GameControll>()` dan `GetComponent<ItemsDatabase>()`. Artinya ketiga script ini **WAJIB berada di satu GameObject yang sama** (biasanya `GameControll`).
2. **Komponen `Interact` Aktif di Scene (Biasanya pada Player / Camera)**
   - Pastikan `rayDistance`, `interactLayers`, dan `interactTag` (misalnya `"Interact"` atau sesuai tag di scene Anda) sudah diatur.
   - Pastikan `m_examineTransform`, `m_paperScreenTransform`, dan `m_itemScreenTransform` sudah terpasang (child dari kamera pemain agar item melayang ke depan layar lalu masuk ke pojok HUD saat diambil).
3. **HUD Inventory dengan `ScrollRect`, `ItemSlot_HorrorHUD.prefab`, & Tombol `< >`**
   - Anda dapat menerapkan setup HUD modern secara otomatis lewat menu Editor:
     **`Horror Tools > UI > Terapkan Modern Horror HUD (Active Scene)`**
   - Pastikan `Inventory.m_slotPrefab` menunjuk ke `Assets/CUSTOM/Prefabs/UI/ItemSlot_HorrorHUD.prefab` dan `Inventory.m_slotsContent` menunjuk ke objek `Content` di dalam `ScrollRect`.
   - `GameControll.gameControllPanel` wajib terisi, karena `ItemDrag.Awake()` memindahkan parent slot ke `m_gameControll.gameControllPanel.transform` saat di-drag agar slot bisa keluar dari batas masking `ScrollRect`.
4. **Input & EventSystem**
   - Di PC (`m_mobileTouchInput = false`), `Interact.cs` membaca tombol `CrossPlatformInputManager.GetButtonDown("Interact")`.
   - Di Mobile (`m_mobileTouchInput = true`), `Interact.cs` membaca `Input.GetTouch(i)` dengan `TouchPhase.Began`.
   - Wajib ada `EventSystem` di scene agar `ItemDrag` (`IDragHandler`, `IEndDragHandler`) dan pengecekan `IsPointerOverGameObject()` bekerja.

---

## 3. Cara Menggunakan (Step-by-Step di Unity Editor)

### A. Mendaftarkan Item Baru di `ItemsDatabase`
1. Pilih GameObject `GameControll` di Hierarchy yang memiliki komponen **`ItemsDatabase`**.
2. Buka daftar **`Items`** di Inspector `ItemsDatabase`, lalu klik **`+`** untuk menambah entri `Database` baru.
3. Isi ke-4 field berikut:
   - **`Name`**: Nama item (atau key lokalisasi untuk `LocalizationManager.Get(...)`), contoh: `"Kunci Gudang"`.
   - **`M_description`**: Deskripsi item (opsional untuk dokumentasi/tooltip).
   - **`Id`**: Angka unik **bilangan bulat positif** (misal `7`, `8`, `9`).
     > **PERHATIAN ID KHUSUS (HARDCODED DI `Inventory.cs`):**
     > - **`id = 0` → Eye Pills**: Tidak membuat slot di bar Inventory! Langsung memanggil `m_gameControll.AddEyePills(1)` untuk menambah stok pil mata.
     > - **`id = 6` → Hand Lantern / Flashlight**: Selain masuk ke slot Inventory, saat pertama kali diambil otomatis mengaktifkan GameObject `Inventory.m_handLantern.SetActive(true)` di tangan pemain.
     > - **Hindari memakai `0` dan `6`** untuk item biasa, dan jangan pernah memakai `-1` (nilai `-1` berarti "tidak butuh item / slot kosong").
   - **`M_item Icon`**: Masukkan Sprite ikon PNG item yang akan tampil di `ItemSlot_HorrorHUD`.

### B. Membuat Objek 3D Item Pickup di Scene
1. Letakkan model 3D item di scene (misal `Pickup_KunciGudang`).
2. Atur **Tag** GameObject agar **sama persis** dengan `Interact.interactTag` (misal `Interact`).
3. Atur **Layer** GameObject agar **termasuk** dalam LayerMask `Interact.interactLayers`.
4. Tambahkan **Collider** (misal `BoxCollider`) agar terkena raycast.
5. Tambahkan script **`Item`**, lalu isi Inspector:
   - `Item ID`: Isi angka yang **sama persis** dengan `id` di `ItemsDatabase` (misal `7`).
   - `Item Count`: Jumlah yang diberikan saat diambil (biasanya `1`).
   - `Item Name`: Nama referensi item (misal `"Kunci Gudang"`).
   - `Pickup Sound`: Masukkan `AudioClip` suara mengambil barang (**wajib diisi**, karena `Interact.cs` memanggil `AudioSource.PlayClipAtPoint(pickupSound, ...)`).

### C. Menyiapkan Prefab `ItemSlot_HorrorHUD` & Tombol Scroll `< >`
1. **Struktur `ItemSlot_HorrorHUD.prefab`** (`Assets/CUSTOM/Prefabs/UI/ItemSlot_HorrorHUD.prefab`):
   ```text
   ItemSlot_HorrorHUD   [RectTransform 96x96, Image (Raycast Target = true), ItemDrag, Slot]
   ├── Icon             [Image (Preserve Aspect = true, Raycast Target = false, padding -22)]
   └── Text             [Text (pojok kanan bawah, Shadow, Raycast Target = false)]
   ```
   - Pada komponen `Slot` di prefab: `m_icon` → `Icon`, `m_countText` → `Text`, `m_itemID = -1`.
   - `ItemDrag` berada pada root `ItemSlot_HorrorHUD` bersama `Image` (`Raycast Target = true`) agar seluruh kotak slot mudah di-drag.
2. **Menghubungkan `InventoryScrollButtons` (`<` dan `>`):**
   - Pasang `InventoryScrollButtons` pada panel Inventory HUD.
   - Hubungkan `Scroll Rect`, `Left Button` (`<`), dan `Right Button` (`>`).
   - `Scroll Step Pixels` default **`106f`** (tepat untuk 1 slot `96px` + spacing `10px`).
   - Centang `Hide When Empty = true` agar tombol `<` dan `>` otomatis tersembunyi ketika pemain belum memiliki item apa pun.

### D. Memasang Objek Terkunci yang Dibuka dengan Drag Item (`InteractObject`)
1. Pilih objek 3D target (misal `Kotak_Sekring` atau `Gembok_Gerbang`).
2. Pastikan **Tag = `Interact.interactTag`**, **Layer ∈ `Interact.interactLayers`**, dan memiliki **Collider**.
3. Tambahkan komponen **`InteractObject`**:
   - **`M_item To Interact Id`**:
     - Isi **`-1`** jika objek boleh langsung diaktifkan cukup dengan klik/tap biasa (tanpa butuh item).
     - Isi **ID item** (misal `7`) jika objek **WAJIB dibuka dengan men-drag item ID 7** dari Inventory ke objek ini.
   - **`M_use One Time`**: Centang `true` jika objek hanya bisa digunakan sekali.
   - **`M_remove Item After Use`**: Centang `true` jika item habis/hilang 1 unit dari inventory setelah dipakai (`RemoveItem(id, 1)`).
   - **`Interact_Event`**: Tambahkan aksi yang terjadi saat berhasil (misal memanggil `AutomaticDoor.SetPower()`, memutar animasi, mengaktifkan objek baru, atau memicu event cerita).

### E. Memasang Pintu Otomatis Terkunci (`AutomaticDoor`) vs Pintu Manual (`Door`)
#### 1. Pintu Otomatis Terkunci (`AutomaticDoor`)
1. Siapkan GameObject pintu dengan komponen **`Animation`** (Legacy Animation, bukan Animator) berisi klip buka/tutup dua arah (`OpenA`, `OpenB`, `CloseA`, `CloseB`).
2. Atur **Tag = `Interact.interactTag`**, **Layer ∈ `Interact.interactLayers`**, dan pasang **Collider** pada objek ber-`AutomaticDoor` agar bisa menerima drag kunci.
3. Buat parent `TriggersParent` yang berisi 2 child Collider (`Is Trigger = true`) di sisi depan & belakang pintu, masing-masing diberi script **`DoorTrigger`**:
   - Sisi A: `triggerID = 0`, `m_automaticDoor` → pintu ini.
   - Sisi B: `triggerID = 1`, `m_automaticDoor` → pintu ini.
4. Pada Inspector **`AutomaticDoor`**:
   - Hubungkan `m_doorAnimation`, `m_triggerA`, `m_triggerB`, `m_triggersParent`, dan isi nama klip animasi serta klip audio.
   - Untuk pintu terkunci dengan kunci: centang **`m_locked = true`** dan isi **`m_keyId`** sesuai ID kunci di `ItemsDatabase`.
   - Untuk pintu rusak/macet permanen: centang **`m_jamned = true`**.
   - Untuk pintu/lift yang butuh listrik: centang **`m_needPower = true`** (nantinya dibuka dengan memanggil `AutomaticDoor.SetPower()` dari `InteractObject.Interact_Event` pada panel listrik).
   - *Catatan:* Saat kunci yang tepat di-drag ke pintu, `Interact.cs` otomatis menghapus 1 kunci dari inventory (`RemoveItem(m_keyId, 1)`), memanggil `Unlock()` (suara kunci + jeda `1` detik), lalu mengaktifkan `m_triggersParent` sehingga pintu terbuka otomatis saat pemain berjalan masuk.

#### 2. Pintu Manual Biasa (`Door`)
1. Pasang komponen **`Animation`** (Legacy) + **Collider** + script **`Door`** pada GameObject pintu.
2. Atur **Tag = `Interact.interactTag`** dan **Layer ∈ `Interact.interactLayers`**.
3. Isi `m_doorAnimation`, `m_openDoorAnimationName`, `m_closeDoorAnimationName`, `openSound`, dan `closeSound`.
4. Pemain cukup klik/tap pintu untuk membuka dan menutupnya bergantian.

---

## 4. Referensi Lengkap Variabel Inspector

### A. `ItemsDatabase.cs` & `Database.cs`
| Script | Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
|---|---|---|---|---|---|
| `ItemsDatabase` | `Items` | `List<Database>` | Empty | **Wajib** | Daftar seluruh definisi item dalam game. |
| `Database` | `name` | `string` | `""` | **Wajib** | Nama item (atau key `LocalizationManager`) untuk notifikasi `ShowTip`. Contoh: `"Kunci Gudang"`. |
| `Database` | `m_description` | `string` (`[TextArea]`) | `""` | Opsional | Deskripsi item. |
| `Database` | `id` | `int` | `0` | **Wajib** | ID unik item. `0` = Eye Pills (khusus), `6` = Hand Lantern (khusus). Gunakan `1..5, 7+` untuk item lain. |
| `Database` | `m_itemIcon` | `Sprite` | `null` | **Wajib** | Sprite ikon yang ditampilkan pada `Slot.m_icon` di HUD Inventory. |

### B. `Inventory.cs`
| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
|---|---|---|---|---|
| `m_slotsContent` | `Transform` | `null` | **Wajib** | Transform `Content` di dalam `ScrollRect` tempat prefab slot di-instantiate. |
| `m_slotPrefab` | `GameObject` | `null` | **Wajib** | Prefab slot HUD (`Assets/CUSTOM/Prefabs/UI/ItemSlot_HorrorHUD.prefab`). |
| `m_slots` | `List<Slot>` | Empty | Runtime | Daftar slot yang sedang aktif di inventory (terisi otomatis saat `AddItem`). |
| `m_emptySprite` | `Sprite` | `null` | Opsional | Sprite cadangan jika slot memiliki `m_itemID == -1`. |
| `m_handLantern` | `GameObject` | `null` | Wajib jika pakai ID `6` | Objek lentera/senter di tangan pemain yang otomatis `SetActive(true)` ketika item dengan `id == 6` diambil. |

### C. `Item.cs`, `Slot.cs`, & `ItemDrag.cs`
| Script | Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
|---|---|---|---|---|---|
| `Item` | `itemID` | `int` | `0` | **Wajib** | ID item sesuai `ItemsDatabase.Items[i].id`. |
| `Item` | `itemCount` | `int` | `0` | **Wajib (≥ 1)** | Jumlah item yang ditambahkan ke inventory saat diambil. Contoh: `1`. |
| `Item` | `itemName` | `string` | `""` | Opsional | Label nama item untuk kemudahan identifikasi di Inspector. |
| `Item` | `pickupSound` | `AudioClip` | `null` | **Wajib** | Suara saat item diklik/diambil (`AudioSource.PlayClipAtPoint`). |
| `Slot` | `m_icon` | `Image` | `null` | **Wajib** | Referensi `Image` child `Icon` pada prefab slot. |
| `Slot` | `m_countText` | `Text` | `null` | **Wajib** | Referensi `Text` child `Text` penampil jumlah item. |
| `Slot` | `m_itemID` | `int` | `-1` | Runtime | ID item yang disimpan slot ini (`-1` = kosong). |
| `Slot` | `m_itemCount` | `int` | `0` | Runtime | Jumlah tumpukan (*stack*) item di slot ini. |
| `ItemDrag` | `m_newParent` | `Transform` | `null` *(auto-set)* | Otomatis di `Awake()` | Parent sementara saat ikon di-drag; otomatis diisi `m_gameControll.gameControllPanel.transform`. |

### D. `InventoryScrollButtons.cs`
| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
|---|---|---|---|---|
| `scrollRect` | `ScrollRect` | `null` *(auto-find)* | Wajib | Referensi `ScrollRect` Inventory. Jika kosong, otomatis dicari via `GetComponentInChildren<ScrollRect>(true)`. |
| `leftButton` | `Button` | `null` | Wajib | Tombol panah kiri (`<`) untuk memanggil `ScrollLeft()`. |
| `rightButton` | `Button` | `null` | Wajib | Tombol panah kanan (`>`) untuk memanggil `ScrollRight()`. |
| `scrollStepPixels` | `float` | `106f` | Opsional | Jarak geser dalam piksel per klik tombol panah (default `106f` = lebar slot `96px` + spacing `10px`). |
| `hideWhenEmpty` | `bool` | `true` | Opsional | Jika `true`, tombol `<` dan `>` otomatis disembunyikan saat `scrollRect.content.childCount == 0`. |

### E. `Interact.cs`
| Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
|---|---|---|---|---|
| `rayDistance` | `float` | `0` | **Wajib** | Jarak maksimum raycast interaksi & drop item (meter). Contoh: `3.5f` atau `4f`. |
| `interactLayers` | `LayerMask` | `Nothing` | **Wajib** | Layer objek yang boleh terkena raycast interaksi (hindari mengabaikan layer item/pintu). |
| `interactTag` | `string` | `""` | **Wajib** | Tag eksak yang harus dimiliki semua objek `Item`, `InteractObject`, `Door`, `AutomaticDoor`, `PicturePaper`, dan `SecurityComputer`. Contoh: `"Interact"`. |
| `m_examineTransform` | `Transform` | `null` | **Wajib** | Posisi tujuan di depan kamera tempat item/kertas melayang untuk dilihat pemain saat diambil. |
| `m_paperScreenTransform` | `Transform` | `null` | Wajib (jika ada Paper) | Posisi tujuan animasi akhir `PicturePaper` sebelum dihancurkan dan masuk koleksi kertas. |
| `m_itemScreenTransform` | `Transform` | `null` | **Wajib** | Posisi tujuan animasi akhir `Item` (biasanya mengarah ke pojok kiri atas HUD Inventory) sebelum masuk `Inventory.AddItem()`. |
| `m_moveSpeed` | `float` | `0` | **Wajib** | Kecepatan `Slerp` animasi melayang item/kertas (contoh: `6f`–`10f`). |
| `m_paperShowTime` | `float` | `0` | Opsional | Durasi tunggu tampilan kertas (detik) jika memakai `WaitForPaperShow()`. |
| `m_itemShowTime` | `float` | `0` | **Wajib** | Durasi item ditampilkan di depan kamera (`m_examineTransform`) sebelum melayang ke inventory (contoh: `1.2f` detik). |

### F. `InteractObject.cs`, `AutomaticDoor.cs`, `DoorTrigger.cs`, & `Door.cs`
| Script | Nama Variabel | Tipe | Default | Wajib/Opsional | Fungsi & Contoh Isi |
|---|---|---|---|---|---|
| `InteractObject` | `Interact_Event` | `UnityEvent` | Empty | **Wajib** | Aksi yang dijalankan saat interaksi berhasil. |
| `InteractObject` | `m_itemToInteractId` | `int` | `-1` | Wajib | `-1` = klik langsung tanpa item; `≥ 0` = wajib drag item dengan ID ini dari Inventory. |
| `InteractObject` | `m_useOneTime` | `bool` | `false` | Opsional | Jika `true`, event hanya bisa dipicu 1 kali (`m_used = true`). |
| `InteractObject` | `m_removeItemAfterUse` | `bool` | `false` | Opsional | Jika `true`, item yang digunakan otomatis dikurangi `1` dari Inventory (`RemoveItem`). |
| `AutomaticDoor` | `m_doorAnimation` | `Animation` | `null` | **Wajib** | Komponen `Animation` (legacy) pintu. |
| `AutomaticDoor` | `m_triggerA` / `m_triggerB` | `DoorTrigger` | `null` | **Wajib** | Referensi trigger sisi A (`triggerID = 0`) dan sisi B (`triggerID = 1`). |
| `AutomaticDoor` | `m_triggersParent` | `GameObject` | `null` | **Wajib** | Parent yang membungkus kedua trigger; otomatis `SetActive(false)` di `Awake()` bila pintu terkunci/rusak/tanpa listrik. |
| `AutomaticDoor` | `m_open_A_Name`, `m_open_B_Name`, `m_close_A_Name`, `m_close_B_Name` | `string` | `""` | **Wajib** | Nama persis klip animasi legacy untuk buka/tutup dari sisi A dan B. |
| `AutomaticDoor` | `m_locked` | `bool` | `false` | Opsional | Centang `true` jika pintu terkunci dan butuh drag item `m_keyId`. |
| `AutomaticDoor` | `m_jamned` | `bool` | `false` | Opsional | Centang `true` jika pintu macet/rusak (menampilkan `ShowTip(-1, 1)`). |
| `AutomaticDoor` | `m_needPower` | `bool` | `false` | Opsional | Centang `true` jika pintu butuh listrik (menampilkan `ShowTip(-1, 5)`; dibuka via `SetPower()`). |
| `AutomaticDoor` | `m_keyId` | `int` | `0` | Wajib jika `m_locked` | ID kunci di `ItemsDatabase` yang membuka pintu ini. |
| `AutomaticDoor` | `m_openSound`, `m_closeSound`, `m_unlockSound` | `AudioClip` | `null` | Wajib (`open/close`), Opsional (`unlock`) | Suara buka, tutup, dan buka kunci pintu. |
| `DoorTrigger` | `triggerID` | `int` | `0` | **Wajib** | `0` untuk sisi A (`m_open_A_Name`), `1` untuk sisi B (`m_open_B_Name`). |
| `DoorTrigger` | `m_automaticDoor` | `AutomaticDoor` | `null` | **Wajib** | Referensi ke `AutomaticDoor` induk. |
| `Door` | `m_doorAnimation` | `Animation` | `null` | **Wajib** | Komponen `Animation` (legacy) untuk pintu manual. |
| `Door` | `m_openDoorAnimationName`, `m_closeDoorAnimationName` | `string` | `""` | **Wajib** | Nama klip animasi buka & tutup pintu manual. |
| `Door` | `openSound`, `closeSound`, `unlockSound` | `AudioClip` | `null` | Wajib (`open/close`), Opsional (`unlock`) | Klip audio pintu manual. |

### Ringkasan Kode Notifikasi `GameControll.ShowTip(itemId, type)` (Tampil di `UnifiedSubtitleUI`)
| `type` | Kapan Dipicu | Pesan yang Ditampilkan |
|---|---|---|
| `0` | Klik/drag item salah ke `InteractObject` atau `AutomaticDoor` terkunci | `TIP_YOU_NEED` + nama item sesuai `itemId` |
| `1` | Klik `AutomaticDoor` dengan `m_jamned = true` | `TIP_DOOR_DAMAGED` |
| `4` | Item dipakai dan dihapus lewat `Inventory.RemoveItem()` | `TIP_USE` + nama item sesuai `itemId` |
| `5` | Klik `AutomaticDoor` dengan `m_needPower = true` | `TIP_NO_POWER` |
| `6` | Item selesai melayang di `m_examineTransform` saat dipungut | `TIP_PICKED_UP` + nama item sesuai `itemId` |

---

## 5. Contoh Kasus & Pengisian Nyata

### Kasus: Memungut Sekring Listrik (ID `7`) lalu Men-drag ke Kotak Sekring untuk Menyalakan Pintu Lift

1. **Daftarkan di `ItemsDatabase` (pada `GameControll`):**
   - `Name`: `Sekring Listrik` | `Id`: `7` | `M_item Icon`: `Icon_Fuse`
2. **Buat Item Pickup 3D (`Pickup_Sekring`):**
   - Tag: `Interact` | Layer: `Interactable` (termasuk di `Interact.interactLayers`) | `BoxCollider`
   - `Item`: `itemID = 7`, `itemCount = 1`, `itemName = "Sekring Listrik"`, `pickupSound = SFX_PickupMetal`
3. **Buat Panel Sekring (`Panel_Sekring_Lift`):**
   - Tag: `Interact` | Layer: `Interactable` | `BoxCollider`
   - `InteractObject`:
     - `m_itemToInteractId = 7`
     - `m_useOneTime = true`
     - `m_removeItemAfterUse = true`
     - `Interact_Event`: Drag objek `Pintu_Lift` → pilih **`AutomaticDoor.SetPower()`**
4. **Atur Pintu Lift (`Pintu_Lift`):**
   - `AutomaticDoor`: `m_locked = false`, `m_jamned = false`, **`m_needPower = true`**, `m_triggersParent` terhubung.

**Alur Bermain:**
- Jika pemain klik `Pintu_Lift` sebelum listrik menyala → muncul subtitle putih di `UnifiedSubtitleUI`: *"Tidak ada listrik."* (`ShowTip(-1, 5)`).
- Jika pemain klik `Panel_Sekring_Lift` tanpa men-drag sekring → muncul subtitle: *"Kamu butuh Sekring Listrik."* (`ShowTip(7, 0)`).
- Pemain mengambil `Pickup_Sekring` → objek melayang ke depan kamera (`ShowTip(7, 6)`), lalu melayang ke HUD Inventory dan muncul slot `ItemSlot_HorrorHUD` berisi ikon `Icon_Fuse` berangka `1`.
- Pemain men-drag slot `Sekring Listrik` ke `Panel_Sekring_Lift` → `ShowTip(7, 4)` (*"Menggunakan Sekring Listrik"*), slot hilang dari Inventory, `AutomaticDoor.SetPower()` aktif, dan `Pintu_Lift` kini terbuka otomatis ketika pemain mendekat!

---

## 6. Troubleshooting Umum

| Gejala / Masalah | Penyebab | Solusi |
|---|---|---|
| Item 3D diklik/di-tap tapi tidak mau terambil. | 1. Tag item tidak sama persis dengan `Interact.interactTag`.<br>2. Layer item tidak dicentang pada `Interact.interactLayers`.<br>3. Item belum punya Collider atau jarak > `Interact.rayDistance`.<br>4. `m_takeItem` / `m_readPaper` masih `true` (sedang mengambil item lain). | Pastikan Tag, Layer, Collider, dan `rayDistance` sesuai konfigurasi di `Interact.cs`. |
| Item diambil tapi menimbulkan `NullReferenceException` dan macet di depan kamera. | 1. `Item.pickupSound` kosong (`null`).<br>2. `Interact.m_examineTransform` atau `m_itemScreenTransform` kosong (`null`), atau `m_moveSpeed == 0`.<br>3. `Item.itemID` belum terdaftar di `ItemsDatabase`. | Pastikan `pickupSound`, `m_examineTransform`, `m_itemScreenTransform`, dan `m_moveSpeed` (> 0) terisi, serta `itemID` ada di `ItemsDatabase`. |
| Item dengan `ID = 0` tidak muncul di slot bar Inventory. | Memang perilaku bawaan `Inventory.AddItem`: `ID 0` adalah **Eye Pills** yang langsung memanggil `m_gameControll.AddEyePills(1)` tanpa membuat slot. | Gunakan ID selain `0` (dan selain `6` jika bukan Hand Lantern) untuk item inventory biasa. |
| Item tidak bisa di-drag atau terpotong saat keluar dari kotak Inventory. | 1. Root prefab slot tidak punya `Image` dengan `Raycast Target = true`.<br>2. `GameControll.gameControllPanel` kosong sehingga `ItemDrag.m_newParent` `null`.<br>3. Tidak ada `EventSystem` di scene. | Gunakan prefab resmi `Assets/CUSTOM/Prefabs/UI/ItemSlot_HorrorHUD.prefab`, pastikan `GameControll.gameControllPanel` terisi, dan pastikan `EventSystem` aktif. |
| Drag item ke `InteractObject` / `AutomaticDoor` tidak terjadi apa-apa saat dilepas. | 1. Pemain berdiri lebih jauh dari `Interact.rayDistance`.<br>2. Objek target tidak punya Tag `Interact.interactTag` atau Layer-nya tidak masuk `Interact.interactLayers`.<br>3. `m_itemToInteractId` / `m_keyId` tidak sama dengan `Slot.m_itemID`. | Samakan ID item dengan `m_itemToInteractId` / `m_keyId`, cek Tag & Layer objek target, dan uji dari jarak ≤ `rayDistance`. |
| Tombol scroll `<` dan `>` tetap muncul walau inventory kosong, atau tidak bisa menggeser slot. | 1. `hideWhenEmpty` tidak dicentang.<br>2. `ScrollRect.content` belum memakai `HorizontalLayoutGroup` + `ContentSizeFitter (Horizontal Fit = Preferred Size)` sehingga lebar `content` tidak melebihi `viewport`. | Centang `hideWhenEmpty = true` dan pastikan `Content` memiliki `HorizontalLayoutGroup` + `ContentSizeFitter` (atau jalankan `Horror Tools > UI > Terapkan Modern Horror HUD (Active Scene)`). |
