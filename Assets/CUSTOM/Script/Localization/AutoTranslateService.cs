using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Service plugin for automatic translations using Google Translate web service.
/// Zero external package dependencies, works with standard UnityWebRequest.
/// Supports offline caching (PlayerPrefs + memory) to ensure fast instant retrieval.
/// </summary>
public class AutoTranslateService : MonoBehaviour
{
    private static AutoTranslateService _instance;
    private static readonly Dictionary<string, string> _memoryCache = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    public static AutoTranslateService Instance
    {
        get
        {
            if (_instance == null)
            {
                GameObject obj = new GameObject("[AutoTranslateService]");
                DontDestroyOnLoad(obj);
                _instance = obj.AddComponent<AutoTranslateService>();
            }
            return _instance;
        }
    }

    /// <summary>
    /// Translates text automatically to target language ('en', 'id', 'ja').
    /// Checks memory cache first, then PlayerPrefs cache, and falls back to network request.
    /// </summary>
    public static void Translate(string text, string targetLangCode, Action<string> onCompleted)
    {
        if (string.IsNullOrEmpty(text))
        {
            onCompleted?.Invoke(text ?? "");
            return;
        }

        string cacheKey = "AutoTrans_" + targetLangCode.ToLower() + "_" + GetDeterministicHash(text.Trim());

        // 1. Check memory cache
        if (_memoryCache.TryGetValue(cacheKey, out string cachedVal))
        {
            onCompleted?.Invoke(cachedVal);
            return;
        }

        // 2. Check PlayerPrefs persistent cache
        if (PlayerPrefs.HasKey(cacheKey))
        {
            string saved = PlayerPrefs.GetString(cacheKey);
            if (!string.IsNullOrEmpty(saved))
            {
                _memoryCache[cacheKey] = saved;
                onCompleted?.Invoke(saved);
                return;
            }
        }

        // 3. Perform network translation request
        Instance.StartCoroutine(Instance.TranslateRoutine(text, targetLangCode, cacheKey, onCompleted));
    }

    public static void Translate(string text, GameLanguage targetLanguage, Action<string> onCompleted)
    {
        string code = "en";
        switch (targetLanguage)
        {
            case GameLanguage.Indonesian:
                code = "id";
                break;
            case GameLanguage.Japanese:
                code = "ja";
                break;
            default:
                code = "en";
                break;
        }
        Translate(text, code, onCompleted);
    }

    private IEnumerator TranslateRoutine(string text, string targetLang, string cacheKey, Action<string> onCompleted)
    {
        string escapedQuery = UnityWebRequest.EscapeURL(text);
        string url = "https://translate.googleapis.com/translate_a/single?client=gtx&sl=auto&tl=" + targetLang + "&dt=t&q=" + escapedQuery;

        using (UnityWebRequest req = UnityWebRequest.Get(url))
        {
            req.timeout = 7; // 7 seconds timeout so mobile play is never blocked
            yield return req.SendWebRequest();

            if (req.result == UnityWebRequest.Result.Success && !string.IsNullOrEmpty(req.downloadHandler.text))
            {
                string parsedResult = ParseGoogleTranslateResponse(req.downloadHandler.text);
                if (!string.IsNullOrEmpty(parsedResult))
                {
                    _memoryCache[cacheKey] = parsedResult;
                    PlayerPrefs.SetString(cacheKey, parsedResult);
                    PlayerPrefs.Save();

                    onCompleted?.Invoke(parsedResult);
                    yield break;
                }
            }
        }

        // Fallback to original text on failure or timeout
        onCompleted?.Invoke(text);
    }

    /// <summary>
    /// Parses Google Translate JSON response: [[["translated_segment","original",...],...],...]
    /// </summary>
    public static string ParseGoogleTranslateResponse(string json)
    {
        if (string.IsNullOrEmpty(json)) return "";

        try
        {
            StringBuilder sb = new StringBuilder();
            int firstArrayEnd = json.IndexOf("]],");
            if (firstArrayEnd < 0) firstArrayEnd = json.Length;

            int searchIdx = 0;
            while (true)
            {
                int segStart = json.IndexOf("[\"", searchIdx);
                if (segStart < 0 || segStart >= firstArrayEnd) break;

                int textStart = segStart + 2;
                int textEnd = json.IndexOf("\",\"", textStart);
                if (textEnd < 0 || textEnd >= firstArrayEnd) break;

                string segment = json.Substring(textStart, textEnd - textStart);

                // Unescape JSON encoded string
                try
                {
                    segment = Regex.Unescape(segment);
                }
                catch
                {
                    // If Regex unescape fails on unusual characters, replace known escape sequences manually
                    segment = segment.Replace("\\n", "\n").Replace("\\r", "\r").Replace("\\\"", "\"").Replace("\\\\", "\\");
                }

                sb.Append(segment);
                searchIdx = textEnd + 3;
            }

            return sb.Length > 0 ? sb.ToString() : json;
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[AutoTranslateService] Failed to parse translation JSON: " + ex.Message);
            return json;
        }
    }

    private static string GetDeterministicHash(string input)
    {
        unchecked
        {
            int hash = 23;
            for (int i = 0; i < input.Length; i++)
            {
                hash = hash * 31 + input[i];
            }
            return hash.ToString("X");
        }
    }
}
