using System.Collections.Generic;

namespace Perfume
{
    /// <summary>One question of the post-survey in the headset: one table row, one answer.</summary>
    public readonly struct SurveyItem
    {
        /// <summary>Written to the CSV as the object of the answer line, e.g. pi_1.</summary>
        public readonly string Code;
        /// <summary>Title of the table; items in a row with the same section share one screen.</summary>
        public readonly string Section;
        public readonly string Question;
        /// <summary>The answer buttons, left to right. Their values are FirstValue, FirstValue + 1, ...</summary>
        public readonly string[] Options;
        public readonly int FirstValue;
        /// <summary>Words for the first and the last answer (empty when every answer is a word).</summary>
        public readonly string LowLabel, HighLabel;
        /// <summary>The word for every answer, shown as table headings; null when only the ends have words.</summary>
        public readonly string[] Headings;

        public SurveyItem(string code, string section, string question, string[] options, int firstValue, string low, string high, string[] headings = null)
        {
            Code = code;
            Section = section;
            Question = question;
            Options = options;
            FirstValue = firstValue;
            LowLabel = low;
            HighLabel = high;
            Headings = headings;
        }

        public int Value(int option) => FirstValue + option;
    }

    /// <summary>
    /// The questions of the post-survey, in the order they are shown, one table per section. The wording of wtb_* and att_* must stay
    /// identical to the pre-survey on the laptop (H1 compares them), and the symptoms identical to the
    /// pre-survey's symptom list. To change a question, change it here and in Qualtrics.
    /// </summary>
    public static class PostSurveyItems
    {
        public const string Intro = "You have finished exploring the fragrance world. Please answer a few questions before you take off your headset.\n\nTouch your answer with a finger, or point at it and pinch.";
        public const string End = "Thank you! You have completed the study.\n\nPlease wait. A team member will help you take off the headset.";

        static readonly string[] k_Seven = { "1", "2", "3", "4", "5", "6", "7" };
        static readonly string[] k_Symptom = { "None", "Slight", "Moderate", "Severe" };

        // Same seven words as the pre-survey's agreement tables in Qualtrics.
        static readonly string[] k_AgreeWords = { "Strongly disagree", "Disagree", "Somewhat disagree", "Neither agree nor disagree", "Somewhat agree", "Agree", "Strongly agree" };

        const string k_Symptoms = "How You Feel Right Now\nPlease indicate whether you currently experience each symptom.";

        static SurveyItem Agree(string code, string section, string question) => new SurveyItem(code, section, question, k_Seven, 1, k_AgreeWords[0], k_AgreeWords[6], k_AgreeWords);
        static SurveyItem Seven(string code, string section, string question, string low, string high) => new SurveyItem(code, section, question, k_Seven, 1, low, high);
        static SurveyItem Symptom(string code, string symptom) => new SurveyItem(code, k_Symptoms, symptom, k_Symptom, 0, "", "", k_Symptom);

        public static readonly IReadOnlyList<SurveyItem> All = new[]
        {
            Agree("pi_1", "The perfume you just experienced", "If I were going to buy a perfume, I would consider buying this one."),
            Agree("pi_2", "The perfume you just experienced", "The likelihood that I would buy this perfume is high."),
            Agree("pi_3", "The perfume you just experienced", "My willingness to buy this perfume is high."),
            Agree("fit", "The perfume and the world", "The environment fits this perfume."),
            Agree("ing_like", "The perfume and the world", "I like the ingredients (notes) of this perfume."),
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
            // Same five symptoms, same order and wording as the pre-survey's symptom table (sym_pre_1-5).
            Symptom("sym_post_1", "General discomfort"),
            Symptom("sym_post_2", "Nausea"),
            Symptom("sym_post_3", "Eye strain"),
            Symptom("sym_post_4", "Headache"),
            Symptom("sym_post_5", "Dizziness (eyes closed)"),
        };

        /// <summary>Most answer buttons any question has; the panel is built with this many.</summary>
        public const int MaxOptions = 7;
        /// <summary>Most questions on one screen; the panel is built with this many rows.</summary>
        public const int MaxRows = 5;

        /// <summary>The screens: which items of <see cref="All"/> each one shows.</summary>
        public static readonly IReadOnlyList<(int First, int Count)> Pages = MakePages();

        static List<(int, int)> MakePages()
        {
            var pages = new List<(int, int)>();
            var first = 0;
            for (var i = 1; i <= All.Count; i++)
            {
                if (i < All.Count && All[i].Section == All[first].Section)
                    continue;
                pages.Add((first, i - first));
                first = i;
            }

            return pages;
        }
    }
}
