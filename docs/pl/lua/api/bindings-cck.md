---
title: "Powiązania CCK i RCC"
description: "Komponenty CCK i typy Realistic Car Controller dostępne w Lua w ChilloutVR przez moduły CVR.CCK i RCC."
tags: [lua, api, bindings, cck]
source: "ABI.Scripting.CVRSTL.Common.Modules.CVR_CCKLuaModule (Assembly-CSharp.dll)"
sourceHash: "8c5786ddcee1"
---

Dwa moduły zapewniają skryptom Lua dostęp do komponentów CCK i pojazdów. Wywołanie `require("CVR.CCK")` udostępnia 83 typy komponentów CCK wraz z ich typami wyliczeniowymi i kilkoma konstruktorami, a `require("RCC")` udostępnia 20 typów Realistic Car Controller. Przy przenoszeniu starszego skryptu należy uwzględnić, że w bieżącym buildzie gry nie ma już dostępu do `CVRAvatarPickupMarker`, `SpawnablePickupMarker` ani do `ControlPermission` odtwarzacza wideo.

Poniższe tabele zawierają skrócone opisy poszczególnych typów, bez pełnych wykazów ich składowych. [Katalog powiązań](./bindings) wyjaśnia działanie typów Unity i CCK w Lua, a [strony komponentów CCK](/cck/) opisują funkcje poszczególnych komponentów. Skrypt może odczytać każdy dostępny dla niego komponent. Ustawianie pól i większość metod wymaga, aby komponent należał do zawartości, w której znajduje się skrypt. Niektóre metody działają także na komponentach innych właścicieli, na przykład `CVRSpawnable.SetValue`, większość metod `CVRPickupObject` (`ForcePickup`, `ForceRelease`, `ResetLocation`, `SetAutoHold`, metody ustawiania odradzania, `UseDown` i `UseUp`), `CVRAttachment.DeAttach`, metody zadawania obrażeń w `Health`, `ObjectHealth` i `CombatSystem`, `CVRAudioDriver.PlaySound` oraz `CallGlobalFunction`, `Crash` i `Destroy` w `CVRLuaClientBehaviour`. Skrypty z innej zawartości mogą wywołać te metody również na propach danego twórcy, dlatego prop powinien działać poprawnie także po takim wywołaniu z zewnątrz.

## `CVR.CCK` [#cvrcck]

```lua
CCK = require("CVR.CCK")
```

Moduł zawiera 83 typy CCK, pogrupowane poniżej według zastosowania. Kilka z nich działa wyłącznie w skryptach świata: `CVRVideoPlayer` i jego playlisty oraz `CVRVariableBuffer`.

### Avatary i chwytanie obiektów [#avatar--pickup]

| Typ | Opis |
| --- | --- |
| `CVRAvatar` | Główny komponent avatara: `viewPosition`, `voicePosition`, `voiceParent`, `useVisemeLipsync`, `visemeMode`, ustawienia mrugania i ruchu oczu, `WornByMe`, `WornByFriend`, `GetViewWorldPosition`, `GetVoiceWorldPosition`. |
| `CVRAvatarAdvancedTaggingEntry` | Pojedynczy wpis w zaawansowanej konfiguracji tagów avatara (typ i maska tagu). |
| `CVRPickupObject` | Komponent obsługujący chwytanie: `gripType`, `maximumGrabDistance`, `autoHold`, `disallowTheft`, `IsPickedUp`, `GrabbedBy`, `HeldBy`, `IsHeldByOther`, `IsGrabbedByMe`, `ControllerRay`. |
| `CVRAttachment` | Mocuje obiekt do kości lub trackera: `attachmentType`, `boneType`, `trackerType`, `IsAttached`, `Attach`, `DeAttach`. |
| `Pickupable`, `SnappingReference`, `CVRSnappingPoint` | Obsługa chwytania propów i dopasowywania ich do punktów. |

### Advanced Avatar Settings [#advanced-avatar-settings]

| Typ | Opis |
| --- | --- |
| `CVRAdvancedAvatarSettingsPointer` | Instancja wskaźnika menu. |
| `CVRAdvancedAvatarSettingsTrigger` | Strefa wyzwalacza Advanced Avatar Settings (AAS) i cel wskaźnika. |

### Propy i stan sieciowy [#spawnable--networked-state]

| Typ | Opis |
| --- | --- |
| `CVRSpawnable` | Główny komponent propa: `syncValues`, `subSyncs`, `SetValue`, `IsMine`, `SpawnedByMe`, `ownerId`, `propPrivacy`, `spawnableType`, `Delete`. Wywołanie `Delete()` na własnym propie usuwa go u wszystkich, jeśli wykonuje je klient gracza, który przywołał propa. Wywołanie w innym kliencie tylko go ukrywa. Metody `ForceUpdate` i `SetSyncTickRate` nadal istnieją, aby starsze skrypty się wczytywały, lecz nie wywołują żadnego efektu. |
| `CVRSpawnableValue` | Pojedyncza synchronizowana wartość propa. |
| `CVRSpawnableMenuValue` | Wartość propa powiązana z menu (tworzona przez `CCK.NewCVRSpawnableMenuValue()`). |
| `CVRSpawnableSubSync` | Synchronizacja transformacji obiektu podrzędnego propa (tworzona przez `CCK.NewCVRSpawnableSubSync()`). |
| `CVRSpawnableTrigger` | Strefa wyzwalacza na propie. |
| `CVRObjectSync`, `CVRObjectSyncTask` | Synchronizuje pozycję, obrót, stan aktywności obiektu w świecie oraz informację o graczu, który go trzyma, u wszystkich graczy w instancji. Patrz [CVR Object Sync](/cck/components/cvr-object-sync). |
| `CVRParameterStream`, `CVRParameterStreamEntry` | Przekazuje wartości z gry, takie jak czas, sygnały sterowania lub dane śledzenia, do parametrów komponentów Animator, buforów zmiennych lub synchronizowanych wartości. Patrz [CVR Parameter Stream](/cck/components/cvr-parameter-stream). |
| `CVRVariableBuffer` | Wartość zmiennoprzecinkowa, którą inne komponenty CCK mogą odczytywać i zmieniać: `value`, `defaultValue`, `SetValue`. Tylko w skryptach świata. |

### Komponenty i zachowania sterujące [#drivers]

| Typ | Opis |
| --- | --- |
| `AnimatorDriver`, `AnimatorDriverTask`, `CVRAnimatorDriver` | `AnimatorDriver` to zachowanie stanu ustawiające parametry komponentu Animator przy wejściu w stan lub wyjściu z niego, a `CVRAnimatorDriver` kopiuje wartości animowanych slotów do parametrów innych komponentów Animator. Patrz [Animator Driver](/cck/state-behaviours/animator-driver) i [CVR Animator Driver](/cck/components/cvr-animator-driver). |
| `BodyControl`, `BodyControlTask` | Zachowanie stanu, które włącza lub wyłącza IK danej części ciała lokalnego gracza. Patrz [BodyControl](/cck/state-behaviours/body-control). |
| `CVRAudioDriver`, `CVRAudioMaterialParser` | `CVRAudioDriver` przełącza klipy dźwiękowe w komponencie AudioSource (`PlaySound`, `PlayNext`, `PlayPrev`). `CVRAudioMaterialParser` kopiuje dane dźwięku do parametrów shadera. |
| `CVRMaterialDriver`, `CVRMaterialDriverTask`, `CVRMaterialUpdater`, `CVRGlobalMaterialPropertyUpdater`, `CVRGlobalShaderUpdater` | Ustawiają właściwości materiałów i shaderów na podstawie animowanych slotów, prędkości obiektu lub wartości globalnych. |
| `CVRCustomRenderTextureUpdater` | Odświeża teksturę typu Custom Render Texture. |

`CVRCustomRenderTextureUpdater` ma właściwość `updatePeriod : float`, która określa odstęp między aktualizacjami w sekundach (`0` oznacza aktualizację co klatkę). Każdy skrypt może ją odczytać, ale ustawić ją można tylko w komponencie należącym do zawartości skryptu. Patrz [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater).

### Interakcje [#interaction]

| Typ | Opis |
| --- | --- |
| `CVRInteractable` | Oznacza obiekt jako interaktywny. Metoda `CustomTrigger()` uruchamia akcje przypisane do własnego wyzwalacza, a `CustomTriggerAtIndex(int)` uruchamia pojedynczą akcję o podanym indeksie. |
| `CVRInteractableAction` | Pojedyncza akcja, którą można przypisać (`ActionRegister`, `ExecutionType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`). |
| `CVRInteractableActionData`, `CVRInteractableActionOperation` | Dane operacji akcji zależne od typu (`ActionType`). |
| `CVRToggleStatePointer`, `CVRToggleStateTrigger` | Strefy przełączania stanu. |
| `CVRAction` | Komponent oznaczający akcję. |
| `CVRPointer` | Komponent wskaźnika (menu lub interakcje). |
| `Interactable` | Typ bazowy `CVRInteractable`, więc `CVRInteractable` ma również wymienione tu składowe tylko do odczytu. `IsHovering` i `IsInteracting` określają, czy lokalny gracz wskazuje obiekt lub przytrzymuje na nim przycisk interakcji. `HoveringController` i `InteractingController` zwracają obiekt [`ControllerRay`](./bindings#cvr) lokalnego gracza, który wykonuje daną czynność (pusty obiekt, gdy takiego promienia nie ma, dlatego najpierw sprawdź `IsHovering` lub `IsInteracting`). `HoveringControllers` i `InteractingControllers` zwracają listy wszystkich takich promieni. `IsInteractable` określa, czy przycisk interakcji w ogóle działa na obiekcie, `CanInteract` czy obiekt jest obecnie dostępny do interakcji, `AllowMultipleInteractions` czy kilka promieni może jednocześnie z niego korzystać (nigdy w przypadku `CVRInteractable`), a `IsInteractableWithinRange(position)` czy `position` znajduje się wystarczająco blisko obiektu, by z niego skorzystać. |

### Świat i instancja [#world--instance]

| Typ | Opis |
| --- | --- |
| `CVRBuilderSpawnable` | Rejestracja propów po stronie świata. |
| `CVRDataStore` | Komponent magazynu danych świata. |
| `CVRDistanceConstrain`, `CVRDistanceLod`, `CVRDistanceLodGroup` | Ograniczenia i poziomy szczegółowości zależne od odległości. |
| `CVRMovementParent` | Ustawia transformację jako obiekt nadrzędny dla ruchu gracza. |
| `CVRNavController` | Sterowanie nawigacją AI po siatce nawigacji. |
| `CVRObjectCatalogCategory`, `CVRObjectCatalogEntry`, `CVRObjectLibrary` | Katalogi i biblioteki obiektów świata. |
| `CVRMirror` | Komponent lustra. |
| `CVRPortalMarker` | Znacznik miejsca docelowego portalu. |
| `CVRSkyboxManipulator` | Sterowanie skyboksem podczas działania gry. |
| `CVRCameraHelper` | Obsługa ostrosłupa widzenia kamery. |
| `CVRBlitter` | Kopiowanie tekstur typu RenderTexture z użyciem materiału. |
| `CVRSharedPhysicsController` | Sterowanie wspólną sceną fizyki. |
| `FluidVolume` | Obszar, w którym można pływać. |
| `GravityZone` | Zmiana grawitacji w obrębie strefy. |
| `GameInstanceController` | Kontroler danej instancji. |
| `ScoreBoardController`, `ScoreBoardDisplayElementsTeam` | Interfejs tablicy wyników. |
| `ControlPoint` | Punkt przejęcia jako cel rozgrywki. |

### Haptyka i śledzenie twarzy [#haptics--face-tracking]

| Typ | Opis |
| --- | --- |
| `CVRHapticZone`, `CVRHapticAreaChest` | Strefy haptyczne. |
| `CVRFaceTracking` | Dostęp do parametrów śledzenia twarzy. |
| `CVRParticleSound` | Odtwarza dźwięk przy kolizji cząstki. |

Poza zwykłymi polami komponentu `CVRFaceTracking` udostępnia poniższe składowe. Każdy skrypt może je odczytać, ale obie właściwości `PauseBuiltIn` można ustawić tylko w komponencie należącym do zawartości skryptu. Ich działanie opisano na stronie [CVR Face Tracking](/cck/components/cvr-face-tracking).

| Składowa | Opis |
| --- | --- |
| `PauseBuiltInBlinking : bool` | Do odczytu i zapisu. Określa, czy komponent może wstrzymać wbudowane mruganie, gdy mapuje ekspresję zamknięcia oka. |
| `PauseBuiltInGaze : bool` | Do odczytu i zapisu. Określa, czy komponent może wstrzymać wbudowany ruch oczu, gdy mapuje ekspresję kierunku spojrzenia. |
| `AnySyncExpressions(components) : bool, bool, bool` | Metoda statyczna dostępna jako `CCK.CVRFaceTracking.AnySyncExpressions`. Wymaga listy komponentów śledzenia twarzy w C#, której Lua nie potrafi utworzyć. Przekazanie tablicy z komponentami uzyskanymi przez `GetComponent` zgłasza błąd. W bieżącym buildzie gry metoda pomocnicza jest niedostępna w Lua. |

W skryptach napisanych dla buildów nocnych sprzed wersji 2026.4.0 usuń `IsLocal`, `OverridesBlinking`, `OverridesGaze`, `SyncUpdatedEyeExpressions`, `SyncUpdatedMouthExpressions`, `AnyBlinkingOverride` i `AnyGazeOverride`. Składowe te wycofano przed wydaniem stabilnym.

### Walka i obrażenia [#combat--damage]

| Typ | Opis |
| --- | --- |
| `CombatSystem` | Reguły walki w świecie: zdrowie, pancerz, tarcza i odradzanie lokalnego gracza. Patrz [Combat System](/cck/components/combat-system). |
| `Damage`, `DamageHit` | Zdarzenia zadania obrażeń. |
| `Health`, `ObjectHealth` | Komponenty punktów zdrowia. |
| `GunController` | Kontroler broni palnej. |
| `ForceApplicator` | Źródło siły pchającej lub odrzutu. |
| `PhysicsInfluencer` | Wpływ na fizykę poszczególnych obiektów. |

### Wideo [#video]

| Typ | Opis |
| --- | --- |
| `CVRVideoPlayer` | Tylko w skryptach świata. Odtwarzacz wideo: `Play`, `Pause`, `Next`, `Previous`, `SetVideo`, `SetTime`, `IsPlaying`, `CurrentPlaylist`, `CurrentPlaylistVideo`, `PlayerState`. |
| `CVRVideoPlayerPlaylist`, `CVRVideoPlayerPlaylistEntity` | Tylko w skryptach świata. Playlisty i ich pozycje. |

### Shadery [#shaders]

| Typ | Opis |
| --- | --- |
| `PlayerMaterialParser` | Przetwarza globalne wartości shaderów przypisane poszczególnym graczom. |

### Integracja ze skryptami [#scripting-bridge]

| Typ | Opis |
| --- | --- |
| `CVRBaseLuaBehaviour` | Klasa bazowa wszystkich komponentów skryptów Lua w CVR. Patrz [Lua Behaviour](./lua-behaviour). |
| `CVRLuaClientBehaviour` | Komponent skryptu Lua działający po stronie klienta na propach i avatarach. |
| `CVRBaseLuaBehaviour.BoundObject` | Pojedynczy wpis na liście Bound Objects (nazwa i odwołanie). |
| `CVRAssetInfo` | `AssetType`, GUID i informacje o przesłaniu zasobu na jego obiekcie głównym. |

### Typy wyliczeniowe CCK [#cck-enums]

Moduł zawiera też typy wyliczeniowe CCK, więc można bezpośrednio użyć `CCK.PropPrivacy.owner` (druga wartość to `CCK.PropPrivacy.everyone`). Dostępne typy wyliczeniowe to `ActionRegister`, `ActionType`, `AnimatorType`, `AssetType`, `AttachmentType`, `AudioDataType`, `BodyMask`, `BoneType`, `CVRAvatarVisemeMode`, `CVRAvatarVoiceParent`, `ExecutionType`, `GripType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`, `PlayerState`, `PropPrivacy`, `ReferenceType`, `RespawnBehavior`, `SpawnableType`, `Tags`, `TaskType`, `TrackerType`, `Type` (`CVRMaterialDriverTask.Type`).

### Tworzenie obiektów CCK [#creating-cck-objects]

Obiekty większości typów CCK pobiera się ze sceny, ale niektóre można utworzyć w Lua:

```lua
CCK.NewCVRDistanceLodGroup()
CCK.NewCVRObjectCatalogCategory()
CCK.NewCVRObjectCatalogEntry()
CCK.NewCVRSpawnableMenuValue()
CCK.NewCVRSpawnableSubSync()
CCK.NewCVRSpawnableValue()
```

## `RCC` (Realistic Car Controller) [#rcc-realistic-car-controller]

```lua
RCC = require("RCC")
```

| Typ | Opis |
| --- | --- |
| `RCC` | Główna klasa dostępu do RCC. Jej tworzenie i składowe statyczne działają wyłącznie w skryptach świata. |
| `RCC_CarControllerV3` | Kontroler pojazdu: gaz, hamulec, skręt, bieg, ustawienia dźwięku i uszkodzenia kół. |
| `RCC_CarControllerV3.ConfigureVehicleSubsteps` | Struktura konfiguracji podkroków symulacji fizyki. |
| `RCC_CarControllerV3.Gear` | Struktura przełożenia poszczególnych biegów. |
| `RCC_Camera`, `RCC_CinematicCamera` | Układy kamer pojazdu. |
| `RCC_Caliper`, `RCC_Exhaust`, `RCC_Light`, `RCC_Mirror` | Elementy wizualne pojazdu. |
| `RCC_Core`, `RCC_Settings`, `RCC_Version`, `RCC_AssetPaths` | Globalny stan i konfiguracja RCC. |
| `RCC_FuelStation`, `RCC_RepairStation`, `RCC_Teleporter`, `RCC_Waypoint`, `RCC_SceneManager` | Obsługa pojazdów przez obiekty umieszczane w świecie. |
| `RCC_Inputs` | Struktura sygnałów sterowania (gaz, hamulec, skręt, hamulec ręczny i sprzęgło). |

Typy wyliczeniowe modułu to `AudioType`, `IndicatorsOn`, `WheelDamage` i `WheelType`. Wszystkie są zagnieżdżone w `RCC_CarControllerV3`.
