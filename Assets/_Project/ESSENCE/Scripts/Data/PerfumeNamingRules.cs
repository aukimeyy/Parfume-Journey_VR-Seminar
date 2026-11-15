using System;
using System.Collections.Generic;
using UnityEngine;

namespace Essence
{
    /// <summary>
    /// Deterministic, offline perfume names: a first word from the top + heart pair, a second word
    /// from the base note, and optional hand-written names for specific combinations.
    /// </summary>
    [CreateAssetMenu(menuName = "ESSENCE/Naming Rules", fileName = "NamingRules")]
    public class PerfumeNamingRules : ScriptableObject
    {
        [Serializable]
        public class FirstWord
        {
            public string topNoteId;
            public string heartNoteId;
            public string word;
        }

        [Serializable]
        public class SecondWord
        {
            public string baseNoteId;
            public string word;
        }

        [Serializable]
        public class NameOverride
        {
            public string topNoteId;
            public string heartNoteId;
            public string baseNoteId;
            public string name;
        }

        public List<FirstWord> firstWords = new List<FirstWord>();
        public List<SecondWord> secondWords = new List<SecondWord>();
        public List<NameOverride> overrides = new List<NameOverride>();
        public string fallbackName = "Signature Blend";
    }
}
