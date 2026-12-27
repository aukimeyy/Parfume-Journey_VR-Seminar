using UnityEngine;

namespace Perfume
{
    /// <summary>
    /// Every value of the hand interaction in one place (Phase 6.1): closing the hand, how the bottle settles in it, and the
    /// spray press of the holding hand's index finger. Starting values: tune them here after a Quest test
    /// (Assets/Perfume/HandSettings.asset). The same for both hands and all four worlds.
    /// </summary>
    [CreateAssetMenu(menuName = "Perfume/Hand Settings")]
    public class HandSettings : ScriptableObject
    {
        [Header("Closed hand (curl: 0 straight, 1 bent)")]
        [Range(0f, 1f), Tooltip("Middle, ring and little finger: bent enough to pick up.")] public float closeCurl = 0.6f;
        [Range(0f, 1f), Tooltip("Middle, ring and little finger: straight enough to let go.")] public float openCurl = 0.4f;
        [Range(0f, 1f), Tooltip("The index must be bent too to pick up, so a poke (index straight) is no fist.")] public float indexCloseCurl = 0.5f;
        [Range(0f, 1f), Tooltip("The cap in a closed hand only: the index straighter than this lets go. While a bottle or an ingredient is held the index is free.")] public float indexOpenCurl = 0.3f;
        [Range(1, 3), Tooltip("How many of the middle, ring and little fingers must be bent.")] public int fingersNeeded = 2;
        [Range(0f, 1f), Tooltip("Middle, ring and little finger while a bottle or an ingredient is held: straighter than this lets it go.")] public float bottleOpenCurl = 0.4f;

        [Header("Pinch (0 open, 1 closed; the cap, the strip). Run menu 6d after a change")]
        [Range(0f, 1f), Tooltip("Thumb and index this close take something. The sample asked for a perfect 1.")] public float pinchPress = 0.85f;
        [Range(0f, 1f), Tooltip("Thumb and index farther apart than this let it go.")] public float pinchRelease = 0.7f;

        [Header("The bottle settles in the hand")]
        [Tooltip("Metres from the index knuckle out along the palm normal to the top of the nozzle.")] public float nozzleOut = 0.045f;
        [Tooltip("Metres the top of the nozzle stands above the index knuckle, along the bottle.")] public float nozzleAbove = 0.01f;
        [Tooltip("The bottle is moved by at most this (m).")] public float settleMax = 0.04f;
        [Tooltip("Seconds the bottle takes to settle.")] public float settleSeconds = 0.12f;

        [Header("One-hand press: the box above the glass (in the bottle's space)")]
        [Tooltip("Width and depth (m) of the box, centred on the bottle.")] public float boxWidth = 0.09f;
        [Tooltip("Height (m) above the base where it begins: the shoulder of the glass, so fingers round the glass stay below.")] public float boxBottom = 0.056f;
        [Tooltip("Height (m) above the base where it ends.")] public float boxTop = 0.136f;
        [Tooltip("Height (m) above the base the index tip must rest at or above to get ready (the nozzle's top is at 0.0757): an index that stays bent round the bottle lies lower, so squeezing the bottle is no press.")] public float restBottom = 0.07f;
        [Tooltip("...or here, if it is close to the nozzle: over the nozzle a finger can only lie on it (Quest test, 26 Dec).")] public float restBottomNear = 0.06f;
        [Tooltip("So near (m) to the bottle's axis is close to the nozzle. An index bent round the bottle is about 0.03 away.")] public float nearNozzle = 0.025f;
        [Tooltip("Height (m) above the base the tip must have come down to for a press to count, so nothing sprays while the finger is still in the air.")] public float pressTop = 0.1f;

        [Header("One-hand press: the movement")]
        [Tooltip("Only an index tip the headset really sees counts, not one it works out from the rest of the hand.")] public bool onlyTrackedTip = true;
        [Tooltip("Seconds the index tip must rest in the box before a press counts.")] public float readySeconds = 0.15f;
        [Tooltip("While getting ready the tip may move by at most this (m) along the bottle, so laying the finger on the nozzle is no press.")] public float restTravel = 0.005f;
        [Tooltip("Metres the tip moves down along the bottle, measured against the palm.")] public float pressTravel = 0.01f;
        [Range(0f, 1f), Tooltip("...or the index bends by this much.")] public float pressCurl = 0.12f;
        [Tooltip("Shortest and longest time (s) of a press.")] public float pressMinSeconds = 0.08f;
        public float pressMaxSeconds = 0.5f;
        [Range(0f, 1f), Tooltip("Part of the way the finger must come back before the next press.")] public float comeBack = 0.5f;
        [Tooltip("Metres the nozzle follows the finger down, at most.")] public float nozzleTravel = 0.004f;

        static HandSettings s_Defaults;

        /// <summary><paramref name="settings"/>, or the values above for objects made in code (tests).</summary>
        public static HandSettings Or(HandSettings settings)
        {
            if (settings != null)
                return settings;
            if (s_Defaults == null)
            {
                s_Defaults = CreateInstance<HandSettings>();
                s_Defaults.hideFlags = HideFlags.HideAndDontSave;
            }

            return s_Defaults;
        }
    }
}
