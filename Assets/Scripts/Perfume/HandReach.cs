using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Casters;

namespace Perfume
{
    /// <summary>
    /// What a hand can take: everything within the cast radius. XRI's own caster stops at 10 colliders, in no useful order,
    /// and an ingredient has up to 12 grab boxes; the one the hand touches could be left out (Phase 6.2).
    /// </summary>
    public class HandReach : SphereInteractionCaster
    {
        const int k_MostFromBase = 10;
        readonly Collider[] m_Within = new Collider[64];

        /// <inheritdoc />
        public override bool TryGetColliderTargets(XRInteractionManager interactionManager, List<Collider> targets)
        {
            if (!base.TryGetColliderTargets(interactionManager, targets))
                return false;
            if (targets.Count < k_MostFromBase)
                return true;

            var count = gameObject.scene.GetPhysicsScene().OverlapSphere(effectiveCastOrigin.position, castRadius * transform.lossyScale.x,
                m_Within, physicsLayerMask, physicsTriggerInteraction);
            for (var i = 0; i < count; i++)
                if (!targets.Contains(m_Within[i]))
                    targets.Add(m_Within[i]);
            return true;
        }
    }
}
