// SamuraiForestSetup.cs
// Script Editor : prepare le projet (tags, layers, reglages de serialisation).
// Aucune dependance a URP/XR -> compile toujours.
// Menu : Samurai Forest > 1. Setup Project (Tags, Layers, Serialisation)
//
// A lancer UNE FOIS apres l'ouverture du projet, avant de generer la scene.

using UnityEditor;
using UnityEngine;

namespace SamuraiForest.EditorTools
{
    public static class SamuraiForestSetup
    {
        // Tags utilises par le code (conventions de l'equipe).
        static readonly string[] RequiredTags = { "Fruit", "Ring", "Bomb", "Blade", "Shield" };

        // Layers dedies (optionnels mais pratiques pour la physique).
        static readonly string[] RequiredLayers = { "Sliceable", "Blockable", "Environment" };

        [MenuItem("Samurai Forest/1. Setup Project (Tags, Layers, Serialisation)", priority = 1)]
        public static void SetupProject()
        {
            int addedTags = 0, addedLayers = 0;

            foreach (var t in RequiredTags)
                if (AddTag(t)) addedTags++;

            foreach (var l in RequiredLayers)
                if (AddLayer(l)) addedLayers++;

            // Force la serialisation texte + meta files visibles (indispensable pour Git).
            EditorSettings.serializationMode = SerializationMode.ForceText;
            EditorSettings.externalVersionControl = "Visible Meta Files";

            AssetDatabase.SaveAssets();
            Debug.Log($"[SamuraiForest] Setup termine. Tags ajoutes : {addedTags}, Layers ajoutes : {addedLayers}. " +
                      "Serialisation = Force Text, Meta files = Visible. " +
                      "Pense a configurer URP et OpenXR (voir README), puis lance 'Samurai Forest > 2. Build Blockout Scene'.");
        }

        static bool AddTag(string tag)
        {
            var asset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (asset.Length == 0) return false;
            var so = new SerializedObject(asset[0]);
            var tags = so.FindProperty("tags");

            for (int i = 0; i < tags.arraySize; i++)
                if (tags.GetArrayElementAtIndex(i).stringValue == tag) return false; // deja present

            tags.InsertArrayElementAtIndex(tags.arraySize);
            tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = tag;
            so.ApplyModifiedProperties();
            return true;
        }

        static bool AddLayer(string layer)
        {
            var asset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (asset.Length == 0) return false;
            var so = new SerializedObject(asset[0]);
            var layers = so.FindProperty("layers");

            // Layers 0-7 sont reserves par Unity. On ecrit dans la premiere case libre a partir de 8.
            for (int i = 8; i < layers.arraySize; i++)
            {
                var el = layers.GetArrayElementAtIndex(i);
                if (el.stringValue == layer) return false;          // deja present
            }
            for (int i = 8; i < layers.arraySize; i++)
            {
                var el = layers.GetArrayElementAtIndex(i);
                if (string.IsNullOrEmpty(el.stringValue))
                {
                    el.stringValue = layer;
                    so.ApplyModifiedProperties();
                    return true;
                }
            }
            return false;
        }
    }
}
