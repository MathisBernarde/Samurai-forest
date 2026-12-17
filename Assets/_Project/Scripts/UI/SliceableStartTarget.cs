using UnityEngine;
using UnityEngine.Events;

namespace SamuraiForest
{
    /// <summary>
    /// Cible tranchable en VR pour démarrer ou relancer la partie directement au katana
    /// (alternative immersive aux boutons UI classiques, façon Fruit Ninja).
    /// Se masque automatiquement pendant que la partie est en cours.
    /// </summary>
    public class SliceableStartTarget : MonoBehaviour
    {
        [Header("Feedback de démarrage (\"Tranche le premier fruit pour commencer\")")]
        [Tooltip("Prefab Fruit_<Nom>_Cut optionnel instancié en 2 moitiés lorsqu'on tranche la cible de départ.")]
        [SerializeField] private GameObject cutTargetPrefab;

        [Tooltip("Force d'écartement des 2 moitiés lors de la coupe de démarrage.")]
        [SerializeField, Min(0f)] private float separationImpulse = 2.0f;

        [Tooltip("Durée de vie des moitiés coupées (secondes).")]
        [SerializeField, Min(0.5f)] private float halvesLifetime = 3f;

        [Tooltip("VFX optionnel joué quand le joueur tranche la cible de démarrage.")]
        [SerializeField] private GameObject triggerVfxPrefab;

        [Tooltip("Durée de vie du VFX instancié.")]
        [SerializeField, Min(0.2f)] private float vfxLifetime = 2f;

        [Tooltip("Son optionnel joué quand le joueur tranche la cible.")]
        [SerializeField] private AudioClip triggerSfx;

        [SerializeField, Range(0f, 1f)] private float sfxVolume = 1f;

        [Tooltip("Rotation lente de la cible pour la rendre visuellement attractive.")]
        [SerializeField] private float idleSpinSpeed = 45f;

        [Header("Événement Inspector")]
        public UnityEvent onTargetSliced;

        private bool isSubscribed;

        private void OnEnable()
        {
            TrySubscribe();
        }

        private void Start()
        {
            TrySubscribe();
            if (GameManager.Instance != null)
            {
                HandleStateChanged(GameManager.Instance.CurrentState);
            }
        }

        private void OnDestroy()
        {
            if (isSubscribed && GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged -= HandleStateChanged;
            }
        }

        private void Update()
        {
            if (idleSpinSpeed != 0f)
            {
                transform.Rotate(Vector3.up, idleSpinSpeed * Time.deltaTime, Space.World);
            }
        }

        /// <summary>
        /// Appelé par BladeSlicer lorsqu'il traverse cette cible avec une vitesse suffisante.
        /// </summary>
        public bool TryTriggerSlice()
        {
            if (GameManager.Instance == null) return false;
            if (GameManager.Instance.CurrentState == GameState.Playing) return false;

            Vector3 pos = transform.position;
            Quaternion rot = transform.rotation;

            if (cutTargetPrefab != null)
            {
                GameObject cutInstance = Instantiate(cutTargetPrefab, pos, rot);
                Rigidbody[] halves = cutInstance.GetComponentsInChildren<Rigidbody>();
                for (int i = 0; i < halves.Length; i++)
                {
                    if (halves[i] == null) continue;
                    float sign = (i % 2 == 0) ? -1f : 1f;
                    halves[i].isKinematic = false;
                    halves[i].useGravity = true;
                    halves[i].SetLinearVelocity(rot * Vector3.right * (separationImpulse * sign) + Vector3.up * 0.8f);
                }
                Destroy(cutInstance, halvesLifetime);
            }

            if (triggerVfxPrefab != null)
            {
                GameObject vfx = Instantiate(triggerVfxPrefab, pos, Quaternion.identity);
                Destroy(vfx, vfxLifetime);
            }

            if (triggerSfx != null)
            {
                AudioSource.PlayClipAtPoint(triggerSfx, pos, sfxVolume);
            }

            onTargetSliced?.Invoke();
            GameManager.Instance.StartGame();
            return true;
        }

        private void TrySubscribe()
        {
            if (isSubscribed || GameManager.Instance == null) return;

            GameManager.Instance.OnStateChanged += HandleStateChanged;
            isSubscribed = true;
        }

        private void HandleStateChanged(GameState state)
        {
            // Visible en attente ou en fin de partie, caché pendant la session active
            bool shouldBeVisible = state != GameState.Playing;
            gameObject.SetActive(shouldBeVisible);
        }
    }
}
