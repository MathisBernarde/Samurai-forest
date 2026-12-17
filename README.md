# Samurai Forest — Jeu VR (Unity, Meta Quest 2/3)

Projet final du cours *Expériences immersives* (ESILV A3). Jeu VR : un ninja s'entraîne au
coucher du soleil dans un camp en forêt japonaise. Il tranche des **fruits** au katana,
**équipe des anneaux** en passant la lame dedans, et **contre des bombes** avec un bouclier.

- **Cible** : Meta Quest 2/3 standalone (build Android APK).
- **Rendu** : URP. **VR** : OpenXR + Meta Quest + XR Interaction Toolkit (XRI 3.x).
- **Démo** : enregistrée depuis le casque (pas de Unity Play).

## ⚠️ Version Unity (à aligner en équipe)

Ce projet est configuré pour **Unity 6.6** (`ProjectVersion.txt` = `6000.6.9f1`), la version
installée par l'équipe. C'est une version « Update » (Supported, prête pour la production) ;
ce n'est pas une LTS stricte (les LTS sont 6.0, 6.3, 6.7). Pour ce projet, l'important est que
**les 4 aient exactement la même version** via Unity Hub, sinon le projet partagé se casse.
*(À confirmer avec Léonard.)*

## Démarrage (dans l'ordre)

1. **Cloner + LFS** : `git lfs install` une fois par poste, puis cloner le dépôt.
2. **Ouvrir** le dossier du projet dans Unity Hub avec Unity 6 LTS. Laisser le *Package
   Manager* résoudre les paquets (URP, XR Interaction Toolkit, OpenXR, Input System).
3. **Menu `Samurai Forest > 1. Setup Project`** : crée les tags (`Fruit`, `Ring`, `Bomb`,
   `Blade`, `Shield`), les layers, et force la sérialisation texte + meta files visibles.
4. **Activer URP** *(une fois)* :
   - `Assets > Create > Rendering > URP Asset (with Universal Renderer)`, le ranger dans
     `Assets/_Project/Rendering`.
   - `Edit > Project Settings > Graphics` : glisser l'URP Asset dans *Default Render Pipeline*.
   - (Qualité) `Edit > Project Settings > Quality` : assigner le même URP Asset aux niveaux utilisés.
5. **Activer la VR Quest** *(une fois)* :
   - `Edit > Project Settings > XR Plug-in Management` : onglet **Android**, cocher **OpenXR**.
   - Dans **OpenXR**, ajouter le **Meta Quest** interaction profile et activer la feature *Meta Quest Support*.
   - `File > Build Settings` : plateforme **Android**, `Switch Platform`.
6. **Menu `Samurai Forest > 2. Build Blockout Scene`** : génère le terrain dans
   `Assets/_Project/Scenes/Main.unity`.
7. **Importer les assets** (voir `Assets/_Project/Documentation/Liste_des_Assets.md`) depuis vos
   comptes (Unity Asset Store, Sketchfab, itch.io, Freesound). Nommez les prefabs avec les
   mots-clés indiqués : le générateur de terrain les utilisera automatiquement au prochain run.

## Ce que contient le terrain généré

- Sol, couronne d'arbres (avec une **trouée frontale** pour voir le ciel et les objets arriver),
  souches, 2 tentes, feu de camp avec *Point Light*.
- **6 points de spawn** (`SpawnPoints/SpawnPoint_01..06`) sur l'arc frontal, à utiliser par le Spawner.
- **TargetZone** (trigger) : volume à portée des mains, repère pour la trajectoire des objets.
- **PLAYER_ROOT (0,0,0)** : position du joueur (statique, debout).
- Éclairage **coucher de soleil doré** + brouillard (fog), réglés pour la perf Quest.

Le script utilise les **vrais assets** s'ils sont importés (recherche par mot-clé), sinon des
**volumes repères** à remplacer. Une fois satisfait, glisse l'objet `Environment` dans
`Assets/_Project/Prefabs` pour en faire un prefab livrable.

## Répartition de l'équipe

| Membre | Rôle |
| :----- | :--- |
| Mathis | Monde + histoire (cette scène, la DA, les instructions) |
| JM | Tout le code C# (spawner, slicing, anneau, bouclier, score, UI) |
| Julien | Assets 3D, VFX et sons (voir Documentation) |
| Léonard | Intégration : setup du projet, assemblage, build Quest, démo |

## Conventions

- Arborescence : `Assets/_Project/{Scenes, Scripts, Prefabs, Materials, Models, Textures, Audio, VFX, UI}`.
- Tags : `Fruit`, `Ring`, `Bomb`, `Blade`, `Shield`.
- Prefabs : `Fruit_<Nom>` + `Fruit_<Nom>_Cut`, `Ring_Bonus`, `Bomb_Standard`, `Dynamite_Standard`, `Katana`, `Shield`.
- Git : LFS pour les binaires, sérialisation **Force Text** + **Visible Meta Files** (déjà réglés par le Setup).
  `pull` avant de travailler, prévenir avant de toucher `Main.unity`.
