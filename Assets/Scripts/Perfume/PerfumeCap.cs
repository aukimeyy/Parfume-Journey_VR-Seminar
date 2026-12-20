using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Perfume
{
    /// <summary>
    /// The magnetic cap: while the bottle is held, the other hand can pinch it off (it lifts straight
    /// off, no thread). Brought within 2 cm of its seat it snaps back on. Let go anywhere else, it becomes a
    /// normal physical object where the hand left it: it falls onto the table, rock or ground and stays there,
    /// and a pinch picks it up again from there, bottle held or not.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class PerfumeCap : MonoBehaviour
    {
        [SerializeField] PerfumeBottle m_Bottle;
        [SerializeField, Tooltip("Where the cap sits on the bottle (child of the bottle).")] Transform m_Seat;
        [SerializeField] float m_SnapDistance = 0.02f;
        [SerializeField] float m_ReturnDelay = 1.5f;
        [SerializeField] AudioSource m_Audio;
        [SerializeField] AudioClip m_Click;

        XRGrabInteractable m_Grab;
        Rigidbody m_Body;
        Coroutine m_Return;

        public bool IsOn { get; private set; } = true;
        public Transform Seat => m_Seat;

        void Awake()
        {
            m_Grab = GetComponent<XRGrabInteractable>();
            m_Body = GetComponent<Rigidbody>();
            IgnoreBottleColliders();
        }

        /// <summary>The seated cap's box overlaps the glass box; the two never push each other. Call again after re-enabling colliders.</summary>
        public void IgnoreBottleColliders()
        {
            if (m_Bottle == null)
                return;
            var mine = GetComponentsInChildren<Collider>(true);
            foreach (var other in m_Bottle.GetComponentsInChildren<Collider>(true))
            {
                foreach (var own in mine)
                {
                    if (other != own)
                        Physics.IgnoreCollision(own, other);
                }
            }
        }

        void OnEnable()
        {
            m_Grab.selectEntered.AddListener(OnGrabbed);
            m_Grab.selectExited.AddListener(OnReleased);
        }

        void OnDisable()
        {
            m_Grab.selectEntered.RemoveListener(OnGrabbed);
            m_Grab.selectExited.RemoveListener(OnReleased);
            m_Return = null;
        }

        void Update()
        {
            // Only removable while the bottle is in a hand, so the first grab always takes the bottle.
            var canTake = !IsOn || (m_Bottle != null && m_Bottle.IsHeld);
            if (m_Grab.enabled != canTake && !m_Grab.isSelected)
                m_Grab.enabled = canTake;
        }

        void OnGrabbed(SelectEnterEventArgs args)
        {
            if (m_Return != null)
            {
                StopCoroutine(m_Return);
                m_Return = null;
            }

            IsOn = false;
            transform.SetParent(null, true);
        }

        void OnReleased(SelectExitEventArgs args)
        {
            if (m_Seat == null)
                return;
            if (Vector3.Distance(transform.position, m_Seat.position) <= m_SnapDistance)
                SnapOn();
            else
                Drop();
        }

        /// <summary>
        /// The cap is off and nobody holds it: a dynamic body with gravity, at the pose the hand left it (no parent,
        /// no snapping), so it falls onto whatever is below and stays where it lands.
        /// </summary>
        void Drop()
        {
            IsOn = false;
            transform.SetParent(null, true);
            if (m_Body == null)
                return;
            m_Body.isKinematic = false;
            m_Body.useGravity = true;
            m_Body.linearVelocity = Vector3.zero;
            m_Body.angularVelocity = Vector3.zero;
            m_Body.WakeUp();
        }

        /// <summary>The cap is a falling, physical object (off and not held).</summary>
        public bool IsLoose => !IsOn && m_Body != null && !m_Body.isKinematic && !m_Grab.isSelected;

        /// <summary>Puts the cap back on its seat (also used by the float-back and by tests).</summary>
        public void SnapOn()
        {
            if (m_Seat == null)
                return;
            transform.SetParent(m_Seat.parent, true);
            transform.SetPositionAndRotation(m_Seat.position, m_Seat.rotation);
            if (m_Body != null)
            {
                if (!m_Body.isKinematic)
                {
                    m_Body.linearVelocity = Vector3.zero;
                    m_Body.angularVelocity = Vector3.zero;
                }

                m_Body.isKinematic = true;
                m_Body.useGravity = false;
            }

            IsOn = true;
            if (m_Audio != null && m_Click != null)
                m_Audio.PlayOneShot(m_Click);
        }

        /// <summary>Takes the cap off by code (tests), as the second hand would, and lets go of it there.</summary>
        public void TakeOff(Vector3 offset)
        {
            transform.SetParent(null, true);
            transform.position += offset;
            Drop();
        }

        IEnumerator ReturnLater()
        {
            yield return new WaitForSeconds(m_ReturnDelay);
            var from = transform.position;
            var fromRot = transform.rotation;
            for (var t = 0f; t < 1f;)
            {
                t = Mathf.Min(1f, t + Time.deltaTime / 0.6f);
                var e = Mathf.SmoothStep(0f, 1f, t);
                transform.SetPositionAndRotation(Vector3.Lerp(from, m_Seat.position, e), Quaternion.Slerp(fromRot, m_Seat.rotation, e));
                yield return null;
            }

            m_Return = null;
            SnapOn();
        }
    }
}
