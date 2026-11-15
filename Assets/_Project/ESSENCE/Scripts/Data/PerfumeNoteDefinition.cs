using System;
using System.Collections.Generic;
using UnityEngine;

namespace Essence
{
    /// <summary>How strongly a note pulls the perfume towards one fragrance world.</summary>
    [Serializable]
    public struct EnvironmentInfluence
    {
        public EnvironmentProfile profile;
        [Tooltip("Editable design weight. It expresses an artistic association, not a perceptual measurement.")]
        public float weight;
    }

    /// <summary>One selectable fragrance note. All text, colours and world associations live here.</summary>
    [CreateAssetMenu(menuName = "ESSENCE/Perfume Note", fileName = "Note")]
    public class PerfumeNoteDefinition : ScriptableObject
    {
        [Tooltip("Stable identifier written to the study logs.")]
        public string id;
        public string displayName;
        public NoteLayer layer;
        public ScentFamily family;
        [Tooltip("Three descriptors, e.g. 'citrus, fresh, bright'.")]
        public string description;
        [Tooltip("One word used in the 'Primary impression' line, e.g. 'Bright'.")]
        public string impression;
        [TextArea, Tooltip("Lower-case clause used in the fragrance story, written for this note's layer.")]
        public string storyClause;

        [Header("Look")]
        public Color primaryColor = Color.white;
        public Color accentColor = Color.white;
        [Tooltip("Tint mixed into the sun light of the fragrance world.")]
        public Color lightTint = Color.white;
        [Range(0f, 1f)] public float lightTintStrength = 0.15f;
        [Tooltip("Name of the accent group this note switches on in every world (objects named 'Accent_<tag>').")]
        public string accentTag;
        public Sprite icon;

        [Header("Sound")]
        public AudioClip selectCue;

        [Header("World associations")]
        public List<EnvironmentInfluence> environmentInfluences = new List<EnvironmentInfluence>();
    }
}
