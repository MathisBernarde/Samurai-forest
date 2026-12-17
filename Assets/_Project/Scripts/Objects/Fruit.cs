using UnityEngine;
using UnityEngine.Events;

namespace SamuraiForest
{
    /// <summary>
    /// Comportement d'un fruit lancé : doit être tranché au katana (tag Blade) pour rapporter des points.
    /// À attacher sur chaque prefab Fruit_<Nom> (avec tag = Fruit).
    /// </summary>
    [RequireComponent(typeof(FruitSlice))]
    public class Fruit : ThrowableObject
    {
        [Header("Récompense")]
        [Tooltip("Points de base gagnés en tranchant ce fruit (multipliés si un anneau est actif).")]
        [SerializeField, Min(1)] private int basePoints = 10;

        [Header("Événement Fruit")]
        [Tooltip("Déclenché quand ce fruit est tranché (passe les points finaux gagnés).")]
        public UnityEvent<int> onSliced;

        private FruitSlice fruitSlice;

        protected override void Awake()
        {
            base.Awake();
            fruitSlice = GetComponent<FruitSlice>();
        }

        public override bool OnBladeHit(BladeSlicer blade, Vector3 bladeVelocity, Vector3 hitPoint)
        {
            if (!TryConsumeInteraction()) return false;

            int earnedPoints = ScoreManager.Instance != null
                ? ScoreManager.Instance.RegisterFruitSliced(basePoints)
                : basePoints;

            onSliced?.Invoke(earnedPoints);

            Vector3 currentVel = rb != null ? rb.GetLinearVelocity() : Vector3.zero;
            Vector3 bladeAxis = blade != null ? blade.BladeAxisWorld : Vector3.up;
            fruitSlice.Slice(currentVel, bladeVelocity, bladeAxis);
            return true;
        }

        protected override void OnMissed()
        {
            GameManager.Instance?.NotifyFruitMissed();
        }
    }
}
