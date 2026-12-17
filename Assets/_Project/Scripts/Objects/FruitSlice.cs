using UnityEngine;
using UnityEngine.Events;

namespace SamuraiForest
{
    /// <summary>
    /// Gère la découpe d'un fruit par swap de prefab (Fruit_<Nom> -> Fruit_<Nom>_Cut à 2 moitiés),
    /// l'impulsion d'écartement des moitiés, le VFX de jus/éclats et le son de coupe.
    /// Robuste et optimisé pour Meta Quest 2/3.
    /// </summary>
    public class FruitSlice : MonoBehaviour
    {
        [Header("Prefab coupé (2 moitiés avec intérieur modélisé)")]
        [Tooltip("Prefab Fruit_<Nom>_Cut contenant 2 objets enfants dotés chacun d'un Rigidbody et d'un Collider.")]
        [SerializeField] private GameObject cutFruitPrefab;

        [Header("Physique des moitiés")]
        [Tooltip("Force d'écartement appliquée aux deux moitiés perpendiculairement au plan de coupe.")]
        [SerializeField, Min(0f)] private float separationImpulse = 2.2f;

        [Tooltip("Petite poussée verticale ajoutée lors de la coupe pour un effet dynamique lisible.")]
        [SerializeField] private float upwardBoost = 0.8f;

        [Tooltip("Couple de rotation appliqué aux deux moitiés.")]
        [SerializeField, Min(0f)] private float halfTorque = 3.5f;

        [Tooltip("Part de la vitesse d'origine du fruit conservée par les deux moitiés (0 à 1).")]
        [SerializeField, Range(0f, 1f)] private float velocityInheritance = 0.5f;

        [Tooltip("Durée de vie (secondes) des moitiés coupées avant destruction automatique (perf Quest).")]
        [SerializeField, Min(0.5f)] private float halvesLifetime = 4f;

        [Tooltip("Oriente le plan de coupe du prefab _Cut selon la direction du coup de katana.")]
        [SerializeField] private bool alignCutWithBlade = true;

        [Header("Feedback Visuel & Audio")]
        [Tooltip("Prefab de particules (éclats de jus / étincelles de coupe) instancié au point de coupe.")]
        [SerializeField] private GameObject sliceVfxPrefab;

        [Tooltip("Durée de vie du VFX instancié avant destruction.")]
        [SerializeField, Min(0.2f)] private float vfxLifetime = 2f;

        [Tooltip("Son de tranche joué au point d'impact (PlayClipAtPoint pour ne pas être coupé à la destruction du fruit).")]
        [SerializeField] private AudioClip sliceSfx;

        [Tooltip("Volume du son de tranche.")]
        [SerializeField, Range(0f, 1f)] private float sfxVolume = 1f;

        [Header("Événement Inspector")]
        [Tooltip("Déclenché juste au moment de la découpe.")]
        public UnityEvent onFruitSliced;

        /// <summary>
        /// Remplace le fruit entier par son prefab à deux moitiés, applique les impulsions et détruit l'original.
        /// </summary>
        public void Slice(Vector3 originalVelocity, Vector3 bladeVelocity, Vector3 bladeAxis)
        {
            Vector3 spawnPos = transform.position;
            Quaternion spawnRot = ComputeCutRotation(bladeVelocity, bladeAxis);

            if (cutFruitPrefab != null)
            {
                GameObject cutInstance = Instantiate(cutFruitPrefab, spawnPos, spawnRot);
                ApplyHalvesPhysics(cutInstance, originalVelocity, bladeVelocity, spawnRot);
                Destroy(cutInstance, halvesLifetime);
            }
            else
            {
                Debug.LogWarning($"[FruitSlice] cutFruitPrefab non assigné sur {name}. Pensez à brancher Fruit_<Nom>_Cut.", this);
            }

            if (sliceVfxPrefab != null)
            {
                GameObject vfx = Instantiate(sliceVfxPrefab, spawnPos, spawnRot);
                Destroy(vfx, vfxLifetime);
            }

            if (sliceSfx != null)
            {
                AudioSource.PlayClipAtPoint(sliceSfx, spawnPos, sfxVolume);
            }

            onFruitSliced?.Invoke();
            Destroy(gameObject);
        }

        private Quaternion ComputeCutRotation(Vector3 bladeVelocity, Vector3 bladeAxis)
        {
            if (!alignCutWithBlade || bladeVelocity.sqrMagnitude < 0.01f)
            {
                return transform.rotation;
            }

            Vector3 slashForward = bladeVelocity.normalized;
            Vector3 slashUp = bladeAxis.sqrMagnitude > 0.01f ? bladeAxis.normalized : Vector3.up;

            // Le plan de coupe est défini par le mouvement de la lame et son axe longitudinal :
            // sa normale (perpendiculaire au tranchant) correspond à l'axe X local de séparation des 2 moitiés.
            Vector3 cutNormal = Vector3.Cross(slashForward, slashUp);
            if (cutNormal.sqrMagnitude < 0.001f)
            {
                return transform.rotation;
            }

            cutNormal.Normalize();
            Vector3 orthoForward = Vector3.Cross(slashUp, cutNormal).normalized;
            return Quaternion.LookRotation(orthoForward, slashUp);
        }

        private void ApplyHalvesPhysics(GameObject cutInstance, Vector3 originalVelocity, Vector3 bladeVelocity, Quaternion cutRotation)
        {
            Rigidbody[] halves = cutInstance.GetComponentsInChildren<Rigidbody>();
            if (halves == null || halves.Length == 0)
            {
                Debug.LogWarning($"[FruitSlice] Aucun Rigidbody trouvé dans les enfants de {cutInstance.name}.", cutInstance);
                return;
            }

            Vector3 baseVelocity = originalVelocity * velocityInheritance + bladeVelocity * 0.15f + Vector3.up * upwardBoost;
            Vector3 separationDir = cutRotation * Vector3.right;

            for (int i = 0; i < halves.Length; i++)
            {
                Rigidbody halfRb = halves[i];
                if (halfRb == null) continue;

                // Alterne le sens d'écartement (moitié 0 à gauche, moitié 1 à droite)
                float sign = (i % 2 == 0) ? -1f : 1f;
                Vector3 halfVelocity = baseVelocity + separationDir * (separationImpulse * sign);

                halfRb.isKinematic = false;
                halfRb.useGravity = true;
                halfRb.SetLinearVelocity(halfVelocity);
                halfRb.AddTorque(cutRotation * Vector3.forward * (halfTorque * sign), ForceMode.Impulse);
            }
        }
    }
}
