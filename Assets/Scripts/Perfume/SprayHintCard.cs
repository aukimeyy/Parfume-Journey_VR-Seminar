using TMPro;
using UnityEngine;

namespace Perfume
{
    /// <summary>
    /// The three spray hints (2026-12-21, spray flow revised), the same in every world. The strip stays on its stone.
    /// <list type="bullet">
    /// <item><b>Aim</b> (<see cref="AimWords"/>, Phase 6.1): shows in the world while the visit's bottle is held with its
    /// cap off and the strip is not yet damp. It hides when the strip is damp, when the cap goes back on, when the bottle is
    /// let go, and when the world ends. After 10 s of this without a spray it also names the other hand
    /// (<see cref="AimWordsOtherHand"/>); a spray, letting go or the cap start the 10 s again. It follows the bottle.</item>
    /// <item><b>Pick up</b> (<see cref="PickUpWords"/>): shows in the world once the strip is damp and not held,
    /// until the first time it is picked up while damp (then never again in this visit), and when the world ends. It
    /// stands above the strip, facing the head.</item>
    /// <item><b>Remove cap</b> (words from the profile's capHintText, "Remove the cap."): shows in the last tone only
    /// (<see cref="LastTone"/>, 2026-12-24), at the earliest <see cref="RemoveCapAfter"/> seconds after arriving, while the
    /// cap is on, whether the bottle is held or stands on the rock, so the visitor can look around first. It hides when the cap comes off and when the
    /// world ends, and stays away once the strip was sprayed in this visit. It stands above the bottle.</item>
    /// </list>
    /// An ingredient's card goes before them, and only one card is ever drawn, off the strip and everything else near
    /// (<see cref="WorldCard"/>). No sound, no log, nothing to touch.
    /// </summary>
    public class SprayHintCard : WorldCard
    {
        public enum Kind { Aim, PickUp, RemoveCap }

        /// <summary>The aim card's words, the same in every world.</summary>
        public const string AimWords = "Aim at the strip and press the top with your index finger.";

        /// <summary>The aim card's words once nothing was sprayed for <see cref="OtherHandAfter"/> seconds.</summary>
        public const string AimWordsOtherHand = AimWords + "\nYou can also press with your other hand.";

        /// <summary>The pick-up card's words, the same in every world.</summary>
        public const string PickUpWords = "Want to smell it? Pick it up.";

        /// <summary>Seconds the aim card shows without a spray before it names the other hand.</summary>
        public const float OtherHandAfter = 10f;

        /// <summary>Seconds after arriving in the world before the card that asks for the cap to be taken off may show.</summary>
        public const float RemoveCapAfter = 30f;

        /// <summary>The only tone in which that card shows: base, the last one.</summary>
        public const int LastTone = 2;

        [SerializeField] Kind m_Kind = Kind.Aim;
        [SerializeField] TMP_Text m_Text;

        bool m_PickedUpDamp;
        bool m_WasSprayed;
        float m_AimSeconds;

        public Kind CardKind => m_Kind;
        public string Text => m_Text != null ? m_Text.text : "";
        /// <summary>Seconds since the visitor arrived in the world, counted as the visit's own time limit counts them.</summary>
        public float SecondsInWorld { get; private set; }

        protected override int Rank => 0;

        /// <summary>Card 1: in the world, cap off, bottle held, strip not yet damp.</summary>
        public static bool ShouldShowAim(bool inWorld, bool capOff, bool bottleHeld, bool stripDamp) =>
            inWorld && capOff && bottleHeld && !stripDamp;

        /// <summary>Card 3: in the last tone, in the world for <see cref="RemoveCapAfter"/> seconds, cap on, strip never sprayed in this visit.</summary>
        public static bool ShouldShowRemoveCap(bool inWorld, int tone, float secondsInWorld, bool capOn, bool sprayed) =>
            inWorld && tone == LastTone && secondsInWorld >= RemoveCapAfter && capOn && !sprayed;

        /// <summary>Card 2: in the world, strip damp and not held, not yet picked up since it became damp.</summary>
        public static bool ShouldShowPickUp(bool inWorld, bool stripDamp, bool stripHeld, bool pickedUpSinceDamp) =>
            inWorld && stripDamp && !stripHeld && !pickedUpSinceDamp;

        /// <summary>Phase 6.1: the aim card names the other hand once it has shown this long without a spray.</summary>
        public static bool ShouldNameOtherHand(float secondsWithoutSpray) => secondsWithoutSpray >= OtherHandAfter;

        protected override void OnEnable()
        {
            base.OnEnable();
            if (Session != null)
                Session.Sprayed += OnSprayed;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (Session != null)
                Session.Sprayed -= OnSprayed;
        }

        void OnSprayed(PerfumeBottle bottle, Transform nozzle) => m_AimSeconds = 0f;

        /// <summary>The bottle the card follows: the one in the hand, or for the cap card the visit's bottle wherever it is.</summary>
        PerfumeBottle Bottle => Session == null ? null : m_Kind == Kind.RemoveCap ? Session.Assigned : Session.Active;

        protected override bool WantsToShow()
        {
            if (InWorld)
                SecondsInWorld += Time.deltaTime;
            var damp = Paper != null && Paper.IsSprayed;
            var paperHeld = Paper != null && Paper.IsHeld;
            m_WasSprayed |= damp;
            if (damp && paperHeld)
                m_PickedUpDamp = true;
            if (m_Kind == Kind.PickUp)
                return ShouldShowPickUp(InWorld, damp, paperHeld, m_PickedUpDamp);

            var bottle = Bottle;
            if (m_Kind == Kind.RemoveCap)
                return ShouldShowRemoveCap(InWorld, Session.Layer, SecondsInWorld, bottle != null && bottle.Cap != null && bottle.Cap.IsOn, m_WasSprayed);

            var held = bottle != null && bottle.IsHeld;
            var aims = ShouldShowAim(InWorld, bottle != null && bottle.Cap != null && !bottle.Cap.IsOn, held, damp);
            if (!aims)
                m_AimSeconds = 0f;
            else if (Showing)
                m_AimSeconds += Time.deltaTime;
            return aims;
        }

        protected override void Fill()
        {
            if (m_Kind == Kind.Aim)
            {
                Write(m_Text, ShouldNameOtherHand(m_AimSeconds) ? AimWordsOtherHand : AimWords);
            }
            else if (m_Kind == Kind.RemoveCap)
            {
                // From the world's profile (capHintText), when it has any.
                var profile = Session.Worlds.ActiveProfile;
                if (profile != null && !string.IsNullOrWhiteSpace(profile.capHintText))
                    Write(m_Text, profile.capHintText);
            }
        }

        protected override bool Follows(out Vector3 middle)
        {
            middle = Vector3.zero;
            if (m_Kind == Kind.PickUp)
            {
                if (Paper == null)
                    return false;
                middle = Paper.transform.position;
                return true;
            }

            var bottle = Bottle;
            if (bottle == null)
                return false;
            // The bottle's pivot is at its base: its middle is 6 cm up.
            middle = bottle.transform.position + Vector3.up * 0.06f;
            return true;
        }
    }
}
