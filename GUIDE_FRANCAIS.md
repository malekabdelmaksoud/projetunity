# Guide d'utilisation — AR Adventure World

**Guide complet en français pour apprendre à utiliser, modifier et construire le jeu.**

---

## Table des matières

1. [Vue d'ensemble du projet](#1-vue-densemble-du-projet)
2. [Fichiers créés / modifiés](#2-fichiers-créés--modifiés)
3. [Comment fonctionne le Menu Principal](#3-comment-fonctionne-le-menu-principal)
4. [Comment fonctionne la sélection de monde](#4-comment-fonctionne-la-sélection-de-monde)
5. [Comment fonctionne la sélection de personnage](#5-comment-fonctionne-la-sélection-de-personnage)
6. [Comment fonctionne Vuforia (AR)](#6-comment-fonctionne-vuforia-ar)
7. [Comment activer la webcam](#7-comment-activer-la-webcam)
8. [Comment fonctionne le mouvement des personnages](#8-comment-fonctionne-le-mouvement-des-personnages)
9. [Comment sont connectées les animations](#9-comment-sont-connectées-les-animations)
10. [Mode Simulation Desktop](#10-mode-simulation-desktop)
11. [Comment ajouter un nouveau personnage](#11-comment-ajouter-un-nouveau-personnage)
12. [Comment ajouter un nouvel environnement](#12-comment-ajouter-un-nouvel-environnement)
13. [Construction de l'application Windows finale](#13-construction-de-lapplication-windows-finale)
14. [Rôle de chaque script C#](#14-rôle-de-chaque-script-c)

---

## 1. Vue d'ensemble du projet

**AR Adventure World** est un jeu de Réalité Augmentée construit avec Unity 2022.3 LTS et Vuforia Engine 11.4.

### Ce que fait le jeu

- Tu choisis un **monde** (Sous-marin, Marais, Volcan, Course, Cimetière, Forêt)
- Tu choisis un **personnage** (12 modèles 3D Sketchfab)
- Tu presses **PLAY**, le jeu démarre
- En **Mode AR** : tu montres une image imprimée à ta webcam → le monde 3D et le personnage apparaissent dans la réalité
- En **Mode Desktop** : tu joues directement sur PC sans webcam

---

## 2. Fichiers créés / modifiés

### Nouveaux fichiers créés

| Fichier | Rôle |
|---------|------|
| `Assets/Scripts/Data/WorldData.cs` | ScriptableObject qui décrit un monde (nom, couleur, environnement, objectif...) |
| `Assets/Scripts/Data/CharacterData.cs` | ScriptableObject qui décrit un personnage (modèle, animations, vitesse...) |
| `Assets/Scripts/Data/GameDatabase.cs` | Liste de tous les mondes et personnages |
| `Assets/Scripts/Core/GameManager.cs` | Gestionnaire central du jeu (Singleton persistant) |
| `Assets/Scripts/Core/AudioManager.cs` | Musique + effets sonores (sons procéduraux) |
| `Assets/Scripts/Core/SceneLoader.cs` | Chargement de scène asynchrone avec fondu |
| `Assets/Scripts/UI/MainMenuController.cs` | Menu principal (6 panneaux : Accueil, Jeu, Mondes, Personnages, Tutoriel, Paramètres) |
| `Assets/Scripts/UI/WorldSelectionManager.cs` | Cartes de sélection de monde |
| `Assets/Scripts/UI/CharacterSelectionManager.cs` | Liste de personnages + prévisualisation 3D |
| `Assets/Scripts/UI/UIManager.cs` | HUD pendant le jeu (score, objectif, pause, victoire) |
| `Assets/Scripts/UI/UIButtonEffects.cs` | Animation de survol et clic des boutons |
| `Assets/Scripts/Gameplay/CharacterController3D.cs` | Mouvement à pied/vol/nage |
| `Assets/Scripts/Gameplay/VehicleController.cs` | Physique de voiture (accélération, virage, dérapage) |
| `Assets/Scripts/Gameplay/CharacterAnimationController.cs` | Contrôle de l'Animator + rotation des roues |
| `Assets/Scripts/Gameplay/GameplayManager.cs` | Collectibles, obstacles, checkpoints, victoire |
| `Assets/Scripts/AR/ARGameManager.cs` | Orchestrateur principal : AR vs Desktop |
| `Assets/Scripts/AR/VuforiaTargetController.cs` | Écoute les événements Vuforia (cible trouvée/perdue) |
| `Assets/Scripts/AR/DesktopSimulationManager.cs` | Caméra orbitale pour le mode Desktop |
| `Assets/Editor/BuildARAdventureGame.cs` | Script éditeur pour construire tout le jeu en 1 clic |

### Fichiers existants conservés (non supprimés)

| Fichier | Statut |
|---------|--------|
| `Assets/Scripts/ARCharacter.cs` | Conservé — utilisé par le BuildARAdventureGame pour les types de mouvement |
| `Assets/Scripts/ARInputAndUI.cs` | Conservé — utilisé dans les 4 anciennes scènes |
| `Assets/Editor/SetupSketchfabCharacters.cs` | Conservé — outil de configuration legacy |
| `Assets/Scenes/ARCharacterWorld.unity` | Conservé — scène de base pour ARAdventurePlay |
| `Assets/Scenes/ARScene_*.unity` | Conservées — toutes les 4 anciennes scènes |

---

## 3. Comment fonctionne le Menu Principal

**Script :** `MainMenuController.cs`

Le menu principal est composé de **6 panneaux** (un seul visible à la fois) :

```
Accueil (HomePanel)
  ├── PLAY → ouvre PlayModeModal
  ├── SELECT WORLD → ouvre WorldSelectPanel
  ├── SELECT CHARACTER → ouvre CharacterSelectPanel
  ├── HOW TO PLAY → ouvre HowToPlayPanel
  ├── SETTINGS → ouvre SettingsPanel
  └── EXIT → quitte le jeu

PlayModeModal
  ├── AR MODE → GameManager.StartGame(ARMode)
  ├── DESKTOP SIMULATION → GameManager.StartGame(DesktopSimulation)
  └── CANCEL
```

**Comment ça marche :**

1. `Start()` appelle `ShowHome()` qui active `HomePanel` et désactive tous les autres
2. Chaque bouton appelle une méthode comme `OpenWorldSelect()` ou `LaunchARMode()`
3. `RefreshHeaderSummary()` met à jour le texte en haut qui montre le monde et le personnage sélectionnés
4. En fond, le personnage sélectionné tourne sur un podium 3D (turntable)

---

## 4. Comment fonctionne la sélection de monde

**Script :** `WorldSelectionManager.cs`

1. `PopulateWorlds()` lit `GameManager.Instance.database.worlds` (liste de `WorldData`)
2. Pour chaque monde, une **carte** est créée dynamiquement avec :
   - Image de prévisualisation (générée par `BuildARAdventureGame.cs`)
   - Nom du monde
   - Description
   - Bouton "SELECT WORLD"
3. Quand tu cliques sur un monde → `GameManager.Instance.SelectWorld(world)` est appelé
4. La sélection est **sauvegardée** dans `PlayerPrefs` (elle persiste même si tu fermes Unity)
5. Le monde sélectionné a une bordure verte, les autres ont une bordure bleue

**La donnée `WorldData` contient :**
- `worldId`, `worldName`, `description`
- `environmentPrefab` → le fichier GLB/FBX du décor
- `arenaRadius` → rayon de jeu (en mètres réels)
- `objectiveType` → Collect / Race / Survive / Discover
- Couleurs, brouillard, lumière ambiante...

---

## 5. Comment fonctionne la sélection de personnage

**Script :** `CharacterSelectionManager.cs`

1. `PopulateCharacters()` crée une **liste scrollable** de boutons (12 personnages)
2. En cliquant sur un personnage → `InspectCharacter(data)` est appelé
3. Le modèle 3D est **instancié** dans le `previewStageRoot` et normalisé à 1.6 unités de hauteur
4. L'Animator est connecté au `RuntimeAnimatorController` du personnage
5. Boutons en bas : IDLE / WALK / RUN / JUMP → changent la vitesse de l'Animator
6. Boutons ROT < / > → font tourner le modèle manuellement
7. Auto-rotation est active par défaut (22°/seconde)
8. `ConfirmSelectCharacter()` → sauvegarde dans `GameManager` et `PlayerPrefs`

---

## 6. Comment fonctionne Vuforia (AR)

**Scripts :** `VuforiaTargetController.cs` + `ARGameManager.cs`

### Principe

Vuforia Engine est un **SDK de Réalité Augmentée**. Il analyse les images de ta webcam en temps réel et détecte les **Image Targets** (images imprimées) que tu lui as fourni.

### Flux de tracking

```
Webcam démarre
     ↓
Vuforia analyse l'image
     ↓
Image Target reconnue → OnTargetFound() appelé dans VuforiaTargetController
     ↓
ARGameManager.OnTargetFound() → parent l'arène sur la cible → arène visible
     ↓
Image Target perdue → OnTargetLost() → arène cachée
     ↓
Touche F → ToggleAnchor() → arène détachée de la cible → reste en place
```

### Configuration Vuforia

- **Base de données :** `Assets/Resources/VuforiaConfiguration.asset`
- **maxSimultaneousImageTargets = 1** → 1 seule cible active à la fois
- **Image Targets :** 12 images dans `Assets/Images/Target_01_BlueWhale.png` ... `Target_12_PhoenixBird.png`

> **Remarque importante :** Les noms des cibles Vuforia dans les `.unity` scènes utilisent les noms de la database Vuforia (ex: `BrainStem`, `Michelle`...). Ces noms sont mappés aux personnages dans `CharacterData.vuforiaTargetName`.

---

## 7. Comment activer la webcam

### En mode AR (Mode par défaut avec Vuforia)

1. Clique **PLAY** dans le menu
2. Choisis **AR MODE**
3. Unity/Vuforia demande automatiquement l'accès à la webcam
4. La caméra AR (`ARCamera`) s'active, la caméra Desktop se désactive
5. Montre une image imprimée de `Assets/Images/` à la webcam

### En mode Desktop Simulation

- La webcam n'est pas utilisée
- La caméra Desktop (`DesktopCamera`) s'active
- Tu peux tester le gameplay directement sur PC

---

## 8. Comment fonctionne le mouvement des personnages

**Scripts :** `CharacterController3D.cs` + `VehicleController.cs`

### Personnages à pied / vol / nage (CharacterController3D)

```
Input WASD / Flèches → inputDir (vecteur direction)
     ↓
_currentSpeed = Lerp vers targetSpeed (walkSpeed ou runSpeed)
     ↓
_headingYaw = Lerp vers l'angle cible (rotation fluide)
     ↓
transform.localPosition += direction * speed * Time.deltaTime
     ↓
ClampToArena() → limite la position dans le rayon de l'arène
     ↓
Gravity + Jump → _verticalVel, _offsetY
```

**Types de mouvement (MovementStyle) :**
- `Walker` : Loup, T-Rex, Crocodile, Zombie, Toon Cat → marche normale + saut
- `Flyer` : Dragon, Phoenix, Crow → flottement + inclinaison sur les côtés
- `Swimmer` : Blue Whale → oscillation verticale (bob)

### Véhicules (VehicleController)

```
Throttle (W/S) → _forwardSpeed (accélération avec Lerp)
Steer (A/D) → _headingYaw (rotation proportionnelle à la vitesse)
Shift → BoostSpeed (vitesse max × 1.45)
Space → Brake (freinage rapide)
```

Les voitures sont limitées à l'`arenaRadius` et rebondissent contre les murs.

---

## 9. Comment sont connectées les animations

**Script :** `CharacterAnimationController.cs`

Chaque personnage a :
1. Un fichier `.anim` dans `Assets/Animations/` (ex: `Wolf_Anim.anim`)
2. Un `AnimatorController` (ex: `Wolf_Ctrl.controller`) avec un seul état connecté à ce clip
3. Le script ajuste `_animator.speed` selon l'état :
   - Idle : `speed = 0.65`
   - Marche : `speed = 1.25`
   - Course : `speed = 1.9`
   - Saut : `speed = 1.4`

Les **roues des voitures** tournent via `Rotate()` directement sur le Transform de chaque wheel (détectées par le nom contenant "wheel").

---

## 10. Mode Simulation Desktop

**Script :** `DesktopSimulationManager.cs`

Quand tu joues en mode Desktop :
- La caméra `DesktopCamera` est activée
- Vuforia est **désactivé** (`VuforiaBehaviour.enabled = false`)
- L'arène 3D est placée dans `DesktopStageRoot` (monde simulé fixe)
- La caméra orbit suit ton personnage

**Contrôles caméra :**
- Clic droit + glisser → tourner autour du personnage
- Molette → zoom

**Ce mode est idéal pour :**
- Tester le gameplay sans imprimer d'images
- Vérifier les animations et les collisions
- Développer et déboguer

---

## 11. Comment ajouter un nouveau personnage

### Étape 1 — Importer le modèle 3D

1. Place ton fichier `.glb` ou `.fbx` dans `Assets/Characters/NomPersonnage/`
2. Unity l'importera automatiquement

### Étape 2 — Créer le ScriptableObject

1. Dans Unity : **Assets > Create > AR Adventure > Character Data**
2. Remplis les champs :
   - `characterId` : identifiant unique (ex: `"Dragon2"`)
   - `displayName` : nom affiché (ex: `"Baby Dragon"`)
   - `modelPrefab` : glisse ton GLB importé
   - `movementStyle` : Walker / Flyer / Swimmer / Vehicle
   - `vuforiaTargetName` : nom dans la base Vuforia
   - etc.

### Étape 3 — Ajouter à la base de données

1. Ouvre `Assets/Resources/GameDatabase.asset`
2. Dans le champ `characters`, clique `+`
3. Glisse ton nouveau `CharacterData`

### Étape 4 — Image Target Vuforia (optionnel)

1. Crée un compte sur [developer.vuforia.com](https://developer.vuforia.com)
2. Ajoute ton image dans la base de données Vuforia
3. Redéploie la database dans `Assets/Resources/`

---

## 12. Comment ajouter un nouvel environnement

### Étape 1 — Importer le fichier

Place ton `.glb` ou `.fbx` dans `Assets/Environment/`

### Étape 2 — Créer le WorldData

1. **Assets > Create > AR Adventure > World Data**
2. Remplis :
   - `worldId` : ex: `"Desert"`
   - `worldName` : ex: `"DESERT WORLD"`
   - `worldType` : choisit le type le plus proche
   - `environmentPrefab` : glisse ton GLB
   - `arenaRadius` : ex `0.48` (rayon en mètres)
   - `targetCollectibleCount` : ex `5`

### Étape 3 — Ajouter à la base

Ouvre `GameDatabase.asset`, ajoute dans `worlds`.

### Étape 4 — Reconstruire

Va dans **Tools > AR Adventure > Build Complete Game** pour régénérer les scènes.

---

## 13. Construction de l'application Windows finale

1. Ouvre `File > Build Settings`
2. Sélectionne **PC, Mac & Linux Standalone**
3. Architecture : **x86_64**
4. Dans `Scenes In Build`, vérifie que `MainMenu` est en **index 0**
5. Clique `Add Open Scenes` si les scènes ne sont pas listées
6. Clique **Build** → choisis un dossier de sortie
7. Lance `NomDuJeu.exe`

> **Pour que l'AR fonctionne dans la build :** Vuforia a besoin d'une **clé de licence** dans `VuforiaConfiguration.asset`. Sans clé, l'AR affiche un filigrane mais fonctionne quand même en mode démonstration.

---

## 14. Rôle de chaque script C#

| Script | Namespace | Rôle principal |
|--------|-----------|----------------|
| `WorldData.cs` | ARAdventure | ScriptableObject — données d'un monde |
| `CharacterData.cs` | ARAdventure | ScriptableObject — données d'un personnage |
| `GameDatabase.cs` | ARAdventure | Conteneur de toutes les listes |
| `GameManager.cs` | ARAdventure | Singleton persistant, PlayerPrefs, sélection, volume |
| `AudioManager.cs` | ARAdventure | Musique ambiante procédurale + SFX |
| `SceneLoader.cs` | ARAdventure | Chargement asynchrone avec écran de transition |
| `MainMenuController.cs` | ARAdventure | Gestion des 6 panneaux du menu |
| `WorldSelectionManager.cs` | ARAdventure | Création et gestion des cartes de monde |
| `CharacterSelectionManager.cs` | ARAdventure | Prévisualisation 3D + sélection personnage |
| `UIManager.cs` | ARAdventure | HUD en jeu : score, objectifs, pause, victoire |
| `UIButtonEffects.cs` | ARAdventure | Effet hover/clic sur les boutons |
| `CharacterController3D.cs` | ARAdventure | Mouvement Walker/Flyer/Swimmer |
| `VehicleController.cs` | ARAdventure | Physique véhicule (accélération, virage) |
| `CharacterAnimationController.cs` | ARAdventure | Contrôle Animator + roues |
| `GameplayManager.cs` | ARAdventure | Collectibles, obstacles, checkpoints, victoire |
| `ARGameManager.cs` | ARAdventure | Orchestrateur principal AR/Desktop |
| `VuforiaTargetController.cs` | ARAdventure | Écoute événements Vuforia |
| `DesktopSimulationManager.cs` | ARAdventure | Caméra orbitale Desktop |
| `BuildARAdventureGame.cs` | ARAdventure.Editor | Construction du jeu complet en 1 clic |
| `ARCharacter.cs` | (global) | Ancien script AR (conservé pour compatibilité) |
| `ARInputAndUI.cs` | (global) | Ancien script UI (conservé pour les 4 vieilles scènes) |

---

## 🚨 Notes importantes

> [!NOTE]
> Le mode AR nécessite une **webcam fonctionnelle** et une **image imprimée**. Sans ça, utilise le Mode Desktop Simulation.

> [!TIP]
> Commence toujours par le **Mode Desktop Simulation** pour tester ton gameplay avant de passer en AR.

> [!IMPORTANT]
> Après avoir modifié des ScriptableObjects (`WorldData`, `CharacterData`), appuie sur **Ctrl+S** dans Unity pour sauvegarder les assets.

> [!WARNING]
> Ne supprime pas les fichiers `.meta` des scripts. Ils contiennent les GUIDs qui relient les assets entre eux.

---

*Guide écrit pour AR Adventure World — Unity 2022.3 LTS + Vuforia 11.4*
