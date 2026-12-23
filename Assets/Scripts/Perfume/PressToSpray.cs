using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Perfume
{
    /// <summary>
    /// The press target on top of a bottle: an index fingertip, or the holding hand's thumb (<see cref="ThumbPress"/>), (XRI poke, with a poke filter that only takes a
    /// downward press of a few millimetres) pushing the nozzle sprays one puff. With the cap on, a press on it does nothing.
    /// Only poke interactors count, so a pinch near the top grabs the bottle or the cap as before. The target
    /// follows the cap: on its top while the cap is on, on the nozzle while it is off. The nozzle (and the cap)
    /// dips 2 mm as feedback.
    /// </summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    public class PressToSpray : MonoBehaviour
    {
        [SerializeField] PerfumeBottle m_Bottle;
        [SerializeField, Tooltip("Height (bottle space) of the press target while the cap is on, and while it is off.")]
        float m_CapOnHeight, m_CapOffHeight;
        [SerializeField, Tooltip("Parts that dip when pressed (the nozzle).")] Transform[] m_Dip;
        [SerializeField] float m_DipDepth = 0.002f;
        [SerializeField] float m_DipSeconds = 0.12f;

        XRSimpleInteractable m_Interactable;
        Vector3[] m_DipRest;
        Coroutine m_Dipping;

        void Awake()
        {
            m_Interactable = GetComponent<XRSimpleInteractable>();
            var onlyPokes = new XRSelectFilterDelegate((interactor, _) => interactor is XRPokeInteractor);
            m_Interactable.selectFilters.Add(onlyPokes);
            m_Interactable.hoverFilters.Add(new XRHoverFilterDelegate((interactor, _) => interactor is XRPokeInteractor));
            m_DipRest = new Vector3[m_Dip?.Length ?? 0];
            for (var i = 0; i < m_DipRest.Length; i++)
                m_DipRest[i] = m_Dip[i] != null ? m_Dip[i].localPosition : Vector3.zero;
        }

        void OnEnable() => m_Interactable.selectEntered.AddListener(OnPressed);

        void OnDisable()
        {
            m_Interactable.selectEntered.RemoveListener(OnPressed);
            if (m_Dipping != null)
                RestoreDip();
            m_Dipping = null;
        }

        void Update()
        {
            var capOn = m_Bottle != null && m_Bottle.Cap != null && m_Bottle.Cap.IsOn;
            var p = transform.localPosition;
            transform.localPosition = new Vector3(p.x, capOn ? m_CapOnHeight : m_CapOffHeight, p.z);
        }

        /// <summary>The middle of the top surface (the cap's, or the nozzle's with the cap off), in the bottle's space.</summary>
        /// <summary>Stops a dip under way and puts the nozzle back at rest (the return to the showroom).</summary>
        public void ResetPress()
        {
            if (m_Dipping != null)
                StopCoroutine(m_Dipping);
            m_Dipping = null;
            if (m_DipRest != null)
                RestoreDip();
        }

        public Vector3 TopLocal
        {
            get
            {
                var pad = GetComponent<BoxCollider>();
                var top = pad != null ? pad.center.y + pad.size.y * 0.5f : 0f;
                return transform.localPosition + Vector3.up * top;
            }
        }

        void OnPressed(SelectEnterEventArgs args)
        {
            // One press is one select: the poke lets go when the fingertip comes back up. A fingertip of the holding hand
            // is refused by the bottle; that hand's thumb presses through PressBy (ThumbPress).
            PressBy(TrackedHand.Of(args.interactorObject), byThumb: false);
        }

        /// <summary>A press on the top: sprays if the bottle allows it (<see cref="PerfumeBottle.Press"/>), and the nozzle dips.</summary>
        public bool PressBy(TrackedHand by, bool byThumb)
        {
            var sprayed = m_Bottle != null && m_Bottle.Press(by, byThumb);
            if (sprayed && isActiveAndEnabled)
            {
                if (m_Dipping != null)
                    StopCoroutine(m_Dipping);
                m_Dipping = StartCoroutine(Dip());
            }

            return sprayed;
        }

        IEnumerator Dip()
        {
            var capOn = m_Bottle.Cap != null && m_Bottle.Cap.IsOn;
            var cap = capOn ? m_Bottle.Cap.transform : null;
            var capRest = cap != null ? cap.localPosition : Vector3.zero;
            for (var t = 0f; t < 1f;)
            {
                t = Mathf.Min(1f, t + Time.deltaTime / Mathf.Max(0.02f, m_DipSeconds));
                var depth = Mathf.Sin(t * Mathf.PI) * m_DipDepth;
                for (var i = 0; i < m_DipRest.Length; i++)
                {
                    if (m_Dip[i] != null)
                        m_Dip[i].localPosition = m_DipRest[i] + Vector3.down * depth;
                }

                if (cap != null && m_Bottle.Cap.IsOn && cap.parent == m_Bottle.transform)
                    cap.localPosition = capRest + Vector3.down * depth;
                yield return null;
            }

            if (cap != null && m_Bottle.Cap.IsOn && cap.parent == m_Bottle.transform)
                cap.localPosition = capRest;
            RestoreDip();
            m_Dipping = null;
        }

        void RestoreDip()
        {
            for (var i = 0; i < m_DipRest.Length; i++)
            {
                if (m_Dip[i] != null)
                    m_Dip[i].localPosition = m_DipRest[i];
            }
        }
    }
}
