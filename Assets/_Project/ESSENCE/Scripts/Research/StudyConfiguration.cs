using UnityEngine;

namespace Essence
{
    /// <summary>The two presentation conditions of the pilot study.</summary>
    public enum StudyCondition
    {
        None,
        /// <summary>Condition A: the perfume in a neutral studio.</summary>
        NeutralPresentation,
        /// <summary>Condition B: the same perfume in its fragrance world.</summary>
        ImmersiveStorytelling,
    }

    /// <summary>How participants are spread over the two conditions.</summary>
    public enum ConditionAssignment
    {
        /// <summary>A, B, A, B ... across consenting participants (pre-balanced).</summary>
        Alternate,
        Random,
        AlwaysNeutral,
        AlwaysImmersive,
    }

    /// <summary>Everything the team may want to change about the study without touching code.</summary>
    [CreateAssetMenu(menuName = "ESSENCE/Study Configuration", fileName = "StudyConfiguration")]
    public class StudyConfiguration : ScriptableObject
    {
        public string studyId = "ESSENCE-PILOT-1";

        [Header("Standardised perfume shown to every participant")]
        public string topNoteId = "bergamot";
        public string heartNoteId = "jasmine";
        public string baseNoteId = "cedarwood";

        [Header("Procedure")]
        public ConditionAssignment assignment = ConditionAssignment.Alternate;
        [Tooltip("Finish is available after this many seconds in the presentation space.")]
        public float minimumEvaluationSeconds = 30f;
        [Tooltip("After this many seconds the participant is asked to finish.")]
        public float evaluationWindowSeconds = 150f;

        [Header("Consent screen (the team must approve this wording before testing real participants)")]
        public string consentTitle = "Research session";
        [TextArea(6, 14)]
        public string consentBody =
            "DRAFT – to be approved by the study team.\n" +
            "This session is part of a university seminar study. If you agree, the app stores what you do in " +
            "this experience (for example how long you look at and handle the perfume) under a random session code. " +
            "No name, voice, camera image or location is recorded, and nothing leaves this headset automatically. " +
            "You can stop at any time by taking off the headset.";

        [Header("Attention proxy (head direction, not eye tracking)")]
        public bool measureHeadDirectionDwell = true;
        [Tooltip("The product counts as 'looked at' while it is within this angle of the head's forward direction.")]
        public float dwellAngleDegrees = 15f;
        [Tooltip("The participant counts as 'at the display' within this horizontal distance.")]
        public float displayRadiusMeters = 1.5f;

        [Header("Storage")]
        [Tooltip("Folder under Application.persistentDataPath that receives the study files.")]
        public string dataFolderName = "EssenceStudy";
    }
}
