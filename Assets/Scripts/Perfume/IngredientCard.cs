using TMPro;
using UnityEngine;

namespace Perfume
{
    /// <summary>
    /// A small card beside an ingredient while a hand holds it: what the ingredient brings to this perfume, from the
    /// profile's <see cref="IngredientResponse"/> (title, subtitle, body). It shows on every pick-up while the ingredient's
    /// tone shows, and fades out when the hand lets go. It follows the ingredient, a little above it, and turns to face the
    /// visitor's head, upright, so it reads however the branch is turned; the move is smoothed against hand-tracking jitter.
    /// No sound, light, particles or log line; not something to touch (no raycaster, no collider). Any ingredient can have one.
    /// As a follow-up card (the naseberry's look-around card, 2026-12-21) it stays where the builder put it and shows the
    /// profile's follow-up text, body only, once per visit: a while after the ingredient's response starts, while its tone shows.
    /// </summary>
    [RequireComponent(typeof(Canvas), typeof(CanvasGroup))]
    public class IngredientCard : MonoBehaviour
    {
        public enum CardKind { WhileHeld, FollowUp }

        [SerializeField, Tooltip("While held: beside the ingredient while a hand holds it. Follow-up: fixed, once per visit after the response starts.")]
        CardKind m_Kind = CardKind.WhileHeld;
        [SerializeField, Tooltip("The ingredient this card belongs to.")] BaseIngredient m_Ingredient;
        [SerializeField, Tooltip("Follow-up only: the objects of the ingredient (the naseberry's halves); it waits while one is held.")]
        BaseIngredient[] m_Watch = new BaseIngredient[0];
        [SerializeField] TMP_Text m_Title;
        [SerializeField] TMP_Text m_Subtitle;
        [SerializeField] TMP_Text m_Body;
        [SerializeField, Tooltip("Seconds to fade in when picked up, and out when let go.")] float m_FadeSeconds = 0.25f;
        [SerializeField, Tooltip("Metres above the middle of the ingredient.")] float m_Lift = 0.12f;
        [SerializeField, Tooltip("Metres from the ingredient towards the head, so the card sits in front of the branch, not in it.")] float m_TowardsHead = 0.03f;
        [SerializeField, Tooltip("Seconds the card takes to catch up with the ingredient (smooths the tracked hand's jitter).")] float m_FollowSeconds = 0.08f;

        Canvas m_Canvas;
        CanvasGroup m_Group;
        PerfumeSession m_Session;
        Collider m_Body3D;
        Vector3 m_Velocity;
        float m_Alpha;
        bool m_Filled;
        float m_StartedAt = -1f;
        float m_ShownAt = -1f;
        bool m_Done;

        /// <summary>The ingredient this card belongs to.</summary>
        public BaseIngredient Ingredient => m_Ingredient;
        public CardKind Kind => m_Kind;

        /// <summary>The card wants to be seen now (it may still be fading in).</summary>
        public bool Showing { get; private set; }

        /// <summary>0 hidden, 1 fully shown.</summary>
        public float Alpha => m_Alpha;

        public string Title => m_Title != null ? m_Title.text : "";
        public string Subtitle => m_Subtitle != null ? m_Subtitle.text : "";
        public string Body => m_Body != null ? m_Body.text : "";

        /// <summary>The rule: held, in the world, its tone showing, and there is text to show.</summary>
        public static bool ShouldShow(bool held, bool inWorld, int currentLayer, int ingredientLayer, bool hasCard) =>
            held && inWorld && currentLayer == ingredientLayer && hasCard;

        void Awake()
        {
            m_Canvas = GetComponent<Canvas>();
            m_Group = GetComponent<CanvasGroup>();
            m_Group.interactable = false;
            m_Group.blocksRaycasts = false;
            m_Session = FindFirstObjectByType<PerfumeSession>();
            if (m_Ingredient != null)
                m_Body3D = m_Ingredient.GetComponent<Collider>();
            SetAlpha(0f);
        }

        IngredientResponse Response()
        {
            var profile = m_Session != null && m_Session.Worlds != null ? m_Session.Worlds.ActiveProfile : null;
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

        void UpdateFollowUp(IngredientResponse response)
        {
            if (m_Done || m_Session == null || response == null || string.IsNullOrWhiteSpace(response.followUpBody))
            {
                Showing = false;
                return;
            }

            var ingredient = m_Ingredient.IngredientName;
            if (m_Session.FollowUpDone(ingredient))
            {
                m_Done = true;
                Showing = false;
                return;
            }

            if (m_StartedAt < 0f && m_Session.HasPicked(ingredient))
                m_StartedAt = Time.time;
            var inWorld = m_Session.Entered && m_Session.Worlds.Current == PerfumeWorldManager.State.InWorld;
            var tone = response.onlyInLayer >= 0 ? response.onlyInLayer : m_Ingredient.Layer;
            var anyHeld = false;
            foreach (var part in m_Watch)
                anyHeld |= part != null && part.IsHeld;
            var show = FollowUpShows(m_StartedAt < 0f ? -1f : Time.time - m_StartedAt, inWorld && m_Session.Layer == tone, anyHeld,
                m_ShownAt < 0f ? -1f : Time.time - m_ShownAt, response.followUpDelay, response.followUpSeconds, response.followUpLatest, out var done);
            if (show && m_ShownAt < 0f)
            {
                m_ShownAt = Time.time;
                if (m_Body != null) m_Body.text = response.followUpBody;
            }

            if (done)
            {
                m_Done = true;
                m_Session.MarkFollowUpDone(ingredient);
            }

            Showing = show;
        }

        void LateUpdate()
        {
            if (m_Ingredient == null)
                return;
            if (m_Kind == CardKind.FollowUp)
            {
                // Fixed where the builder put it; only fades.
                UpdateFollowUp(Response());
                var goal = Showing ? 1f : 0f;
                if (m_Alpha != goal)
                    SetAlpha(Mathf.MoveTowards(m_Alpha, goal, Time.deltaTime / Mathf.Max(0.01f, m_FadeSeconds)));
                return;
            }

            var response = Response();
            var inWorld = m_Session != null && m_Session.Entered && m_Session.Worlds.Current == PerfumeWorldManager.State.InWorld;
            var show = ShouldShow(m_Ingredient.IsHeld && m_Ingredient.CardReady, inWorld, m_Session != null ? m_Session.Layer : -1, m_Ingredient.Layer, response != null && response.HasCard);

            if (show && !m_Filled)
            {
                // The words come from the profile when first needed, so a change of copy needs no rebuild.
                if (m_Title != null) m_Title.text = response.cardTitle;
                if (m_Subtitle != null) m_Subtitle.text = response.cardSubtitle;
                if (m_Body != null) m_Body.text = response.cardBody;
                m_Filled = true;
            }

            // From hidden it starts in its place; from then on it glides after the ingredient.
            var wasHidden = m_Alpha <= 0f;
            Showing = show;
            var target = show ? 1f : 0f;
            if (m_Alpha != target)
                SetAlpha(Mathf.MoveTowards(m_Alpha, target, Time.deltaTime / Mathf.Max(0.01f, m_FadeSeconds)));
            if (m_Alpha > 0f)
                Follow(snap: wasHidden);
        }

        void SetAlpha(float alpha)
        {
            m_Alpha = alpha;
            m_Group.alpha = alpha;
            // Hidden means not drawn at all: no draw calls while nobody holds the ingredient.
            m_Canvas.enabled = alpha > 0f;
        }

        /// <summary>Where the card goes: above the ingredient, a little towards the head, facing the head, upright.</summary>
        public static Pose Place(Vector3 ingredient, Vector3 head, float lift, float towardsHead)
        {
            var flat = head - ingredient;
            flat.y = 0f;
            var towards = flat.sqrMagnitude > 1e-6f ? flat.normalized : Vector3.back;
            var position = ingredient + Vector3.up * lift + towards * towardsHead;
            var look = position - head;
            // A world-space canvas reads from its back: it faces away from the viewer.
            var rotation = look.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(look, Vector3.up) : Quaternion.identity;
            return new Pose(position, rotation);
        }

        void Follow(bool snap)
        {
            var head = Camera.main;
            if (head == null)
                return;
            var centre = m_Body3D != null ? m_Body3D.bounds.center : m_Ingredient.transform.position;
            var pose = Place(centre, head.transform.position, m_Lift, m_TowardsHead);
            if (snap)
            {
                m_Velocity = Vector3.zero;
                transform.SetPositionAndRotation(pose.position, pose.rotation);
                return;
            }

            var position = Vector3.SmoothDamp(transform.position, pose.position, ref m_Velocity, m_FollowSeconds);
            var rotation = Quaternion.Slerp(transform.rotation, pose.rotation, 1f - Mathf.Exp(-Time.deltaTime / Mathf.Max(0.01f, m_FollowSeconds)));
            transform.SetPositionAndRotation(position, rotation);
        }
    }
}
