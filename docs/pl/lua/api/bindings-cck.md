---
title: "Powiązania CCK i RCC"
description: "Komponenty CCK i typy Realistic Car Controller dostępne w Lua w ChilloutVR przez moduły CVR.CCK i RCC."
tags: [lua, api, bindings, cck]
source: "ABI.Scripting.CVRSTL.Common.Modules.CVR_CCKLuaModule (Assembly-CSharp.dll)"
sourceHash: "3e9728a02135"
---

Dwa moduły dają skryptom Lua dostęp do komponentów CCK i pojazdów. `require("CVR.CCK")` udostępnia 83 typy komponentów CCK wraz z ich typami wyliczeniowymi i kilkoma konstruktorami. `require("RCC")` udostępnia 20 typów Realistic Car Controller. Jeśli przenosisz starszy skrypt, pamiętaj, że w obecnej kompilacji gry nie ma już dostępu do `CVRAvatarPickupMarker`, `SpawnablePickupMarker` ani `ControlPermission` odtwarzacza wideo.

Ogólne zasady działania klas opakowujących znajdziesz w [katalogu powiązań](./bindings). Działanie poszczególnych komponentów opisano na [stronach komponentów CCK](/cck/).

## `CVR.CCK`

```lua
CCK = require("CVR.CCK")
```

Moduł rejestruje 83 typy CCK. Poniższe tabele grupują je według zastosowania.

### Awatar i chwytanie

| Udostępniony typ | Opis |
| --- | --- |
| `CVRAvatar` | Komponent na głównym obiekcie awatara. Udostępnia `voicePitch`, `voiceGain`, ustawienia wizemów, `CVRAvatarVisemeMode` i `CVRAvatarVoiceParent`. |
| `CVRAvatarAdvancedTaggingEntry` | Pojedynczy wpis zaawansowanego tagowania awatara (typ i maska tagu). |
| `CVRPickupObject` | Komponent do chwytania obiektów. Udostępnia `gripType`, `maximumGrabDistance`, `autoHold`, `disallowTheft`, `IsPickedUp`, `GrabbedBy`, `HeldBy`, `IsHeldByOther` i `IsGrabbedByMe`. |
| `CVRAttachment` | Mocuje obiekt do kości lub trackera. Udostępnia `AttachmentType`, `BoneType` i `TrackerType`. |
| `Pickupable`, `SnappingReference`, `CVRSnappingPoint` | Obsługa chwytania i mocowania rekwizytów. |

### Zaawansowane ustawienia awatara

| Udostępniony typ | Opis |
| --- | --- |
| `CVRAdvancedAvatarSettingsPointer` | Instancja wskaźnika menu. |
| `CVRAdvancedAvatarSettingsTrigger` | Strefa wyzwalacza AAS, na którą kierujesz wskaźnik. |

### Rekwizyty i stan synchronizowany przez sieć

| Udostępniony typ | Opis |
| --- | --- |
| `CVRSpawnable` | Komponent na głównym obiekcie rekwizytu. Udostępnia `props`, `subSyncs`, metadane przywołania, `SpawnableType` i `PropPrivacy`. |
| `CVRSpawnableValue` | Pojedyncza synchronizowana wartość rekwizytu. |
| `CVRSpawnableMenuValue` | Wartość rekwizytu powiązana z menu (utworzysz ją przez `CCK.NewCVRSpawnableMenuValue()`). |
| `CVRSpawnableSubSync` | Synchronizacja transformacji obiektu potomnego rekwizytu (utworzysz ją przez `CCK.NewCVRSpawnableSubSync()`). |
| `CVRSpawnableTrigger` | Strefa wyzwalacza na rekwizycie. |
| `CVRObjectSync`, `CVRObjectSyncTask` | Synchronizacja obiektów przez sieć i zadanie sterujące synchronizacją (`TaskType`). |
| `CVRParameterStream`, `CVRParameterStreamEntry` | Parametry przesyłane w strumieniu sieciowym (`ReferenceType`). |
| `CVRVariableBuffer` | Bufor zmiennych współdzielony przez skrypty. |

### Sterowniki

| Udostępniony typ | Opis |
| --- | --- |
| `AnimatorDriver`, `AnimatorDriverTask`, `CVRAnimatorDriver` | Sterują parametrami komponentu Animator na podstawie danych z CCK (`AnimatorType`). |
| `BodyControl`, `BodyControlTask` | Strefy włączające i wyłączające IK ciała (`BodyMask`). |
| `CVRAudioDriver`, `CVRAudioMaterialParser` | Sterują materiałami na podstawie dźwięku (`AudioDataType`). |
| `CVRMaterialDriver`, `CVRMaterialDriverTask`, `CVRMaterialUpdater`, `CVRGlobalMaterialPropertyUpdater`, `CVRGlobalShaderUpdater` | Sterują materiałami i shaderami podczas działania gry (`Type`). |
| `CVRCustomRenderTextureUpdater` | Odświeża teksturę typu Custom Render Texture (CRT). |

:::note[Coming in public-nightly]
Od kompilacji 27128313 (2026-12-03) klasa opakowująca `CVRCustomRenderTextureUpdater` ma właściwość `updatePeriod : float`, która określa odstęp między aktualizacjami w sekundach (`0` oznacza aktualizację co klatkę). Skrypty awatara, rekwizytu i świata mogą ją odczytać niezależnie od właściciela komponentu. Skrypty zdarzeń nie mają dostępu. Właściwość możesz ustawić tylko na komponencie we własnej zawartości (zakres `SELF`). Zobacz [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater).
:::

### Interakcje

| Udostępniony typ | Opis |
| --- | --- |
| `CVRInteractable` | Oznacza obiekt jako interaktywny. `CustomTrigger()` uruchamia akcje przypisane do własnego wyzwalacza, a `CustomTriggerAtIndex(int)` uruchamia jedną akcję o podanym indeksie. |
| `CVRInteractableAction` | Pojedyncza akcja, którą możesz przypisać (`ActionRegister`, `ExecutionType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`). |
| `CVRInteractableActionData`, `CVRInteractableActionOperation` | Dane operacji akcji zależne od jej typu (`ActionType`). |
| `CVRToggleStatePointer`, `CVRToggleStateTrigger` | Strefy zmiany stanu przełącznika. |
| `CVRAction` | Komponent oznaczający akcję. |
| `CVRPointer` | Komponent wskaźnika do obsługi menu i interakcji. |
| `Interactable` | Typ bazowy obiektów interaktywnych z `ABI_RC.Core.InteractionSystem.Base`. |

### Świat i instancja

| Udostępniony typ | Opis |
| --- | --- |
| `CVRBuilderSpawnable` | Rejestruje rekwizyty po stronie świata. |
| `CVRDataStore` | Komponent magazynu danych świata. |
| `CVRDistanceConstrain`, `CVRDistanceLod`, `CVRDistanceLodGroup` | Ograniczenia i poziomy szczegółowości (LOD) zależne od odległości. |
| `CVRMovementParent` | Ustawia transformację jako punkt odniesienia dla ruchu gracza. |
| `CVRNavController` | Sterownik siatki nawigacji dla AI. |
| `CVRObjectCatalogCategory`, `CVRObjectCatalogEntry`, `CVRObjectLibrary` | Katalogi i biblioteki obiektów świata. |
| `CVRMirror` | Komponent lustra. |
| `CVRPortalMarker` | Znacznik miejsca docelowego portalu. |
| `CVRSkyboxManipulator` | Steruje skyboksem podczas działania gry. |
| `CVRCameraHelper` | Funkcje pomocnicze do obsługi bryły widzenia kamery. |
| `CVRBlitter` | Kopiuje obraz do tekstury typu RenderTexture. |
| `CVRSharedPhysicsController` | Kontroler współdzielonej sceny fizyki. |
| `FluidVolume` | Obszar, w którym można pływać. |
| `GravityZone` | Zmienia grawitację wewnątrz strefy. |
| `GameInstanceController` | Kontroler instancji. |
| `ScoreBoardController`, `ScoreBoardDisplayElementsTeam` | Interfejs tablicy wyników. |
| `ControlPoint` | Punkt przejęcia. |

### Haptyka i śledzenie twarzy

| Udostępniony typ | Opis |
| --- | --- |
| `CVRHapticZone`, `CVRHapticAreaChest` | Strefy haptyczne. |
| `CVRFaceTracking` | Dostęp do parametrów śledzenia twarzy. |
| `CVRParticleSound` | Odtwarza dźwięk przy kolizji cząstki. |

:::note[Coming in public-nightly]
Od kompilacji 27075534 (2026-12-02) klasa opakowująca `CVRFaceTracking` udostępnia poniższe składowe. Tak jak w przypadku dotychczasowych właściwości skrypty awatara, rekwizytu i świata mogą je odczytać niezależnie od właściciela komponentu. Skrypty zdarzeń nie mają dostępu. Obie właściwości `PauseBuiltIn` możesz ustawić tylko na komponencie we własnej zawartości (zakres `SELF`). Metodę statyczną wywołasz przez `CCK.CVRFaceTracking`. Ich działanie opisano na stronie [CVR Face Tracking](/cck/components/cvr-face-tracking).

| Składowa | Opis |
| --- | --- |
| `PauseBuiltInBlinking : bool` | Do odczytu i zapisu. Określa, czy komponent może wstrzymać wbudowane mruganie, gdy mapuje ekspresję zamknięcia oka. |
| `PauseBuiltInGaze : bool` | Do odczytu i zapisu. Określa, czy komponent może wstrzymać wbudowany ruch oczu, gdy mapuje ekspresję kierunku spojrzenia. |
| `AnySyncExpressions(components, out eyes, out mouth) : bool` | Metoda statyczna. Zwraca prawdę, jeśli dowolny aktywny komponent z listy z włączonym śledzeniem twarzy w ostatniej lokalnej aktualizacji przetworzył dane śledzenia oczu (ustawione `FaceMesh`, tryb Unified Expressions) lub dane śledzenia ust (w dowolnym trybie). W obu przypadkach dane musiały być dostępne. `eyes` i `mouth` wskazują, które dane zostały przetworzone. Zdalne kopie nie są uwzględniane. |

Kompilacja 27128313 (2026-12-03) usuwa pozostałe składowe dodane w kompilacji 27075534, czyli `IsLocal`, `OverridesBlinking`, `OverridesGaze`, `SyncUpdatedEyeExpressions`, `SyncUpdatedMouthExpressions` oraz statyczne `AnyBlinkingOverride` i `AnyGazeOverride`. Jeśli skrypt korzystał z nich we wcześniejszej kompilacji nocnej, usuń te odwołania.
:::

### Walka i obrażenia

| Udostępniony typ | Opis |
| --- | --- |
| `CombatSystem` | Reguły walki (`RespawnBehavior`). |
| `Damage`, `DamageHit` | Zdarzenia zadania obrażeń. |
| `Health`, `ObjectHealth` | Komponenty punktów zdrowia. |
| `GunController` | Kontroler broni palnej. |
| `ForceApplicator` | Źródło siły popychającej lub odrzucającej obiekt. |
| `PhysicsInfluencer` | Wpływa na fizykę poszczególnych obiektów. |

### Wideo

| Udostępniony typ | Opis |
| --- | --- |
| `CVRVideoPlayer` | Odtwarzacz wideo. Udostępnia `Play`, `Pause`, `Next`, `Previous`, `SetVideo`, `SetTime`, `IsPlaying`, `CurrentPlaylist` i `CurrentPlaylistVideo` (`PlayerState`). |
| `CVRVideoPlayerPlaylist`, `CVRVideoPlayerPlaylistEntity` | Obsługa list odtwarzania. |

### Shadery

| Udostępniony typ | Opis |
| --- | --- |
| `PlayerMaterialParser` | Odczytuje globalne wartości shaderów dla poszczególnych graczy. |

### Integracja ze skryptami

| Udostępniony typ | Opis |
| --- | --- |
| `CVRBaseLuaBehaviour` | Klasa bazowa wszystkich komponentów Lua w CVR. Zobacz [Lua Behaviour](./lua-behaviour). |
| `CVRLuaClientBehaviour` | Komponent Lua działający po stronie klienta na rekwizytach i awatarach. |
| `CVRBaseLuaBehaviour.BoundObject` | Struktura opisująca jeden wpis `BoundObjects` (nazwa i odwołanie). |
| `CVRAssetInfo` | `AssetType`, GUID i informacje o przesłaniu na głównym obiekcie zasobu. |

### Typy wyliczeniowe modułu CCK (dostępne bez instancji klasy opakowującej)

`CVR_CCKLuaModule` rejestruje je przez `UserData.CreateStatic`, więc możesz bezpośrednio użyć zapisu `CCK.PropPrivacy.Private`. Zarejestrowane typy to `ActionRegister`, `ActionType`, `AnimatorType`, `AssetType`, `AttachmentType`, `AudioDataType`, `BodyMask`, `BoneType`, `CVRAvatarVisemeMode`, `CVRAvatarVoiceParent`, `ExecutionType`, `GripType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`, `PlayerState`, `PropPrivacy`, `ReferenceType`, `RespawnBehavior`, `SpawnableType`, `Tags`, `TaskType`, `TrackerType` i `Type` (`CVRMaterialDriverTask.Type`).

### Konstruktory modułu CCK

Większość obiektów typów CCK pobierzesz ze sceny. Niektóre możesz utworzyć w Lua.

```lua
CCK.NewCVRDistanceLodGroup()
CCK.NewCVRObjectCatalogCategory()
CCK.NewCVRObjectCatalogEntry()
CCK.NewCVRSpawnableMenuValue()
CCK.NewCVRSpawnableSubSync()
CCK.NewCVRSpawnableValue()
```

## `RCC` (Realistic Car Controller)

```lua
RCC = require("RCC")
```

| Udostępniony typ | Opis |
| --- | --- |
| `RCC` | Główny interfejs modułu. |
| `RCC_CarControllerV3` | Kontroler pojazdu. Gaz, hamulec, skręcanie, biegi, ustawienia dźwięku i uszkodzenia kół. |
| `RCC_CarControllerV3.ConfigureVehicleSubsteps` | Struktura ustawień podkroków symulacji fizyki. |
| `RCC_CarControllerV3.Gear` | Struktura przełożenia danego biegu. |
| `RCC_Camera`, `RCC_CinematicCamera` | Układy kamer pojazdu. |
| `RCC_Caliper`, `RCC_Exhaust`, `RCC_Light`, `RCC_Mirror` | Elementy wyglądu pojazdu. |
| `RCC_Core`, `RCC_Settings`, `RCC_Version`, `RCC_AssetPaths` | Globalny stan i ustawienia RCC. |
| `RCC_FuelStation`, `RCC_RepairStation`, `RCC_Teleporter`, `RCC_Waypoint`, `RCC_SceneManager` | Obsługa pojazdów przez obiekty umieszczane w świecie. |
| `RCC_Inputs` | Struktura sygnałów sterowania (gaz, hamulec, skręcanie, hamulec ręczny, sprzęgło). |

Moduł udostępnia typy wyliczeniowe `AudioType`, `IndicatorsOn`, `WheelDamage` i `WheelType`. Wszystkie są zagnieżdżone w `RCC_CarControllerV3`.
