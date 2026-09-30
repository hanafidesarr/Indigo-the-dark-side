# Agent Context & Engineering Guidelines

## Project Metadata
- **Project Name:** [Nama Game Anda]
- **Unity Version:** [Contoh: 2022.3 LTS / 6000.x]
- **Render Pipeline:** [Built-in / URP / HDRP]
- **Target Platform:** [PC / Mobile / Console / WebGL]
- **Input System:** [New Input System (`UnityEngine.InputSystem`) / Legacy]

---

## Directory Architecture
Struktur folder utama mengadopsi pola terisolasi `_Project` agar terpisah dari package bawaan atau Unity Asset Store:
- `Assets/_Project/Scripts/Core/` : GameManager, State Machine, Save System, Audio.
- `Assets/_Project/Scripts/Gameplay/` : Mekanik karakter, musuh, interaksi, weapons.
- `Assets/_Project/Scripts/UI/` : Canvas views, controllers, HUD binders.
- `Assets/_Project/Scripts/Data/` : ScriptableObjects, Game Configurations.
- `Assets/_Project/Prefabs/` : Prefab modular terstruktur.
- `Assets/_Project/ScriptableObjects/` : Instance asset konfigurasi data.

---

## C# Coding Standard for Agents
1. **Naming Conventions:**
   - Private serialized fields: `_camelCase` with attribute (contoh: `[SerializeField] private float _moveSpeed;`).
   - Private non-serialized fields: `_camelCase`.
   - Public Properties & Methods: `PascalCase`.
   - Interfaces: `IInterfaceName` (contoh: `IDamageable`).
2. **Lifecycle & Performance:**
   - DILARANG menggunakan `GameObject.Find()` atau `Object.FindObjectOfType()` di dalam method runtime berulang (`Update`, `FixedUpdate`, `LateUpdate`).
   - Cache komponen via `Awake()` atau `Start()`, atau gunakan dependency injection sederhana / references di inspector.
   - Hindari memory allocations (boxing, string concatenation berulang, `new` instantiation) di dalam loop game.
   - Gunakan `TryGetComponent` daripada `GetComponent` berulang untuk menghindari null checks berlebih.
3. **Safety & Modularity:**
   - Sertakan `[RequireComponent(typeof(...))]` jika skrip sangat bergantung pada komponen lain di GameObject yang sama.
   - Gunakan event-driven pattern (C# `event Action` atau ScriptableObject Events) untuk decoupling logic antar sistem.

---

## Agent Operational Rules
Sebelum mengusulkan atau mengedit kode:
1. **Analisis Dependensi:** Periksa apakah file yang diedit mempengaruhi skrip lain melalui referensi `public` atau `Action`.
2. **Jangan Hapus Serialization:** Jangan mengubah nama field `[SerializeField]` sembarangan karena akan memutus (reset) referensi objek yang sudah diset di Unity Editor Inspector. Jika nama harus diubah, gunakan `[FormerlySerializedAs("oldName")]`.
3. **Komentar XML:** Tambahkan ringkasan fungsional (XML Documentation `///`) pada setiap method `public` baru.
