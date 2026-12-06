---
title: "Powiązania CCK i RCC"
description: "Typy komponentów CCK i pojazdów Realistic Car Controller, z których skrypty Lua w ChilloutVR korzystają za pośrednictwem modułów CVR.CCK i RCC."
tags: [lua, api, bindings, cck]
source: "ABI.Scripting.CVRSTL.Common.Modules.CVR_CCKLuaModule (Assembly-CSharp.dll)"
sourceHash: "3e9728a02135"
---

Skrypty Lua korzystają z komponentów CCK i obsługi pojazdów za pośrednictwem dwóch modułów. Wywołanie `require("CVR.CCK")` udostępnia 83 typy komponentów CCK wraz z ich typami wyliczeniowymi i kilkoma konstruktorami, a `require("RCC")` ładuje moduł z 20 typami Realistic Car Controller. Przy przenoszeniu starszych skryptów trzeba uwzględnić, że w bieżącym buildzie gry Lua nie ma już dostępu do `CVRAvatarPickupMarker`, `SpawnablePickupMarker` ani `ControlPermission` odtwarzacza wideo.

[Katalog powiązań](./bindings) omawia zasady działania klas opakowujących, a [dokumentacja komponentów CCK](/cck/) opisuje działanie poszczególnych komponentów.

## `CVR.CCK` [#cvrcck]

```lua
CCK = require("CVR.CCK")
```

Moduł rejestruje 83 typy CCK, zestawione poniżej według zastosowania.

### Avatary i chwytanie obiektów [#avatar--pickup]

| Udostępniony typ | Opis |
| --- | --- |
| `CVRAvatar` | Główny komponent avatara udostępnia `voicePitch`, `voiceGain`, ustawienia wizemów, `CVRAvatarVisemeMode` i `CVRAvatarVoiceParent`. |
| `CVRAvatarAdvancedTaggingEntry` | Jeden wpis w zaawansowanej konfiguracji tagów avatara, obejmujący typ i maskę tagu. |
| `CVRPickupObject` | Komponent obsługujący chwytanie obiektu udostępnia `gripType`, `maximumGrabDistance`, `autoHold`, `disallowTheft`, `IsPickedUp`, `GrabbedBy`, `HeldBy`, `IsHeldByOther` i `IsGrabbedByMe`. |
| `CVRAttachment` | Komponent mocujący obiekt do kości lub trackera udostępnia `AttachmentType`, `BoneType` i `TrackerType`. |
| `Pickupable`, `SnappingReference`, `CVRSnappingPoint` | Obsługa chwytania propów i dopasowywania ich do punktów mocowania. |

### Advanced Avatar Settings (AAS) [#advanced-avatar-settings]

| Udostępniony typ | Opis |
| --- | --- |
| `CVRAdvancedAvatarSettingsPointer` | Instancja wskaźnika używanego w menu AAS. |
| `CVRAdvancedAvatarSettingsTrigger` | Strefa wyzwalacza w menu AAS, służąca jako cel wskaźnika. |

### Propy i synchronizacja stanu przez sieć [#spawnable--networked-state]

| Udostępniony typ | Opis |
| --- | --- |
| `CVRSpawnable` | Główny komponent propa udostępnia `props`, `subSyncs`, metadane przywołania, `SpawnableType` i `PropPrivacy`. |
| `CVRSpawnableValue` | Jedna z wartości propa objętych synchronizacją. |
| `CVRSpawnableMenuValue` | Wartość propa powiązana z menu, tworzona przez `CCK.NewCVRSpawnableMenuValue()`. |
| `CVRSpawnableSubSync` | Synchronizacja transformacji obiektu podrzędnego propa. Obiekt opisujący synchronizację tworzy `CCK.NewCVRSpawnableSubSync()`. |
| `CVRSpawnableTrigger` | Strefa wyzwalacza należąca do propa. |
| `CVRObjectSync`, `CVRObjectSyncTask` | Uniwersalny mechanizm synchronizacji obiektów przez sieć i zadanie sterujące jego działaniem (`TaskType`). |
| `CVRParameterStream`, `CVRParameterStreamEntry` | Parametry przesyłane przez sieć w strumieniu (`ReferenceType`). |
| `CVRVariableBuffer` | Wspólny bufor zmiennych dostępny dla skryptów. |

### Sterowniki [#drivers]

| Udostępniony typ | Opis |
| --- | --- |
| `AnimatorDriver`, `AnimatorDriverTask`, `CVRAnimatorDriver` | Zmieniają parametry komponentu Animator na podstawie danych ze źródeł CCK (`AnimatorType`). |
| `BodyControl`, `BodyControlTask` | Włączanie i wyłączanie IK ciała w określonych strefach (`BodyMask`). |
| `CVRAudioDriver`, `CVRAudioMaterialParser` | Sterowanie materiałami na podstawie sygnału dźwiękowego (`AudioDataType`). |
| `CVRMaterialDriver`, `CVRMaterialDriverTask`, `CVRMaterialUpdater`, `CVRGlobalMaterialPropertyUpdater`, `CVRGlobalShaderUpdater` | Sterowanie materiałami i shaderami w trakcie działania gry (`Type`). |
| `CVRCustomRenderTextureUpdater` | Aktualizuje teksturę typu Custom Render Texture (CRT). |

:::note[Nowości w gałęzi public-nightly]
Od buildu 27128313 (2026-12-03) klasa opakowująca `CVRCustomRenderTextureUpdater` udostępnia właściwość `updatePeriod : float`. Określa ona odstęp między aktualizacjami w sekundach (`0` oznacza aktualizację w każdej klatce). Skrypty avatarów, propów i światów mogą odczytać tę właściwość niezależnie od właściciela komponentu, a skrypty zdarzeń nie mają do niej dostępu. Zapis jest możliwy tylko wtedy, gdy komponent znajduje się w zawartości, do której należy skrypt (zakres `SELF`). Szczegóły opisuje strona [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater).
:::

### Interakcje [#interaction]

| Udostępniony typ | Opis |
| --- | --- |
| `CVRInteractable` | Oznacza obiekt jako interaktywny. Metoda `CustomTrigger()` wykonuje akcje przypisane do własnego wyzwalacza komponentu, a `CustomTriggerAtIndex(int)` wykonuje akcję o podanym indeksie. |
| `CVRInteractableAction` | Pojedyncza akcja, którą można przypisać (`ActionRegister`, `ExecutionType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`). |
| `CVRInteractableActionData`, `CVRInteractableActionOperation` | Dane operacji wykonywanej w ramach akcji, zależne od typu operacji (`ActionType`). |
| `CVRToggleStatePointer`, `CVRToggleStateTrigger` | Strefy, w których zmienia się stan przełącznika. |
| `CVRAction` | Komponent oznaczający akcję. |
| `CVRPointer` | Komponent wskaźnika używanego w menu i podczas interakcji z obiektami. |
| `Interactable` | Typ bazowy obiektów interaktywnych z przestrzeni nazw `ABI_RC.Core.InteractionSystem.Base`. |

### Świat i instancja [#world--instance]

| Udostępniony typ | Opis |
| --- | --- |
| `CVRBuilderSpawnable` | Rejestruje propy po stronie świata. |
| `CVRDataStore` | Komponent obsługujący magazyn danych świata. |
| `CVRDistanceConstrain`, `CVRDistanceLod`, `CVRDistanceLodGroup` | Ograniczenia i poziomy szczegółowości (LOD) dobierane według odległości. |
| `CVRMovementParent` | Wyznacza transformację nadrzędną, względem której porusza się gracz. |
| `CVRNavController` | Steruje siatką nawigacji używaną przez AI. |
| `CVRObjectCatalogCategory`, `CVRObjectCatalogEntry`, `CVRObjectLibrary` | Katalogi i biblioteki obiektów w świecie. |
| `CVRMirror` | Komponent lustra. |
| `CVRPortalMarker` | Wskazuje miejsce docelowe portalu. |
| `CVRSkyboxManipulator` | Pozwala zmieniać skybox w trakcie działania gry. |
| `CVRCameraHelper` | Udostępnia funkcje pomocnicze związane z bryłą widzenia kamery. |
| `CVRBlitter` | Kopiuje obraz do tekstury typu RenderTexture. |
| `CVRSharedPhysicsController` | Zarządza współdzieloną sceną fizyki. |
| `FluidVolume` | Obszar cieczy, w którym można pływać. |
| `GravityZone` | Ustawia własną grawitację w granicach strefy. |
| `GameInstanceController` | Kontroler działający w obrębie pojedynczej instancji. |
| `ScoreBoardController`, `ScoreBoardDisplayElementsTeam` | Interfejs tablicy wyników. |
| `ControlPoint` | Punkt przejęcia jako cel rozgrywki. |

### Haptyka i śledzenie twarzy [#haptics--face-tracking]

| Udostępniony typ | Opis |
| --- | --- |
| `CVRHapticZone`, `CVRHapticAreaChest` | Strefy haptyczne. |
| `CVRFaceTracking` | Udostępnia parametry śledzenia twarzy. |
| `CVRParticleSound` | Odtwarza dźwięk w chwili zderzenia cząstki. |

:::note[Nowości w gałęzi public-nightly]
Od buildu 27075534 (2026-12-02) klasa opakowująca `CVRFaceTracking` udostępnia poniższe składowe. Obowiązują te same zasady dostępu jak w przypadku dotychczasowych właściwości. Skrypty avatarów, propów i światów mogą odczytywać wartości niezależnie od właściciela komponentu, a skrypty zdarzeń nie mają do nich dostępu. Skrypt może ustawić obie właściwości `PauseBuiltIn` tylko na komponencie w zawartości, do której sam należy (zakres `SELF`). Metoda statyczna jest dostępna przez `CCK.CVRFaceTracking`. Działanie składowych opisuje strona [CVR Face Tracking](/cck/components/cvr-face-tracking).

| Składowa | Opis |
| --- | --- |
| `PauseBuiltInBlinking : bool` | Właściwość do odczytu i zapisu. Określa, czy komponent może wstrzymać wbudowane mruganie, gdy ma przypisanie dla ekspresji zamknięcia oka. |
| `PauseBuiltInGaze : bool` | Właściwość do odczytu i zapisu. Określa, czy komponent może wstrzymać wbudowany ruch oczu, gdy ma przypisanie dla ekspresji kierunku spojrzenia. |
| `AnySyncExpressions(components, out eyes, out mouth) : bool` | Metoda statyczna zwraca prawdę, jeśli co najmniej jeden aktywny komponent z listy ma włączone śledzenie twarzy i podczas ostatniej lokalnej aktualizacji przetworzył dostępne dane śledzenia oczu (z ustawionym `FaceMesh` w trybie Unified Expressions) lub ust (w dowolnym trybie). Parametry wyjściowe `eyes` i `mouth` wskazują, które dane przetworzono. Metoda pomija wszystkie zdalne kopie. |

Build 27128313 (2026-12-03) usuwa pozostałe składowe wprowadzone w buildzie 27075534, czyli `IsLocal`, `OverridesBlinking`, `OverridesGaze`, `SyncUpdatedEyeExpressions`, `SyncUpdatedMouthExpressions` oraz metody statyczne `AnyBlinkingOverride` i `AnyGazeOverride`. Jeśli skrypt korzystał z tych składowych we wcześniejszym buildzie nocnym, usuń odwołania do nich.
:::

### Walka i obrażenia [#combat--damage]

| Udostępniony typ | Opis |
| --- | --- |
| `CombatSystem` | Zestaw reguł walki (`RespawnBehavior`). |
| `Damage`, `DamageHit` | Zdarzenia związane z zadawaniem obrażeń. |
| `Health`, `ObjectHealth` | Komponenty obsługujące punkty zdrowia. |
| `GunController` | Kontroler broni palnej. |
| `ForceApplicator` | Wywiera siłę, która popycha lub odrzuca obiekt. |
| `PhysicsInfluencer` | Modyfikuje zachowanie poszczególnych obiektów w symulacji fizyki. |

### Wideo [#video]

| Udostępniony typ | Opis |
| --- | --- |
| `CVRVideoPlayer` | Odtwarzacz wideo udostępnia `Play`, `Pause`, `Next`, `Previous`, `SetVideo`, `SetTime`, `IsPlaying`, `CurrentPlaylist` i `CurrentPlaylistVideo` (`PlayerState`). |
| `CVRVideoPlayerPlaylist`, `CVRVideoPlayerPlaylistEntity` | Odtwarzanie playlist. |

### Shadery [#shaders]

| Udostępniony typ | Opis |
| --- | --- |
| `PlayerMaterialParser` | Odczytuje wartości globalnych parametrów shaderów oddzielnie dla każdego gracza. |

### Integracja ze skryptami [#scripting-bridge]

| Udostępniony typ | Opis |
| --- | --- |
| `CVRBaseLuaBehaviour` | Klasa bazowa wszystkich komponentów skryptów Lua w CVR. Więcej informacji zawiera strona [Komponent skryptu Lua](./lua-behaviour). |
| `CVRLuaClientBehaviour` | Komponent skryptu Lua w propach i avatarach, wykonywany po stronie klienta. |
| `CVRBaseLuaBehaviour.BoundObject` | Struktura przechowująca nazwę i odwołanie dla jednego wpisu na liście `BoundObjects`. |
| `CVRAssetInfo` | `AssetType`, GUID i informacje o przesłaniu, zapisane na obiekcie głównym zasobu. |

### Typy wyliczeniowe modułu CCK (dostęp bez obiektu opakowującego) [#cck-module-enums-accessed-without-a-wrapper-instance]

Moduł `CVR_CCKLuaModule` rejestruje typy wyliczeniowe przez `UserData.CreateStatic`, dzięki czemu można odwołać się do wartości bezpośrednio, na przykład przez `CCK.PropPrivacy.Private`. Wykaz obejmuje `ActionRegister`, `ActionType`, `AnimatorType`, `AssetType`, `AttachmentType`, `AudioDataType`, `BodyMask`, `BoneType`, `CVRAvatarVisemeMode`, `CVRAvatarVoiceParent`, `ExecutionType`, `GripType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`, `PlayerState`, `PropPrivacy`, `ReferenceType`, `RespawnBehavior`, `SpawnableType`, `Tags`, `TaskType`, `TrackerType` i `Type` (`CVRMaterialDriverTask.Type`).

### Konstruktory modułu CCK [#cck-module-constructors]

Obiekty większości typów CCK pobiera się ze sceny, a kilka typów można też tworzyć bezpośrednio z Lua za pomocą poniższych konstruktorów.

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

| Udostępniony typ | Opis |
| --- | --- |
| `RCC` | Główny punkt dostępu do funkcji modułu. |
| `RCC_CarControllerV3` | Kontroler pojazdu obsługuje gaz, hamulec, skręt, zmianę biegów, ustawienia dźwięku i uszkodzenia kół. |
| `RCC_CarControllerV3.ConfigureVehicleSubsteps` | Struktura konfigurująca podział kroków symulacji fizyki. |
| `RCC_CarControllerV3.Gear` | Struktura przechowująca przełożenie pojedynczego biegu. |
| `RCC_Camera`, `RCC_CinematicCamera` | Układy kamer przeznaczone do obsługi pojazdów. |
| `RCC_Caliper`, `RCC_Exhaust`, `RCC_Light`, `RCC_Mirror` | Elementy wizualne pojazdu. |
| `RCC_Core`, `RCC_Settings`, `RCC_Version`, `RCC_AssetPaths` | Dostęp do globalnego stanu i konfiguracji RCC. |
| `RCC_FuelStation`, `RCC_RepairStation`, `RCC_Teleporter`, `RCC_Waypoint`, `RCC_SceneManager` | Obiekty umieszczane w świecie na potrzeby obsługi pojazdów. |
| `RCC_Inputs` | Struktura przechowująca sygnały sterowania (gaz, hamulec, skręt, hamulec ręczny i sprzęgło). |

Wszystkie typy wyliczeniowe modułu, czyli `AudioType`, `IndicatorsOn`, `WheelDamage` i `WheelType`, są zagnieżdżone w `RCC_CarControllerV3`.
