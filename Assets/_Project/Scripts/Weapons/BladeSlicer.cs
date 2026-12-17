using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace SamuraiForest
{
    /// <summary>
    /// Script de la lame du katana (main dominante, tag = Blade).
    /// Calcule la vitesse du geste en VR, filtre les touches accidentelles et dispatche l'interaction
    /// selon le tag touché : Fruit (couper), Bomb (exploser), Ring (équiper).
    /// </summary>
    public class BladeSlicer : MonoBehaviour
    {
        [Header("Détection & Seuils")]
        [Tooltip("Vitesse minimale (m/s) de la lame pour trancher un fruit ou une cible.")]
        [SerializeField, Min(0f)] private float minSliceSpeed = 1.2f;

        [Tooltip("Si coché, toucher une bombe avec la lame la fait exploser même à faible vitesse.")]
        [SerializeField] private bool explodeBombOnAnyTouch = true;

        [Tooltip("Point de référence vers la pointe de la lame pour mesurer la vitesse réelle du coup (recommandé).")]
        [SerializeField] private Transform bladeTip;

        [Tooltip("Axe local représentant la longueur de la lame (généralement Vector3.up ou Vector3.forward selon le modèle).")]
        [SerializeField] private Vector3 localBladeAxis = Vector3.up;

        [Tooltip("Lissage de la vitesse entre deux frames (0 = brut, 0.25 = fluide en VR).")]
        [SerializeField, Range(0f, 0.9f)] private float velocitySmoothing = 0.25f;

        [Header("Visuels Bonus Anneau (traînée dorée)")]
        [Tooltip("Particules dorées activées sur le katana pendant le bonus d'anneau.")]
        [SerializeField] private GameObject goldenBonusVfx;

        [Tooltip("TrailRenderer doré activé sur la lame pendant le bonus d'anneau.")]
        [SerializeField] private TrailRenderer goldenTrail;

        [Tooltip("Visuel optionnel d'anneau accroché à la garde/lame pendant le bonus.")]
        [SerializeField] private GameObject equippedRingVisual;

        [Header("Haptique VR (Meta Quest)")]
        [Tooltip("Référence vers VRWeaponSetup pour envoyer les vibrations sur la manette dominante.")]
        [SerializeField] private VRWeaponSetup weaponSetup;

        [SerializeField, Range(0f, 1f)] private float fruitHapticAmplitude = 0.4f;
        [SerializeField, Min(0f)] private float fruitHapticDuration = 0.08f;

        [SerializeField, Range(0f, 1f)] private float bombHapticAmplitude = 0.9f;
        [SerializeField, Min(0f)] private float bombHapticDuration = 0.3f;

        [SerializeField, Range(0f, 1f)] private float ringHapticAmplitude = 0.6f;
        [SerializeField, Min(0f)] private float ringHapticDuration = 0.15f;

        [Header("Événements Inspector (Audio / VFX)")]
        public UnityEvent onFruitSliced;
        public UnityEvent onBombHit;
        public UnityEvent onRingEquipped;

        public Vector3 CurrentVelocity { get; private set; }
        public float CurrentSpeed => CurrentVelocity.magnitude;
        public float MinSliceSpeed => minSliceSpeed;
        public Vector3 BladeAxisWorld => transform.TransformDirection(localBladeAxis).normalized;

        private Vector3 previousSamplePos;
        private bool hasInitialSample;
        private Coroutine bonusVisualCoroutine;

        private void OnEnable()
        {
            hasInitialSample = false;
            DeactivateRingBonusVisual();

            if (ScoreManager.Instance != null)
            {
                ScoreManager.Instance.OnBonusEnded += DeactivateRingBonusVisual;
            }
        }

        private void Start()
        {
            if (ScoreManager.Instance != null)
            {
                ScoreManager.Instance.OnBonusEnded -= DeactivateRingBonusVisual;
                ScoreManager.Instance.OnBonusEnded += DeactivateRingBonusVisual;
            }
        }

        private void OnDisable()
        {
            if (ScoreManager.Instance != null)
            {
                ScoreManager.Instance.OnBonusEnded -= DeactivateRingBonusVisual;
            }
        }

        private void Update()
        {
            Vector3 samplePos = bladeTip != null ? bladeTip.position : transform.position;

            if (!hasInitialSample)
            {
                previousSamplePos = samplePos;
                hasInitialSample = true;
                CurrentVelocity = Vector3.zero;
                return;
            }

            float dt = Time.deltaTime;
            if (dt > 0.0001f)
            {
                Vector3 rawVelocity = (samplePos - previousSamplePos) / dt;
                CurrentVelocity = Vector3.Lerp(rawVelocity, CurrentVelocity, velocitySmoothing);
            }

            previousSamplePos = samplePos;
        }

        private void OnTriggerEnter(Collider other)
        {
            // Cible de démarrage/redémarrage en VR (optionnelle)
            SliceableStartTarget startTarget = other.GetComponentInParent<SliceableStartTarget>();
            if (startTarget != null)
            {
                if (CurrentSpeed >= minSliceSpeed && startTarget.TryTriggerSlice())
                {
                    weaponSetup?.SendHapticImpulse(true, fruitHapticAmplitude, fruitHapticDuration);
                }
                return;
            }

            Vector3 hitPoint = other.ClosestPoint(bladeTip != null ? bladeTip.position : transform.position);

            if (other.HasTagOrAttachedTag(GameTags.Fruit))
            {
                if (CurrentSpeed < minSliceSpeed) return;

                Fruit fruit = other.GetComponentInParent<Fruit>();
                if (fruit != null && fruit.OnBladeHit(this, CurrentVelocity, hitPoint))
                {
                    onFruitSliced?.Invoke();
                    weaponSetup?.SendHapticImpulse(true, fruitHapticAmplitude, fruitHapticDuration);
                }
                return;
            }

            if (other.HasTagOrAttachedTag(GameTags.Bomb))
            {
                if (!explodeBombOnAnyTouch && CurrentSpeed < minSliceSpeed * 0.5f) return;

                Bomb bomb = other.GetComponentInParent<Bomb>();
                if (bomb != null && bomb.OnBladeHit(this, CurrentVelocity, hitPoint))
                {
                    onBombHit?.Invoke();
                    weaponSetup?.SendHapticImpulse(true, bombHapticAmplitude, bombHapticDuration);
                }
                return;
            }

            if (other.HasTagOrAttachedTag(GameTags.Ring))
            {
                Ring ring = other.GetComponentInParent<Ring>();
                if (ring != null && ring.OnBladeHit(this, CurrentVelocity, hitPoint))
                {
                    onRingEquipped?.Invoke();
                    weaponSetup?.SendHapticImpulse(true, ringHapticAmplitude, ringHapticDuration);
                }
            }
        }

        /// <summary>
        /// Active la traînée et l'effet doré sur l'épée pendant la durée du bonus d'anneau.
        /// </summary>
        public void ActivateRingBonusVisual(float duration)
        {
            if (goldenBonusVfx != null) goldenBonusVfx.SetActive(true);
            if (equippedRingVisual != null) equippedRingVisual.SetActive(true);
            if (goldenTrail != null)
            {
                goldenTrail.Clear();
                goldenTrail.emitting = true;
            }

            if (bonusVisualCoroutine != null)
            {
                StopCoroutine(bonusVisualCoroutine);
            }

            if (gameObject.activeInHierarchy)
            {
                bonusVisualCoroutine = StartCoroutine(DeactivateBonusAfterDelay(duration));
            }
        }

        /// <summary>
        /// Coupe les visuels dorés du bonus d'anneau.
        /// </summary>
        public void DeactivateRingBonusVisual()
        {
            if (bonusVisualCoroutine != null)
            {
                StopCoroutine(bonusVisualCoroutine);
                bonusVisualCoroutine = null;
            }

            if (goldenBonusVfx != null) goldenBonusVfx.SetActive(false);
            if (equippedRingVisual != null) equippedRingVisual.SetActive(false);
            if (goldenTrail != null) goldenTrail.emitting = false;
        }

        private IEnumerator DeactivateBonusAfterDelay(float duration)
        {
            yield return new WaitForSeconds(duration);
            DeactivateRingBonusVisual();
        }
    }
}
