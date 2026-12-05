---
title: Cycle de vie à l’exécution
description: Du chargement du module sur le WasmVMAnchor à sa destruction, en passant par les événements que l’hôte transmet au script WASM de CVR.
tags: [wasm, lifecycle]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a866cb8f0407"
---

Le cycle de vie d’un script commence sur le `WasmVMAnchor` à la racine du contenu, qui contient le `WasmModuleAsset` compilé. Quand le contenu se charge, CVR ajoute un `WasmVM`, charge ou compile le module, l’instancie avec l’éditeur de liens des mondes ou des props, puis appelle `scripting_create_instance` et `scripting_deserialize_instance` pour chaque comportement. L’hôte pilote ensuite le script en appelant les exports `scripting_call_*` pour les événements Unity, les événements physiques et les événements de jeu.

## Étapes

1. Compilation. La [chaîne de compilation](build-pipeline.md) compile votre C# dans `Assets/WasmModule.wasm`, remplace chaque `WasmBehaviour` par un `WasmRuntimeBehaviour` et renseigne le `WasmVMAnchor` (`behaviourInfos`, `moduleAsset`, `definedGameEvents`, `bindingVersion`).
2. Chargement du contenu. `WasmScriptingBridge` intervient à deux endroits. Pour les props et les avatars, la tâche de chargement `SetupWasmOnGameObject` exécute `WasmVM.Setup` avec `WasmManager.PropLinker`. Pour les mondes, `SetupWasmInScene` s’exécute après l’événement de chargement de la scène avec `WasmManager.WorldLinker`, pour tous les `WasmRuntimeBehaviour` recensés pendant le filtrage du monde.
3. Initialisation de la VM. Le module est chargé, le Store est créé et le module est instancié. Les exports d’initialisation sont appelés, puis chaque comportement est créé et désérialisé.
4. Transmission des événements. Les rappels Unity sur `WasmVM` et `WasmRuntimeBehaviour`, ainsi que les événements de jeu de CVR, appellent le module invité.
5. Libération des ressources. `WasmVM.OnDestroy` libère le Store et le Module. À la fermeture du jeu, `WasmManager.OnDestroy` libère les éditeurs de liens, l’Engine et la Config.

Si un monde est traité trop tard (`FilteredInCVRWorldAwake` vaut false), le relais écrit "World processing was done late, WASM will not be available for this world." dans le journal et passe l’initialisation.

## Initialisation de chaque VM

Voici une version abrégée de `WasmVM.Setup` dans `WasmVM`.

```csharp
LoadCachedWasmModule(assetInfo, moduleAsset, out _module);
_store = new Store(WasmManager.Engine);
FillNonLinkedWithEmptyStubs(linker, _store, _module);
MTJobManager.RunOnMainThread("InitializeVM", () => {
    _accessManager = new WasmAccessManager(rootTransform);
    StartEpochTimer();
    _instance = linker.Instantiate(_store, _module);
    _data = new VMData { VM = this, AccessManager = _accessManager,
        Memory = _instance.GetMemory("memory"),
        GuestAlloc = _instance.GetFunction<int, int>("scripting_alloc"),
        GuestRaiseException = _instance.GetAction<int, int, int>("scripting_raise_exception") };
    _instance.GetAction("_initialize")?.Invoke();
    _instance.GetAction("scripting_initialize")?.Invoke();
    // look up scripting_create_instance / scripting_deserialize_instance
    InitializeEvents();
    WasmNetworkManager.RegisterVM(this);
    // CreateInstance for every behaviour, then DeserializeInstance for every behaviour
    StopEpochTimer();
}, true);
```

Pour les props et les avatars, une tâche de chargement en arrière-plan charge le module et fournit les implémentations vides. L’instanciation et tous les appels au module invité s’effectuent sur le thread principal. Toute exception pendant l’initialisation est consignée dans le journal et active `IsCrashed` sur la VM.

### Cache des modules

`LoadCachedWasmModule` calcule l’empreinte FNV-1a des octets du module et cherche une version sérialisée dans le cache du contenu. S’il la trouve, il la charge avec `Module.DeserializeFile`. Sous Wine ou Proton, il utilise `Module.Deserialize` sur un tableau d’octets. Si le module manque ou que la lecture du cache échoue, il compile avec `Module.FromBytes` et écrit le résultat de `module.Serialize()` dans le cache.

### Ajout des implémentations vides

`FillNonLinkedWithEmptyStubs` parcourt les fonctions importées par le module. Pour chaque import absent de l’éditeur de liens, il fournit une implémentation vide qui remet à zéro les emplacements de résultat. Un module de prop peut ainsi se charger même s’il importe une fonction réservée aux mondes, et un module compilé avec un CCK plus récent peut encore s’exécuter sur un client plus ancien.

## Instanciation de chaque comportement

```csharp
long handle = _data.AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true);
_createInstance(handle, behaviour.info.behaviourId);

int state = behaviour.serializationData.MarshalSerializedObject(_data);
_deserializeInstance(handle, state);
```

`behaviourId` est l’indice de la classe du comportement dans le module compilé. `WasmBuildProcessor` trie les classes par empreinte FNV-1a de leur nom et les numérote à partir de 0. Le module invité se sert de cet identifiant pour créer la bonne sous-classe. Si l’un des deux appels déclenche une interruption WASM, la VM écrit "WasmVM threw a trap exception" dans le journal, active `IsCrashed` et désactive le composant `WasmVM`.

Les comportements ajoutés en jeu avec `WasmUtils.AddWasmBehaviour` sont initialisés par `WasmRuntimeBehaviour.LateInitialize`.

## Tableau des exports d’événements

`WasmVM.InitializeEvents` recherche une seule fois les exports suivants du module invité et les garde en cache.

### Cycle de vie Unity

Les événements propres à chaque comportement (`Awake`, `Start`, `OnEnable`, `OnDisable`, `OnDestroy`, événements de rendu ou de souris, etc.) passent par un seul export, `scripting_call_event(handle, scriptEventId)`, où `scriptEventId` provient de `WasmScripting.Enums.ScriptEvent`.

Pour les événements de mise à jour, un seul appel dessert tous les comportements actifs.

| Export du module invité | Appelé depuis |
| --- | --- |
| `scripting_call_update(behavioursPtr, count)` | `WasmVM.Update` |
| `scripting_call_post_update(...)` | `CVRFrameDriver.OnPostUpdate` |
| `scripting_call_late_update(...)` | `WasmVM.LateUpdate` |
| `scripting_call_post_late_update(...)` | `CVRFrameDriver.OnPostLateUpdate` |
| `scripting_call_fixed_update(...)` | `WasmVM.FixedUpdate` |
| `scripting_call_post_fixed_update(...)` | `CVRFrameDriver.OnPostFixedUpdate` |

`behavioursPtr` pointe vers un tableau `long[count]` de références aux comportements. L’hôte alloue ce tableau dans la mémoire du module invité à chaque appel.

### Physique

| Export du module invité | Événement |
| --- | --- |
| `scripting_call_on_collision_enter(handle, collisionHandle)` | `OnCollisionEnter` |
| `scripting_call_on_collision_stay(handle, collisionHandle)` | `OnCollisionStay` |
| `scripting_call_on_collision_exit(handle, collisionHandle)` | `OnCollisionExit` |
| `scripting_call_on_trigger_enter(handle, colliderHandle, colliderTypeId)` | `OnTriggerEnter` |
| `scripting_call_on_trigger_stay(handle, colliderHandle, colliderTypeId)` | `OnTriggerStay` |
| `scripting_call_on_trigger_exit(handle, colliderHandle, colliderTypeId)` | `OnTriggerExit` |

`colliderTypeId` provient de `TypeMap`. Le module invité peut ainsi utiliser l’enveloppe correspondant au type concret du collider.

### Événements de script

Les UnityEvents redirigés et `TriggerScriptEvent` utilisent les exports suivants.

| Export du module invité | Argument |
| --- | --- |
| `scripting_call_trigger_script_event(handle, namePtr, nameLen)` | Aucun |
| `scripting_call_trigger_script_event_string(handle, namePtr, nameLen, argPtr, argLen)` | string |
| `scripting_call_trigger_script_event_int(handle, namePtr, nameLen, value)` | int |
| `scripting_call_trigger_script_event_float(handle, namePtr, nameLen, value)` | float |
| `scripting_call_trigger_script_event_bool(handle, namePtr, nameLen, value)` | bool sous forme de i32 |
| `scripting_call_trigger_script_event_object(handle, namePtr, nameLen, objHandle, objTypeId)` | Objet passé dans une enveloppe |
| `scripting_call_on_delegate_invoke(delegateId, argsPtr)` | Abonnements aux événements côté hôte |

### Événements de jeu

| Export du module invité | Rôle |
| --- | --- |
| `CVR_WasmBehaviour_OnPlayerEvent(behavioursPtr, count, playerHandle, scriptEventId)` | `OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, événements de déclenchement et de collision des joueurs |
| `CVR_WasmBehaviour_OnPropEvent(behavioursPtr, count, propHandle, scriptEventId)` | `OnPropSpawned`, `OnPropDespawned` |
| `CVR_WasmBehaviour_OnPropTriggerEvent(handle, propHandle, colliderHandle, scriptEventId)` | Événements de déclenchement des props |
| `CVR_WasmBehaviour_OnPropCollisionEvent(handle, propHandle, collisionHandle, scriptEventId)` | Événements de collision des props |
| `CVR_WasmBehaviour_OnPortalEvent(behavioursPtr, count, portalHandle, scriptEventId)` | `OnPortalCreated`, `OnPortalDestroyed` |
| `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)` | `OnInstanceOwnerChange`, uniquement quand le propriétaire change. Dans la version actuelle du jeu, `Networking.GetInstanceOwner()` ne renvoie aucun joueur réel. Évitez de vous y fier pour déterminer qui fait autorité (voir [Réseau](networking.md#authority-patterns)). |
| `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)` | `OnInputReady` |
| `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` | Message réseau entrant |
| `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)` | Uniquement pour les VM de monde |
| `CVR_Input_GetInputPointer() -> i32` | Adresse où l’hôte écrit `CVRInputStruct`, lue une seule fois à l’initialisation |

La VM s’abonne à un événement de jeu uniquement si au moins un comportement du module le définit (`WasmVMAnchor.definedGameEvents`). La page [Événements](events.md) donne la liste complète des événements utilisables dans vos scripts.

## Déroulement d’un appel

La transmission d’un événement suit toujours les mêmes étapes.

1. L’appel s’arrête si `IsCrashed` est actif. Pour les événements de mise à jour et de jeu, il s’arrête aussi si aucun comportement n’est actif.
2. `StartEpochTimer()` définit `VMData.Current`, recharge la réserve de calcul et active le contrôle du budget (voir [Limites](limits.md#compute-budget)).
3. Les arguments sont convertis et placés dans la mémoire du module invité, puis l’export est appelé.
4. `StopEpochTimer()` déduit le temps passé de la réserve et met en veille le thread du minuteur.

Dans cette version, seules les étapes d’initialisation, de création et de désérialisation interceptent `TrapException`. Une interruption WASM pendant un événement ordinaire apparaît dans le journal Unity sans que la VM soit marquée comme ayant planté.

## Traitement des exceptions

Chaque liaison encadre son code d’un bloc `try`/`catch` et transmet les exceptions à `WasmBindingUtils.RaiseException`.

```csharp
catch (Exception exception) {
    WasmBindingUtils.RaiseException(current, exception, "Transform_set_position_1");
}
```

`RaiseException` consigne l’exception comme erreur, recherche l’identifiant numérique de son type en remontant ses classes de base, écrit le message UTF-8 dans la mémoire du module invité avec `scripting_alloc`, puis appelle `scripting_raise_exception(id, msgPtr, msgLen)`. Dans cette version, `BindingManager.Initialize` enregistre uniquement `System.Exception` avec l’identifiant 1. Votre script reçoit donc toujours une exception générique contenant le message de l’hôte. Si vous interceptez ces exceptions, distinguez-les d’après leur message.

## Libération des ressources

`WasmRuntimeBehaviour` transmet `OnDestroy` au module invité si le comportement l’a défini. `WasmVM.OnDestroy` active ensuite `Disposed`, annule les abonnements au pilote de mises à jour, aux événements de jeu, aux commandes et aux autorisations du monde, détache les gestionnaires d’événements de l’hôte, efface `VMData.Current`, libère le Store et le Module, puis appelle `WasmNetworkManager.UnregisterVM`. À la fermeture du jeu, `WasmManager.OnDestroy` libère les deux éditeurs de liens, l’Engine et la Config, puis arrête le thread du minuteur.

Au déchargement d’un monde, `WasmGlobalStateGuards.RestoreAll()` rétablit aussi l’état global modifié par les scripts du monde (voir [Limites](limits.md#guards)).

## Source

| Source | Contenu |
| --- | --- |
| `WasmVM` | Initialisation, cache des modules, événements, réserve de calcul et libération des ressources |
| `WasmRuntimeBehaviour` | Rappels Unity propres à chaque comportement |
| `VMData` | Données de chaque VM lues par les liaisons |
| `WasmBindingUtils` | `RaiseException` |
| `WasmScriptingBridge` | Raccordement au chargement du contenu et choix de l’éditeur de liens |

## Voir aussi

La page [Événements](events.md) recense les événements utilisables dans vos scripts. La page [Architecture](architecture.md) décrit comment les éléments sont reliés, et la page [Autorisations et contrôle d’accès](permissions.md) indique quelles exceptions une liaison peut lever.
