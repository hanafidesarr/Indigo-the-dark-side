using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public enum GameLanguage
{
    English = 0,
    Indonesian = 1,
    Japanese = 2
}

public static class LocalizationManager
{
    public const string LANGUAGE_PREF_KEY = "SelectedLanguage";
    public static event Action OnLanguageChanged;

    private static GameLanguage _currentLanguage = GameLanguage.English;
    private static bool _isInitialized = false;

    // Translation entry struct
    public struct TranslationEntry
    {
        public string En;
        public string Id;
        public string Ja;

        public TranslationEntry(string en, string id, string ja = null)
        {
            En = en;
            Id = id;
            Ja = string.IsNullOrEmpty(ja) ? en : ja;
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
            EnsureAllScenesLanguageUI();
        }
    }

    public static void EnsureAllScenesLanguageUI()
    {
        var allTrans = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < allTrans.Length; i++)
        {
            Transform t = allTrans[i];
            if (t == null) continue;
            string tName = t.name;

            // Match Options in MainMenu and Options02 in Sleep_Paralysis and other in-game scenes
            if (tName == "Options" || tName == "Options02" || tName == "Option")
            {
                Transform settings = t.Find("Settings");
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

    public static bool IsEnglish => _currentLanguage == GameLanguage.English;
    public static bool IsIndonesian => _currentLanguage == GameLanguage.Indonesian;
    public static bool IsJapanese => _currentLanguage == GameLanguage.Japanese;

    private static Font _cjkFallbackFont;
    public static Font CJKFallbackFont
    {
        get
        {
            if (_cjkFallbackFont == null)
            {
                string[] fontNames = new string[] 
                { 
                    "Hiragino Sans", 
                    "Meiryo", 
                    "Yu Gothic", 
                    "MS Gothic", 
                    "Noto Sans CJK JP", 
                    "DroidSansFallback", 
                    "Arial" 
                };
                _cjkFallbackFont = Font.CreateDynamicFontFromOSFont(fontNames, 20);
                if (_cjkFallbackFont == null)
                {
                    _cjkFallbackFont = Resources.GetBuiltinResource<Font>("Arial.font");
                }
            }
            return _cjkFallbackFont;
        }
    }

    public static bool ContainsCJK(string text)
    {
        if (string.IsNullOrEmpty(text)) return false;
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if ((c >= 0x3040 && c <= 0x309F) || // Hiragana
                (c >= 0x30A0 && c <= 0x30FF) || // Katakana
                (c >= 0x4E00 && c <= 0x9FAF))   // Kanji
            {
                return true;
            }
        }
        return false;
    }

    public static void EnsureFontForLanguage(Text txt, Font defaultFont = null)
    {
        if (txt == null) return;
        // Only use Japanese CJK font if current language is Japanese AND the text actually contains Japanese characters!
        if (IsJapanese && ContainsCJK(txt.text))
        {
            if (CJKFallbackFont != null && txt.font != CJKFallbackFont)
            {
                txt.font = CJKFallbackFont;
            }
        }
        else
        {
            if (defaultFont != null && txt.font != defaultFont)
            {
                txt.font = defaultFont;
            }
        }
    }

    public static void SetLanguage(GameLanguage language)
    {
        if (_currentLanguage == language && _isInitialized) return;

        _currentLanguage = language;
        PlayerPrefs.SetInt(LANGUAGE_PREF_KEY, (int)language);
        PlayerPrefs.Save();

        OnLanguageChanged?.Invoke();
        AutoLocalizeScene();
    }

    private static void LoadLanguagePreference()
    {
        // Default language is English (0)
        if (PlayerPrefs.HasKey(LANGUAGE_PREF_KEY))
        {
            _currentLanguage = (GameLanguage)PlayerPrefs.GetInt(LANGUAGE_PREF_KEY, (int)GameLanguage.English);
        }
        else
        {
            _currentLanguage = GameLanguage.English;
            PlayerPrefs.SetInt(LANGUAGE_PREF_KEY, (int)GameLanguage.English);
            PlayerPrefs.Save();
        }
    }

    private static string GetStringForCurrentLanguage(TranslationEntry entry)
    {
        switch (_currentLanguage)
        {
            case GameLanguage.Indonesian:
                return entry.Id;
            case GameLanguage.Japanese:
                return entry.Ja;
            case GameLanguage.English:
            default:
                return entry.En;
        }
    }

    public static void RegisterDynamicTranslation(string key, string en, string id, string ja)
    {
        Add(key, en, id, ja);
    }

    public static string GetWithAutoTranslate(string keyOrText, Action<string> onUpdated = null)
    {
        if (HasTranslation(keyOrText))
        {
            return Get(keyOrText);
        }

        AutoTranslateService.Translate(keyOrText, _currentLanguage, result =>
        {
            if (!string.IsNullOrEmpty(result) && result != keyOrText)
            {
                RegisterDynamicTranslation(keyOrText, keyOrText, keyOrText, result);
                onUpdated?.Invoke(result);
            }
        });

        return keyOrText;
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
            return GetStringForCurrentLanguage(entry);
        }

        // 2. Reverse lookup by text (if passed text in EN or ID)
        if (_textToKeyMap.TryGetValue(trimmed, out string mappedKey))
        {
            if (_dictionary.TryGetValue(mappedKey, out entry))
            {
                return GetStringForCurrentLanguage(entry);
            }
        }

        // 3. Normalized newlines lookup (\r\n vs \n)
        string normalized = trimmed.Replace("\r\n", "\n").Replace("\r", "\n");
        if (_dictionary.TryGetValue(normalized, out entry))
        {
            return GetStringForCurrentLanguage(entry);
        }
        if (_textToKeyMap.TryGetValue(normalized, out mappedKey))
        {
            if (_dictionary.TryGetValue(mappedKey, out entry))
            {
                return GetStringForCurrentLanguage(entry);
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

            string nameLower = txt.gameObject.name.ToLower();
            if (nameLower.Contains("printtext") || nameLower.Contains("cutscene"))
            {
                if (IsJapanese)
                {
                    EnsureFontForLanguage(txt);
                }
                else if (HorrorUIThemeManager.BodyHorrorFont != null)
                {
                    txt.font = HorrorUIThemeManager.BodyHorrorFont;
                }
                continue; // Do not alter cutscene printing text components or add LocalizedText
            }

            string current = txt.text?.Trim();
            LocalizedText locComp = txt.GetComponent<LocalizedText>();

            if (locComp != null)
            {
                locComp.UpdateText();
                continue;
            }

            if (!string.IsNullOrEmpty(current) && HasTranslation(current))
            {
                locComp = txt.gameObject.AddComponent<LocalizedText>();
                locComp.SetKey(current);
                txt.text = Get(current, current);
            }
        }

        EnsureAllScenesLanguageUI();
    }

    private static void Add(string key, string english, string indonesian, string japanese = null)
    {
        TranslationEntry entry = new TranslationEntry(english, indonesian, japanese);
        _dictionary[key] = entry;

        // Populate reverse lookup maps for all languages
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
        if (!string.IsNullOrEmpty(japanese))
        {
            string jaTrimmed = japanese.Trim();
            _textToKeyMap[jaTrimmed] = key;
            string jaNorm = jaTrimmed.Replace("\r\n", "\n").Replace("\r", "\n");
            if (!_textToKeyMap.ContainsKey(jaNorm)) _textToKeyMap[jaNorm] = key;
        }
    }

    private static void InitializeDictionary()
    {
        // =====================================================================
        // SLEEP PARALYSIS - INSPECTABLE OBJECTS (Titles & Descriptions)
        // =====================================================================
        Add("EMPLOYMENT TERMINATED",
            "EMPLOYMENT TERMINATED",
            "PEMBERHENTIAN KERJA",
            "解雇通知");
        Add("PEMBERHENTIAN KERJA",
            "EMPLOYMENT TERMINATED",
            "PEMBERHENTIAN KERJA",
            "解雇通知");

        Add("Your employment has been terminated effective immediately.",
            "Your employment has been terminated effective immediately.",
            "Hubungan kerja Anda telah diakhiri dan berlaku efektif segera.",
            "貴殿の雇用は即日をもって終了となりました。");
        Add("Hubungan kerja Anda telah diakhiri dan berlaku efektif segera.",
            "Your employment has been terminated effective immediately.",
            "Hubungan kerja Anda telah diakhiri dan berlaku efektif segera.",
            "貴殿の雇用は即日をもって終了となりました。");

        Add("Photo kenangan",
            "Memorable Photo",
            "Foto Kenangan",
            "思い出の写真");
        Add("Foto Kenangan",
            "Memorable Photo",
            "Foto Kenangan",
            "思い出の写真");
        Add("Memorable Photo",
            "Memorable Photo",
            "Foto Kenangan",
            "思い出の写真");

        Add("2003, photo penuh kenangan.",
            "2003, a photo full of memories.",
            "2003, foto penuh kenangan.",
            "2003年、思い出に満ちた写真。");
        Add("2003, a photo full of memories.",
            "2003, a photo full of memories.",
            "2003, foto penuh kenangan.",
            "2003年、思い出に満ちた写真。");
        Add("2003, foto penuh kenangan.",
            "2003, a photo full of memories.",
            "2003, foto penuh kenangan.",
            "2003年、思い出に満ちた写真。");

        Add("INI TEST",
            "TEST OBJECT",
            "OBJEK UJI COBA",
            "テストオブジェクト");
        Add("TEST OBJECT",
            "TEST OBJECT",
            "OBJEK UJI COBA",
            "テストオブジェクト");

        Add("HANAFI",
            "HANAFI",
            "HANAFI",
            "ハナフィ");

        // =====================================================================
        // SLEEP PARALYSIS - CUTSCENE STEPS, TRIGGERS & MONOLOGUES
        // =====================================================================
        Add("Everything I've done was pointless.",
            "Everything I've done was pointless.",
            "Semua yang kulakukan sia-sia belaka.",
            "私がしてきたことはすべて無駄だった。");
        Add("Everything I’ve done was pointless.",
            "Everything I've done was pointless.",
            "Semua yang kulakukan sia-sia belaka.",
            "私がしてきたことはすべて無駄だった。");
        Add("Semua yang kulakukan sia-sia belaka.",
            "Everything I've done was pointless.",
            "Semua yang kulakukan sia-sia belaka.",
            "私がしてきたことはすべて無駄だった。");

        Add("W-what?",
            "W-what?",
            "A-apa ini?",
            "な、何…？");
        Add("A-apa ini?",
            "W-what?",
            "A-apa ini?",
            "な、何…？");

        Add("SUARA APA ITU< SEPERTINYA DI KAMAR",
            "WHAT WAS THAT SOUND? SEEMS LIKE IT'S IN THE ROOM",
            "SUARA APA ITU, SEPERTINYA DI KAMAR",
            "何の音だ…？ 部屋の中から聞こえる…");
        Add("SUARA APA ITU, SEPERTINYA DI KAMAR",
            "WHAT WAS THAT SOUND? SEEMS LIKE IT'S IN THE ROOM",
            "SUARA APA ITU, SEPERTINYA DI KAMAR",
            "何の音だ…？ 部屋の中から聞こえる…");
        Add("WHAT WAS THAT SOUND? SEEMS LIKE IT'S IN THE ROOM",
            "WHAT WAS THAT SOUND? SEEMS LIKE IT'S IN THE ROOM",
            "SUARA APA ITU, SEPERTINYA DI KAMAR",
            "何の音だ…？ 部屋の中から聞こえる…");

        Add("KENAPA BERHENTI?!",
            "WHY DID IT STOP?!",
            "KENAPA BERHENTI?!",
            "なぜ止まったんだ…？！");
        Add("WHY DID IT STOP?!",
            "WHY DID IT STOP?!",
            "KENAPA BERHENTI?!",
            "なぜ止まったんだ…？！");

        Add("A cat?",
            "A cat?",
            "Seekor kucing?",
            "猫…？");
        Add("Seekor kucing?",
            "A cat?",
            "Seekor kucing?",
            "猫…？");

        Add("Aku mendekati sesuatu...",
            "I'm approaching something...",
            "Aku mendekati sesuatu...",
            "何かに近づいている…");
        Add("I'm approaching something...",
            "I'm approaching something...",
            "Aku mendekati sesuatu...",
            "何かに近づいている…");

        Add("Wait.. where i am..",
            "Wait.. where am I..",
            "Tunggu.. di mana aku..",
            "待って…ここはどこだ…");
        Add("Wait.. where am I..",
            "Wait.. where am I..",
            "Tunggu.. di mana aku..",
            "待って…ここはどこだ…");
        Add("Tunggu.. di mana aku..",
            "Wait.. where am I..",
            "Tunggu.. di mana aku..",
            "待って…ここはどこだ…");

        Add("STEP 1",
            "STEP 1",
            "LANGKAH 1",
            "ステップ 1");
        Add("LANGKAH 1",
            "STEP 1",
            "LANGKAH 1",
            "ステップ 1");

        Add("STEP 2",
            "STEP 2",
            "LANGKAH 2",
            "ステップ 2");
        Add("LANGKAH 2",
            "STEP 2",
            "LANGKAH 2",
            "ステップ 2");

        Add("Rest In Peace",
            "Rest In Peace",
            "Beristirahatlah Dalam Damai",
            "安らかに眠れ");
        Add("Beristirahatlah Dalam Damai",
            "Rest In Peace",
            "Beristirahatlah Dalam Damai",
            "安らかに眠れ");
        Add("Button", "Button", "Tombol", "ボタン");
        Add("Long text", "", "", "");

        // =====================================================================
        // ITEMS & ITEM DESCRIPTIONS (Database & Inventory)
        // =====================================================================
        Add("Eyes Pills", "Eye Pills", "Pil Mata", "目薬");
        Add("Pills for see enemy", "Pills to see enemy", "Pil untuk melihat musuh", "敵を視認できる薬");
        Add("Pil untuk melihat musuh", "Pills to see enemy", "Pil untuk melihat musuh", "敵を視認できる薬");

        Add("Kelas 2A", "Class 2A Key", "Kunci Kelas 2A", "2年A組の鍵");
        Add("Kunci Kelas 2A", "Class 2A Key", "Kunci Kelas 2A", "2年A組の鍵");
        Add("Class 2A Key", "Class 2A Key", "Kunci Kelas 2A", "2年A組の鍵");

        Add("Key for Main Room", "Key for Main Room", "Kunci Ruang Utama", "主室の鍵");
        Add("Kunci Ruang Utama", "Key for Main Room", "Kunci Ruang Utama", "主室の鍵");

        Add("Restroom key", "Restroom Key", "Kunci Toilet", "トイレの鍵");
        Add("Kunci Toilet", "Restroom Key", "Kunci Toilet", "トイレの鍵");

        Add("Key for some door", "Key for some door", "Kunci untuk sebuah pintu", "どこかの扉の鍵");
        Add("Kunci untuk sebuah pintu", "Key for some door", "Kunci untuk sebuah pintu", "どこかの扉の鍵");

        Add("Knife", "Knife", "Pisau", "ナイフ");
        Add("Pisau", "Knife", "Pisau", "ナイフ");

        Add("Fuse Detail", "Fuse Detail", "Komponen Sekering", "ヒューズ部品");
        Add("Komponen Sekering", "Fuse Detail", "Komponen Sekering", "ヒューズ部品");
        Add("Detail of fuse box", "Detail of fuse box", "Bagian dari kotak sekering", "ヒューズボックスの部品");
        Add("Bagian dari kotak sekering", "Detail of fuse box", "Bagian dari kotak sekering", "ヒューズボックスの部品");

        Add("Cutter", "Cutter", "Pemotong", "カッター");
        Add("Pemotong", "Cutter", "Pemotong", "カッター");
        Add("Cutter for wires or chains", "Cutter for wires or chains", "Pemotong kawat atau rantai", "針金や鎖用のカッター");
        Add("Pemotong kawat atau rantai", "Cutter for wires or chains", "Pemotong kawat atau rantai", "針金や鎖用のカッター");

        Add("Security Room Key", "Security Room Key", "Kunci Ruang Keamanan", "警備室の鍵");
        Add("Kunci Ruang Keamanan", "Security Room Key", "Kunci Ruang Keamanan", "警備室の鍵");
        Add("Key for security room door", "Key for security room door", "Kunci pintu ruang keamanan", "警備室のドアの鍵");
        Add("Kunci pintu ruang keamanan", "Key for security room door", "Kunci pintu ruang keamanan", "警備室のドアの鍵");

        Add("Key Bedroom", "Bedroom Key", "Kunci Kamar Tidur", "寝室の鍵");
        Add("Bedroom Key", "Bedroom Key", "Kunci Kamar Tidur", "寝室の鍵");
        Add("Kunci Kamar Tidur", "Bedroom Key", "Kunci Kamar Tidur", "寝室の鍵");

        Add("Key Home 2", "House Key 2", "Kunci Rumah 2", "家の鍵 2");
        Add("House Key 2", "House Key 2", "Kunci Rumah 2", "家の鍵 2");
        Add("Kunci Rumah 2", "House Key 2", "Kunci Rumah 2", "家の鍵 2");

        Add("Key Secret Home", "Secret House Key", "Kunci Rumah Rahasia", "秘密の家の鍵");
        Add("Secret House Key", "Secret House Key", "Kunci Rumah Rahasia", "秘密の家の鍵");
        Add("Kunci Rumah Rahasia", "Secret House Key", "Kunci Rumah Rahasia", "秘密の家の鍵");

        Add("Prison Keys", "Prison Keys", "Kunci Penjara", "牢獄の鍵");
        Add("Kunci Penjara", "Prison Keys", "Kunci Penjara", "牢獄の鍵");

        Add("Morgue Key", "Morgue Key", "Kunci Kamar Mayat", "遺体安置所の鍵");
        Add("Kunci Kamar Mayat", "Morgue Key", "Kunci Kamar Mayat", "遺体安置所の鍵");

        Add("Latern", "Lantern", "Lentera", "ランタン");
        Add("Lantern", "Lantern", "Lentera", "ランタン");
        Add("Lentera", "Lantern", "Lentera", "ランタン");

        // Win text variations
        Add("You are finally free!\n\n    But not your friends\n\n    I'm sorry.",
            "You are finally free!\n\nBut not your friends...\n\nI'm sorry.",
            "Akhirnya kamu bebas!\n\nNamun tidak dengan teman-temanmu...\n\nMaafkan aku.",
            "ついに自由になった！\n\nしかし、友人たちはまだ…\n\nすまない。");
        Add("You are finally free!\n\nBut not your friends\n\nI'm sorry.",
            "You are finally free!\n\nBut not your friends...\n\nI'm sorry.",
            "Akhirnya kamu bebas!\n\nNamun tidak dengan teman-temanmu...\n\nMaafkan aku.",
            "ついに自由になった！\n\nしかし、友人たちはまだ…\n\nすまない。");
        Add("You are finally free!\n\n    But not your friends\n\n    I''m sorry.",
            "You are finally free!\n\nBut not your friends...\n\nI'm sorry.",
            "Akhirnya kamu bebas!\n\nNamun tidak dengan teman-temanmu...\n\nMaafkan aku.",
            "ついに自由になった！\n\nしかし、友人たちはまだ…\n\nすまない。");

        // =====================================================================
        // SLEEP PARALYSIS & IN-GAME DIALOGS & MISSING SCENE STRINGS
        // =====================================================================
        Add("Another part of my life is falling apart.", 
            "Another part of my life is falling apart.", 
            "Satu lagi bagian dari hidupku yang hancur.", 
            "私の人生のまた一部が崩れ去っていく。");
        Add("Satu lagi bagian dari hidupku yang hancur.", 
            "Another part of my life is falling apart.", 
            "Satu lagi bagian dari hidupku yang hancur.", 
            "私の人生のまた一部が崩れ去っていく。");

        Add("GANTENG NYA", 
            "So handsome...", 
            "Gantengnya...", 
            "なんてかっこいいんだろう…");
        Add("Gantengnya...", 
            "So handsome...", 
            "Gantengnya...", 
            "なんてかっこいいんだろう…");

        Add("... aku harap kalian semua baik-baik saja.", 
            "... I hope all of you are okay.", 
            "... aku harap kalian semua baik-baik saja.", 
            "…みんなが無事であることを願っている。");
        Add("... I hope all of you are okay.", 
            "... I hope all of you are okay.", 
            "... aku harap kalian semua baik-baik saja.", 
            "…みんなが無事であることを願っている。");

        Add("I have to get out of here.", 
            "I have to get out of here.", 
            "Aku harus keluar dari sini.", 
            "ここから脱出しなければならない。");
        Add("Aku harus keluar dari sini.", 
            "I have to get out of here.", 
            "Aku harus keluar dari sini.", 
            "ここから脱出しなければならない。");

        Add("'You are finally free!", 
            "You are finally free!", 
            "Akhirnya kamu bebas!", 
            "ついに自由の身になった！");

        // =====================================================================
        // MAIN MENU - GENERAL BUTTONS & LABELS
        // =====================================================================
        Add("PLAY", "PLAY", "MAIN", "プレイ");
        Add("Play", "Play", "Main", "プレイ");
        Add("MAIN", "PLAY", "MAIN", "プレイ");
        Add("Main", "Play", "Main", "プレイ");
        Add("BACK", "BACK", "KEMBALI", "戻る");
        Add("Back", "Back", "Kembali", "戻る");
        Add("KEMBALI", "BACK", "KEMBALI", "戻る");
        Add("Kembali", "Back", "Kembali", "戻る");
        Add("OPTIONS", "OPTIONS", "PENGATURAN", "設定");
        Add("Options", "Options", "Pengaturan", "設定");
        Add("SETTING", "SETTING", "PENGATURAN", "設定");
        Add("Settings", "Settings", "Pengaturan", "設定");
        Add("PENGATURAN", "SETTINGS", "PENGATURAN", "設定");
        Add("Pengaturan", "Settings", "Pengaturan", "設定");
        Add("EXIT", "EXIT", "KELUAR", "終了");
        Add("Exit", "Exit", "Keluar", "終了");
        Add("KELUAR", "EXIT", "KELUAR", "終了");
        Add("Keluar", "Exit", "Keluar", "終了");
        Add("APPLY", "APPLY", "TERAPKAN", "適用");
        Add("Apply", "Apply", "Terapkan", "適用");
        Add("TERAPKAN", "APPLY", "TERAPKAN", "適用");
        Add("Terapkan", "Apply", "Terapkan", "適用");
        Add("CANCEL", "CANCEL", "BATAL", "キャンセル");
        Add("Cancel", "Cancel", "Batal", "キャンセル");
        Add("BATAL", "CANCEL", "BATAL", "キャンセル");
        Add("Batal", "Cancel", "Batal", "キャンセル");
        Add("BUY", "BUY", "BELI", "購入");
        Add("Buy", "Buy", "Beli", "購入");
        Add("BELI", "BUY", "BELI", "購入");
        Add("Beli", "Buy", "Beli", "購入");
        Add("CLEAR", "CLEAR", "HAPUS", "クリア");
        Add("Clear", "Clear", "Hapus", "クリア");
        Add("HAPUS", "CLEAR", "HAPUS", "クリア");
        Add("Hapus", "Clear", "Hapus", "クリア");
        Add("CONTINUE", "CONTINUE", "LANJUTKAN", "続ける");
        Add("Continue", "Continue", "Lanjutkan", "続ける");
        Add("LANJUTKAN", "CONTINUE", "LANJUTKAN", "続ける");
        Add("Lanjutkan", "Continue", "Lanjutkan", "続ける");
        Add("SAVED!", "SAVED!", "TERSIMPAN!", "保存完了！");
        Add("TERSIMPAN!", "SAVED!", "TERSIMPAN!", "保存完了！");
        Add("Volume", "Volume", "Volume", "音量");
        Add("VOLUME", "Volume", "Volume", "音量");
        Add("Sensitivity", "Sensitivity", "Sensitivitas", "感度");
        Add("SENSITIVITY", "Sensitivity", "Sensitivitas", "感度");
        Add("Sensitivitas", "Sensitivity", "Sensitivitas", "感度");
        Add("SENSITIVITAS", "Sensitivity", "Sensitivitas", "感度");
        Add("CONTROLS", "Controls", "Kontrol", "操作");
        Add("Controls", "Controls", "Kontrol", "操作");
        Add("KONTROL", "Controls", "Kontrol", "操作");
        Add("Kontrol", "Controls", "Kontrol", "操作");
        Add("JOYSTICK", "Joystick", "Joystick", "ジョイスティック");
        Add("Joystick", "Joystick", "Joystick", "ジョイスティック");
        Add("TOUCHPAD", "Touchpad", "Touchpad", "タッチパッド");
        Add("Touchpad", "Touchpad", "Touchpad", "タッチパッド");
        Add("LANGUAGE", "LANGUAGE", "BAHASA", "言語");
        Add("Language", "Language", "Bahasa", "言語");
        Add("BAHASA", "LANGUAGE", "BAHASA", "言語");
        Add("Bahasa", "Language", "Bahasa", "言語");
        Add("English", "English", "Bahasa Inggris", "英語");
        Add("Indonesian", "Indonesian", "Bahasa Indonesia", "インドネシア語");
        Add("Level", "Level", "Level", "ステージ");
        Add("Enemy", "Enemy", "Musuh", "敵");
        Add("Musuh", "Enemy", "Musuh", "敵");
        Add("Level Description", "Level Description", "Deskripsi Level", "ステージ説明");
        Add("Enemy Description", "Enemy Description", "Deskripsi Musuh", "敵の説明");
        Add("Title", "Settings", "Pengaturan", "設定");

        // Pause Menu & In-Game Screens
        Add("Main Menu", "Main Menu", "Menu Utama", "メインメニュー");
        Add("Menu Utama", "Main Menu", "Menu Utama", "メインメニュー");

        // =====================================================================
        // MAIN MENU - POPUPS & CONFIRMATIONS
        // =====================================================================
        Add("Not enough XP!", "Not enough XP!", "XP tidak cukup!", "XPが足りません！");
        Add("XP tidak cukup!", "Not enough XP!", "XP tidak cukup!", "XPが足りません！");
        Add("Buy this level ?", "Buy this level ?", "Beli level ini?", "このステージを購入しますか？");
        Add("Beli level ini?", "Buy this level ?", "Beli level ini?", "このステージを購入しますか？");
        Add("Buy this enemy mode ?", "Buy this enemy mode ?", "Beli mode musuh ini?", "この敵モードを購入しますか？");
        Add("Beli mode musuh ini?", "Buy this enemy mode ?", "Beli mode musuh ini?", "この敵モードを購入しますか？");
        Add("Clear all game proggres? (XP, Buys and other)", "Clear all game progress? (XP, Purchases and other)", "Hapus semua progres game? (XP, Pembelian, dll)", "ゲームの全進行状況をリセットしますか？（XP、購入データなど）");
        Add("Hapus semua progres game? (XP, Pembelian, dll)", "Clear all game progress? (XP, Purchases and other)", "Hapus semua progres game? (XP, Pembelian, dll)", "ゲームの全進行状況をリセットしますか？（XP、購入データなど）");
        Add("WARNING!", "WARNING!", "PERINGATAN!", "警告！");
        Add("PERINGATAN!", "WARNING!", "PERINGATAN!", "警告！");
        Add("WARNING_DESC", "This game contains horror content, intense scenes, and blood. It is not recommended for children, individuals with heart conditions, or those who are easily startled. Please play responsibly.", "Game ini mengandung konten horor, adegan menegangkan, dan darah. Tidak disarankan untuk anak-anak, penderita penyakit jantung, atau mereka yang mudah terkejut. Harap bermain dengan bijak.", "このゲームにはホラー表現、ショッキングなシーン、流血描写が含まれています。心臓の弱い方、お子様、驚きやすい方のご利用はお控えください。");
        Add("This game contains horror content, intense scenes, and blood.\n\n    It\n    is not recommended for children, individuals with heart conditions, or those\n    who are easily startled. Please play responsibly.", "This game contains horror content, intense scenes, and blood.\n\nIt is not recommended for children, individuals with heart conditions, or those who are easily startled. Please play responsibly.", "Game ini mengandung konten horor, adegan menegangkan, dan darah.\n\nTidak disarankan untuk anak-anak, penderita penyakit jantung, atau mereka yang mudah terkejut. Harap bermain dengan bijak.", "このゲームにはホラー表現、ショッキングなシーン、流血描写が含まれています。\n\n心臓の弱い方、お子様、驚きやすい方のご利用はお控えください。");
        Add("This game contains horror content, intense scenes, and blood.", "This game contains horror content, intense scenes, and blood.", "Game ini mengandung konten horor, adegan menegangkan, dan darah.", "このゲームにはホラー表現、ショッキングなシーン、流血描写が含まれています。\n\n心臓の弱い方、お子様、驚きやすい方のご利用はお控えください。");
        Add("Please leave a review.\n\n    so this game will stay exist and be updated.", "Please leave a review.\n\nSo this game will stay exist and be updated.", "Harap berikan ulasan.\n\nAgar game ini tetap ada dan terus diperbarui.", "ゲームの存続と今後のアップデートのために、ぜひレビューをお願いします。");
        Add("Please leave a review.", "Please leave a review.", "Harap berikan ulasan.", "レビューをお願いします。");
        Add("YOU_COLLECT_PICTURES", "You collected {0} pictures!", "Kamu mengumpulkan {0} foto!", "写真を{0}枚集めました！");
        Add("You collect 10 pictures!", "You collected 10 pictures!", "Kamu mengumpulkan 10 foto!", "写真を10枚集めました！");
        Add("Kamu mengumpulkan 10 foto!", "You collected 10 pictures!", "Kamu mengumpulkan 10 foto!", "写真を10枚集めました！");
        Add("Prepare...", "Prepare...", "Menyiapkan...", "準備中...");
        Add("Menyiapkan...", "Prepare...", "Menyiapkan...", "準備中...");
        Add("Failed Connect to server for update", "Failed to connect to server for update", "Gagal terhubung ke server untuk pembaruan", "更新サーバーへの接続に失敗しました");
        Add("Gagal terhubung ke server untuk pembaruan", "Failed to connect to server for update", "Gagal terhubung ke server untuk pembaruan", "更新サーバーへの接続に失敗しました");
        Add("Checking Assets: ", "Checking Assets: ", "Memeriksa Aset: ", "アセット確認中: ");
        Add("Memeriksa Aset: ", "Checking Assets: ", "Memeriksa Aset: ", "アセット確認中: ");

        // =====================================================================
        // LEVEL NAMES & DESCRIPTIONS
        // =====================================================================
        Add("RS. BMC", "RS. BMC", "RS. BMC", "BMC病院");
        Add("DEMO", "DEMO", "DEMO", "デモ");
        Add("DEMO ", "DEMO", "DEMO", "デモ");
        Add("Tumbal", "Tumbal", "Tumbal", "生贄（トゥンバル）");
        Add("Gua Jepang", "Gua Jepang", "Gua Jepang", "日本軍の洞窟");
        Add("Kampung Gajah", "Kampung Gajah", "Kampung Gajah", "象の村（カンポン・ガジャ）");
        Add("Sleep Paralysis", "Sleep Paralysis", "Ketindihan (Sleep Paralysis)", "金縛り（スリープ・パラリシス）");
        Add("COMMING SOON", "COMING SOON", "SEGERA HADIR", "近日公開");
        Add("COMING SOON", "COMING SOON", "SEGERA HADIR", "近日公開");
        Add("SEGERA HADIR", "COMING SOON", "SEGERA HADIR", "近日公開");
        Add("SORRY, THIS STILL ON DEVELOPMENT", "SORRY, THIS IS STILL UNDER DEVELOPMENT", "MAAF, TAHAP INI MASIH DALAM PENGEMBANGAN", "申し訳ありません、現在開発中です");
        Add("MAAF, TAHAP INI MASIH DALAM PENGEMBANGAN", "SORRY, THIS IS STILL UNDER DEVELOPMENT", "MAAF, TAHAP INI MASIH DALAM PENGEMBANGAN", "申し訳ありません、現在開発中です");

        // =====================================================================
        // ENEMY NAMES & DESCRIPTIONS
        // =====================================================================
        Add("Kuntilanak", "Kuntilanak", "Kuntilanak", "クンティラナック");
        Add("The corpse of a woman who has risen from the dead and now wanders in search of the living in order to subdue his hunger!", "The corpse of a woman who has risen from the dead and now wanders in search of the living in order to subdue her hunger!", "Mayat seorang wanita yang bangkit dari kematian dan kini berkeliaran mencari orang hidup untuk meredakan rasa laparnya!", "死から蘇り、飢えを満たすために生者を求めて彷徨う女性の遺体！");
        Add("Genderwo", "Genderuwo", "Genderuwo", "ガンダルウォ");
        Add("Genderuwo", "Genderuwo", "Genderuwo", "ガンダルウォ");
        Add("A disgusting creature that apparently was once a patient in a hospital, but now it devours corpses and everyone it meets on its way!", "A disgusting creature that apparently was once a patient in a hospital, but now it devours corpses and everyone it meets on its way!", "Makhluk menjijikkan yang konon dulunya pasien rumah sakit, namun kini memangsa mayat dan siapa saja yang ditemuinya!", "かつて病院の患者だったと言われる忌まわしき怪物。行き交う死体や人間を食らい尽くす！");
        Add("Double horror", "Double Horror", "Teror Ganda (Double Horror)", "ダブルホラー");
        Add("Two monsters, one way out!", "Two monsters, one way out!", "Dua monster, satu jalan keluar!", "2体の怪物、脱出口は1つ！");

        // =====================================================================
        // DIFFICULTY MODES
        // =====================================================================
        Add("Easy", "Easy", "Mudah", "簡単");
        Add("Mudah", "Easy", "Mudah", "簡単");
        Add("Normal", "Normal", "Normal", "普通");
        Add("Hard", "Hard", "Sulit", "難しい");
        Add("Sulit", "Hard", "Sulit", "難しい");
        Add("DIFF_EASY_DESC", "- Enemy Speed: Slow\n- Enemy See Distance: 10\n- Enemy FOV: Small\n- XP: * 0.5", "- Kecepatan Musuh: Lambat\n- Jarak Pandang Musuh: 10\n- Sudut Pandang Musuh: Sempit\n- XP: * 0.5", "- 敵の速度: 遅い\n- 敵の視認距離: 10\n- 敵の視界: 狭い\n- 獲得XP: ×0.5");
        Add("DIFF_NORMAL_DESC", "- Enemy Speed: Normal\n- Enemy See Distance: 20\n- Enemy FOV: Normal\n- XP: * 1.5", "- Kecepatan Musuh: Sedang\n- Jarak Pandang Musuh: 20\n- Sudut Pandang Musuh: Normal\n- XP: * 1.5", "- 敵の速度: 普通\n- 敵の視認距離: 20\n- 敵の視界: 普通\n- 獲得XP: ×1.5");
        Add("DIFF_HARD_DESC", "- Enemy Speed: Fast\n- Enemy See Distance: 30\n- Enemy FOV: Large\n- XP: * 2.0", "- Kecepatan Musuh: Cepat\n- Jarak Pandang Musuh: 30\n- Sudut Pandang Musuh: Luas\n- XP: * 2.0", "- 敵の速度: 速い\n- 敵の視認距離: 30\n- 敵の視界: 広い\n- 獲得XP: ×2.0");

        Add("- Enemy Speed: Slow\n\n    - Enemy See Distance: 10\n\n    - Enemy FOV: Small\n\n    - XP: * 0.5", "- Enemy Speed: Slow\n\n- Enemy See Distance: 10\n\n- Enemy FOV: Small\n\n- XP: * 0.5", "- Kecepatan Musuh: Lambat\n\n- Jarak Pandang Musuh: 10\n\n- Sudut Pandang Musuh: Sempit\n\n- XP: * 0.5", "- 敵の速度: 遅い\n- 敵の視認距離: 10\n- 敵の視界: 狭い\n- 獲得XP: ×0.5");
        Add("- Enemy Speed: Midle\n\n    - Enemy See Distance: 20\n\n    - Enemy FOV: Normal\n\n    - XP: * 1.5", "- Enemy Speed: Middle\n\n- Enemy See Distance: 20\n\n- Enemy FOV: Normal\n\n- XP: * 1.5", "- Kecepatan Musuh: Sedang\n\n- Jarak Pandang Musuh: 20\n\n- Sudut Pandang Musuh: Normal\n\n- XP: * 1.5", "- 敵の速度: 普通\n- 敵の視認距離: 20\n- 敵の視界: 普通\n- 獲得XP: ×1.5");
        Add("- Enemy Speed: Fast\n\n    - Enemy See Distance: 30\n\n    - Enemy FOV: Large\n\n    - XP: * 2.0", "- Enemy Speed: Fast\n\n- Enemy See Distance: 30\n\n- Enemy FOV: Large\n\n- XP: * 2.0", "- Kecepatan Musuh: Cepat\n\n- Jarak Pandang Musuh: 30\n\n- Sudut Pandang Musuh: Luas\n\n- XP: * 2.0", "- 敵の速度: 速い\n- 敵の視認距離: 30\n- 敵の視界: 広い\n- 獲得XP: ×2.0");

        // =====================================================================
        // IN-GAME HUD, PAUSE, GAMEOVER & WIN SCREENS
        // =====================================================================
        Add("End Game?", "End Game?", "Keluar Game?", "ゲームを終了しますか？");
        Add("Keluar Game?", "End Game?", "Keluar Game?", "ゲームを終了しますか？");
        Add("Yes", "Yes", "Ya", "はい");
        Add("Ya", "Yes", "Ya", "はい");
        Add("NO", "No", "Tidak", "いいえ");
        Add("No", "No", "Tidak", "いいえ");
        Add("Tidak", "No", "Tidak", "いいえ");
        Add("Touchpad", "Touchpad", "Touchpad", "タッチパッド");
        Add("Joystick", "Joystick", "Joystick", "ジョイスティック");
        Add("You Die!", "You Died!", "Kamu Telah Mati!", "死亡しました！");
        Add("You is Die!", "You Died!", "Kamu Telah Mati!", "死亡しました！");
        Add("Kamu Mati!", "You Died!", "Kamu Telah Mati!", "死亡しました！");
        Add("Kamu Telah Mati!", "You Died!", "Kamu Telah Mati!", "死亡しました！");
        Add("You Lose!", "You Died!", "Kamu Telah Mati!", "死亡しました！");
        Add("You Escape!", "You Escaped!", "Kamu Berhasil Kabur!", "脱出成功！");
        Add("Kamu Berhasil Kabur!", "You Escaped!", "Kamu Berhasil Kabur!", "脱出成功！");
        Add("You Free now", "You Are Free!", "Kamu Berhasil Kabur!", "脱出成功！");
        Add("Kamu Bebas", "You Are Free!", "Kamu Berhasil Kabur!", "脱出成功！");
        Add("You are finally free!", "You are finally free!", "Akhirnya kamu bebas!", "ついに自由の身になった！");
        Add("Akhirnya kamu bebas!", "You are finally free!", "Akhirnya kamu bebas!", "ついに自由の身になった！");
        Add("You are finally free!\n\n    But not your friends\n\n    I", "You are finally free!\n\nBut not your friends...", "Akhirnya kamu bebas!\n\nNamun tidak teman-temanmu...", "ついに自由になった！\n\nしかし、友人たちはまだ…");
        Add("Please adjust sensitivity in Back > Options > Sensitivity", "Please adjust sensitivity in Back > Options > Sensitivity", "Silakan atur sensitivitas di Kembali > Pengaturan > Sensitivitas", "戻る > 設定 > 感度 で調整してください");
        Add("You need show ads for get more pills", "Watch an ad to get more Eye Pills", "Tonton iklan untuk mendapatkan pil mata tambahan", "広告を視聴して目薬を追加獲得");
        Add("You need show ads for get more stamina", "Watch an ad to get more stamina", "Tonton iklan untuk mendapatkan stamina tambahan", "広告を視聴してスタミナを回復");
        Add("Show Ads", "Watch Ad", "Tonton Iklan", "広告を見る");
        Add("Tonton Iklan", "Watch Ad", "Tonton Iklan", "広告を見る");
        Add("Loading", "Loading...", "Memuat...", "読み込み中...");
        Add("Loading...", "Loading...", "Memuat...", "読み込み中...");
        Add("Memuat...", "Loading...", "Memuat...", "読み込み中...");
        Add("Left_Wing_Morgue", "Left Wing Morgue", "Kamar Mayat Sayap Kiri", "左翼安置所");

        // =====================================================================
        // IN-GAME TIPS & PROMPTS (GameControll.cs)
        // =====================================================================
        Add("TIP_YOU_NEED", "You need ", "Kamu membutuhkan ", "必要なアイテム: ");
        Add("TIP_DOOR_DAMAGED", "Door Damaged!", "Pintu Rusak!", "ドアが壊れている！");
        Add("TIP_FIND_PAPERS", "You need to find all the papers before leaving!", "Kamu harus menemukan semua kertas sebelum pergi!", "脱出する前にすべての紙を見つける必要がある！");
        Add("TIP_USE", "Use ", "Gunakan ", "使用: ");
        Add("TIP_NO_POWER", "No power!", "Tidak ada aliran listrik!", "電源がありません！");
        Add("TIP_PICKED_UP", "You picked up ", "Kamu mengambil ", "入手: ");
        Add("CAMERA", "Camera", "Kamera", "カメラ");

        Add("Door Damaged!", "Door Damaged!", "Pintu Rusak!", "ドアが壊れている！");
        Add("Pintu Rusak!", "Door Damaged!", "Pintu Rusak!", "ドアが壊れている！");
        Add("You need to find all the papers before leaving!", "You need to find all the papers before leaving!", "Kamu harus menemukan semua kertas sebelum pergi!", "脱出する前にすべての紙を見つける必要がある！");
        Add("Kamu harus menemukan semua kertas sebelum pergi!", "You need to find all the papers before leaving!", "Kamu harus menemukan semua kertas sebelum pergi!", "脱出する前にすべての紙を見つける必要がある！");
        Add("No power!", "No power!", "Tidak ada aliran listrik!", "電源がありません！");
        Add("Tidak ada aliran listrik!", "No power!", "Tidak ada aliran listrik!", "電源がありません！");

        // =====================================================================
        // ITEM NAMES
        // =====================================================================
        Add("Key", "Key", "Kunci", "鍵");
        Add("Key 1", "Key 1", "Kunci 1", "鍵 1");
        Add("Key 2", "Key 2", "Kunci 2", "鍵 2");
        Add("Key 3", "Key 3", "Kunci 3", "鍵 3");
        Add("Master Key", "Master Key", "Kunci Utama", "マスターキー");
        Add("Crowbar", "Crowbar", "Linggis", "バール");
        Add("Flashlight", "Flashlight", "Senter", "懐中電灯");
        Add("Pills", "Eye Pills", "Pil Mata", "目薬");
        Add("Eye Pills", "Eye Pills", "Pil Mata", "目薬");
        Add("Battery", "Battery", "Baterai", "電池");

        // =====================================================================
        // CUTSCENES, NARRATIVES & MONOLOGUES
        // =====================================================================
        Add("The patient’s condition is still critical.", "The patient's condition is still critical.", "Kondisi pasien masih kritis.", "患者の状態は依然として危険です。");
        Add("The patient's condition is still critical.", "The patient's condition is still critical.", "Kondisi pasien masih kritis.", "患者の状態は依然として危険です。");
        Add("Quick, bring the defibrillator!", "Quick, bring the defibrillator!", "Cepat, bawa defibrilatornya!", "早く、除細動器を持ってきて！");
        Add("Stay calm, sir. You’re going to be okay.", "Stay calm, sir. You're going to be okay.", "Tetap tenang, Pak. Anda akan baik-baik saja.", "落ち着いてください。大丈夫ですから。");
        Add("Stay calm, sir. You're going to be okay.", "Stay calm, sir. You're going to be okay.", "Tetap tenang, Pak. Anda akan baik-baik saja.", "落ち着いてください。大丈夫ですから。");
        Add("Apa aku sudah mati?", "Am I already dead?", "Apa aku sudah mati?", "俺はもう死んでいるのか？");
        Add("Am I already dead?", "Am I already dead?", "Apa aku sudah mati?", "俺はもう死んでいるのか？");
        Add("APA ITUUU??", "WHAT IS THAT??", "APA ITU??", "あれは何だ！？");
        Add("WHAT IS THAT??", "WHAT IS THAT??", "APA ITU??", "あれは何だ！？");
        Add("Ah leganya", "Ah.. what a relief", "Ah.. leganya", "ああ…すっきりした");
        Add("ah.. leganya", "Ah.. what a relief", "ah.. leganya", "ああ…すっきりした");
        Add("Ah.. what a relief", "Ah.. what a relief", "ah.. leganya", "ああ…すっきりした");
        Add("Ah.. Dimana ini..", "Ah.. Where is this..", "Ah.. Di mana ini..", "ああ…ここはどこだ…");
        Add("Ah.. Where is this..", "Ah.. Where is this..", "Ah.. Di mana ini..", "ああ…ここはどこだ…");
        Add("... TIDAKKKK", "... NOOOO!", "... TIDAAAK!", "…いやあああ！");
        Add("... NOOOO!", "... NOOOO!", "... TIDAAAK!", "…いやあああ！");
        Add("REWARD_STAMINA_DESC", "Watch an ad to get extra stamina!", "Tonton iklan untuk mendapatkan stamina tambahan!", "広告を視聴してスタミナを回復！");
        Add("REWARD_EYEPILLS_DESC", "Watch an ad to get Eye Pills!", "Tonton iklan untuk mendapatkan Pil Mata!", "広告を視聴して目薬を獲得！");

        // PROLOGUE CUTSCENES (GameControll.cs)
        Add("There's a hidden mystery within this clinic. Screams and shouts can be heard all the way to the end of the room. As an indigo, such things are commonplace. But the story here is very different. It's darker and... murkier.", "There's a hidden mystery within this clinic. Screams and shouts can be heard all the way to the end of the room. As an indigo, such things are commonplace. But the story here is very different. It's darker and... murkier.", "Ada misteri tersembunyi di dalam klinik ini. Jeritan dan teriakan terdengar sampai ke ujung ruangan. Sebagai seorang indigo, hal-hal seperti itu sudah biasa. Namun cerita di sini sangat berbeda. Jauh lebih kelam dan... mengerikan.", "この診療所には隠された謎がある。部屋の奥まで悲鳴と叫び声が響き渡る。霊感を持つ者にとって、そんなことは日常茶飯事だ。だが、ここの物語は全く違う。もっと暗く…そして陰惨だ。");

        Add("Bandung, 12 april 2003\n\nMy classmates disappeared one by one, throwing the whole school into chaos.\nAt the same time, I keep having the same nightmare — watching each of my friends die before my eyes.\nAnd now I'm here,\nin a place I don't even recognize.\nMaybe it's my turn. I have to survive...\nor it's all over.", 
            "Bandung, April 12, 2003\n\nMy classmates disappeared one by one, throwing the whole school into chaos.\nAt the same time, I keep having the same nightmare — watching each of my friends die before my eyes.\nAnd now I'm here,\nin a place I don't even recognize.\nMaybe it's my turn. I have to survive...\nor it's all over.", 
            "Bandung, 12 April 2003\n\nTeman-teman sekelasku menghilang satu per satu, membuat seisi sekolah gempar.\nPada saat yang sama, aku terus mengalami mimpi buruk yang sama — menyaksikan teman-temanku mati di depan mataku.\nDan sekarang aku berada di sini,\ndi tempat yang bahkan tidak kukenal.\nMungkin giliranku. Aku harus bertahan hidup...\natau semuanya berakhir.", 
            "バンドン、2003年4月12日\n\nクラスメイトが一人また一人と姿を消し、学校中が混乱に陥った。\nそれと同時に、私は同じ悪夢を見続けている――友人たちが目の前で死んでいく夢を。\nそして今、私は見知らぬ場所に立っている。\n次は私の番かもしれない。生き残らなければ…\nさもなければ、すべてが終わる。");

        Add("Bandung, 12 april 2003\n\nMy classmates disappeared one by one, throwing the whole school into chaos.\nAt the same time, I keep having the same nightmare — watching each of my friends die before my eyes.\nAnd now I'm here,", "Bandung, April 12, 2003\n\nMy classmates disappeared one by one, throwing the whole school into chaos.\nAt the same time, I keep having the same nightmare — watching each of my friends die before my eyes.\nAnd now I'm here,", "Bandung, 12 April 2003\n\nTeman-teman sekelasku menghilang satu per satu, membuat seisi sekolah gempar.\nPada saat yang sama, aku terus mengalami mimpi buruk yang sama — menyaksikan teman-temanku mati di depan mataku.\nDan sekarang aku berada di sini,", "バンドン、2003年4月12日\n\nクラスメイトが一人また一人と姿を消し、学校中が混乱に陥った。\nそれと同時に、私は同じ悪夢を見続けている――友人たちが目の前で死んでいく夢を。\nそして今、私はここにいる。");

        Add("Bandung, 1943\n\n\nA dark history of the suffering of the Indonesian people at that time.\n\nMen destined to suffer. Few were able to \"go home,\" but many more remained trapped, even after their deaths.\n\n\nYour task now is to free them by gathering all their wishes, memories, and regrets on a single piece of paper and avoid the dangerous entity born of their revenge and anger.", "Bandung, 1943\n\n\nA dark history of the suffering of the Indonesian people at that time.\n\nMen destined to suffer. Few were able to \"go home,\" but many more remained trapped, even after their deaths.\n\n\nYour task now is to free them by gathering all their wishes, memories, and regrets on a single piece of paper and avoid the dangerous entity born of their revenge and anger.", "Bandung, 1943\n\n\nSejarah kelam penderitaan rakyat Indonesia di masa itu.\n\nOrang-orang yang ditakdirkan menderita. Sedikit yang mampu \"pulang\", namun jauh lebih banyak yang tetap terperangkap, bahkan setelah kematian mereka.\n\n\nTugasmu sekarang adalah membebaskan mereka dengan mengumpulkan semua harapan, kenangan, dan penyesalan mereka di selembar kertas serta menghindari entitas berbahaya yang lahir dari dendam dan amarah mereka.", "バンドン、1943年\n\n当時インドネシアの人々が耐え忍んだ暗黒の苦難の歴史。\n\n苦しむことを運命づけられた人々。「帰還」できた者はごくわずかで、死してなお囚われ続けた者が数多くいた。\n\n\nあなたの任務は、一枚の紙に彼らの願い、記憶、無念を集めて魂を解放し、彼らの復讐と怒りから生まれた危険な怨霊を退けることだ。");

        Add("I woke up in this place. It seems to be a hospital or a morgue. I find a note next to me, which said - \"Follow the pictures.\" I think I should collect them all and find out what's going on here!", "I woke up in this place. It seems to be a hospital or a morgue. I find a note next to me, which said - \"Follow the pictures.\" I think I should collect them all and find out what's going on here!", "Aku terbangun di tempat ini. Tampaknya seperti rumah sakit atau kamar mayat. Aku menemukan catatan di sebelahku yang berbunyi - \"Ikuti foto-foto itu.\" Kurasa aku harus mengumpulkan semuanya dan mencari tahu apa yang sebenarnya terjadi di sini!", "この場所で目を覚ました。病院か遺体安置所のようだ。隣に置かれた手紙には「写真を辿れ」と書かれていた。すべて集めて、ここで何が起きているのか突き止めなければ！");

        // ASSET BUNDLE / DOWNLOADER STRINGS
        Add("OFFLINE_LOADING_LOCAL", "Offline mode. Loading local data...", "Mode offline. Memuat data lokal...", "オフラインモード。ローカルデータを読み込んでいます...");
        Add("DOWNLOADING", "Downloading: ", "Mengunduh: ", "ダウンロード中: ");
        Add("DOWNLOAD_FAILED", "Download failed.", "Pengunduhan gagal.", "ダウンロード失敗。");
        Add("FAILED_LOAD_SCENE", "Failed to load scene.", "Gagal memuat scene.", "シーンの読み込みに失敗しました。");
        Add("ASSET_BUNDLE_CORRUPT", "Asset bundle corrupt.", "Asset bundle rusak.", "アセットバンドルが破損しています。");

        // =====================================================================
        // PICTURE NOTES / LETTERS LORE
        // =====================================================================
        Add("It hurts so much...\n\n    It hurts...\n\n    It huuuurts...", "It hurts so much...\n\nIt hurts...\n\nIt hurts...", "Sakit sekali...\n\nSakit...\n\nSaaakiiit...", "痛い…とても痛い…\n\n痛い…\n\n痛いよおおお…");
        Add("It hurts so much...", "It hurts so much...", "Sakit sekali...", "痛い…とても痛い…");
        Add("Who are you?\n\n    Let go of me!\n\n    Let me go!", "Who are you?\n\nLet go of me!\n\nLet me go!", "Siapa kamu?\n\nLepaskan aku!\n\nLepaskan aku!", "誰だ？\n\n離せ！\n\n放してくれ！");
        Add("Who are you?", "Who are you?", "Siapa kamu?", "お前は誰だ？");
        Add("Don''t do that again...\n\n    It hurts so much...", "Don't do that again...\n\nIt hurts so much...", "Jangan lakukan itu lagi...\n\nIni sangat sakit...", "もうやめてくれ…\n\nすごく痛いんだ…");
        Add("Don't do that again...", "Don't do that again...", "Jangan lakukan itu lagi...", "もうやめてくれ…");
        Add("Why? \nHave I done something wrong?\nPlease\u2014get me out...\n", "Why? \nHave I done something wrong?\nPlease—get me out...\n", "Kenapa? \nApa aku melakukan kesalahan?\nTolong—keluarkan aku...\n", "どうして？\n僕が何か悪いことをしたの？\nお願い、ここから出して…\n");
        Add("Go...\n\n    Get out of here...\n\n    You b*****d...", "Go...\n\nGet out of here...\n\nYou bastard...", "Pergi...\n\nPergi dari sini...\n\nDasar keparat...", "行け…\n\nここから出て行け…\n\nこの野郎…");
        Add("Go...", "Go...", "Pergi...", "行け…");
        Add("Stop\u2026  \nI haven\u2019t done anything\u2026  \nWhy are you\u2026?\n", "Stop…  \nI haven't done anything…  \nWhy are you…?\n", "Berhenti…  \nAku tidak melakukan apa-apa…  \nKenapa kalian…?\n", "やめて…\n何もしてないのに…\nどうして…？\n");
        Add("Mercy\u2026  \nMercy\u2026  \nProtect me, oh God\u2026\n", "Mercy…  \nMercy…  \nProtect me, oh God…\n", "Ampun…  \nAmpun…  \nLindungi aku, ya Tuhan…\n", "お慈悲を…\nお慈悲を…\n神よ、私をお守りください…\n");
        Add("Please... don''t cut my leg anymore...", "Please... don't cut my leg anymore...", "Tolong... jangan potong kakiku lagi...", "お願いだから…もう足を切らないで…");
        Add("Please... don't cut my leg anymore...", "Please... don't cut my leg anymore...", "Tolong... jangan potong kakiku lagi...", "お願いだから…もう足を切らないで…");
        Add("*sob\u2026 sob\u2026*  \nWhy\u2026 why does it have to be me?", "*sob… sob…*  \nWhy… why does it have to be me?", "*hiks… hiks…*  \nKenapa… kenapa harus aku?", "（しくしく…）\nどうして…どうして私なの？");
        Add("*sob\u2026 sob\u2026*  \nWhy\u2026 why does it have to be me? ", "*sob… sob…*  \nWhy… why does it have to be me?", "*hiks… hiks…*  \nKenapa… kenapa harus aku?", "（しくしく…）\nどうして…どうして私なの？");
        Add("This world has taken me away from you. \nI am gone. Keep me in your heart.", "This world has taken me away from you. \nI am gone. Keep me in your heart.", "Dunia ini telah merenggutku darimu. \nAku telah tiada. Simpanlah aku di hatimu.", "この世界は私をあなたから引き離してしまった。\n私はもう逝ってしまったけれど、心の中にずっと留めておいてね。");
        Add("Mother, \nmy journey ends here. \nKeep me in your prayers", "Mother, \nmy journey ends here. \nKeep me in your prayers", "Ibu, \nperjalananku berakhir di sini. \nSertakan aku dalam doamu", "母さん、\n私の旅はここで終わります。\nどうか祈りを捧げてください。");
        Add("You are my hope\u2026 my reason. \nI wish I could protect you forever.", "You are my hope… my reason. \nI wish I could protect you forever.", "Kaulah harapanku… alasanku. \nKuharap aku bisa melindungimu selamanya.", "あなたは私の希望…生きる意味だった。\nずっと守りたかった。");
        Add("Mother,\nI leave this world with your love in my heart. \nForgive my absence.", "Mother,\nI leave this world with your love in my heart. \nForgive my absence.", "Ibu,\nAku meninggalkan dunia ini dengan cintamu di hatiku. \nMaafkan ketidakhadiranku.", "母さん、\nあなたの愛を胸にこの世を去ります。\n親不孝をお許しください。");
        Add("If only I could return\u2026 \nI die hoping you will remember me with\n    pride, not sorrow.", "If only I could return… \nI die hoping you will remember me with pride, not sorrow.", "Kalaulah aku bisa kembali… \nAku mati berharap engkau mengingatku dengan bangga, bukan duka.", "戻れるものなら戻りたかった…\n悲しみではなく、誇りとして覚えていてくれることを願って逝きます。");
        Add("I have gone\u2026 \nI can no longer return. \nForgive me, my beloved wife.\n    \nTell our children I love them.", "I have gone… \nI can no longer return. \nForgive me, my beloved wife.\nTell our children I love them.", "Aku telah pergi… \nAku tak bisa kembali lagi. \nMaafkan aku, istriku tercinta.\nKatakan pada anak-anak kita aku mencintai mereka.", "私は旅立ちます…\nもう戻ることはできません。許しておくれ、愛する妻よ。\n子供たちに愛していると伝えてくれ。");
        Add("I die with your name on my lips and your face in my soul.", "I die with your name on my lips and your face in my soul.", "Aku mati dengan namamu di bibirku dan wajahmu di jiwaku.", "あなたの名を口にし、その面影を胸に抱いて息を引き取ります。");
        Add("If you read this, know that I died hoping for peace\u2026 and that I carried\n    your name to the end.", "If you read this, know that I died hoping for peace… and that I carried your name to the end.", "Jika kau membaca ini, ketahuilah aku mati berharap akan kedamaian… dan aku membawa namamu sampai akhir.", "これを読んでいるなら、私が平和を願い、あなたの名を最後まで胸に抱いて死んだことを知ってください。");
        Add("My body rests, but my soul still cries for home. Stay strong for me.", "My body rests, but my soul still cries for home. Stay strong for me.", "Tubuhku beristirahat, namun jiwaku masih merindukan rumah. Tetaplah kuat untukku.", "身体は眠りにつけど、魂はいまだ故郷を求め泣いている。私のために強く生きて。");
        Add("I die in silence, beneath shadows of suffering. Remember me, my family.", "I die in silence, beneath shadows of suffering. Remember me, my family.", "Aku mati dalam hening, di bawah bayang-bayang penderitaan. Ingatlah aku, keluargaku.", "苦痛の影の下、静かに息絶える。我が家族よ、私を忘れないで。");
        Add("My child, I could not see you grow.\n\n    Live bravely in my name.", "My child, I could not see you grow.\n\nLive bravely in my name.", "Anakku, aku tak sempat melihatmu tumbuh dewasa.\n\nHiduplah dengan berani demi namaku.", "我が子よ、お前の成長を見届けることはできなかった。\n\n私の分まで勇敢に生きてくれ。");
        Add("My child, I could not see you grow.", "My child, I could not see you grow.", "Anakku, aku tak sempat melihatmu tumbuh dewasa.", "我が子よ、お前の成長を見届けることはできなかった。");
        Add("Go away from me\u2026  \ndarn it\u2026\n", "Go away from me…  \ndamn it…\n", "Menjauh dariku…  \nsialan…\n", "あっちへ行け…\nくそっ…\n");
    }
}
