using UnityEngine;
using UnityEngine.XR;

namespace SamuraiForest
{
    /// <summary>
    /// Attache et positionne le Katana (main dominante) et le Bouclier (main faible) sur les contrôleurs du XR Origin (XRI 3.x),
    /// et fournit un envoi centralisé de vibrations haptiques sur Meta Quest 2/3.
    /// </summary>
    public class VRWeaponSetup : MonoBehaviour
    {
        [Header("Ancres des manettes (XR Origin / Camera Offset)")]
        [Tooltip("Transform du contrôleur droit (ex: XR Origin/Camera Offset/Right Controller).")]
        [SerializeField] private Transform rightHandAnchor;

        [Tooltip("Transform du contrôleur gauche (ex: XR Origin/Camera Offset/Left Controller).")]
        [SerializeField] private Transform leftHandAnchor;

        [Header("Armes du joueur")]
        [Tooltip("Racine du Katana (contenant la lame taggée Blade et BladeSlicer).")]
        [SerializeField] private Transform katanaRoot;

        [Tooltip("Racine du Bouclier (contenant le collider taggé Shield et ShieldBlock).")]
        [SerializeField] private Transform shieldRoot;

        [Header("Préférence de latéralité")]
        [Tooltip("Coché = droitier (Katana à droite, Bouclier à gauche). Décoché = gaucher.")]
        [SerializeField] private bool isRightHanded = true;

        [Header("Décalages locaux de prise en main")]
        [SerializeField] private Vector3 katanaPositionOffset = Vector3.zero;
        [SerializeField] private Vector3 katanaRotationOffset = new Vector3(45f, 0f, 0f);

        [SerializeField] private Vector3 shieldPositionOffset = Vector3.zero;
        [SerializeField] private Vector3 shieldRotationOffset = Vector3.zero;

        public bool IsRightHanded => isRightHanded;

        private void Start()
        {
            ApplyHandedness();
        }

        /// <summary>
        /// Repositionne le Katana sur la main dominante et le Bouclier sur la main faible.
        /// </summary>
        [ContextMenu("Appliquer la latéralité maintenant")]
        public void ApplyHandedness()
        {
            Transform dominantAnchor = isRightHanded ? rightHandAnchor : leftHandAnchor;
            Transform offHandAnchor = isRightHanded ? leftHandAnchor : rightHandAnchor;

            AttachToAnchor(katanaRoot, dominantAnchor, katanaPositionOffset, katanaRotationOffset);
            AttachToAnchor(shieldRoot, offHandAnchor, shieldPositionOffset, shieldRotationOffset);
        }

        /// <summary>
        /// Change dynamiquement de main dominante (ex: depuis un bouton d'options dans le menu).
        /// </summary>
        public void SetRightHanded(bool rightHanded)
        {
            isRightHanded = rightHanded;
            ApplyHandedness();
        }

        /// <summary>
        /// Inverse la main du katana et du bouclier.
        /// </summary>
        public void ToggleHandedness()
        {
            SetRightHanded(!isRightHanded);
        }

        /// <summary>
        /// Envoie une vibration haptique à la manette dominante (katana) ou faible (bouclier) via OpenXR / UnityEngine.XR.
        /// </summary>
        public void SendHapticImpulse(bool isDominantHand, float amplitude, float duration)
        {
            if (amplitude <= 0f || duration <= 0f) return;

            XRNode node = GetNodeForHand(isDominantHand);
            InputDevice device = InputDevices.GetDeviceAtXRNode(node);

            if (device.isValid && device.TryGetHapticCapabilities(out HapticCapabilities capabilities) && capabilities.supportsImpulse)
            {
                device.SendHapticImpulse(0, Mathf.Clamp01(amplitude), duration);
            }
        }

        private XRNode GetNodeForHand(bool isDominantHand)
        {
            if (isDominantHand)
            {
                return isRightHanded ? XRNode.RightHand : XRNode.LeftHand;
            }

            return isRightHanded ? XRNode.LeftHand : XRNode.RightHand;
        }

        private static void AttachToAnchor(Transform weapon, Transform anchor, Vector3 posOffset, Vector3 rotOffset)
        {
            if (weapon == null || anchor == null) return;

            weapon.SetParent(anchor, worldPositionStays: false);
            weapon.localPosition = posOffset;
            weapon.localRotation = Quaternion.Euler(rotOffset);
        }
    }
}
