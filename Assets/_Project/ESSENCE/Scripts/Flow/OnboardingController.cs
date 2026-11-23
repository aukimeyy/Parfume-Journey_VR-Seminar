using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Essence
{
    /// <summary>
    /// The welcome panel and the short tutorial: point and select, grab and release, teleport, choose an
    /// ingredient. One instruction is shown at a time and the camera is never moved for the visitor.
    /// </summary>
    public class OnboardingController : MonoBehaviour
    {
        public enum Step
        {
            Idle,
            Point,
            Grab,
            Teleport,
            Ingredient,
            Done,
        }

        [Header("Welcome panel")]
        [SerializeField] TMP_Text m_Title;
        [SerializeField] TMP_Text m_Body;
        [SerializeField] TMP_Text m_StepLabel;
        [SerializeField] GameObject m_StartButtons;
        [SerializeField] GameObject m_ContinueButton;
        [SerializeField] GameObject m_SkipButton;

        [Header("Second read-out at the creation station")]
        [SerializeField] TMP_Text m_StationHint;

        [Header("Practice")]
        [SerializeField] XRGrabInteractable[] m_PracticeObjects;
        [SerializeField] Transform m_Rig;
        [SerializeField] GameObject m_TeleportMarker;
        [SerializeField] PerfumeComposer m_Composer;
        [SerializeField] float m_TeleportDistance = 0.8f;

        Vector3 m_RigStart;
        bool m_GrabSeen;

        public Step Current { get; private set; } = Step.Idle;
        public bool WasSkipped { get; private set; }

        /// <summary>Raised when the tutorial is finished or skipped.</summary>
        public event Action Completed;

        /// <summary>Raised on every step change (for the study log).</summary>
        public event Action<Step> StepChanged;

        void OnEnable()
        {
            if (m_PracticeObjects != null)
            {
                foreach (var practice in m_PracticeObjects)
                {
                    if (practice == null) continue;
                    practice.selectEntered.AddListener(OnPracticeGrabbed);
                    practice.selectExited.AddListener(OnPracticeReleased);
                }
            }

            if (m_Composer != null)
                m_Composer.SelectionChanged += OnSelectionChanged;
        }

        void OnDisable()
        {
            if (m_PracticeObjects != null)
            {
                foreach (var practice in m_PracticeObjects)
                {
                    if (practice == null) continue;
                    practice.selectEntered.RemoveListener(OnPracticeGrabbed);
                    practice.selectExited.RemoveListener(OnPracticeReleased);
                }
            }

            if (m_Composer != null)
                m_Composer.SelectionChanged -= OnSelectionChanged;
        }

        void Update()
        {
            // Teleporting moves the rig; walking in the room does not, so this only reacts to a teleport.
            if (Current == Step.Teleport && m_Rig != null && (m_Rig.position - m_RigStart).magnitude >= m_TeleportDistance)
                Show(Step.Ingredient);
        }

        /// <summary>The welcome screen with the start buttons.</summary>
        public void ShowWelcome(string message = null)
        {
            Current = Step.Idle;
            WasSkipped = false;
            SetPanel("ESSENCE", message ?? "Create a fragrance. Enter its world.\n\nPoint at a button and pinch your thumb and index finger (or press the trigger) to begin.", string.Empty, true, false, false);
            SetMarker(false);
            SetStationHint(string.Empty);
        }

        /// <summary>A plain message on the welcome panel with no buttons (used between phases).</summary>
        public void ShowMessage(string title, string body)
        {
            SetPanel(title, body, string.Empty, false, false, false);
        }

        /// <summary>Starts the tutorial. Skipping is offered to Demo visitors only.</summary>
        public void Begin(bool allowSkip)
        {
            WasSkipped = false;
            m_AllowSkip = allowSkip;
            Show(Step.Point);
        }

        /// <summary>The Continue button of the first step.</summary>
        public void Continue()
        {
            if (Current == Step.Point)
                Show(Step.Grab);
        }

        /// <summary>The Skip Tutorial button.</summary>
        public void Skip()
        {
            if (Current == Step.Idle || Current == Step.Done)
                return;

            WasSkipped = true;
            Finish();
        }

        bool m_AllowSkip;

        void Show(Step step)
        {
            Current = step;
            switch (step)
            {
                case Step.Point:
                    SetPanel("Point and select", "Point your hand or a controller at a button so the ray touches it, then pinch (or press the trigger).\n\nTry it on Continue.", "Step 1 of 4", false, true, m_AllowSkip);
                    break;
                case Step.Grab:
                    m_GrabSeen = false;
                    SetPanel("Grab and release", "Go to the table beside you. Reach for an object or point at it, pinch and hold (or hold the grip button) to pick it up, then let go.", "Step 2 of 4", false, false, m_AllowSkip);
                    break;
                case Step.Teleport:
                    m_RigStart = m_Rig != null ? m_Rig.position : Vector3.zero;
                    SetMarker(true);
                    SetPanel("Teleport", "Point at the glowing circle on the floor and pinch to move there. With a controller, push the thumbstick forward, aim the arc at it and release.", "Step 3 of 4", false, false, m_AllowSkip);
                    break;
                case Step.Ingredient:
                    SetMarker(false);
                    SetPanel("Choose an ingredient", "Pick up any vial at the stations to choose that note.", "Step 4 of 4", false, false, m_AllowSkip);
                    SetStationHint("Pick up any vial (pinch and hold, or hold the grip button) to choose that note. You can change your mind at any time.");
                    break;
            }

            StepChanged?.Invoke(step);
        }

        void OnPracticeGrabbed(SelectEnterEventArgs args)
        {
            if (Current == Step.Grab)
                m_GrabSeen = true;
        }

        void OnPracticeReleased(SelectExitEventArgs args)
        {
            if (Current == Step.Grab && m_GrabSeen)
                Show(Step.Teleport);
        }

        void OnSelectionChanged(NoteLayer layer, PerfumeNoteDefinition note)
        {
            if (Current == Step.Ingredient && note != null && isActiveAndEnabled)
                StartCoroutine(FinishSoon());
        }

        IEnumerator FinishSoon()
        {
            Current = Step.Done;
            SetStationHint("That is all you need. Choose one top, one heart and one base note.");
            yield return new WaitForSeconds(1.5f);
            Finish();
        }

        void Finish()
        {
            Current = Step.Done;
            SetMarker(false);
            SetStationHint(string.Empty);
            SetPanel("ESSENCE", "Choose one top, one heart and one base note at the stations, then create your perfume.", string.Empty, false, false, false);
            StepChanged?.Invoke(Step.Done);
            Completed?.Invoke();
        }

        void SetPanel(string title, string body, string step, bool startButtons, bool continueButton, bool skipButton)
        {
            if (m_Title != null) m_Title.text = title;
            if (m_Body != null) m_Body.text = body;
            if (m_StepLabel != null) m_StepLabel.text = step;
            if (m_StartButtons != null) m_StartButtons.SetActive(startButtons);
            if (m_ContinueButton != null) m_ContinueButton.SetActive(continueButton);
            if (m_SkipButton != null) m_SkipButton.SetActive(skipButton);
        }

        void SetMarker(bool visible)
        {
            if (m_TeleportMarker != null)
                m_TeleportMarker.SetActive(visible);
        }

        void SetStationHint(string text)
        {
            if (m_StationHint != null)
                m_StationHint.text = text;
        }
    }
}
