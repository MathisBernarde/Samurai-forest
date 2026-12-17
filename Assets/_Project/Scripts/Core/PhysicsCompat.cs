using UnityEngine;

namespace SamuraiForest
{
    /// <summary>
    /// Couche de compatibilité physique entre Unity 6+ (linearVelocity) et Unity 2022/2023 (velocity).
    /// Garantit une compilation sans avertissement quelle que soit la version exacte figée par Léonard.
    /// </summary>
    public static class PhysicsCompat
    {
        /// <summary>
        /// Définit la vitesse linéaire d'un Rigidbody de manière compatible toutes versions Unity.
        /// </summary>
        public static void SetLinearVelocity(this Rigidbody rb, Vector3 velocity)
        {
            if (rb == null) return;
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = velocity;
#else
            rb.velocity = velocity;
#endif
        }

        /// <summary>
        /// Récupère la vitesse linéaire d'un Rigidbody de manière compatible toutes versions Unity.
        /// </summary>
        public static Vector3 GetLinearVelocity(this Rigidbody rb)
        {
            if (rb == null) return Vector3.zero;
#if UNITY_6000_0_OR_NEWER
            return rb.linearVelocity;
#else
            return rb.velocity;
#endif
        }

        /// <summary>
        /// Vérifie le tag sur le Collider ou sur son Rigidbody parent (tolérant aux prefabs multi-enfants).
        /// </summary>
        public static bool HasTagOrAttachedTag(this Collider col, string tag)
        {
            if (col == null) return false;
            if (col.CompareTag(tag)) return true;
            return col.attachedRigidbody != null && col.attachedRigidbody.CompareTag(tag);
        }
    }
}
