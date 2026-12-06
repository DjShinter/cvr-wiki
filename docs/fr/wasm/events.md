---
title: Événements
description: Événements Unity et CVR qu’un WasmBehaviour peut traiter, notamment en physique et en rendu, événements jamais transmis et ordre d’exécution des scripts.
tags: [wasm, events]
source: "WasmScripting.Enums (Assembly-CSharp.dll)"
sourceHash: "144d11c680da"
---

Un WasmBehaviour ne reçoit que les événements pour lesquels il définit une méthode d’instance portant le nom de l’événement dans l’énumération `UnityEvents` ou `GameEvents`. Le CCK repère ces méthodes par réflexion à la compilation. Six événements Unity ont une implémentation vide et ne se déclenchent donc jamais. CVR ajoute des événements de fin de phase (`PostUpdate`, `PostLateUpdate`, `PostFixedUpdate`) qui interviennent une fois que tous les scripts Unity et CVR ont terminé la phase correspondante.

## Détection des événements [#how-detection-works]

Lors de la compilation par le CCK, `WasmBuildProcessor.ScanForUnityEvents` et `ScanForGameEvents` passent en revue les valeurs des énumérations `UnityEvents` et `GameEvents` pour rechercher les méthodes du même nom.

```csharp
foreach (UnityEvents flag in Enum.GetValues(typeof(UnityEvents))) {
    MethodInfo method = scriptType.GetMethod(flag.ToString(),
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    unityEvents = WasmEventUtils.SetEvent(unityEvents, flag, method != null);
}
```

Cet extrait de `WasmBuildProcessor` (`ScanForUnityEvents`, `ScanForGameEvents`) illustre une limite signalée par un TODO dans le code. Le processeur se fonde uniquement sur le nom de la méthode, qu’elle soit publique ou privée, sans vérifier les types de ses paramètres. Une méthode peut donc porter le bon nom et recevoir en jeu des arguments incompatibles avec ses paramètres. Reprenez exactement les signatures ci-dessous.

Pour chaque comportement, le masque de bits dans `WasmBehaviourInfo.definedEvents` indique les événements détectés. Le champ `definedGameEvents` de chaque comportement sur la racine de contenu contribue à l’ensemble enregistré dans `WasmVMAnchor.definedGameEvents`. À l’initialisation de la VM, `WasmVM.InitializeEvents` s’abonne seulement aux délégués `WasmGameEvents` qui correspondent à cet ensemble, tandis que `WasmRuntimeBehaviour` n’ajoute de composants `BaseEventForwarder` (`OnAnimatorIKForwarder`, `OnRenderImageForwarder`, etc.) que pour les événements Unity implémentés par le comportement. Les événements inutilisés n’entraînent donc aucun coût en jeu.

## Événements du cycle de vie Unity [#unity-lifecycle-events]

| Événement | Signature | Notes |
| --- | --- | --- |
| `Awake` | `void Awake()` | Avant `Start`. |
| `Start` | `void Start()` | Après la restauration de l’état sérialisé. |
| `Update` | `void Update()` | À chaque image. |
| `LateUpdate` | `void LateUpdate()` | Après les animations. |
| `FixedUpdate` | `void FixedUpdate()` | Pas de simulation physique. Dans CVR, `Time.fixedDeltaTime` s’ajuste à la fréquence de rafraîchissement de l’écran (de 30 à 144 Hz). La cadence varie, avec un pas de temps régulier pour une fréquence donnée. |
| `OnEnable` | `void OnEnable()` | À l’activation du comportement. |
| `OnDisable` | `void OnDisable()` | À la désactivation du comportement. |
| `OnDestroy` | `void OnDestroy()` | Avant la destruction du comportement. |
| `OnBeforeSerialize` | `void OnBeforeSerialize()` | Avant la capture de l’état. |
| `OnAfterDeserialize` | `void OnAfterDeserialize()` | Après la restauration de l’état. |

### Événements de fin de phase [#post-phase-events]

| Événement | Signature | Description |
| --- | --- | --- |
| `PostUpdate` | `void PostUpdate()` | Après tous les appels à `Update` de Unity et des scripts de la scène. |
| `PostLateUpdate` | `void PostLateUpdate()` | Après tous les appels à `LateUpdate`, y compris ceux d’Avatar IK (local) et de Network IK. C’est le meilleur moment pour relever la pose finale d’un joueur. |
| `PostFixedUpdate` | `void PostFixedUpdate()` | Après tous les appels à `FixedUpdate`. |

Ces événements propres à CVR permettent à un script WASM d’intervenir une fois tous les autres traitements de la phase terminés. La section [Ordre d’exécution](#execution-order) précise comment le chargement des scènes en mode additif influe sur ce fonctionnement.

## Événements de physique [#physics-events]

| Événement | Signature | Notes |
| --- | --- | --- |
| `OnTriggerEnter` | `void OnTriggerEnter(Collider other)` | Déclencheur 3D. `other` désigne le collider qui entre. |
| `OnTriggerStay` | `void OnTriggerStay(Collider other)` | À chaque image tant que le collider reste dans le volume. |
| `OnTriggerExit` | `void OnTriggerExit(Collider other)` | |
| `OnTriggerEnter2D` | `void OnTriggerEnter2D(Collider2D other)` | Variante 2D. |
| `OnTriggerStay2D` | `void OnTriggerStay2D(Collider2D other)` | |
| `OnTriggerExit2D` | `void OnTriggerExit2D(Collider2D other)` | |
| `OnCollisionEnter` | `void OnCollisionEnter(Collision c)` | Contact entre colliders solides en 3D. |
| `OnCollisionStay` | `void OnCollisionStay(Collision c)` | |
| `OnCollisionExit` | `void OnCollisionExit(Collision c)` | |
| `OnCollisionEnter2D` | `void OnCollisionEnter2D(Collision2D c)` | Variante 2D. |
| `OnCollisionStay2D` | `void OnCollisionStay2D(Collision2D c)` | |
| `OnCollisionExit2D` | `void OnCollisionExit2D(Collision2D c)` | |
| `OnParticleTrigger` | `void OnParticleTrigger()` | |
| `OnParticleCollision` | `void OnParticleCollision(GameObject other)` | |
| `OnControllerColliderHit` | `void OnControllerColliderHit(ControllerColliderHit hit)` | Contrôleur de personnage. |
| `OnJointBreak` | `void OnJointBreak(float breakForce)` | |
| `OnJointBreak2D` | `void OnJointBreak2D(Joint2D brokenJoint)` | |

## Événements de rendu [#rendering-events]

| Événement | Signature |
| --- | --- |
| `OnBecameVisible` | `void OnBecameVisible()` |
| `OnBecameInvisible` | `void OnBecameInvisible()` |
| `OnPreCull` | `void OnPreCull()` |
| `OnPreRender` | `void OnPreRender()` |
| `OnPostRender` | `void OnPostRender()` |
| `OnRenderObject` | `void OnRenderObject()` |
| `OnWillRenderObject` | `void OnWillRenderObject()` |
| `OnRenderImage` | `void OnRenderImage(RenderTexture src, RenderTexture dst)` |

## Événements de la souris [#mouse-events]

| Événement | Signature |
| --- | --- |
| `OnMouseEnter` | `void OnMouseEnter()` |
| `OnMouseOver` | `void OnMouseOver()` |
| `OnMouseExit` | `void OnMouseExit()` |
| `OnMouseDown` | `void OnMouseDown()` |
| `OnMouseUp` | `void OnMouseUp()` |
| `OnMouseUpAsButton` | `void OnMouseUpAsButton()` |
| `OnMouseDrag` | `void OnMouseDrag()` |

Bien que le CCK reconnaisse ces noms, la version actuelle du jeu ne transmet ces événements pour aucun type de contenu, que ce soit en mode bureau ou en VR. Unity transmet les messages `OnMouse*` aux seuls composants qui les implémentent. Or le composant `WasmScripting.WasmRuntimeBehaviour` dans `Assembly-CSharp.dll` ne les implémente pas et ne dispose d’aucun relais pour les recevoir. Pour traiter les clics, lisez `CVRInput.InteractRight` et `CVRInput.GripRight`, puis lancez un rayon depuis le point de vue, comme l’explique le [Guide des scripts de props](prop-scripting.md#raycasting-from-a-prop). Le traitement des clics peut également passer par un composant `CVRInteractable` ou un composant d’interface `Button` qui appelle une méthode marquée `[ExternallyVisible]` (voir [Redirection des événements Unity](unity-events-rewiring.md)).

## Événements d’animation, d’audio et de Transform [#animation-audio-and-transform-events]

| Événement | Signature |
| --- | --- |
| `OnAnimatorMove` | `void OnAnimatorMove()` |
| `OnAnimatorIK` | `void OnAnimatorIK(int layerIndex)` |
| `OnAudioFilterRead` | `void OnAudioFilterRead(float[] data, int channels)` |
| `OnTransformChildrenChanged` | `void OnTransformChildrenChanged()` |
| `OnTransformParentChanged` | `void OnTransformParentChanged()` |

## Événements liés aux joueurs [#player-events]

Lorsqu’un joueur traverse un volume de déclenchement ou heurte un objet sous la racine de contenu du script, l’événement correspondant ne transmet qu’un argument, le joueur lui-même. Il ne précise donc ni quel volume le joueur a traversé ni quel collider il a heurté. Pour identifier le déclencheur ou le collider en cause, utilisez l’événement Unity `OnTriggerEnter(Collider)` sur le GameObject qui porte le déclencheur voulu, puis filtrez les colliders pour ne retenir que ceux des joueurs.

| Événement | Signature |
| --- | --- |
| `OnPlayerJoined` | `void OnPlayerJoined(Player player)` |
| `OnPlayerLeft` | `void OnPlayerLeft(Player player)` |
| `OnPlayerRespawned` | `void OnPlayerRespawned(Player player)` |
| `OnPlayerTriggerEnter` | `void OnPlayerTriggerEnter(Player player)` |
| `OnPlayerTriggerStay` | `void OnPlayerTriggerStay(Player player)` |
| `OnPlayerTriggerExit` | `void OnPlayerTriggerExit(Player player)` |
| `OnPlayerCollisionEnter` | `void OnPlayerCollisionEnter(Player player)` |
| `OnPlayerCollisionStay` | `void OnPlayerCollisionStay(Player player)` |
| `OnPlayerCollisionExit` | `void OnPlayerCollisionExit(Player player)` |

## Événements liés aux props [#prop-events]

Ces événements transmettent la référence `Prop` ainsi que le `Collider` ou la `Collision` fournis par Unity, ce qui permet de distinguer les volumes de déclenchement qu’un même prop traverse dans le contenu.

| Événement | Signature |
| --- | --- |
| `OnPropSpawned` | `void OnPropSpawned(Prop prop)` |
| `OnPropDespawned` | `void OnPropDespawned(Prop prop)` |
| `OnPropTriggerEnter` | `void OnPropTriggerEnter(Prop prop, Collider other)` |
| `OnPropTriggerStay` | `void OnPropTriggerStay(Prop prop, Collider other)` |
| `OnPropTriggerExit` | `void OnPropTriggerExit(Prop prop, Collider other)` |
| `OnPropCollisionEnter` | `void OnPropCollisionEnter(Prop prop, Collision c)` |
| `OnPropCollisionStay` | `void OnPropCollisionStay(Prop prop, Collision c)` |
| `OnPropCollisionExit` | `void OnPropCollisionExit(Prop prop, Collision c)` |

## Événements liés aux portails [#portal-events]

| Événement | Signature |
| --- | --- |
| `OnPortalCreated` | `void OnPortalCreated(Portal portal)` |
| `OnPortalDestroyed` | `void OnPortalDestroyed(Portal portal)` |

## Événements réseau [#networking-events]

| Événement | Signature | Notes |
| --- | --- | --- |
| `OnInstanceOwnerChange` | `void OnInstanceOwnerChange(Player newOwner)` | Le serveur de jeu signale un changement de propriétaire dans une mise à jour de ses informations (`GSInfoHandler.OnGSInfoUpdate`). L’événement est transmis via `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)`. Il se déclenche uniquement lors d’un changement. Dans la version actuelle du jeu, `Networking.GetInstanceOwner()` ne renvoie aucun joueur réel. Le script ne peut donc déterminer le propriétaire qu’au premier changement. Pour choisir ou transférer l’autorité, utilisez la méthode du plus petit identifiant réseau décrite dans [Réseau](networking.md#authority-patterns). |
| `OnInputReady` | `void OnInputReady()` | Se déclenche à chaque cycle de mise à jour des commandes. L’hôte transmet l’événement via `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)`. Avant l’envoi, il copie le `CVRInputStruct` courant dans la mémoire du module invité. Le jeu récupère les valeurs de remplacement définies par `CVRInput.Set*` pendant cet événement uniquement pour la VM du monde. Voir [CVRInput](api/cvr-input.md). |
| `OnWorldPermissionsChanged` | `void OnWorldPermissionsChanged()` | Se déclenche uniquement sur les VM de monde (`gameObject.scene.buildIndex == -1`). L’appel `CVR_WorldPermissions_OnWorldPermissionsChanged(marshalStructPtr)` reçoit un seul argument. Les autres événements reçoivent une liste de comportements. Le module invité transmet l’événement à chaque comportement qui définit la méthode. |

La détection par nom ne couvre pas `OnReceiveMessage`. Abonnez-vous explicitement à cet événement.

```csharp
void Start()
{
    Networking.OnReceiveMessage += HandleNetMessage;
}

void OnDestroy()
{
    Networking.OnReceiveMessage -= HandleNetMessage;
}

private void HandleNetMessage(Player sender, Span<byte> message)
{
    // parse and act
}
```

L’hôte transmet les blocs de données reçus à l’export `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` du module invité (`WasmVM.CallOnReceiveMessage`), puis l’adaptateur appelle le délégué de l’exemple. La page [Réseau](networking.md) détaille le traitement des messages.

## Événements explicitement désactivés [#explicitly-disallowed-events]

`OnServerInitialized()`, `OnConnectedToServer()`, `OnGUI()`, `OnApplicationQuit()`, `OnApplicationFocus(bool)` et `OnApplicationPause(bool)` ont une implémentation vide dans `WasmScripting.WasmBehaviour`, sous `#if !CVR_SCRIPTING_ENVIRONMENT`. Unity compile ces méthodes, mais le jeu ne transmet jamais les événements correspondants, si bien que les définir ne change rien en jeu. Utilisez plutôt `OnEnable`, `OnDisable` et `OnDestroy` pour intervenir aux étapes du cycle de vie.

## Ordre d’exécution [#execution-order]

### `[DefaultExecutionOrder]` [#defaultexecutionorder]

L’attribut n’a aucun effet sur l’ordre d’exécution des scripts par rapport à Unity ou aux autres systèmes de CVR. Pour chaque phase de mise à jour et pour chaque événement de jeu destiné à toute la VM, l’hôte réunit dans un seul appel les références de tous les comportements actifs, issues d’un ensemble non ordonné. L’ordre d’exécution au sein d’une même VM relève donc de l’environnement d’exécution du module invité, qui ne figure pas dans les sources de référence. Évitez de faire dépendre la logique de cet ordre. Si un comportement doit précéder un autre, faites en sorte que le premier appelle directement le second.

### Événements de fin de phase et chargement additif [#post-phase-events-and-additive-scenes]

Unity applique l’ordre d’exécution à l’échelle de chaque scène. Lorsque plusieurs scènes sont chargées en mode additif, chacune exécute la phase entière avant que la scène suivante n’entame cette même phase.

| Ordre | Scène | Exécution |
| --- | --- | --- |
| 1 | Scène du monde (active) | `FixedUpdate`, puis `Update`, puis `LateUpdate` |
| 2 | Scène des avatars distants, des props et des portails (additive) | `FixedUpdate`, puis `Update`, puis `LateUpdate` |
| 3 | Avatar local et `CVRFrameDriver` | `FixedUpdate` déclenche `PostFixedUpdate` pour chaque abonné dans l’ordre d’abonnement, `Update` déclenche `PostUpdate` et `LateUpdate` déclenche `PostLateUpdate` |

Pour relever la pose finale d’un joueur, utilisez `PostLateUpdate`. C’esc’est le seul événement qui intervient une fois qu’Avatar IK (local) et Network IK ont tous deux été appliqués. Les événements de fin de phase conviennent aussi pour mettre à jour un état partagé qu’une autre scène lira à l’image suivante.

La plupart des scripts fonctionnent indépendamment de cet ordre. Pour un script qui en dépend, consultez également la [documentation Unity sur l’ordre d’exécution](https://docs.unity3d.com/Manual/ExecutionOrder.html).

## Événements de script accessibles depuis l’interface avec UnityEvent [#script-defined-events-reachable-from-unityevent-ui-bindings]

Un appel persistant associé à un `UnityEvent`, par exemple `Button.onClick` ou `Slider.onValueChanged`, peut cibler toute méthode publique d’un `WasmBehaviour`. À la compilation, le CCK redirige cet appel vers `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`, qui invoque à son tour un export `scripting_call_trigger_script_event*`. Le tableau ci-dessous indique les types d’arguments pris en charge. La page [Redirection des événements Unity](unity-events-rewiring.md) détaille le mécanisme.

| Type | Méthode d’écriture | Déclencheur |
| --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject("Method")` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt("Method")` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat("Method")` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString("Method")` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool("Method")` |

Si l’appel persistant ne comporte aucun argument, le CCK le remplace par `TriggerScriptEvent("Method")`.

## Sources de référence [#source]

| Source | Contenu |
| --- | --- |
| `UnityEvents` | Énumération de type long avec `[Flags]` et 47 indicateurs, à raison d’un bit par événement Unity. |
| `GameEvents` | Énumération de type long avec `[Flags]` et 22 indicateurs, à raison d’un bit par événement de jeu de CVR. |
| `ScriptEvent` | Énumération `int` sans indicateurs, dont les valeurs sont transmises à `scripting_call_event`. Les identifiants Unity vont de 0 à 49 et ceux du jeu de 200 à 221. |
| `WasmRuntimeBehaviour` | Rappels du `MonoBehaviour` Unity qui transmettent les événements à la VM. |
| `WasmVM` | `InitializeEvents`, méthodes `Call*` propres à chaque événement, `CallGlobalOnPlayerEvent`, `CallOnReceiveMessage`, `CallOnWorldPermissionsChanged`. |

Les classes `*Forwarder` de `WasmScripting.Proxies` servent de relais côté moteur pour neuf événements Unity (`OnAnimatorIK`, `OnAnimatorMove`, `OnAudioFilterRead`, `OnCollisionStay`, `OnParticleCollision`, `OnRenderImage`, `OnRenderObject`, `OnTriggerStay`, `OnWillRenderObject`). Le composant `WasmRuntimeBehaviour` installe ces relais au besoin.

## Pages connexes [#related]

La page [Cycle de vie à l’exécution](runtime-lifecycle.md) indique où la VM recherche l’export de chaque événement, et la page [Autorisations](permissions.md) explique pourquoi un appel à une liaison lors du traitement d’un événement peut lever `WasmAccessDeniedException`. La page [Redirection des événements Unity](unity-events-rewiring.md) décrit comment relier les éléments de l’interface aux méthodes d’un script. Le coût des appels effectués lors du traitement d’un événement est détaillé dans [Performances](performance.md).
