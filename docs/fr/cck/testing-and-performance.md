---
title: "Outils d’essai et de mesure des performances"
description: "Outils en jeu pour tester et optimiser le contenu : Shader Performance Viewer, avertissements non-SPI, MockHMD, gizmos en jeu, contenu de test local, props hors ligne et options de lancement."
tags: [cck, testing, performance, debugging, shaders]
source: "ABI_RC.Systems.ShaderPerformanceViewer.ShaderPerformanceViewer (Assembly-CSharp.dll)"
sourceHash: "08a196c60258"
---

ChilloutVR fournit des outils pour contrôler le contenu directement en jeu, en complément de l’éditeur Unity. Ces outils servent à mesurer le rendu, à vérifier les interactions et à observer le comportement des essais locaux dans une instance.

La plupart des outils de rendu se trouvent dans Quick Menu, sous Toolbox, dans la catégorie Developer Tools : Toggle MockHMD, Force Multi-Pass et la page Shader Performance Viewer.

## Shader Performance Viewer [#shader-performance-viewer]

Shader Performance Viewer superpose une carte thermique du coût des shaders à la vue, en mode Desktop comme en VR. Ouvrez Quick Menu, puis Toolbox, Developer Tools et la page Shader Performance Viewer. L’interrupteur en haut de la page l’active ou le désactive.

Chaque activation ou désactivation recharge le monde actuel. L’interrupteur reste verrouillé 5 secondes après chaque appui. À la première activation de la session, le jeu prépare tous les shaders avant le chargement du monde, ce qui peut ralentir sensiblement ce premier rechargement. Le journal indique la durée dans une ligne commençant par `Shader warmup completed in`.

L’outil propose quatre vues exclusives. Le bouton de la vue active est grisé. Instructions est la vue par défaut.

| Vue | Valeur affichée par pixel | Plage de la carte thermique par défaut |
| --- | --- | --- |
| Instruction Visualizer | Nombre total d’instructions de shader exécutées pour le pixel, cumulé sur toutes les opérations de rendu qui l’ont touché. | 8192 |
| Texture Fetch Visualizer | Nombre d’échantillonnages de texture effectués par les shaders pour ce pixel. | 256 |
| Overdraw Visualizer | Nombre d’écritures dans le pixel. | 128 |
| Surface Instruction Visualizer | Nombre d’instructions de la dernière opération de rendu qui a écrit le pixel. La mesure indique le coût du shader de la surface visible sans cumuler celui des surfaces derrière elle. | 2048 |

Le curseur Heatmap Range fixe la valeur maximale représentée sur la carte thermique. Sa plage est exponentielle, selon `2^(16 × slider)`, et s’étend de 16 à 65536. Le texte au-dessus du curseur indique la valeur actuelle. Toute valeur supérieure apparaît en cyan. La sélection d’une vue rétablit sa valeur par défaut, indiquée dans le tableau.

Pour mesurer le coût d’un contenu, suivez ces étapes.

1. Chargez l’avatar ou le monde et placez-vous au point d’observation habituel.
2. Activez Shader Performance Viewer et attendez le rechargement du monde.
3. Commencez par Surface Instruction pour repérer le matériau le plus coûteux, puis passez à Instructions pour voir le coût cumulé des effets transparents superposés.
4. Examinez Overdraw sur les particules, les plans de cheveux, les couches de fourrure et les plans transparents empilés. Ces éléments sont souvent à l’origine d’écritures répétées sur le même pixel.
5. Désactivez l’outil à la fin. Le monde se recharge de nouveau.

## Contenu sans prise en charge du rendu single pass instanced [#content-without-single-pass-instanced-support]

Le jeu effectue le rendu stéréoscopique VR en single pass instanced (SPI). Un contenu créé avant l’adoption de cette méthode peut s’afficher de manière incorrecte en VR, par exemple dans un seul œil. L’API enregistre une version de compatibilité pour chaque envoi (`NotSpi`, `ShouldBeSpi` ou `Unity2022`, dans `ABI_RC.Core.Networking.API.Responses.CompatibilityVersions`). Le jeu avertit les joueurs et applique des correctifs au contenu marqué `NotSpi`. L’avertissement dépend de l’indicateur de l’envoi et ne repose pas sur une inspection de chaque shader.

| Situation | Comportement |
| --- | --- |
| Pages de détails des avatars et des props | La page reçoit l’indicateur `NotSpi` pour que le menu puisse avertir le joueur avant qu’il porte l’avatar ou fasse apparaître le prop. |
| Détails du monde | Les données du monde portent le même indicateur. |
| Passage en VR dans un monde `NotSpi` | La boîte de dialogue « NonSpi World Detected » indique que le jeu utilisera un rendu multipasse plus lent et ne remplacera pas les shaders des avatars et props dans ce monde. |
| Monde `NotSpi` en VR | Le jeu utilise son rendu multipasse manuel de secours. |
| Avatars et props `NotSpi` dans un monde SPI en VR | Le jeu remplace leurs shaders par les équivalents qu’il trouve. Il consigne une ligne de filtrage `AF0010`, décrite dans [Journaux du jeu](/logs/). |
| Desktop | Aucun correctif ne s’exécute. |

Les remplacements de matériaux effectués par animation passent par le même filtre que les matériaux présents à l’origine sur l’objet. Le jeu peut donc remplacer également le shader d’un matériau introduit par une animation.

L’option Force Multi-Pass de Developer Tools force le rendu multipasse manuel dans tous les mondes, comme s’ils étaient `NotSpi`. Elle agit uniquement en VR, double le travail de rendu et demande une confirmation à la première activation. Utilisez-la pour comparer l’apparence du contenu avec et sans ce mode de secours.

## MockHMD [#mockhmd]

MockHMD simule le rendu stéréoscopique de la VR en mode Desktop, avec un œil gauche et un œil droit. Il permet de vérifier les shaders en stéréo sans mettre de casque. Sélectionnez Toggle MockHMD dans Developer Tools. Le jeu demande une confirmation, puis une seconde si le joueur est en VR, car le changement quitte ce mode. Sélectionnez de nouveau Toggle MockHMD pour revenir au mode Desktop normal.

Tant que MockHMD est actif, le jeu traite le joueur comme en mode Desktop, avec les mêmes commandes et menus. Les correctifs non-SPI de la section précédente ne s’exécutent pas. L’outil affiche donc le rendu stéréoscopique des shaders propres au contenu, ce qui peut également révéler des défauts sur du contenu plus ancien d’autres créateurs.

L’option de lancement `--xrloader=mockhmd` démarre le jeu directement en mode MockHMD. Les scripts WASM peuvent reconnaître ce mode de rendu de la caméra avec `CVRCameraRenderingMode.MockHMD` (voir [CVR Camera](/wasm/api/cvr-camera)).

## Gizmos en jeu [#runtime-gizmos]

Les gizmos affichent la forme et l’état de plusieurs composants CCK pendant le jeu, notamment les volumes de déclenchement, les formes des pointeurs, les zones de saisie, les portées des interactions, les parents de déplacement, les zones d’influence physique et les rayons de dégâts. Ils sont désactivés par défaut. Activez-les dans les réglages Experimental, qui comportent également un réglage par type de gizmo.

| Réglage | Valeur par défaut | Effet |
| --- | --- | --- |
| Gizmos enabled (`ExperimentalGizmosEnabled`) | Désactivé | Interrupteur général. Aucun gizmo ne s’affiche s’il est désactivé. |
| Always on top (`ExperimentalGizmosAlwaysOnTop`) | Désactivé | Affiche les gizmos par-dessus la géométrie qui les masquerait. |
| Show text (`ExperimentalGizmosShowText`) | Activé | Affiche les libellés textuels de certains gizmos. |
| Show Own Gizmos (`ExperimentalGizmosDrawLocalAvatar`) | Activé | Affiche les gizmos des objets de l’avatar local. Désactivez-le si ses déclencheurs et pointeurs gênent l’observation. |

Les réglages par type sont tous activés par défaut.

| Réglage du type de gizmo | Éléments concernés |
| --- | --- |
| `ExperimentalGizmosShowPhysicsInfluencer` | [Physics Influencer](/cck/components/physics-influencer) |
| `ExperimentalGizmosShowPointer` | Pointeurs (tous les émetteurs de contact, voir [CVR Pointer](/cck/components/cvr-pointer)) |
| `ExperimentalGizmosShowAdvancedAvatarTrigger` | Déclencheurs qui appartiennent à un avatar ([CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger)) |
| `ExperimentalGizmosShowSpawnableTrigger` | Déclencheurs qui appartiennent à un prop ([CVR Spawnable Trigger](/cck/components/cvr-spawnable-trigger)) |
| `ExperimentalGizmosShowInteractable` | [CVR Interactable](/cck/components/cvr-interactable) |
| `ExperimentalGizmosShowMovementParent` | [CVR Movement Parent](/cck/components/cvr-movement-parent) |
| `ExperimentalGizmosShowPickupObject` | [CVR Pickup Object](/cck/components/cvr-pickup-object) |
| `ExperimentalGizmosShowForceApplicator` | [Force Applicator](/cck/components/force-applicator) |
| `ExperimentalGizmosShowDamageRaycaster` | [CVR Damage Raycaster](/cck/components/cvr-damage-raycaster) et valeurs de dégâts de [Object Health](/cck/components/object-health) |
| `ExperimentalGizmosShowLeg` | [CVR Leg](/cck/components/cvr-leg) |
| `ExperimentalGizmosShowWheels` | [CVR Wheel Controller](/cck/components/cvr-wheel-controller) et [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller) |
| `ExperimentalGizmosShowLUA` | Scripts Lua qui dessinent leurs propres gizmos (voir [DebugAPI](/lua/api/debug-api)) |

Les gizmos des pointeurs et des déclencheurs proviennent du système de contact et apparaissent uniquement pour les contacts à moins de 15 mètres de la caméra. Les gizmos des déclencheurs s’affichent sur les avatars et les props.

Show Own Gizmos fonctionne par couche. Quand il est désactivé, le jeu ignore les gizmos affichés sur la couche du joueur local (couche 8, utilisée par son avatar).

### Masquage du gizmo d’un objet [#hiding-one-objects-gizmo]

Ajoutez `[NoGizmo]` à n’importe quel endroit du nom d’un GameObject pour masquer les gizmos des composants de cet objet en jeu. Le jeu tient compte de la casse et vérifie le nom une seule fois, à la première activation du composant. Renommer l’objet en cours de jeu est donc sans effet. Cette règle concerne les composants qui enregistrent eux-mêmes un gizmo, notamment les objets interactifs et saisissables, les parents de déplacement, les influences physiques, les applications de force, les rayons de dégâts, les jambes, les roues et les comportements Lua. Le système de contact dessine les gizmos des pointeurs et des déclencheurs sans lire le nom de l’objet.

## Essai de compilations locales [#testing-local-builds]

Le bouton Build & Test du CCK compile le contenu et transmet le bundle au jeu en cours d’exécution par un lien `chilloutvr://test/...`. L’essai ne nécessite aucun envoi. Il fonctionne pour les avatars, les mondes et les props, et le HUD affiche « Loading local test avatar », « Loading local test prop » ou « Loading local test world ».

Le chargement d’un monde de test local déconnecte d’abord le joueur de son instance. Il se retrouve seul dans une instance de test locale, dont la page de détails indique simplement qu’aucun détail n’est disponible.

### Avatars de test locaux et autres joueurs [#local-test-avatars-and-other-players]

Si un avatar de test local est chargé dans une instance en ligne, le jeu signale au serveur qu’il s’agit d’un essai local sans envoyer le bundle. Les autres joueurs ne téléchargent jamais cette compilation. Leur client affiche à sa place l’avatar de remplacement réservé aux contenus incompatibles, avec le libellé « Content Incompatible ».

Le jeu ne transmet pas les Advanced Avatar Settings d’un avatar de test local. Les autres joueurs ne reçoivent donc pas les valeurs de ses paramètres. La fréquence des changements d’avatar est limitée. Des essais trop rapprochés font apparaître « Switching avatar too fast » et « Others still see your previous avatar » sur le HUD.

Un rechargement de l’avatar de test local reprend le même fichier sur disque sans télécharger le dernier avatar envoyé. Si le fichier a disparu, par exemple parce que le CCK a supprimé le bundle de test précédent en créant le nouveau, rien n’est rechargé et le journal l’indique.

## Apparition de props hors ligne [#spawning-props-offline]

Les props envoyés peuvent être utilisés sans connexion à une instance, par exemple dans un monde de test local. Le jeu récupère les détails du prop auprès de l’API et le fait apparaître uniquement en local. Rien n’est synchronisé et la logique réservée au propriétaire s’exécute pour le joueur qui l’a fait apparaître.

Les vérifications habituelles continuent de s’appliquer. Le monde doit autoriser les props et ne pas les masquer pour le joueur, son filtre de contenu doit les accepter et sa limite de props par joueur inclut les props hors ligne.

Les props hors ligne et les props d’instance restent séparés. La connexion à une instance détruit les props apparus hors ligne, et la déconnexion détruit ceux apparus dans l’instance.

## Options de lancement pour les essais [#launch-options-for-testing]

Renseignez les options de lancement dans les propriétés du jeu dans Steam. [ChilloutVR sous Linux](/linux) recense les options vidéo et VR.

| Option de lancement | Effet |
| --- | --- |
| `--xrloader=mockhmd` | Démarre le jeu en mode MockHMD. |
| `--safe-mode` | Charge l’avatar et le monde d’accueil par défaut à la place de ceux du joueur et désactive le réglage du serveur OSC. Utilisez cette option si l’avatar ou le monde d’accueil fait planter le jeu. Pour charger uniquement l’avatar et le monde par défaut sans cette option, maintenez Left Ctrl, Left Shift et S pendant l’entrée dans le monde après la connexion. |
| `--profile=<name>` | Conserve la connexion enregistrée dans un fichier distinct pour ce nom de profil, ce qui permet de rester connecté à un compte de test en parallèle du compte principal. Les caractères non autorisés dans les noms de fichier sont retirés. |
| `--videoplayer-debug` | Active la journalisation détaillée du moteur vidéo VLC pour diagnostiquer le comportement d’un lecteur vidéo de monde. |
