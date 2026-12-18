using System.Collections.Generic;
using Perfume;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// The post-survey panel in the headset (one question per panel, answers into the CSV log). Built with the rest
/// of the study parts by "6 Build Entrance" and "6b Add Participant ID Panel", or alone by "6c".
/// </summary>
public static partial class PerfumeSetup
{
    /// <summary>
    /// Adds only the post-survey panel to the room that is already built, without rebuilding anything else.
    /// Running it again replaces the panel.
    /// </summary>
    [MenuItem(k_Menu + "6c Add Post-Survey Panel (no rebuild)", priority = 62)]
    public static void AddPostSurveyPanel()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        var session = Object.FindFirstObjectByType<PerfumeSession>(FindObjectsInactive.Include);
        var log = Object.FindFirstObjectByType<StudyLog>(FindObjectsInactive.Include);
        if (session == null || log == null)
        {
            Debug.LogError("[Perfume] No Perfume Systems or no StudyLog in PerfumeRoom: run '6b Add Participant ID Panel' first.");
            return;
        }

        foreach (var old in Object.FindObjectsByType<PostSurveyPanel>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Object.DestroyImmediate(old.gameObject);

        BuildPostSurveyPanel(session.transform, session, log);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Perfume] Post-survey panel added to PerfumeRoom and saved. Nothing else in the scene was changed.");
    }

    /// <summary>
    /// Survey panel, 40 x 30 cm: intro with Start; then progress, section, question, up to 7 answer buttons with
    /// the scale's end words under them, and Back (choosing an answer moves on by itself); then the thank-you screen.
    /// </summary>
    static PostSurveyPanel BuildPostSurveyPanel(Transform parent, PerfumeSession session, StudyLog log)
    {
        var root = new GameObject("Post-Survey Panel");
        root.transform.SetParent(parent, false);
        var panel = root.AddComponent<PostSurveyPanel>();
        var board = Hex("#FAF8F4");
        board.a = 0.97f;
        var ink = Hex("#1F1C19");
        var soft = Hex("#6E665C");
        var sand = Hex("#C9A57A");
        var pale = Hex("#E9E5DE");

        var canvas = WorldCanvas("Survey Panel", root.transform, new Vector2(400f, 300f), new Vector3(0f, 1.4f, 0.65f), Quaternion.identity, true);
        var group = canvas.gameObject.AddComponent<CanvasGroup>();
        Panel(canvas, board);

        // Intro.
        var intro = Area(canvas, "Intro");
        var introTitle = Text(intro, "Title", "ALMOST DONE", 14f, FontStyles.Normal, new Vector2(0.05f, 0.82f), new Vector2(0.95f, 0.93f), ink, TextAlignmentOptions.Center);
        introTitle.characterSpacing = 8f;
        var introText = Text(intro, "Text", "", 11f, FontStyles.Normal, new Vector2(0.1f, 0.3f), new Vector2(0.9f, 0.78f), ink, TextAlignmentOptions.Center);
        var (start, _, startLabel) = UIButton(intro, "Start Button", "START", new Vector2(0.35f, 0.07f), new Vector2(0.65f, 0.19f), sand, ink, 12f);
        startLabel.characterSpacing = 8f;

        // Question.
        var question = Area(canvas, "Question");
        var progress = Text(question, "Progress", "", 8f, FontStyles.Normal, new Vector2(0.7f, 0.91f), new Vector2(0.96f, 0.97f), soft, TextAlignmentOptions.Right);
        var section = Text(question, "Section", "", 8.5f, FontStyles.Italic, new Vector2(0.05f, 0.82f), new Vector2(0.95f, 0.91f), soft, TextAlignmentOptions.Center);
        var questionText = Text(question, "Question Text", "", 13f, FontStyles.Normal, new Vector2(0.07f, 0.55f), new Vector2(0.93f, 0.82f), ink, TextAlignmentOptions.Center);
        var options = new List<Object>();
        for (var i = 0; i < PostSurveyItems.MaxOptions; i++)
        {
            // Placeholder width: the panel spreads the buttons evenly for each question.
            var x = 0.05f + i * 0.13f;
            var (option, _, _) = UIButton(question, $"Option {i + 1}", (i + 1).ToString(), new Vector2(x, 0.33f), new Vector2(x + 0.12f, 0.5f), pale, ink, 11f);
            options.Add(option);
        }

        var low = Text(question, "Low Label", "", 7.5f, FontStyles.Normal, new Vector2(0.05f, 0.24f), new Vector2(0.4f, 0.32f), soft, TextAlignmentOptions.Left);
        var high = Text(question, "High Label", "", 7.5f, FontStyles.Normal, new Vector2(0.6f, 0.24f), new Vector2(0.95f, 0.32f), soft, TextAlignmentOptions.Right);
        var hint = Text(question, "Hint", "", 7f, FontStyles.Italic, new Vector2(0.05f, 0.17f), new Vector2(0.95f, 0.23f), soft, TextAlignmentOptions.Center);
        var (back, _, backLabel) = UIButton(question, "Back Button", "BACK", new Vector2(0.05f, 0.04f), new Vector2(0.27f, 0.14f), pale, ink, 9f);
        backLabel.characterSpacing = 8f;
        question.gameObject.SetActive(false);

        // End.
        var end = Area(canvas, "End");
        var endText = Text(end, "Text", "", 13f, FontStyles.Normal, new Vector2(0.1f, 0.2f), new Vector2(0.9f, 0.8f), ink, TextAlignmentOptions.Center);
        end.gameObject.SetActive(false);

        Set(panel, "m_Session", session);
        Set(panel, "m_Log", log);
        Set(panel, "m_Panel", group);
        Set(panel, "m_Intro", intro.gameObject);
        Set(panel, "m_IntroText", introText);
        Set(panel, "m_Start", start);
        Set(panel, "m_Question", question.gameObject);
        Set(panel, "m_Progress", progress);
        Set(panel, "m_Section", section);
        Set(panel, "m_QuestionText", questionText);
        Set(panel, "m_Options", options.ToArray());
        Set(panel, "m_Low", low);
        Set(panel, "m_High", high);
        Set(panel, "m_Hint", hint);
        Set(panel, "m_Back", back);
        Set(panel, "m_End", end.gameObject);
        Set(panel, "m_EndText", endText);
        Set(panel, "m_OptionColor", pale);
        Set(panel, "m_ChosenColor", sand);
        Note("Post-survey panel", "set", $"40 x 30 cm, opens after Back from the world: {PostSurveyItems.All.Count} questions, one per panel, no default answer, moves on by itself once answered, Back to correct, answers to the CSV");
        return panel;
    }
}
