using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Transformers;

namespace Perfume
{
    /// <summary>
    /// Keeps a held ingredient or cap on top of the table, the stone and the ground (Phase 6.7): a hand has no weight and
    /// goes through them, and took the thing along. The thing's one box is lowered from above to where the hand wants it, and
    /// stays where it first meets something that nobody can move. <see cref="BaseIngredient"/> and <see cref="PerfumeCap"/>
    /// add it themselves, so it is the same in every world. No memory per frame.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class StaysOnTop : XRBaseGrabTransformer
    {
        /// <summary>Ignore Raycast: a world's stone or table that only caps and held things meet lies here, so gaze does not see it.</summary>
        public const int SolidLayer = 2;

        /// <summary>A hand deeper than this (m) in a surface takes the thing through: it does not jump up from below a table.</summary>
        const float k_Deepest = 0.15f;

        static readonly RaycastHit[] s_Hits = new RaycastHit[32];

        Bounds m_Box;
        PhysicsScene m_Physics;

        // Added by hand below: registered alone, the toolkit would leave out its own transformer, which follows the hand.
        protected override RegistrationMode registrationMode => RegistrationMode.None;

        protected override void Start()
        {
            base.Start();
            var grab = GetComponent<XRGrabInteractable>();
            if (grab.singleGrabTransformersCount == 0)
                grab.AddSingleGrabTransformer(TryGetComponent<XRGeneralGrabTransformer>(out var follow) ? follow : gameObject.AddComponent<XRGeneralGrabTransformer>());
            grab.AddSingleGrabTransformer(this);
            m_Physics = gameObject.scene.GetPhysicsScene();
        }

        /// <inheritdoc />
        public override void OnGrab(XRGrabInteractable grabInteractable)
        {
            base.OnGrab(grabInteractable);
            // Measured anew: the magnolia grows when it opens.
            var first = true;
            foreach (var c in grabInteractable.colliders)
                if (c is BoxCollider box)
                {
                    if (first)
                        m_Box = new Bounds(box.center, box.size);
                    else
                        m_Box.Encapsulate(new Bounds(box.center, box.size));
                    first = false;
                }
        }

        /// <inheritdoc />
        public override void Process(XRGrabInteractable grabInteractable, XRInteractionUpdateOrder.UpdatePhase updatePhase, ref Pose targetPose, ref Vector3 localScale)
        {
            if (updatePhase == XRInteractionUpdateOrder.UpdatePhase.Dynamic || updatePhase == XRInteractionUpdateOrder.UpdatePhase.OnBeforeRender)
                targetPose.position.y += Lift(targetPose, transform.lossyScale);
        }

        /// <summary>How far (m) the box at <paramref name="pose"/> must go up to lie on what is there.</summary>
        float Lift(Pose pose, Vector3 scale)
        {
            var from = pose.position + pose.rotation * Vector3.Scale(m_Box.center, scale) + Vector3.up * k_Deepest;
            var count = m_Physics.BoxCast(from, Vector3.Scale(m_Box.extents, scale), Vector3.down, s_Hits, pose.rotation, k_Deepest, ~0, QueryTriggerInteraction.Ignore);
            var way = k_Deepest;
            for (var i = 0; i < count; i++)
                // At no distance the box began inside something; a thing with a body is one somebody can move. The visitor is no table.
                if (s_Hits[i].distance > 0f && s_Hits[i].distance < way && s_Hits[i].collider.attachedRigidbody == null && !(s_Hits[i].collider is CharacterController))
                    way = s_Hits[i].distance;
            return k_Deepest - way;
        }
    }
}
