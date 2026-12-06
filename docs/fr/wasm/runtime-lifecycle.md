---
title: Cycle de vie à l’exécution
description: "Cycle de vie d’un script WASM dans CVR, du chargement du module référencé par le WasmVMAnchor à la libération des ressources, en passant par la transmission des événements de l’hôte."
tags: [wasm, lifecycle]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a866cb8f0407"
---

Le cycle de vie du script débute à la racine du contenu, où le composant `WasmVMAnchor` contient le `WasmModuleAsset` compilé. Au chargement du contenu, CVR ajoute un composant `WasmVM`, charge ou compile le module, puis l’instancie avec l’éditeur de liens des mondes ou celui des props. CVR appelle alors `scripting_create_instance` et `scripting_deserialize_instance` pour chaque comportement. À partir de là, l’hôte appelle les exports `scripting_call_*` pour transmettre au script les événements Unity, les événements physiques et les événements de jeu.

## Phases du cycle de vie [#stages]

1. Compilation. La [chaîne de compilation](build-pipeline.md) produit `Assets/WasmModule.wasm` à partir du code C#, remplace chaque composant `WasmBehaviour` par un composant `WasmRuntimeBehaviour` et renseigne le composant `WasmVMAnchor` (`behaviourInfos`, `moduleAsset`, `definedGameEvents`, `bindingVersion`).
2. Chargement du contenu. `WasmScriptingBridge` intervient différemment selon le type de contenu. Pour les props et les avatars, la tâche de chargement `SetupWasmOnGameObject` appelle `WasmVM.Setup` avec `WasmManager.PropLinker`. Pour un monde, à la suite de l’événement de chargement de la scène, `SetupWasmInScene` utilise `WasmManager.WorldLinker` pour traiter tous les composants `WasmRuntimeBehaviour` recensés lors du filtrage du monde.
3. Initialisation de la VM. La VM charge le module, crée le Store et instancie le module avant d’appeler les exports d’initialisation, puis de créer et de désérialiser chaque comportement.
4. Transmission des événements. Les fonctions de rappel Unity de `WasmVM` et de `WasmRuntimeBehaviour` donnent lieu à des appels au module invité, de même que les événements de jeu de CVR.
5. Libération des ressources. `WasmVM.OnDestroy` libère le Store et le Module, tandis qu’à la fermeture du jeu, `WasmManager.OnDestroy` libère les éditeurs de liens, l’Engine et la Config.

Si le traitement d’un monde intervient trop tard (`FilteredInCVRWorldAwake` est faux), le relais consigne le message « World processing was done late, WASM will not be available for this world. » et renonce entièrement à l’initialisation.

## Initialisation de chaque VM [#setup-per-vm]

Cette version abrégée de `WasmVM.Setup` montre comment `WasmVM` initialise le module.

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

Pour les props et les avatars, le chargeur de contenu confie le chargement du module et l’ajout des implémentations vides à une tâche en arrière-plan, tandis que l’instanciation et tous les appels au module invité se déroulent sur le thread principal. Si une exception survient pendant l’initialisation, le jeu la consigne dans le journal et signale l’échec de la VM au moyen de `IsCrashed`.

### Cache des modules [#module-cache]

`LoadCachedWasmModule` calcule l’empreinte FNV-1a des octets du module et recherche le module sérialisé dans le répertoire de cache du contenu. S’il le trouve, il le charge avec `Module.DeserializeFile` ou, si le client s’exécute sous Wine ou Proton, avec `Module.Deserialize` à partir d’un tableau d’octets. Si le module est absent du cache ou que la lecture échoue, la méthode le compile avec `Module.FromBytes` et met en cache le résultat de `module.Serialize()`.

### Ajout des implémentations vides [#stub-filling]

`FillNonLinkedWithEmptyStubs` parcourt les imports de fonctions du module et associe à chaque import que l’éditeur de liens ne définit pas une implémentation vide qui met à zéro les emplacements des valeurs de retour. Ce mécanisme permet de charger un module de prop qui importe une fonction réservée aux mondes et d’exécuter sur un client ancien un module compilé avec un CCK plus récent.

## Instanciation de chaque comportement [#per-behaviour-instantiation]

```csharp
long handle = _data.AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true);
_createInstance(handle, behaviour.info.behaviourId);

int state = behaviour.serializationData.MarshalSerializedObject(_data);
_deserializeInstance(handle, state);
```

`behaviourId` correspond à l’indice de la classe du comportement dans le module compilé. `WasmBuildProcessor` trie les classes d’après l’empreinte FNV-1a de leur nom et les numérote à partir de 0, de sorte que le module invité puisse créer la sous-classe qui correspond à l’identifiant reçu. Si l’un des deux appels déclenche une interruption WASM, la VM consigne « WasmVM threw a trap exception » dans le journal, active `IsCrashed` et désactive le composant `WasmVM`.

Les comportements ajoutés en jeu avec `WasmUtils.AddWasmBehaviour` suivent un autre chemin d’initialisation, qui passe par `WasmRuntimeBehaviour.LateInitialize`.s
## Exports pour la transmission des événements [#event-export-table]

`WasmVM.InitializeEvents` recherche les exports ci-dessous dans le module invité et les met en cache pour n’effectuer cette recherche qu’une fois.

### Cycle de vie Unity [#unity-lifecycle]

Les événements transmis à chaque comportement séparément (`Awake`, `Start`, `OnEnable`, `OnDisable`, `OnDestroy`, événements de rendu et de souris, etc.) empruntent tous le même export, `scripting_call_event(handle, scriptEventId)`, dont l’argument `scriptEventId` provient de `WasmScripting.Enums.ScriptEvent`.

Les événements de mise à jour sont transmis en un seul appel à l’ensemble des comportements actifs.

| Export du module invité | Appelé depuis |
| --- | --- |
| `scripting_call_update(behavioursPtr, count)` | `WasmVM.Update` |
| `scripting_call_post_update(...)` | `CVRFrameDriver.OnPostUpdate` |
| `scripting_call_late_update(...)` | `WasmVM.LateUpdate` |
| `scripting_call_post_late_update(...)` | `CVRFrameDriver.OnPostLateUpdate` |
| `scripting_call_fixed_update(...)` | `WasmVM.FixedUpdate` |
| `scripting_call_post_fixed_update(...)` | `CVRFrameDriver.OnPostFixedUpdate` |

`behavioursPtr` désigne un tableau `long[count]` de références aux comportements que l’hôte alloue dans la mémoire du module invité à chaque appel.

### Physique [#physics]

| Export du module invité | Événement |
| --- | --- |
| `scripting_call_on_collision_enter(handle, collisionHandle)` | `OnCollisionEnter` |
| `scripting_call_on_collision_stay(handle, collisionHandle)` | `OnCollisionStay` |
| `scripting_call_on_collision_exit(handle, collisionHandle)` | `OnCollisionExit` |
| `scripting_call_on_trigger_enter(handle, colliderHandle, colliderTypeId)` | `OnTriggerEnter` |
| `scripting_call_on_trigger_stay(handle, colliderHandle, colliderTypeId)` | `OnTriggerStay` |
| `scripting_call_on_trigger_exit(handle, colliderHandle, colliderTypeId)` | `OnTriggerExit` |

L’identifiant `colliderTypeId` provient de `TypeMap` et permet au module invité d’utiliser l’enveloppe adaptée au type concret du collider.

### Événements de script [#script-events]

Les exports ci-dessous servent à transmettre les UnityEvents redirigés et les appels à `TriggerScriptEvent`.

| Export du module invité | Argument |
| --- | --- |
| `scripting_call_trigger_script_event(handle, namePtr, nameLen)` | Aucun |
| `scripting_call_trigger_script_event_string(handle, namePtr, nameLen, argPtr, argLen)` | string |
| `scripting_call_trigger_script_event_int(handle, namePtr, nameLen, value)` | int |
| `scripting_call_trigger_script_event_float(handle, namePtr, nameLen, value)` | float |
| `scripting_call_trigger_script_event_bool(handle, namePtr, nameLen, value)` | bool sous forme de i32 |
| `scripting_call_trigger_script_event_object(handle, namePtr, nameLen, objHandle, objTypeId)` | Objet passé dans une enveloppe |
| `scripting_call_on_delegate_invoke(delegateId, argsPtr)` | Abonnements aux événements côté hôte |

### Événements de jeu [#game-events]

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

La VM ne s’abonne qu’aux événements de jeu définis par au moins un comportement du module (`WasmVMAnchor.definedGameEvents`). La page [Événements](events.md) recense tous ceux que les scripts peuvent traiter.

## Déroulement d’un appel [#per-call-sequence]

Chaque transmission d’événement se déroule en quatre étapes.

1. La VM renonce à transmettre l’événement si `IsCrashed` est actif ou, pour un événement de mise à jour ou de jeu, si aucun comportement n’est actif.
2. `StartEpochTimer()` renseigne `VMData.Current`, reconstitue la réserve de calcul et enclenche le contrôle du budget (voir [Limites](limits.md#compute-budget)).
3. L’hôte convertit les arguments pour les transférer dans la mémoire du module invité, puis appelle l’export.
4. `StopEpochTimer()` déduit de la réserve le temps écoulé et met en veille le thread du minuteur.

Dans ce build, l’interception de `TrapException` se limite à l’initialisation de la VM ainsi qu’à la création et à la désérialisation des comportements. Si une interruption WASM survient pendant le traitement normal d’un événement, elle est consignée dans le journal Unity sans que la VM soit signalée comme défaillante.

## Traitement des exceptions [#exception-flow]

Le code de chaque liaison s’exécute dans un bloc `try`/`catch` qui transmet les exceptions à `WasmBindingUtils.RaiseException`.

```csharp
catch (Exception exception) {
    WasmBindingUtils.RaiseException(current, exception, "Transform_set_position_1");
}
```

`RaiseException` consigne l’exception comme une erreur et recherche l’identifiant numérique de son type en remontant la hiérarchie des classes de base. La méthode écrit ensuite le message en UTF-8 dans la mémoire du module invité à l’aide de `scripting_alloc`, puis appelle `scripting_raise_exception(id, msgPtr, msgLen)`. Comme `BindingManager.Initialize` n’enregistre dans ce build que `System.Exception`, avec l’identifiant 1, le script reçoit toujours une exception générique contenant le message de l’hôte. Pour distinguer les exceptions interceptées, utilisez leur message.

## Libération des ressources [#teardown]

`WasmRuntimeBehaviour` transmet `OnDestroy` au module invité si le comportement définit cet événement. `WasmVM.OnDestroy` active ensuite `Disposed` et annule les abonnements au pilote de mises à jour, aux événements de jeu, aux commandes et aux autorisations du monde. La méthode détache les gestionnaires d’événements de l’hôte, efface `VMData.Current` et libère le Store et le Module avant d’appeler `WasmNetworkManager.UnregisterVM`. Quand le jeu se ferme, `WasmManager.OnDestroy` libère les deux éditeurs de liens ainsi que l’Engine et la Config, puis arrête le thread du minuteur.

Lorsque le monde est déchargé, `WasmGlobalStateGuards.RestoreAll()` rétablit également les valeurs de l’état global que les scripts du monde ont modifiées (voir [Limites](limits.md#guards)).

## Sources [#source]

| Source | Contenu |
| --- | --- |
| `WasmVM` | Initialisation, cache des modules, événements, réserve de calcul et libération des ressources |
| `WasmRuntimeBehaviour` | Rappels Unity propres à chaque comportement |
| `VMData` | Données de chaque VM lues par les liaisons |
| `WasmBindingUtils` | `RaiseException` |
| `WasmScriptingBridge` | Raccordement au chargement du contenu et choix de l’éditeur de liens |

## Ressources complémentaires [#related]

La page [Événements](events.md) recense les événements que les scripts peuvent traiter. La page [Architecture](architecture.md) décrit les liens entre les éléments du système, tandis que la page [Autorisations et contrôle d’accès](permissions.md) précise quelles exceptions une liaison peut lever.
