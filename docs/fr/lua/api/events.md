---
title: "Événements"
description: "Fonctions appelées par ChilloutVR dans un script Lua, événements Unity et du jeu, conditions d’exécution, limites de temps et conséquences des erreurs."
tags: [lua, api, events]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "daa88b16b4de"
---

Pour traiter un événement, définissez une fonction globale qui porte son nom. Le jeu l’appelle lorsque l’événement survient. Les événements se répartissent en deux groupes. Les événements Unity, tels que `Start`, `Update` et les fonctions de rappel de collision et de déclenchement, proviennent du composant `CVR Lua ClientBehaviour` lui-même. Les événements du jeu concernent les joueurs, les avatars, les props, la connexion à l’instance et les changements de mode VR.

```lua
function Start()
    print("Started on " .. name)
end

function OnPlayerJoined(player)
    print(player.Username .. " joined")
end
```

## Détection des fonctions d’événement [#how-the-game-finds-your-functions]

Le jeu recherche les fonctions globales du script une seule fois, juste après l’exécution du code de niveau supérieur. Seules les fonctions d’événement présentes à ce moment peuvent être appelées par la suite. Définissez-les donc au niveau supérieur du fichier. Une fonction d’événement qui n’existe pas encore lorsque ce code se termine, par exemple une fonction définie dans `Start`, ne sera jamais appelée. Les fonctions d’événement doivent être globales. Une déclaration `local function Update()` ne donne lieu à aucun appel.

La plupart des événements ne sont traités que si le composant est actif et activé. Les événements `Awake`, `Start`, `OnEnable`, `OnDisable`, `OnDestroy` et `OnApplicationQuit` suivent quant à eux les règles habituelles de Unity. Sur un GameObject initialement inactif, le script ne s’exécute qu’à la première activation de l’objet, y compris son code de niveau supérieur.

De nombreux événements Unity transmettent des objets Unity, comme le `Collider` dans `OnTriggerEnter` ou la `Collision` dans `OnCollisionEnter`. Chargez le module qui expose ces types, généralement avec `UnityEngine = require("UnityEngine")` en début de script, pour que la fonction puisse recevoir ces objets.

Les événements du jeu sont transmis à partir de l’exécution de `Start` sur le composant. Les joueurs déjà présents dans l’instance à ce moment ne déclenchent pas `OnPlayerJoined`. Pour obtenir la liste complète, lisez `PlayerAPI.RemotePlayers` dans `Start`.

Un autre script ne peut pas appeler les fonctions d’événement avec `CallGlobalFunction`. Toute tentative provoque une erreur et arrête le script qui contient ces fonctions, comme l’explique la page [Composant de script Lua](./lua-behaviour#methods).

Un composant CVR Interactable placé dans un monde ou un prop peut aussi appeler des fonctions du script. Ajoutez une action Lua Function Call, glissez le GameObject qui porte le composant `CVR Lua ClientBehaviour` dans Lua Behaviour, puis saisissez le nom de la fonction dans Global Function Name. Le jeu appelle cette fonction globale sans argument, avec la même limite d’une seconde que pour un événement. Si aucune fonction du script ne correspond au nom indiqué, rien ne se passe. Si le nom correspond à une fonction d’événement définie dans le script, celui-ci s’arrête avec l’erreur `... is a Game Event function, and can't be manually called!`. La page [CVR Interactable](/cck/components/cvr-interactable) recense les déclencheurs de cette action.

## Ordre de démarrage [#startup-order]

1. Le code de niveau supérieur du script s’exécute juste avant le premier événement reçu (normalement `Awake`, à l’activation de l’objet). Placez-y les appels à `require`, les constantes et les définitions de fonctions.
2. `Awake` s’exécute, puis `OnEnable` et enfin `Start`.
3. `Update`, `LateUpdate` et `FixedUpdate` s’exécutent à chaque image ou pas de simulation physique tant que le composant est activé. Les autres événements sont transmis au fur et à mesure.
4. `OnDisable` et `OnDestroy` s’exécutent à la désactivation de l’objet ou au déchargement du contenu.

## Limites de temps [#time-limits]

| Code | Limite |
| --- | --- |
| Code de niveau supérieur du script | 5 secondes |
| Chaque appel d’événement, par exemple un appel à `Update` | 1 seconde |
| Chaque appel à `CallGlobalFunction` | 1 seconde |

Si le code dépasse le temps imparti, son exécution s’arrête avec l’erreur `Method <name> took too long to execute.` (`RunScript` pour le code de niveau supérieur), et les règles de la section suivante s’appliquent. Cette limite laisse une marge importante aux scripts habituels. Seule une boucle infinie ou une tâche très lourde réalisée en une seule image risque de l’atteindre. Répartissez les tâches lourdes sur plusieurs images.

## Que se passe-t-il en cas d’erreur ? [#when-something-goes-wrong]

Une erreur Lua survenue dans une fonction d’événement arrête définitivement le script. Cela comprend un appel refusé, l’appel d’une valeur `nil`, `error(...)`, un échec de `assert` ou un dépassement du temps imparti. Le jeu consigne `Script Runtime Exception (Deferred): ` dans le journal, suivi du message et de la ligne, désactive le composant et ne fait plus aucun appel au script. Les scripts ne peuvent pas intercepter les erreurs, car `pcall` et `xpcall` sont indisponibles. Le script reste à l’arrêt jusqu’au prochain chargement du contenu. Faites réapparaître le prop, rechargez l’avatar ou rejoignez à nouveau le monde.

Une erreur dans le code de niveau supérieur est consignée sous la forme `Script Runtime Exception: ...`, ou `Syntax Error: ...` si le code ne peut pas être analysé. Après une erreur de syntaxe, aucune partie du script ne s’exécute. Après une erreur d’exécution, le code de niveau supérieur s’arrête à la ligne en cause. Les fonctions définies au-dessus peuvent encore être appelées lors d’événements, tandis que les éléments situés en dessous n’existent pas.

Les joueurs ne voient aucun message lorsque le script s’arrête. L’erreur figure dans `Player.log` sur une ligne qui commence par `[Lua]`, ainsi que dans la console Lua du menu principal du jeu. Consultez l’un des deux lorsqu’un script semble sans effet.

## Événements du jeu [#game]

### Événements liés aux joueurs [#player-events]

| Événement | Description |
| --- | --- |
| `OnPlayerJoined(remotePlayer)` (arguments : [Player](player-api#player)) | Appelé lorsqu’un joueur distant rejoint l’instance. |
| `OnPlayerLeft(remotePlayer)` (arguments : [Player](player-api#player)) | Appelé lorsqu’un joueur distant quitte l’instance. |

### Événements liés aux avatars [#avatar-events]

| Événement | Description |
| --- | --- |
| `OnLocalPlayerAvatarLoaded(avatar, localPlayer)` (arguments : [Avatar](avatar-api#avatar), [Player](player-api#player)) | Appelé au chargement de l’avatar du joueur local. |
| `OnLocalPlayerAvatarClear(avatar, localPlayer)` (arguments : [Avatar](avatar-api#avatar), [Player](player-api#player)) | Appelé au retrait de l’avatar du joueur local. |
| `OnRemotePlayerAvatarLoaded(avatar, remotePlayer)` (arguments : [Avatar](avatar-api#avatar), [Player](player-api#player)) | Appelé au chargement de l’avatar d’un joueur distant. |
| `OnRemotePlayerAvatarClear(avatar, remotePlayer)` (arguments : [Avatar](avatar-api#avatar), [Player](player-api#player)) | Appelé au retrait de l’avatar d’un joueur distant. |

Ces quatre événements concernent uniquement les véritables avatars. Le [Lookalike](/avatars/lookalikes) ou la silhouette de remplacement qui représente un joueur pendant le chargement de son avatar, lorsque celui-ci est bloqué sur le client local ou que son chargement échoue, ne les déclenche jamais. Un avatar qui ne se charge jamais sur ce client n’y déclenche donc aucun événement de chargement. Avant la version 2026.6.0, la représentation de remplacement d’un avatar bloqué ou dont le chargement avait échoué déclenchait également ces événements. Un avatar distant masqué en raison de la distance ou de la limite du nombre d’avatars affichés reste considéré comme chargé jusqu’à ce qu’il soit masqué depuis 60 secondes (par défaut). Le jeu le décharge ensuite, ce qui déclenche `OnRemotePlayerAvatarClear`. Lorsqu’il est de nouveau affiché et chargé, `OnRemotePlayerAvatarLoaded` se déclenche à nouveau.

Un avatar distant reste inactif tant que le jeu attend la première pose du joueur qui le porte et les paramètres de l’avatar. `OnRemotePlayerAvatarLoaded` ne se déclenche qu’à la fin de cette attente. Si un jeu complet de paramètres synchronisés est reçu pendant l’attente, le jeu vérifie sa conformité à la structure des paramètres de l’avatar avant de déclencher l’événement et ne l’applique que s’il correspond. Cet événement ne garantit donc pas que les paramètres ont été synchronisés.

### Événements d’instance [#instances-events]

| Événement | Description |
| --- | --- |
| `OnInstanceConnected()` | Appelé lorsque le joueur local se connecte à une instance en ligne. |
| `OnInstanceDisconnected()` | Appelé lorsque le joueur local se déconnecte d’une instance en ligne. |
| `OnInstanceConnectionLost()` | Appelé lorsque la connexion à une instance en ligne est perdue. |
| `OnInstanceConnectionRecovered()` | Appelé lorsque la connexion à l’instance se rétablit. |

### Événements liés aux props [#spawnable-events]

| Événement | Description |
| --- | --- |
| `OnSpawnableCreated(spawnable, spawner)` (arguments : [Spawnable](spawnable-api#spawnable), [Player](player-api#player)) | Appelé lorsqu’un prop apparaît. |
| `OnSpawnableDestroyed(spawnable, spawner)` (arguments : [Spawnable](spawnable-api#spawnable), [Player](player-api#player)) | Appelé lorsqu’un prop est supprimé. |

### Changements de mode VR [#vr-mode-switch-events]

| Événement | Description |
| --- | --- |
| `OnPreVRModeSwitch(switchingToXR : bool)` | Appelé à l’image qui précède le début du passage entre le mode bureau et la VR. Le changement peut encore échouer. |
| `OnPostVRModeSwitch(switchingToXR : bool)` | Appelé à l’image qui suit la réussite du changement de mode. |
| `OnFailedVRModeSwitch(switchingToXR : bool)` | Appelé à l’image qui suit l’échec du changement de mode. |

## Événements Unity [#unity]

Le jeu transmet au script les messages de `MonoBehaviour` de Unity sous leurs noms d’origine.

### Événements généraux [#general-events]

| Événement | Description |
| --- | --- |
| `Awake()` | Appelé une seule fois, au chargement de l’instance du script. |
| `Start()` | Appelé une seule fois, avant le premier `Update`. |
| `Update()` | Appelé à chaque image. |
| `FixedUpdate()` | Appelé à chaque pas de simulation physique. |
| `LateUpdate()` | Appelé à chaque image après tous les appels à `Update`. |
| `OnEnable()` | Appelé lorsque le composant devient actif et activé. |
| `OnDisable()` | Appelé lorsque le composant est désactivé. |
| `OnDestroy()` | Appelé lorsque le composant est détruit, par exemple au déchargement du contenu. |

:::note
ChilloutVR règle la fréquence de simulation physique entre 30 Hz et 144 Hz, selon la fréquence de rafraîchissement du casque en VR ou la fréquence d’images cible en mode bureau, et la réduit lorsque le rendu ralentit. La fréquence d’exécution de `FixedUpdate` varie donc d’un joueur à l’autre. Multipliez par `UnityEngine.Time.fixedDeltaTime` au lieu de supposer que le pas de simulation est constant.
:::

### Événements à ordre d’exécution particulier [#special-execution-order-events]

| Événement | Description |
| --- | --- |
| `OnPostFixedUpdate()` | Fonctionne comme `FixedUpdate()`, mais s’exécute après tous les autres appels à `FixedUpdate()` de l’image. |
| `OnPostUpdate()` | Fonctionne comme `Update()`, mais s’exécute après tous les autres appels à `Update()` de l’image. |
| `OnPostLateUpdate()` | Fonctionne comme `LateUpdate()`, mais s’exécute après tous les autres appels à `LateUpdate()` de l’image. |

### Événements de collision [#collision-events]

| Événement | Description |
| --- | --- |
| `OnCollisionEnter(collision)` | Le collider ou le Rigidbody de cet objet entre en contact avec un autre. |
| `OnCollisionStay(collision)` | Appelé à chaque pas de simulation physique tant que le contact persiste. |
| `OnCollisionExit(collision)` | Le contact prend fin. |
| `OnCollisionEnter2D(collision)` | Version 2D de `OnCollisionEnter`. |
| `OnCollisionStay2D(collision)` | Version 2D de `OnCollisionStay`. |
| `OnCollisionExit2D(collision)` | Version 2D de `OnCollisionExit`. |
| `OnControllerColliderHit(hit)` | Inutilisable en Lua dans la version actuelle du jeu. Le jeu ne peut pas transmettre les données d’impact à Lua. Si cette fonction est définie, le script s’arrête dès qu’un `CharacterController` de cet objet heurte un collider pour la première fois. |

### Événements des colliders de déclenchement [#trigger-events]

| Événement | Description |
| --- | --- |
| `OnTriggerEnter(other)` | Un collider entre dans ce volume de déclenchement. |
| `OnTriggerStay(other)` | Appelé à chaque pas de simulation physique pour chaque collider présent dans le volume de déclenchement. |
| `OnTriggerExit(other)` | Un collider quitte ce volume de déclenchement. |
| `OnTriggerEnter2D(collision)` | Version 2D de `OnTriggerEnter`. |
| `OnTriggerStay2D(collision)` | Version 2D de `OnTriggerStay`. |
| `OnTriggerExit2D(collision)` | Version 2D de `OnTriggerExit`. |

### Événements liés à la souris [#mouse-events]

| Événement | Description |
| --- | --- |
| `OnMouseDown()` | Le bouton de la souris est enfoncé alors que le pointeur survole le collider. |
| `OnMouseDrag()` | Le bouton de la souris reste enfoncé après un clic sur le collider. |
| `OnMouseEnter()` | Le pointeur arrive sur le collider. |
| `OnMouseExit()` | Le pointeur quitte le collider. |
| `OnMouseOver()` | Appelé à chaque image tant que le pointeur survole le collider. |
| `OnMouseUp()` | Le bouton de la souris est relâché. |
| `OnMouseUpAsButton()` | Le bouton de la souris est relâché au-dessus du collider sur lequel le clic a commencé. |

### Événements de l’application [#application-events]

| Événement | Description |
| --- | --- |
| `OnApplicationQuit()` | Appelé avant la fermeture du jeu. |
| `OnApplicationPause(pause)` | Le jeu se met en pause ou reprend. |
| `OnApplicationFocus(focus)` | La fenêtre du jeu obtient ou perd le focus. |

### Événements de l’Animator [#animator-events]

| Événement | Description |
| --- | --- |
| `OnAnimatorMove()` | Appelé lors d’un déplacement de l’`Animator`. |
| `OnAnimatorIK(layerIndex)` | Appelé lorsque l’`Animator` prépare la cinématique inverse (IK). |
| `OnStateMachineEnter(animator, stateInfo, layerIndex)` | Entrée dans un état de l’Animator doté d’un comportement `StateMachineCallbackSender` du CCK qui cible ce script. |
| `OnStateMachineExit(animator, stateInfo, layerIndex)` | Sortie de cet état. |

`StateMachineCallbackSender` retrouve le script destinataire par un chemin relatif à l’Animator. Sur les avatars distants et les props qu’un autre joueur a fait apparaître, il ne transmet l’appel que si son option `localOnly` est désactivée.

### Événements de systèmes de particules [#particle-events]

| Événement | Description |
| --- | --- |
| `OnParticleCollision(other)` | Une particule heurte un collider. |
| `OnParticleSystemStopped()` | Toutes les particules du système ont disparu et aucune nouvelle particule ne sera émise. |
| `OnParticleTrigger()` | Des particules remplissent les conditions du module Trigger. |
| `OnParticleUpdateJobScheduled()` | La tâche de mise à jour du système de particules a été planifiée. |

### Événements du composant Transform [#transform-events]

| Événement | Description |
| --- | --- |
| `OnTransformParentChanged()` | Un parent direct ou indirect du Transform change. |
| `OnTransformChildrenChanged()` | La liste des enfants change. |
| `OnBeforeTransformParentChanged()` | Appelé avant le changement de parent. |

### Événements de rendu [#rendering-events]

| Événement | Description |
| --- | --- |
| `OnBecameVisible()` | Le renderer devient visible pour au moins une caméra. |
| `OnBecameInvisible()` | Le renderer n’est plus visible pour aucune caméra. |
| `OnWillRenderObject()` | Appelé pour chaque caméra qui effectue le rendu de l’objet. |
| `OnRenderObject()` | Appelé après le rendu de la scène par une caméra. |
| `OnPreCull()` | Appelé avant que la caméra détermine les objets à exclure du rendu de la scène. |
| `OnPreRender()` | Appelé avant le rendu de la scène par une caméra. |
| `OnPostRender()` | Appelé après la fin du rendu par une caméra. |
| `OnRenderImage(source, destination)` | Appelé après la fin du rendu par une caméra, avec ses textures de rendu source et destination. |
| `OnDrawRuntimeGizmos()` | Appelé lorsque le jeu dessine les gizmos en jeu. Les appels de dessin de [DebugAPI](./debug-api) fonctionnent uniquement dans cette fonction. |

### Événements du Canvas [#canvas-events]

| Événement | Description |
| --- | --- |
| `OnCanvasGroupChanged()` | Le `CanvasGroup` change. |
| `OnRectTransformRemoved()` | Le `RectTransform` est retiré. |
| `OnRectTransformDimensionsChange()` | Les dimensions du `RectTransform` changent. |

### Événements d’articulation [#joint-events]

| Événement | Description |
| --- | --- |
| `OnJointBreak(breakForce)` | Une articulation du même GameObject se rompt. |
| `OnJointBreak2D(joint)` | Un `Joint2D` du même GameObject se rompt. |
