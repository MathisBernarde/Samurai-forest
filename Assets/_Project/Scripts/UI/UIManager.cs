using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SamuraiForest
{
    /// <summary>
    /// Gère l'interface utilisateur en World-Space (adaptée VR) :
    /// - Panneau d'instructions initial
    /// - HUD en partie (score, vies, timer, barre de bonus x2)
    /// - Écran de fin de partie avec statistiques et boutons rejouer / latéralité.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        [Header("Panneaux World-Space")]
        [SerializeField] private GameObject instructionsPanel;
        [SerializeField] private GameObject hudPanel;
        [SerializeField] private GameObject gameOverPanel;

        [Header("HUD en partie")]
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text livesText;
        [SerializeField] private TMP_Text timerText;

        [Header("Affichage Bonus Anneau")]
        [SerializeField] private GameObject bonusIndicatorRoot;
        [SerializeField] private TMP_Text bonusText;
        [SerializeField] private Image bonusFillBar;

        [Header("Écran de fin de partie")]
        [SerializeField] private TMP_Text gameOverTitleText;
        [SerializeField] private TMP_Text finalScoreText;
        [SerializeField] private TMP_Text highScoreText;
        [SerializeField] private TMP_Text statsText;

        [Header("Instructions (texte Mathis)")]
        [Tooltip("Texte du panneau de départ (rempli automatiquement selon la main dominante si Auto Populate Instructions est coché).")]
        [SerializeField] private TMP_Text instructionsText;
        [SerializeField] private bool autoPopulateInstructions = true;

        [Header("Messages courts en jeu")]
        [Tooltip("Texte toast temporaire affiché lors des événements clés (anneau, bombe contrée/tranchée).")]
        [SerializeField] private TMP_Text feedbackMessageText;
        [SerializeField, Min(0.5f)] private float feedbackDisplayDuration = 2.0f;
        [SerializeField] private string ringEquippedFormat = "Bonus activé : score ×{0}";
        [SerializeField] private string bombHitMessage = "Attention — utilise le bouclier !";
        [SerializeField] private string bombBlockedMessage = "Garde parfaite";
        [SerializeField] private Color bonusFeedbackColor = new Color(1f, 0.84f, 0.25f);
        [SerializeField] private Color warningFeedbackColor = new Color(1f, 0.35f, 0.25f);
        [SerializeField] private Color blockFeedbackColor = new Color(0.4f, 0.9f, 1f);

        [Header("Option latéralité (optionnel)")]
        [SerializeField] private VRWeaponSetup weaponSetup;
        [SerializeField] private TMP_Text handednessButtonText;

        [Header("Textes personnalisables")]
        [SerializeField] private string victoryTitle = "Entraînement terminé !";
        [SerializeField] private string defeatTitle = "Défaite — Vies épuisées";

        private bool isSubscribed;
        private Coroutine feedbackCoroutine;

        private void OnEnable()
        {
            TrySubscribe();
        }

        private void Start()
        {
            TrySubscribe();
            RefreshAll();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void Update()
        {
            ScoreManager sm = ScoreManager.Instance;
            if (sm != null && sm.IsBonusActive)
            {
                UpdateBonusDisplay(sm.CurrentMultiplier, sm.BonusRemainingTime, sm.BonusTotalDuration);
            }
        }

        /// <summary>
        /// À brancher sur le bouton UI "Commencer" (World-Space Canvas avec TrackedDeviceGraphicRaycaster).
        /// </summary>
        public void OnStartButtonClicked()
        {
            GameManager.Instance?.StartGame();
        }

        /// <summary>
        /// À brancher sur le bouton UI "Rejouer".
        /// </summary>
        public void OnRestartButtonClicked()
        {
            GameManager.Instance?.RestartGame();
        }

        /// <summary>
        /// À brancher sur un bouton UI pour basculer entre droitier et gaucher.
        /// </summary>
        public void OnToggleHandednessClicked()
        {
            if (weaponSetup == null)
            {
                weaponSetup = FindFirstObjectByType<VRWeaponSetup>();
            }

            if (weaponSetup != null)
            {
                weaponSetup.ToggleHandedness();
                RefreshHandednessLabel();
                RefreshInstructionsText();
            }
        }

        private void TrySubscribe()
        {
            if (isSubscribed) return;
            if (GameManager.Instance == null || ScoreManager.Instance == null) return;

            GameManager.Instance.OnStateChanged += HandleStateChanged;
            GameManager.Instance.OnLivesUpdated += HandleLivesUpdated;
            GameManager.Instance.OnTimerUpdated += HandleTimerUpdated;
            GameManager.Instance.OnGameEnded += HandleGameEnded;

            ScoreManager.Instance.OnScoreUpdated += HandleScoreUpdated;
            ScoreManager.Instance.OnBonusUpdated += UpdateBonusDisplay;
            ScoreManager.Instance.OnBonusEnded += HandleBonusEnded;
            ScoreManager.Instance.OnBonusActivatedEvent += HandleBonusActivatedFeedback;
            ScoreManager.Instance.OnBombBlockedEvent += HandleBombBlockedFeedback;
            ScoreManager.Instance.OnBombHitEvent += HandleBombHitFeedback;

            isSubscribed = true;
        }

        private void Unsubscribe()
        {
            if (!isSubscribed) return;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged -= HandleStateChanged;
                GameManager.Instance.OnLivesUpdated -= HandleLivesUpdated;
                GameManager.Instance.OnTimerUpdated -= HandleTimerUpdated;
                GameManager.Instance.OnGameEnded -= HandleGameEnded;
            }

            if (ScoreManager.Instance != null)
            {
                ScoreManager.Instance.OnScoreUpdated -= HandleScoreUpdated;
                ScoreManager.Instance.OnBonusUpdated -= UpdateBonusDisplay;
                ScoreManager.Instance.OnBonusEnded -= HandleBonusEnded;
                ScoreManager.Instance.OnBonusActivatedEvent -= HandleBonusActivatedFeedback;
                ScoreManager.Instance.OnBombBlockedEvent -= HandleBombBlockedFeedback;
                ScoreManager.Instance.OnBombHitEvent -= HandleBombHitFeedback;
            }

            isSubscribed = false;
        }

        private void RefreshAll()
        {
            if (weaponSetup == null)
            {
                weaponSetup = FindFirstObjectByType<VRWeaponSetup>();
            }

            if (GameManager.Instance != null)
            {
                HandleStateChanged(GameManager.Instance.CurrentState);
                HandleLivesUpdated(GameManager.Instance.CurrentLives, GameManager.Instance.MaxLives);
                HandleTimerUpdated(GameManager.Instance.RemainingTime);
            }

            if (ScoreManager.Instance != null)
            {
                HandleScoreUpdated(ScoreManager.Instance.CurrentScore, ScoreManager.Instance.CurrentMultiplier);
                if (!ScoreManager.Instance.IsBonusActive)
                {
                    HandleBonusEnded();
                }
            }

            RefreshHandednessLabel();
            RefreshInstructionsText();
        }

        private void HandleStateChanged(GameState state)
        {
            if (instructionsPanel != null) instructionsPanel.SetActive(state == GameState.WaitingToStart);
            if (hudPanel != null) hudPanel.SetActive(state == GameState.Playing);
            if (gameOverPanel != null) gameOverPanel.SetActive(state == GameState.GameOver);

            if (state != GameState.Playing)
            {
                HandleBonusEnded();
                HideFeedbackMessage();
            }
        }

        private void HandleScoreUpdated(int score, int multiplier)
        {
            if (scoreText != null)
            {
                scoreText.text = multiplier > 1
                    ? $"Score : {score} (x{multiplier})"
                    : $"Score : {score}";
            }
        }

        private void HandleLivesUpdated(int currentLives, int maxLives)
        {
            if (livesText != null)
            {
                livesText.text = $"Vies : {currentLives} / {maxLives}";
            }
        }

        private void HandleTimerUpdated(float remainingSeconds)
        {
            if (timerText == null) return;

            int totalSeconds = Mathf.CeilToInt(Mathf.Max(0f, remainingSeconds));
            int minutes = totalSeconds / 60;
            int seconds = totalSeconds % 60;
            timerText.text = $"{minutes:00}:{seconds:00}";
        }

        private void UpdateBonusDisplay(int multiplier, float remaining, float total)
        {
            if (bonusIndicatorRoot != null && !bonusIndicatorRoot.activeSelf)
            {
                bonusIndicatorRoot.SetActive(true);
            }

            if (bonusText != null)
            {
                bonusText.text = $"BONUS x{multiplier} ({Mathf.CeilToInt(remaining)}s)";
            }

            if (bonusFillBar != null && total > 0f)
            {
                bonusFillBar.fillAmount = Mathf.Clamp01(remaining / total);
            }
        }

        private void HandleBonusEnded()
        {
            if (bonusIndicatorRoot != null) bonusIndicatorRoot.SetActive(false);
            if (bonusFillBar != null) bonusFillBar.fillAmount = 0f;
        }

        private void HandleGameEnded(bool victory)
        {
            if (gameOverTitleText != null)
            {
                gameOverTitleText.text = victory ? victoryTitle : defeatTitle;
            }

            ScoreManager sm = ScoreManager.Instance;
            if (sm == null) return;

            if (finalScoreText != null)
            {
                finalScoreText.text = $"Entraînement terminé — Score : {sm.CurrentScore}";
            }

            if (highScoreText != null)
            {
                highScoreText.text = $"Meilleur score : {sm.HighScore}";
            }

            if (statsText != null)
            {
                statsText.text =
                    $"Fruits tranchés : {sm.FruitsSlicedCount}\n" +
                    $"Anneaux équipés : {sm.RingsEquippedCount}\n" +
                    $"Bombes contrées : {sm.BombsBlockedCount}";
            }
        }

        private void RefreshHandednessLabel()
        {
            if (handednessButtonText == null || weaponSetup == null) return;
            handednessButtonText.text = weaponSetup.IsRightHanded ? "Main : Droitier" : "Main : Gaucher";
        }

        private void RefreshInstructionsText()
        {
            if (!autoPopulateInstructions || instructionsText == null) return;

            bool rightHanded = weaponSetup == null || weaponSetup.IsRightHanded;
            string katanaHand = rightHanded ? "main droite" : "main gauche";
            string shieldHand = rightHanded ? "main gauche" : "main droite";

            instructionsText.text =
                "SAMURAI FOREST\n" +
                "L'entraînement du ninja\n\n" +
                $"• Tranche les FRUITS avec ton katana ({katanaHand}).\n" +
                "• NE TRANCHE PAS les ANNEAUX : passe ta lame à travers pour les équiper et gagner un bonus.\n" +
                $"• NE TRANCHE PAS les BOMBES : lève ton BOUCLIER ({shieldHand}) pour les bloquer.\n\n" +
                "Suis les traces de vent pour anticiper les trajectoires.\n" +
                "Tranche le premier fruit pour commencer.";
        }

        private void HandleBonusActivatedFeedback(int multiplier)
        {
            ShowFeedbackMessage(string.Format(ringEquippedFormat, multiplier), bonusFeedbackColor);
        }

        private void HandleBombBlockedFeedback()
        {
            ShowFeedbackMessage(bombBlockedMessage, blockFeedbackColor);
        }

        private void HandleBombHitFeedback()
        {
            ShowFeedbackMessage(bombHitMessage, warningFeedbackColor);
        }

        private void ShowFeedbackMessage(string message, Color color)
        {
            if (feedbackMessageText == null || string.IsNullOrEmpty(message)) return;

            if (feedbackCoroutine != null)
            {
                StopCoroutine(feedbackCoroutine);
            }

            feedbackMessageText.text = message;
            feedbackMessageText.color = color;
            feedbackMessageText.gameObject.SetActive(true);

            if (gameObject.activeInHierarchy)
            {
                feedbackCoroutine = StartCoroutine(HideFeedbackAfterDelay());
            }
        }

        private void HideFeedbackMessage()
        {
            if (feedbackCoroutine != null)
            {
                StopCoroutine(feedbackCoroutine);
                feedbackCoroutine = null;
            }

            if (feedbackMessageText != null)
            {
                feedbackMessageText.gameObject.SetActive(false);
            }
        }

        private IEnumerator HideFeedbackAfterDelay()
        {
            yield return new WaitForSeconds(feedbackDisplayDuration);
            HideFeedbackMessage();
        }
    }
}
