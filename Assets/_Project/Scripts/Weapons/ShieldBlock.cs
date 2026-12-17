using UnityEngine;
using UnityEngine.Events;

namespace SamuraiForest
{
    /// <summary>
    /// Script du bouclier ninja (main faible, tag = Shield).
    /// Détecte le contact avec une Bombe/Dynamite (tag = Bomb) et la contre sans pénalité.
    /// Fonctionne aussi bien si le Collider du bouclier est Trigger ou Solide.
    /// </summary>
    public class ShieldBlock : MonoBehaviour
    {
        [Header("Orientation & Haptique")]
        [Tooltip("Axe local pointant vers l'avant du bouclier (direction de renvoi des bombes contrées).")]
        [SerializeField] private Vector3 localFrontAxis = Vector3.forward;

        [Tooltip("Référence vers VRWeaponSetup pour déclencher la vibration sur la manette faible.")]
        [SerializeField] private VRWeaponSetup weaponSetup;

        [SerializeField, Range(0f, 1f)] private float blockHapticAmplitude = 0.75f;
        [SerializeField, Min(0f)] private float blockHapticDuration = 0.18f;

        [Header("Événement Inspector")]
        [Tooltip("Déclenché à chaque bombe contrée au bouclier.")]
        public UnityEvent onBombBlocked;

        private void OnTriggerEnter(Collider other)
        {
            TryBlockCollider(other, other.ClosestPoint(transform.position));
        }

        private void OnCollisionEnter(Collision collision)
        {
            Vector3 hitPoint = collision.contactCount > 0 ? collision.GetContact(0).point : transform.position;
            TryBlockCollider(collision.collider, hitPoint);
        }

        /// <summary>
        /// Calcule la direction de déviation de la bombe contrée (vers l'avant du bouclier + léger rebond vers le haut).
        /// </summary>
        public Vector3 GetDeflectDirection(Vector3 incomingPos)
        {
            Vector3 frontWorld = transform.TransformDirection(localFrontAxis).normalized;
            Vector3 awayFromShield = (incomingPos - transform.position).normalized;

            Vector3 combined = (frontWorld + awayFromShield * 0.5f + Vector3.up * 0.35f);
            return combined.sqrMagnitude > 0.001f ? combined.normalized : Vector3.forward;
        }

        private void TryBlockCollider(Collider other, Vector3 hitPoint)
        {
            if (other == null || !other.HasTagOrAttachedTag(GameTags.Bomb)) return;

            Bomb bomb = other.GetComponentInParent<Bomb>();
            if (bomb == null) return;

            if (bomb.OnShieldHit(this, hitPoint))
            {
                onBombBlocked?.Invoke();
                weaponSetup?.SendHapticImpulse(false, blockHapticAmplitude, blockHapticDuration);
            }
        }
    }
}
