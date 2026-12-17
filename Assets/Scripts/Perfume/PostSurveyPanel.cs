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
    /// world mid-survey. One question per panel (<see cref="PostSurveyItems"/>): no answer is selected when a
    /// question appears, and Next stays locked until one is chosen. Every answer is written straight to the
    /// participant's CSV as event "answer", object = item code, value = the chosen number.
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
        [SerializeField] TMP_Text m_QuestionText;
        [SerializeField] Button[] m_Options;
        [SerializeField] TMP_Text m_Low;
        [SerializeField] TMP_Text m_High;
        [SerializeField] TMP_Text m_Hint;
        [SerializeField] Button m_Next;

        [Header("End")]
        [SerializeField] GameObject m_End;
        [SerializeField] TMP_Text m_EndText;

        [Header("Look")]
        [SerializeField] Color m_OptionColor = new Color(0.914f, 0.898f, 0.871f);
        [SerializeField] Color m_ChosenColor = new Color(0.788f, 0.647f, 0.478f);
        [SerializeField, Tooltip("Left and right edge of the row of answer buttons (0-1 of the panel width).")] Vector2 m_RowEdges = new Vector2(0.05f, 0.95f);
        [SerializeField, Tooltip("Gap between answer buttons (0-1 of the panel width).")] float m_Gap = 0.012f;

        [Header("Placement")]
        [SerializeField, Tooltip("Metres in front of the eyes.")] float m_Distance = 0.65f;
        [SerializeField, Tooltip("Metres below eye height.")] float m_Drop = 0.1f;
        [SerializeField, Tooltip("Degrees the visitor may turn away before the panel moves in front again.")] float m_FollowAfter = 50f;

        Step m_Step = Step.Waiting;
        int m_Index;
        int m_Choice = -1;
        Transform m_Head;
        float m_Yaw;
        bool m_Placed;
        Coroutine m_Opening;

        public Step Current => m_Step;
        public bool Shown => m_Panel != null && m_Panel.gameObject.activeSelf;
        /// <summary>Index into <see cref="PostSurveyItems.All"/> of the question on screen.</summary>
        public int Index => m_Index;
        /// <summary>The answer button chosen for the question on screen, or -1.</summary>
        public int Choice => m_Choice;
        public bool CanGoOn => m_Next != null && m_Next.interactable;

        void Awake()
        {
            for (var i = 0; i < m_Options.Length; i++)
            {
                var option = i;
                m_Options[i].onClick.AddListener(() => Choose(option));
            }

            m_Start.onClick.AddListener(StartQuestions);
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
            m_Index = 0;
            m_Intro.SetActive(false);
            m_Question.SetActive(true);
            ShowItem();
        }

        void ShowItem()
        {
            var item = PostSurveyItems.All[m_Index];
            m_Progress.text = $"{m_Index + 1} / {PostSurveyItems.All.Count}";
            m_Section.text = item.Section;
            m_QuestionText.text = item.Question;
            m_Low.text = item.LowLabel;
            m_High.text = item.HighLabel;

            // Lay the buttons out evenly over the row, as many as this question has answers.
            var count = Mathf.Min(item.Options.Length, m_Options.Length);
            var width = (m_RowEdges.y - m_RowEdges.x - m_Gap * (count - 1)) / count;
            for (var i = 0; i < m_Options.Length; i++)
            {
                var used = i < count;
                m_Options[i].gameObject.SetActive(used);
                if (!used)
                    continue;
                var rect = (RectTransform)m_Options[i].transform;
                var left = m_RowEdges.x + i * (width + m_Gap);
                rect.anchorMin = new Vector2(left, rect.anchorMin.y);
                rect.anchorMax = new Vector2(left + width, rect.anchorMax.y);
                m_Options[i].GetComponentInChildren<TMP_Text>().text = item.Options[i];
            }

            m_Choice = -1;
            Paint();
        }

        /// <summary>Selects an answer for the question on screen; another click changes it.</summary>
        public void Choose(int option)
        {
            if (m_Step != Step.Asking || option < 0 || option >= PostSurveyItems.All[m_Index].Options.Length)
                return;
            m_Choice = option;
            Paint();
        }

        /// <summary>Writes the chosen answer and moves on. Does nothing while no answer is chosen.</summary>
        public void Next()
        {
            if (m_Step != Step.Asking || m_Choice < 0)
                return;

            var item = PostSurveyItems.All[m_Index];
            Write("answer", item.Code, item.Value(m_Choice).ToString(CultureInfo.InvariantCulture));
            m_Index++;
            if (m_Index < PostSurveyItems.All.Count)
            {
                ShowItem();
                return;
            }

            m_Step = Step.Done;
            m_Choice = -1;
            m_Question.SetActive(false);
            m_End.SetActive(true);
            Write("survey_end", "", "");
        }

        void Paint()
        {
            for (var i = 0; i < m_Options.Length; i++)
                m_Options[i].targetGraphic.color = i == m_Choice ? m_ChosenColor : m_OptionColor;
            m_Next.interactable = m_Choice >= 0;
            m_Hint.text = m_Choice >= 0 ? "" : "Please choose an answer.";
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
