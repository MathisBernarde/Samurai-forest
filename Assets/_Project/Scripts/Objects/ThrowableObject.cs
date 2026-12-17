using UnityEngine;
using UnityEngine.Events;

namespace SamuraiForest
{
    /// <summary>
    /// Classe de base abstraite pour tous les objets lancés par le Spawner (Fruits, Anneaux, Bombes).
    /// Gère la physique de lancer, la durée de vie, la traînée de vent et la protection contre les doubles déclenchements.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public abstract class ThrowableObject : MonoBehaviour
    {
        [Header("Cycle de vie & Traînée")]
        [Tooltip("Durée maximale de vie en secondes si l'objet n'est pas touché.")]
        [SerializeField, Min(1f)] protected float maxLifetime = 8f;

        [Tooltip("Altitude Y en dessous de laquelle l'objet est détruit automatiquement.")]
        [SerializeField] protected float despawnBelowY = -2f;

        [Tooltip("Si coché, détruit l'objet lorsqu'il touche le sol/décor après un court délai de grâce.")]
        [SerializeField] private bool despawnOnGroundCollision = true;

        [Tooltip("Délai (secondes) après le spawn avant qu'une collision au sol ne détruise l'objet.")]
        [SerializeField, Min(0f)] private float groundCollisionGraceTime = 0.35f;

        [Tooltip("TrailRenderer optionnel représentant la trace de vent derrière l'objet.")]
        [SerializeField] protected TrailRenderer windTrail;

        [Header("Événements génériques")]
        [Tooltip("Déclenché juste après le lancer de l'objet.")]
        public UnityEvent onLaunched;

        [Tooltip("Déclenché si l'objet disparaît sans avoir été intercepté.")]
        public UnityEvent onMissed;

        protected Rigidbody rb;
        protected bool hasBeenInteracted;
        private float spawnTimestamp;

        protected virtual void Awake()
        {
            rb = GetComponent<Rigidbody>();
        }

        /// <summary>
        /// Initialise la vitesse parabolique et la rotation dès la sortie du Spawner.
        /// </summary>
        public virtual void InitializeLaunch(Vector3 initialVelocity, Vector3 angularVelocity)
        {
            if (rb == null) rb = GetComponent<Rigidbody>();

            spawnTimestamp = Time.time;
            hasBeenInteracted = false;

            rb.useGravity = true;
            rb.isKinematic = false;
            rb.SetLinearVelocity(initialVelocity);
            rb.angularVelocity = angularVelocity;

            if (windTrail != null)
            {
                windTrail.Clear();
            }

            onLaunched?.Invoke();
        }

        protected virtual void Update()
        {
            if (hasBeenInteracted) return;

            if (transform.position.y < despawnBelowY || (Time.time - spawnTimestamp) >= maxLifetime)
            {
                HandleMissed();
            }
        }

        protected virtual void OnCollisionEnter(Collision collision)
        {
            if (!despawnOnGroundCollision || hasBeenInteracted) return;
            if ((Time.time - spawnTimestamp) < groundCollisionGraceTime) return;

            Collider other = collision.collider;
            if (other == null) return;

            // Ignore les collisions avec les armes ou d'autres projectiles
            if (other.HasTagOrAttachedTag(GameTags.Blade) ||
                other.HasTagOrAttachedTag(GameTags.Shield) ||
                other.HasTagOrAttachedTag(GameTags.Fruit) ||
                other.HasTagOrAttachedTag(GameTags.Ring) ||
                other.HasTagOrAttachedTag(GameTags.Bomb))
            {
                return;
            }

            HandleMissed();
        }

        /// <summary>
        /// Appelé lorsque la lame du katana traverse cet objet.
        /// Retourne true si l'interaction a bien été consommée.
        /// </summary>
        public virtual bool OnBladeHit(BladeSlicer blade, Vector3 bladeVelocity, Vector3 hitPoint) => false;

        /// <summary>
        /// Appelé lorsque le bouclier touche cet objet.
        /// Retourne true si l'interaction a bien été consommée.
        /// </summary>
        public virtual bool OnShieldHit(ShieldBlock shield, Vector3 hitPoint) => false;

        /// <summary>
        /// Appelé lorsque l'objet est manqué (tombé sous la scène ou expiré).
        /// </summary>
        protected virtual void OnMissed()
        {
        }

        /// <summary>
        /// Empêche qu'un même objet soit tranché, équipé ou contré deux fois dans la même frame.
        /// </summary>
        protected bool TryConsumeInteraction()
        {
            if (hasBeenInteracted) return false;
            hasBeenInteracted = true;
            return true;
        }

        private void HandleMissed()
        {
            if (!TryConsumeInteraction()) return;

            OnMissed();
            onMissed?.Invoke();
            Destroy(gameObject);
        }
    }
}
