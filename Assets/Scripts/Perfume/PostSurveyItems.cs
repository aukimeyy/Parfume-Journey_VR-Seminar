using System.Collections.Generic;

namespace Perfume
{
    /// <summary>One question of the post-survey in the headset: one panel, one answer.</summary>
    public readonly struct SurveyItem
    {
        /// <summary>Written to the CSV as the object of the answer line, e.g. pi_1.</summary>
        public readonly string Code;
        /// <summary>Shown above the question, e.g. "Buying perfume online".</summary>
        public readonly string Section;
        public readonly string Question;
        /// <summary>The answer buttons, left to right. Their values are FirstValue, FirstValue + 1, ...</summary>
        public readonly string[] Options;
        public readonly int FirstValue;
        /// <summary>Words under the first and the last button (empty when the buttons carry words).</summary>
        public readonly string LowLabel, HighLabel;

        public SurveyItem(string code, string section, string question, string[] options, int firstValue, string low, string high)
        {
            Code = code;
            Section = section;
            Question = question;
            Options = options;
            FirstValue = firstValue;
            LowLabel = low;
            HighLabel = high;
        }

        public int Value(int option) => FirstValue + option;
    }

    /// <summary>
    /// The questions of the post-survey, in the order they are shown. The wording of wtb_* and att_* must stay
    /// identical to the pre-survey on the laptop (H1 compares them), and the symptoms identical to the
    /// pre-survey's symptom list. To change a question, change it here and in Qualtrics.
    /// </summary>
    public static class PostSurveyItems
    {
        public const string Intro = "You have finished exploring the fragrance world. Please answer a few questions before you take off your headset.\n\nPoint at your answer and press the trigger to select it.";
        public const string End = "Thank you! You have completed the study.\n\nPlease wait. A team member will help you take off the headset.";

        static readonly string[] k_Seven = { "1", "2", "3", "4", "5", "6", "7" };
        static readonly string[] k_Symptom = { "None", "Slight", "Moderate", "Severe" };

        const string k_Disagree = "Strongly disagree";
        const string k_Agree = "Strongly agree";
        const string k_Symptoms = "How you feel right now: how much does this symptom affect you right now?";

        static SurveyItem Agree(string code, string section, string question) => new SurveyItem(code, section, question, k_Seven, 1, k_Disagree, k_Agree);
        static SurveyItem Seven(string code, string section, string question, string low, string high) => new SurveyItem(code, section, question, k_Seven, 1, low, high);
        static SurveyItem Symptom(string code, string symptom) => new SurveyItem(code, k_Symptoms, symptom, k_Symptom, 0, "", "");

        public static readonly IReadOnlyList<SurveyItem> All = new[]
        {
            Agree("pi_1", "The perfume you just experienced", "If I were going to buy a perfume, I would consider buying this one."),
            Agree("pi_2", "The perfume you just experienced", "The likelihood that I would buy this perfume is high."),
            Agree("pi_3", "The perfume you just experienced", "My willingness to buy this perfume is high."),
            Agree("fit", "The perfume and the world", "The environment fits this perfume."),
            Agree("ing_like", "The perfume and the world", "I like the ingredients (notes) of this perfume."),
            Seven("pleasure", "The perfume and the world", "How do you feel right now?", "Very unpleasant", "Very pleasant"),
            Agree("wtb_1", "Buying perfume online", "I would be willing to buy a perfume online without smelling it in a store first."),
            Agree("wtb_2", "Buying perfume online", "I would feel confident choosing a perfume in an online shop."),
            Agree("wtb_3", "Buying perfume online", "Buying perfume online is a good option for me."),
            Agree("att_1", "Your impression of BYREDO", "I have a positive opinion of BYREDO."),
            Agree("att_2", "Your impression of BYREDO", "I like BYREDO."),
            Agree("att_3", "Your impression of BYREDO", "BYREDO is an appealing brand to me."),
            Seven("ipq_g1", "The virtual world", "In the virtual world I had a sense of \"being there\".", "Not at all", "Very much"),
            Seven("ipq_sp", "The virtual world", "I felt present in the virtual space.", "Did not feel present", "Felt present"),
            Seven("ipq_inv", "The virtual world", "I was completely captivated by the virtual world.", "Fully disagree", "Fully agree"),
            Seven("ipq_real", "The virtual world", "How real did the virtual world seem to you?", "Completely unreal", "Completely real"),
            Symptom("vrsq_post_1", "General discomfort"),
            Symptom("vrsq_post_2", "Fatigue"),
            Symptom("vrsq_post_3", "Eye strain"),
            Symptom("vrsq_post_4", "Difficulty focusing"),
            Symptom("vrsq_post_5", "Headache"),
            Symptom("vrsq_post_6", "Fullness of the head"),
            Symptom("vrsq_post_7", "Blurred vision"),
            Symptom("vrsq_post_8", "Dizziness (eyes closed)"),
            Symptom("vrsq_post_9", "Vertigo"),
            Symptom("nausea_post", "Nausea"),
        };

        /// <summary>Most answer buttons any question has; the panel is built with this many.</summary>
        public const int MaxOptions = 7;
    }
}
