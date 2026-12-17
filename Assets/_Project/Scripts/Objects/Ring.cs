using UnityEngine;

namespace SamuraiForest
{
    /// <summary>
    /// Comportement d'un anneau bonus lancé : ne doit pas être tranché n'importe comment,
    /// mais enfilé en passant la lame du katana à travers son ouverture.
    /// À attacher sur le prefab Ring_Bonus (avec tag = Ring).
    /// </summary>
    [RequireComponent(typeof(RingEquip))]
    public class Ring : ThrowableObject
    {
        private RingEquip ringEquip;

        protected override void Awake()
        {
            base.Awake();
            ringEquip = GetComponent<RingEquip>();
        }

        public override bool OnBladeHit(BladeSlicer blade, Vector3 bladeVelocity, Vector3 hitPoint)
        {
            if (hasBeenInteracted) return false;

            if (ringEquip.TryEquip(blade, bladeVelocity))
            {
                TryConsumeInteraction();
                return true;
            }

            return false;
        }
    }
}
