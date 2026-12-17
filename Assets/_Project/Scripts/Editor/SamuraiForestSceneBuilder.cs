// SamuraiForestSceneBuilder.cs
// Script Editor : genere le TERRAIN (scene de blockout) du projet Samurai Forest.
// Menu : Samurai Forest > 2. Build Blockout Scene
//
// Ce script :
//  - cree/remplace Assets/_Project/Scenes/Main.unity ;
//  - pose le sol, la couronne d'arbres (avec une trouee frontale), les souches,
//    les tentes, le feu de camp (avec Point Light), les 6 points de spawn,
//    la zone cible et l'eclairage "coucher de soleil dore" + brouillard ;
//  - utilise les VRAIS assets s'ils sont deja importes (recherche par mot-cle),
//    sinon des volumes primitifs comme reperes (a remplacer plus tard).
//
// Aucune dependance a URP/XR -> compile toujours. Relancable sans risque
// (il repart d'une scene vierge a chaque fois).

using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SamuraiForest.EditorTools
{
    public static class SamuraiForestSceneBuilder
    {
        const string ScenePath = "Assets/_Project/Scenes/Main.unity";

        // --- Parametres de layout (metres), cf. plan de scene ---
        const float ClearingRadius = 4f;     // disque degage autour du joueur
        const float TreeRingRadius = 7f;      // couronne d'arbres
        const float FrontGapHalfAngle = 60f;  // trouee frontale : -60..+60 degres (face au couchant)
        const float SpawnHeight = 3f;

        [MenuItem("Samurai Forest/2. Build Blockout Scene", priority = 2)]
        public static void BuildScene()
        {
            if (!EditorUtility.DisplayDialog(
                "Samurai Forest - Build Blockout",
                "Cela cree (ou remplace) Assets/_Project/Scenes/Main.unity avec le terrain de blockout.\n\n" +
                "Les assets reels importes seront utilises automatiquement ; sinon des volumes reperes sont poses.\n\nContinuer ?",
                "Construire", "Annuler"))
                return;

            // Scene vierge avec Main Camera + Directional Light par defaut.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            var root = new GameObject("Environment");

            BuildGround(root.transform);
            BuildTreeRing(root.transform);
            BuildStumps(root.transform);
            BuildTents(root.transform);
            BuildCampfire(root.transform);
            BuildDecor(root.transform);
            BuildSpawnPoints(root.transform);
            BuildTargetZone(root.transform);
            BuildPlayerMarker();
            SetupSunsetLighting();

            // Sauvegarde.
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();

            Selection.activeObject = root;
            Debug.Log("[SamuraiForest] Terrain genere -> " + ScenePath +
                      ". Remplace les volumes reperes par les vrais prefabs, puis fais de 'Environment' un prefab " +
                      "dans Assets/_Project/Prefabs pour le livrer a Leonard.");
        }

        // ---------------------------------------------------------------------
        // Elements
        // ---------------------------------------------------------------------

        static void BuildGround(Transform parent)
        {
            var found = TryInstantiate(new[] { "ground", "terrain", "grass", "forest_floor" }, "Ground", parent);
            if (found == null)
            {
                var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
                ground.name = "Ground";
                ground.transform.SetParent(parent);
                ground.transform.localScale = new Vector3(2.5f, 1f, 2.5f); // 25 m
                ApplyColor(ground, new Color(0.22f, 0.26f, 0.18f));        // vert for\u00eat desature
            }
        }

        static void BuildTreeRing(Transform parent)
        {
            var group = new GameObject("Trees").transform;
            group.SetParent(parent);

            int i = 0;
            for (float a = FrontGapHalfAngle; a <= 360f - FrontGapHalfAngle; a += 18f)
            {
                float rad = a * Mathf.Deg2Rad;
                var pos = new Vector3(Mathf.Sin(rad) * TreeRingRadius, 0f, Mathf.Cos(rad) * TreeRingRadius);
                // Un erable rouge de temps en temps pour l'accent couleur.
                bool maple = (i % 4 == 0);
                var keywords = maple
                    ? new[] { "maple", "sakura", "autumn", "cedar", "fir", "pine", "tree" }
                    : new[] { "cedar", "fir", "pine", "conifer", "spruce", "tree" };

                var go = TryInstantiate(keywords, "Tree_" + (i + 1).ToString("00"), group);
                if (go == null)
                {
                    go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    go.name = "Tree_" + (i + 1).ToString("00");
                    go.transform.SetParent(group);
                    go.transform.localScale = new Vector3(0.6f, 3f, 0.6f);
                    go.transform.position = pos + Vector3.up * 3f;
                    ApplyColor(go, maple ? new Color(0.45f, 0.18f, 0.12f) : new Color(0.15f, 0.20f, 0.14f));
                    continue;
                }
                go.transform.position = pos;
                go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            }
        }

        static void BuildStumps(Transform parent)
        {
            var group = new GameObject("Stumps").transform;
            group.SetParent(parent);
            Vector3[] pos =
            {
                new Vector3(-2.2f, 0f, 2.4f),
                new Vector3(2.6f, 0f, 2.0f),
                new Vector3(-3.0f, 0f, -1.2f),
                new Vector3(1.4f, 0f, 3.2f),
            };
            for (int i = 0; i < pos.Length; i++)
            {
                var go = TryInstantiate(new[] { "stump", "log", "trunk" }, "Stump_" + (i + 1).ToString("00"), group);
                if (go == null)
                {
                    go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    go.name = "Stump_" + (i + 1).ToString("00");
                    go.transform.SetParent(group);
                    go.transform.localScale = new Vector3(0.7f, 0.4f, 0.7f);
                    ApplyColor(go, new Color(0.35f, 0.25f, 0.16f));
                    go.transform.position = pos[i] + Vector3.up * 0.2f;
                    continue;
                }
                go.transform.position = pos[i];
            }
        }

        static void BuildTents(Transform parent)
        {
            var group = new GameObject("Tents").transform;
            group.SetParent(parent);
            Vector3[] pos = { new Vector3(-3f, 0f, 0.5f), new Vector3(2f, 0f, -2.5f) };
            for (int i = 0; i < pos.Length; i++)
            {
                var go = TryInstantiate(new[] { "tent", "camp" }, "Tent_" + (i + 1).ToString("00"), group);
                if (go == null)
                {
                    go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    go.name = "Tent_" + (i + 1).ToString("00");
                    go.transform.SetParent(group);
                    go.transform.localScale = new Vector3(2f, 1.5f, 2f);
                    ApplyColor(go, new Color(0.30f, 0.26f, 0.20f));
                    go.transform.position = pos[i] + Vector3.up * 0.75f;
                    continue;
                }
                go.transform.position = pos[i];
            }
        }

        static void BuildCampfire(Transform parent)
        {
            var campfire = TryInstantiate(new[] { "campfire", "bonfire", "fire", "log" }, "Campfire", parent);
            Vector3 firePos = new Vector3(2.5f, 0f, 1f);
            if (campfire == null)
            {
                campfire = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                campfire.name = "Campfire";
                campfire.transform.SetParent(parent);
                campfire.transform.localScale = new Vector3(0.8f, 0.15f, 0.8f);
                ApplyColor(campfire, new Color(0.2f, 0.12f, 0.08f));
                campfire.transform.position = firePos + Vector3.up * 0.15f;
            }
            else
            {
                campfire.transform.position = firePos;
            }

            // Lumiere du feu (accent chaud).
            var lightGO = new GameObject("Campfire_Light");
            lightGO.transform.SetParent(campfire.transform);
            lightGO.transform.localPosition = Vector3.up * 0.5f;
            var light = lightGO.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.55f, 0.2f);
            light.range = 6f;
            light.intensity = 2.2f;
            light.shadows = LightShadows.Soft;
        }

        // Decor japonais : pose UNIQUEMENT si l'asset est trouve (pas de primitif de secours).
        static void BuildDecor(Transform parent)
        {
            var group = new GameObject("Decor").transform;
            group.SetParent(parent);

            // Torii dans la trouee frontale, face au joueur.
            var torii = TryInstantiate(new[] { "torii", "gate", "shrine" }, "Torii", group);
            if (torii != null) { torii.transform.position = new Vector3(0f, 0f, 6.5f); torii.transform.rotation = Quaternion.identity; }

            // Lanternes de part et d'autre.
            var lanternL = TryInstantiate(new[] { "lantern", "paperlantern", "stonelantern" }, "Lantern_L", group);
            if (lanternL != null) lanternL.transform.position = new Vector3(-1.6f, 0f, 3.5f);
            var lanternR = TryInstantiate(new[] { "lantern", "paperlantern", "stonelantern" }, "Lantern_R", group);
            if (lanternR != null) lanternR.transform.position = new Vector3(1.6f, 0f, 3.5f);

            // Statues gardiennes (kitsune / komainu / jizo).
            var statue = TryInstantiate(new[] { "kitsune", "komainu", "jizo", "fox", "statue" }, "Statue", group);
            if (statue != null) statue.transform.position = new Vector3(-3.5f, 0f, 2.5f);

            if (group.childCount == 0) Object.DestroyImmediate(group.gameObject);
        }

        static void BuildSpawnPoints(Transform parent)
        {
            var group = new GameObject("SpawnPoints").transform;
            group.SetParent(parent);
            // 6 points sur l'arc frontal (-60..+60 degres), rayon 9 m, hauteur 3 m.
            float[] angles = { -60f, -36f, -12f, 12f, 36f, 60f };
            for (int i = 0; i < angles.Length; i++)
            {
                float rad = angles[i] * Mathf.Deg2Rad;
                var pos = new Vector3(Mathf.Sin(rad) * 9f, SpawnHeight, Mathf.Cos(rad) * 9f);
                var go = new GameObject("SpawnPoint_" + (i + 1).ToString("00"));
                go.transform.SetParent(group);
                go.transform.position = pos;
                go.transform.LookAt(new Vector3(0f, 1.7f, 1.2f)); // oriente vers la zone cible
            }
        }

        static void BuildTargetZone(Transform parent)
        {
            var go = new GameObject("TargetZone");
            go.transform.SetParent(parent);
            go.transform.position = new Vector3(0f, 1.7f, 1.2f);
            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(2f, 1f, 1f);
        }

        static void BuildPlayerMarker()
        {
            var player = new GameObject("PLAYER_ROOT (0,0,0)");
            player.transform.position = Vector3.zero;

            // Place la Main Camera a hauteur des yeux pour la previsualisation editeur.
            var cam = Camera.main;
            if (cam != null)
            {
                cam.transform.position = new Vector3(0f, 1.6f, 0f);
                cam.transform.rotation = Quaternion.identity;
                cam.backgroundColor = new Color(0.98f, 0.66f, 0.42f);
            }
        }

        static void SetupSunsetLighting()
        {
            Light sun = null;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { sun = l; break; }

            if (sun == null)
            {
                var go = new GameObject("Directional Light");
                sun = go.AddComponent<Light>();
                sun.type = LightType.Directional;
            }

            sun.transform.rotation = Quaternion.Euler(12f, -30f, 0f); // soleil rasant, avant-gauche
            sun.color = new Color(1f, 0.70f, 0.42f);                  // orange chaud
            sun.intensity = 1.1f;
            sun.shadows = LightShadows.Soft;

            // Ambiance chaude + brouillard pour la profondeur et la perf Quest.
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.95f, 0.65f, 0.45f);
            RenderSettings.ambientEquatorColor = new Color(0.45f, 0.35f, 0.35f);
            RenderSettings.ambientGroundColor = new Color(0.15f, 0.13f, 0.12f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.95f, 0.55f, 0.35f);
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.025f;
        }

        // ---------------------------------------------------------------------
        // Helpers
        // ---------------------------------------------------------------------

        // Cherche un prefab/modele dont le nom contient un des mots-cles et l'instancie.
        // Renvoie null si rien n'est trouve.
        static GameObject TryInstantiate(string[] keywords, string newName, Transform parent)
        {
            foreach (var kw in keywords)
            {
                foreach (var guid in AssetDatabase.FindAssets("t:GameObject " + kw))
                {
                    var path = AssetDatabase.GUIDToAssetPath(guid);
                    // Ignore nos propres fichiers (dossier _Project) pour ne pas se reinstancier.
                    if (path.Contains("/_Project/Prefabs/Environment")) continue;
                    var fileName = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
                    if (!fileName.Contains(kw.ToLowerInvariant())) continue;

                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (prefab == null) continue;

                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                    if (inst == null) continue;
                    inst.name = newName;
                    inst.transform.SetParent(parent);
                    inst.transform.localPosition = Vector3.zero;
                    return inst;
                }
            }
            return null;
        }

        // Applique une couleur simple (compatible Built-in ET URP : on tente les deux shaders).
        static void ApplyColor(GameObject go, Color color)
        {
            var r = go.GetComponent<Renderer>();
            if (r == null) return;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var mat = new Material(shader);
            // URP utilise _BaseColor, Built-in utilise _Color.
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            r.sharedMaterial = mat;
        }
    }
}
