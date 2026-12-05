---
title: Laufzeitzyklus
description: Wie CVR ein WASM-Skript aus dem Modul am WasmVMAnchor startet, Ereignisse zustellt und die VM wieder abbaut.
tags: [wasm, lifecycle]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a866cb8f0407"
---

Der Laufzeitzyklus eines Skripts beginnt am `WasmVMAnchor` des Wurzelobjekts. Dort liegt das kompilierte `WasmModuleAsset`. Beim Laden des Inhalts fügt CVR eine `WasmVM` hinzu, lädt oder kompiliert das Modul und instanziiert es mit dem Welt- oder Prop-Linker. Für jedes Behaviour ruft CVR dann `scripting_create_instance` und `scripting_deserialize_instance` auf. Ab dann stellt der Host Unity-, Physik- und Spielereignisse über die Exporte `scripting_call_*` zu.

## Phasen

1. Beim Build kompiliert die [Build-Pipeline](build-pipeline.md) deinen C#-Code zu `Assets/WasmModule.wasm`, ersetzt jedes `WasmBehaviour` durch ein `WasmRuntimeBehaviour` und befüllt den `WasmVMAnchor` (`behaviourInfos`, `moduleAsset`, `definedGameEvents`, `bindingVersion`).
2. Beim Laden der Inhalte greift `WasmScriptingBridge` an zwei Stellen ein. Für Props und Avatare läuft eine Aufgabe des Content-Loaders (`SetupWasmOnGameObject`), die `WasmVM.Setup` mit `WasmManager.PropLinker` aufruft. Bei Welten läuft nach dem Ereignis für das Laden der Szene `SetupWasmInScene` mit `WasmManager.WorldLinker` für alle `WasmRuntimeBehaviour`-Komponenten, die beim Filtern der Welt erfasst wurden.
3. Beim Einrichten der VM lädt CVR das Modul, erstellt den Store und instanziiert das Modul. Danach ruft es die Exporte für die Initialisierung auf, erstellt alle Behaviours und deserialisiert sie.
4. Bei der Ereigniszustellung rufen Unity-Rückrufe an `WasmVM` und `WasmRuntimeBehaviour` sowie CVR-Spielereignisse Funktionen im Gast auf.
5. Beim Abbau gibt `WasmVM.OnDestroy` den Store und das Module frei. Beim Beenden räumt `WasmManager.OnDestroy` außerdem die Linker, die Engine und die Config auf.

Wenn eine Welt zu spät verarbeitet wird (`FilteredInCVRWorldAwake` ist false), schreibt die Bridge "World processing was done late, WASM will not be available for this world." ins Log und überspringt die gesamte Einrichtung.

## Einrichtung pro VM

So sieht `WasmVM.Setup` in `WasmVM` in gekürzter Form aus.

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

Bei Props und Avataren laufen das Laden des Moduls und das Ergänzen der Stubs in einer Hintergrundaufgabe des Content-Loaders. Die Instanziierung und alle Aufrufe in den Gast laufen auf dem Hauptthread. Tritt bei der Einrichtung eine Ausnahme auf, schreibt CVR sie ins Log und setzt bei der VM `IsCrashed`.

### Modulcache

`LoadCachedWasmModule` bildet mit FNV-1a einen Hashwert aus den Modulbytes und sucht im Cache-Verzeichnis des Inhalts nach einem serialisierten Modul. Liegt es dort, lädt CVR es mit `Module.DeserializeFile`. Unter Wine oder Proton lädt es die Daten mit `Module.Deserialize` aus einem Byte-Array. Fehlt der Cache-Eintrag, kompiliert CVR das Modul mit `Module.FromBytes` und legt das Ergebnis von `module.Serialize()` im Cache ab. Schlägt das Lesen aus dem Cache fehl, kompiliert CVR das Modul ebenfalls neu.

### Fehlende Importe mit Stubs ergänzen

`FillNonLinkedWithEmptyStubs` geht die Funktionsimporte des Moduls durch. Für jeden Import, den der Linker nicht definiert, setzt die Methode einen Stub ein, der die Rückgabefelder leert. So lässt sich ein Prop-Modul auch dann laden, wenn es eine Funktion importiert, die nur Welten zur Verfügung steht. Aus demselben Grund läuft ein mit einem neueren CCK gebautes Modul auch auf einem älteren Client.

## Instanziierung pro Behaviour

```csharp
long handle = _data.AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true);
_createInstance(handle, behaviour.info.behaviourId);

int state = behaviour.serializationData.MarshalSerializedObject(_data);
_deserializeInstance(handle, state);
```

`behaviourId` ist der Index der Behaviour-Klasse im Build. `WasmBuildProcessor` sortiert die Klassen nach dem FNV-1a-Hashwert ihrer Namen und nummeriert sie ab 0. Der Gast wählt über die ID die passende Unterklasse aus. Tritt bei einem der beiden Aufrufe ein Trap auf, erscheint "WasmVM threw a trap exception" im Log. CVR setzt `IsCrashed` und deaktiviert die Komponente `WasmVM`.

Behaviours, die du zur Laufzeit mit `WasmUtils.AddWasmBehaviour` hinzufügst, werden über `WasmRuntimeBehaviour.LateInitialize` initialisiert.

## Exporte für Ereignisse

`WasmVM.InitializeEvents` sucht die folgenden Gastexporte einmal und hält sie im Cache.

### Unity-Lebenszyklus

Ereignisse für einzelne Behaviours (`Awake`, `Start`, `OnEnable`, `OnDisable`, `OnDestroy`, Render- und Mausereignisse sowie weitere Ereignisse) laufen alle über denselben Export `scripting_call_event(handle, scriptEventId)`. Der Wert von `scriptEventId` stammt aus `WasmScripting.Enums.ScriptEvent`.

Bei Update-Ereignissen erreicht ein Aufruf alle aktiven Behaviours.

| Gastexport | Aufgerufen durch |
| --- | --- |
| `scripting_call_update(behavioursPtr, count)` | `WasmVM.Update` |
| `scripting_call_post_update(...)` | `CVRFrameDriver.OnPostUpdate` |
| `scripting_call_late_update(...)` | `WasmVM.LateUpdate` |
| `scripting_call_post_late_update(...)` | `CVRFrameDriver.OnPostLateUpdate` |
| `scripting_call_fixed_update(...)` | `WasmVM.FixedUpdate` |
| `scripting_call_post_fixed_update(...)` | `CVRFrameDriver.OnPostFixedUpdate` |

Dabei zeigt `behavioursPtr` auf ein `long[count]` mit Handles der Behaviours. Der Host reserviert das Array bei jedem Aufruf im Gastspeicher.

### Physik

| Gastexport | Bedeutung |
| --- | --- |
| `scripting_call_on_collision_enter(handle, collisionHandle)` | `OnCollisionEnter` |
| `scripting_call_on_collision_stay(handle, collisionHandle)` | `OnCollisionStay` |
| `scripting_call_on_collision_exit(handle, collisionHandle)` | `OnCollisionExit` |
| `scripting_call_on_trigger_enter(handle, colliderHandle, colliderTypeId)` | `OnTriggerEnter` |
| `scripting_call_on_trigger_stay(handle, colliderHandle, colliderTypeId)` | `OnTriggerStay` |
| `scripting_call_on_trigger_exit(handle, colliderHandle, colliderTypeId)` | `OnTriggerExit` |

`colliderTypeId` stammt aus `TypeMap`. Damit kann der Gast einen Wrapper für den konkreten Collider-Typ erstellen.

### Skriptereignisse

Umgeleitete UnityEvents und `TriggerScriptEvent` verwenden diese Exporte.

| Gastexport | Argument |
| --- | --- |
| `scripting_call_trigger_script_event(handle, namePtr, nameLen)` | keines |
| `scripting_call_trigger_script_event_string(handle, namePtr, nameLen, argPtr, argLen)` | string |
| `scripting_call_trigger_script_event_int(handle, namePtr, nameLen, value)` | int |
| `scripting_call_trigger_script_event_float(handle, namePtr, nameLen, value)` | float |
| `scripting_call_trigger_script_event_bool(handle, namePtr, nameLen, value)` | bool als i32 |
| `scripting_call_trigger_script_event_object(handle, namePtr, nameLen, objHandle, objTypeId)` | Objekt im Wrapper |
| `scripting_call_on_delegate_invoke(delegateId, argsPtr)` | Ereignisabonnements auf dem Host |

### Spielereignisse

| Gastexport | Bedeutung |
| --- | --- |
| `CVR_WasmBehaviour_OnPlayerEvent(behavioursPtr, count, playerHandle, scriptEventId)` | `OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned` sowie Trigger- und Kollisionsereignisse für Spieler |
| `CVR_WasmBehaviour_OnPropEvent(behavioursPtr, count, propHandle, scriptEventId)` | `OnPropSpawned`, `OnPropDespawned` |
| `CVR_WasmBehaviour_OnPropTriggerEvent(handle, propHandle, colliderHandle, scriptEventId)` | Triggerereignisse für Props |
| `CVR_WasmBehaviour_OnPropCollisionEvent(handle, propHandle, collisionHandle, scriptEventId)` | Kollisionsereignisse für Props |
| `CVR_WasmBehaviour_OnPortalEvent(behavioursPtr, count, portalHandle, scriptEventId)` | `OnPortalCreated`, `OnPortalDestroyed` |
| `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)` | `OnInstanceOwnerChange`, nur bei einem Wechsel. `Networking.GetInstanceOwner()` liefert im aktuellen Spielbuild keinen echten Spieler. Stütz die Wahl des zuständigen Clients daher auf ein anderes Verfahren (siehe [Netzwerk](networking.md#authority-patterns)). |
| `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)` | `OnInputReady` |
| `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` | Eingehende Netzwerknachricht |
| `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)` | Nur Welt-VMs |
| `CVR_Input_GetInputPointer() -> i32` | Wird bei der Initialisierung einmal ausgelesen und gibt an, wohin der Host `CVRInputStruct` schreibt |

CVR abonniert ein Spielereignis nur, wenn es mindestens ein Behaviour im Modul definiert (`WasmVMAnchor.definedGameEvents`). Alle Ereignisse, die du in deinem Skript verwenden kannst, stehen unter [Ereignisse](events.md).

## Ablauf pro Aufruf

Bei jeder Ereigniszustellung durchläuft CVR dieselben vier Schritte.

1. Bricht frühzeitig ab, wenn `IsCrashed` gesetzt ist. Bei Update- und Spielereignissen bricht CVR auch ab, wenn kein Behaviour aktiv ist.
2. Ruft `StartEpochTimer()` auf. Die Methode setzt `VMData.Current`, füllt den Zeitvorrat auf und aktiviert das Rechenbudget (siehe [Grenzwerte](limits.md#compute-budget)).
3. Überträgt die Argumente per Marshalling in den Gastspeicher und ruft den Export auf.
4. Ruft `StopEpochTimer()` auf. Die Methode zieht die verbrauchte Zeit vom Zeitvorrat ab und versetzt den Timer-Thread in den Wartezustand.

In diesem Build wird `TrapException` nur beim Einrichten, Erstellen und Deserialisieren abgefangen. Tritt bei einem normalen Ereignis ein Trap auf, landet er im Unity-Log. Der Absturzstatus der VM ändert sich dabei nicht.

## Behandlung von Ausnahmen

Jede Bindung umschließt ihren Code mit `try`/`catch` und reicht Ausnahmen an `WasmBindingUtils.RaiseException` weiter.

```csharp
catch (Exception exception) {
    WasmBindingUtils.RaiseException(current, exception, "Transform_set_position_1");
}
```

`RaiseException` schreibt die Ausnahme als Fehler ins Log. Die Methode sucht die numerische ID des Ausnahmetyps und prüft dabei auch seine Basistypen. Dann schreibt sie die UTF-8-Meldung mit `scripting_alloc` in den Gastspeicher und ruft `scripting_raise_exception(id, msgPtr, msgLen)` auf. In diesem Build registriert `BindingManager.Initialize` nur `System.Exception` mit der ID 1. Dein Skript erhält daher immer eine allgemeine Ausnahme mit der Meldung vom Host. Wenn du solche Ausnahmen abfängst, prüf den Meldungstext, um sie zu unterscheiden.

## Abbau

`WasmRuntimeBehaviour` leitet `OnDestroy` an den Gast weiter, wenn das Behaviour das Ereignis definiert. Anschließend setzt `WasmVM.OnDestroy` den Status `Disposed`. Die Methode meldet die Abonnements für Frame-Driver, Spielereignisse, Eingaben und Weltberechtigungen ab, entfernt die Ereignishandler des Hosts, leert `VMData.Current`, gibt Store und Module frei und ruft `WasmNetworkManager.UnregisterVM` auf. Beim Beenden gibt `WasmManager.OnDestroy` beide Linker, die Engine und die Config frei und stoppt den Timer-Thread.

Beim Entladen einer Welt setzt `WasmGlobalStateGuards.RestoreAll()` außerdem den globalen Zustand zurück, den Weltskripte geändert haben (siehe [Grenzwerte](limits.md#guards)).

## Quelltypen

| Quelle | Zuständigkeit |
| --- | --- |
| `WasmVM` | Einrichtung, Modulcache, Ereignisse, Zeitvorrat, Abbau |
| `WasmRuntimeBehaviour` | Unity-Rückrufe für einzelne Behaviours |
| `VMData` | Daten der jeweiligen VM, auf die Bindungen zugreifen |
| `WasmBindingUtils` | `RaiseException` |
| `WasmScriptingBridge` | Einrichtung beim Laden von Inhalten und Auswahl des Linkers |

## Verwandte Themen

Unter [Ereignisse](events.md) findest du alle Ereignisse, die dein Skript verwenden kann. Die [Architektur](architecture.md) zeigt, wie die Komponenten zusammenhängen. Unter [Berechtigungen](permissions.md) siehst du, welche Ausnahmen eine Bindung auslösen kann.
