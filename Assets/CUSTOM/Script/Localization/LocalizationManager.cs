using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public enum GameLanguage
{
    English = 0,
    Indonesian = 1
}

public static class LocalizationManager
{
    public const string LANGUAGE_PREF_KEY = "SelectedLanguage";
    public static event Action OnLanguageChanged;

    private static GameLanguage _currentLanguage = GameLanguage.English;
    private static bool _isInitialized = false;

    // Translation entry struct
    private struct TranslationEntry
    {
        public string En;
        public string Id;

        public TranslationEntry(string en, string id)
        {
            En = en;
            Id = id;
        }
    }

    private static readonly Dictionary<string, TranslationEntry> _dictionary = 
        new Dictionary<string, TranslationEntry>(StringComparer.OrdinalIgnoreCase);

    private static readonly Dictionary<string, string> _textToKeyMap = 
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    static LocalizationManager()
    {
        InitializeDictionary();
        LoadLanguagePreference();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RuntimeInit()
    {
        EnsureInitialized();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        AutoLocalizeScene();

        if (scene.name == "MainMenu" || GameObject.Find("Options") != null)
        {
            EnsureMainMenuLanguageUI();
        }
    }

    public static void EnsureMainMenuLanguageUI()
    {
        GameObject options = GameObject.Find("Options");
        if (options == null)
        {
            var allTrans = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < allTrans.Length; i++)
            {
                if (allTrans[i].name == "Options")
                {
                    options = allTrans[i].gameObject;
                    break;
                }
            }
        }

        if (options != null)
        {
            Transform settings = options.transform.Find("Settings");
            if (settings != null)
            {
                var selector = settings.GetComponent<LanguageSelectorUI>();
                if (selector == null)
                {
                    selector = settings.gameObject.AddComponent<LanguageSelectorUI>();
                }
                selector.EnsureUIConstructed();
                selector.UpdateVisuals();
            }
        }
    }

    public static void EnsureInitialized()
    {
        if (_isInitialized) return;
        _isInitialized = true;
        LoadLanguagePreference();
    }

    public static GameLanguage CurrentLanguage
    {
        get => _currentLanguage;
        set => SetLanguage(value);
    }

    public static bool IsIndonesian => _currentLanguage == GameLanguage.Indonesian;
    public static bool IsEnglish => _currentLanguage == GameLanguage.English;

    public static void SetLanguage(GameLanguage language)
    {
        if (_currentLanguage == language && _isInitialized) return;

        _currentLanguage = language;
        PlayerPrefs.SetInt(LANGUAGE_PREF_KEY, (int)language);
        PlayerPrefs.Save();

        OnLanguageChanged?.Invoke();
        AutoLocalizeScene();
    }

    public static void ToggleLanguage()
    {
        SetLanguage(_currentLanguage == GameLanguage.English ? GameLanguage.Indonesian : GameLanguage.English);
    }

    private static void LoadLanguagePreference()
    {
        if (PlayerPrefs.HasKey(LANGUAGE_PREF_KEY))
        {
            _currentLanguage = (GameLanguage)PlayerPrefs.GetInt(LANGUAGE_PREF_KEY);
        }
        else
        {
            // Auto detect from system language
            if (Application.systemLanguage == SystemLanguage.Indonesian)
            {
                _currentLanguage = GameLanguage.Indonesian;
            }
            else
            {
                _currentLanguage = GameLanguage.English;
            }
            PlayerPrefs.SetInt(LANGUAGE_PREF_KEY, (int)_currentLanguage);
            PlayerPrefs.Save();
        }
    }

    public static bool HasTranslation(string keyOrText)
    {
        if (string.IsNullOrEmpty(keyOrText)) return false;
        string trimmed = keyOrText.Trim();
        if (_dictionary.ContainsKey(trimmed) || _textToKeyMap.ContainsKey(trimmed)) return true;

        string normalized = trimmed.Replace("\r\n", "\n").Replace("\r", "\n");
        return _dictionary.ContainsKey(normalized) || _textToKeyMap.ContainsKey(normalized);
    }

    public static string Get(string keyOrText, string fallback = null)
    {
        if (string.IsNullOrEmpty(keyOrText)) return keyOrText ?? "";

        string trimmed = keyOrText.Trim();

        // 1. Direct key match
        if (_dictionary.TryGetValue(trimmed, out TranslationEntry entry))
        {
            return _currentLanguage == GameLanguage.Indonesian ? entry.Id : entry.En;
        }

        // 2. Reverse lookup by text (if passed text in EN or ID)
        if (_textToKeyMap.TryGetValue(trimmed, out string mappedKey))
        {
            if (_dictionary.TryGetValue(mappedKey, out entry))
            {
                return _currentLanguage == GameLanguage.Indonesian ? entry.Id : entry.En;
            }
        }

        // 3. Normalized newlines lookup (\r\n vs \n)
        string normalized = trimmed.Replace("\r\n", "\n").Replace("\r", "\n");
        if (_dictionary.TryGetValue(normalized, out entry))
        {
            return _currentLanguage == GameLanguage.Indonesian ? entry.Id : entry.En;
        }
        if (_textToKeyMap.TryGetValue(normalized, out mappedKey))
        {
            if (_dictionary.TryGetValue(mappedKey, out entry))
            {
                return _currentLanguage == GameLanguage.Indonesian ? entry.Id : entry.En;
            }
        }

        return fallback ?? keyOrText;
    }

    public static string GetFormatted(string key, params object[] args)
    {
        string pattern = Get(key);
        try
        {
            return string.Format(pattern, args);
        }
        catch
        {
            return pattern;
        }
    }

    public static void AutoLocalizeScene()
    {
        Text[] allTexts = UnityEngine.Object.FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < allTexts.Length; i++)
        {
            Text txt = allTexts[i];
            if (txt == null) continue;

            LocalizedText locComp = txt.GetComponent<LocalizedText>();
            if (locComp != null)
            {
                locComp.UpdateText();
                continue;
            }

            string current = txt.text?.Trim();
            if (string.IsNullOrEmpty(current)) continue;

            if (HasTranslation(current))
            {
                locComp = txt.gameObject.AddComponent<LocalizedText>();
                locComp.UpdateText();
            }
        }
    }

    private static void Add(string key, string english, string indonesian)
    {
        TranslationEntry entry = new TranslationEntry(english, indonesian);
        _dictionary[key] = entry;

        // Populate reverse lookup maps
        if (!string.IsNullOrEmpty(english))
        {
            string enTrimmed = english.Trim();
            _textToKeyMap[enTrimmed] = key;
            string enNorm = enTrimmed.Replace("\r\n", "\n").Replace("\r", "\n");
            if (!_textToKeyMap.ContainsKey(enNorm)) _textToKeyMap[enNorm] = key;
        }
        if (!string.IsNullOrEmpty(indonesian))
        {
            string idTrimmed = indonesian.Trim();
            _textToKeyMap[idTrimmed] = key;
            string idNorm = idTrimmed.Replace("\r\n", "\n").Replace("\r", "\n");
            if (!_textToKeyMap.ContainsKey(idNorm)) _textToKeyMap[idNorm] = key;
        }
    }

    private static void InitializeDictionary()
    {
        // =====================================================================
        // MAIN MENU - GENERAL BUTTONS & LABELS
        // =====================================================================
        Add("PLAY", "PLAY", "MAIN");
        Add("Play", "Play", "Main");
        Add("MAIN", "PLAY", "MAIN");
        Add("Main", "Play", "Main");
        Add("BACK", "BACK", "KEMBALI");
        Add("Back", "Back", "Kembali");
        Add("KEMBALI", "BACK", "KEMBALI");
        Add("Kembali", "Back", "Kembali");
        Add("OPTIONS", "OPTIONS", "PENGATURAN");
        Add("Options", "Options", "Pengaturan");
        Add("SETTING", "SETTING", "PENGATURAN");
        Add("Settings", "Settings", "Pengaturan");
        Add("PENGATURAN", "SETTINGS", "PENGATURAN");
        Add("Pengaturan", "Settings", "Pengaturan");
        Add("EXIT", "EXIT", "KELUAR");
        Add("Exit", "Exit", "Keluar");
        Add("KELUAR", "EXIT", "KELUAR");
        Add("Keluar", "Exit", "Keluar");
        Add("APPLY", "APPLY", "TERAPKAN");
        Add("Apply", "Apply", "Terapkan");
        Add("TERAPKAN", "APPLY", "TERAPKAN");
        Add("Terapkan", "Apply", "Terapkan");
        Add("CANCEL", "CANCEL", "BATAL");
        Add("Cancel", "Cancel", "Batal");
        Add("BATAL", "CANCEL", "BATAL");
        Add("Batal", "Cancel", "Batal");
        Add("BUY", "BUY", "BELI");
        Add("Buy", "Buy", "Beli");
        Add("BELI", "BUY", "BELI");
        Add("Beli", "Buy", "Beli");
        Add("CLEAR", "CLEAR", "HAPUS");
        Add("Clear", "Clear", "Hapus");
        Add("HAPUS", "CLEAR", "HAPUS");
        Add("Hapus", "Clear", "Hapus");
        Add("CONTINUE", "CONTINUE", "LANJUTKAN");
        Add("Continue", "Continue", "Lanjutkan");
        Add("LANJUTKAN", "CONTINUE", "LANJUTKAN");
        Add("Lanjutkan", "Continue", "Lanjutkan");
        Add("SAVED!", "SAVED!", "TERSIMPAN!");
        Add("TERSIMPAN!", "SAVED!", "TERSIMPAN!");
        Add("Volume", "Volume", "Volume");
        Add("Sensitivity", "Sensitivity", "Sensitivitas");
        Add("Sensitivitas", "Sensitivity", "Sensitivitas");
        Add("LANGUAGE", "LANGUAGE", "BAHASA");
        Add("Language", "Language", "Bahasa");
        Add("BAHASA", "LANGUAGE", "BAHASA");
        Add("Bahasa", "Language", "Bahasa");
        Add("English", "English", "Bahasa Inggris");
        Add("Indonesian", "Indonesian", "Bahasa Indonesia");
        Add("Level", "Level", "Level");
        Add("Enemy", "Enemy", "Musuh");
        Add("Musuh", "Enemy", "Musuh");
        Add("Level Description", "Level Description", "Deskripsi Level");
        Add("Enemy Description", "Enemy Description", "Deskripsi Musuh");
        Add("Title", "Settings", "Pengaturan");

        // Pause Menu & In-Game Screens
        Add("Main Menu", "Main Menu", "Menu Utama");
        Add("Menu Utama", "Main Menu", "Menu Utama");

        // =====================================================================
        // MAIN MENU - POPUPS & CONFIRMATIONS
        // =====================================================================
        Add("Not enough XP!", "Not enough XP!", "XP tidak cukup!");
        Add("XP tidak cukup!", "Not enough XP!", "XP tidak cukup!");
        Add("Buy this level ?", "Buy this level ?", "Beli level ini?");
        Add("Beli level ini?", "Buy this level ?", "Beli level ini?");
        Add("Buy this enemy mode ?", "Buy this enemy mode ?", "Beli mode musuh ini?");
        Add("Beli mode musuh ini?", "Buy this enemy mode ?", "Beli mode musuh ini?");
        Add("Clear all game proggres? (XP, Buys and other)", 
            "Clear all game progress? (XP, Purchases and other)", 
            "Hapus semua progres game? (XP, Pembelian, dll)");
        Add("Hapus semua progres game? (XP, Pembelian, dll)", 
            "Clear all game progress? (XP, Purchases and other)", 
            "Hapus semua progres game? (XP, Pembelian, dll)");
        Add("WARNING!", "WARNING!", "PERINGATAN!");
        Add("PERINGATAN!", "WARNING!", "PERINGATAN!");
        Add("WARNING_DESC",
            "This game contains horror content, intense scenes, and blood. It is not recommended for children, individuals with heart conditions, or those who are easily startled. Please play responsibly.",
            "Game ini mengandung konten horor, adegan menegangkan, dan darah. Tidak disarankan untuk anak-anak, penderita penyakit jantung, atau mereka yang mudah terkejut. Harap bermain dengan bijak.");
        Add("This game contains horror content, intense scenes, and blood.\n\n    It\n    is not recommended for children, individuals with heart conditions, or those\n    who are easily startled. Please play responsibly.",
            "This game contains horror content, intense scenes, and blood.\n\nIt is not recommended for children, individuals with heart conditions, or those who are easily startled. Please play responsibly.",
            "Game ini mengandung konten horor, adegan menegangkan, dan darah.\n\nTidak disarankan untuk anak-anak, penderita penyakit jantung, atau mereka yang mudah terkejut. Harap bermain dengan bijak.");
        Add("This game contains horror content, intense scenes, and blood.",
            "This game contains horror content, intense scenes, and blood.",
            "Game ini mengandung konten horor, adegan menegangkan, dan darah.");
        Add("Please leave a review.\n\n    so this game will stay exist and be updated.",
            "Please leave a review.\n\nSo this game will stay exist and be updated.",
            "Harap berikan ulasan.\n\nAgar game ini tetap ada dan terus diperbarui.");
        Add("Please leave a review.", "Please leave a review.", "Harap berikan ulasan.");
        Add("YOU_COLLECT_PICTURES", "You collected {0} pictures!", "Kamu mengumpulkan {0} foto!");
        Add("You collect 10 pictures!", "You collected 10 pictures!", "Kamu mengumpulkan 10 foto!");
        Add("Kamu mengumpulkan 10 foto!", "You collected 10 pictures!", "Kamu mengumpulkan 10 foto!");
        Add("Prepare...", "Prepare...", "Menyiapkan...");
        Add("Menyiapkan...", "Prepare...", "Menyiapkan...");
        Add("Failed Connect to server for update", "Failed to connect to server for update", "Gagal terhubung ke server untuk pembaruan");
        Add("Gagal terhubung ke server untuk pembaruan", "Failed to connect to server for update", "Gagal terhubung ke server untuk pembaruan");
        Add("Checking Assets: ", "Checking Assets: ", "Memeriksa Aset: ");
        Add("Memeriksa Aset: ", "Checking Assets: ", "Memeriksa Aset: ");

        // =====================================================================
        // LEVEL NAMES & DESCRIPTIONS
        // =====================================================================
        Add("RS. BMC", "RS. BMC", "RS. BMC");
        Add("DEMO", "DEMO", "DEMO");
        Add("DEMO ", "DEMO", "DEMO");
        Add("Tumbal", "Tumbal", "Tumbal");
        Add("Gua Jepang", "Gua Jepang", "Gua Jepang");
        Add("Kampung Gajah", "Kampung Gajah", "Kampung Gajah");
        Add("Sleep Paralysis", "Sleep Paralysis", "Ketindihan (Sleep Paralysis)");
        Add("COMMING SOON", "COMING SOON", "SEGERA HADIR");
        Add("COMING SOON", "COMING SOON", "SEGERA HADIR");
        Add("SEGERA HADIR", "COMING SOON", "SEGERA HADIR");
        Add("SORRY, THIS STILL ON DEVELOPMENT", "SORRY, THIS IS STILL UNDER DEVELOPMENT", "MAAF, TAHAP INI MASIH DALAM PENGEMBANGAN");
        Add("MAAF, TAHAP INI MASIH DALAM PENGEMBANGAN", "SORRY, THIS IS STILL UNDER DEVELOPMENT", "MAAF, TAHAP INI MASIH DALAM PENGEMBANGAN");

        // =====================================================================
        // ENEMY NAMES & DESCRIPTIONS
        // =====================================================================
        Add("Kuntilanak", "Kuntilanak", "Kuntilanak");
        Add("The corpse of a woman who has risen from the dead and now wanders in search of the living in order to subdue his hunger!",
            "The corpse of a woman who has risen from the dead and now wanders in search of the living in order to subdue her hunger!",
            "Mayat seorang wanita yang bangkit dari kematian dan kini berkeliaran mencari orang hidup untuk meredakan rasa laparnya!");
        Add("Genderwo", "Genderuwo", "Genderuwo");
        Add("Genderuwo", "Genderuwo", "Genderuwo");
        Add("A disgusting creature that apparently was once a patient in a hospital, but now it devours corpses and everyone it meets on its way!",
            "A disgusting creature that apparently was once a patient in a hospital, but now it devours corpses and everyone it meets on its way!",
            "Makhluk menjijikkan yang konon dulunya pasien rumah sakit, namun kini memangsa mayat dan siapa saja yang ditemuinya!");
        Add("Double horror", "Double Horror", "Teror Ganda (Double Horror)");
        Add("Two monsters, one way out!", "Two monsters, one way out!", "Dua monster, satu jalan keluar!");

        // =====================================================================
        // DIFFICULTY MODES
        // =====================================================================
        Add("Easy", "Easy", "Mudah");
        Add("Mudah", "Easy", "Mudah");
        Add("Normal", "Normal", "Normal");
        Add("Hard", "Hard", "Sulit");
        Add("Sulit", "Hard", "Sulit");
        Add("DIFF_EASY_DESC",
            "- Enemy Speed: Slow\n- Enemy See Distance: 10\n- Enemy FOV: Small\n- XP: * 0.5",
            "- Kecepatan Musuh: Lambat\n- Jarak Pandang Musuh: 10\n- Sudut Pandang Musuh: Sempit\n- XP: * 0.5");
        Add("DIFF_NORMAL_DESC",
            "- Enemy Speed: Normal\n- Enemy See Distance: 20\n- Enemy FOV: Normal\n- XP: * 1.5",
            "- Kecepatan Musuh: Sedang\n- Jarak Pandang Musuh: 20\n- Sudut Pandang Musuh: Normal\n- XP: * 1.5");
        Add("DIFF_HARD_DESC",
            "- Enemy Speed: Fast\n- Enemy See Distance: 30\n- Enemy FOV: Large\n- XP: * 2.0",
            "- Kecepatan Musuh: Cepat\n- Jarak Pandang Musuh: 30\n- Sudut Pandang Musuh: Luas\n- XP: * 2.0");

        Add("- Enemy Speed: Slow\n\n    - Enemy See Distance: 10\n\n    - Enemy FOV: Small\n\n    - XP: * 0.5",
            "- Enemy Speed: Slow\n\n- Enemy See Distance: 10\n\n- Enemy FOV: Small\n\n- XP: * 0.5",
            "- Kecepatan Musuh: Lambat\n\n- Jarak Pandang Musuh: 10\n\n- Sudut Pandang Musuh: Sempit\n\n- XP: * 0.5");
        Add("- Enemy Speed: Midle\n\n    - Enemy See Distance: 20\n\n    - Enemy FOV: Normal\n\n    - XP: * 1.5",
            "- Enemy Speed: Middle\n\n- Enemy See Distance: 20\n\n- Enemy FOV: Normal\n\n- XP: * 1.5",
            "- Kecepatan Musuh: Sedang\n\n- Jarak Pandang Musuh: 20\n\n- Sudut Pandang Musuh: Normal\n\n- XP: * 1.5");
        Add("- Enemy Speed: Fast\n\n    - Enemy See Distance: 30\n\n    - Enemy FOV: Large\n\n    - XP: * 2.0",
            "- Enemy Speed: Fast\n\n- Enemy See Distance: 30\n\n- Enemy FOV: Large\n\n- XP: * 2.0",
            "- Kecepatan Musuh: Cepat\n\n- Jarak Pandang Musuh: 30\n\n- Sudut Pandang Musuh: Luas\n\n- XP: * 2.0");

        // =====================================================================
        // IN-GAME HUD, PAUSE, GAMEOVER & WIN SCREENS
        // =====================================================================
        Add("End Game?", "End Game?", "Keluar Game?");
        Add("Keluar Game?", "End Game?", "Keluar Game?");
        Add("Yes", "Yes", "Ya");
        Add("Ya", "Yes", "Ya");
        Add("NO", "No", "Tidak");
        Add("No", "No", "Tidak");
        Add("Tidak", "No", "Tidak");
        Add("Touchpad", "Touchpad", "Touchpad");
        Add("Joystick", "Joystick", "Joystick");
        Add("You Die!", "You Died!", "Kamu Telah Mati!");
        Add("You is Die!", "You Died!", "Kamu Telah Mati!");
        Add("Kamu Mati!", "You Died!", "Kamu Telah Mati!");
        Add("Kamu Telah Mati!", "You Died!", "Kamu Telah Mati!");
        Add("You Lose!", "You Died!", "Kamu Telah Mati!");
        Add("You Escape!", "You Escaped!", "Kamu Berhasil Kabur!");
        Add("Kamu Berhasil Kabur!", "You Escaped!", "Kamu Berhasil Kabur!");
        Add("You Free now", "You Are Free!", "Kamu Berhasil Kabur!");
        Add("Kamu Bebas", "You Are Free!", "Kamu Berhasil Kabur!");
        Add("You are finally free!", "You are finally free!", "Akhirnya kamu bebas!");
        Add("Akhirnya kamu bebas!", "You are finally free!", "Akhirnya kamu bebas!");
        Add("You are finally free!\n\n    But not your friends\n\n    I", 
            "You are finally free!\n\nBut not your friends...", 
            "Akhirnya kamu bebas!\n\nNamun tidak teman-temanmu...");
        Add("Please adjust sensitivity in Back > Options > Sensitivity",
            "Please adjust sensitivity in Back > Options > Sensitivity",
            "Silakan atur sensitivitas di Kembali > Pengaturan > Sensitivitas");
        Add("You need show ads for get more pills",
            "Watch an ad to get more Eye Pills",
            "Tonton iklan untuk mendapatkan pil mata tambahan");
        Add("You need show ads for get more stamina",
            "Watch an ad to get more stamina",
            "Tonton iklan untuk mendapatkan stamina tambahan");
        Add("Show Ads", "Watch Ad", "Tonton Iklan");
        Add("Tonton Iklan", "Watch Ad", "Tonton Iklan");
        Add("Loading", "Loading...", "Memuat...");
        Add("Loading...", "Loading...", "Memuat...");
        Add("Memuat...", "Loading...", "Memuat...");
        Add("Left_Wing_Morgue", "Left Wing Morgue", "Kamar Mayat Sayap Kiri");

        // =====================================================================
        // IN-GAME TIPS & PROMPTS (GameControll.cs)
        // =====================================================================
        Add("TIP_YOU_NEED", "You need ", "Kamu membutuhkan ");
        Add("TIP_DOOR_DAMAGED", "Door Damaged!", "Pintu Rusak!");
        Add("TIP_FIND_PAPERS", "You need to find all the papers before leaving!", "Kamu harus menemukan semua kertas sebelum pergi!");
        Add("TIP_USE", "Use ", "Gunakan ");
        Add("TIP_NO_POWER", "No power!", "Tidak ada aliran listrik!");
        Add("TIP_PICKED_UP", "You picked up ", "Kamu mengambil ");
        Add("CAMERA", "Camera", "Kamera");

        Add("Door Damaged!", "Door Damaged!", "Pintu Rusak!");
        Add("Pintu Rusak!", "Door Damaged!", "Pintu Rusak!");
        Add("You need to find all the papers before leaving!", 
            "You need to find all the papers before leaving!", 
            "Kamu harus menemukan semua kertas sebelum pergi!");
        Add("Kamu harus menemukan semua kertas sebelum pergi!", 
            "You need to find all the papers before leaving!", 
            "Kamu harus menemukan semua kertas sebelum pergi!");
        Add("No power!", "No power!", "Tidak ada aliran listrik!");
        Add("Tidak ada aliran listrik!", "No power!", "Tidak ada aliran listrik!");

        // =====================================================================
        // ITEM NAMES
        // =====================================================================
        Add("Key", "Key", "Kunci");
        Add("Key 1", "Key 1", "Kunci 1");
        Add("Key 2", "Key 2", "Kunci 2");
        Add("Key 3", "Key 3", "Kunci 3");
        Add("Master Key", "Master Key", "Kunci Utama");
        Add("Crowbar", "Crowbar", "Linggis");
        Add("Flashlight", "Flashlight", "Senter");
        Add("Pills", "Eye Pills", "Pil Mata");
        Add("Eye Pills", "Eye Pills", "Pil Mata");
        Add("Battery", "Battery", "Baterai");

        // =====================================================================
        // CUTSCENES, NARRATIVES & MONOLOGUES
        // =====================================================================
        Add("The patient’s condition is still critical.", 
            "The patient's condition is still critical.", 
            "Kondisi pasien masih kritis.");
        Add("The patient's condition is still critical.", 
            "The patient's condition is still critical.", 
            "Kondisi pasien masih kritis.");
        Add("Quick, bring the defibrillator!", 
            "Quick, bring the defibrillator!", 
            "Cepat, bawa defibrilatornya!");
        Add("Stay calm, sir. You’re going to be okay.", 
            "Stay calm, sir. You're going to be okay.", 
            "Tetap tenang, Pak. Anda akan baik-baik saja.");
        Add("Stay calm, sir. You're going to be okay.", 
            "Stay calm, sir. You're going to be okay.", 
            "Tetap tenang, Pak. Anda akan baik-baik saja.");
        Add("Apa aku sudah mati?", 
            "Am I already dead?", 
            "Apa aku sudah mati?");
        Add("Am I already dead?", 
            "Am I already dead?", 
            "Apa aku sudah mati?");
        Add("APA ITUUU??", 
            "WHAT IS THAT??", 
            "APA ITU??");
        Add("WHAT IS THAT??", 
            "WHAT IS THAT??", 
            "APA ITU??");
        Add("Ah leganya", "Ah.. what a relief", "Ah.. leganya");
        Add("ah.. leganya", "Ah.. what a relief", "ah.. leganya");
        Add("Ah.. what a relief", "Ah.. what a relief", "ah.. leganya");
        Add("Ah.. Dimana ini..", "Ah.. Where is this..", "Ah.. Di mana ini..");
        Add("Ah.. Where is this..", "Ah.. Where is this..", "Ah.. Di mana ini..");
        Add("... TIDAKKKK", "... NOOOO!", "... TIDAAAK!");
        Add("... NOOOO!", "... NOOOO!", "... TIDAAAK!");
        Add("REWARD_STAMINA_DESC", "Watch an ad to get extra stamina!", "Tonton iklan untuk mendapatkan stamina tambahan!");
        Add("REWARD_EYEPILLS_DESC", "Watch an ad to get Eye Pills!", "Tonton iklan untuk mendapatkan Pil Mata!");

        // PROLOGUE CUTSCENES (GameControll.cs)
        Add("There's a hidden mystery within this clinic. Screams and shouts can be heard all the way to the end of the room. As an indigo, such things are commonplace. But the story here is very different. It's darker and... murkier.",
            "There's a hidden mystery within this clinic. Screams and shouts can be heard all the way to the end of the room. As an indigo, such things are commonplace. But the story here is very different. It's darker and... murkier.",
            "Ada misteri tersembunyi di dalam klinik ini. Jeritan dan teriakan terdengar sampai ke ujung ruangan. Sebagai seorang indigo, hal-hal seperti itu sudah biasa. Namun cerita di sini sangat berbeda. Jauh lebih kelam dan... mengerikan.");

        Add("Bandung, 12 april 2003\n\nMy classmates disappeared one by one, throwing the whole school into chaos.\nAt the same time, I keep having the same nightmare — watching each of my friends die before my eyes.\nAnd now I'm here,",
            "Bandung, April 12, 2003\n\nMy classmates disappeared one by one, throwing the whole school into chaos.\nAt the same time, I keep having the same nightmare — watching each of my friends die before my eyes.\nAnd now I'm here,",
            "Bandung, 12 April 2003\n\nTeman-teman sekelasku menghilang satu per satu, membuat seisi sekolah gempar.\nPada saat yang sama, aku terus mengalami mimpi buruk yang sama — menyaksikan teman-temanku mati di depan mataku.\nDan sekarang aku berada di sini,");

        Add("Bandung, 1943\n\n\nA dark history of the suffering of the Indonesian people at that time.\n\nMen destined to suffer. Few were able to \"go home,\" but many more remained trapped, even after their deaths.\n\n\nYour task now is to free them by gathering all their wishes, memories, and regrets on a single piece of paper and avoid the dangerous entity born of their revenge and anger.",
            "Bandung, 1943\n\n\nA dark history of the suffering of the Indonesian people at that time.\n\nMen destined to suffer. Few were able to \"go home,\" but many more remained trapped, even after their deaths.\n\n\nYour task now is to free them by gathering all their wishes, memories, and regrets on a single piece of paper and avoid the dangerous entity born of their revenge and anger.",
            "Bandung, 1943\n\n\nSejarah kelam penderitaan rakyat Indonesia di masa itu.\n\nOrang-orang yang ditakdirkan menderita. Sedikit yang mampu \"pulang\", namun jauh lebih banyak yang tetap terperangkap, bahkan setelah kematian mereka.\n\n\nTugasmu sekarang adalah membebaskan mereka dengan mengumpulkan semua harapan, kenangan, dan penyesalan mereka di selembar kertas serta menghindari entitas berbahaya yang lahir dari dendam dan amarah mereka.");

        Add("I woke up in this place. It seems to be a hospital or a morgue. I find a note next to me, which said - \"Follow the pictures.\" I think I should collect them all and find out what's going on here!",
            "I woke up in this place. It seems to be a hospital or a morgue. I find a note next to me, which said - \"Follow the pictures.\" I think I should collect them all and find out what's going on here!",
            "Aku terbangun di tempat ini. Tampaknya seperti rumah sakit atau kamar mayat. Aku menemukan catatan di sebelahku yang berbunyi - \"Ikuti foto-foto itu.\" Kurasa aku harus mengumpulkan semuanya dan mencari tahu apa yang sebenarnya terjadi di sini!");

        // ASSET BUNDLE / DOWNLOADER STRINGS
        Add("OFFLINE_LOADING_LOCAL", "Offline mode. Loading local data...", "Mode offline. Memuat data lokal...");
        Add("DOWNLOADING", "Downloading: ", "Mengunduh: ");
        Add("DOWNLOAD_FAILED", "Download failed.", "Pengunduhan gagal.");
        Add("FAILED_LOAD_SCENE", "Failed to load scene.", "Gagal memuat scene.");
        Add("ASSET_BUNDLE_CORRUPT", "Asset bundle corrupt.", "Asset bundle rusak.");

        // =====================================================================
        // PICTURE NOTES / LETTERS LORE
        // =====================================================================
        Add("It hurts so much...\n\n    It hurts...\n\n    It huuuurts...",
            "It hurts so much...\n\nIt hurts...\n\nIt hurts...",
            "Sakit sekali...\n\nSakit...\n\nSaaakiiit...");
        Add("It hurts so much...", "It hurts so much...", "Sakit sekali...");
        Add("Who are you?\n\n    Let go of me!\n\n    Let me go!",
            "Who are you?\n\nLet go of me!\n\nLet me go!",
            "Siapa kamu?\n\nLepaskan aku!\n\nLepaskan aku!");
        Add("Who are you?", "Who are you?", "Siapa kamu?");
        Add("Don''t do that again...\n\n    It hurts so much...",
            "Don't do that again...\n\nIt hurts so much...",
            "Jangan lakukan itu lagi...\n\nIni sangat sakit...");
        Add("Don't do that again...", "Don't do that again...", "Jangan lakukan itu lagi...");
        Add("Why? \nHave I done something wrong?\nPlease\u2014get me out...\n",
            "Why? \nHave I done something wrong?\nPlease—get me out...\n",
            "Kenapa? \nApa aku melakukan kesalahan?\nTolong—keluarkan aku...\n");
        Add("Go...\n\n    Get out of here...\n\n    You b*****d...",
            "Go...\n\nGet out of here...\n\nYou bastard...",
            "Pergi...\n\nPergi dari sini...\n\nDasar keparat...");
        Add("Go...", "Go...", "Pergi...");
        Add("Stop\u2026  \nI haven\u2019t done anything\u2026  \nWhy are you\u2026?\n",
            "Stop…  \nI haven't done anything…  \nWhy are you…?\n",
            "Berhenti…  \nAku tidak melakukan apa-apa…  \nKenapa kalian…?\n");
        Add("Mercy\u2026  \nMercy\u2026  \nProtect me, oh God\u2026\n",
            "Mercy…  \nMercy…  \nProtect me, oh God…\n",
            "Ampun…  \nAmpun…  \nLindungi aku, ya Tuhan…\n");
        Add("Please... don''t cut my leg anymore...",
            "Please... don't cut my leg anymore...",
            "Tolong... jangan potong kakiku lagi...");
        Add("Please... don't cut my leg anymore...",
            "Please... don't cut my leg anymore...",
            "Tolong... jangan potong kakiku lagi...");
        Add("*sob\u2026 sob\u2026*  \nWhy\u2026 why does it have to be me?",
            "*sob… sob…*  \nWhy… why does it have to be me?",
            "*hiks… hiks…*  \nKenapa… kenapa harus aku?");
        Add("*sob\u2026 sob\u2026*  \nWhy\u2026 why does it have to be me? ",
            "*sob… sob…*  \nWhy… why does it have to be me?",
            "*hiks… hiks…*  \nKenapa… kenapa harus aku?");
        Add("This world has taken me away from you. \nI am gone. Keep me in your heart.",
            "This world has taken me away from you. \nI am gone. Keep me in your heart.",
            "Dunia ini telah merenggutku darimu. \nAku telah tiada. Simpanlah aku di hatimu.");
        Add("Mother, \nmy journey ends here. \nKeep me in your prayers",
            "Mother, \nmy journey ends here. \nKeep me in your prayers",
            "Ibu, \nperjalananku berakhir di sini. \nSertakan aku dalam doamu");
        Add("You are my hope\u2026 my reason. \nI wish I could protect you forever.",
            "You are my hope… my reason. \nI wish I could protect you forever.",
            "Kaulah harapanku… alasanku. \nKuharap aku bisa melindungimu selamanya.");
        Add("Mother,\nI leave this world with your love in my heart. \nForgive my absence.",
            "Mother,\nI leave this world with your love in my heart. \nForgive my absence.",
            "Ibu,\nAku meninggalkan dunia ini dengan cintamu di hatiku. \nMaafkan ketidakhadiranku.");
        Add("If only I could return\u2026 \nI die hoping you will remember me with\n    pride, not sorrow.",
            "If only I could return… \nI die hoping you will remember me with pride, not sorrow.",
            "Kalaulah aku bisa kembali… \nAku mati berharap engkau mengingatku dengan bangga, bukan duka.");
        Add("I have gone\u2026 \nI can no longer return. \nForgive me, my beloved wife.\n    \nTell our children I love them.",
            "I have gone… \nI can no longer return. \nForgive me, my beloved wife.\nTell our children I love them.",
            "Aku telah pergi… \nAku tak bisa kembali lagi. \nMaafkan aku, istriku tercinta.\nKatakan pada anak-anak kita aku mencintai mereka.");
        Add("I die with your name on my lips and your face in my soul.",
            "I die with your name on my lips and your face in my soul.",
            "Aku mati dengan namamu di bibirku dan wajahmu di jiwaku.");
        Add("If you read this, know that I died hoping for peace\u2026 and that I carried\n    your name to the end.",
            "If you read this, know that I died hoping for peace… and that I carried your name to the end.",
            "Jika kau membaca ini, ketahuilah aku mati berharap akan kedamaian… dan aku membawa namamu sampai akhir.");
        Add("My body rests, but my soul still cries for home. Stay strong for me.",
            "My body rests, but my soul still cries for home. Stay strong for me.",
            "Tubuhku beristirahat, namun jiwaku masih merindukan rumah. Tetaplah kuat untukku.");
        Add("I die in silence, beneath shadows of suffering. Remember me, my family.",
            "I die in silence, beneath shadows of suffering. Remember me, my family.",
            "Aku mati dalam hening, di bawah bayang-bayang penderitaan. Ingatlah aku, keluargaku.");
        Add("My child, I could not see you grow.\n\n    Live bravely in my name.",
            "My child, I could not see you grow.\n\nLive bravely in my name.",
            "Anakku, aku tak sempat melihatmu tumbuh dewasa.\n\nHiduplah dengan berani demi namaku.");
        Add("My child, I could not see you grow.", "My child, I could not see you grow.", "Anakku, aku tak sempat melihatmu tumbuh dewasa.");
        Add("Go away from me\u2026  \ndarn it\u2026\n",
            "Go away from me…  \ndamn it…\n",
            "Menjauh dariku…  \nsialan…\n");
    }
}
