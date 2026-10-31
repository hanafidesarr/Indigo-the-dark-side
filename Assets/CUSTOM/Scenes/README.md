# CUSTOM Scenes Directory

Semua scene baru yang dibuat melalui Editor Window **"Horror Scene Creator"** (`Tools > Nightmare Side > Horror Scene Creator`) akan otomatis ditempatkan di dalam folder ini dengan struktur terisolasi dan rapi:

```
Assets/CUSTOM/Scenes/
  ├── <NamaScene>/
  │     ├── <NamaScene>.unity
  │     ├── <NamaScene>.unity.meta
  │     └── (Aset / Prefab / Dokumen khusus scene ini)
```

### Keuntungan Struktur Ini:
1. **Rapi & Terisolasi**: Setiap scene memiliki direktori khususnya sendiri.
2. **Mudah Dikelola**: Jika scene dihapus melalui tab *Kelola / Hapus Scene*, seluruh folder scene beserta isinya dapat dibersihkan tanpa mengganggu scene atau aset bersama lainnya.
3. **Aman**: Scene bawaan/inti game (`MainMenu`, `LoadScene`, `Sleep_Paralysis`) tetap terlindungi.
