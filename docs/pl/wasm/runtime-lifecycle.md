---
title: Cykl życia skryptu WASM
description: Uruchamianie skryptu z modułu wskazanego przez WasmVMAnchor, przekazywanie zdarzeń przez hosta i zwalnianie zasobów.
tags: [wasm, lifecycle]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a866cb8f0407"
---

Cykl życia skryptu zaczyna się od komponentu `WasmVMAnchor` na obiekcie głównym zawartości. Komponent ten przechowuje skompilowany moduł jako zasób `WasmModuleAsset`. Gdy ChilloutVR wczytuje zawartość, dodaje `WasmVM`, wczytuje lub kompiluje moduł, a następnie tworzy jego instancję z użyciem linkera świata albo propa. Dla każdego komponentu skryptu gra wywołuje `scripting_create_instance` i `scripting_deserialize_instance`, po czym host przekazuje modułowi zdarzenia Unity, silnika fizyki i gry przez eksportowane funkcje `scripting_call_*`.

## Etapy cyklu życia [#stages]

1. W ramach [procesu budowania](build-pipeline.md) CCK kompiluje kod C# do pliku `Assets/WasmModule.wasm`, zastępuje każdy komponent `WasmBehaviour` komponentem `WasmRuntimeBehaviour` i uzupełnia pola komponentu `WasmVMAnchor` (`behaviourInfos`, `moduleAsset`, `definedGameEvents`, `bindingVersion`).
2. Sposób wczytywania zależy od typu zawartości. W przypadku propów i avatarów `WasmScriptingBridge` korzysta z zadania wczytywania zawartości (`SetupWasmOnGameObject`), które wywołuje `WasmVM.Setup` z linkerem `WasmManager.PropLinker`. Po zdarzeniu wczytania sceny świata gra uruchamia `SetupWasmInScene` z linkerem `WasmManager.WorldLinker` dla wszystkich komponentów `WasmRuntimeBehaviour` zebranych podczas filtrowania świata.
3. Podczas inicjalizacji maszyna wirtualna wczytuje moduł i tworzy obiekt Store, po czym tworzy instancję modułu i uruchamia eksportowane funkcje inicjalizujące. Następnie tworzy instancje poszczególnych komponentów skryptu i deserializuje ich dane.
4. Funkcje obsługi zdarzeń Unity w komponentach `WasmVM` i `WasmRuntimeBehaviour` wywołują kod modułu WASM. Zdarzenia gry również powodują wywołania w module.
5. Przy usuwaniu maszyny wirtualnej `WasmVM.OnDestroy` zwalnia obiekty Store i Module. Linkery oraz obiekty Engine i Config zwalnia `WasmManager.OnDestroy` przy zamykaniu gry.

Jeśli przetwarzanie świata nastąpiło zbyt późno, co sygnalizuje wartość false w polu `FilteredInCVRWorldAwake`, mechanizm integracji WASM zapisuje w logu komunikat „World processing was done late, WASM will not be available for this world.” i pomija całą inicjalizację.

## Inicjalizacja poszczególnych maszyn wirtualnych [#setup-per-vm]

Poniższy fragment przedstawia skróconą implementację metody `WasmVM.Setup` w klasie `WasmVM`.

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

W przypadku propów i avatarów zadanie wczytywania zawartości działa w wątku roboczym, w którym wczytuje moduł i podstawia puste implementacje brakujących importów. Instancja powstaje w wątku głównym, w którym odbywają się też wszystkie wywołania funkcji modułu WASM. Każdy wyjątek zgłoszony podczas inicjalizacji trafia do logu i powoduje ustawienie flagi `IsCrashed` w maszynie wirtualnej.

### Pamięć podręczna modułu [#module-cache]

Metoda `LoadCachedWasmModule` oblicza skrót FNV-1a na podstawie bajtów modułu i szuka jego zserializowanej postaci w katalogu pamięci podręcznej zawartości. Jeśli znajdzie zapisany moduł, wczytuje go przez `Module.DeserializeFile`, a gdy klient działa w Wine lub Protonie, odtwarza go z tablicy bajtów przez `Module.Deserialize`. Jeśli wpisu brakuje, metoda kompiluje moduł przez `Module.FromBytes` i zapisuje wynik `module.Serialize()` w pamięci podręcznej. Błąd odczytu z pamięci podręcznej również powoduje kompilację modułu.

### Uzupełnianie brakujących importów [#stub-filling]

Metoda `FillNonLinkedWithEmptyStubs` sprawdza importy funkcji modułu. Jeśli linker nie definiuje importu, metoda podstawia pustą implementację, która zeruje pola przeznaczone na wynik. Dzięki temu można wczytać moduł propa importujący funkcję dostępną wyłącznie w światach albo uruchomić na starszym kliencie moduł zbudowany przy użyciu nowszego CCK.

## Tworzenie instancji komponentów skryptu [#per-behaviour-instantiation]

```csharp
long handle = _data.AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true);
_createInstance(handle, behaviour.info.behaviourId);

int state = behaviour.serializationData.MarshalSerializedObject(_data);
_deserializeInstance(handle, state);
```

Pole `behaviourId` przechowuje indeks klasy komponentu w buildzie. `WasmBuildProcessor` porządkuje klasy według skrótów FNV-1a obliczonych z ich nazw i nadaje im numery od 0, aby moduł WASM mógł na tej podstawie utworzyć instancję właściwej klasy pochodnej. Jeśli któreś z tych wywołań zakończy się pułapką WASM, gra zapisuje w logu „WasmVM threw a trap exception”, ustawia flagę `IsCrashed` i wyłącza komponent `WasmVM`.

Jeśli komponent skryptu powstaje już podczas działania gry, `WasmUtils.AddWasmBehaviour` korzysta z innej ścieżki inicjalizacji, która prowadzi przez `WasmRuntimeBehaviour.LateInitialize`.

## Eksportowane funkcje obsługi zdarzeń [#event-export-table]

Metoda `WasmVM.InitializeEvents` wyszukuje poniższe funkcje eksportowane przez moduł WASM tylko raz, a następnie przechowuje je w pamięci podręcznej.

### Cykl życia w Unity [#unity-lifecycle]

Host przekazuje zdarzenia adresowane do poszczególnych komponentów (`Awake`, `Start`, `OnEnable`, `OnDisable`, `OnDestroy`, zdarzenia renderowania i myszy oraz inne) za pośrednictwem jednej eksportowanej funkcji, `scripting_call_event(handle, scriptEventId)`, której argument `scriptEventId` pochodzi z typu wyliczeniowego `WasmScripting.Enums.ScriptEvent`.

Zdarzenia aktualizacji host przekazuje wszystkim aktywnym komponentom w jednym wywołaniu.

| Funkcja eksportowana przez moduł WASM | Miejsce wywołania |
| --- | --- |
| `scripting_call_update(behavioursPtr, count)` | `WasmVM.Update` |
| `scripting_call_post_update(...)` | `CVRFrameDriver.OnPostUpdate` |
| `scripting_call_late_update(...)` | `WasmVM.LateUpdate` |
| `scripting_call_post_late_update(...)` | `CVRFrameDriver.OnPostLateUpdate` |
| `scripting_call_fixed_update(...)` | `WasmVM.FixedUpdate` |
| `scripting_call_post_fixed_update(...)` | `CVRFrameDriver.OnPostFixedUpdate` |

Parametr `behavioursPtr` wskazuje tablicę `long[count]` zawierającą uchwyty komponentów skryptu. Przy każdym wywołaniu host przydziela miejsce na tę tablicę w pamięci modułu WASM.

### Fizyka [#physics]

| Funkcja eksportowana przez moduł WASM | Znaczenie |
| --- | --- |
| `scripting_call_on_collision_enter(handle, collisionHandle)` | `OnCollisionEnter` |
| `scripting_call_on_collision_stay(handle, collisionHandle)` | `OnCollisionStay` |
| `scripting_call_on_collision_exit(handle, collisionHandle)` | `OnCollisionExit` |
| `scripting_call_on_trigger_enter(handle, colliderHandle, colliderTypeId)` | `OnTriggerEnter` |
| `scripting_call_on_trigger_stay(handle, colliderHandle, colliderTypeId)` | `OnTriggerStay` |
| `scripting_call_on_trigger_exit(handle, colliderHandle, colliderTypeId)` | `OnTriggerExit` |

Identyfikator `colliderTypeId` pochodzi z mapy `TypeMap` i pozwala modułowi WASM opakować kolider zgodnie z jego konkretnym typem.

### Zdarzenia skryptu [#script-events]

Poniższe funkcje obsługują przepięte wywołania zdarzeń UnityEvent oraz `TriggerScriptEvent`.

| Funkcja eksportowana przez moduł WASM | Argument |
| --- | --- |
| `scripting_call_trigger_script_event(handle, namePtr, nameLen)` | brak |
| `scripting_call_trigger_script_event_string(handle, namePtr, nameLen, argPtr, argLen)` | ciąg znaków |
| `scripting_call_trigger_script_event_int(handle, namePtr, nameLen, value)` | liczba całkowita |
| `scripting_call_trigger_script_event_float(handle, namePtr, nameLen, value)` | liczba zmiennoprzecinkowa |
| `scripting_call_trigger_script_event_bool(handle, namePtr, nameLen, value)` | wartość logiczna przekazana jako i32 |
| `scripting_call_trigger_script_event_object(handle, namePtr, nameLen, objHandle, objTypeId)` | obiekt przekazywany w opakowaniu |
| `scripting_call_on_delegate_invoke(delegateId, argsPtr)` | subskrypcje zdarzeń po stronie hosta |

### Zdarzenia gry [#game-events]

| Funkcja eksportowana przez moduł WASM | Znaczenie |
| --- | --- |
| `CVR_WasmBehaviour_OnPlayerEvent(behavioursPtr, count, playerHandle, scriptEventId)` | `OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned` oraz zdarzenia kolizji i koliderów w trybie Is Trigger z udziałem graczy |
| `CVR_WasmBehaviour_OnPropEvent(behavioursPtr, count, propHandle, scriptEventId)` | `OnPropSpawned`, `OnPropDespawned` |
| `CVR_WasmBehaviour_OnPropTriggerEvent(handle, propHandle, colliderHandle, scriptEventId)` | zdarzenia koliderów w trybie Is Trigger z udziałem propów |
| `CVR_WasmBehaviour_OnPropCollisionEvent(handle, propHandle, collisionHandle, scriptEventId)` | zdarzenia kolizji z udziałem propów |
| `CVR_WasmBehaviour_OnPortalEvent(behavioursPtr, count, portalHandle, scriptEventId)` | `OnPortalCreated`, `OnPortalDestroyed` |
| `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)` | `OnInstanceOwnerChange` wyłącznie przy zmianie właściciela instancji. W obecnym buildzie gry `Networking.GetInstanceOwner()` nie zwraca rzeczywistego gracza, więc ta metoda nie nadaje się do wyznaczania klienta zarządzającego stanem. Szczegóły opisano na stronie [Komunikacja sieciowa](networking.md#authority-patterns). |
| `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)` | `OnInputReady` |
| `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` | odbiór wiadomości sieciowej |
| `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)` | tylko maszyny wirtualne światów |
| `CVR_Input_GetInputPointer() -> i32` | wskaźnik odczytywany raz przy inicjalizacji, określający miejsce, w którym host zapisuje `CVRInputStruct` |

Host subskrybuje tylko te zdarzenia gry, które definiuje choć jeden komponent skryptu w module (`WasmVMAnchor.definedGameEvents`). Pełny wykaz zdarzeń dostępnych dla skryptów zawiera strona [Zdarzenia](events.md).

## Przebieg wywołania [#per-call-sequence]

Przekazując zdarzenie, host za każdym razem wykonuje te same cztery kroki.

1. Zakończ wywołanie od razu, jeśli flaga `IsCrashed` jest ustawiona. Przy zdarzeniach aktualizacji i gry zakończ je również wtedy, gdy nie ma aktywnych komponentów skryptu.
2. Wywołaj `StartEpochTimer()`, aby ustawić `VMData.Current`, uzupełnić pulę czasu obliczeń i rozpocząć odmierzanie przydzielonego czasu. Zasady przydziału opisano na stronie [Limity](limits.md#compute-budget).
3. Przygotuj argumenty w pamięci modułu WASM, a następnie wywołaj eksportowaną funkcję.
4. Wywołaj `StopEpochTimer()`, aby odjąć wykorzystany czas od puli i wstrzymać wątek odmierzający czas.

W tym buildzie gra przechwytuje `TrapException` tylko przy inicjalizacji, tworzeniu instancji i deserializacji. Jeśli pułapka WASM wystąpi podczas obsługi zwykłego zdarzenia, Unity zapisuje ją w logu, a gra nie ustawia flagi awarii maszyny wirtualnej.

## Obsługa wyjątków [#exception-flow]

Każde powiązanie wykonuje swój kod w bloku `try`/`catch`, więc przechwycony wyjątek trafia do `WasmBindingUtils.RaiseException`.

```csharp
catch (Exception exception) {
    WasmBindingUtils.RaiseException(current, exception, "Transform_set_position_1");
}
```

Metoda `RaiseException` zapisuje wyjątek w logu jako błąd i szuka liczbowego identyfikatora jego typu, sprawdzając także kolejne typy bazowe. Następnie za pomocą `scripting_alloc` zapisuje komunikat w kodowaniu UTF-8 w pamięci modułu WASM i wywołuje `scripting_raise_exception(id, msgPtr, msgLen)`. W tym buildzie `BindingManager.Initialize` rejestruje wyłącznie `System.Exception` z identyfikatorem 1, dlatego skrypt zawsze otrzymuje wyjątek ogólny z komunikatem hosta. Jeśli kod przechwytuje takie wyjątki, rozpoznawaj je po treści komunikatu, ponieważ typ jest zawsze ten sam.

## Zwalnianie zasobów [#teardown]

Komponent `WasmRuntimeBehaviour` przekazuje modułowi WASM zdarzenie `OnDestroy`, jeśli komponent skryptu definiuje jego obsługę. Następnie `WasmVM.OnDestroy` ustawia flagę `Disposed`, usuwa subskrypcje zdarzeń związanych z przebiegiem klatki, grą, sterowaniem i uprawnieniami świata oraz odłącza funkcje obsługi zdarzeń hosta. Potem czyści `VMData.Current`, zwalnia obiekty Store i Module i wywołuje `WasmNetworkManager.UnregisterVM`. Przy zamykaniu gry `WasmManager.OnDestroy` zwalnia oba linkery oraz obiekty Engine i Config, po czym zatrzymuje wątek odmierzający czas.

Gdy gra usuwa świat z pamięci, `WasmGlobalStateGuards.RestoreAll()` przywraca też stan globalny, który zmieniły skrypty tego świata. Mechanizm opisano na stronie [Limity](limits.md#guards).

## Kod źródłowy [#source]

| Typ | Odpowiedzialność |
| --- | --- |
| `WasmVM` | Inicjalizacja, pamięć podręczna modułu, zdarzenia, pula czasu obliczeń i zwalnianie zasobów |
| `WasmRuntimeBehaviour` | Obsługa zdarzeń Unity dla poszczególnych komponentów skryptu |
| `VMData` | Dane odczytywane przez powiązania, odrębne dla każdej maszyny wirtualnej |
| `WasmBindingUtils` | `RaiseException` |
| `WasmScriptingBridge` | Uruchamianie WASM przy wczytywaniu zawartości i wybór linkera |

## Powiązana dokumentacja [#related]

Wykaz zdarzeń dostępnych dla twórców zawiera strona [Zdarzenia](events.md). Stałe zależności między elementami środowiska opisuje [Architektura](architecture.md), a wyjątki zgłaszane przez powiązania omawia strona [Uprawnienia](permissions.md).
