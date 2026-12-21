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
    /// downward press of a few millimetres) pushing the cap's top, or the nozzle with the cap off, sprays one puff.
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

        void OnPressed(SelectEnterEventArgs args)
        {
            // One press is one select: the poke lets go when the fingertip comes back up.
            // The holding hand's thumb (ThumbPress) may press; its index may not.
            var byThumb = args.interactorObject is Component c && c.GetComponent<ThumbPress>() != null;
            var sprayed = m_Bottle != null && m_Bottle.Press(TrackedHand.Of(args.interactorObject), byThumb);
            if (sprayed && isActiveAndEnabled)
            {
                if (m_Dipping != null)
                    StopCoroutine(m_Dipping);
                m_Dipping = StartCoroutine(Dip());
            }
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
