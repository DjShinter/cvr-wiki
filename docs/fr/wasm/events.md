---
title: Événements
description: Événements Unity, de physique, de rendu et de jeu de CVR qu’un WasmBehaviour peut traiter, événements jamais envoyés et ordre d’exécution.
tags: [wasm, events]
source: "WasmScripting.Enums (Assembly-CSharp.dll)"
sourceHash: "144d11c680da"
---

Un WasmBehaviour reçoit un événement s’il possède une méthode d’instance dont le nom correspond à une valeur de l’énumération `UnityEvents` ou `GameEvents`. À la compilation, le CCK repère ces méthodes par réflexion. Votre script reçoit uniquement les événements qu’il définit. Six événements Unity ont une implémentation vide et ne se déclenchent jamais. CVR ajoute des événements de fin de phase (`PostUpdate`, `PostLateUpdate`, `PostFixedUpdate`) qui s’exécutent quand tous les scripts Unity et CVR ont terminé la phase correspondante.

## Détection des événements

À la compilation, `WasmBuildProcessor.ScanForUnityEvents` et `ScanForGameEvents` parcourent les énumérations `UnityEvents` et `GameEvents` et recherchent une méthode pour chaque nom.

```csharp
foreach (UnityEvents flag in Enum.GetValues(typeof(UnityEvents))) {
    MethodInfo method = scriptType.GetMethod(flag.ToString(),
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    unityEvents = WasmEventUtils.SetEvent(unityEvents, flag, method != null);
}
```

Ce code provient de `WasmBuildProcessor` (`ScanForUnityEvents`, `ScanForGameEvents`). La recherche se fait uniquement par nom, une limite signalée dans le code par un TODO. Le processeur détecte les méthodes publiques comme privées, sans vérifier les types de leurs paramètres. Une méthode portant le bon nom peut donc recevoir des arguments incompatibles en jeu si ses paramètres diffèrent. Utilisez exactement les signatures ci-dessous.

Le masque de bits des événements détectés est conservé dans `WasmBehaviourInfo.definedEvents` pour chaque comportement. Les `definedGameEvents` de tous les comportements de la racine de contenu sont regroupés dans `WasmVMAnchor.definedGameEvents`. À l’initialisation de la VM, `WasmVM.InitializeEvents` s’abonne uniquement aux délégués `WasmGameEvents` de cet ensemble. `WasmRuntimeBehaviour` ajoute des composants `BaseEventForwarder` (`OnAnimatorIKForwarder`, `OnRenderImageForwarder`, etc.) uniquement pour les événements Unity que le comportement implémente. Un événement inutilisé ne coûte rien en jeu.

## Événements du cycle de vie Unity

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

### Événements de fin de phase

| Événement | Signature | Description |
| --- | --- | --- |
| `PostUpdate` | `void PostUpdate()` | Après tous les appels à `Update` de Unity et des scripts de la scène. |
| `PostLateUpdate` | `void PostLateUpdate()` | Après tous les appels à `LateUpdate`, y compris ceux d’Avatar IK (local) et de Network IK. C’est le meilleur moment pour relever la pose finale d’un joueur. |
| `PostFixedUpdate` | `void PostFixedUpdate()` | Après tous les appels à `FixedUpdate`. |

Ces événements propres à CVR permettent à un script WASM d’intervenir à la toute fin d’une phase. Le cas particulier des scènes chargées en mode additif est décrit dans [Ordre d’exécution](#execution-order).

## Événements de physique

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

## Événements de rendu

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

## Événements de souris

| Événement | Signature |
| --- | --- |
| `OnMouseEnter` | `void OnMouseEnter()` |
| `OnMouseOver` | `void OnMouseOver()` |
| `OnMouseExit` | `void OnMouseExit()` |
| `OnMouseDown` | `void OnMouseDown()` |
| `OnMouseUp` | `void OnMouseUp()` |
| `OnMouseUpAsButton` | `void OnMouseUpAsButton()` |
| `OnMouseDrag` | `void OnMouseDrag()` |

Le CCK reconnaît ces noms. La version actuelle du jeu n’envoie jamais ces événements, quel que soit le type de contenu, en mode bureau comme en VR. Unity transmet les messages `OnMouse*` uniquement aux composants qui les implémentent. Dans le jeu, `WasmScripting.WasmRuntimeBehaviour` (dans `Assembly-CSharp.dll`) n’en implémente aucun et ne dispose d’aucun relais pour ces événements. Pour traiter les clics, lisez `CVRInput.InteractRight` et `CVRInput.GripRight`, puis lancez un rayon depuis le point de vue (voir le [Guide des scripts de props](prop-scripting.md#raycasting-from-a-prop)). Vous pouvez aussi utiliser un `CVRInteractable` ou un `Button` d’interface qui appelle une méthode `[ExternallyVisible]` (voir [Redirection des événements Unity](unity-events-rewiring.md)).

## Événements d’animation, d’audio et de Transform

| Événement | Signature |
| --- | --- |
| `OnAnimatorMove` | `void OnAnimatorMove()` |
| `OnAnimatorIK` | `void OnAnimatorIK(int layerIndex)` |
| `OnAudioFilterRead` | `void OnAudioFilterRead(float[] data, int channels)` |
| `OnTransformChildrenChanged` | `void OnTransformChildrenChanged()` |
| `OnTransformParentChanged` | `void OnTransformParentChanged()` |

## Événements liés aux joueurs

Ces événements se déclenchent chaque fois qu’un joueur traverse un volume de déclenchement ou entre en collision avec un objet sous la racine de contenu du script. Ils reçoivent un seul argument, le joueur, sans indiquer le déclencheur ou le collider en cause. Pour identifier ce dernier, utilisez l’événement Unity `OnTriggerEnter(Collider)` sur le GameObject du déclencheur et filtrez les colliders pour ne garder que ceux des joueurs.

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

## Événements liés aux props

Ces événements transmettent à la fois la référence `Prop` et le `Collider` ou la `Collision` Unity. Vous pouvez ainsi distinguer les volumes de déclenchement traversés par un même prop dans votre contenu.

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

## Événements liés aux portails

| Événement | Signature |
| --- | --- |
| `OnPortalCreated` | `void OnPortalCreated(Portal portal)` |
| `OnPortalDestroyed` | `void OnPortalDestroyed(Portal portal)` |

## Événements réseau

| Événement | Signature | Notes |
| --- | --- | --- |
| `OnInstanceOwnerChange` | `void OnInstanceOwnerChange(Player newOwner)` | Le serveur de jeu signale un changement de propriétaire dans une mise à jour de ses informations (`GSInfoHandler.OnGSInfoUpdate`). L’événement est transmis via `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)`. Il se déclenche uniquement lors d’un changement. Dans la version actuelle du jeu, `Networking.GetInstanceOwner()` ne renvoie aucun joueur réel. Le script ne peut donc déterminer le propriétaire qu’au premier changement. Pour choisir ou transférer l’autorité, utilisez la méthode du plus petit identifiant réseau décrite dans [Réseau](networking.md#authority-patterns). |
| `OnInputReady` | `void OnInputReady()` | Se déclenche à chaque cycle de mise à jour des commandes. L’hôte transmet l’événement via `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)`. Avant l’envoi, il copie le `CVRInputStruct` courant dans la mémoire du module invité. Le jeu récupère les valeurs de remplacement définies par `CVRInput.Set*` pendant cet événement uniquement pour la VM du monde. Voir [CVRInput](api/cvr-input.md). |
| `OnWorldPermissionsChanged` | `void OnWorldPermissionsChanged()` | Se déclenche uniquement sur les VM de monde (`gameObject.scene.buildIndex == -1`). L’appel `CVR_WorldPermissions_OnWorldPermissionsChanged(marshalStructPtr)` reçoit un seul argument. Les autres événements reçoivent une liste de comportements. Le module invité transmet l’événement à chaque comportement qui définit la méthode. |

Abonnez-vous directement à `OnReceiveMessage`, car cet événement échappe à la détection par nom.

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

L’hôte transmet les blocs de données entrants à l’export du module invité `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` (`WasmVM.CallOnReceiveMessage`). L’adaptateur appelle ensuite le délégué ci-dessus. La page [Réseau](networking.md) décrit la suite.

## Événements explicitement désactivés

`OnServerInitialized()`, `OnConnectedToServer()`, `OnGUI()`, `OnApplicationQuit()`, `OnApplicationFocus(bool)` et `OnApplicationPause(bool)` ont une implémentation vide dans `WasmScripting.WasmBehaviour`, sous `#if !CVR_SCRIPTING_ENVIRONMENT`. Ils compilent dans Unity et ne sont jamais envoyés en jeu. Les définir n’a donc aucun effet. Pour intervenir dans le cycle de vie, utilisez `OnEnable`, `OnDisable` et `OnDestroy`.

## Ordre d’exécution

### `[DefaultExecutionOrder]`

L’attribut ne change jamais le moment où vos scripts s’exécutent par rapport à Unity ou aux autres systèmes de CVR. Pour chaque phase de mise à jour et chaque événement de jeu destiné à toute la VM, l’hôte effectue un seul appel avec les références de tous les comportements actifs, tirées d’un ensemble non ordonné. L’ordre entre les comportements d’une même VM dépend donc de l’environnement d’exécution du module invité, qui ne figure pas dans les sources de référence. Si un comportement doit s’exécuter avant un autre, faites-lui appeler le second directement.

### Événements de fin de phase et scènes additives

Unity gère l’ordre d’exécution scène par scène. Lorsque des scènes sont chargées en mode additif, chacune termine sa phase avant que la suivante ne commence.

| Ordre | Scène | Exécution |
| --- | --- | --- |
| 1 | Scène du monde (active) | `FixedUpdate`, puis `Update`, puis `LateUpdate` |
| 2 | Scène des avatars distants, des props et des portails (additive) | `FixedUpdate`, puis `Update`, puis `LateUpdate` |
| 3 | Avatar local et `CVRFrameDriver` | `FixedUpdate` déclenche `PostFixedUpdate` pour chaque abonné dans l’ordre d’abonnement, `Update` déclenche `PostUpdate` et `LateUpdate` déclenche `PostLateUpdate` |

Pour relever la pose finale d’un joueur, utilisez `PostLateUpdate`. C’est le seul moment où Avatar IK (local) et Network IK ont tous deux été appliqués. Les événements de fin de phase servent aussi à modifier un état partagé qu’une autre scène lira à l’image suivante.

La plupart des scripts peuvent ignorer cet ordre. Si le vôtre en dépend, consultez aussi la [documentation Unity sur l’ordre d’exécution](https://docs.unity3d.com/Manual/ExecutionOrder.html).

## Événements de script accessibles depuis l’interface via UnityEvent

Toute méthode publique d’un `WasmBehaviour` peut servir de cible à un appel persistant `UnityEvent`, par exemple `Button.onClick` ou `Slider.onValueChanged`. À la compilation, le CCK redirige l’appel persistant vers `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`, qui appelle un export `scripting_call_trigger_script_event*`. Consultez [Redirection des événements Unity](unity-events-rewiring.md) pour le détail. Le tableau indique les types d’arguments acceptés.

| Type | Méthode d’écriture | Déclencheur |
| --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject("Method")` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt("Method")` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat("Method")` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString("Method")` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool("Method")` |

Un appel persistant sans argument devient `TriggerScriptEvent("Method")`.

## Source

| Source | Contenu |
| --- | --- |
| `UnityEvents` | Énumération de type long avec `[Flags]` et 47 indicateurs, à raison d’un bit par événement Unity. |
| `GameEvents` | Énumération de type long avec `[Flags]` et 22 indicateurs, à raison d’un bit par événement de jeu de CVR. |
| `ScriptEvent` | Énumération `int` sans indicateurs, dont les valeurs sont transmises à `scripting_call_event`. Les identifiants Unity vont de 0 à 49 et ceux du jeu de 200 à 221. |
| `WasmRuntimeBehaviour` | Rappels du `MonoBehaviour` Unity qui transmettent les événements à la VM. |
| `WasmVM` | `InitializeEvents`, méthodes `Call*` propres à chaque événement, `CallGlobalOnPlayerEvent`, `CallOnReceiveMessage`, `CallOnWorldPermissionsChanged`. |

Les classes `*Forwarder` de `WasmScripting.Proxies` relaient neuf événements Unity côté moteur (`OnAnimatorIK`, `OnAnimatorMove`, `OnAudioFilterRead`, `OnCollisionStay`, `OnParticleCollision`, `OnRenderImage`, `OnRenderObject`, `OnTriggerStay`, `OnWillRenderObject`). `WasmRuntimeBehaviour` ajoute ces relais au besoin.

## Voir aussi

La page [Cycle de vie à l’exécution](runtime-lifecycle.md) indique où la VM recherche l’export de chaque événement. La page [Autorisations](permissions.md) explique pourquoi un appel à une liaison depuis un événement peut lever `WasmAccessDeniedException`. Pour relier des éléments d’interface aux méthodes d’un script, consultez [Redirection des événements Unity](unity-events-rewiring.md). Pour connaître le coût des appels effectués dans ces méthodes, consultez [Performances](performance.md).
