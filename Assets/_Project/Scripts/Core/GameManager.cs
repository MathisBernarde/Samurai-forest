using System;
using UnityEngine;
using UnityEngine.Events;

namespace SamuraiForest
{
    /// <summary>
    /// Contrôleur central de la partie : états (attente, en cours, fin), timer, vies et coordination Spawner / ScoreManager.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Références principales")]
        [Tooltip("Référence vers le Spawner qui lance les objets depuis la forêt.")]
        [SerializeField] private Spawner spawner;

        [Tooltip("Référence vers le ScoreManager (résolue automatiquement via ScoreManager.Instance si laissée vide).")]
        [SerializeField] private ScoreManager scoreManager;

        [Header("Paramètres de partie")]
        [Tooltip("Durée totale d'une session en secondes (150s = 2m30, idéal pour la démo de 3-5 min).")]
        [SerializeField, Min(10f)] private float gameDuration = 150f;

        [Tooltip("Nombre de vies initiales du joueur.")]
        [SerializeField, Min(1)] private int maxLives = 3;

        [Tooltip("Si coché, laisser tomber un fruit sans le trancher retire 1 vie.")]
        [SerializeField] private bool loseLifeOnMissedFruit = false;

        [Tooltip("Si coché, laisser passer une bombe sans la contrer au bouclier retire 1 vie.")]
        [SerializeField] private bool loseLifeOnUnblockedBomb = false;

        [Tooltip("Démarrer immédiatement la partie au lancement de la scène (pratique pour tester rapidement, désactiver pour afficher les instructions).")]
        [SerializeField] private bool autoStartOnPlay = false;

        [Header("Événements Inspector (Audio / VFX / Scène)")]
        [Tooltip("Déclenché au début de la partie (jingle de début, ambiance, etc.).")]
        public UnityEvent onGameStarted;

        [Tooltip("Déclenché à la fin de la partie (victoire ou défaite).")]
        public UnityEvent onGameOver;

        [Tooltip("Déclenché uniquement si la partie se termine avec le timer écoulé et au moins 1 vie restante.")]
        public UnityEvent onVictory;

        [Tooltip("Déclenché uniquement si toutes les vies sont épuisées.")]
        public UnityEvent onDefeat;

        [Tooltip("Déclenché lorsque le joueur perd une vie (passe le nombre de vies restantes).")]
        public UnityEvent<int> onLifeLost;

        // Événements C# pour l'UI et la cible de démarrage
        public event Action<GameState> OnStateChanged;
        public event Action<int, int> OnLivesUpdated; // (viesActuelles, viesMax)
        public event Action<float> OnTimerUpdated;    // (tempsRestant)
        public event Action<bool> OnGameEnded;        // (estVictoire)

        public GameState CurrentState { get; private set; } = GameState.WaitingToStart;
        public float RemainingTime { get; private set; }
        public int CurrentLives { get; private set; }
        public int MaxLives => maxLives;
        public float ElapsedGameTime => CurrentState == GameState.Playing ? Mathf.Max(0f, gameDuration - RemainingTime) : 0f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("[GameManager] Doublon détecté, destruction de l'instance excédentaire.", this);
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void Start()
        {
            if (scoreManager == null)
            {
                scoreManager = ScoreManager.Instance;
            }

            if (spawner == null)
            {
                spawner = FindFirstObjectByType<Spawner>();
            }

            CurrentLives = maxLives;
            RemainingTime = gameDuration;
            SetState(GameState.WaitingToStart);

            OnLivesUpdated?.Invoke(CurrentLives, maxLives);
            OnTimerUpdated?.Invoke(RemainingTime);

            if (autoStartOnPlay)
            {
                StartGame();
            }
        }

        private void Update()
        {
            if (CurrentState != GameState.Playing) return;

            RemainingTime -= Time.deltaTime;
            if (RemainingTime <= 0f)
            {
                RemainingTime = 0f;
                OnTimerUpdated?.Invoke(RemainingTime);
                EndGame(victoryByTimer: true);
                return;
            }

            OnTimerUpdated?.Invoke(RemainingTime);
        }

        /// <summary>
        /// Lance une nouvelle partie depuis l'écran d'instructions ou de fin de partie.
        /// </summary>
        public void StartGame()
        {
            if (CurrentState == GameState.Playing) return;

            if (scoreManager == null) scoreManager = ScoreManager.Instance;

            CurrentLives = maxLives;
            RemainingTime = gameDuration;

            scoreManager?.ResetScore();
            spawner?.ClearAllActiveObjects();

            SetState(GameState.Playing);
            OnLivesUpdated?.Invoke(CurrentLives, maxLives);
            OnTimerUpdated?.Invoke(RemainingTime);

            spawner?.StartSpawning();
            onGameStarted?.Invoke();
        }

        /// <summary>
        /// Relance immédiatement une partie propre (raccourci pour les boutons UI).
        /// </summary>
        public void RestartGame()
        {
            if (CurrentState == GameState.Playing)
            {
                spawner?.StopSpawning();
                SetState(GameState.WaitingToStart);
            }

            StartGame();
        }

        /// <summary>
        /// Termine la partie en cours, stoppe le spawner et déclenche les événements de victoire ou défaite.
        /// </summary>
        public void EndGame(bool victoryByTimer)
        {
            if (CurrentState == GameState.GameOver) return;

            spawner?.StopSpawning();
            scoreManager?.SaveHighScore();

            SetState(GameState.GameOver);

            OnGameEnded?.Invoke(victoryByTimer);
            onGameOver?.Invoke();

            if (victoryByTimer)
            {
                onVictory?.Invoke();
            }
            else
            {
                onDefeat?.Invoke();
            }
        }

        /// <summary>
        /// Retire un nombre donné de vies et déclenche la défaite si 0 est atteint.
        /// </summary>
        public void LoseLife(int amount = 1)
        {
            if (CurrentState != GameState.Playing || amount <= 0) return;

            CurrentLives = Mathf.Max(0, CurrentLives - amount);
            onLifeLost?.Invoke(CurrentLives);
            OnLivesUpdated?.Invoke(CurrentLives, maxLives);

            if (CurrentLives <= 0)
            {
                EndGame(victoryByTimer: false);
            }
        }

        /// <summary>
        /// Appelé lorsqu'une bombe/dynamite est tranchée par erreur au katana.
        /// </summary>
        public void NotifyBombExploded(int lifePenalty, int scorePenalty)
        {
            if (CurrentState != GameState.Playing) return;

            if (scorePenalty > 0)
            {
                scoreManager?.RemovePoints(scorePenalty);
            }

            if (lifePenalty > 0)
            {
                LoseLife(lifePenalty);
            }
        }

        /// <summary>
        /// Appelé lorsqu'un fruit sort de la zone sans avoir été tranché.
        /// </summary>
        public void NotifyFruitMissed()
        {
            if (CurrentState != GameState.Playing) return;

            if (loseLifeOnMissedFruit)
            {
                LoseLife(1);
            }
        }

        /// <summary>
        /// Appelé lorsqu'une bombe sort de la zone sans avoir été contrée ni tranchée.
        /// </summary>
        public void NotifyBombMissed()
        {
            if (CurrentState != GameState.Playing) return;

            if (loseLifeOnUnblockedBomb)
            {
                LoseLife(1);
            }
        }

        private void SetState(GameState newState)
        {
            CurrentState = newState;
            OnStateChanged?.Invoke(newState);
        }
    }
}
