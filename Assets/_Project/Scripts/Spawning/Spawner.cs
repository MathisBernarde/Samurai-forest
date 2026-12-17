using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace SamuraiForest
{
    /// <summary>
    /// Lance les objets (fruits, anneaux, bombes/dynamites) en trajectoire parabolique (en cloche)
    /// depuis des points situés derrière les arbres vers la zone de jeu devant le joueur.
    /// La cadence et le danger augmentent progressivement au fil de la partie.
    /// </summary>
    public class Spawner : MonoBehaviour
    {
        private enum SpawnCategory
        {
            Fruit,
            Ring,
            Bomb
        }

        [Header("Points de spawn & Zone cible (compatible Environment.prefab de Mathis)")]
        [Tooltip("Parent nommé 'SpawnPoints' contenant les enfants SpawnPoint_01..06. Remplit automatiquement Spawn Points si laissé vide.")]
        [SerializeField] private Transform spawnPointsParent;

        [Tooltip("Liste manuelle des positions derrière les arbres (remplie automatiquement depuis Spawn Points Parent si vide).")]
        [SerializeField] private Transform[] spawnPoints;

        [Tooltip("BoxCollider de 'TargetZone' (fourni par Mathis en (0, 1.7, 1.2) taille (2, 1, 1)). Prioritaire sur Target Zone Size.")]
        [SerializeField] private BoxCollider targetZoneBox;

        [Tooltip("Centre de la zone cible (utilisé si Target Zone Box n'est pas assigné).")]
        [SerializeField] private Transform targetZoneCenter;

        [Tooltip("Dimensions par défaut (Largeur, Hauteur, Profondeur) si Target Zone Box n'est pas assigné.")]
        [SerializeField] private Vector3 targetZoneSize = new Vector3(2f, 1f, 1f);

        [Header("Trajectoire parabolique (en cloche)")]
        [Tooltip("Hauteur minimale du sommet de la cloche au-dessus du point le plus haut (spawn ou cible).")]
        [SerializeField, Min(0.1f)] private float minArcHeightAboveHighest = 1.0f;

        [Tooltip("Hauteur maximale du sommet de la cloche au-dessus du point le plus haut (spawn ou cible).")]
        [SerializeField, Min(0.2f)] private float maxArcHeightAboveHighest = 2.2f;

        [Header("Prefabs des objets (conventions équipe)")]
        [Tooltip("Prefabs Fruit_<Nom> (doivent porter Fruit + FruitSlice + tag Fruit).")]
        [SerializeField] private GameObject[] fruitPrefabs;

        [Tooltip("Prefab Ring_Bonus (doit porter Ring + RingEquip + tag Ring).")]
        [SerializeField] private GameObject ringPrefab;

        [Tooltip("Prefabs Bomb_Standard / Dynamite_Standard (doivent porter Bomb + tag Bomb).")]
        [SerializeField] private GameObject[] bombPrefabs;

        [Header("Probabilités de tirage (poids relatifs)")]
        [Tooltip("Poids de tirage des fruits.")]
        [SerializeField, Min(0f)] private float fruitWeight = 70f;

        [Tooltip("Poids de tirage de l'anneau bonus.")]
        [SerializeField, Min(0f)] private float ringWeight = 12f;

        [Tooltip("Poids de tirage de base des bombes/dynamites.")]
        [SerializeField, Min(0f)] private float bombWeight = 18f;

        [Tooltip("Temps minimum (en secondes) entre deux apparitions d'anneaux pour garder le bonus rare.")]
        [SerializeField, Min(0f)] private float minSecondsBetweenRings = 10f;

        [Header("Difficulté progressive")]
        [Tooltip("Intervalle entre deux vagues au début de la partie (secondes).")]
        [SerializeField, Min(0.2f)] private float initialSpawnInterval = 2.2f;

        [Tooltip("Intervalle minimum entre deux vagues à difficulté maximale (secondes).")]
        [SerializeField, Min(0.2f)] private float minSpawnInterval = 0.75f;

        [Tooltip("Durée (secondes) pour atteindre la difficulté maximale.")]
        [SerializeField, Min(10f)] private float difficultyRampDuration = 120f;

        [Tooltip("Courbe d'évolution de la difficulté (0 = début, 1 = max).")]
        [SerializeField] private AnimationCurve difficultyCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        [Tooltip("Nombre maximum d'objets lancés dans une même rafale à difficulté maximale.")]
        [SerializeField, Range(1, 5)] private int maxSimultaneousSpawns = 3;

        [Tooltip("Probabilité d'avoir une rafale multi-objets à difficulté maximale (0 à 1).")]
        [SerializeField, Range(0f, 1f)] private float multiSpawnMaxChance = 0.45f;

        [Tooltip("Petit décalage entre chaque objet d'une même rafale (secondes).")]
        [SerializeField, Min(0f)] private float multiSpawnDelay = 0.2f;

        [Tooltip("Facteur multiplicateur du poids des bombes à difficulté maximale.")]
        [SerializeField, Min(1f)] private float bombWeightMultiplierAtMaxDifficulty = 1.5f;

        [Header("Rotation en vol")]
        [Tooltip("Vitesse de rotation angulaire minimale des fruits et bombes (rad/s).")]
        [SerializeField] private float minSpinSpeed = 2f;

        [Tooltip("Vitesse de rotation angulaire maximale des fruits et bombes (rad/s).")]
        [SerializeField] private float maxSpinSpeed = 6f;

        [Tooltip("Vitesse de rotation douce pour l'anneau afin que le trou reste lisible.")]
        [SerializeField] private float ringSpinSpeed = 0.8f;

        [Header("Audio & Événements Inspector")]
        [Tooltip("Son whoosh joué à la position de spawn lors du lancer d'un objet.")]
        [SerializeField] private AudioClip whooshSfx;

        [Tooltip("Volume du whoosh de lancer.")]
        [SerializeField, Range(0f, 1f)] private float whooshVolume = 0.7f;

        [Tooltip("Déclenché à chaque lancer d'objet.")]
        public UnityEvent onObjectSpawned;

        [Tooltip("Déclenché à chaque lancer d'objet avec sa position de départ.")]
        public UnityEvent<Vector3> onObjectSpawnedAtPosition;

        private readonly List<ThrowableObject> activeObjects = new List<ThrowableObject>();
        private Coroutine spawnCoroutine;
        private float spawnStartTime;
        private float lastRingSpawnTime = -999f;
        private bool isSpawning;

        private void Awake()
        {
            ResolveSceneReferences();
        }

        /// <summary>
        /// Démarre la boucle de lancer d'objets.
        /// </summary>
        public void StartSpawning()
        {
            if (isSpawning) return;

            ResolveSceneReferences();

            if (spawnPoints == null || spawnPoints.Length == 0)
            {
                Debug.LogError("[Spawner] Aucun point de spawn trouvé ! Assignez SpawnPoints ou Spawn Points dans l'Inspector.", this);
                return;
            }

            isSpawning = true;
            spawnStartTime = Time.time;
            lastRingSpawnTime = -999f;
            spawnCoroutine = StartCoroutine(SpawnLoopRoutine());
        }

        /// <summary>
        /// Arrête la boucle de lancer d'objets.
        /// </summary>
        public void StopSpawning()
        {
            isSpawning = false;
            if (spawnCoroutine != null)
            {
                StopCoroutine(spawnCoroutine);
                spawnCoroutine = null;
            }
        }

        /// <summary>
        /// Détruit immédiatement tous les objets encore en vol (utile au redémarrage d'une partie).
        /// </summary>
        public void ClearAllActiveObjects()
        {
            for (int i = activeObjects.Count - 1; i >= 0; i--)
            {
                if (activeObjects[i] != null)
                {
                    Destroy(activeObjects[i].gameObject);
                }
            }

            activeObjects.Clear();
        }

        private IEnumerator SpawnLoopRoutine()
        {
            // Petit délai initial pour laisser le joueur se préparer
            yield return new WaitForSeconds(0.8f);

            while (isSpawning)
            {
                float difficulty = GetNormalizedDifficulty();
                int count = DetermineWaveCount(difficulty);

                for (int i = 0; i < count; i++)
                {
                    if (!isSpawning) yield break;
                    SpawnSingleRandomObject(difficulty);

                    if (i < count - 1 && multiSpawnDelay > 0f)
                    {
                        yield return new WaitForSeconds(multiSpawnDelay);
                    }
                }

                float waitInterval = Mathf.Lerp(initialSpawnInterval, minSpawnInterval, difficulty);
                yield return new WaitForSeconds(waitInterval);
            }
        }

        private float GetNormalizedDifficulty()
        {
            float elapsed = Time.time - spawnStartTime;
            float rawT = Mathf.Clamp01(elapsed / Mathf.Max(1f, difficultyRampDuration));
            return Mathf.Clamp01(difficultyCurve.Evaluate(rawT));
        }

        private int DetermineWaveCount(float difficulty)
        {
            if (maxSimultaneousSpawns <= 1) return 1;

            float chance = difficulty * multiSpawnMaxChance;
            if (Random.value > chance) return 1;

            int dynamicMax = Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(1f, maxSimultaneousSpawns, difficulty)), 1, maxSimultaneousSpawns);
            return Random.Range(2, dynamicMax + 1);
        }

        private void SpawnSingleRandomObject(float difficulty)
        {
            Transform chosenSpawn = GetValidRandomSpawnPoint();
            if (chosenSpawn == null) return;

            SpawnCategory category = PickCategory(difficulty);
            GameObject prefab = GetPrefabForCategory(category);

            // Repli sur un fruit si la catégorie tirée n'a pas encore de prefab assigné
            if (prefab == null)
            {
                category = SpawnCategory.Fruit;
                prefab = GetPrefabForCategory(category);
            }

            if (prefab == null)
            {
                Debug.LogWarning("[Spawner] Aucun prefab disponible à lancer.", this);
                return;
            }

            Vector3 spawnPos = chosenSpawn.position;
            Vector3 targetPos = GetRandomPointInTargetZone();
            Vector3 launchVelocity = CalculateParabolicVelocity(spawnPos, targetPos);

            Quaternion initialRotation = Random.rotation;
            Vector3 angularVelocity;

            if (category == SpawnCategory.Ring)
            {
                lastRingSpawnTime = Time.time;
                // Oriente l'anneau face à la trajectoire pour que le trou soit lisible et atteignable à la lame
                Vector3 toTarget = (targetPos - spawnPos).normalized;
                initialRotation = Quaternion.LookRotation(toTarget, Vector3.up);
                angularVelocity = toTarget * ringSpinSpeed;
            }
            else
            {
                float spinMagnitude = Random.Range(minSpinSpeed, maxSpinSpeed);
                angularVelocity = Random.onUnitSphere * spinMagnitude;
            }

            GameObject spawnedGo = Instantiate(prefab, spawnPos, initialRotation);
            ThrowableObject throwable = spawnedGo.GetComponent<ThrowableObject>();
            if (throwable != null)
            {
                throwable.InitializeLaunch(launchVelocity, angularVelocity);
                RegisterActiveObject(throwable);
            }
            else
            {
                Rigidbody rb = spawnedGo.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    rb.SetLinearVelocity(launchVelocity);
                    rb.angularVelocity = angularVelocity;
                }
            }

            if (whooshSfx != null)
            {
                AudioSource.PlayClipAtPoint(whooshSfx, spawnPos, whooshVolume);
            }

            onObjectSpawned?.Invoke();
            onObjectSpawnedAtPosition?.Invoke(spawnPos);
        }

        private Transform GetValidRandomSpawnPoint()
        {
            if (spawnPoints == null || spawnPoints.Length == 0) return null;

            for (int attempt = 0; attempt < 5; attempt++)
            {
                Transform candidate = spawnPoints[Random.Range(0, spawnPoints.Length)];
                if (candidate != null) return candidate;
            }

            return null;
        }

        private SpawnCategory PickCategory(float difficulty)
        {
            bool canSpawnFruit = fruitPrefabs != null && fruitPrefabs.Length > 0;
            bool canSpawnRing = ringPrefab != null && (Time.time - lastRingSpawnTime >= minSecondsBetweenRings);
            bool canSpawnBomb = bombPrefabs != null && bombPrefabs.Length > 0;

            float wFruit = canSpawnFruit ? fruitWeight : 0f;
            float wRing = canSpawnRing ? ringWeight : 0f;
            float wBomb = canSpawnBomb ? bombWeight * Mathf.Lerp(1f, bombWeightMultiplierAtMaxDifficulty, difficulty) : 0f;

            float totalWeight = wFruit + wRing + wBomb;
            if (totalWeight <= 0f) return SpawnCategory.Fruit;

            float roll = Random.Range(0f, totalWeight);
            if (roll < wFruit) return SpawnCategory.Fruit;
            if (roll < wFruit + wRing) return SpawnCategory.Ring;
            return SpawnCategory.Bomb;
        }

        private GameObject GetPrefabForCategory(SpawnCategory category)
        {
            switch (category)
            {
                case SpawnCategory.Fruit:
                    if (fruitPrefabs == null || fruitPrefabs.Length == 0) return null;
                    return fruitPrefabs[Random.Range(0, fruitPrefabs.Length)];

                case SpawnCategory.Ring:
                    return ringPrefab;

                case SpawnCategory.Bomb:
                    if (bombPrefabs == null || bombPrefabs.Length == 0) return null;
                    return bombPrefabs[Random.Range(0, bombPrefabs.Length)];

                default:
                    return null;
            }
        }

        private void ResolveSceneReferences()
        {
            if (spawnPoints == null || spawnPoints.Length == 0)
            {
                if (spawnPointsParent == null)
                {
                    GameObject spGo = GameObject.Find("SpawnPoints");
                    if (spGo != null) spawnPointsParent = spGo.transform;
                }

                if (spawnPointsParent != null && spawnPointsParent.childCount > 0)
                {
                    spawnPoints = new Transform[spawnPointsParent.childCount];
                    for (int i = 0; i < spawnPointsParent.childCount; i++)
                    {
                        spawnPoints[i] = spawnPointsParent.GetChild(i);
                    }
                }
            }

            if (targetZoneBox == null)
            {
                if (targetZoneCenter != null)
                {
                    targetZoneBox = targetZoneCenter.GetComponent<BoxCollider>();
                }
                else
                {
                    GameObject tzGo = GameObject.Find("TargetZone");
                    if (tzGo != null)
                    {
                        targetZoneBox = tzGo.GetComponent<BoxCollider>();
                        if (targetZoneBox == null) targetZoneCenter = tzGo.transform;
                    }
                }
            }

            if (targetZoneBox != null)
            {
                targetZoneCenter = targetZoneBox.transform;
            }
        }

        private void GetTargetZoneParams(out Transform zoneTransform, out Vector3 localCenter, out Vector3 size)
        {
            if (targetZoneBox != null)
            {
                zoneTransform = targetZoneBox.transform;
                localCenter = targetZoneBox.center;
                size = targetZoneBox.size;
                return;
            }

            zoneTransform = targetZoneCenter;
            localCenter = Vector3.zero;
            size = targetZoneSize;
        }

        private Vector3 GetRandomPointInTargetZone()
        {
            GetTargetZoneParams(out Transform zoneTransform, out Vector3 localCenter, out Vector3 size);
            Vector3 half = size * 0.5f;

            Vector3 localOffset = localCenter + new Vector3(
                Random.Range(-half.x, half.x),
                Random.Range(-half.y, half.y),
                Random.Range(-half.z, half.z)
            );

            if (zoneTransform != null)
            {
                return zoneTransform.TransformPoint(localOffset);
            }

            return (transform.position + transform.forward * 1.2f) + localOffset;
        }

        /// <summary>
        /// Calcule la vitesse initiale exacte pour une trajectoire parabolique sous gravité Unity.
        /// </summary>
        private Vector3 CalculateParabolicVelocity(Vector3 startPos, Vector3 endPos)
        {
            float gravity = Physics.gravity.y; // valeur négative (~ -9.81)
            float gAbs = Mathf.Abs(gravity);
            if (gAbs < 0.01f) gAbs = 9.81f;

            float arcMargin = Random.Range(minArcHeightAboveHighest, Mathf.Max(minArcHeightAboveHighest, maxArcHeightAboveHighest));
            float peakY = Mathf.Max(startPos.y, endPos.y) + arcMargin;

            float riseHeight = Mathf.Max(0.1f, peakY - startPos.y);
            float fallHeight = Mathf.Max(0.1f, peakY - endPos.y);

            float timeUp = Mathf.Sqrt(2f * riseHeight / gAbs);
            float timeDown = Mathf.Sqrt(2f * fallHeight / gAbs);
            float totalTime = timeUp + timeDown;

            Vector3 displacementXZ = new Vector3(endPos.x - startPos.x, 0f, endPos.z - startPos.z);
            Vector3 velocityXZ = displacementXZ / totalTime;
            float velocityY = Mathf.Sqrt(2f * gAbs * riseHeight);

            return new Vector3(velocityXZ.x, velocityY, velocityXZ.z);
        }

        private void RegisterActiveObject(ThrowableObject obj)
        {
            // Nettoie les références nulles avant d'ajouter
            for (int i = activeObjects.Count - 1; i >= 0; i--)
            {
                if (activeObjects[i] == null)
                {
                    activeObjects.RemoveAt(i);
                }
            }

            activeObjects.Add(obj);
        }

        private void OnDrawGizmosSelected()
        {
            GetTargetZoneParams(out Transform zoneTransform, out Vector3 localCenter, out Vector3 size);
            Vector3 targetCenter = zoneTransform != null
                ? zoneTransform.TransformPoint(localCenter)
                : transform.position + transform.forward * 1.2f;

            Gizmos.color = new Color(0.2f, 0.9f, 0.4f, 0.8f);
            Matrix4x4 oldMatrix = Gizmos.matrix;
            if (zoneTransform != null)
            {
                Gizmos.matrix = Matrix4x4.TRS(zoneTransform.position, zoneTransform.rotation, zoneTransform.lossyScale);
                Gizmos.DrawWireCube(localCenter, size);
            }
            else
            {
                Gizmos.DrawWireCube(targetCenter, size);
            }
            Gizmos.matrix = oldMatrix;

            // Récupère les points de spawn manuels ou ceux de spawnPointsParent pour la prévisualisation éditeur
            Transform[] previewPoints = spawnPoints;
            if ((previewPoints == null || previewPoints.Length == 0) && spawnPointsParent != null)
            {
                previewPoints = new Transform[spawnPointsParent.childCount];
                for (int i = 0; i < spawnPointsParent.childCount; i++)
                {
                    previewPoints[i] = spawnPointsParent.GetChild(i);
                }
            }

            if (previewPoints == null) return;

            float gAbs = Mathf.Max(0.01f, Mathf.Abs(Physics.gravity.y));
            float avgMargin = (minArcHeightAboveHighest + maxArcHeightAboveHighest) * 0.5f;

            foreach (Transform sp in previewPoints)
            {
                if (sp == null) continue;

                Gizmos.color = Color.yellow;
                Gizmos.DrawSphere(sp.position, 0.22f);

                float peakY = Mathf.Max(sp.position.y, targetCenter.y) + avgMargin;
                float rise = Mathf.Max(0.1f, peakY - sp.position.y);
                float fall = Mathf.Max(0.1f, peakY - targetCenter.y);
                float totalTime = Mathf.Sqrt(2f * rise / gAbs) + Mathf.Sqrt(2f * fall / gAbs);

                Vector3 velXZ = new Vector3(targetCenter.x - sp.position.x, 0f, targetCenter.z - sp.position.z) / totalTime;
                Vector3 v0 = new Vector3(velXZ.x, Mathf.Sqrt(2f * gAbs * rise), velXZ.z);

                Gizmos.color = new Color(1f, 0.6f, 0.1f, 0.6f);
                Vector3 prev = sp.position;
                const int steps = 18;
                for (int s = 1; s <= steps; s++)
                {
                    float t = totalTime * (s / (float)steps);
                    Vector3 next = sp.position + v0 * t + 0.5f * Physics.gravity * (t * t);
                    Gizmos.DrawLine(prev, next);
                    prev = next;
                }
            }
        }
    }
}
