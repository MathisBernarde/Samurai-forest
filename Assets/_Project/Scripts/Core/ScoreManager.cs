using System;
using UnityEngine;
using UnityEngine.Events;

namespace SamuraiForest
{
    /// <summary>
    /// Gère le score, le meilleur score, les statistiques de partie et le bonus temporaire d'anneau (multiplicateur).
    /// Expose des UnityEvents pour brancher VFX/SFX dans l'Inspector ainsi que des événements C# pour l'UI et le katana.
    /// </summary>
    public class ScoreManager : MonoBehaviour
    {
        public static ScoreManager Instance { get; private set; }

        [Header("Règles de score")]
        [Tooltip("Autoriser le score à descendre en dessous de 0 lors des pénalités.")]
        [SerializeField] private bool allowNegativeScore = false;

        [Tooltip("Si coché, équiper un nouvel anneau pendant un bonus additionne/cumule le multiplicateur (jusqu'à maxMultiplier). Sinon, rafraîchit simplement la durée.")]
        [SerializeField] private bool stackRingMultiplier = false;

        [Tooltip("Multiplicateur maximal atteignable si le cumul est activé.")]
        [SerializeField, Min(1)] private int maxMultiplier = 4;

        [Tooltip("Clé PlayerPrefs utilisée pour sauvegarder le meilleur score sur le casque.")]
        [SerializeField] private string highScorePrefsKey = "SamuraiForest_HighScore";

        [Header("Événements Inspector (VFX / Audio)")]
        [Tooltip("Déclenché à chaque changement de score (passe le nouveau score).")]
        public UnityEvent<int> onScoreChanged;

        [Tooltip("Déclenché lorsqu'un bonus d'anneau est activé (passe le multiplicateur actif).")]
        public UnityEvent<int> onBonusActivated;

        [Tooltip("Déclenché lorsque le bonus d'anneau expire et revient à x1.")]
        public UnityEvent onBonusExpired;

        // Événements C# pour la communication interne sans couplage fort
        public event Action<int, int> OnScoreUpdated; // (scoreActuel, multiplicateur)
        public event Action<int, float, float> OnBonusUpdated; // (multiplicateur, tempsRestant, dureeTotale)
        public event Action OnBonusEnded;
        public event Action<int> OnBonusActivatedEvent;
        public event Action OnBombBlockedEvent;
        public event Action OnBombHitEvent;

        public int CurrentScore { get; private set; }
        public int HighScore { get; private set; }
        public int CurrentMultiplier { get; private set; } = 1;
        public float BonusRemainingTime { get; private set; }
        public float BonusTotalDuration { get; private set; }
        public bool IsBonusActive => CurrentMultiplier > 1 && BonusRemainingTime > 0f;

        // Statistiques de fin de partie
        public int FruitsSlicedCount { get; private set; }
        public int RingsEquippedCount { get; private set; }
        public int BombsBlockedCount { get; private set; }
        public int BombsHitCount { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("[ScoreManager] Doublon détecté, destruction de l'instance excédentaire.", this);
                Destroy(gameObject);
                return;
            }

            Instance = this;
            HighScore = PlayerPrefs.GetInt(highScorePrefsKey, 0);
        }

        private void Update()
        {
            if (!IsBonusActive) return;

            BonusRemainingTime -= Time.deltaTime;
            if (BonusRemainingTime <= 0f)
            {
                ExpireBonus();
            }
            else
            {
                OnBonusUpdated?.Invoke(CurrentMultiplier, BonusRemainingTime, BonusTotalDuration);
            }
        }

        /// <summary>
        /// Réinitialise le score, le multiplicateur et les statistiques au début d'une nouvelle partie.
        /// </summary>
        public void ResetScore()
        {
            CurrentScore = 0;
            CurrentMultiplier = 1;
            BonusRemainingTime = 0f;
            BonusTotalDuration = 0f;

            FruitsSlicedCount = 0;
            RingsEquippedCount = 0;
            BombsBlockedCount = 0;
            BombsHitCount = 0;

            NotifyScoreChanged();
            OnBonusEnded?.Invoke();
        }

        /// <summary>
        /// Ajoute des points de base en appliquant le multiplicateur actif.
        /// Retourne le montant final ajouté.
        /// </summary>
        public int AddPoints(int basePoints)
        {
            if (basePoints <= 0) return 0;

            int finalPoints = basePoints * CurrentMultiplier;
            CurrentScore += finalPoints;
            CheckHighScore();
            NotifyScoreChanged();
            return finalPoints;
        }

        /// <summary>
        /// Retire des points (pénalité), sans passer sous 0 sauf si allowNegativeScore est activé.
        /// </summary>
        public void RemovePoints(int penalty)
        {
            if (penalty <= 0) return;

            CurrentScore -= penalty;
            if (!allowNegativeScore && CurrentScore < 0)
            {
                CurrentScore = 0;
            }

            NotifyScoreChanged();
        }

        /// <summary>
        /// Enregistre un fruit tranché et crédite les points avec multiplicateur.
        /// </summary>
        public int RegisterFruitSliced(int basePoints)
        {
            FruitsSlicedCount++;
            return AddPoints(basePoints);
        }

        /// <summary>
        /// Enregistre un contre de bombe au bouclier et crédite un éventuel petit bonus.
        /// </summary>
        public int RegisterBombBlocked(int bonusPoints)
        {
            BombsBlockedCount++;
            OnBombBlockedEvent?.Invoke();
            return bonusPoints > 0 ? AddPoints(bonusPoints) : 0;
        }

        /// <summary>
        /// Incrémente le compteur de bombes touchées au katana.
        /// </summary>
        public void RegisterBombHit()
        {
            BombsHitCount++;
            OnBombHitEvent?.Invoke();
        }

        /// <summary>
        /// Active ou prolonge le bonus de multiplicateur suite à l'équipement d'un anneau sur la lame.
        /// </summary>
        public void ActivateMultiplierBonus(int multiplier, float duration)
        {
            if (multiplier < 2) multiplier = 2;
            if (duration <= 0f) return;

            RingsEquippedCount++;

            if (stackRingMultiplier && IsBonusActive)
            {
                CurrentMultiplier = Mathf.Min(CurrentMultiplier + (multiplier - 1), maxMultiplier);
            }
            else
            {
                CurrentMultiplier = Mathf.Min(multiplier, maxMultiplier);
            }

            BonusTotalDuration = duration;
            BonusRemainingTime = duration;

            onBonusActivated?.Invoke(CurrentMultiplier);
            OnBonusActivatedEvent?.Invoke(CurrentMultiplier);
            OnBonusUpdated?.Invoke(CurrentMultiplier, BonusRemainingTime, BonusTotalDuration);
            NotifyScoreChanged();
        }

        /// <summary>
        /// Sauvegarde immédiatement le meilleur score si battu.
        /// </summary>
        public void SaveHighScore()
        {
            CheckHighScore();
            PlayerPrefs.Save();
        }

        private void ExpireBonus()
        {
            CurrentMultiplier = 1;
            BonusRemainingTime = 0f;
            BonusTotalDuration = 0f;

            onBonusExpired?.Invoke();
            OnBonusEnded?.Invoke();
            NotifyScoreChanged();
        }

        private void CheckHighScore()
        {
            if (CurrentScore > HighScore)
            {
                HighScore = CurrentScore;
                PlayerPrefs.SetInt(highScorePrefsKey, HighScore);
            }
        }

        private void NotifyScoreChanged()
        {
            onScoreChanged?.Invoke(CurrentScore);
            OnScoreUpdated?.Invoke(CurrentScore, CurrentMultiplier);
        }
    }
}
