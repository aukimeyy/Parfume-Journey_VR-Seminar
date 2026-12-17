using System.Collections.Generic;
using Perfume;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// Study parts of the entrance: the start panel where the participant number (P01) is entered (keypad, then a
/// check screen) and the CSV log that opens once the number is confirmed. Built by "6 Build Entrance".
/// </summary>
public static partial class PerfumeSetup
{
    // Keypad: 1-9 and 0, then A-Z. Participants are P01, P02 ...; test runs T01, T02 ...
    const string k_IdKeys = "1234567890ABCDEFGHIJKLMNOPQRSTUVWXYZ";

    /// <summary>
    /// Adds only the start panel and the log to the room that is already built, without rebuilding anything
    /// else, so every other object in the scene stays exactly as it is. Running it again replaces the panel.
    /// </summary>
    [MenuItem(k_Menu + "6b Add Participant ID Panel (no rebuild)", priority = 61)]
    public static void AddParticipantPanel()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        var session = Object.FindFirstObjectByType<PerfumeSession>(FindObjectsInactive.Include);
        if (session == null)
        {
            Debug.LogError("[Perfume] No Perfume Systems in PerfumeRoom: run '6 Build Entrance' once first.");
            return;
        }

        foreach (var old in Object.FindObjectsByType<ParticipantIdPanel>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Object.DestroyImmediate(old.gameObject);
        foreach (var old in Object.FindObjectsByType<StudyLog>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Object.DestroyImmediate(old);
        foreach (var old in Object.FindObjectsByType<PostSurveyPanel>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Object.DestroyImmediate(old.gameObject);

        BuildStudy(session.transform, session);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Perfume] Participant ID panel added to PerfumeRoom and saved. Nothing else in the scene was changed.");
    }

    static void BuildStudy(Transform systems, PerfumeSession session)
    {
        BuildParticipantPanel(systems, session);
        var log = systems.gameObject.AddComponent<StudyLog>();
        Set(log, "m_Session", session);
        Note("Study", "set", "start panel for the participant number (bottles hidden until confirmed), CSV log in StudyData/<P01>_<time>.csv");
        BuildPostSurveyPanel(systems, session, log);
    }

    /// <summary>Start panel, 32 x 30 cm: title, number display, keypad (0-9, A-Z, DEL), OK; then "Is this correct?".</summary>
    static ParticipantIdPanel BuildParticipantPanel(Transform parent, PerfumeSession session)
    {
        var root = new GameObject("Participant ID Panel");
        root.transform.SetParent(parent, false);
        var panel = root.AddComponent<ParticipantIdPanel>();
        var board = Hex("#FAF8F4");
        board.a = 0.97f;
        var ink = Hex("#1F1C19");
        var soft = Hex("#6E665C");
        var sand = Hex("#C9A57A");
        var pale = Hex("#E9E5DE");

        var canvas = WorldCanvas("Start Panel", root.transform, new Vector2(320f, 300f), new Vector3(0f, 1.4f, 0.6f), Quaternion.identity, true);
        var group = canvas.gameObject.AddComponent<CanvasGroup>();
        Panel(canvas, board);

        // Entry: title, instruction, display, keypad.
        var entry = Area(canvas, "Entry");
        var title = Text(entry, "Title", "WELCOME", 14f, FontStyles.Normal, new Vector2(0.05f, 0.9f), new Vector2(0.95f, 0.97f), ink, TextAlignmentOptions.Center);
        title.characterSpacing = 8f;
        Text(entry, "Instruction", "Please enter the same ID you set in the pre-survey", 8.5f, FontStyles.Normal, new Vector2(0.05f, 0.84f), new Vector2(0.95f, 0.9f), soft, TextAlignmentOptions.Center);
        var displayBox = Box(entry, "Display Box", new Vector2(0.3f, 0.73f), new Vector2(0.7f, 0.83f), pale);
        var display = Text(displayBox, "Display", "_ _ _", 18f, FontStyles.Bold, Vector2.zero, Vector2.one, ink, TextAlignmentOptions.Center);
        display.characterSpacing = 10f;
        var hint = Text(entry, "Hint", "", 7f, FontStyles.Italic, new Vector2(0.05f, 0.675f), new Vector2(0.95f, 0.725f), soft, TextAlignmentOptions.Center);

        // Keypad, 10 keys a row (each about 2.9 x 3.2 cm): 1-0, A-J, K-T, U-Z with DEL.
        const float left = 0.04f, width = 0.092f, rowHeight = 0.105f, gap = 0.01f, firstTop = 0.66f;
        var keys = new List<Object>();
        for (var i = 0; i < k_IdKeys.Length; i++)
        {
            var row = i / 10;
            var column = i % 10;
            var top = firstTop - row * (rowHeight + gap);
            var x = left + column * width;
            var (key, _, _) = UIButton(entry, $"Key {k_IdKeys[i]}", k_IdKeys[i].ToString(), new Vector2(x + 0.004f, top - rowHeight), new Vector2(x + width - 0.004f, top), pale, ink, 11f);
            keys.Add(key);
        }

        var lastTop = firstTop - 3 * (rowHeight + gap);
        var (delete, _, _) = UIButton(entry, "Delete Key", "DEL", new Vector2(left + 6 * width + 0.004f, lastTop - rowHeight), new Vector2(left + 10 * width - 0.004f, lastTop), pale, ink, 9f);
        var (ok, _, okLabel) = UIButton(entry, "OK Button", "OK", new Vector2(0.3f, 0.03f), new Vector2(0.7f, 0.03f + rowHeight), sand, ink, 12f);
        okLabel.characterSpacing = 10f;

        // Check: the number again, "Is this correct?", Yes / Change.
        var check = Area(canvas, "Check");
        Text(check, "Question", "Your ID is", 9f, FontStyles.Normal, new Vector2(0.05f, 0.68f), new Vector2(0.95f, 0.78f), soft, TextAlignmentOptions.Center);
        var checkId = Text(check, "ID", "", 28f, FontStyles.Bold, new Vector2(0.05f, 0.5f), new Vector2(0.95f, 0.68f), ink, TextAlignmentOptions.Center);
        checkId.characterSpacing = 10f;
        Text(check, "Correct", "Is this correct?", 9f, FontStyles.Italic, new Vector2(0.05f, 0.4f), new Vector2(0.95f, 0.5f), soft, TextAlignmentOptions.Center);
        var (yes, _, yesLabel) = UIButton(check, "Yes Button", "YES, START", new Vector2(0.52f, 0.14f), new Vector2(0.92f, 0.3f), sand, ink, 9f);
        yesLabel.characterSpacing = 5f;
        var (change, _, changeLabel) = UIButton(check, "Change Button", "CHANGE", new Vector2(0.08f, 0.14f), new Vector2(0.48f, 0.3f), pale, ink, 9f);
        changeLabel.characterSpacing = 5f;
        check.gameObject.SetActive(false);

        Set(panel, "m_Session", session);
        Set(panel, "m_Panel", group);
        Set(panel, "m_Entry", entry.gameObject);
        Set(panel, "m_Display", display);
        Set(panel, "m_Hint", hint);
        Set(panel, "m_Keys", keys.ToArray());
        Set(panel, "m_KeyChars", k_IdKeys);
        Set(panel, "m_Delete", delete);
        Set(panel, "m_Ok", ok);
        Set(panel, "m_Check", check.gameObject);
        Set(panel, "m_CheckId", checkId);
        Set(panel, "m_Yes", yes);
        Set(panel, "m_Change", change);
        Note("Start panel", "set", "32 x 30 cm, 60 cm in front at start: participant number keypad (0-9, A-Z), DEL, OK, then Yes / Change");
        return panel;
    }

    /// <summary>An empty full-size area on a canvas, to show or hide a group of elements together.</summary>
    static Transform Area(Transform canvas, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(canvas, false);
        Stretch(go.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);
        return go.transform;
    }

    static Transform Box(Transform parent, string name, Vector2 min, Vector2 max, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Stretch(go.GetComponent<RectTransform>(), min, max);
        var image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return go.transform;
    }
}
