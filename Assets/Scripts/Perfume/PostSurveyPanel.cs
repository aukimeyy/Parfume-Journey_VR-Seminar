using System.Collections;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Perfume
{
    /// <summary>
    /// The post-survey in the headset. It opens by itself once the participant leaves the perfume world with
    /// Back and the showroom is showing again; the bottles are hidden from then on, so nobody re-enters a
    /// world mid-survey. One table per section (<see cref="PostSurveyItems"/>): no answer is selected when a
    /// table first appears, and Next stays locked until every row is answered; until Next, another click changes
    /// an answer. Back returns to the table before, with its answers lit. Next writes the answers to the
    /// participant's CSV, one line each, as event "answer", object = item code, value = the chosen number; an answer changed
    /// after Back gets another line, and the last line counts.
    /// </summary>
    public class PostSurveyPanel : MonoBehaviour
    {
        public enum Step { Waiting, Intro, Asking, Done }

        [SerializeField] PerfumeSession m_Session;
        [SerializeField] StudyLog m_Log;
        [SerializeField] CanvasGroup m_Panel;

        [Header("Intro")]
        [SerializeField] GameObject m_Intro;
        [SerializeField] TMP_Text m_IntroText;
        [SerializeField] Button m_Start;

        [Header("Question")]
        [SerializeField] GameObject m_Question;
        [SerializeField] TMP_Text m_Progress;
        [SerializeField] TMP_Text m_Section;
        [SerializeField] TMP_Text[] m_Headings;
        [SerializeField] SurveyRow[] m_Rows;
        [SerializeField] TMP_Text m_Hint;
        [SerializeField] Button m_Back;
        [SerializeField] Button m_Next;

        [Header("End")]
        [SerializeField] GameObject m_End;
        [SerializeField] TMP_Text m_EndText;

        [Header("Look")]
        [SerializeField] Color m_OptionColor = new Color(0.914f, 0.898f, 0.871f);
        [SerializeField] Color m_ChosenColor = new Color(0.788f, 0.647f, 0.478f);
        [SerializeField, Tooltip("Left and right edge of the answer columns (0-1 of the panel width).")] Vector2 m_Columns = new Vector2(0.35f, 0.97f);
        [SerializeField, Tooltip("Gap between answer columns (0-1 of the panel width).")] float m_Gap = 0.01f;
        [SerializeField, Tooltip("Bottom and top of the table's rows (0-1 of the panel height).")] Vector2 m_Table = new Vector2(0.18f, 0.7f);
        [SerializeField, Tooltip("Tallest row (0-1 of the panel height).")] float m_MaxRow = 0.16f;

        [Header("Placement")]
        [SerializeField, Tooltip("Metres in front of the eyes.")] float m_Distance = 0.7f;
        [SerializeField, Tooltip("Metres below eye height.")] float m_Drop = 0.1f;
        [SerializeField, Tooltip("Degrees the visitor may turn away before the panel moves in front again.")] float m_FollowAfter = 50f;

        Step m_Step = Step.Waiting;
        int m_Page;
        // Per item: the answer button lit on screen, and the one already in the CSV (-1 = none).
        int[] m_Choices;
        int[] m_Written;
        Transform m_Head;
        float m_Yaw;
        bool m_Placed;
        Coroutine m_Opening;

        public Step Current => m_Step;
        public bool Shown => m_Panel != null && m_Panel.gameObject.activeSelf;
        /// <summary>Index into <see cref="PostSurveyItems.Pages"/> of the table on screen.</summary>
        public int Page => m_Page;
        /// <summary>The answer button chosen for an item of <see cref="PostSurveyItems.All"/>, or -1.</summary>
        public int ChoiceOf(int item) => m_Choices[item];
        public bool CanGoOn => m_Next != null && m_Next.interactable;
        public bool CanGoBack => m_Back != null && m_Back.gameObject.activeSelf;

        void Awake()
        {
            for (var r = 0; r < m_Rows.Length; r++)
            {
                for (var i = 0; i < m_Rows[r].Options.Length; i++)
                {
                    var (row, option) = (r, i);
                    m_Rows[r].Options[i].onClick.AddListener(() => Choose(row, option));
                }
            }

            m_Start.onClick.AddListener(StartQuestions);
            m_Back.onClick.AddListener(Back);
            m_Next.onClick.AddListener(Next);
            m_IntroText.text = PostSurveyItems.Intro;
            m_EndText.text = PostSurveyItems.End;
            m_Panel.gameObject.SetActive(false);
        }

        void OnEnable()
        {
            if (m_Session != null)
                m_Session.Logged += OnSessionLogged;
        }

        void OnDisable()
        {
            if (m_Session != null)
                m_Session.Logged -= OnSessionLogged;
        }

        void OnSessionLogged(string evt, PerfumeBottle bottle, int layer, float hold)
        {
            if (evt == "leave" && m_Step == Step.Waiting && m_Opening == null && ParticipantSession.HasId)
                m_Opening = StartCoroutine(OpenInShowroom());
        }

        /// <summary>Waits until the world has gone and the showroom shows, then opens the survey.</summary>
        IEnumerator OpenInShowroom()
        {
            var worlds = m_Session != null ? m_Session.Worlds : null;
            while (worlds != null && worlds.Current != PerfumeWorldManager.State.Entrance)
                yield return null;
            m_Opening = null;
            Open();
        }

        /// <summary>Shows the intro; the bottles are hidden from now on. Called by itself after Back, or by a test.</summary>
        public void Open()
        {
            if (m_Step != Step.Waiting)
                return;

            m_Step = Step.Intro;
            SetBottlesShown(false);
            m_Placed = false;
            m_Panel.gameObject.SetActive(true);
            m_Intro.SetActive(true);
            m_Question.SetActive(false);
            m_End.SetActive(false);
            Write("survey_start", "", "");
        }

        void StartQuestions()
        {
            if (m_Step != Step.Intro)
                return;
            m_Step = Step.Asking;
            m_Page = 0;
            m_Choices = new int[PostSurveyItems.All.Count];
            m_Written = new int[PostSurveyItems.All.Count];
            for (var i = 0; i < m_Choices.Length; i++)
                m_Choices[i] = m_Written[i] = -1;
            m_Intro.SetActive(false);
            m_Question.SetActive(true);
            ShowPage();
        }

        void ShowPage()
        {
            var (first, count) = PostSurveyItems.Pages[m_Page];
            m_Progress.text = $"Part {m_Page + 1} of {PostSurveyItems.Pages.Count}";
            m_Section.text = PostSurveyItems.All[first].Section;

            // The first row's scale heads the table; a row with another scale shows its own end words.
            var headings = PostSurveyItems.All[first].Headings;
            for (var i = 0; i < m_Headings.Length; i++)
            {
                var used = headings != null && i < headings.Length;
                m_Headings[i].gameObject.SetActive(used);
                if (!used)
                    continue;
                var column = SurveyRow.Column(i, headings.Length, m_Columns, m_Gap);
                var rect = m_Headings[i].rectTransform;
                rect.anchorMin = new Vector2(column.x, rect.anchorMin.y);
                rect.anchorMax = new Vector2(column.y, rect.anchorMax.y);
                m_Headings[i].text = headings[i];
            }

            var height = Mathf.Min((m_Table.y - m_Table.x) / count, m_MaxRow);
            for (var r = 0; r < m_Rows.Length; r++)
            {
                m_Rows[r].gameObject.SetActive(r < count);
                if (r >= count)
                    continue;
                var rect = (RectTransform)m_Rows[r].transform;
                rect.anchorMin = new Vector2(0f, m_Table.y - (r + 1) * height);
                rect.anchorMax = new Vector2(1f, m_Table.y - r * height);
                var item = PostSurveyItems.All[first + r];
                m_Rows[r].Show(item, headings != null && item.Headings == headings, m_Columns, m_Gap);
            }

            m_Back.gameObject.SetActive(m_Page > 0);
            Paint();
        }

        /// <summary>Selects an answer in a row of the table on screen; another click changes it.</summary>
        public void Choose(int row, int option)
        {
            if (m_Step != Step.Asking)
                return;
            var (first, count) = PostSurveyItems.Pages[m_Page];
            if (row < 0 || row >= count || option < 0 || option >= PostSurveyItems.All[first + row].Options.Length)
                return;
            m_Choices[first + row] = option;
            Paint();
        }

        /// <summary>Rows of the table on screen that still have no answer.</summary>
        int OpenRows()
        {
            var (first, count) = PostSurveyItems.Pages[m_Page];
            var open = 0;
            for (var i = first; i < first + count; i++)
            {
                if (m_Choices[i] < 0)
                    open++;
            }

            return open;
        }

        /// <summary>Writes the answers of the table and shows the next one, or the end after the last.</summary>
        public void Next()
        {
            if (m_Step != Step.Asking || OpenRows() > 0)
                return;

            var (first, count) = PostSurveyItems.Pages[m_Page];
            for (var i = first; i < first + count; i++)
            {
                // Going forward again after Back adds a line only for the answers that were changed.
                if (m_Written[i] == m_Choices[i])
                    continue;
                var item = PostSurveyItems.All[i];
                m_Written[i] = m_Choices[i];
                Write("answer", item.Code, item.Value(m_Choices[i]).ToString(CultureInfo.InvariantCulture));
            }

            if (m_Page + 1 < PostSurveyItems.Pages.Count)
            {
                m_Page++;
                ShowPage();
                return;
            }

            m_Step = Step.Done;
            m_Question.SetActive(false);
            m_End.SetActive(true);
            Write("survey_end", "", "");
        }

        /// <summary>Returns to the table before, to correct a wrong click.</summary>
        public void Back()
        {
            if (m_Step != Step.Asking || m_Page == 0)
                return;
            m_Page--;
            ShowPage();
        }

        void Paint()
        {
            var (first, count) = PostSurveyItems.Pages[m_Page];
            for (var r = 0; r < count; r++)
                m_Rows[r].Paint(m_Choices[first + r], m_OptionColor, m_ChosenColor);
            var open = OpenRows();
            m_Next.interactable = open == 0;
            m_Hint.text = open == 0 ? "Press Next to continue." : open == 1 ? "1 answer left" : $"{open} answers left";
        }

        void Write(string evt, string obj, string value)
        {
            if (m_Log != null)
                m_Log.Write(evt, obj, value, -1);
        }

        void SetBottlesShown(bool shown)
        {
            if (m_Session == null || m_Session.Bottles == null)
                return;
            foreach (var bottle in m_Session.Bottles)
            {
                if (bottle != null)
                    bottle.SetShown(shown);
            }
        }

        void LateUpdate()
        {
            if (!Shown)
                return;
            if (m_Head == null)
            {
                var camera = Camera.main;
                if (camera == null)
                    return;
                m_Head = camera.transform;
            }

            var forward = m_Head.forward;
            var yaw = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
            if (!m_Placed || Mathf.Abs(Mathf.DeltaAngle(m_Yaw, yaw)) > m_FollowAfter)
            {
                m_Yaw = yaw;
                m_Placed = true;
            }

            var direction = Quaternion.Euler(0f, m_Yaw, 0f) * Vector3.forward;
            var position = m_Head.position + direction * m_Distance + Vector3.down * m_Drop;
            m_Panel.transform.SetPositionAndRotation(position, Quaternion.LookRotation(position - m_Head.position, Vector3.up));
        }
    }
}
