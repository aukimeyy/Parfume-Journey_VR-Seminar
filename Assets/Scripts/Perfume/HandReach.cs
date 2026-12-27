using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Casters;

namespace Perfume
{
    /// <summary>
    /// What a hand can take: everything within the cast radius. XRI's own caster stops at 10 colliders, in no useful order,
    /// and an ingredient has up to 12 grab boxes; the one the hand touches could be left out (Phase 6.2). The thin test strip
    /// has a zone round it (<see cref="TestPaper.InGrabZone"/>, Phase 6.3): fingers in it take the strip even when something
    /// else is a little nearer, unless they touch that. The cap on a bottle that the other hand holds has one too (Phase 6.7):
    /// its glass is as near, and only a closed hand takes that.
    /// </summary>
    public class HandReach : SphereInteractionCaster
    {
        const int k_MostFromBase = 10;
        /// <summary>Nearer than this (m) to its surface, the fingers touch a thing.</summary>
        const float k_Touch = 0.003f;
        /// <summary>Nearer than this (m) to the cap on the bottle, the fingers take the cap.</summary>
        const float k_CapZone = 0.015f;
        readonly Collider[] m_Within = new Collider[64];
        NearFarInteractor m_Hand;

        /// <inheritdoc />
        protected override void Awake()
        {
            base.Awake();
            m_Hand = GetComponentInParent<NearFarInteractor>(true);
        }

        /// <inheritdoc />
        public override bool TryGetColliderTargets(XRInteractionManager interactionManager, List<Collider> targets)
        {
            if (!base.TryGetColliderTargets(interactionManager, targets))
                return false;
            if (targets.Count >= k_MostFromBase)
                AddTheRest(targets);
            if ((m_Hand == null || !m_Hand.hasSelection) && !PreferTheCap(interactionManager, targets))
                PreferTheStrip(interactionManager, targets);
            return true;
        }

        void AddTheRest(List<Collider> targets)
        {
            var count = gameObject.scene.GetPhysicsScene().OverlapSphere(effectiveCastOrigin.position, castRadius * transform.lossyScale.x,
                m_Within, physicsLayerMask, physicsTriggerInteraction);
            for (var i = 0; i < count; i++)
                if (!targets.Contains(m_Within[i]))
                    targets.Add(m_Within[i]);
        }

        /// <summary>The fingers are at a cap that can be taken off: it is all there is to take.</summary>
        bool PreferTheCap(XRInteractionManager manager, List<Collider> targets)
        {
            foreach (var target in targets)
                if (target.TryGetComponent<PerfumeCap>(out var cap) && cap.IsOn && manager.TryGetInteractableForCollider(target, out _) &&
                    Near(target, effectiveCastOrigin.position, k_CapZone))
                {
                    targets.Clear();
                    targets.Add(target);
                    return true;
                }

            return false;
        }

        /// <summary>With the fingers in the strip's zone and touching nothing else, the strip is all there is to take.</summary>
        void PreferTheStrip(XRInteractionManager manager, List<Collider> targets)
        {
            var fingers = effectiveCastOrigin.position;
            Collider strip = null;
            foreach (var target in targets)
                if (target.TryGetComponent<TestPaper>(out var paper) && paper.InGrabZone(fingers))
                    strip = target;
            if (strip == null)
                return;

            foreach (var target in targets)
                if (target != strip && manager.TryGetInteractableForCollider(target, out _) && Touches(target, fingers))
                    return;
            targets.Clear();
            targets.Add(strip);
        }

        /// <summary>Land and rocks have hollow shapes, which Unity cannot ask for their nearest point.</summary>
        static bool Touches(Collider target, Vector3 fingers) => Near(target, fingers, k_Touch);

        static bool Near(Collider target, Vector3 fingers, float distance) =>
            !(target is MeshCollider { convex: false }) && (target.ClosestPoint(fingers) - fingers).sqrMagnitude < distance * distance;
    }
}
