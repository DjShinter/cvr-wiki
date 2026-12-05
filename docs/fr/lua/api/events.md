---
title: "Événements"
description: "Rappels Lua pour les événements MonoBehaviour de Unity et les événements du jeu ChilloutVR."
tags: [lua, api, events]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "e488b9d20509"
---

Pour traiter un événement, définissez une fonction globale qui porte son nom. Le jeu l’appellera au moment voulu. Les événements du jeu concernent les joueurs, les avatars, la connexion à l’instance, les props et les changements de mode VR. Le composant `CVRLuaClientBehaviour` transmet les événements Unity uniquement tant qu’il est actif et activé.

Les fonctions d’événement doivent être globales. Un autre script ne peut pas les appeler avec `CallGlobalFunction`.

## Jeu

### Événements de joueur

| Événement | Description |
| --- | --- |
| `OnPlayerJoined(remotePlayer)` <br>(arguments : [Player](player-api#player)) | Appelé lorsqu’un joueur distant rejoint l’instance. |
| `OnPlayerLeft(remotePlayer)`  <br>(arguments : [Player](player-api#player)) | Appelé lorsqu’un joueur distant quitte l’instance. |

### Événements d’avatar

| Événement | Description |
| --- | --- |
| `OnLocalPlayerAvatarLoaded(avatar, localPlayer)` <br>(arguments : [Avatar](avatar-api#avatar) et [Player](player-api#player)) | Appelé au chargement de l’avatar du joueur local. |
| `OnLocalPlayerAvatarClear(avatar, localPlayer)` <br>(arguments : [Avatar](avatar-api#avatar) et [Player](player-api#player)) | Appelé au retrait de l’avatar du joueur local. |
| `OnRemotePlayerAvatarLoaded(avatar, remotePlayer)` <br>(arguments : [Avatar](avatar-api#avatar) et [Player](player-api#player)) | Appelé au chargement de l’avatar d’un joueur distant. |
| `OnRemotePlayerAvatarClear(avatar, remotePlayer)` <br>(arguments : [Avatar](avatar-api#avatar) et [Player](player-api#player)) | Appelé au retrait de l’avatar d’un joueur distant. |

:::note[Coming in public-nightly]
Depuis la version 27128313 (2026-12-03), un avatar distant qui attend la première pose et les paramètres d’avatar du joueur qui le porte reste inactif pendant cette attente. `OnRemotePlayerAvatarLoaded` se déclenche une fois l’attente terminée. Si un jeu complet de paramètres synchronisés arrive entre-temps, le jeu vérifie sa compatibilité avec la structure de synchronisation de l’avatar avant de déclencher l’événement et l’applique uniquement si elle correspond. L’événement ne vous indique donc pas si les paramètres ont été synchronisés.
:::

### Événements d’instance

| Événement | Description |
| --- | --- |
| `OnInstanceConnected()` | Appelé lorsque vous vous connectez à une instance en ligne. |
| `OnInstanceDisconnected()` | Appelé lorsque vous vous déconnectez d’une instance en ligne. |
| `OnInstanceConnectionLost()` | Appelé lorsque vous perdez la connexion à une instance en ligne. |
| `OnInstanceConnectionRecovered()` | Appelé lorsque la connexion à l’instance se rétablit. |

### Événements de prop

| Événement | Description |
| --- | --- |
| `OnSpawnableCreated(spawnable, spawner)` <br>(arguments : [Spawnable](spawnable-api#spawnable) et [Player](player-api#player)) | Appelé lorsqu’un prop apparaît. |
| `OnSpawnableDestroyed(spawnable, spawner)` <br>(arguments : [Spawnable](spawnable-api#spawnable) et [Player](player-api#player)) | Appelé lorsqu’un prop est supprimé. |

### Événements de changement de mode VR

| Événement | Description |
| --- | --- |
| `OnPreVRModeSwitch(switchingToXR : bool)` | Appelé à l’image qui précède l’initialisation des chargeurs XR. Le changement de mode peut encore échouer. |
| `OnPostVRModeSwitch(switchingToXR: bool)` | Appelé à l’image qui suit l’initialisation des chargeurs XR. Le changement de mode a alors réussi. |
| `OnFailedVRModeSwitch(switchingToXR: bool)` | Appelé à l’image qui suit l’échec du changement de mode. |

## Unity

Votre script Lua reçoit la plupart des événements MonoBehaviour de Unity. Pour les traiter, définissez des fonctions portant les noms ci-dessous.

### Événements généraux

| Événement | Description |
| --- | --- |
| `Awake()` | Appelé lors du chargement d’une instance de script activée. |
| `Start()` | Appelé à l’image où le script est activé, avant le premier appel à une méthode `Update`. |
| `Update()` | Appelé à chaque image si le script est activé. |
| `FixedUpdate()` | Appelé lors des calculs de physique. |
| `LateUpdate()` | Appelé à chaque image si le script est activé. |
| `OnEnable()` | Appelé lorsque l’objet devient actif et que le composant est activé. |
| `OnDisable()` | Appelé lorsque le script est désactivé. |
| `OnDestroy()` | Appelé lorsque le script est détruit. |

:::note
ChilloutVR règle `UnityEngine.Time.fixedDeltaTime` en fonction de la fréquence de rafraîchissement du casque en OpenXR ou, hors OpenXR, de la fréquence d’images cible. La fréquence utilisée reste comprise entre 30 Hz et 144 Hz. La cadence de la simulation physique dépend donc de la configuration du joueur.
:::

### Événements exécutés après les mises à jour

| Événement | Description |
| --- | --- |
| `OnPostFixedUpdate()` | Fonctionne comme `FixedUpdate()`, mais s’exécute après tous les autres événements `FixedUpdate()` de Unity. |
| `OnPostUpdate()` | Fonctionne comme `Update()`, mais s’exécute après tous les autres événements `Update()` de Unity. |
| `OnPostLateUpdate()` | Fonctionne comme `LateUpdate()`, mais s’exécute après tous les autres événements `LateUpdate()` de Unity. |

### Événements de collision

| Événement | Description |
| --- | --- |
| `OnCollisionEnter(collision)` | Appelé lorsque ce Collider ou Rigidbody entre en contact avec un autre Rigidbody ou Collider. |
| `OnCollisionStay(collision)` | Appelé une fois par image pour chaque Collider ou Rigidbody qui touche un autre Collider ou Rigidbody. |
| `OnCollisionExit(collision)` | Appelé lorsque ce Collider ou Rigidbody cesse de toucher un autre Rigidbody ou Collider. |
| `OnCollisionEnter2D(collision)` | Appelé quand un Collider entre en contact avec celui de cet objet (physique 2D uniquement). |
| `OnCollisionStay2D(collision)` | Appelé à chaque image tant que le Collider d’un autre objet touche celui de cet objet (physique 2D uniquement). |
| `OnCollisionExit2D(collision)` | Appelé quand le Collider d’un autre objet cesse de toucher celui de cet objet (physique 2D uniquement). |
| `OnControllerColliderHit(hit)` | Appelé quand un `CharacterController` de cet objet heurte un collider pendant son déplacement. |

### Événements de déclenchement

| Événement | Description |
| --- | --- |
| `OnTriggerEnter(other)` | Appelé quand un GameObject entre en collision avec un autre GameObject. |
| `OnTriggerStay(other)` | Appelé une fois par pas de simulation physique pour chaque collider qui touche le collider de déclenchement. |
| `OnTriggerExit(other)` | Appelé lorsque l’autre collider cesse de toucher le collider de déclenchement. |
| `OnTriggerEnter2D(collision)` | Appelé quand un autre objet pénètre dans un collider de déclenchement rattaché à cet objet (physique 2D uniquement). |
| `OnTriggerStay2D(collision)` | Appelé à chaque image tant qu’un autre objet se trouve dans un collider de déclenchement rattaché à cet objet (physique 2D uniquement). |
| `OnTriggerExit2D(collision)` | Appelé quand un autre objet quitte un collider de déclenchement rattaché à cet objet (physique 2D uniquement). |

### Événements de souris

| Événement | Description |
| --- | --- |
| `OnMouseDown()` | Appelé quand vous appuyez sur le bouton de la souris alors que le pointeur survole le Collider. |
| `OnMouseDrag()` | Appelé quand vous cliquez sur un Collider et maintenez le bouton de la souris enfoncé. |
| `OnMouseEnter()` | Appelé quand le pointeur de la souris entre dans le Collider. |
| `OnMouseExit()` | Appelé quand le pointeur de la souris quitte le Collider. |
| `OnMouseOver()` | Appelé à chaque image tant que le pointeur de la souris survole le Collider. |
| `OnMouseUp()` | Appelé quand vous relâchez le bouton de la souris. |
| `OnMouseUpAsButton()` | Appelé quand vous relâchez le bouton de la souris au-dessus du Collider sur lequel vous avez cliqué. |

### Événements de l’application

| Événement | Description |
| --- | --- |
| `OnApplicationQuit()` | Appelé avant la fermeture de l’application. |
| `OnApplicationPause(pause)` | Appelé quand l’application se met en pause ou reprend en perdant ou en retrouvant le focus. |
| `OnApplicationFocus(focus)` | Appelé quand le jeu obtient ou perd le focus. |

### Événements d’Animator

| Événement | Description |
| --- | --- |
| `OnAnimatorMove()` | Appelé lors d’un déplacement de l’`Animator`. |
| `OnAnimatorIK(layerIndex)` | Appelé pour préparer la cinématique inverse (IK) de l’animation. |
| `OnStateMachineEnter(animator, stateInfo, layerIndex)` | Appelé à l’entrée dans un état d’Animator doté d’un `StateMachineCallbackSender` du CCK qui cible ce script. |
| `OnStateMachineExit(animator, stateInfo, layerIndex)` | Appelé à la sortie de cet état. |

`StateMachineCallbackSender` trouve le script destinataire à partir d’un chemin relatif à l’Animator. Sur les avatars distants et les props qu’un autre joueur a fait apparaître, il transmet le rappel uniquement si son option `localOnly` est désactivée.

### Événements de particules

| Événement | Description |
| --- | --- |
| `OnParticleCollision(other)` | Appelé quand une particule heurte un Collider. |
| `OnParticleSystemStopped()` | Appelé lorsque toutes les particules du système ont disparu et qu’aucune nouvelle particule ne sera émise. |
| `OnParticleTrigger()` | Appelé lorsque des particules d’un Particle System remplissent les conditions du module Trigger. |
| `OnParticleUpdateJobScheduled()` | Appelé quand la tâche de mise à jour intégrée d’un Particle System a été planifiée. |

### Événements de Transform

| Événement | Description |
| --- | --- |
| `OnTransformParentChanged()` | Appelé lorsqu’un parent direct ou indirect du Transform change. |
| `OnTransformChildrenChanged()` | Appelé lorsque la liste des enfants du Transform change. |
| `OnBeforeTransformParentChanged()` | Appelé avant le changement de parent du Transform. |

### Événements de rendu

| Événement | Description |
| --- | --- |
| `OnBecameVisible()` | Appelé lorsque le renderer devient visible pour au moins une caméra. |
| `OnBecameInvisible()` | Appelé lorsque le renderer cesse d’être visible pour toutes les caméras. |
| `OnWillRenderObject()` | Appelé pour chaque caméra si l’objet est visible et ne fait pas partie de l’interface. |
| `OnRenderObject()` | Appelé après que la caméra a effectué le rendu de la scène. |
| `OnPreCull()` | Appelé avant qu’une caméra exclue les objets hors de son champ. |
| `OnPreRender()` | Appelé avant qu’une caméra effectue le rendu de la scène. |
| `OnPostRender()` | Appelé après qu’une caméra a terminé le rendu de la scène. |
| `OnRenderImage(source, destination)` | Appelé après la fin du rendu d’une caméra. Vous pouvez alors modifier l’image finale de la Camera. |
| `OnDrawRuntimeGizmos()` | Appelé lorsque le jeu dessine les gizmos en jeu. Les appels de dessin de [DebugAPI](./debug-api) fonctionnent uniquement dans ce rappel. |

### Événements de Canvas

| Événement | Description |
| --- | --- |
| `OnCanvasGroupChanged()` | Appelé lorsque le CanvasGroup change. |
| `OnRectTransformRemoved()` | Appelé lorsque le RectTransform est retiré. |
| `OnRectTransformDimensionsChange()` | Appelé lorsque les dimensions du RectTransform changent. |

### Événements d’articulation

| Événement | Description |
| --- | --- |
| `OnJointBreak(breakForce)` | Appelé lorsqu’une articulation rattachée au même GameObject se rompt. |
| `OnJointBreak2D(joint)` | Appelé lorsqu’un `Joint2D` rattaché au même GameObject se rompt. |