using System;
using System.Collections.Generic;
using System.Text;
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

    // Translation entry struct for backward compatibility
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

    // Active loaded dictionary (current language) and fallback dictionary (English)
    private static Dictionary<string, string> _activeDictionary = 
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    private static Dictionary<string, string> _fallbackDictionary = 
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    static LocalizationManager()
    {
        EnsureInitialized();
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
        LoadLanguage(_currentLanguage);
    }

    public static string GetLanguageCode(GameLanguage lang)
    {
        switch (lang)
        {
            case GameLanguage.Indonesian:
                return "id";
            case GameLanguage.Japanese:
                return "ja";
            case GameLanguage.English:
            default:
                return "en";
        }
    }

    public static void LoadLanguage(GameLanguage lang)
    {
        string code = GetLanguageCode(lang);
        TextAsset asset = Resources.Load<TextAsset>("Localization/" + code);
        if (asset != null && !string.IsNullOrEmpty(asset.text))
        {
            _activeDictionary = ParseJsonDictionary(asset.text);
        }
        else
        {
            Debug.LogWarning($"[LocalizationManager] Failed to load JSON asset at: Localization/{code}");
            _activeDictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }

        // Ensure English fallback dictionary is loaded if active language is not English
        if (lang != GameLanguage.English)
        {
            if (_fallbackDictionary == null || _fallbackDictionary.Count == 0)
            {
                TextAsset enAsset = Resources.Load<TextAsset>("Localization/en");
                if (enAsset != null && !string.IsNullOrEmpty(enAsset.text))
                {
                    _fallbackDictionary = ParseJsonDictionary(enAsset.text);
                }
            }
        }
        else
        {
            _fallbackDictionary = _activeDictionary;
        }
    }

    public static void ReloadCurrentLanguage()
    {
        _fallbackDictionary.Clear();
        LoadLanguage(_currentLanguage);
        OnLanguageChanged?.Invoke();
        AutoLocalizeScene();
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
        if (_currentLanguage == language && _isInitialized && _activeDictionary != null && _activeDictionary.Count > 0) return;

        _currentLanguage = language;
        PlayerPrefs.SetInt(LANGUAGE_PREF_KEY, (int)language);
        PlayerPrefs.Save();

        LoadLanguage(language);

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

    public static void RegisterDynamicTranslation(string key, string en, string id, string ja)
    {
        if (string.IsNullOrEmpty(key)) return;
        string targetVal = en;
        if (_currentLanguage == GameLanguage.Indonesian && !string.IsNullOrEmpty(id)) targetVal = id;
        else if (_currentLanguage == GameLanguage.Japanese && !string.IsNullOrEmpty(ja)) targetVal = ja;

        _activeDictionary[key] = targetVal;
        if (_fallbackDictionary != null)
        {
            _fallbackDictionary[key] = en;
        }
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
        EnsureInitialized();

        string trimmed = keyOrText.Trim();
        if (_activeDictionary.ContainsKey(trimmed)) return true;

        string normalized = trimmed.Replace("\r\n", "\n").Replace("\r", "\n");
        if (_activeDictionary.ContainsKey(normalized)) return true;

        string activeScene = SceneManager.GetActiveScene().name;
        if (!string.IsNullOrEmpty(activeScene))
        {
            if (_activeDictionary.ContainsKey(activeScene + "." + trimmed)) return true;
            if (_activeDictionary.ContainsKey("scene." + activeScene + "." + trimmed)) return true;
        }

        if (_activeDictionary.ContainsKey("default." + trimmed)) return true;

        if (_fallbackDictionary != null)
        {
            if (_fallbackDictionary.ContainsKey(trimmed) || _fallbackDictionary.ContainsKey(normalized)) return true;
            if (!string.IsNullOrEmpty(activeScene))
            {
                if (_fallbackDictionary.ContainsKey(activeScene + "." + trimmed) || _fallbackDictionary.ContainsKey("scene." + activeScene + "." + trimmed)) return true;
            }
            if (_fallbackDictionary.ContainsKey("default." + trimmed)) return true;
        }

        return false;
    }

    public static string Get(string keyOrText, string fallback = null)
    {
        if (string.IsNullOrEmpty(keyOrText)) return keyOrText ?? "";
        EnsureInitialized();

        string trimmed = keyOrText.Trim();

        // 1. Direct match in active language dictionary
        if (_activeDictionary.TryGetValue(trimmed, out string val))
        {
            return val;
        }

        // 2. Normalized newlines match in active dictionary
        string normalized = trimmed.Replace("\r\n", "\n").Replace("\r", "\n");
        if (_activeDictionary.TryGetValue(normalized, out val))
        {
            return val;
        }

        // 3. Contextual lookup with current scene name (e.g. "MainMenu.WARNING_DESC" or "scene.MainMenu.WARNING_DESC")
        string activeScene = SceneManager.GetActiveScene().name;
        if (!string.IsNullOrEmpty(activeScene))
        {
            if (_activeDictionary.TryGetValue(activeScene + "." + trimmed, out val))
            {
                return val;
            }
            if (_activeDictionary.TryGetValue("scene." + activeScene + "." + trimmed, out val))
            {
                return val;
            }
        }

        // 4. Default category lookup
        if (_activeDictionary.TryGetValue("default." + trimmed, out val))
        {
            return val;
        }

        // 5. Fallback to English dictionary if active is not English
        if (_fallbackDictionary != null)
        {
            if (_fallbackDictionary.TryGetValue(trimmed, out val)) return val;
            if (_fallbackDictionary.TryGetValue(normalized, out val)) return val;
            if (!string.IsNullOrEmpty(activeScene))
            {
                if (_fallbackDictionary.TryGetValue(activeScene + "." + trimmed, out val)) return val;
                if (_fallbackDictionary.TryGetValue("scene." + activeScene + "." + trimmed, out val)) return val;
            }
            if (_fallbackDictionary.TryGetValue("default." + trimmed, out val)) return val;
        }

        // 6. Return fallback or original keyOrText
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
            if (nameLower.Contains("printtext") || nameLower.Contains("cutscene")
                || nameLower.Contains("objectivemisi") || nameLower.Contains("monologuesubtitle")
                || nameLower.Contains("text_warga") || nameLower.Contains("text_player"))
            {
                if (IsJapanese && ContainsCJK(txt.text))
                {
                    EnsureFontForLanguage(txt);
                }
                continue; // Preserve Editor font/styling on cutscene, prologue, and NPC dialogue texts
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

    /// <summary>
    /// Recursive zero-dependency JSON parser designed for hierarchical scene/default localization.
    /// Traverses nested objects (e.g. scene.MainMenu.buttons.PLAY) and automatically generates
    /// both hierarchical paths and bare leaf key aliases for instantaneous lookup.
    /// </summary>
    public static Dictionary<string, string> ParseJsonDictionary(string json)
    {
        var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrEmpty(json)) return dict;

        int pos = 0;
        SkipWhitespace(json, ref pos);
        if (pos < json.Length && json[pos] == '{')
        {
            pos++; // consume opening '{'
            var path = new List<string>();
            ParseJsonObject(json, ref pos, path, dict);
        }

        return dict;
    }

    private static void ParseJsonObject(string json, ref int pos, List<string> path, Dictionary<string, string> dict)
    {
        int len = json.Length;
        while (pos < len)
        {
            SkipWhitespace(json, ref pos);
            if (pos >= len) break;

            char c = json[pos];
            if (c == '}')
            {
                pos++;
                return;
            }
            if (c == ',')
            {
                pos++;
                continue;
            }

            if (c == '"')
            {
                string key = ReadJsonString(json, ref pos);
                SkipWhitespace(json, ref pos);
                if (pos < len && json[pos] == ':')
                {
                    pos++; // consume ':'
                    SkipWhitespace(json, ref pos);
                    if (pos < len)
                    {
                        if (json[pos] == '{')
                        {
                            pos++; // consume '{'
                            path.Add(key);
                            ParseJsonObject(json, ref pos, path, dict);
                            path.RemoveAt(path.Count - 1);
                        }
                        else if (json[pos] == '"')
                        {
                            string val = ReadJsonString(json, ref pos);
                            RegisterKey(dict, path, key, val);
                        }
                        else
                        {
                            SkipPrimitive(json, ref pos);
                        }
                    }
                }
            }
            else
            {
                pos++;
            }
        }
    }

    private static void RegisterKey(Dictionary<string, string> dict, List<string> path, string key, string val)
    {
        // 1. Full hierarchical key: "scene.MainMenu.panels.WARNING_DESC"
        string fullKey = path.Count > 0 ? string.Join(".", path) + "." + key : key;
        dict[fullKey] = val;

        // 2. Scene specific aliases
        if (path.Count >= 2 && string.Equals(path[0], "scene", StringComparison.OrdinalIgnoreCase))
        {
            string sceneName = path[1];
            // MainMenu.WARNING_DESC
            dict[sceneName + "." + key] = val;

            // MainMenu.panels.WARNING_DESC
            var sceneRelative = new List<string>(path);
            sceneRelative.RemoveAt(0); // remove "scene"
            dict[string.Join(".", sceneRelative) + "." + key] = val;

            if (path.Count >= 3)
            {
                // panels.WARNING_DESC
                var catRelative = new List<string>(path);
                catRelative.RemoveAt(0); // remove "scene"
                catRelative.RemoveAt(0); // remove sceneName
                dict[string.Join(".", catRelative) + "." + key] = val;
            }
        }
        else if (path.Count >= 1 && string.Equals(path[0], "default", StringComparison.OrdinalIgnoreCase))
        {
            if (path.Count > 1)
            {
                var defRelative = new List<string>(path);
                defRelative.RemoveAt(0); // remove "default"
                dict[string.Join(".", defRelative) + "." + key] = val;
            }
            dict["default." + key] = val;
        }

        // 3. Leaf key alias: "WARNING_DESC"
        // If not already present or if this is a scene-specific key (scene overrides default)
        if (!dict.ContainsKey(key) || (path.Count > 0 && string.Equals(path[0], "scene", StringComparison.OrdinalIgnoreCase)))
        {
            dict[key] = val;
        }
    }

    private static void SkipWhitespace(string json, ref int pos)
    {
        int len = json.Length;
        while (pos < len)
        {
            char c = json[pos];
            if (c == ' ' || c == '\t' || c == '\n' || c == '\r')
            {
                pos++;
            }
            else
            {
                break;
            }
        }
    }

    private static void SkipPrimitive(string json, ref int pos)
    {
        int len = json.Length;
        while (pos < len)
        {
            char c = json[pos];
            if (c == ',' || c == '}' || c == ']' || c == '\n' || c == '\r')
            {
                break;
            }
            pos++;
        }
    }

    private static string ReadJsonString(string json, ref int pos)
    {
        pos++; // skip opening quote
        StringBuilder sb = new StringBuilder();
        int len = json.Length;

        while (pos < len)
        {
            char c = json[pos];
            if (c == '\\')
            {
                if (pos + 1 < len)
                {
                    char next = json[pos + 1];
                    if (next == '"') sb.Append('"');
                    else if (next == '\\') sb.Append('\\');
                    else if (next == '/') sb.Append('/');
                    else if (next == 'n') sb.Append('\n');
                    else if (next == 'r') sb.Append('\r');
                    else if (next == 't') sb.Append('\t');
                    else if (next == 'u' && pos + 5 < len)
                    {
                        string hex = json.Substring(pos + 2, 4);
                        if (int.TryParse(hex, System.Globalization.NumberStyles.HexNumber, null, out int code))
                        {
                            sb.Append((char)code);
                            pos += 4;
                        }
                        else
                        {
                            sb.Append(next);
                        }
                    }
                    else
                    {
                        sb.Append(next);
                    }
                    pos += 2;
                    continue;
                }
            }
            else if (c == '"')
            {
                pos++; // skip closing quote
                return sb.ToString();
            }
            else
            {
                sb.Append(c);
            }
            pos++;
        }

        return sb.ToString();
    }
}

/// <summary>
/// Convenient extension methods for ultra-short localization calls:
/// Example: "PLAY".Localize() or "PLAY"._() or "COLLECT_PICS".Localize(5)
/// </summary>
public static class LocalizationExtensions
{
    public static string Localize(this string keyOrText, string fallback = null)
    {
        return LocalizationManager.Get(keyOrText, fallback);
    }

    public static string Localize(this string patternKey, params object[] args)
    {
        return LocalizationManager.GetFormatted(patternKey, args);
    }

    /// <summary>
    /// Linux / Gettext style ultra-compact shortcut: "PLAY"._()
    /// </summary>
    public static string _(this string keyOrText)
    {
        return LocalizationManager.Get(keyOrText);
    }

    public static string _(this string patternKey, params object[] args)
    {
        return LocalizationManager.GetFormatted(patternKey, args);
    }
}

/// <summary>
/// Ultra-compact 1-letter alias class for LocalizationManager:
/// Example: L.Get("PLAY") or L._("PLAY")
/// </summary>
public static class L
{
    public static string Get(string keyOrText, string fallback = null) => LocalizationManager.Get(keyOrText, fallback);
    public static string Get(string patternKey, params object[] args) => LocalizationManager.GetFormatted(patternKey, args);
    public static string _(string keyOrText) => LocalizationManager.Get(keyOrText);
    public static string _(string patternKey, params object[] args) => LocalizationManager.GetFormatted(patternKey, args);
    public static bool Has(string keyOrText) => LocalizationManager.HasTranslation(keyOrText);
}

