using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Casters;

namespace LyokhaVR
{
    /// <summary>Adds official UI poke tips to tracked controllers, leaving normal grips intact.</summary>
    [DefaultExecutionOrder(350)]
    public sealed class VRPanelHands : MonoBehaviour
    {
        readonly HashSet<NearFarInteractor> configured = new HashSet<NearFarInteractor>();
        float nextCheck;
        public static void Ensure(Transform rig)
        { if (!rig.GetComponent<VRPanelHands>()) rig.gameObject.AddComponent<VRPanelHands>(); }
        void LateUpdate()
        {
            if (Time.unscaledTime < nextCheck) return; nextCheck = Time.unscaledTime + .5f;
            foreach (var near in GetComponentsInChildren<NearFarInteractor>(true))
            {
                if (!configured.Add(near)) continue;
                // Starter Assets already provides a poke interactor on each controller.
                var poke = near.transform.parent.GetComponentInChildren<XRPokeInteractor>(true);
                if (!poke)
                {
                    var tip = new GameObject("PanelTouchTip"); tip.transform.SetParent(near.transform,false);
                    tip.transform.localPosition = Vector3.forward * .13f;
                    poke = tip.AddComponent<XRPokeInteractor>();
                }
                if (near.nearInteractionCaster is SphereInteractionCaster caster)
                {
                    caster.physicsLayerMask |= 1 << 6;
                    caster.physicsTriggerInteraction = QueryTriggerInteraction.Collide;
                }
                poke.enableUIInteraction = true; poke.clickUIOnDown = true;
                poke.pokeDepth = .025f; poke.pokeWidth = .012f; poke.pokeSelectWidth = .012f; poke.pokeHoverRadius = .018f;
                // UI inherits layer 0; loose finds and grab handles are on layer 6.
                poke.physicsLayerMask = (1 << 0) | (1 << 5); poke.requirePokeFilter = true;
                var group = near.containingGroup as XRInteractionGroup;
                if (!group) group = near.GetComponentInParent<XRInteractionGroup>();
                if (group) { group.AddGroupMember(poke); group.MoveGroupMemberTo(poke,0); }
                // A small visible index tip makes the contact point clear with controller models.
                TactileGeometry.Part("FingerSleeve",poke.GetAttachTransform(null),new Vector3(0,0,-.025f),new Vector3(.014f,.014f,.045f),"Rubber");
                TactileGeometry.Part("TouchIndicator",poke.GetAttachTransform(null),Vector3.zero,Vector3.one*.006f,"Glow");
            }
        }
    }
}
