using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Perfume
{
    /// <summary>
    /// Marks a grabbable that a tracked hand picks up with a closed hand, not a pinch: the bottle, and the base-note
    /// ingredients. The hand's <see cref="HandGripInput"/> presses on a fist when it points at this object; as a
    /// select filter this also refuses a tracked hand whose fist is open, so a pinch never picks it up. Controllers,
    /// sockets and anything without a <see cref="HandGripInput"/> pass as before.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(XRBaseInteractable))]
    public class ClosedHandGrip : MonoBehaviour, IXRSelectFilter
    {
        XRBaseInteractable m_Interactable;

        /// <summary>The interactable needs a closed hand.</summary>
        public static bool IsOn(object interactable) => interactable is Component c && c != null && c.TryGetComponent<ClosedHandGrip>(out var grip) && grip.isActiveAndEnabled;

        void Awake() => m_Interactable = GetComponent<XRBaseInteractable>();

        void OnEnable() => m_Interactable.selectFilters.Add(this);

        void OnDisable() => m_Interactable.selectFilters.Remove(this);

        public bool canProcess => isActiveAndEnabled;

        public bool Process(IXRSelectInteractor interactor, IXRSelectInteractable interactable)
        {
            var hand = HandGripInput.Of(interactor);
            return hand == null || hand.IsClosed;
        }
    }
}
