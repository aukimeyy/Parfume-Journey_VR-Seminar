using TMPro;
using UnityEngine;

namespace Perfume
{
    /// <summary>
    /// A small card beside an ingredient while a hand holds it: what the ingredient brings to this perfume, from the
    /// profile's <see cref="IngredientResponse"/> (title, subtitle, body). It shows on every pick-up while the ingredient's
    /// tone shows, and fades out when the hand lets go. It follows the ingredient, a little above it, and turns to face the
    /// visitor's head (<see cref="WorldCard"/>, which also shows only one card at a time and keeps it off everything near).
    /// No sound, light, particles or log line; not something to touch (no raycaster, no collider). Any ingredient can have one.
    /// As a follow-up card (the naseberry's look-around card, 2026-12-21) it stays where the builder put it and shows the
    /// profile's follow-up text, body only, once per visit: a while after the ingredient's response starts, while its tone shows.
    /// </summary>
    public class IngredientCard : WorldCard
    {
        public enum CardKind { WhileHeld, FollowUp }

        /// <summary>An ingredient's card goes before a spray hint.</summary>
        public const int CardRank = 1;

        [SerializeField, Tooltip("While held: beside the ingredient while a hand holds it. Follow-up: fixed, once per visit after the response starts.")]
        CardKind m_Kind = CardKind.WhileHeld;
        [SerializeField, Tooltip("The ingredient this card belongs to.")] BaseIngredient m_Ingredient;
        [SerializeField, Tooltip("Follow-up only: the objects of the ingredient (the naseberry's halves); it waits while one is held.")]
        BaseIngredient[] m_Watch = new BaseIngredient[0];
        [SerializeField] TMP_Text m_Title;
        [SerializeField] TMP_Text m_Subtitle;
        [SerializeField] TMP_Text m_Body;

        float m_HeldSince = -1f;
        float m_StartedAt = -1f;
        float m_ShownFor = -1f;
        bool m_Done;

        /// <summary>The ingredient this card belongs to.</summary>
        public BaseIngredient Ingredient => m_Ingredient;
        public CardKind Kind => m_Kind;
        public string Title => m_Title != null ? m_Title.text : "";
        public string Subtitle => m_Subtitle != null ? m_Subtitle.text : "";
        public string Body => m_Body != null ? m_Body.text : "";

        protected override int Rank => CardRank;

        /// <summary>From the pick-up, not from when the flower has opened: the item picked up last goes first.</summary>
        protected override float Since => m_Kind == CardKind.WhileHeld ? m_HeldSince : base.Since;

        /// <summary>The rule: held, in the world, its tone showing, and there is text to show.</summary>
        public static bool ShouldShow(bool held, bool inWorld, int currentLayer, int ingredientLayer, bool hasCard) =>
            held && inWorld && currentLayer == ingredientLayer && hasCard;

        IngredientResponse Response()
        {
            var profile = Session != null && Session.Worlds != null ? Session.Worlds.ActiveProfile : null;
            return profile != null && m_Ingredient != null ? profile.Response(m_Ingredient.IngredientName) : null;
        }

        /// <summary>
        /// The follow-up rule. Seconds since the response started (negative: not started), whether one of the ingredient's
        /// objects is held, seconds shown so far (negative: not yet). Returns whether it shows; <paramref name="done"/> once
        /// its one showing is over, or given up because the tone was left before it appeared.
        /// </summary>
        public static bool FollowUpShows(float sinceStart, bool inTone, bool anyHeld, float shownFor, float delay, float seconds, float latest, out bool done)
        {
            done = false;
            if (sinceStart < 0f)
                return false;
            if (!inTone)
            {
                done = true;
                return false;
            }

            if (shownFor >= 0f)
            {
                done = shownFor >= seconds;
                return !done;
            }

            return sinceStart >= delay && (!anyHeld || sinceStart >= latest);
        }

        protected override bool WantsToShow()
        {
            if (m_Ingredient == null)
                return false;
            var response = Response();
            if (m_Kind == CardKind.FollowUp)
                return FollowUpWants(response);
            if (!m_Ingredient.IsHeld)
                m_HeldSince = -1f;
            else if (m_HeldSince < 0f)
                m_HeldSince = Time.time;
            return ShouldShow(m_Ingredient.IsHeld && m_Ingredient.CardReady, InWorld, Session != null ? Session.Layer : -1, m_Ingredient.Layer, response != null && response.HasCard);
        }

        bool FollowUpWants(IngredientResponse response)
        {
            if (m_Done || Session == null || response == null || string.IsNullOrWhiteSpace(response.followUpBody))
                return false;
            var ingredient = m_Ingredient.IngredientName;
            if (Session.FollowUpDone(ingredient))
            {
                m_Done = true;
                return false;
            }

            if (m_StartedAt < 0f && Session.HasPicked(ingredient))
                m_StartedAt = Time.time;
            // Its seconds count only while it is seen: a card picked up in between may take its turn.
            if (Showing)
                m_ShownFor = Mathf.Max(0f, m_ShownFor) + Time.deltaTime;
            var tone = response.onlyInLayer >= 0 ? response.onlyInLayer : m_Ingredient.Layer;
            var busy = AnotherWants(CardRank);
            foreach (var part in m_Watch)
                busy |= part != null && part.IsHeld;
            var wants = FollowUpShows(m_StartedAt < 0f ? -1f : Time.time - m_StartedAt, InWorld && Session.Layer == tone, busy,
                m_ShownFor, response.followUpDelay, response.followUpSeconds, response.followUpLatest, out var done);
            if (done)
            {
                m_Done = true;
                Session.MarkFollowUpDone(ingredient);
            }

            return wants;
        }

        /// <summary>The words come from the profile when needed, so a change of copy needs no rebuild.</summary>
        protected override void Fill()
        {
            var response = Response();
            if (m_Kind == CardKind.FollowUp)
            {
                Write(m_Body, response.followUpBody);
                return;
            }

            Write(m_Title, response.cardTitle);
            Write(m_Subtitle, response.cardSubtitle);
            Write(m_Body, response.cardBody);
        }

        protected override bool Follows(out Vector3 middle)
        {
            middle = m_Kind == CardKind.WhileHeld ? m_Ingredient.Centre : Vector3.zero;
            return m_Kind == CardKind.WhileHeld;
        }
    }
}
