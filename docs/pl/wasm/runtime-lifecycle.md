---
title: Cykl życia skryptu
description: Jak ChilloutVR uruchamia skrypt WASM z modułu przypisanego do WasmVMAnchor, przekazuje mu zdarzenia i zwalnia jego zasoby.
tags: [wasm, lifecycle]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a866cb8f0407"
---

Cykl życia skryptu zaczyna się od `WasmVMAnchor` na głównym obiekcie zawartości, do którego przypisany jest skompilowany `WasmModuleAsset`. Podczas wczytywania zawartości ChilloutVR dodaje `WasmVM`, wczytuje lub kompiluje moduł i tworzy jego instancję za pomocą linkera świata albo rekwizytu. Następnie dla każdego komponentu skryptowego wywołuje `scripting_create_instance` i `scripting_deserialize_instance`. Od tej chwili host przekazuje skryptowi zdarzenia Unity, fizyki i gry przez wywołania eksportowanych funkcji `scripting_call_*`.

## Etapy

1. Kompilacja. [Proces kompilacji](build-pipeline.md) kompiluje twój kod C# do pliku `Assets/WasmModule.wasm`, zastępuje każdy `WasmBehaviour` komponentem `WasmRuntimeBehaviour` i wypełnia pola `WasmVMAnchor` (`behaviourInfos`, `moduleAsset`, `definedGameEvents`, `bindingVersion`).
2. Wczytywanie zawartości. `WasmScriptingBridge` obsługuje dwie ścieżki. Rekwizyty i awatary przechodzą przez zadanie wczytywania zawartości (`SetupWasmOnGameObject`), które uruchamia `WasmVM.Setup` z `WasmManager.PropLinker`. Po zdarzeniu wczytania sceny świata `SetupWasmInScene` używa `WasmManager.WorldLinker` dla wszystkich komponentów `WasmRuntimeBehaviour` zebranych podczas filtrowania świata.
3. Inicjalizacja maszyny wirtualnej. Środowisko wczytuje moduł, tworzy Store oraz instancję modułu, uruchamia eksportowane funkcje inicjalizujące, po czym tworzy każdy komponent skryptowy i deserializuje jego dane.
4. Przekazywanie zdarzeń. Funkcje obsługi zdarzeń Unity w `WasmVM` i `WasmRuntimeBehaviour`, a także zdarzenia gry, wywołują funkcje modułu WASM.
5. Zwalnianie zasobów. `WasmVM.OnDestroy` zwalnia Store i Module. Przy zamykaniu gry `WasmManager.OnDestroy` zwalnia linkery, Engine i Config.

Jeśli świat zostanie przetworzony zbyt późno (gdy `FilteredInCVRWorldAwake` ma wartość false), most zapisze w logu komunikat „World processing was done late, WASM will not be available for this world.” i całkowicie pominie inicjalizację.

## Inicjalizacja maszyny wirtualnej

Tak wygląda skrócona wersja `WasmVM.Setup` w `WasmVM`.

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

Dla rekwizytów i awatarów zadanie wczytywania zawartości ładuje moduł i uzupełnia brakujące importy pustymi implementacjami w wątku roboczym. Tworzenie instancji i wszystkie wywołania funkcji modułu WASM odbywają się w wątku głównym. Każdy wyjątek przy inicjalizacji trafia do logu i powoduje ustawienie flagi `IsCrashed` w maszynie wirtualnej.

### Pamięć podręczna modułu

`LoadCachedWasmModule` oblicza skrót FNV-1a z bajtów modułu i szuka zserializowanego modułu w pamięci podręcznej zawartości. Jeśli go znajdzie, wczytuje go przez `Module.DeserializeFile`. Gdy klient działa pod Wine lub Protonem, odczytuje go z tablicy bajtów przez `Module.Deserialize`. Przy braku wpisu w pamięci podręcznej kompiluje moduł przez `Module.FromBytes` i zapisuje tam wynik `module.Serialize()`. Jeśli odczyt z pamięci podręcznej się nie powiedzie, też kompiluje moduł.

### Uzupełnianie brakujących importów

`FillNonLinkedWithEmptyStubs` przegląda importy funkcji modułu i dla każdego, którego linker nie definiuje, podstawia pustą implementację zerującą miejsca na wyniki. Dzięki temu moduł rekwizytu wczyta się nawet wtedy, gdy importuje funkcję dostępną tylko w świecie, a moduł skompilowany z nowszym CCK nadal uruchomi się na starszym kliencie.

## Tworzenie instancji poszczególnych komponentów

```csharp
long handle = _data.AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true);
_createInstance(handle, behaviour.info.behaviourId);

int state = behaviour.serializationData.MarshalSerializedObject(_data);
_deserializeInstance(handle, state);
```

`behaviourId` to indeks klasy komponentu w kompilacji. `WasmBuildProcessor` sortuje klasy według skrótu FNV-1a ich nazw i numeruje je od 0. Moduł WASM używa tego identyfikatora, żeby utworzyć instancję właściwej klasy pochodnej. Pułapka WASM w którymkolwiek z tych wywołań zapisuje do logu „WasmVM threw a trap exception”, ustawia `IsCrashed` i wyłącza komponent `WasmVM`.

Komponenty dodawane podczas działania przez `WasmUtils.AddWasmBehaviour` przechodzą przez `WasmRuntimeBehaviour.LateInitialize`.

## Eksportowane funkcje obsługi zdarzeń

`WasmVM.InitializeEvents` raz pobiera poniższe funkcje eksportowane przez moduł WASM i zachowuje je w pamięci podręcznej.

### Cykl życia w Unity

Zdarzenia obsługiwane osobno dla każdego komponentu (`Awake`, `Start`, `OnEnable`, `OnDisable`, `OnDestroy`, zdarzenia renderowania i myszy oraz inne) przechodzą przez jedną funkcję eksportowaną, `scripting_call_event(handle, scriptEventId)`. Wartość `scriptEventId` pochodzi z `WasmScripting.Enums.ScriptEvent`.

W przypadku zdarzeń aktualizacji jedno wywołanie obejmuje wszystkie aktywne komponenty.

| Funkcja eksportowana przez moduł WASM | Miejsce wywołania |
| --- | --- |
| `scripting_call_update(behavioursPtr, count)` | `WasmVM.Update` |
| `scripting_call_post_update(...)` | `CVRFrameDriver.OnPostUpdate` |
| `scripting_call_late_update(...)` | `WasmVM.LateUpdate` |
| `scripting_call_post_late_update(...)` | `CVRFrameDriver.OnPostLateUpdate` |
| `scripting_call_fixed_update(...)` | `WasmVM.FixedUpdate` |
| `scripting_call_post_fixed_update(...)` | `CVRFrameDriver.OnPostFixedUpdate` |

`behavioursPtr` wskazuje na tablicę `long[count]` z uchwytami komponentów skryptowych. Host przydziela na nią miejsce w pamięci modułu WASM dla każdego wywołania.

### Fizyka

| Funkcja eksportowana przez moduł WASM | Znaczenie |
| --- | --- |
| `scripting_call_on_collision_enter(handle, collisionHandle)` | `OnCollisionEnter` |
| `scripting_call_on_collision_stay(handle, collisionHandle)` | `OnCollisionStay` |
| `scripting_call_on_collision_exit(handle, collisionHandle)` | `OnCollisionExit` |
| `scripting_call_on_trigger_enter(handle, colliderHandle, colliderTypeId)` | `OnTriggerEnter` |
| `scripting_call_on_trigger_stay(handle, colliderHandle, colliderTypeId)` | `OnTriggerStay` |
| `scripting_call_on_trigger_exit(handle, colliderHandle, colliderTypeId)` | `OnTriggerExit` |

`colliderTypeId` pochodzi z `TypeMap`, dzięki czemu moduł WASM może utworzyć obiekt opakowujący dla konkretnego typu kolidera.

### Zdarzenia skryptu

Przekierowane UnityEvents i `TriggerScriptEvent` korzystają z tych funkcji.

| Funkcja eksportowana przez moduł WASM | Argument |
| --- | --- |
| `scripting_call_trigger_script_event(handle, namePtr, nameLen)` | brak |
| `scripting_call_trigger_script_event_string(handle, namePtr, nameLen, argPtr, argLen)` | ciąg znaków |
| `scripting_call_trigger_script_event_int(handle, namePtr, nameLen, value)` | wartość całkowita |
| `scripting_call_trigger_script_event_float(handle, namePtr, nameLen, value)` | wartość zmiennoprzecinkowa |
| `scripting_call_trigger_script_event_bool(handle, namePtr, nameLen, value)` | wartość logiczna przekazana jako i32 |
| `scripting_call_trigger_script_event_object(handle, namePtr, nameLen, objHandle, objTypeId)` | opakowany obiekt |
| `scripting_call_on_delegate_invoke(delegateId, argsPtr)` | subskrypcje zdarzeń po stronie hosta |

### Zdarzenia gry

| Funkcja eksportowana przez moduł WASM | Znaczenie |
| --- | --- |
| `CVR_WasmBehaviour_OnPlayerEvent(behavioursPtr, count, playerHandle, scriptEventId)` | `OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned` oraz zdarzenia wyzwalaczy i kolizji dotyczące graczy |
| `CVR_WasmBehaviour_OnPropEvent(behavioursPtr, count, propHandle, scriptEventId)` | `OnPropSpawned`, `OnPropDespawned` |
| `CVR_WasmBehaviour_OnPropTriggerEvent(handle, propHandle, colliderHandle, scriptEventId)` | zdarzenia wyzwalaczy dotyczące rekwizytów |
| `CVR_WasmBehaviour_OnPropCollisionEvent(handle, propHandle, collisionHandle, scriptEventId)` | zdarzenia kolizji rekwizytów |
| `CVR_WasmBehaviour_OnPortalEvent(behavioursPtr, count, portalHandle, scriptEventId)` | `OnPortalCreated`, `OnPortalDestroyed` |
| `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)` | `OnInstanceOwnerChange` tylko przy zmianie właściciela. W obecnej wersji gry `Networking.GetInstanceOwner()` nie zwraca rzeczywistego gracza, więc nie opieraj na nim wyboru klienta rozstrzygającego o stanie. Zobacz [Komunikacja sieciowa](networking.md#authority-patterns). |
| `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)` | `OnInputReady` |
| `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` | odebrana wiadomość sieciowa |
| `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)` | tylko maszyny wirtualne światów |
| `CVR_Input_GetInputPointer() -> i32` | odczyt raz przy inicjalizacji, wskazuje miejsce zapisu `CVRInputStruct` przez hosta |

Host subskrybuje zdarzenie gry tylko wtedy, gdy któryś komponent skryptowy w module je definiuje (`WasmVMAnchor.definedGameEvents`). Pełną listę zdarzeń, które możesz obsłużyć, znajdziesz na stronie [Zdarzenia](events.md).

## Przebieg wywołania

Przekazanie zdarzenia zawsze przebiega w czterech krokach.

1. Zakończ wywołanie od razu, jeśli ustawiono `IsCrashed` (a w przypadku zdarzeń aktualizacji i gry również wtedy, gdy żaden komponent skryptowy nie jest aktywny).
2. Wywołaj `StartEpochTimer()`, które ustawia `VMData.Current`, uzupełnia pulę czasu obliczeń i uruchamia odmierzanie przydzielonego czasu. Zobacz [Limity](limits.md#compute-budget).
3. Przenieś argumenty do pamięci modułu WASM i wywołaj eksportowaną funkcję.
4. Wywołaj `StopEpochTimer()`, które odejmuje wykorzystany czas od puli i wstrzymuje wątek zegara.

W tej kompilacji `TrapException` jest przechwytywany tylko podczas inicjalizacji, tworzenia instancji i deserializacji. Pułapka podczas zwykłego zdarzenia trafia do logu Unity, a flaga awarii maszyny wirtualnej nie jest ustawiana.

## Obsługa wyjątków

Każde powiązanie obejmuje swój kod blokiem `try`/`catch` i przekazuje wyjątki do `WasmBindingUtils.RaiseException`.

```csharp
catch (Exception exception) {
    WasmBindingUtils.RaiseException(current, exception, "Transform_set_position_1");
}
```

`RaiseException` zapisuje wyjątek w logu jako błąd, wyszukuje liczbowy identyfikator typu wyjątku (sprawdzając też jego typy bazowe), zapisuje komunikat w UTF-8 w pamięci modułu WASM za pomocą `scripting_alloc` i wywołuje `scripting_raise_exception(id, msgPtr, msgLen)`. W tej kompilacji `BindingManager.Initialize` rejestruje tylko `System.Exception` pod identyfikatorem 1. Twój skrypt zawsze dostanie więc ogólny wyjątek z komunikatem hosta. Jeśli przechwytujesz takie wyjątki, rozpoznawaj je po treści komunikatu.

## Zwalnianie zasobów

`WasmRuntimeBehaviour` przekazuje `OnDestroy` do modułu WASM, jeśli komponent skryptowy definiuje obsługę tego zdarzenia. Następnie `WasmVM.OnDestroy` ustawia `Disposed`, usuwa subskrypcje zdarzeń cyklu klatki, gry, sterowania i uprawnień świata, odłącza funkcje obsługi zdarzeń hosta, czyści `VMData.Current`, zwalnia Store i Module oraz wywołuje `WasmNetworkManager.UnregisterVM`. Przy zamykaniu gry `WasmManager.OnDestroy` zwalnia oba linkery, Engine i Config oraz zatrzymuje wątek zegara.

Przy wyładowaniu świata `WasmGlobalStateGuards.RestoreAll()` przywraca też globalny stan zmieniony przez skrypty świata. Zobacz [Limity](limits.md#guards).

## Kod źródłowy

| Źródło | Zawartość |
| --- | --- |
| `WasmVM` | Inicjalizacja, pamięć podręczna modułu, zdarzenia, pula czasu obliczeń i zwalnianie zasobów |
| `WasmRuntimeBehaviour` | Funkcje obsługi zdarzeń Unity dla poszczególnych komponentów skryptowych |
| `VMData` | Dane poszczególnych maszyn wirtualnych odczytywane przez powiązania |
| `WasmBindingUtils` | `RaiseException` |
| `WasmScriptingBridge` | Powiązanie z wczytywaniem zawartości i wybór linkera |

## Zobacz też

Na stronie [Zdarzenia](events.md) znajdziesz listę zdarzeń dostępnych dla twórców. [Architektura](architecture.md) opisuje powiązania między elementami środowiska, a [Uprawnienia](permissions.md) wyjaśnia, jakie wyjątki mogą zgłaszać powiązania.
