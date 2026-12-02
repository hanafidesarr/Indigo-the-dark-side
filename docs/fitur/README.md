# Dokumentasi Fitur Reusable — Nightmare Side Nusantara

Kumpulan panduan teknis lengkap dalam **Bahasa Indonesia** untuk seluruh fitur *reusable* (dapat dipasang ulang di berbagai scene/level) pada project **Nightmare Side Nusantara**.

Setiap dokumen disusun langsung berdasarkan hasil audit *source code* asli (`.cs`), mencakup:
- Ringkasan fungsi & daftar script terkait
- Prasyarat di Scene
- Langkah setup *step-by-step* di Unity Editor
- Tabel referensi lengkap seluruh variabel Inspector (nama, tipe, default, wajib/opsional, fungsi, & contoh isi)
- Contoh kasus & pengisian nyata siap pakai
- Troubleshooting umum

---

## Kategori A — UI, Dialog, & Interaksi Objek
Folder: [`Kategori_A_UI_Dialog_Interaksi/`](Kategori_A_UI_Dialog_Interaksi/)

| No | Dokumen | Script Utama | Ringkasan |
| :-: | :--- | :--- | :--- |
| 01 | [Inspectable Object & UIObjectPopup](Kategori_A_UI_Dialog_Interaksi/01_Inspectable_Object_Dan_UIObjectPopup.md) | `InspectableObject`, `UIObjectPopup`, `TargetDetector`, `PlayerInteract`, `MobileInputHandler` | Membuat surat, dokumen, atau objek yang bisa dibidik (ikon mata) → menampilkan popup gambar/deskripsi + pikiran player instan di `UnifiedSubtitleUI`. |
| 02 | [Sistem Subtitle Terpadu (FIFO Queue)](Kategori_A_UI_Dialog_Interaksi/02_Unified_Subtitle_UI.md) | `UnifiedSubtitleUI` | Sistem subtitle 1 pintu pada `CANVAS_NPC_SUBTITLE` untuk dialog NPC (oranye), monolog/tip/inspect player (putih, antre FIFO), & editable di Editor. |
| 03 | [NPC Interaktif & Dialog](Kategori_A_UI_Dialog_Interaksi/03_NPC_Interaktif_Dan_Dialog.md) | `NPCWandererDialogue` | Karakter NPC patroli/diam dengan animasi, NavMesh/Terrain ground walk, dan percakapan multi-baris via `UnifiedSubtitleUI`. |
| 04 | [Inventory, Item, & Drag-to-Interact](Kategori_A_UI_Dialog_Interaksi/04_Inventory_Item_Dan_Drag_To_Interact.md) | `Inventory`, `Item`, `ItemsDatabase`, `ItemDrag`, `InventoryScrollButtons`, `Interact`, `InteractObject`, `AutomaticDoor`, `Door` | Pendaftaran item baru (termasuk ID khusus Eye Pills & Lantern), pickup 3D, scroll `< >`, dan drag item ke pintu/objek terkunci. |

---

## Kategori B — Cutscene, Trigger Event, & Transisi
Folder: [`Kategori_B_Cutscene_Trigger_Transisi/`](Kategori_B_Cutscene_Trigger_Transisi/)

| No | Dokumen | Script Utama | Ringkasan |
| :-: | :--- | :--- | :--- |
| 05 | [Cutscene Global Sinematik](Kategori_B_Cutscene_Trigger_Transisi/05_Cutscene_Global_Sinematik.md) | `GlobalCutsceneController`, `CutsceneTrigger`, `CutsceneAutoStart` | Cutscene kamera multi-step, lock kontrol, audio, teks typing, eye blink, dan spawn transition (otomatis atau lewat trigger). |
| 06 | [Event Start/Stop Trigger](Kategori_B_Cutscene_Trigger_Transisi/06_Event_Start_Stop_Trigger.md) | `EventStartStopTrigger`, `TriggerEvents`, `CollideEvent`, `InteractCallEvent` | Trigger zona serbaguna untuk mengaktifkan/mematikan objek, audio, teks, fade, benda jatuh pemanggil hantu, & relay `UnityEvent`. |
| 07 | [Transisi Scene & Win Trigger](Kategori_B_Cutscene_Trigger_Transisi/07_Transisi_Scene_Dan_Win_Trigger.md) | `SceneTransitionTrigger`, `GameEndTrigger` | Transisi sinematik + teleportasi player antar-area/scene, serta zona finish/menang berdasarkan jumlah kertas terkumpul. |
| 08 | [Trail Waypoint Path](Kategori_B_Cutscene_Trigger_Transisi/08_Trail_Waypoint_Path.md) | `TrailWaypointPath` | Generator jalur jalan setapak & pagar modular berbasis waypoint + pertigaan cabang + auto-snapping multi-terrain. |

---

## Kategori C — Efek Horor, AI Hantu, & Lingkungan
Folder: [`Kategori_C_Horor_AI_Lingkungan/`](Kategori_C_Horor_AI_Lingkungan/)

| No | Dokumen | Script Utama | Ringkasan |
| :-: | :--- | :--- | :--- |
| 09 | [Jumpscare & Efek Hantu](Kategori_C_Horor_AI_Lingkungan/09_Jumpscare_Dan_Efek_Hantu.md) | `AdvancedGhostJumpScare`, `GhostFade` (`GhostHorrorFade`), `GhostFade2D`, `CameraShake` | Jumpscare hantu 3D/2D tiba-tiba, efek penampakan fade/flicker, dan guncangan kamera. |
| 10 | [AI Hantu / Musuh & Patroli](Kategori_C_Horor_AI_Lingkungan/10_AI_Hantu_Musuh_Dan_Patroli.md) | `Enemy`, `EnemyModes`, `EnemyCall`, `EnemyReactionTrigger`, `WayPoints` | Setup AI hantu patroli NavMesh, pengejaran player, tingkat kesulitan, pemanggilan ke lokasi suara, & POV mata hantu. |
| 11 | [Efek Cahaya & Lingkungan](Kategori_C_Horor_AI_Lingkungan/11_Efek_Cahaya_Dan_Lingkungan.md) | `FireLightFlicker`, `LanternFlicker`, `BillboardFaceCamera`, `GrassWindSway`, `RainFollowPlayer`, `ForestAreaFogZone`, `PlayerFollowFog`, `ReverseManualClock`, `RandomWalker` | Kumpulan efek atmosfer & prop hidup: api/lentera berkedip, sprite billboard, rumput bergoyang, hujan, jam mundur, & pejalan acak. |

---

## Kategori D — Sistem Pendukung & Editor Tools
Folder: [`Kategori_D_Sistem_Pendukung_Editor_Tools/`](Kategori_D_Sistem_Pendukung_Editor_Tools/)

| No | Dokumen | Script Utama | Ringkasan |
| :-: | :--- | :--- | :--- |
| 12 | [Stamina & Rewarded Ads](Kategori_D_Sistem_Pendukung_Editor_Tools/12_Stamina_Dan_Rewarded_Ads.md) | `PlayerController` (Stamina), `StaminaUI`, `RewardedAds`, `RewardPanelController`, `IronSourceInit`, `BannerAds`, `InterstitialAds` | Pengaturan kecepatan & pemulihan stamina, tampilan `%`, toggle test bebas iklan, serta reward iklan untuk Stamina & Eye Pills. |
| 13 | [Lokalisasi Multi-Bahasa](Kategori_D_Sistem_Pendukung_Editor_Tools/13_Lokalisasi_Multi_Bahasa.md) | `LocalizationManager`, `LocalizedText`, `LanguageSelectorUI` | Menambah terjemahan bahasa Indonesia/Inggris/Jepang di JSON, font CJK otomatis, dan komponen UI pemilih bahasa. |
| 14 | [Kertas Misi, Spawner, & CCTV](Kategori_D_Sistem_Pendukung_Editor_Tools/14_Kertas_Misi_Spawner_Dan_CCTV.md) | `PicturePaper`, `ItemsSpawner`, `ItemSpawnPlace`, `SecurityComputer`, `Videcam` | Setup kertas misi (`0/10`) beserta efek bonusnya, random spawner item/kertas, dan sistem komputer kamera CCTV. |
| 15 | [Modern Horror HUD & Scene Creator Tools](Kategori_D_Sistem_Pendukung_Editor_Tools/15_Modern_Horror_HUD_Dan_Scene_Creator_Tools.md) | `HorrorModernHUDGenerator`, `HorrorSceneCreatorWindow`, `HorrorUIThemeManager`, `HorrorBuildAutomationEditor` | Panduan menu `Tools > Horror Scene Creator`, `Horror Tools > UI` (Modern HUD & Bake Dialog Canvas), tema UI, & 1-klik Build AssetBundle + APK. |
