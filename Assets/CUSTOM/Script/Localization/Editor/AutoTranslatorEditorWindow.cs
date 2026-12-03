#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public class AutoTranslatorEditorWindow : EditorWindow
{
    private string _sourceText = "Selamat datang di sekolah berhantu";
    private string _targetLang = "ja";
    private string _translationResult = "";
    private bool _isTranslating = false;

    // [MenuItem("Horror Tools/UI/Auto-Translate Tool")]
    public static void ShowWindow()
    {
        var window = GetWindow<AutoTranslatorEditorWindow>("Auto-Translate");
        window.minSize = new Vector2(400, 350);
        window.Show();
    }

    private void OnGUI()
    {
        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField("Nightmare Side Nusantara - Auto-Translate Plugin", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Sistem auto-translate menggunakan Google Translate API tanpa external dependency. Mendukung Bahasa Inggris (Default), Bahasa Indonesia, dan Bahasa Jepang.", MessageType.Info);

        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField("Teks Sumber (Source Text):");
        _sourceText = EditorGUILayout.TextArea(_sourceText, GUILayout.Height(60));

        EditorGUILayout.Space(5);
        _targetLang = EditorGUILayout.TextField("Target Language Code ('en', 'id', 'ja'):", _targetLang);

        EditorGUILayout.Space(10);
        EditorGUI.BeginDisabledGroup(_isTranslating || string.IsNullOrEmpty(_sourceText));
        if (GUILayout.Button("Translate via Google Translate API", GUILayout.Height(30)))
        {
            PerformTranslation();
        }
        EditorGUI.EndDisabledGroup();

        if (!string.IsNullOrEmpty(_translationResult))
        {
            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("Hasil Terjemahan (Result):", EditorStyles.boldLabel);
            EditorGUILayout.TextArea(_translationResult, GUILayout.Height(60));
        }

        EditorGUILayout.Space(20);
        EditorGUILayout.LabelField("Batch Tools (Scene Scanner)", EditorStyles.boldLabel);

        if (GUILayout.Button("Scan & Auto-Localize UI Texts in Active Scene", GUILayout.Height(30)))
        {
            ScanAndLocalizeActiveScene();
        }
    }

    private void PerformTranslation()
    {
        _isTranslating = true;
        _translationResult = "Translating...";

        string escaped = UnityEngine.Networking.UnityWebRequest.EscapeURL(_sourceText);
        string url = "https://translate.googleapis.com/translate_a/single?client=gtx&sl=auto&tl=" + _targetLang + "&dt=t&q=" + escaped;

        var req = UnityEngine.Networking.UnityWebRequest.Get(url);
        var op = req.SendWebRequest();

        op.completed += _ =>
        {
            _isTranslating = false;
            if (req.result == UnityEngine.Networking.UnityWebRequest.Result.Success)
            {
                _translationResult = AutoTranslateService.ParseGoogleTranslateResponse(req.downloadHandler.text);
            }
            else
            {
                _translationResult = "Error: " + req.error;
            }
            Repaint();
            req.Dispose();
        };
    }

    private void ScanAndLocalizeActiveScene()
    {
        Text[] texts = UnityEngine.Object.FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int added = 0;
        for (int i = 0; i < texts.Length; i++)
        {
            if (texts[i].GetComponent<LocalizedText>() == null && !string.IsNullOrEmpty(texts[i].text))
            {
                Undo.AddComponent<LocalizedText>(texts[i].gameObject);
                added++;
            }
        }
        EditorUtility.DisplayDialog("Auto-Localize Scan", $"Berhasil memindai scene! Menambahkan LocalizedText ke {added} komponen Text.", "OK");
    }
}
#endif
