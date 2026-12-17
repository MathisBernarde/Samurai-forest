# Samurai Forest — Guide d'intégration des scripts C# (JM)

Ce guide accompagne les **16 scripts C#** créés dans `Assets/_Project/Scripts/`.  
Il permet à **JM**, **Léonard** (intégration) et **Julien** (assets/prefabs) de brancher toute la logique de jeu sans ambiguïté, tout en respectant les conventions verrouillées pour Meta Quest 2/3 (URP, OpenXR, XRI 3.x).

---

## 1. Architecture des scripts (`Assets/_Project/Scripts/`)

| Dossier | Script | Rôle principal |
| :--- | :--- | :--- |
| `Core/` | `ProjectConstants.cs` | Constantes exactes `GameTags` (`Fruit`, `Ring`, `Bomb`, `Blade`, `Shield`) et `enum GameState` |
| `Core/` | `PhysicsCompat.cs` | Compatibilité `linearVelocity` (Unity 6) / `velocity` (Unity 2022) + helper de tag sur Collider/Rigidbody |
| `Core/` | `ScoreManager.cs` | Score, meilleur score (`PlayerPrefs`), multiplicateur temporaire d'anneau, statistiques, UnityEvents |
| `Core/` | `GameManager.cs` | Boucle de partie (`WaitingToStart`, `Playing`, `GameOver`), timer, vies, pénalités |
| `Spawning/` | `Spawner.cs` | Calcul de trajectoire parabolique exacte, difficulté progressive, tirage pondéré, Gizmos |
| `Objects/` | `ThrowableObject.cs` | Classe de base abstraite des projectiles (physique, durée de vie, traînée de vent, anti-double hit) |
| `Objects/` | `FruitSlice.cs` | Swap `Fruit_<Nom>` → `Fruit_<Nom>_Cut` (2 moitiés), impulsions opposées, VFX/SFX |
| `Objects/` | `Fruit.cs` | Hérite de `ThrowableObject`, attribue les points et appelle `FruitSlice` |
| `Objects/` | `RingEquip.cs` | Vérifie le passage/alignement de la lame dans l'anneau, active le bonus x2 + VFX doré |
| `Objects/` | `Ring.cs` | Hérite de `ThrowableObject`, appelle `RingEquip` au passage du katana |
| `Objects/` | `Bomb.cs` | Hérite de `ThrowableObject` (`Bomb_Standard` & `Dynamite_Standard`) : explose au katana, contrée au bouclier |
| `Weapons/` | `BladeSlicer.cs` | Vitesse lissée de la lame VR, seuil de coupe, dispatch par Tag, traînée dorée & haptique |
| `Weapons/` | `ShieldBlock.cs` | Contre des bombes (Trigger ou Collision), direction de renvoi & haptique |
| `Weapons/` | `VRWeaponSetup.cs` | Attache Katana (main dominante) & Bouclier (main faible) sur `XR Origin`, toggle droitier/gaucher |
| `UI/` | `UIManager.cs` | Canvas World-Space : instructions, HUD (score/vies/timer/barre bonus), écran de fin |
| `UI/` | `SliceableStartTarget.cs` | Cible tranchable en VR pour démarrer/rejouer d'un coup de katana |

---

## 2. Tags et Layers Unity à créer impérativement

Dans **Edit > Project Settings > Tags and Layers** :

### Tags exacts (sensibles à la casse)
1. `Fruit`
2. `Ring`
3. `Bomb`
4. `Blade`
5. `Shield`

### Layers recommandés (optimisation physique Quest)
Créez 3 layers dédiés (facultatif mais très recommandé pour éviter que les fruits/bombes se cognent entre eux en vol) :
- `PlayerWeapons` (Katana, Bouclier)
- `Projectiles` (Fruits, Anneaux, Bombes)
- `CutHalves` (les 2 moitiés des prefabs `_Cut`)

Dans **Edit > Project Settings > Physics > Layer Collision Matrix** :
- Décochez `Projectiles` × `Projectiles` (les objets lancés ne se gênent pas en vol).
- Décochez `CutHalves` × `Projectiles` et `CutHalves` × `PlayerWeapons`.

---

## 3. Configuration pas à pas dans Unity (Où attacher & quoi régler)

### A. Managers de scène (`Main.unity`)
Créez un GameObject vide `[Managers]` avec 3 enfants (ou sur le même objet) :

1. **`GameManager`** (`GameManager.cs`)
   - `Spawner` : glisser le GameObject `Spawner`.
   - `Score Manager` : glisser le GameObject `ScoreManager`.
   - `Game Duration` : `150` (2 min 30 s, adapté à une démo de 3 à 5 min).
   - `Max Lives` : `3`.
   - `Lose Life On Missed Fruit` : `false` (cocher si vous voulez punir les fruits ratés).
   - `Lose Life On Unblocked Bomb` : `false` (cocher si laisser passer une bombe coûte 1 vie).
   - `Auto Start On Play` : `false` (laisser `false` pour montrer les instructions au début ; `true` pour tester vite).
   - Events Inspector : brancher les sons jingle début/fin de Julien sur `onGameStarted`, `onVictory`, `onDefeat`.

2. **`ScoreManager`** (`ScoreManager.cs`)
   - `Allow Negative Score` : `false`.
   - `Stack Ring Multiplier` : `false` (ou `true` si vous voulez cumuler jusqu'à `Max Multiplier = 4`).
   - Events Inspector : `onScoreChanged`, `onBonusActivated`, `onBonusExpired`.

3. **`Spawner`** (`Spawner.cs` — compatible directement avec `Environment.prefab` de Mathis)
   - `Spawn Points Parent` : glisser l'objet `SpawnPoints` fourni par Mathis (contenant `SpawnPoint_01`..`SpawnPoint_06` à `Y = 3`). Si laissé vide, le script cherche automatiquement `SpawnPoints` dans la scène (ou utilise le tableau manuel `Spawn Points`).
   - `Target Zone Box` : glisser l'objet `TargetZone` fourni par Mathis en `(0, 1.7, 1.2)` (avec son `BoxCollider` `Is Trigger` de taille `(2, 1, 1)`). Si laissé vide, le script cherche automatiquement `TargetZone` dans la scène.
   - `Min / Max Arc Height Above Highest` : `1.0` à `2.2` (réglé pour les points de spawn à 7-9 m derrière les arbres ; vérifier les courbes jaunes/vertes grâce aux Gizmos dans la vue Scene).
   - `Fruit Prefabs` : glisser les prefabs `Fruit_<Nom>`.
   - `Ring Prefab` : glisser `Ring_Bonus`.
   - `Bomb Prefabs` : glisser `Bomb_Standard` et `Dynamite_Standard`.
   - `Whoosh Sfx` : glisser le son whoosh de Julien.

---

### B. Armes VR & `XR Origin` (XRI 3.x)

1. **`VRWeaponSetup`** (sur `XR Origin` ou `[Managers]`)
   - `Right Hand Anchor` : `XR Origin/Camera Offset/Right Controller` (ou `RightHand Controller`).
   - `Left Hand Anchor` : `XR Origin/Camera Offset/Left Controller` (ou `LeftHand Controller`).
   - `Katana Root` : le prefab `Katana` dans la scène.
   - `Shield Root` : le prefab `Shield` dans la scène.
   - `Is Right Handed` : `true` par défaut.
   - Ajuster `Katana Position/Rotation Offset` et `Shield Position/Rotation Offset` en Play Mode pour que la prise en main soit naturelle dans le casque.

2. **Prefab `Katana`**
   - Sur l'objet enfant représentant la **lame** (ex: `BladeCollider`) :
     - **Tag** : `Blade`
     - **Collider** (BoxCollider ou CapsuleCollider épousant la lame) : **`Is Trigger` = COCHÉ**
     - **Rigidbody** : **`Use Gravity` = DÉCOCHÉ**, **`Is Kinematic` = COCHÉ** *(indispensable pour que `OnTriggerEnter` fonctionne en VR avec les objets dynamiques)*
     - Script **`BladeSlicer.cs`** :
       - `Min Slice Speed` : `1.2` (tester au casque : baisser à `0.8` si trop dur, monter à `1.8` si trop sensible).
       - `Blade Tip` : créer un GameObject vide au bout de la lame et le glisser ici (permet de mesurer la vitesse du bout du sabre).
       - `Local Blade Axis` : axe pointant de la garde vers la pointe (souvent `(0, 1, 0)` ou `(0, 0, 1)`).
       - `Weapon Setup` : glisser `VRWeaponSetup`.
       - `Golden Bonus Vfx`, `Golden Trail`, `Equipped Ring Visual` : glisser les objets visuels enfants sur le katana (désactivés au départ).
       - Events Inspector : brancher un son/VFX global si besoin sur `onFruitSliced`, `onBombHit`, `onRingEquipped`.

3. **Prefab `Shield`**
   - Sur l'objet portant le collider du bouclier :
     - **Tag** : `Shield`
     - **Collider** (BoxCollider ou MeshCollider convex) : `Is Trigger` = coché ou décoché (les deux sont supportés par `ShieldBlock`).
     - **Rigidbody** : **`Use Gravity` = DÉCOCHÉ**, **`Is Kinematic` = COCHÉ**
     - Script **`ShieldBlock.cs`** :
       - `Local Front Axis` : axe pointant vers l'extérieur du bouclier (souvent `(0, 0, 1)` ou `(0, 1, 0)`).
       - `Weapon Setup` : glisser `VRWeaponSetup`.
       - Events Inspector : `onBombBlocked`.

---

### C. Prefabs Projectiles (à assembler avec les assets de Julien)

#### 1. Fruits (`Fruit_<Nom>` + `Fruit_<Nom>_Cut`)
- **Sur `Fruit_<Nom>` (entier)** :
  - **Tag** : `Fruit`
  - **Rigidbody** : `Use Gravity = true`, `Is Kinematic = false`, `Collision Detection = Continuous` (recommandé pour éviter le tunneling contre une lame rapide en VR).
  - **Collider** (SphereCollider ou CapsuleCollider) : `Is Trigger = false` (dès qu'un objet raté touche le sol `Ground`, `ThrowableObject` le nettoie automatiquement après `groundCollisionGraceTime = 0.35s`).
  - **TrailRenderer** (optionnel) : traînée de vent légère derrière le fruit, glissée dans `Wind Trail`.
  - Script **`FruitSlice.cs`** :
    - `Cut Fruit Prefab` : glisser `Fruit_<Nom>_Cut`.
    - `Slice Vfx Prefab` : particules de jus / étincelles.
    - `Slice Sfx` : son de tranche.
  - Script **`Fruit.cs`** :
    - `Base Points` : ex. `10` (pomme), `15` (orange), `20` (pastèque).

- **Sur `Fruit_<Nom>_Cut` (les 2 moitiés)** :
  - Contient **2 enfants** (`Half_Left` et `Half_Right`) avec chacun :
    - Un `MeshRenderer` (avec faces internes modélisées)
    - Un `Rigidbody` (`Use Gravity = true`, `Is Kinematic = false`)
    - Un `Collider` (`MeshCollider` avec **Convex = COCHÉ**, ou `SphereCollider`).

#### 2. Anneau (`Ring_Bonus`)
- **Tag** : `Ring`
- **Rigidbody** : `Use Gravity = true`, `Is Kinematic = false`, `Collision Detection = Continuous`.
- **Collider** : un **BoxCollider ou SphereCollider en `Is Trigger = true`** placé **au centre du trou de l'anneau** (pas un MeshCollider solide sur le tore, sinon la lame rebondit au lieu de passer dedans).
- Script **`RingEquip.cs`** :
  - `Bonus Multiplier` : `2`, `Bonus Duration` : `15`.
  - `Require Blade Alignment` : `true` (`Max Alignment Angle` = `68°`, `Local Ring Hole Axis` = axe traversant le trou).
  - `Equip Vfx Prefab` + `Equip Sfx` : particules dorées et son d'équipement.
- Script **`Ring.cs`** attaché au même objet.

#### 3. Bombes & Dynamites (`Bomb_Standard`, `Dynamite_Standard`)
- **Tag** : `Bomb`
- **Rigidbody** : `Use Gravity = true`, `Is Kinematic = false`, `Collision Detection = Continuous`.
- **Collider** (SphereCollider ou CapsuleCollider) : `Is Trigger = false`.
- Script **`Bomb.cs`** :
  - `Life Penalty` : `1`, `Score Penalty` : `25`.
  - `Block Bonus Points` : `5`.
  - `Explosion Vfx Prefab` + `Explosion Sfx`.
  - `Block Vfx Prefab` + `Block Sfx`.

---

### D. Interface World-Space (`UIManager` & Démarrage VR)

1. Créer un `Canvas` avec **Render Mode = World Space**, placé à ~2.5 m devant le joueur (lisible sans tourner la tête).
2. Ajouter `TrackedDeviceGraphicRaycaster` (XRI) si les boutons UI doivent être cliqués au rayon VR.
3. Attacher **`UIManager.cs`** et assigner :
   - Les 3 panneaux (`instructionsPanel`, `hudPanel`, `gameOverPanel`).
   - **`Instructions Text`** (`TMP_Text`) : si `Auto Populate Instructions` est coché, affiche automatiquement le texte exact rédigé par Mathis (et adapte `main droite` / `main gauche` si le joueur change de main).
   - **`Feedback Message Text`** (`TMP_Text`) : affiche automatiquement pendant 2 s les messages courts de Mathis (*« Bonus activé : score ×2 »*, *« Garde parfaite »*, *« Attention — utilise le bouclier ! »*).
   - Les champs HUD (`scoreText`, `livesText`, `timerText`, `bonusIndicatorRoot`, `bonusText`, `bonusFillBar`) et de fin de partie (`gameOverTitleText`, `finalScoreText`, `highScoreText`, `statsText`).
4. **Démarrage par coupe de fruit (recommandé par Mathis : *"Tranche le premier fruit pour commencer"*)** :
   - Placer un fruit flottant devant le joueur avec un Collider **`Is Trigger = true`** et le script **`SliceableStartTarget.cs`**.
   - Assigner un prefab `Fruit_<Nom>_Cut` dans **`Cut Target Prefab`** : au coup de katana, ce premier fruit se coupe réellement en deux moitiés et lance immédiatement la partie !

---

## 4. Prototype rapide pour la séance de lancement (en 10 minutes)

Sans attendre les modèles 3D finaux de Julien, JM et Léonard peuvent valider la boucle dès aujourd'hui :
1. Créer les 5 Tags (`Fruit`, `Ring`, `Bomb`, `Blade`, `Shield`).
2. Faire un cube allongé = `Katana` (Tag `Blade`, BoxCollider `IsTrigger`, Rigidbody `IsKinematic`), un disque aplati = `Shield` (Tag `Shield`).
3. Faire une sphère rouge = `Fruit_Test` (Tag `Fruit`, `Fruit`, `FruitSlice`) et un prefab à 2 demi-sphères = `Fruit_Test_Cut`.
4. Placer `Spawner`, `GameManager`, `ScoreManager` dans `Main.unity` (avec `Auto Start On Play = true`).
5. Lancer en Play Mode (ou XR Device Simulator) : le Spawner lance en cloche et le Katana coupe le fruit en deux !

---

## 5. Règles de gameplay ajustables dans l'Inspector (à valider en équipe)

Ces 4 points sont déjà implémentés et réglables par simple case à cocher sans modifier le code :
1. **Fruit raté** (`GameManager.loseLifeOnMissedFruit`) : actuellement `false` (seules les bombes tranchées retirent une vie).
2. **Bombe non contrée qui passe** (`GameManager.loseLifeOnUnblockedBomb`) : actuellement `false` (elle disparaît sans pénalité si on l'esquive).
3. **Cumul de plusieurs anneaux** (`ScoreManager.stackRingMultiplier`) : actuellement `false` (repart pour 15 s à ×2).
4. **Démarrage de partie** : possible via bouton UI World-Space (`UIManager.OnStartButtonClicked`) ET/OU en tranchant la cible `SliceableStartTarget`.
