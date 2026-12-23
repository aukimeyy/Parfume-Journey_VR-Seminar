using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Perfume
{
    /// <summary>
    /// What all cards of a world share (Phase 6.3). Only one is ever drawn: an ingredient's card goes before a spray hint,
    /// and among equals the one whose thing was picked up last; the next one fades in when the last one is gone. A card
    /// that follows something stands above it, upright, facing the head, smoothed against the tracked hand's jitter, where
    /// it covers nothing (<see cref="CardClearance"/>). Not something to touch; not drawn at all while hidden.
    /// </summary>
    [RequireComponent(typeof(Canvas), typeof(CanvasGroup))]
    public abstract class WorldCard : MonoBehaviour
    {
        const string k_Tray = "Still Life";
        const int k_Strip = 0, k_Glass = 1, k_Cap = 2, k_Panel = 3, k_TraySlot = 4, k_FirstItem = 5;
        // The strip is thin and what the visit is about: rather anything else covered than that.
        const float k_StripPrice = CardClearance.Never * 10f;
        // The tray may be covered when leaving it free takes the card further away than this (m).
        const float k_TrayPrice = 0.14f;
        static readonly Bounds s_Strip = new Bounds(Vector3.zero, new Vector3(0.01f, 0.12f, 0.0015f));
        static readonly List<WorldCard> s_Cards = new List<WorldCard>();

        [SerializeField, Tooltip("Seconds to fade in and out.")] float m_FadeSeconds = 0.25f;
        [SerializeField, Tooltip("Metres above the middle of what it follows.")] float m_Lift = 0.14f;
        [SerializeField, Tooltip("Metres from there towards the head.")] float m_TowardsHead = 0.03f;
        [SerializeField, Tooltip("Seconds the card takes to catch up.")] float m_FollowSeconds = 0.08f;

        Canvas m_Canvas;
        CanvasGroup m_Group;
        PerfumeMenu m_Menu;
        BaseIngredient[] m_Items;
        CardClearance m_Clearance;
        readonly Renderer[] m_Trays = new Renderer[3];
        PerfumeBottle m_BoxesOf;
        BoxCollider m_GlassBox;
        BoxCollider m_CapBox;
        Vector3 m_Velocity;
        float m_WantedSince;
        bool m_Wanted;

        protected PerfumeSession Session { get; private set; }
        protected TestPaper Paper { get; private set; }

        /// <summary>It has something to say now; it shows when it is its turn.</summary>
        public bool Wants { get; private set; }

        /// <summary>It is this card's turn (it may still be fading in, or waiting for the last one to fade out).</summary>
        public bool Showing { get; private set; }

        /// <summary>0 hidden, 1 fully shown.</summary>
        public float Alpha { get; private set; }

        protected bool InWorld => Session != null && Session.Entered && Session.Worlds != null && Session.Worlds.Current == PerfumeWorldManager.State.InWorld;

        /// <summary>The higher rank goes first.</summary>
        protected abstract int Rank { get; }

        /// <summary>When its thing was picked up; the later one goes first.</summary>
        protected virtual float Since => m_WantedSince;

        /// <summary>The rule: does it have something to say now?</summary>
        protected abstract bool WantsToShow();

        /// <summary>Every frame while it is its turn: brings the words up to date.</summary>
        protected abstract void Fill();

        /// <summary>The middle of what it follows; false for a card that stays where it is.</summary>
        protected abstract bool Follows(out Vector3 middle);

        /// <summary>Among cards that want to show: does this one go first?</summary>
        public static bool GoesFirst(int rank, float since, int otherRank, float otherSince) =>
            rank != otherRank ? rank > otherRank : since > otherSince;

        protected virtual void Awake()
        {
            m_Canvas = GetComponent<Canvas>();
            m_Group = GetComponent<CanvasGroup>();
            m_Group.interactable = false;
            m_Group.blocksRaycasts = false;
            Session = FindFirstObjectByType<PerfumeSession>();
            m_Menu = FindFirstObjectByType<PerfumeMenu>();
            var rig = GetComponentInParent<WorldRig>();
            Paper = rig != null ? rig.GetComponentInChildren<TestPaper>(true) : null;
            m_Items = rig != null ? rig.GetComponentsInChildren<BaseIngredient>(true) : new BaseIngredient[0];
            for (var tone = 0; rig != null && tone < m_Trays.Length; tone++)
            {
                var tray = rig.SpawnGroup(tone) != null ? rig.SpawnGroup(tone).Find(k_Tray) : null;
                m_Trays[tone] = tray != null ? tray.GetComponent<Renderer>() : null;
            }

            var boxes = 0;
            foreach (var item in m_Items)
                boxes += item.GetComponents<BoxCollider>().Length;
            m_Clearance = new CardClearance(k_FirstItem + boxes);
            SetAlpha(0f);
        }

        protected virtual void OnEnable() => s_Cards.Add(this);

        protected virtual void OnDisable()
        {
            s_Cards.Remove(this);
            Wants = Showing = m_Wanted = false;
            SetAlpha(0f);
        }

        void LateUpdate()
        {
            Wants = WantsToShow();
            if (Wants && !m_Wanted)
                m_WantedSince = Time.time;
            m_Wanted = Wants;
            Showing = Wants && IsItsTurn();
            if (Showing)
                Fill();

            var wasHidden = Alpha <= 0f;
            var target = Showing ? 1f : 0f;
            if (Alpha != target && (!Showing || !wasHidden || IsAlone()))
                SetAlpha(Mathf.MoveTowards(Alpha, target, Time.deltaTime / Mathf.Max(0.01f, m_FadeSeconds)));
            if (Alpha > 0f && Follows(out var middle))
                Follow(middle, wasHidden);
        }

        bool IsItsTurn()
        {
            foreach (var other in s_Cards)
                if (other != this && other.Wants && !GoesFirst(Rank, Since, other.Rank, other.Since) &&
                    (GoesFirst(other.Rank, other.Since, Rank, Since) || other.GetInstanceID() > GetInstanceID()))
                    return false;
            return true;
        }

        /// <summary>No other card is drawn.</summary>
        bool IsAlone()
        {
            foreach (var other in s_Cards)
                if (other != this && other.Alpha > 0f)
                    return false;
            return true;
        }

        /// <summary>Does another card of at least this rank want to show?</summary>
        protected bool AnotherWants(int rank)
        {
            foreach (var other in s_Cards)
                if (other != this && other.Wants && other.Rank >= rank)
                    return true;
            return false;
        }

        void SetAlpha(float alpha)
        {
            Alpha = alpha;
            m_Group.alpha = alpha;
            m_Canvas.enabled = alpha > 0f;
        }

        /// <summary>Where a card wants to be: above the thing, a little towards the head, facing the head, upright.</summary>
        public static Pose Place(Vector3 thing, Vector3 head, float lift, float towardsHead)
        {
            var flat = head - thing;
            flat.y = 0f;
            var towards = flat.sqrMagnitude > 1e-6f ? flat.normalized : Vector3.back;
            var position = thing + Vector3.up * lift + towards * towardsHead;
            var look = position - head;
            // A world-space canvas reads from its back: it faces away from the viewer.
            var rotation = look.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(look, Vector3.up) : Quaternion.identity;
            return new Pose(position, rotation);
        }

        void Follow(Vector3 middle, bool snap)
        {
            var head = Camera.main;
            if (head == null)
                return;
            if (snap)
                m_Clearance.Forget();
            var pose = Place(middle, head.transform.position, m_Lift, m_TowardsHead);
            m_Clearance.Begin(pose, ((RectTransform)transform).sizeDelta * (transform.localScale.x * 0.5f), head.transform.position);
            AddThings();
            var move = m_Clearance.Solve();
            if (move != Vector2.zero)
            {
                pose.position += pose.right * move.x + pose.up * move.y;
                pose.rotation = Quaternion.LookRotation(pose.position - head.transform.position, Vector3.up);
            }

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

        /// <summary>Everything near that the card should leave free.</summary>
        void AddThings()
        {
            if (Paper != null)
                m_Clearance.Add(k_Strip, Paper.transform.localToWorldMatrix, s_Strip, k_StripPrice);
            AddBottle(Session != null ? Session.Assigned : null);
            if (m_Menu != null && m_Menu.TonesShown)
            {
                var panel = (RectTransform)m_Menu.TonePanel;
                m_Clearance.Add(k_Panel, panel.localToWorldMatrix, new Bounds(panel.rect.center, panel.rect.size), CardClearance.Never);
            }

            var tray = Session != null && Session.Layer >= 0 && Session.Layer < m_Trays.Length ? m_Trays[Session.Layer] : null;
            if (tray != null)
                m_Clearance.Add(k_TraySlot, tray.transform.localToWorldMatrix, tray.localBounds, k_TrayPrice);
            // Box by box: beside the thin top of a broom there is more room than beside its spread roots.
            var slot = k_FirstItem;
            foreach (var item in m_Items)
            {
                if (item == null)
                    continue;
                foreach (var box in item.Boxes)
                {
                    if (item.IsHeld)
                        m_Clearance.Add(slot, item.transform.localToWorldMatrix, new Bounds(box.center, box.size), CardClearance.Never);
                    slot++;
                }
            }
        }

        void AddBottle(PerfumeBottle bottle)
        {
            if (bottle != m_BoxesOf)
            {
                m_BoxesOf = bottle;
                m_GlassBox = bottle != null ? bottle.GetComponent<XRGrabInteractable>().colliders[0] as BoxCollider : null;
                m_CapBox = bottle != null && bottle.Cap != null ? bottle.Cap.GetComponent<BoxCollider>() : null;
            }

            if (m_GlassBox != null)
                m_Clearance.Add(k_Glass, m_GlassBox.transform.localToWorldMatrix, new Bounds(m_GlassBox.center, m_GlassBox.size), CardClearance.Never);
            if (m_CapBox != null && bottle.Cap.IsOn)
                m_Clearance.Add(k_Cap, m_CapBox.transform.localToWorldMatrix, new Bounds(m_CapBox.center, m_CapBox.size), CardClearance.Never);
        }

        protected static void Write(TMP_Text line, string words)
        {
            if (line != null && line.text != words)
                line.text = words;
        }
    }
}
