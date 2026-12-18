using System.Collections.Generic;
using Perfume;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// The post-survey panel in the headset (one table per section, answers into the CSV log). Built with the rest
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
    /// the scale's end words under them, Back and Next; then the thank-you screen.
    /// </summary>
    static PostSurveyPanel BuildPostSurveyPanel(Transform parent, PerfumeSession session, StudyLog log)
    {
        var root = new GameObject("Post-Survey Panel");
        root.transform.SetParent(parent, false);
        var panel = root.AddComponent<PostSurveyPanel>();
        var board = Hex("#FAF8F4");
        var ink = Hex("#1F1C19");
        var soft = Hex("#6E665C");
        var sand = Hex("#C9A57A");
        var pale = Hex("#E9E5DE");

        var canvas = WorldCanvas("Survey Panel", root.transform, new Vector2(560f, 380f), new Vector3(0f, 1.4f, 0.7f), Quaternion.identity, true);
        var group = canvas.gameObject.AddComponent<CanvasGroup>();
        Panel(canvas, board);

        // Intro.
        var intro = Area(canvas, "Intro");
        var introTitle = Text(intro, "Title", "ALMOST DONE", 18f, FontStyles.Normal, new Vector2(0.05f, 0.82f), new Vector2(0.95f, 0.93f), ink, TextAlignmentOptions.Center);
        introTitle.characterSpacing = 8f;
        var introText = Text(intro, "Text", "", 14f, FontStyles.Normal, new Vector2(0.1f, 0.3f), new Vector2(0.9f, 0.78f), ink, TextAlignmentOptions.Center);
        var (start, _, startLabel) = UIButton(intro, "Start Button", "START", new Vector2(0.35f, 0.07f), new Vector2(0.65f, 0.19f), sand, ink, 15f);
        startLabel.characterSpacing = 8f;

        // Question.
        var question = Area(canvas, "Question");
        var progress = Text(question, "Progress", "", 10f, FontStyles.Normal, new Vector2(0.75f, 0.92f), new Vector2(0.97f, 0.97f), soft, TextAlignmentOptions.Right);
        var section = Text(question, "Section", "", 14f, FontStyles.Normal, new Vector2(0.03f, 0.85f), new Vector2(0.75f, 0.97f), ink, TextAlignmentOptions.Left);
        var headings = new List<Object>();
        for (var i = 0; i < PostSurveyItems.MaxOptions; i++)
            headings.Add(Text(question, $"Heading {i + 1}", "", 9.5f, FontStyles.Normal, new Vector2(0f, 0.71f), new Vector2(0.1f, 0.83f), ink, TextAlignmentOptions.Bottom));
        var rows = new List<Object>();
        for (var r = 0; r < PostSurveyItems.MaxRows; r++)
            rows.Add(BuildSurveyRow(question, r, r % 2 == 0 ? Hex("#F3EFE8") : board, ink, soft, sand, pale));

        var hint = Text(question, "Hint", "", 10.5f, FontStyles.Italic, new Vector2(0.25f, 0.04f), new Vector2(0.73f, 0.14f), soft, TextAlignmentOptions.Center);
        var (back, _, backLabel) = UIButton(question, "Back Button", "BACK", new Vector2(0.03f, 0.04f), new Vector2(0.22f, 0.14f), pale, ink, 11f);
        backLabel.characterSpacing = 8f;
        var (next, _, nextLabel) = UIButton(question, "Next Button", "NEXT", new Vector2(0.75f, 0.04f), new Vector2(0.97f, 0.14f), sand, ink, 13f);
        nextLabel.characterSpacing = 8f;
        question.gameObject.SetActive(false);

        // End.
        var end = Area(canvas, "End");
        var endText = Text(end, "Text", "", 16f, FontStyles.Normal, new Vector2(0.1f, 0.2f), new Vector2(0.9f, 0.8f), ink, TextAlignmentOptions.Center);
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
        Set(panel, "m_Headings", headings);
        Set(panel, "m_Rows", rows);
        Set(panel, "m_Hint", hint);
        Set(panel, "m_Back", back);
        Set(panel, "m_Next", next);
        Set(panel, "m_End", end.gameObject);
        Set(panel, "m_EndText", endText);
        Set(panel, "m_OptionColor", pale);
        Set(panel, "m_ChosenColor", sand);
        Note("Post-survey panel", "set", $"56 x 38 cm, opens after Back from the world: {PostSurveyItems.All.Count} questions in {PostSurveyItems.Pages.Count} tables, no default answer, Next locked until every row is answered, Back to correct, answers to the CSV");
        return panel;
    }

    /// <summary>One table row; the panel sets its height and spreads the buttons for each question.</summary>
    static SurveyRow BuildSurveyRow(Transform parent, int index, Color background, Color ink, Color soft, Color sand, Color pale)
    {
        var go = new GameObject($"Row {index + 1}", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Stretch(go.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);
        var image = go.GetComponent<Image>();
        image.color = background;
        image.raycastTarget = false;
        var row = go.AddComponent<SurveyRow>();

        var open = new GameObject("Open Mark", typeof(RectTransform), typeof(Image));
        open.transform.SetParent(go.transform, false);
        Stretch(open.GetComponent<RectTransform>(), new Vector2(0.012f, 0.2f), new Vector2(0.018f, 0.8f));
        var mark = open.GetComponent<Image>();
        mark.color = sand;
        mark.raycastTarget = false;

        var question = Text(go.transform, "Question Text", "", 12f, FontStyles.Normal, new Vector2(0.03f, 0.02f), new Vector2(0.335f, 0.98f), ink, TextAlignmentOptions.Left);
        var options = new List<Object>();
        for (var i = 0; i < PostSurveyItems.MaxOptions; i++)
        {
            var (option, _, _) = UIButton(go.transform, $"Row {index + 1} Option {i + 1}", "", new Vector2(0.35f + i * 0.09f, 0.12f), new Vector2(0.43f + i * 0.09f, 0.9f), pale, ink, 11f);
            options.Add(option);
        }

        var low = Text(go.transform, "Low Label", "", 9.5f, FontStyles.Normal, new Vector2(0.35f, 0.02f), new Vector2(0.65f, 0.3f), soft, TextAlignmentOptions.Left);
        var high = Text(go.transform, "High Label", "", 9.5f, FontStyles.Normal, new Vector2(0.67f, 0.02f), new Vector2(0.97f, 0.3f), soft, TextAlignmentOptions.Right);
        Set(row, "m_Question", question);
        Set(row, "m_Options", options);
        Set(row, "m_Low", low);
        Set(row, "m_High", high);
        Set(row, "m_Open", mark);
        return row;
    }
}
