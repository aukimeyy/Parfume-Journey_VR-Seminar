using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Essence
{
    public enum ExperienceMode
    {
        Demo,
        Research,
    }

    public enum ExperienceState
    {
        Welcome,
        Consent,
        Onboarding,
        Creating,
        PerfumeReady,
        InPresentation,
        Complete,
    }

    /// <summary>
    /// The one place that knows the order of the journey:
    /// Welcome → (Consent) → Onboarding → Creation → Perfume ready → Presentation space → Complete.
    /// It connects the other components and holds no perfume logic of its own. UI buttons call its
    /// public methods.
    /// </summary>
    public class ExperienceFlowController : MonoBehaviour
    {
        [Header("Components")]
        [SerializeField] PerfumeComposer m_Composer;
        [SerializeField] PerfumeAtelierController m_Atelier;
        [SerializeField] PerfumeBottle m_Bottle;
        [SerializeField] FragranceEnvironmentController m_Environments;
        [SerializeField] EnvironmentTransitionController m_Transition;
        [SerializeField] OnboardingController m_Onboarding;
        [SerializeField] ExperienceCompletionController m_Completion;
        [SerializeField] FragranceStoryPresenter m_PresentationCard;
        [SerializeField] NoteInfoPoint[] m_InfoPoints;
        [SerializeField] IngredientSample[] m_Samples;
        [SerializeField] EssenceAudio m_Audio;

        [Header("Research")]
        [SerializeField] StudySessionManager m_Session;
        [SerializeField] ResearchConsentController m_Consent;

        [Header("Places")]
        [SerializeField] Transform m_AtelierStart;
        [SerializeField] Transform m_AtelierReturn;
        [SerializeField] Transform m_PresentationArrival;
        [SerializeField] XRSocketInteractor m_AtelierSocket;
        [SerializeField] XRSocketInteractor m_PresentationSocket;

        public ExperienceMode Mode { get; private set; } = ExperienceMode.Demo;
        public ExperienceState State { get; private set; } = ExperienceState.Welcome;

        /// <summary>Raised whenever the journey moves to another state.</summary>
        public event Action<ExperienceState> StateChanged;

        void OnEnable()
        {
            if (m_Onboarding != null)
            {
                m_Onboarding.Completed += OnOnboardingCompleted;
                m_Onboarding.StepChanged += OnOnboardingStep;
            }

            if (m_Atelier != null)
            {
                m_Atelier.PerfumeReady += OnPerfumeReady;
                m_Atelier.CreationRejected += OnCreationRejected;
            }

            if (m_Consent != null)
            {
                m_Consent.ConsentGiven += OnConsentGiven;
                m_Consent.ConsentDeclined += OnConsentDeclined;
            }

            if (m_Bottle != null)
                m_Bottle.Grabbed += OnBottleGrabbed;
            if (m_Composer != null)
                m_Composer.SelectionChanged += OnSelectionChanged;

            if (m_Samples != null)
            {
                foreach (var sample in m_Samples)
                    if (sample != null) sample.PickedUp += OnSamplePickedUp;
            }

            if (m_InfoPoints != null)
            {
                foreach (var point in m_InfoPoints)
                    if (point != null) point.Activated += OnInfoPointActivated;
            }
        }

        void OnDisable()
        {
            if (m_Onboarding != null)
            {
                m_Onboarding.Completed -= OnOnboardingCompleted;
                m_Onboarding.StepChanged -= OnOnboardingStep;
            }

            if (m_Atelier != null)
            {
                m_Atelier.PerfumeReady -= OnPerfumeReady;
                m_Atelier.CreationRejected -= OnCreationRejected;
            }

            if (m_Consent != null)
            {
                m_Consent.ConsentGiven -= OnConsentGiven;
                m_Consent.ConsentDeclined -= OnConsentDeclined;
            }

            if (m_Bottle != null)
                m_Bottle.Grabbed -= OnBottleGrabbed;
            if (m_Composer != null)
                m_Composer.SelectionChanged -= OnSelectionChanged;

            if (m_Samples != null)
            {
                foreach (var sample in m_Samples)
                    if (sample != null) sample.PickedUp -= OnSamplePickedUp;
            }

            if (m_InfoPoints != null)
            {
                foreach (var point in m_InfoPoints)
                    if (point != null) point.Activated -= OnInfoPointActivated;
            }
        }

        void Start()
        {
            EnterWelcome(null);
        }

        // ------------------------------------------------------------------ Buttons

        /// <summary>Welcome panel: "Begin" (Demo Mode with tutorial).</summary>
        public void StartDemo()
        {
            if (State != ExperienceState.Welcome)
                return;

            Mode = ExperienceMode.Demo;
            SetState(ExperienceState.Onboarding);
            // The last tutorial step is choosing a vial, so the stations open now.
            if (m_Composer != null)
                m_Composer.SetLocked(false);
            if (m_Onboarding != null)
                m_Onboarding.Begin(true);
            else
                OnOnboardingCompleted();
        }

        /// <summary>Welcome panel: "Skip tutorial" (Demo Mode, straight to creation).</summary>
        public void StartDemoWithoutTutorial()
        {
            if (State != ExperienceState.Welcome)
                return;

            Mode = ExperienceMode.Demo;
            SetState(ExperienceState.Onboarding);
            OnOnboardingCompleted();
        }

        /// <summary>Welcome panel: "Research session" (for the researcher).</summary>
        public void StartResearch()
        {
            if (State != ExperienceState.Welcome || m_Session == null || m_Consent == null)
                return;

            Mode = ExperienceMode.Research;
            SetState(ExperienceState.Consent);
            if (m_Onboarding != null)
                m_Onboarding.ShowMessage("Research session", "Please read the information on the panel beside this one.");
            m_Consent.Show(m_Session.Config, m_Session.PrepareSession());
        }

        /// <summary>Doorway: "Enter" / "View the perfume".</summary>
        public void EnterPresentation()
        {
            if (State != ExperienceState.PerfumeReady || m_Atelier == null || m_Atelier.Perfume == null || m_Transition == null)
                return;

            var perfume = m_Atelier.Perfume;
            var neutral = Mode == ExperienceMode.Research && m_Session != null && m_Session.Condition == StudyCondition.NeutralPresentation;
            m_Transition.Run(m_PresentationArrival, () =>
            {
                if (m_Environments != null)
                    m_Environments.ShowWorld(perfume, neutral);
                if (m_Bottle != null)
                    m_Bottle.MoveToSocket(m_PresentationSocket);
                if (m_PresentationCard != null)
                    m_PresentationCard.Show(perfume, Mode == ExperienceMode.Demo);
                if (m_InfoPoints != null)
                {
                    foreach (var point in m_InfoPoints)
                        if (point != null) point.SetNote(perfume.Recipe.Get(point.Layer));
                }

                if (m_Completion != null)
                {
                    if (Mode == ExperienceMode.Research && m_Session != null && m_Session.Config != null)
                        m_Completion.ShowResearchControls(m_Session.Config.minimumEvaluationSeconds, m_Session.Config.evaluationWindowSeconds);
                    else
                        m_Completion.ShowDemoControls(perfume.Name);
                }
            }, () =>
            {
                SetState(ExperienceState.InPresentation);
                if (m_Session != null && m_Environments != null && m_Environments.CurrentSpace != null)
                    m_Session.PresentationStarted(m_Environments.CurrentSpace.id, m_PresentationSocket != null ? m_PresentationSocket.transform : null);
            });
        }

        /// <summary>Presentation space: "Return to atelier" (Demo Mode).</summary>
        public void ReturnToAtelier()
        {
            if (State != ExperienceState.InPresentation || Mode != ExperienceMode.Demo || m_Transition == null)
                return;

            m_Transition.Run(m_AtelierReturn, () =>
            {
                if (m_Environments != null)
                    m_Environments.ShowAtelier();
                if (m_Bottle != null)
                    m_Bottle.MoveToSocket(m_AtelierSocket);
                if (m_Completion != null)
                    m_Completion.Hide();
            }, () => SetState(ExperienceState.PerfumeReady));
        }

        /// <summary>Presentation space: "Finish".</summary>
        public void Finish()
        {
            if (State != ExperienceState.InPresentation)
                return;

            SetState(ExperienceState.Complete);
            var sessionId = m_Session != null ? m_Session.SessionId : string.Empty;
            if (m_Session != null)
                m_Session.EndSession("completed");
            if (m_Audio != null)
                m_Audio.Play(m_Audio.complete, 0.7f);
            if (m_Completion != null)
                m_Completion.ShowComplete(Mode == ExperienceMode.Research, sessionId);
        }

        /// <summary>"Start again" / "Next participant": back to the welcome screen with nothing left over.</summary>
        public void Restart()
        {
            if (m_Transition == null || !m_Transition.Run(m_AtelierStart, () => EnterWelcome(null)))
                EnterWelcome(null);
        }

        // ------------------------------------------------------------------ Journey

        void EnterWelcome(string message)
        {
            if (m_Session != null)
                m_Session.ClearSession();

            Mode = ExperienceMode.Demo;
            if (m_Environments != null)
                m_Environments.ShowAtelier();
            if (m_Completion != null)
                m_Completion.Hide();
            if (m_Consent != null)
                m_Consent.Hide();
            if (m_PresentationCard != null)
                m_PresentationCard.Hide();
            if (m_Atelier != null)
                m_Atelier.ResetCreation();
            if (m_Composer != null)
                m_Composer.SetLocked(true);
            if (m_Bottle != null)
                m_Bottle.MoveToSocket(m_AtelierSocket);
            if (m_Onboarding != null)
                m_Onboarding.ShowWelcome(message);
            SetState(ExperienceState.Welcome);
        }

        void OnConsentGiven()
        {
            if (State != ExperienceState.Consent)
                return;

            var perfume = CreateStudyPerfume();
            if (perfume == null)
            {
                EnterWelcome("The study perfume is not configured. Please tell the researcher.");
                return;
            }

            m_StudyPerfume = perfume;
            m_Session.BeginSession(perfume);
            SetState(ExperienceState.Onboarding);
            if (m_Composer != null)
                m_Composer.SetLocked(false);
            if (m_Onboarding != null)
                m_Onboarding.Begin(false);
            else
                OnOnboardingCompleted();
        }

        void OnConsentDeclined()
        {
            // No session was started, so nothing has been written for this person.
            EnterWelcome("No data is being recorded.\n\nYou can still explore the experience: choose Begin.");
        }

        CreatedPerfume m_StudyPerfume;

        CreatedPerfume CreateStudyPerfume()
        {
            if (m_Composer == null || m_Composer.Catalog == null || m_Session == null || m_Session.Config == null)
                return null;

            var catalog = m_Composer.Catalog;
            var config = m_Session.Config;
            var recipe = new PerfumeRecipe(catalog.Find(config.topNoteId), catalog.Find(config.heartNoteId), catalog.Find(config.baseNoteId));
            var perfume = PerfumeFactory.Create(catalog, recipe, out var message);
            if (perfume == null)
                Debug.LogError("[ESSENCE] Study perfume is invalid: " + message, this);
            return perfume;
        }

        void OnOnboardingCompleted()
        {
            if (State != ExperienceState.Onboarding)
                return;

            if (Mode == ExperienceMode.Research)
            {
                // Familiarisation is over: every participant now sees the same, pre-defined perfume.
                if (m_Composer != null)
                {
                    m_Composer.ResetSelections();
                    m_Composer.SetLocked(true);
                }

                if (m_Onboarding != null)
                    m_Onboarding.ShowMessage("Thank you", "The practice is complete. Today's perfume is being prepared on the pedestal. When the doorway opens, go to it and choose View the perfume.");
                SetState(ExperienceState.Creating);
                if (m_Atelier != null)
                    m_Atelier.PresentPerfume(m_StudyPerfume, "Today's perfume is ready", "View the perfume");
                return;
            }

            if (m_Composer != null)
                m_Composer.SetLocked(false);
            SetState(ExperienceState.Creating);
        }

        void OnPerfumeReady(CreatedPerfume perfume)
        {
            SetState(ExperienceState.PerfumeReady);
            if (m_Session != null)
                m_Session.Log("perfume_ready", perfume.Recipe.ToId(), State.ToString());
        }

        void OnCreationRejected(string message)
        {
            if (m_Session != null)
                m_Session.Log("creation_rejected", message, State.ToString());
        }

        void OnOnboardingStep(OnboardingController.Step step)
        {
            if (m_Session != null)
                m_Session.Log("onboarding_step", step.ToString(), State.ToString());
        }

        void OnBottleGrabbed()
        {
            if (m_Session != null)
                m_Session.CountBottleGrab();
        }

        void OnSamplePickedUp(IngredientSample sample)
        {
            if (m_Session != null && sample.Note != null)
                m_Session.CountIngredientInteraction(sample.Note.id);
        }

        void OnSelectionChanged(NoteLayer layer, PerfumeNoteDefinition note)
        {
            if (m_Session != null)
                m_Session.Log("note_selected", note != null ? note.id : "cleared:" + layer, State.ToString());
        }

        void OnInfoPointActivated(PerfumeNoteDefinition note)
        {
            if (m_Session != null)
                m_Session.CountInfoPoint(note.id);
        }

        void SetState(ExperienceState state)
        {
            State = state;
            if (m_Session != null)
                m_Session.Log("state_changed", state.ToString(), state.ToString());
            StateChanged?.Invoke(state);
        }
    }
}
