---
title: Buildy testowe CCK 4.0.0
description: Buildy testowe CCK z obsługą WASM, od 4.0.0 Preview.11.WASM.1 do Preview.27-WASM.27.
tags: [wasm, changelog, history]
sourceHash: "b4e4ff841386"
---

Dziennik obejmuje buildy z zamkniętych testów, od pierwszej wersji z obsługą WASM po ostatni build `Preview.27`. Wpisy są ułożone chronologicznie, od najstarszych.

## 4.0.0-Preview.11.WASM.1 [#400-preview11wasm1]

Ten build jako pierwszy trafił do zamkniętej grupy testerów WASM.

**Wpis deweloperów**

Dodano komponent `CVRDataStore`, który nie ma powiązań z API i jest przeznaczony wyłącznie dla autorów modów. Do `CVRParameterStream` dodano `TimeSinceAFK`, a do `CVRInteractable` trafiło `DisplayGroupDetailPage`. Panel budowania wyświetla teraz podgląd panoramy, a przechwytywanie obrazu portalu dostosowano do nowych panoram uwzględniających głębię. W przypadku światów CCK pomija sprawdzanie zużycia VRAM.

Poprawiono automatyczne usuwanie konfliktów identyfikatorów sieciowych w `CVRInteractable`. Po zmianach w przesyłaniu zawartości serwer podaje stan każdego pliku, a nowy punkt końcowy obsługuje aktualizacje zmiennych i przesyłanie części zawartości. W trybie testowym CCK przetwarza teraz zawartość przed zdarzeniami cyklu życia. Usunięto też błąd adaptera występujący z najnowszą wersją LTCGI.

**WASM**

Przywrócono możliwość testowania w trybie Play Mode. Aby wywołać metodę WASM z `CVRInteractable`, wywołaj `TriggerScriptEvent` na komponencie `WasmBehaviour` i przekaż nazwę metody oznaczonej atrybutem `[ExternallyVisible]`. CCK automatycznie pobiera teraz moduł WASM i rozpakowuje go do `%APPDATA%` (w późniejszych wersjach do `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`).

**[zweryfikowano]** Build zawiera Wasmtime 22.0.0 (`Packages/Wasmtime.22.0.0/`) wraz z bibliotekami natywnymi dla Windows, Linuksa oraz macOS na x64 i arm64.

## 4.0.0-Preview.11-WASM.2 [#400-preview11-wasm2]

**Wpis deweloperów**

Rozładowywanie pierwotnych scen uniemożliwiało testowanie światów zarówno lokalnie, jak i w trybie Play Mode. Poprawka przywraca oba sposoby testowania. **WASM.** Polecenie dodane do menu przez `MenuItem` tworzy komponent `WasmBehaviour` z podstawowego szablonu.

## 4.0.0-Preview.11-WASM.3 [#400-preview11-wasm3]

**Wpis deweloperów**

**WASM.** Po aktualizacji moduł poprawnie obsługuje wywołania z komponentu Interactable.

## 4.0.0-Preview.11-WASM.4 [#400-preview11-wasm4]

Gałąź WASM, identyfikator buildu **20022802**.

**Wpis deweloperów**

Inicjalizację `EnvConfig` przesunięto na później, aby zmiana platformy docelowej podczas uruchamiania edytora nie powodowała awarii. **WASM.** Poprawka może rozwiązać problem z inicjalizacją WASM podczas budowania światów, zarówno przy testach lokalnych, jak i przy zwykłym przesyłaniu zawartości.

**[zweryfikowano]** Ponownie działa inicjalizacja `WasmScriptingBridge`, z której korzysta kod obsługi zdarzeń dodany w późniejszych buildach.

## 4.0.0-Preview.11-WASM.5 [#400-preview11-wasm5]

Gałąź WASM, identyfikator buildu **20023329**.

**Wpis deweloperów**

Podłączono obsługę zdarzeń `OnBecameVisible` i `OnBecameInvisible` oraz dodano metody `LocalPlayer.GetPosition()` i `GetRotation()`.

## 4.0.0-Preview.11-WASM.6 [#400-preview11-wasm6]

**Wpis deweloperów**

Budowanie świata nie uszkadza już danych map oświetlenia sceny docelowej. **WASM.** Dodano komponent deskryptora projektu. Moduł może działać w systemie Linux, choć obsługi tego systemu jeszcze nie sprawdzono.

## 4.0.0-Preview.12-WASM.8 [#400-preview12-wasm8]

Archiwum przechodzi od razu do buildu 8, ponieważ buildu 7 nigdy nie udostępniono publicznie.

**Wpis deweloperów**

**WASM.** Poprawiono działanie `CCKWasmProjectDescriptor`. Dodaj ten komponent do obiektu głównego zawartości, aby móc włączyć debugowanie, wymusić dołączenie wybranych skryptów, ustawić symbole preprocesora projektu i wskazać katalog zewnętrznego projektu. Wprowadzono też kolejne poprawki obsługi Linuksa oraz dodano opcję „Verbose Wasm Build”.

## 4.0.0-Preview.12-WASM.9 [#400-preview12-wasm9]

**Wpis deweloperów**

**WASM.** Powiązania wygenerowano ponownie przy użyciu poprawionego `WasmBinder` i zaktualizowano wersję modułu.

## 4.0.0-Preview.12-WASM.10 [#400-preview12-wasm10]

Tymczasowa gałąź NAK, identyfikator buildu **20249206**.

**Wpis deweloperów**

W API pojawiły się `LocalPlayer.Get/SetVelocity` oraz właściwości `LocalPlayer.Get/Set` do obsługi pozycji, obrotu i prędkości.

Po poprawkach w generatorze kodu źródłowego serializatora działają komponenty `WasmBehaviour` zdefiniowane w przestrzeniach nazw, a serializator poprawnie obsługuje automatyczne właściwości instancji. Usunięto także błąd budowania pakietów AssetBundle, który występował, gdy wygenerowana klasa pomocnicza zawierała typy bez obsługi serializacji.

**[kontekst]** Build udostępniono tymczasowo w gałęzi `NAK`, ponieważ konfiguracja budowania w gałęzi WASM przestała działać prawidłowo.

## 4.0.0-Preview.12-WASM.12 [#400-preview12-wasm12]

W tej numeracji pominięto build 11.

**Wpis deweloperów**

Dodano zdarzenia `OnPortalCreated(Portal portal)` i `OnPortalDestroyed(Portal portal)` oraz powiązania dla typów `CustomRenderTexture`, `Texture2DArray` i `Texture3D`.

Po przebudowie inicjalizacja, deserializacja i wywoływanie metod komponentu WasmBehaviour **nie wymagają już refleksji** po stronie modułu. W razie potrzeby można ją przywrócić przełącznikiem `Enable Reflection` w deskryptorze projektu.

## 4.0.0-Preview.12-WASM.13 [#400-preview12-wasm13]

Gałąź WASM, identyfikator buildu **20599241**.

**Wpis deweloperów**

Typy `List<Object>` i `List<WasmBehaviour>` są już poprawnie serializowane.

## 4.0.0-Preview.12-WASM.14 [#400-preview12-wasm14]

Gałąź WASM, ponownie użyty identyfikator buildu **20599241**.

**Wpis deweloperów**

**Nowy system uprawnień.** Część dotychczasowych operacji zablokowano celowo, na przykład `Instantiate` w propach i avatarach. Większość przypadków, w których operacje przestały działać, wynikała z tego, że domyślne uprawnienia nie były jeszcze odpowiednio dobrane do wszystkich powiązań.

Wyjątki z powiązań są teraz przekazywane do modułu WASM i zgłaszane po jego stronie, dzięki czemu nie przerywają pracy maszyny wirtualnej. Dodano też pominiętą wcześniej obsługę serializacji struktur i poprawiono działanie atrybutu `[SerializeField]`.

## 4.0.0-Preview.12-WASM.15 [#400-preview12-wasm15]

**Wpis deweloperów**

Po poprawce serializacja `sbyte` działa prawidłowo. Atrybuty używane wyłącznie w edytorze Unity (`ColorUsage`, `HideInInspector`, `Property`, `Space`, `Tooltip`, `Header`) domyślnie nie trafiają do modułu WASM. Aby je uwzględnić, ustaw symbol preprocesora `UNITY_EDITOR_ATTRIBUTES`.

## 4.0.0-Preview.13-WASM.16 [#400-preview13-wasm16]

Gałąź WASM, identyfikator buildu **20913710**.

**Wpis deweloperów**

Komponenty `WasmBehaviour` są teraz obsługiwane przez metody `Instantiate`, `AddComponent` i `GetComponent`. Poprawiono też `GetComponent`, które zwraca obiekt o rzeczywistym typie pobranego komponentu.

**Nowe API `CVRInput`.** WASM ma odrębny moduł sterowania, za którego pośrednictwem skrypty świata i własnego avatara gracza mogą ustawiać sygnały sterowania. Poprawiono również `FileStorage`, które nie tworzyło katalogów roboczych.

## 4.0.0-Preview.13-WASM.17 [#400-preview13-wasm17]

Gałąź WASM, identyfikator buildu **20940079**.

**Wpis deweloperów**

Moduł sterowania WASM poprawnie obsługuje już sygnały sterowania z VR, a `FileStorage` nie zwraca już pliku z pustym wskaźnikiem.

## 4.0.0-Preview.13-WASM.18 [#400-preview13-wasm18]

Gałąź WASM, identyfikator buildu **21097861**.

**Wpis deweloperów**

Poprawiono powiązania `GraphicsBuffer`, których potrzebują shadery obliczeniowe, i dodano powiązania dla `GeometryUtility` oraz `CVRCamera`. Pojawiły się też symbole preprocesora odpowiadające kontekstom avatara, propa i świata (`CVR_SCRIPTING_CONTEXT_{AVATAR,PROP,WORLD}`).

## 4.0.0-Preview.13-WASM.18.1 [#400-preview13-wasm181]

**Wpis deweloperów**

Biblioteka `Newtonsoft.Json` dostarczana z CCK nie wchodzi już w konflikt z innymi bibliotekami `Newtonsoft.Json`.

## 4.0.0-Preview.16-WASM.18.1 [#400-preview16-wasm181]

**Wpis deweloperów**

W wersjach Unity 2022 ponownie działa przesyłanie zawartości.

## 4.0.0-Preview.16-WASM.19 [#400-preview16-wasm19]

**Wpis deweloperów**

Moduł WASM zawiera teraz `Unity.Mathematics`. Usunięto błąd, przez który typy podlegające serializacji i zdefiniowane w kilku częściach uniemożliwiały działanie modułu. Kilka operacji wykonywanych podczas działania modułu nie wymaga już włączonej refleksji.

## 4.0.0-Preview.16-WASM.20 [#400-preview16-wasm20]

**Wpis deweloperów**

Przywrócono działanie komponentów skryptu, które dziedziczą po `WasmBehaviour` pośrednio, a poprawki umożliwiające działanie bez refleksji objęły również `Object.Instantiate`.

## 4.0.0-Preview.16-WASM.20.1 [#400-preview16-wasm201]

**Wpis deweloperów**

Zdarzenia gry znów działają.

## 4.0.0-Preview.16-WASM.20.2 [#400-preview16-wasm202]

**Wpis deweloperów**

Wszystkie zdarzenia komponentu `WasmBehaviour` ponownie działają.

## 4.0.0-Preview.16-WASM.21 [#400-preview16-wasm21]

**Wpis deweloperów**

Przebudowie serializacji towarzyszy zestaw testów wykrywających regresje. Dodano obsługę serializacji zdarzeń `UnityEvent` w komponentach `WasmBehaviour`. Tych zdarzeń można używać **wyłącznie w kodzie własnego skryptu**. Służą do tworzenia prefabów, które można podłączyć przez przeciąganie i upuszczanie bez znajomości WASM. Poprawiono także metody `GetComponent`, których wcześniej nie dostosowano do pracy bez refleksji.

## 4.0.0-Preview.22-WASM.22 [#400-preview22-wasm22]

Gałąź WASM, identyfikator buildu **22346714**.

**Wpis deweloperów**

Dodano obsługę zdarzeń `ISerializableCallbackReceiver` (OnBeforeSerialize i OnAfterDeserialize).

**Nowe API `WorldPermissions`.** Skrypt może odczytać aktualne uprawnienia i raz na sesję poprosić o ich zmianę. Do komponentu WasmBehaviour dodano zdarzenie `OnWorldPermissionsChanged`. **Dostęp do `UserId` i `Username` wymaga uprawnienia User Identity.** Przechowywanie plików podlega uprawnieniom File Storage, Read Raw Files i File Storage Limit, a pliki świata trafiają teraz do `AppData\Local\ChilloutVR\WorldData\[guid]\LocalStorage`. Aby otworzyć nowy interfejs World Permissions, wybierz Permissions w menu World Details. Świat może wyświetlić prośbę o uprawnienia raz na sesję za pomocą `WorldPermissions.RequestPermissions(...)`.

W komunikacji sieciowej identyfikator klienta DarkRift zastąpił skrót identyfikatora GUID gracza. Przebudowano też zarządzanie uchwytami w mechanizmie kontroli dostępu WASM. **Pracę maszyny wirtualnej ograniczają teraz przerwania epokowe**, które zastąpiły mechanizm paliwa Wasmtime i poprawiają wydajność. Uproszczenie serializacji pozwoliło usunąć z implementacji magiczne liczby.

## 4.0.0-Preview.27-WASM.23 [#400-preview27-wasm23]

Gałąź `feature_wasm`, identyfikator buildu **22724834**.

**Wpis deweloperów**

API **Prop** udostępnia teraz skryptom światów trzy metody (`SetCollisionExcludeLayers(LayerMask mask)`, `GetCollisionExcludeLayers()` i `ResetCollisionExcludeLayers()`). Te same metody przygotowano dla avatarów, ale ich powiązania jeszcze nie działały poprawnie.

## 4.0.0-Preview.27-WASM.24 [#400-preview27-wasm24]

Gałąź `feature_wasm`, identyfikator buildu **22727107**.

**Wpis deweloperów**

Poniższe sygnatury należą do nowego **API `WasmUtils`**.

| Sygnatura |
| --- |
| `CVRScriptObjectContext GetObjectContext()` |
| `CVRScriptScopeContext GetScopeContext(UnityEngine.Object unityObject)` |
| `CVRScriptOwnerContext GetOwnerContext()` |

Gdy powiązanie zgłasza wyjątek, Unity zapisuje w logu klasę, z której pochodzi wyjątek. Dzięki temu w kodzie modułu WASM nie trzeba obejmować każdego wywołania blokiem try/catch.

## 4.0.0-Preview.27-WASM.25 [#400-preview27-wasm25]

Gałąź `feature_wasm`, identyfikator buildu **22791065**.

**Wpis deweloperów**

Nowe metody **LocalPlayer** są dostępne wyłącznie w światach.

| Metoda | Działanie |
| --- | --- |
| `IgnoreCollision(Collider collider, bool ignore)` | Stosuje `Physics.IgnoreCollision` do wszystkich koliderów gracza. |
| `SetHeadHiddenCamera(Camera camera, bool hideHead)` | Mechanizm ukrywa głowę lokalnego gracza, gdy dla przekazanej kamery wystąpi zdarzenie `OnPreCull`. |
| `Respawn()` | brak |

Dostępne tylko w światach API **WorldSettings** wprowadza metody `SetPropVisibility(bool)` i `SetPlayerVisibility(bool)`, które działają tak samo jak odpowiednio `CVRWorld.SetPlayerPropVisibility` i `SetPlayerRemotePlayerVisibility`. Z `FileStorage` usunięto nieużywane puste implementacje `CanUseFileStorage` oraz `RequestUseFileStorage`.

**[zweryfikowano]** Warstwa pośrednia CCK dla `FileStorage` nie udostępnia już metod pomocniczych `CanUseFileStorage` ani `RequestUseFileStorage`. Aby poprosić o dostęp, wywołaj `WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true, ... })`, a w `OnWorldPermissionsChanged` uzależnij użycie API od wartości `WorldPermissions.CurrentPermissions.FileStorageApiAllowed`.

## 4.0.0-Preview.27-WASM.26 [#400-preview27-wasm26]

Gałąź `feature_wasm`, identyfikator buildu **22792582**.

**Wpis deweloperów**

| API | Metoda | Działanie |
| --- | --- | --- |
| **LocalPlayer** (tylko w światach) | `SetPositionAndRotation(Vector3 position, Quaternion rotation, bool updateGround = false)` | Jednoczesne ustawienie pozycji i obrotu działa wydajniej i bardziej przewidywalnie niż wywołanie kolejno `SetPosition` i `SetRotation`. Ustaw `updateGround = true`, aby ponownie wyznaczyć powiązanie gracza z podłożem lub platformą. |
| **LocalPlayer** (tylko w światach) | `SignalDiscontinuity()` | Wywołaj tę metodę po przeniesieniu gracza, aby symulacja fizyki avatara i interpolacja ruchu u innych graczy pominęły ruch pośredni. Dzięki temu zarówno lokalny gracz, jak i pozostali widzą natychmiastową zmianę pozycji. |
| **Networking** | `long GetServerStartTime()` | Zwraca znacznik czasu Unix (w ms) z chwili uruchomienia serwera. |
| **Networking** | `long GetServerUptime()` | Zwraca czas pracy serwera w milisekundach. |

## 4.0.0-Preview.27-WASM.27 [#400-preview27-wasm27]

Gałąź `feature_wasm`, identyfikator buildu **22810120**.

> *„Ten build wprowadza szereg niezgodnych wstecznie zmian w istniejących API. Jak już wspominaliśmy, prace projektowe i programistyczne są nadal na wczesnym etapie, dlatego takie zmiany będą dość częste. Zmiana API zwykle będzie wymagała dostosowania i ponownej kompilacji skryptów”.*

**Zmiana niezgodna wstecznie. Metody `Get*()` w miejsce właściwości.** Jak wyjaśnił zespół, nowa konwencja ma uwidocznić koszt przygotowania danych do przekazania. Obejmuje wyłącznie API udostępniane przez CVR. Zespół rozważa również dodanie przyrostka `Api` do nazw wszystkich API CVR (na przykład `PlayerApi`, `AvatarApi`, `PropApi`, `PortalApi`, `CloneApi`), aby uniknąć konfliktów z nazwą typu `UnityEngine.Avatar` i nazwą komponentu `CVRAvatar`.

**Zmiany w API Prop**

| Dotychczasowa postać | Nowa postać |
| --- | --- |
| właściwość `Spawner` | `GetSpawner()` |
| właściwość `RootObject` | `GetRootObject()` |
| właściwość `RootTransform` | `GetRootTransform()` |
| właściwość `Name` | `GetName()` |
| właściwość `ContentId` | `GetContentId()` |

**Zmiany w API Player**

| Dotychczasowa postać | Nowa postać |
| --- | --- |
| `UserId` | `GetUserId()` |
| `Username` | `GetUsername()` |
| `NetworkId` | `GetNetworkId()` |
| `GameObject` | `GetGameObject()` |
| `VoicePoint` | `GetVoicePoint()` |
| `ViewPoint` | `GetViewPoint()` |

**Zmiany w API Avatar**

| Dotychczasowa postać | Nowa postać |
| --- | --- |
| `Wearer` | `GetWearer()` |
| `RootObject` | `GetRootObject()` |
| `RootTransform` | `GetRootTransform()` |
| `Name` | `GetName()` |
| `ContentId` | `GetContentId()` |

API **Avatar** udostępnia też metody `SetCollisionExcludeLayers(LayerMask)`, `GetCollisionExcludeLayers()` oraz `ResetCollisionExcludeLayers()`.

Działa już API `CVR.Avatar` wraz z powiązaniami, co pozwala użyć na przykład `Avatar localAvatar = LocalPlayer.PlayerObject.GetWornAvatar();`. Naprawiono sprawdzanie czasu życia obiektów, które działało nieprawidłowo od czasu przebudowy obsługi uchwytów w mechanizmie kontroli dostępu. **Skrypty świata mogą odczytać `Username` bez uprawnienia User Identity.** Metoda `GetUsername()` nie wymaga już `AccessUserIdentity`, którego nadal wymaga `GetUserId()`. Powiązania Avatar, Prop i Player objęto mechanizmem przekazywania wyjątków, a wpisy w logu dotyczące tych wyjątków wskazują teraz klasę powiązania.
