using UnityEngine;
using UnityEngine.Events;

namespace SamuraiForest
{
    /// <summary>
    /// Gère l'équipement d'un anneau lorsque le joueur passe la lame du katana à travers son ouverture.
    /// Active un bonus temporaire (multiplicateur + traînée dorée sur l'épée).
    /// </summary>
    public class RingEquip : MonoBehaviour
    {
        [Header("Bonus temporaire")]
        [Tooltip("Multiplicateur de score accordé (ex: 2 pour x2).")]
        [SerializeField, Min(2)] private int bonusMultiplier = 2;

        [Tooltip("Durée du bonus en secondes.")]
        [SerializeField, Min(1f)] private float bonusDuration = 15f;

        [Header("Détection du passage de la lame dans l'anneau")]
        [Tooltip("Si coché, vérifie que la lame est grossièrement alignée avec l'axe du trou de l'anneau (pour ne pas le trancher de côté).")]
        [SerializeField] private bool requireBladeAlignment = true;

        [Tooltip("Angle maximal autorisé (degrés) entre l'axe du katana et l'axe du trou de l'anneau.")]
        [SerializeField, Range(15f, 89f)] private float maxAlignmentAngle = 68f;

        [Tooltip("Axe local traversant le trou de l'anneau (Vector3.forward si l'anneau fait face à +Z).")]
        [SerializeField] private Vector3 localRingHoleAxis = Vector3.forward;

        [Tooltip("Si coché, ignore les coups trop violents (si on veut forcer un geste posé pour enfiler l'anneau).")]
        [SerializeField] private bool rejectHighSpeedSlash = false;

        [Tooltip("Vitesse maximale autorisée de la lame si rejectHighSpeedSlash est activé (m/s).")]
        [SerializeField, Min(0.5f)] private float maxEquipSpeed = 6f;

        [Header("Feedback Visuel & Audio")]
        [Tooltip("Prefab de particules dorées affiché lors de l'équipement de l'anneau.")]
        [SerializeField] private GameObject equipVfxPrefab;

        [Tooltip("Durée de vie du VFX instancié avant destruction.")]
        [SerializeField, Min(0.2f)] private float vfxLifetime = 2f;

        [Tooltip("Son magique/doré joué lors de l'équipement de l'anneau.")]
        [SerializeField] private AudioClip equipSfx;

        [Tooltip("Volume du son d'équipement.")]
        [SerializeField, Range(0f, 1f)] private float sfxVolume = 1f;

        [Header("Événement Inspector")]
        [Tooltip("Déclenché au moment où l'anneau est équipé sur l'épée.")]
        public UnityEvent onRingEquipped;

        /// <summary>
        /// Vérifie les conditions de passage dans l'anneau et active le bonus si valides.
        /// </summary>
        public bool TryEquip(BladeSlicer blade, Vector3 bladeVelocity)
        {
            if (blade == null) return false;

            if (rejectHighSpeedSlash && bladeVelocity.magnitude > maxEquipSpeed)
            {
                return false;
            }

            if (requireBladeAlignment)
            {
                Vector3 holeAxisWorld = transform.TransformDirection(localRingHoleAxis).normalized;
                Vector3 bladeAxisWorld = blade.BladeAxisWorld.normalized;

                // Valeur absolue du produit scalaire : fonctionne que la lame entre par l'avant ou par l'arrière
                float alignmentDot = Mathf.Abs(Vector3.Dot(holeAxisWorld, bladeAxisWorld));
                float minDot = Mathf.Cos(maxAlignmentAngle * Mathf.Deg2Rad);

                if (alignmentDot < minDot)
                {
                    return false;
                }
            }

            ScoreManager.Instance?.ActivateMultiplierBonus(bonusMultiplier, bonusDuration);
            blade.ActivateRingBonusVisual(bonusDuration);

            Vector3 spawnPos = transform.position;

            if (equipVfxPrefab != null)
            {
                GameObject vfx = Instantiate(equipVfxPrefab, spawnPos, Quaternion.identity);
                Destroy(vfx, vfxLifetime);
            }

            if (equipSfx != null)
            {
                AudioSource.PlayClipAtPoint(equipSfx, spawnPos, sfxVolume);
            }

            onRingEquipped?.Invoke();
            Destroy(gameObject);
            return true;
        }
    }
}
