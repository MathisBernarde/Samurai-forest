using UnityEngine;
using UnityEngine.Events;

namespace SamuraiForest
{
    /// <summary>
    /// Comportement d'une bombe ou dynamite :
    /// - Si tranchée au katana (Blade) -> explosion immédiate + pénalité (vie et/ou points).
    /// - Si contrée avec le bouclier (Shield) -> neutralisée + déviation sans pénalité.
    /// À attacher sur Bomb_Standard et Dynamite_Standard (avec tag = Bomb).
    /// </summary>
    public class Bomb : ThrowableObject
    {
        [Header("Pénalités (si tranchée au katana)")]
        [Tooltip("Nombre de vies perdues lors d'une explosion.")]
        [SerializeField, Min(0)] private int lifePenalty = 1;

        [Tooltip("Points retirés lors d'une explosion.")]
        [SerializeField, Min(0)] private int scorePenalty = 25;

        [Header("Contre au bouclier")]
        [Tooltip("Petit bonus de points optionnel lors d'un contre réussi au bouclier (0 pour aucun).")]
        [SerializeField, Min(0)] private int blockBonusPoints = 5;

        [Tooltip("Si coché, détruit la bombe instantanément au contact du bouclier. Sinon la projette au loin avant destruction.")]
        [SerializeField] private bool destroyImmediatelyOnBlock = false;

        [Tooltip("Vitesse de rebond lorsqu'une bombe est repoussée par le bouclier.")]
        [SerializeField, Min(1f)] private float deflectionSpeed = 7f;

        [Tooltip("Durée avant destruction après avoir été repoussée par le bouclier.")]
        [SerializeField, Min(0.2f)] private float deflectedLifetime = 1.5f;

        [Header("Feedback Visuel & Audio")]
        [Tooltip("Prefab de particules d'explosion.")]
        [SerializeField] private GameObject explosionVfxPrefab;

        [Tooltip("Prefab de particules d'étincelles / onde de choc lors d'un contre au bouclier.")]
        [SerializeField] private GameObject blockVfxPrefab;

        [Tooltip("Durée de vie des VFX instanciés.")]
        [SerializeField, Min(0.2f)] private float vfxLifetime = 2.5f;

        [Tooltip("Son d'explosion si tranchée.")]
        [SerializeField] private AudioClip explosionSfx;

        [Tooltip("Son métallique/bois lors du contre au bouclier.")]
        [SerializeField] private AudioClip blockSfx;

        [Tooltip("Volume des effets sonores de la bombe.")]
        [SerializeField, Range(0f, 1f)] private float sfxVolume = 1f;

        [Header("Événements Inspector")]
        [Tooltip("Déclenché quand la bombe explose (coup de katana).")]
        public UnityEvent onExploded;

        [Tooltip("Déclenché quand la bombe est contrée au bouclier.")]
        public UnityEvent onBlocked;

        public override bool OnBladeHit(BladeSlicer blade, Vector3 bladeVelocity, Vector3 hitPoint)
        {
            return Explode();
        }

        public override bool OnShieldHit(ShieldBlock shield, Vector3 hitPoint)
        {
            Vector3 deflectDir = shield != null
                ? shield.GetDeflectDirection(transform.position)
                : -transform.forward;

            return Block(deflectDir);
        }

        protected override void OnMissed()
        {
            GameManager.Instance?.NotifyBombMissed();
        }

        /// <summary>
        /// Fait exploser la bombe et applique les pénalités.
        /// </summary>
        public bool Explode()
        {
            if (!TryConsumeInteraction()) return false;

            Vector3 pos = transform.position;

            if (explosionVfxPrefab != null)
            {
                GameObject vfx = Instantiate(explosionVfxPrefab, pos, Quaternion.identity);
                Destroy(vfx, vfxLifetime);
            }

            if (explosionSfx != null)
            {
                AudioSource.PlayClipAtPoint(explosionSfx, pos, sfxVolume);
            }

            ScoreManager.Instance?.RegisterBombHit();
            GameManager.Instance?.NotifyBombExploded(lifePenalty, scorePenalty);

            onExploded?.Invoke();
            Destroy(gameObject);
            return true;
        }

        /// <summary>
        /// Neutralise la bombe suite à un blocage au bouclier.
        /// </summary>
        public bool Block(Vector3 deflectDirection)
        {
            if (!TryConsumeInteraction()) return false;

            Vector3 pos = transform.position;

            if (blockBonusPoints > 0)
            {
                ScoreManager.Instance?.RegisterBombBlocked(blockBonusPoints);
            }
            else
            {
                ScoreManager.Instance?.RegisterBombBlocked(0);
            }

            if (blockVfxPrefab != null)
            {
                GameObject vfx = Instantiate(blockVfxPrefab, pos, Quaternion.identity);
                Destroy(vfx, vfxLifetime);
            }

            if (blockSfx != null)
            {
                AudioSource.PlayClipAtPoint(blockSfx, pos, sfxVolume);
            }

            onBlocked?.Invoke();

            if (destroyImmediatelyOnBlock)
            {
                Destroy(gameObject);
                return true;
            }

            // Désactive les colliders pour éviter toute seconde interaction pendant la déviation
            foreach (Collider col in GetComponentsInChildren<Collider>())
            {
                col.enabled = false;
            }

            if (rb != null)
            {
                rb.isKinematic = false;
                rb.useGravity = true;
                Vector3 dir = deflectDirection.sqrMagnitude > 0.001f ? deflectDirection.normalized : Vector3.forward;
                rb.SetLinearVelocity(dir * deflectionSpeed);
            }

            Destroy(gameObject, deflectedLifetime);
            return true;
        }
    }
}
