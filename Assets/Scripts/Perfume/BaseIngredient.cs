using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Perfume
{
    /// <summary>
    /// An ingredient that the visitor can pick up: from a tone's still life in a world (base notes step 2: the cedar) or from
    /// its coaster on the boutique table (Phase 6.2). In a world it can be taken only while its tone shows, because it is only
    /// visible then (the spawn group hides it by shader, the object stays); in the boutique only before the visit, with no
    /// glow, card or response, and it does not count as picked up in the world. Held, it follows the hand; let go, it waits a moment (2 s if the hand lost tracking) and floats
    /// back to its place, like the bottle.
    /// The pick-up goes to the visit's record in <see cref="PerfumeSession"/>.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class BaseIngredient : MonoBehaviour
    {
        [SerializeField, Tooltip("Name in the session file and in the visit's record of picked-up ingredients.")]
        string m_IngredientName = "Cedar";
        [SerializeField, Tooltip("The tone in which it shows and can be taken: 0 top (dawn), 1 heart (midday), 2 base (sunset).")]
        int m_Layer = 2;
        [SerializeField, Tooltip("It stands on the boutique table, not in a world.")]
        bool m_InBoutique;
        [SerializeField, Tooltip("Seconds it stays where the hand let go before floating back.")]
        float m_ReturnDelay = 0.6f;
        [SerializeField, Tooltip("Seconds of the float back to its place.")]
        float m_ReturnSeconds = 0.8f;
        [SerializeField, Tooltip("Metres it rises mid-way on the way back, as the bottle does.")]
        float m_ReturnLift = 0.08f;
        [SerializeField, Tooltip("Objects the ingredient is made of (the naseberry: two halves). Its response starts once every one has been picked up in the visit.")]
        int m_PartCount = 1;
        [SerializeField, Tooltip("The renderer that glows before the first pick-up (the magnolia's bud); empty: this object's own.")]
        Renderer m_GlowRenderer;
        [SerializeField, Tooltip("A soft halo that breathes with the hint glow (Perfume/HintHalo; the magnolia's bud); empty: none.")]
        Renderer m_GlowHalo;
        [SerializeField, Tooltip("Plays its response's loop (the magnolia's pad), when it has one.")]
        AudioSource m_LoopAudio;
        [SerializeField, Tooltip("Plays the ingredient's response sound, once, at its first pick-up (base notes step 3).")]
        AudioSource m_Audio;
        // Reading an object's name makes a new string every time, and the glow asks every frame.
        string m_PartName;

        static readonly int s_EmissionColor = Shader.PropertyToID("_EmissionColor");
        static readonly int s_HaloColor = Shader.PropertyToID("_Color");
        static readonly int s_HaloGlow = Shader.PropertyToID("_Glow");

        XRGrabInteractable m_Grab;
        IngredientBloom m_Bloom;
        Renderer m_Renderer;
        Material m_GlowMaterial;
        Color m_OwnEmission;
        BoxCollider[] m_Boxes = new BoxCollider[0];
        Vector3 m_Centre;
        float m_GlowStart;
        bool m_Glowing;
        float m_GlowFadeStart = -1f;
        float m_GlowFadeFrom;
        float m_GlowNow;
        MaterialPropertyBlock m_HaloBlock;
        Transform m_HomeParent;
        Vector3 m_HomePosition;
        Quaternion m_HomeRotation;
        PerfumeSession m_Session;
        TrackedHand m_Holder;
        Coroutine m_Return;

        public string IngredientName => m_IngredientName;
        /// <summary>This object's name in the visit's record: the ingredient's own name when it is one object, else the object's (e.g. "Naseberry A").</summary>
        public string PartName => m_PartCount > 1 ? m_PartName ??= name : m_IngredientName;
        public int PartCount => m_PartCount;
        /// <summary>The hint glow is on: its tone shows and this object has not been picked up in this visit (base notes step 3).</summary>
        public bool IsGlowing => m_Glowing;

        /// <summary>The hint's strength now, 0..1 (the share of its glow colour; the halo follows it).</summary>
        public float GlowStrength => m_GlowNow;

        /// <summary>The ingredient's emission colour right now: its own (black, but for the musk) and the hint glow on top.</summary>
        public Color GlowNow => m_GlowMaterial != null ? m_GlowMaterial.GetColor(s_EmissionColor) : Color.black;

        /// <summary>
        /// Seconds the hint glow takes to fade out at the first pick-up; 0 (the default): it stops at once. The magnolia's
        /// petal bloom sets it, so the glow fades with the bud.
        /// </summary>
        public float GlowFadeOutSeconds { get; set; }

        /// <summary>The sound last played by <see cref="PlayOnce"/>, for tests; null before.</summary>
        public AudioClip LastSound { get; private set; }

        /// <summary>How often <see cref="PlayOnce"/> has played in this world, for tests.</summary>
        public int SoundsPlayed { get; private set; }

        /// <summary>Plays <paramref name="clip"/> once from the ingredient, without looping.</summary>
        public void PlayOnce(AudioClip clip, float volume)
        {
            if (m_Audio == null || clip == null)
                return;
            m_Audio.PlayOneShot(clip, volume);
            LastSound = clip;
            SoundsPlayed++;
        }

        /// <summary>The loop's volume now (0 and stopped when silent), for tests and stills.</summary>
        public float LoopVolume => m_LoopAudio != null && m_LoopAudio.isPlaying ? m_LoopAudio.volume : 0f;

        /// <summary>Where the loop plays; fades out with the world's other sounds. May be null.</summary>
        public AudioSource LoopAudio => m_LoopAudio;

        /// <summary>Plays <paramref name="clip"/> as a loop at <paramref name="volume"/>; stops it at 0.</summary>
        public void SetLoop(AudioClip clip, float volume)
        {
            if (m_LoopAudio == null)
                return;
            if (volume <= 0.0001f)
            {
                if (m_LoopAudio.isPlaying)
                    m_LoopAudio.Stop();
                return;
            }

            if (m_LoopAudio.clip != clip)
                m_LoopAudio.clip = clip;
            m_LoopAudio.volume = volume;
            if (!m_LoopAudio.isPlaying)
                m_LoopAudio.Play();
        }

        /// <summary>Its place on the still life, in world space.</summary>
        public Vector3 HomePosition => m_HomeParent != null ? m_HomeParent.TransformPoint(m_HomePosition) : m_HomePosition;
        /// <summary>The middle of its grab boxes now, in world space.</summary>
        public Vector3 Centre => transform.TransformPoint(m_Centre);
        /// <summary>Its grab boxes, as big as they are now (the magnolia grows).</summary>
        public BoxCollider[] Boxes => m_Boxes;
        public int Layer => m_Layer;
        public bool InBoutique => m_InBoutique;
        public bool IsHeld => m_Grab != null && m_Grab.isSelected;

        /// <summary>Its card may show: always, unless it opens first (the magnolia's card waits for the open flower).</summary>
        public bool CardReady => m_Bloom == null || m_Bloom.IsOpen;
        public bool IsReturning => m_Return != null;

        /// <summary>At its place on the still life, under its spawn group.</summary>
        public bool IsHome =>
            transform.parent == m_HomeParent && !IsHeld && m_Return == null &&
            (transform.localPosition - m_HomePosition).sqrMagnitude < 1e-8f && Quaternion.Angle(transform.localRotation, m_HomeRotation) < 0.01f;

        /// <summary>It is visible and may be taken: in a world while its tone shows, in the boutique before the visitor enters.</summary>
        public bool CanTake
        {
            get
            {
                if (m_Session == null || m_Session.Worlds == null)
                    return false;
                if (m_InBoutique)
                    return !m_Session.Entered && !m_Session.Ended && m_Session.Worlds.Current == PerfumeWorldManager.State.Entrance;
                return m_Session.Entered && m_Session.Layer == m_Layer && m_Session.Worlds.Current == PerfumeWorldManager.State.InWorld;
            }
        }

        void Awake()
        {
            m_Grab = GetComponent<XRGrabInteractable>();
            m_Bloom = GetComponent<IngredientBloom>();
            gameObject.AddComponent<StaysOnTop>();
            m_Renderer = m_GlowRenderer != null ? m_GlowRenderer : GetComponent<Renderer>();
            // Its own copy of its material, made once, so nothing else that shares it ever glows.
            if (!m_InBoutique && m_Renderer != null && m_Renderer.sharedMaterial != null)
            {
                m_GlowMaterial = new Material(m_Renderer.sharedMaterial) { name = m_Renderer.sharedMaterial.name + " (glow)" };
                m_Renderer.sharedMaterial = m_GlowMaterial;
                if (m_GlowMaterial.HasProperty(s_EmissionColor))
                    m_OwnEmission = m_GlowMaterial.GetColor(s_EmissionColor);
            }

            m_Boxes = GetComponents<BoxCollider>();
            if (m_Boxes.Length > 0)
            {
                var reach = new Bounds(m_Boxes[0].center, m_Boxes[0].size);
                foreach (var box in m_Boxes)
                    reach.Encapsulate(new Bounds(box.center, box.size));
                m_Centre = reach.center;
            }

            m_HomeParent = transform.parent;
            m_HomePosition = transform.localPosition;
            m_HomeRotation = transform.localRotation;
        }

        void OnEnable()
        {
            m_Grab.selectEntered.AddListener(OnGrabbed);
            m_Grab.selectExited.AddListener(OnReleased);
            m_Session = FindFirstObjectByType<PerfumeSession>();
        }

        void OnDisable()
        {
            m_Grab.selectEntered.RemoveListener(OnGrabbed);
            m_Grab.selectExited.RemoveListener(OnReleased);
            m_Return = null;
        }

        void OnDestroy()
        {
            if (m_GlowMaterial != null)
                Destroy(m_GlowMaterial);
        }

        /// <summary>
        /// The hint: a slow pulse of the profile's glow colour on the ingredient's own material while its tone shows and
        /// before this object's first pick-up in this visit (each naseberry half for itself). Off (black) otherwise; after the first pick-up it never returns.
        /// </summary>
        void UpdateGlow()
        {
            var profile = m_Session != null && m_Session.Worlds != null ? m_Session.Worlds.ActiveProfile : null;
            var response = profile != null && !m_InBoutique ? profile.Response(m_IngredientName) : null;
            var inWorld = m_Session != null && m_Session.Entered && m_Session.Worlds.Current == PerfumeWorldManager.State.InWorld;
            var on = response != null && m_GlowMaterial != null &&
                     IngredientResponses.GlowOn(inWorld, m_Session.Layer, m_Layer, m_Session.HasPickedPart(m_IngredientName, PartName));
            if (on && !m_Glowing)
                m_GlowStart = Time.time;
            if (!on && m_Glowing && GlowFadeOutSeconds > 0f && m_Session != null && m_Session.HasPickedPart(m_IngredientName, PartName))
            {
                // Picked up: from where the pulse is now down to nothing, once (leaving the tone still stops it at once).
                m_GlowFadeFrom = m_GlowNow;
                m_GlowFadeStart = Time.time;
            }
            if (!on && !m_Glowing)
            {
                if (m_GlowFadeStart >= 0f)
                {
                    var t = (Time.time - m_GlowFadeStart) / GlowFadeOutSeconds;
                    ShowGlow(response, t >= 1f ? 0f : m_GlowFadeFrom * (1f - Mathf.SmoothStep(0f, 1f, t)));
                    if (t >= 1f)
                        m_GlowFadeStart = -1f;
                }
                return;
            }
            m_Glowing = on;
            ShowGlow(response, on ? IngredientResponses.HintPulse(Time.time - m_GlowStart, response.glowPeriod) : m_GlowFadeStart >= 0f ? m_GlowFadeFrom : 0f);
        }

        /// <summary>The hint at <paramref name="strength"/> (0..1 of the response's glow colour), on the material and the halo.</summary>
        void ShowGlow(IngredientResponse response, float strength)
        {
            m_GlowNow = strength;
            m_GlowMaterial.SetColor(s_EmissionColor, response != null && strength > 0f ? m_OwnEmission + response.glowColor * strength : m_OwnEmission);
            if (m_GlowHalo == null)
                return;
            var halo = response != null ? response.haloColor : Color.black;
            var shown = strength > 0.001f && halo.maxColorComponent > 0f;
            m_GlowHalo.enabled = shown;
            if (!shown)
                return;
            m_HaloBlock ??= new MaterialPropertyBlock();
            m_GlowHalo.GetPropertyBlock(m_HaloBlock);
            m_HaloBlock.SetColor(s_HaloColor, halo);
            m_HaloBlock.SetFloat(s_HaloGlow, strength);
            m_GlowHalo.SetPropertyBlock(m_HaloBlock);
        }

        void Update()
        {
            UpdateGlow();
            var canTake = CanTake;
            // The tone changed while it was in a hand: it fades with its tone, so the hand lets go and it goes home.
            if (!canTake && IsHeld && m_Grab.interactionManager != null)
                m_Grab.interactionManager.CancelInteractableSelection((IXRSelectInteractable)m_Grab);
            if (m_Grab.enabled != canTake && !IsHeld)
            {
                m_Grab.enabled = canTake;
                foreach (var c in m_Grab.colliders)
                    c.enabled = canTake;
            }
        }

        void OnGrabbed(SelectEnterEventArgs args)
        {
            if (m_Return != null)
                StopCoroutine(m_Return);
            m_Return = null;
            m_Holder = TrackedHand.Of(args.interactorObject);
            m_Holder?.SetHolding(true);
            if (m_Session == null)
                return;
            if (m_InBoutique)
                m_Session.OnBoutiqueIngredientPicked(m_IngredientName);
            else
                m_Session.OnIngredientPicked(m_IngredientName, PartName, m_PartCount);
        }

        /// <summary>Out of any hand and straight back in its place, without the float: before the boutique fades.</summary>
        public void PutBack()
        {
            if (IsHeld && m_Grab.interactionManager != null)
                m_Grab.interactionManager.CancelInteractableSelection((IXRSelectInteractable)m_Grab);
            if (m_Return != null)
                StopCoroutine(m_Return);
            m_Return = null;
            if (transform.parent != m_HomeParent)
                transform.SetParent(m_HomeParent, true);
            transform.SetLocalPositionAndRotation(m_HomePosition, m_HomeRotation);
        }

        void OnReleased(SelectExitEventArgs args)
        {
            var hand = TrackedHand.Of(args.interactorObject);
            hand?.SetHolding(false);
            if (hand == m_Holder)
                m_Holder = null;
            // Unloading the world cancels the grab while it is already inactive: nothing to float home then.
            if (!enabled || !gameObject.activeInHierarchy || IsHeld)
                return;
            m_Return = StartCoroutine(ReturnHome(TrackedHand.WaitAfter(hand, m_ReturnDelay)));
        }

        IEnumerator ReturnHome(float delay)
        {
            for (var wait = 0f; wait < delay; wait += Time.deltaTime)
                yield return null;

            // Back under its spawn group (XRI takes a grabbed object out of its parent), then glide in its local space.
            if (transform.parent != m_HomeParent)
                transform.SetParent(m_HomeParent, true);
            var fromPosition = transform.localPosition;
            var fromRotation = transform.localRotation;
            for (var t = 0f; t < 1f;)
            {
                t = Mathf.Min(1f, t + Time.deltaTime / Mathf.Max(0.05f, m_ReturnSeconds));
                var e = Mathf.SmoothStep(0f, 1f, t);
                var lift = Mathf.Sin(t * Mathf.PI) * m_ReturnLift;
                transform.localPosition = Vector3.Lerp(fromPosition, m_HomePosition, e) + Vector3.up * lift;
                transform.localRotation = Quaternion.Slerp(fromRotation, m_HomeRotation, e);
                yield return null;
            }

            transform.localPosition = m_HomePosition;
            transform.localRotation = m_HomeRotation;
            m_Return = null;
        }
    }
}
