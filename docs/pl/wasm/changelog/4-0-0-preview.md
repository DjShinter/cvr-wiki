---
title: Kompilacje testowe 4.0.0
description: Kompilacje CCK z obsługą WASM od 4.0.0 Preview.11.WASM.1 do Preview.27-WASM.27.
tags: [wasm, changelog, history]
sourceHash: "b4e4ff841386"
---

To kompilacje z zamkniętych testów, od pierwszej wersji z WASM po ostatnią kompilację `Preview.27`. Najnowsze wpisy znajdziesz na dole strony.

## 4.0.0-Preview.11.WASM.1

Pierwsza kompilacja udostępniona zamkniętej grupie testerów WASM.

**Wpis deweloperów**

Dodano komponent `CVRDataStore` (bez powiązań, wyłącznie dla autorów modów). Do `CVRParameterStream` dodano `TimeSinceAFK`, a do `CVRInteractable` dodano `DisplayGroupDetailPage`. W panelu kompilacji pojawił się podgląd panoramy, a przechwytywanie obrazu portalu dostosowano do nowych panoram z głębią. Przy kompilacji światów pomijane jest sprawdzanie zużycia VRAM.

Naprawiono automatyczne rozwiązywanie konfliktów identyfikatorów sieciowych w `CVRInteractable`. Zmieniono przesyłanie zawartości. Serwer podaje stan przesyłania każdego pliku, a nowy punkt końcowy obsługuje aktualizowanie zmiennych i przesyłanie części zawartości. W trybie testowym zawartość jest teraz przetwarzana przed zdarzeniami cyklu życia. Naprawiono błąd adaptera LTCGI w najnowszej wersji LTCGI.

**WASM**

Naprawiono testowanie w Play Mode. `CVRInteractable` może wywoływać metody WASM. Wywołaj `TriggerScriptEvent` na swoim komponencie `WasmBehaviour` i podaj nazwę metody. Metoda musi mieć atrybut `[ExternallyVisible]`. Moduł WASM jest teraz automatycznie pobierany i rozpakowywany do `%APPDATA%` (w późniejszych wersjach do `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`).

**[zweryfikowano]** Zawiera Wasmtime 22.0.0 (`Packages/Wasmtime.22.0.0/`) oraz biblioteki natywne dla Windows, Linux, macOS-x64 i macOS-arm64.

## 4.0.0-Preview.11-WASM.2

**Wpis deweloperów**

Naprawiono błąd, przez który wyładowanie oryginalnych scen uniemożliwiało testowanie światów lokalnie lub w Play Mode. **WASM:** polecenie menu dodane przez `MenuItem` tworzy `WasmBehaviour` z podstawowego szablonu.

## 4.0.0-Preview.11-WASM.3

**Wpis deweloperów**

**WASM:** zaktualizowano moduł, żeby wywołania z Interactable działały.

## 4.0.0-Preview.11-WASM.4

Gałąź WASM, identyfikator kompilacji **20022802**.

**Wpis deweloperów**

Opóźniono inicjalizację `EnvConfig`, by zapobiec awarii przy zmianie platformy docelowej podczas uruchamiania edytora. **WASM:** wprowadzono poprawkę, która może rozwiązać problem z inicjalizacją WASM podczas kompilowania światów (w testach lokalnych i przy zwykłym przesyłaniu).

**[zweryfikowano]** Przywrócono inicjalizację `WasmScriptingBridge`, z której korzysta późniejszy kod obsługi zdarzeń.

## 4.0.0-Preview.11-WASM.5

Gałąź WASM, identyfikator kompilacji **20023329**.

**Wpis deweloperów**

Podłączono zdarzenia `OnBecameVisible` i `OnBecameInvisible`. Dodano `LocalPlayer.GetPosition()` i `GetRotation()`.

## 4.0.0-Preview.11-WASM.6

**Wpis deweloperów**

Naprawiono błąd, przez który kompilowanie świata uszkadzało dane map oświetlenia sceny docelowej. **WASM:** dodano komponent deskryptora projektu. Wprowadzono zmiany, które mogą umożliwić działanie w systemie Linux (bez testów).

## 4.0.0-Preview.12-WASM.8

Archiwum pomija kompilację 7, której publicznie nie udostępniono.

**Wpis deweloperów**

**WASM:** naprawiono `CCKWasmProjectDescriptor`. Dodaj go do głównego obiektu zawartości, aby móc włączać debugowanie, wymuszać uwzględnianie skryptów, ustawiać symbole preprocesora projektu i wskazywać katalog zewnętrznego projektu. Wprowadzono kolejne poprawki obsługi Linuksa. Dodano opcję „Verbose Wasm Build”.

## 4.0.0-Preview.12-WASM.9

**Wpis deweloperów**

**WASM:** wygenerowano powiązania ponownie za pomocą poprawionego `WasmBinder`. Zaktualizowano wersję modułu.

## 4.0.0-Preview.12-WASM.10

Tymczasowa gałąź NAK, identyfikator kompilacji **20249206**.

**Wpis deweloperów**

Dodano `LocalPlayer.Get/SetVelocity` i właściwości `LocalPlayer.Get/Set` (pozycja, obrót, prędkość).

Poprawiono generator kodu źródłowego serializatora. Komponenty `WasmBehaviour` zdefiniowane w przestrzeniach nazw już działają, a serializator poprawnie obsługuje automatyczne właściwości instancji. Naprawiono też błąd kompilacji AssetBundle wywołany przez typy, których nie dało się zserializować w wygenerowanej klasie pomocniczej.

**[kontekst]** Kompilację tymczasowo udostępniono na gałęzi `NAK` z powodu regresji w konfiguracji kompilacji gałęzi WASM.

## 4.0.0-Preview.12-WASM.12

Pominięto kompilację 11.

**Wpis deweloperów**

Dodano zdarzenia `OnPortalCreated(Portal portal)` i `OnPortalDestroyed(Portal portal)`. Dodano powiązania dla `CustomRenderTexture`, `Texture2DArray` i `Texture3D`.

Przebudowano inicjalizację, deserializację i wywoływanie metod komponentu WasmBehaviour. Te operacje **działają już bez refleksji** po stronie modułu. W razie potrzeby możesz przywrócić refleksję przełącznikiem `Enable Reflection` w deskryptorze projektu.

## 4.0.0-Preview.12-WASM.13

Gałąź WASM, identyfikator kompilacji **20599241**.

**Wpis deweloperów**

Naprawiono serializację `List<Object>` i `List<WasmBehaviour>`.

## 4.0.0-Preview.12-WASM.14

Gałąź WASM, identyfikator kompilacji **20599241** (użyty ponownie).

**Wpis deweloperów**

**Wprowadzono system uprawnień.** Część dotychczasowych operacji celowo zablokowano (np. `Instantiate` dla rekwizytów i awatarów). Większość przestała działać przypadkowo, ponieważ domyślne uprawnienia nie pasowały jeszcze do wszystkich powiązań.

Wyjątki z powiązań są przekazywane do modułu WASM i zgłaszane w nim, dzięki czemu maszyna wirtualna działa dalej. Dodano pominiętą wcześniej serializację struktur. Naprawiono działanie atrybutu `[SerializeField]`.

## 4.0.0-Preview.12-WASM.15

**Wpis deweloperów**

Naprawiono serializację `sbyte`. Atrybuty używane tylko w Unity Editor (`ColorUsage`, `HideInInspector`, `Property`, `Space`, `Tooltip`, `Header`) trafiają do skompilowanego modułu WASM tylko po ustawieniu symbolu preprocesora `UNITY_EDITOR_ATTRIBUTES`.

## 4.0.0-Preview.13-WASM.16

Gałąź WASM, identyfikator kompilacji **20913710**.

**Wpis deweloperów**

Dodano obsługę `WasmBehaviour` w `Instantiate`, `AddComponent` i `GetComponent`. Naprawiono błąd, przez który typ obiektu zwracanego przez `GetComponent` nie odpowiadał rzeczywistemu typowi pobranego komponentu.

**Dodano API `CVRInput`.** WASM ma własny moduł sterowania. Skrypty świata i własnego awatara mogą ustawiać sygnały sterowania. Naprawiono błąd, przez który `FileStorage` nie tworzył katalogów roboczych.

## 4.0.0-Preview.13-WASM.17

Gałąź WASM, identyfikator kompilacji **20940079**.

**Wpis deweloperów**

Naprawiono obsługę sygnałów sterowania VR w module sterowania WASM. Naprawiono błąd, przez który `FileStorage` zwracał plik z pustym wskaźnikiem.

## 4.0.0-Preview.13-WASM.18

Gałąź WASM, identyfikator kompilacji **21097861**.

**Wpis deweloperów**

Naprawiono powiązania `GraphicsBuffer`, potrzebne do shaderów obliczeniowych. Dodano powiązania `GeometryUtility` i `CVRCamera`. Dodano symbole preprocesora dla kontekstów awatara, rekwizytu i świata (`CVR_SCRIPTING_CONTEXT_{AVATAR,PROP,WORLD}`).

## 4.0.0-Preview.13-WASM.18.1

**Wpis deweloperów**

Usunięto konflikt biblioteki `Newtonsoft.Json` dołączonej do CCK z innymi bibliotekami `Newtonsoft.Json`.

## 4.0.0-Preview.16-WASM.18.1

**Wpis deweloperów**

Naprawiono przesyłanie zawartości w wersjach Unity 2022.

## 4.0.0-Preview.16-WASM.19

**Wpis deweloperów**

Dodano `Unity.Mathematics` do modułu WASM. Naprawiono błąd, przez który typy z obsługą serializacji i kilkoma definicjami częściowymi psuły moduł. Kilka operacji podczas działania modułu może już działać bez włączonej refleksji.

## 4.0.0-Preview.16-WASM.20

**Wpis deweloperów**

Naprawiono komponenty skryptowe, które dziedziczą pośrednio po `WasmBehaviour`. Dostosowano też `Object.Instantiate` do działania bez refleksji.

## 4.0.0-Preview.16-WASM.20.1

**Wpis deweloperów**

Przywrócono działanie zdarzeń gry.

## 4.0.0-Preview.16-WASM.20.2

**Wpis deweloperów**

Przywrócono działanie wszystkich zdarzeń `WasmBehaviour`.

## 4.0.0-Preview.16-WASM.21

**Wpis deweloperów**

Przebudowano serializację i dodano zestaw testów wykrywających regresje. Dodano serializację `UnityEvent` w komponentach `WasmBehaviour`. Tych zdarzeń możesz używać **wyłącznie we własnym kodzie**. Są przeznaczone do prefabów, które inni twórcy mogą podłączyć przez przeciąganie, bez znajomości WASM. Dostosowano pozostałe metody `GetComponent` do działania bez refleksji.

## 4.0.0-Preview.22-WASM.22

Gałąź WASM, identyfikator kompilacji **22346714**.

**Wpis deweloperów**

Dodano zdarzenia `ISerializableCallbackReceiver` (OnBeforeSerialize / OnAfterDeserialize).

**Dodano API `WorldPermissions`.** Możesz sprawdzić bieżące uprawnienia i raz na sesję poprosić o ich zmianę. Do WasmBehaviour dodano zdarzenie `OnWorldPermissionsChanged`. **Dostęp do `UserId` i `Username` wymaga uprawnienia User Identity.** Przechowywanie plików podlega uprawnieniom File Storage, Read Raw Files i File Storage Limit. Pliki świata są teraz przechowywane w `AppData\Local\ChilloutVR\WorldData\[guid]\LocalStorage`. Dodano interfejs World Permissions (w menu World Details wybierz Permissions). Świat może wyświetlić prośbę raz na sesję przez `WorldPermissions.RequestPermissions(...)`.

W obsłudze sieciowej graczy skrót identyfikatora GUID gracza zastąpiono identyfikatorem klienta DarkRift. Przebudowano zarządzanie uchwytami w mechanizmie kontroli dostępu WASM. **Do ograniczania pracy maszyny wirtualnej używane są teraz przerwania epokowe zamiast mechanizmu paliwa Wasmtime**, co poprawia wydajność. Uproszczono serializację i usunięto z niej magiczne liczby.

## 4.0.0-Preview.27-WASM.23

Gałąź `feature_wasm`, identyfikator kompilacji **22724834**.

**Wpis deweloperów**

Skrypty światów mogą używać trzech nowych metod API **Prop**. Są to `SetCollisionExcludeLayers(LayerMask mask)`, `GetCollisionExcludeLayers()` i `ResetCollisionExcludeLayers()`. Przygotowano je także dla awatarów, ale ich powiązania jeszcze nie działały poprawnie.

## 4.0.0-Preview.27-WASM.24

Gałąź `feature_wasm`, identyfikator kompilacji **22727107**.

**Wpis deweloperów**

**Dodano API `WasmUtils`.**

| Sygnatura |
| --- |
| `CVRScriptObjectContext GetObjectContext()` |
| `CVRScriptScopeContext GetScopeContext(UnityEngine.Object unityObject)` |
| `CVRScriptOwnerContext GetOwnerContext()` |

Gdy powiązanie zgłasza wyjątek, Unity zapisuje w logu nazwę klasy powiązania. Dzięki temu przy szukaniu źródła wyjątku nie musisz obejmować każdego wywołania w module WASM blokiem try/catch.

## 4.0.0-Preview.27-WASM.25

Gałąź `feature_wasm`, identyfikator kompilacji **22791065**.

**Wpis deweloperów**

Do **LocalPlayer** dodano poniższe metody, dostępne tylko w światach.

| Składowa | Uwagi |
| --- | --- |
| `IgnoreCollision(Collider collider, bool ignore)` | Wywołuje `Physics.IgnoreCollision` dla wszystkich koliderów gracza. |
| `SetHeadHiddenCamera(Camera camera, bool hideHead)` | Mechanizm ukrywania głowy chowa głowę lokalnego gracza, gdy wskazana kamera wywoła `OnPreCull`. |
| `Respawn()` | brak |

Nowe API **WorldSettings**, dostępne tylko w światach, udostępnia `SetPropVisibility(bool)` i `SetPlayerVisibility(bool)`. Działają tak samo jak `CVRWorld.SetPlayerPropVisibility` i `SetPlayerRemotePlayerVisibility`. Z `FileStorage` usunięto puste implementacje `CanUseFileStorage` i `RequestUseFileStorage`.

**[zweryfikowano]** W obecnej warstwie pośredniej CCK dla `FileStorage` nie ma metod pomocniczych `CanUseFileStorage` ani `RequestUseFileStorage`. Wywołaj `WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true, ... })`, a w `OnWorldPermissionsChanged` sprawdź `WorldPermissions.CurrentPermissions.FileStorageApiAllowed`, zanim skorzystasz z API.

## 4.0.0-Preview.27-WASM.26

Gałąź `feature_wasm`, identyfikator kompilacji **22792582**.

**Wpis deweloperów**

| API | Składowa | Uwagi |
| --- | --- | --- |
| **LocalPlayer** (tylko w światach) | `SetPositionAndRotation(Vector3 position, Quaternion rotation, bool updateGround = false)` | Działa wydajniej i bardziej przewidywalnie niż wywołanie `SetPosition`/`SetRotation` jedno po drugim. Ustaw `updateGround = true`, aby ponownie wyznaczyć powiązanie gracza z podłożem lub platformą. |
| **LocalPlayer** (tylko w światach) | `SignalDiscontinuity()` | Wywołaj po przeniesieniu gracza. Symulacja fizyki awatara i interpolacja ruchu u innych graczy pominą ruch pośredni, więc zmiana pozycji będzie natychmiastowa zarówno u ciebie, jak i u pozostałych graczy. |
| **Networking** | `long GetServerStartTime()` | Czas uruchomienia serwera jako znacznik czasu Unix (ms). |
| **Networking** | `long GetServerUptime()` | Czas pracy serwera (ms). |

## 4.0.0-Preview.27-WASM.27

Gałąź `feature_wasm`, identyfikator kompilacji **22810120**.

> *„Ta kompilacja wprowadza sporo zmian niezgodnych wstecznie w istniejących API. Jak już wspominaliśmy, wciąż jesteśmy na wczesnym etapie projektowania i rozwoju. Takie zmiany będą się zdarzały dość często i zwykle będą wymagały dostosowania i ponownej kompilacji skryptów.”*

**Zmiana niezgodna wstecznie. Właściwości zastąpiono metodami `Get*()`.** Zespół wyjaśnił, że chce w ten sposób uwidocznić koszt przygotowania danych do przekazania. Konwencja dotyczy wyłącznie API dostarczanych przez CVR. UnityEngine i biblioteki zachowują dotychczasowe nazwy. Zespół rozważa też dodanie przyrostka `Api` do nazw wszystkich API CVR (np. `PlayerApi`, `AvatarApi`, `PropApi`, `PortalApi`, `CloneApi`), aby uniknąć konfliktów nazw z `UnityEngine.Avatar` i komponentem `CVRAvatar`.

**Zmiany w Prop**

| Wcześniej | Teraz |
| --- | --- |
| właściwość `Spawner` | `GetSpawner()` |
| właściwość `RootObject` | `GetRootObject()` |
| właściwość `RootTransform` | `GetRootTransform()` |
| właściwość `Name` | `GetName()` |
| właściwość `ContentId` | `GetContentId()` |

**Zmiany w Player**

| Wcześniej | Teraz |
| --- | --- |
| `UserId` | `GetUserId()` |
| `Username` | `GetUsername()` |
| `NetworkId` | `GetNetworkId()` |
| `GameObject` | `GetGameObject()` |
| `VoicePoint` | `GetVoicePoint()` |
| `ViewPoint` | `GetViewPoint()` |

**Zmiany w Avatar**

| Wcześniej | Teraz |
| --- | --- |
| `Wearer` | `GetWearer()` |
| `RootObject` | `GetRootObject()` |
| `RootTransform` | `GetRootTransform()` |
| `Name` | `GetName()` |
| `ContentId` | `GetContentId()` |

Do **Avatar** dodano też `SetCollisionExcludeLayers(LayerMask)`, `GetCollisionExcludeLayers()` i `ResetCollisionExcludeLayers()`.

Podłączono API `CVR.Avatar` i jego powiązania. Przykład użycia to `Avatar localAvatar = LocalPlayer.PlayerObject.GetWornAvatar();`. Naprawiono sprawdzanie czasu życia obiektów, które nie działało poprawnie od czasu przebudowy obsługi uchwytów w mechanizmie kontroli dostępu. **Dostęp do `Username` w skryptach świata nie wymaga już uprawnienia User Identity.** `GetUsername()` działa bez `AccessUserIdentity`, a `GetUserId()` nadal go wymaga. Powiązania Avatar, Prop i Player objęto mechanizmem przekazywania wyjątków. Log wyjątków z powiązań podaje teraz klasę powiązania.
