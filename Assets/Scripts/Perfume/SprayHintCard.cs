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
    /// (<see cref="AimWordsOtherHand"/>); a spray, letting go or the cap start the 10 s again. It follows the bottle like the
    /// ingredient card (above it, upright, facing the head, smoothed) and moves sideways when it would cover the strip
    /// (<see cref="CardClearance"/>).</item>
    /// <item><b>Pick up</b> ("Pick up the damp test strip."): shows in the world once the strip is damp and not held,
    /// until the first time it is picked up while damp (then never again in this visit), and when the world ends. It
    /// stands above the strip, facing the head.</item>
    /// <item><b>Remove cap</b> (2026-12-21; words from the profile's capHintText, "Remove the cap."): shows in the world while
    /// the visit's bottle is held with its cap on, each time it is picked up so, and hides when the cap comes off, when the
    /// bottle is let go and when the world ends. It takes the aim card's place above the bottle (never shown together).</item>
    /// </list>
    /// All fade in and out in 0.25 s and are off (not drawn) while hidden. No sound, no log, nothing to touch.
    /// </summary>
    [RequireComponent(typeof(Canvas), typeof(CanvasGroup))]
    public class SprayHintCard : MonoBehaviour
    {
        public enum Kind { Aim, PickUp, RemoveCap }

        /// <summary>The aim card's words, the same in every world.</summary>
        public const string AimWords = "Aim at the strip and press the top with your index finger.";

        /// <summary>The aim card's words once nothing was sprayed for <see cref="OtherHandAfter"/> seconds.</summary>
        public const string AimWordsOtherHand = AimWords + "\nYou can also press with your other hand.";

        /// <summary>Seconds the aim card shows without a spray before it names the other hand.</summary>
        public const float OtherHandAfter = 10f;

        [SerializeField] Kind m_Kind = Kind.Aim;
        [SerializeField] TMP_Text m_Text;
        [SerializeField] float m_FadeSeconds = 0.25f;
        [SerializeField, Tooltip("Metres above the middle of the bottle (aim card) or of the strip (pick-up card).")] float m_Lift = 0.14f;
        [SerializeField, Tooltip("Metres from the bottle or strip towards the head.")] float m_TowardsHead = 0.03f;
        [SerializeField] float m_FollowSeconds = 0.08f;

        Canvas m_Canvas;
        CanvasGroup m_Group;
        PerfumeSession m_Session;
        TestPaper m_Paper;
        Vector3 m_Velocity;
        float m_Alpha;
        bool m_PickedUpDamp;
        float m_AimSeconds;
        int m_Side;

        public Kind CardKind => m_Kind;
        public bool Showing { get; private set; }
        public float Alpha => m_Alpha;
        public string Text => m_Text != null ? m_Text.text : "";

        /// <summary>Card 1: in the world, cap off, bottle held, strip not yet damp.</summary>
        public static bool ShouldShowAim(bool inWorld, bool capOff, bool bottleHeld, bool stripDamp) =>
            inWorld && capOff && bottleHeld && !stripDamp;

        /// <summary>Card 3 (2026-12-21): in the world, the bottle held with its cap on; each time, until the cap is off.</summary>
        public static bool ShouldShowRemoveCap(bool inWorld, bool capOn, bool bottleHeld) => inWorld && capOn && bottleHeld;

        /// <summary>Card 2: in the world, strip damp and not held, not yet picked up since it became damp.</summary>
        public static bool ShouldShowPickUp(bool inWorld, bool stripDamp, bool stripHeld, bool pickedUpSinceDamp) =>
            inWorld && stripDamp && !stripHeld && !pickedUpSinceDamp;

        /// <summary>Phase 6.1: the aim card names the other hand once it has shown this long without a spray.</summary>
        public static bool ShouldNameOtherHand(float secondsWithoutSpray) => secondsWithoutSpray >= OtherHandAfter;

        void Awake()
        {
            m_Canvas = GetComponent<Canvas>();
            m_Group = GetComponent<CanvasGroup>();
            m_Group.interactable = false;
            m_Group.blocksRaycasts = false;
            m_Session = FindFirstObjectByType<PerfumeSession>();
            var rig = GetComponentInParent<WorldRig>();
            m_Paper = rig != null ? rig.GetComponentInChildren<TestPaper>(true) : null;
            SetAlpha(0f);
        }

        void OnEnable()
        {
            if (m_Session != null)
                m_Session.Sprayed += OnSprayed;
        }

        void OnDisable()
        {
            if (m_Session != null)
                m_Session.Sprayed -= OnSprayed;
        }

        void OnSprayed(PerfumeBottle bottle, Transform nozzle) => m_AimSeconds = 0f;

        PerfumeBottle Bottle => m_Session != null ? m_Session.Active : null;

        void LateUpdate()
        {
            var inWorld = m_Session != null && m_Session.Entered && m_Session.Worlds != null && m_Session.Worlds.Current == PerfumeWorldManager.State.InWorld;
            var damp = m_Paper != null && m_Paper.IsSprayed;
            var paperHeld = m_Paper != null && m_Paper.IsHeld;
            if (damp && paperHeld)
                m_PickedUpDamp = true;

            bool show;
            Transform anchor;
            if (m_Kind == Kind.Aim)
            {
                var bottle = Bottle;
                var capOff = bottle != null && bottle.Cap != null && !bottle.Cap.IsOn;
                show = ShouldShowAim(inWorld, capOff, bottle != null && bottle.IsHeld, damp);
                anchor = bottle != null ? bottle.transform : null;
                m_AimSeconds = show ? m_AimSeconds + Time.deltaTime : 0f;
                // Only while it shows, so the words never change during the fade out.
                if (show)
                    UseWords(ShouldNameOtherHand(m_AimSeconds) ? AimWordsOtherHand : AimWords);
            }
            else if (m_Kind == Kind.RemoveCap)
            {
                // The aim card's place above the bottle: the two never show together (cap on here, off there).
                var bottle = Bottle;
                var capOn = bottle != null && bottle.Cap != null && bottle.Cap.IsOn;
                show = ShouldShowRemoveCap(inWorld, capOn, bottle != null && bottle.IsHeld);
                anchor = bottle != null ? bottle.transform : null;
                if (show && m_Alpha <= 0f)
                    UseProfileWords();
            }
            else
            {
                show = ShouldShowPickUp(inWorld, damp, paperHeld, m_PickedUpDamp);
                anchor = m_Paper != null ? m_Paper.transform : null;
            }

            var wasHidden = m_Alpha <= 0f;
            Showing = show;
            var target = show ? 1f : 0f;
            if (m_Alpha != target)
                SetAlpha(Mathf.MoveTowards(m_Alpha, target, Time.deltaTime / Mathf.Max(0.01f, m_FadeSeconds)));
            if (m_Alpha > 0f && anchor != null)
                Follow(anchor, wasHidden);
        }

        /// <summary>The cap card's words from the world's profile (capHintText), when it has any.</summary>
        void UseProfileWords()
        {
            var profile = m_Session != null && m_Session.Worlds != null ? m_Session.Worlds.ActiveProfile : null;
            if (profile != null && !string.IsNullOrWhiteSpace(profile.capHintText))
                UseWords(profile.capHintText);
        }

        void UseWords(string words)
        {
            if (m_Text != null && m_Text.text != words)
                m_Text.text = words;
        }

        void SetAlpha(float alpha)
        {
            m_Alpha = alpha;
            m_Group.alpha = alpha;
            m_Canvas.enabled = alpha > 0f;
        }

        /// <summary>Half the board's width and height in metres.</summary>
        Vector2 HalfSize => ((RectTransform)transform).sizeDelta * (transform.localScale.x * 0.5f);

        void Follow(Transform anchor, bool snap)
        {
            var head = Camera.main;
            if (head == null)
                return;
            // The bottle's pivot is at its base: lift to its middle. The strip's pivot is already its middle.
            var middle = m_Kind != Kind.PickUp ? anchor.position + Vector3.up * 0.06f : anchor.position;
            var pose = IngredientCard.Place(middle, head.transform.position, m_Lift, m_TowardsHead);
            if (m_Kind == Kind.Aim && m_Paper != null)
            {
                if (snap)
                    m_Side = 0;
                pose.position += pose.right * CardClearance.Sideways(pose, HalfSize, head.transform.position, m_Paper.EndA, m_Paper.EndB, ref m_Side);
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
    }
}
