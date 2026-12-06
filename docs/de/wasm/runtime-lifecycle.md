---
title: Laufzeitzyklus eines WASM-Skripts
description: Aufbau der WASM-VM aus dem Modul am WasmVMAnchor, Ereigniszustellung durch den Host und Freigabe der Ressourcen.
tags: [wasm, lifecycle]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a866cb8f0407"
---

Ausgangspunkt für die Ausführung eines WASM-Skripts ist der `WasmVMAnchor` am Wurzelobjekt des Inhalts, der das kompilierte `WasmModuleAsset` enthält. Beim Laden des Inhalts fügt CVR eine `WasmVM` hinzu, lädt oder kompiliert das Modul und instanziiert es mit dem Welt- oder Prop-Linker. Sobald die Modulinstanz bereitsteht, ruft CVR für jedes Behaviour `scripting_create_instance` und `scripting_deserialize_instance` auf. Danach stellt der Host Unity-, Physik- und Spielereignisse über die Gastexporte `scripting_call_*` zu.

## Phasen des Laufzeitzyklus [#stages]

1. Beim Build den C#-Code über die [Build-Pipeline](build-pipeline.md) zu `Assets/WasmModule.wasm` kompilieren, jedes `WasmBehaviour` durch ein `WasmRuntimeBehaviour` ersetzen und die Daten im `WasmVMAnchor` hinterlegen (`behaviourInfos`, `moduleAsset`, `definedGameEvents`, `bindingVersion`).
2. Beim Laden des Inhalts über `WasmScriptingBridge` den Ablauf für den jeweiligen Inhaltstyp starten. Bei Props und Avataren die Aufgabe des Content-Loaders (`SetupWasmOnGameObject`) nutzen, die `WasmVM.Setup` mit `WasmManager.PropLinker` aufruft. Bei Welten nach der Meldung, dass die Szene geladen ist, `SetupWasmInScene` mit `WasmManager.WorldLinker` für alle `WasmRuntimeBehaviour`-Komponenten aufrufen, die der Inhaltsfilter für die Welt erfasst hat.
3. Beim Einrichten der VM das Modul laden, den Store anlegen und das Modul instanziieren. Anschließend die Gastexporte für die Initialisierung aufrufen und jedes Behaviour erstellen und deserialisieren.
4. Bei der Ereigniszustellung die passenden Funktionen im Gast aufrufen. Auslöser dafür sind Unity-Callbacks von `WasmVM` und `WasmRuntimeBehaviour` sowie Spielereignisse von CVR.
5. Beim Abbau den Store und das Modul über `WasmVM.OnDestroy` freigeben. Beim Beenden des Spiels die Linker, die Engine und die Config über `WasmManager.OnDestroy` freigeben.

Wird eine Welt zu spät verarbeitet (`FilteredInCVRWorldAwake` ist false), überspringt die Bridge die gesamte Einrichtung und protokolliert die Meldung „World processing was done late, WASM will not be available for this world.“

## Einrichtung der einzelnen VMs [#setup-per-vm]

Der folgende Auszug aus `WasmVM.Setup` in `WasmVM` zeigt, wie CVR das Modul lädt und die VM initialisiert.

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

Bei Props und Avataren lädt der Content-Loader das Modul und ergänzt die Stubs in einer Hintergrundaufgabe. Die Instanziierung des Moduls und sämtliche Aufrufe an den Gast erfolgen auf dem Hauptthread. Eine Ausnahme bei der Einrichtung wird protokolliert und führt dazu, dass CVR für die VM `IsCrashed` setzt.

### Modulcache [#module-cache]

`LoadCachedWasmModule` bilechnet mit FNV-1a den Hashwert der Modulbytes und sucht im Cache-Verzeichnis des Inhalts nach dem serialisierten Modul. Ist der Eintrag vorhanden, lädt CVR das Modul mit `Module.DeserializeFile`. Läuft der Client unter Wine oder Proton, lädt CVR den Eintrag mit `Module.Deserialize` aus einem Byte-Array. Fehlt der Eintrag, kompiliert CVR das Modul mit `Module.FromBytes` und speichert das Ergebnis von `module.Serialize()` im Cache. Kann CVR den Cache-Eintrag nicht lesen, kompiliert es das Modul ebenfalls neu.

### Stubs für nicht gebundene Funktionsimporte [#stub-filling]

`FillNonLinkedWithEmptyStubs` prüft die Funktionsimporte des Moduls und ergänzt für jeden Import, den der Linker nicht definiert, einen Stub. Dieser leert die Rückgabefelder. Dadurch lässt sich ein Prop-Modul auch dann laden, wenn es eine nur in Welten verfügbare Funktion importiert. Auf demselben Weg läuft ein mit einem neueren CCK erstelltes Modul auch auf einem älteren Client.

## Instanziierung der einzelnen Behaviours [#per-behaviour-instantiation]

```csharp
long handle = _data.AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true);
_createInstance(handle, behaviour.info.behaviourId);

int state = behaviour.serializationData.MarshalSerializedObject(_data);
_deserializeInstance(handle, state);
```

`behaviourId` bezeichnet den Index der Behaviour-Klasse im Build. `WasmBuildProcessor` sortiert die Klassen nach dem FNV-1a-Hashwert des jeweiligen Klassennamens und nummeriert sie ab 0, damit der Gast anhand der ID die passende Unterklasse instanziieren kann. Tritt bei einem der beiden Aufrufe ein Trap auf, protokolliert CVR „WasmVM threw a trap exception“, setzt `IsCrashed` und deaktiviert die Komponente `WasmVM`.

Wird ein Behaviour erst zur Laufzeit mit `WasmUtils.AddWasmBehaviour` hinzugefügt, übernimmt `WasmRuntimeBehaviour.LateInitialize` seine Initialisierung.

## Ereignisexporte [#event-export-table]

`WasmVM.InitializeEvents` ermittelt die folgenden Gastexporte einmalig und speichert sie im Cache.

### Unity-Lebenszyklus [#unity-lifecycle]

Ereignisse für einzelne Behaviours, darunter `Awake`, `Start`, `OnEnable`, `OnDisable`, `OnDestroy` sowie Render- und Mausereignisse, laufen jeweils über denselben Export `scripting_call_event(handle, scriptEventId)`. Die Ereignis-ID `scriptEventId` stammt aus `WasmScripting.Enums.ScriptEvent`.

Für jedes Update-Ereignis genügt ein Aufruf, um es allen aktiven Behaviours zuzustellen.

| Gastexport | Aufrufende Methode |
| --- | --- |
| `scripting_call_update(behavioursPtr, count)` | `WasmVM.Update` |
| `scripting_call_post_update(...)` | `CVRFrameDriver.OnPostUpdate` |
| `scripting_call_late_update(...)` | `WasmVM.LateUpdate` |
| `scripting_call_post_late_update(...)` | `CVRFrameDriver.OnPostLateUpdate` |
| `scripting_call_fixed_update(...)` | `WasmVM.FixedUpdate` |
| `scripting_call_post_fixed_update(...)` | `CVRFrameDriver.OnPostFixedUpdate` |

Der Zeiger `behavioursPtr` verweist auf ein Array `long[count]` mit den Handles der Behaviours. Der Host legt das Array bei jedem Aufruf im Gastspeicher an.

### Physik [#physics]

| Gastexport | Unity-Callback |
| --- | --- |
| `scripting_call_on_collision_enter(handle, collisionHandle)` | `OnCollisionEnter` |
| `scripting_call_on_collision_stay(handle, collisionHandle)` | `OnCollisionStay` |
| `scripting_call_on_collision_exit(handle, collisionHandle)` | `OnCollisionExit` |
| `scripting_call_on_trigger_enter(handle, colliderHandle, colliderTypeId)` | `OnTriggerEnter` |
| `scripting_call_on_trigger_stay(handle, colliderHandle, colliderTypeId)` | `OnTriggerStay` |
| `scripting_call_on_trigger_exit(handle, colliderHandle, colliderTypeId)` | `OnTriggerExit` |

Anhand der Typ-ID `colliderTypeId` aus `TypeMap` kann der Gast einen Wrapper für den konkreten Collider-Typ erstellen.

### Skriptereignisse [#script-events]

Für umgeleitete UnityEvents und Aufrufe von `TriggerScriptEvent` werden die folgenden Gastexporte verwendet.

| Gastexport | Argument |
| --- | --- |
| `scripting_call_trigger_script_event(handle, namePtr, nameLen)` | Kein Nutzargument |
| `scripting_call_trigger_script_event_string(handle, namePtr, nameLen, argPtr, argLen)` | Zeichenkette |
| `scripting_call_trigger_script_event_int(handle, namePtr, nameLen, value)` | Int-Wert |
| `scripting_call_trigger_script_event_float(handle, namePtr, nameLen, value)` | Float-Wert |
| `scripting_call_trigger_script_event_bool(handle, namePtr, nameLen, value)` | Bool-Wert (als i32 übergeben) |
| `scripting_call_trigger_script_event_object(handle, namePtr, nameLen, objHandle, objTypeId)` | Objekt, gekapselt in einem Wrapper |
| `scripting_call_on_delegate_invoke(delegateId, argsPtr)` | Für Ereignisabonnements auf dem Host |

### Spielereignisse [#game-events]

| Gastexport | Ereignis oder Funktion |
| --- | --- |
| `CVR_WasmBehaviour_OnPlayerEvent(behavioursPtr, count, playerHandle, scriptEventId)` | `OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned` sowie Trigger- und Kollisionsereignisse für Spieler |
| `CVR_WasmBehaviour_OnPropEvent(behavioursPtr, count, propHandle, scriptEventId)` | `OnPropSpawned`, `OnPropDespawned` |
| `CVR_WasmBehaviour_OnPropTriggerEvent(handle, propHandle, colliderHandle, scriptEventId)` | Triggerereignisse für Props |
| `CVR_WasmBehaviour_OnPropCollisionEvent(handle, propHandle, collisionHandle, scriptEventId)` | Kollisionsereignisse für Props |
| `CVR_WasmBehaviour_OnPortalEvent(behavioursPtr, count, portalHandle, scriptEventId)` | `OnPortalCreated`, `OnPortalDestroyed` |
| `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)` | `OnInstanceOwnerChange` wird nur bei einem Wechsel des Instanzbesitzers ausgelöst. Da `Networking.GetInstanceOwner()` im aktuellen Spiel-Build keinen gültigen Spieler zurückgibt, eignet sich der Aufruf nicht zur Bestimmung des zuständigen Clients (siehe [Netzwerk](networking.md#authority-patterns)). |
| `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)` | `OnInputReady` |
| `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` | Empfang einer Netzwerknachricht |
| `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)` | Ausschließlich für Welt-VMs |
| `CVR_Input_GetInputPointer() -> i32` | Liefert bei der einmaligen Abfrage während der Initialisierung die Adresse, an die der Host `CVRInputStruct` schreibt. |

Damit CVR ein Spielereignis abonniert, muss mindestens ein Behaviour im Modul dieses Ereignis definieren (`WasmVMAnchor.definedGameEvents`). Die Übersicht der [Ereignisse](events.md) enthält alle Ereignisse, die sich in einem Skript verwenden lassen.

## Ablauf der Ereigniszustellung [#per-call-sequence]

Für jeden Aufruf zur Ereigniszustellung gilt dieselbe Reihenfolge.

1. Den Aufruf vorzeitig beenden, wenn `IsCrashed` gesetzt ist oder wenn bei einem Update- oder Spielereignis kein Behaviour aktiv ist.
2. `StartEpochTimer()` aufrufen, um `VMData.Current` zu setzen, den Zeitvorrat aufzufüllen und das Rechenbudget zu aktivieren (siehe [Grenzwerte](limits.md#compute-budget)).
3. Die Argumente per Marshalling in den Gastspeicher übertragen und den Gastexport aufrufen.
4. `StopEpochTimer()` aufrufen, um die verbrauchte Zeit vom Zeitvorrat abzuziehen und den Timerthread in den Wartezustand zu versetzen.

Der aktuelle Build fängt `TrapException` nur bei der Einrichtung der VM sowie beim Erstellen und Deserialisieren der Behaviours ab. Ein Trap während der normalen Ereigniszustellung wird im Unity-Log protokolliert, ohne die VM als abgestürzt zu markieren.

## Ausnahmebehandlung [#exception-flow]

Jede Bindung fängt Ausnahmen mit `try`/`catch` ab und übergibt sie an `WasmBindingUtils.RaiseException`.

```csharp
catch (Exception exception) {
    WasmBindingUtils.RaiseException(current, exception, "Transform_set_position_1");
}
```

`RaiseException` protokolliert die Ausnahme als Fehler und sucht die numerische ID des Ausnahmetyps, wobei die Methode auch dessen Basistypen berücksichtigt. Anschließend legt sie die UTF-8-Meldung mithilfe von `scripting_alloc` im Gastspeicher ab und ruft `scripting_raise_exception(id, msgPtr, msgLen)` auf. Da `BindingManager.Initialize` in diesem Build nur `System.Exception` mit der ID 1 registriert, erhält das Skript stets eine allgemeine Ausnahme mit der Meldung vom Host. Fängt das Skript solche Ausnahmen ab, dient der Meldungstext zur Unterscheidung, weil der Ausnahmetyp in allen Fällen gleich ist.

## Abbau der VM [#teardown]

Über `WasmRuntimeBehaviour` erhält der Gast `OnDestroy`, sofern das Behaviour dieses Ereignis definiert. Danach setzt `WasmVM.OnDestroy` den Status `Disposed` und hebt die Abonnements für Frame-Driver, Spielereignisse, Eingaben und Weltberechtigungen auf. Die Methode entfernt die Ereignishandler des Hosts, setzt `VMData.Current` zurück, gibt den Store und das Modul frei und ruft `WasmNetworkManager.UnregisterVM` auf. Beim Beenden des Spiels gibt `WasmManager.OnDestroy` beide Linker sowie die Engine und die Config frei und hält den Timerthread an.

Wird eine Welt entladen, stellt `WasmGlobalStateGuards.RestoreAll()` zusätzlich den globalen Zustand wieder her, der vor den Änderungen durch die Weltskripte bestand (siehe [Grenzwerte](limits.md#guards)).

## Quelltypen [#source]

| Typ | Zuständigkeit |
| --- | --- |
| `WasmVM` | Einrichtung und Abbau der VM, Modulcache, Ereigniszustellung und Zeitvorrat |
| `WasmRuntimeBehaviour` | Unity-Callbacks je Behaviour |
| `VMData` | VM-spezifische Daten für die API-Bindungen |
| `WasmBindingUtils` | `RaiseException` |
| `WasmScriptingBridge` | Anbindung an den Ladevorgang des Inhalts und Auswahl des Linkers |

## Verwandte Themen [#related]

Die Seite zu den [Ereignissen](events.md) führt die in Skripten nutzbaren Ereignisse auf. Die Seite zur [Architektur](architecture.md) beschreibt, wie die beteiligten Komponenten miteinander verbunden sind, und die Seite zu den [Berechtigungen](permissions.md) erläutert, welche Ausnahmen API-Bindungen auslösen können.
