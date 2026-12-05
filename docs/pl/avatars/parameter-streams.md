---
title: "Strumienie parametrów"
description: "Katalog źródeł danych z CVRParameterStreamEntry.Type, które komponent CVRParameterStream może odczytywać podczas gry i zapisywać w parametrze komponentu Animator, buforze zmiennych, własnej zmiennej typu float lub parametrze komponentu Animator awatara."
tags: [avatars, animator, parameter-stream, runtime]
source: "ABI.CCK.Components.CVRParameterStreamEntry (Assembly-CSharp.dll)"
sourceHash: "52b56a6678ba"
---

Komponent `CVRParameterStream` przekazuje do twojej zawartości dane z gry, takie jak czas, stan gogli, ping, prędkość czy zdrowie. Każdy wpis odczytuje dane z jednego z poniższych źródeł i zapisuje wynik w parametrze komponentu Animator, buforze `CVRVariableBuffer`, własnej zmiennej typu float rekwizytu lub parametrze komponentu Animator awatara. W tabelach znajdziesz wszystkie wartości typu wyliczeniowego `CVRParameterStreamEntry.Type` wraz z ich identyfikatorami liczbowymi. Unity serializuje te identyfikatory, dlatego w numeracji są przerwy.

## Jak działa wpis strumienia

Każdy wpis ma następujące pola:

| Pole | Zastosowanie |
|------|--------------|
| `type` | Źródło danych do odczytu (patrz tabele poniżej). |
| `targetType` | `Animator`, `VariableBuffer`, `AvatarAnimator` lub `CustomFloat`. |
| `applicationType` | `Override`, `AddToCurrent`, `MultiplyWithStatic`, `Clamp`, `Remap`, `CompareEquals` itd. |
| `staticValue` (do `staticValue4` włącznie) | Argumenty trybów dodawania, mnożenia, porównywania, ograniczania i przeliczania zakresu. |
| `parameterName`, `target` | Miejsce zapisu wyniku. |

Metoda `CVRParameterStreamEntry.CheckUpdate(stream, slowUpdate)` działa przy każdej aktualizacji Unity, a dla celów typu `VariableBuffer` przy każdej rzadszej aktualizacji. Odczytuje dane ze źródła do lokalnej zmiennej `value` (lub `intValue`, jeśli źródło zwraca ziarno), przetwarza je według wybranego trybu i zapisuje wynik.

Sposób zapisu zależy od celu. `AvatarAnimator` zapisuje wartość tylko wtedy, gdy strumień należy do awatara lokalnego gracza. Korzysta przy tym z `PlayerSetup.ChangeAnimatorParam`, więc pomija parametry podstawowe, a parametry synchronizowane trafiają do innych graczy (patrz [Ustawianie parametrów](/avatars/parameter-setters/)). `Animator` zapisuje wartość bezpośrednio w komponencie Unity `Animator`, a `CustomFloat` zapisuje ją w `syncValues` rekwizytu.

## Katalog źródeł

### Czas

| ID | Źródło | Opis |
|----|--------|------|
| `0` | `TimeSeconds` | Lokalny czas od północy w sekundach. |
| `10` | `TimeSecondsUtc` | Czas od północy UTC w sekundach. |
| `11` | `DateTimeSecondsUtc` | Sekundy od 1970-01-01 UTC (czas uniksowy). |

### Gogle, aktywność okna i przybliżenie

| ID | Źródło | Opis |
|----|--------|------|
| `20` | `DeviceMode` | `1` w trybie VR, `0` w trybie desktopowym. |
| `30` | `HeadsetOnHead` | `1`, gdy czujnik zbliżeniowy wykrywa założone gogle. |
| `31` | `GameFocused` | `1`, gdy okno gry jest aktywne. |
| `40` | `ZoomFactor` | Bieżący współczynnik przybliżenia celownika lub widoku. |
| `50` | `ZoomFactorCurve` | Wartość `ZoomFactor` przeliczona według krzywej. |
| `130` | `TimeSinceHeadsetRemoved` | `Time.time - HeadsetLastOnHead` w sekundach. |
| `131` | `TimeSinceGameUnfocused` | `Time.time - LastFocusChangeTime` w sekundach. |
| `132` | `TimeSinceAFK` | `Time.time - TimeAFKStarted`, gdy gracz jest AFK, w przeciwnym razie `0`. |

### Oczy i wizemy

| ID | Źródło | Opis |
|----|--------|------|
| `60` / `70` | `EyeMovementLeftX` / `EyeMovementLeftY` | `EyeAngleInOut` / `EyeAngleDownUp` dla lewego oka. |
| `80` / `90` | `EyeMovementRightX` / `EyeMovementRightY` | To samo dla prawego oka. |
| `100` / `110` | `EyeBlinkingLeft` / `EyeBlinkingRight` | `blinkProgressLeft` / `blinkProgressRight`. |
| `120` | `VisemeLevel` | `LipSyncManager._visemeLoudness`. |

### Wysokość i pochylenie awatara

| ID | Źródło | Opis |
|----|--------|------|
| `400` | `AvatarHeight` | Wysokość awatara ustalona podczas automatycznej kalibracji. |
| `401` | `AvatarUpright` | Iloczyn skalarny wektora „w górę” awatara i wektora „w górę” świata. |
| `140` | `TimeSinceLocalAvatarLoaded` | `Time.time - timeAvatarLoaded`. |

### Stan lokalnego gracza

| ID | Źródło | Opis |
|----|--------|------|
| `150` | `LocalWorldDownloadPercentage` | Postęp pobierania podczas wczytywania świata (`0..1`). |
| `160` | `LocalFPS` | `1f / Time.deltaTime`. |
| `170` | `LocalPing` | `NetworkManager.GameNetworkPing`. |
| `180` | `LocalPlayerCount` | `NetworkPlayers.Count + 1` (wlicza ciebie). |
| `190` / `200` | `LocalTimeSinceFirstWorldJoin` / `LocalTimeSinceWorldJoin` | Czas w sekundach od wejścia do pierwszego świata w sesji lub do bieżącego świata. |
| `210` | `LocalPlayerMuted` | Stan wyciszenia mikrofonu, z uwzględnieniem odtwarzania mowy z TTS. |
| `220` | `LocalPlayerHudEnabled` | Ustawienie `GeneralShowHud`. |
| `230` | `LocalPlayerNameplatesEnabled` | `ShouldDisplayRemoteNameplate()`. |
| `240` | `LocalPlayerHeight` | `playerHeight`. |
| `250` / `251` | `LocalPlayerLeftControllerType` / `LocalPlayerRightControllerType` | Wartość typu wyliczeniowego `eXRControllerType`. |
| `260` | `LocalPlayerFullBodyEnabled` | `BodySystem.FullBodyActive`. |

### Spust, chwyt i trzymany obiekt

| ID | Źródło | Opis |
|----|--------|------|
| `270` / `280` | `TriggerLeftValue` / `TriggerRightValue` | `interactLeftValue` / `interactRightValue` (lewa wartość tylko w VR). |
| `290` / `300` | `GripLeftValue` / `GripRightValue` | `gripLeftValue` / `gripRightValue` (lewa wartość tylko w VR). |
| `310` / `320` | `GrippedObjectLeft` / `GrippedObjectRight` | `1`, gdy gracz trzyma obiekt w danej ręce. |

### Transform

Te źródła odczytują dane z komponentu Transform obiektu GameObject ustawionego w `target`.

| ID | Źródło | Opis |
|----|--------|------|
| `500` / `501` / `502` | `TransformGlobalPositionX/Y/Z` | Pozycja w układzie współrzędnych świata. |
| `510` / `511` / `512` | `TransformGlobalRotationX/Y/Z` | Kąty Eulera w układzie współrzędnych świata. |
| `520` / `521` / `522` | `TransformLocalPositionX/Y/Z` | Pozycja w lokalnym układzie współrzędnych. |
| `530` / `531` / `532` | `TransformLocalRotationX/Y/Z` | Kąty Eulera w lokalnym układzie współrzędnych. |

### Obszar cieczy

Jeśli odwołanie wskazuje `Avatar`, te źródła odczytują dane z `BetterBetterCharacterController`. Jeśli wskazuje `Spawnable`, odczytują je z powiązanego `FluidInfluencer`.

| ID | Źródło | Opis |
|----|--------|------|
| `600` | `FluidVolumeSubmerged` | `1`, gdy awatar jest zanurzony po ramiona lub gdy obiekt z FluidInfluencer znajduje się w cieczy. |
| `601` | `FluidVolumeDepth` | `GetImmersionDepth()` / `GetDepth()`. |
| `602` | `FluidVolumeTimeSinceEntered` | Czas w sekundach od zdarzenia wejścia do cieczy. |
| `603` | `FluidVolumeTimeSinceExit` | Czas w sekundach od zdarzenia wyjścia z cieczy. |

### Dane wejściowe

| ID | Źródło | Opis |
|----|--------|------|
| `1000` / `1001` / `1002` / `1003` / `1004` | `InputCarSteering` / `Accelerate` / `Brake` / `Handbrake` / `Boost` | Dane wejściowe sterowania pojazdem. |
| `1100` / `1101` | `InputMovementX` / `InputMovementY` | Surowe wartości `movementVector.x` / `.z`. |
| `1110` / `1111` | `InputLookX` / `InputLookY` | Surowa wartość osi rozglądania się. |
| `1120` | `InputJump` | `1`, gdy przycisk skoku jest wciśnięty. |

### Instancja

| ID | Źródło | Opis |
|----|--------|------|
| `1400` | `CurrentInstanceType` | Wartość typu wyliczeniowego `InstancePrivacyType`. |
| `1401` | `IsPrivateInstance` | `1`, gdy instancja jest prywatna. |
| `1402` | `IsPublicInstance` | `1`, gdy instancja nie jest prywatna. |
| `1403` | `IsGroupInstance` | `1`, gdy jest to instancja grupowa. |

### Rigidbody

Te źródła odczytują dane z komponentu Rigidbody przypisanego do `stream.rigidBody`.

| ID | Źródło | Opis |
|----|--------|------|
| `1600` | `RigidBodySpeed` | `velocity.magnitude`. |
| `1601` / `1602` / `1603` | `RigidBodyVelocityX/Y/Z` | Składowe prędkości w układzie współrzędnych świata. |
| `1604` / `1605` / `1606` | `RigidBodyLocalVelocityX/Y/Z` | Prędkość w lokalnym układzie współrzędnych (`InverseTransformDirection`). |
| `1610` | `RigidBodyAcceleration` | `deltaVelocity.magnitude`. |
| `1611` / `1612` / `1613` | `RigidBodyAccelerationX/Y/Z` | Składowe przyspieszenia w układzie współrzędnych świata. |
| `1614` / `1615` / `1616` | `RigidBodyLocalAccelerationX/Y/Z` | Przyspieszenie w lokalnym układzie współrzędnych. |

### Kontrolery kół

| ID | Źródło | Opis |
|----|--------|------|
| `1700` | `WheelHubControllerForwardSpeed` | `GetForwardSpeed()`. |
| `1701` | `WheelHubControllerSpeedFactor` | `GetSpeedFactor()`. |
| `1710` | `WheelHubControllerGrounded` | `1`, gdy co najmniej jedno koło dotyka podłoża. |
| `1720` | `WheelControllerGrounded` | Informacja, czy dane koło dotyka podłoża. |
| `1721` | `WheelControllerRPM` | Liczba obrotów na minutę dla danego koła. |

### Walka

| ID | Źródło | Opis |
|----|--------|------|
| `1800` | `CurrentHealth` | `CombatSystem.currentHealth` (awatar) lub `objectHealth.currentHealth` (rekwizyt). |
| `1801` | `CurrentArmor` | Odczyt jak dla zdrowia, ale zwraca bieżącą wartość pancerza. |
| `1802` | `CurrentShield` | Odczyt jak dla zdrowia, ale zwraca bieżącą wartość tarczy. |

### Agent NavMesh

| ID | Źródło | Opis |
|----|--------|------|
| `1900` | `NavMeshAgentSpeed` | `velocity.magnitude`. |
| `1901` | `NavMeshAgentRemainingDistance` | `remainingDistance`. |
| `1902` | `NavMeshAgentHasPath` | `1`, gdy `hasPath` jest prawdą. |
| `1903` | `NavMeshAgentOnOffMeshLink` | `1`, gdy agent znajduje się na połączeniu poza siatką nawigacji. |
| `1904` | `NavMeshAgentOffMeshLinkType` | Typ aktywnego połączenia, jeśli jest prawidłowe. |

### Pozostałe źródła

| ID | Źródło | Opis |
|----|--------|------|
| `2000` | `LegIsOnGround` | Informacja o kontakcie danej stopy z podłożem z `CVRLeg.IsFootOnGround()`. |
| `3000` | `IsAnyMenuOpen` | `ViewManager.IsAnyMenuOpen`. |
| `3001` | `IsMainMenuOpen` | `ViewManager.IsViewShown`. |
| `3002` | `IsQuickMenuOpen` | `CVR_MenuManager.IsViewShown`. |
| `10000` | `ChatBoxIsTyping` | `LocalPlayerBubble.IsTypingIndicatorActive`. |

### Stałe ziarna i własność

| ID | Źródło | Opis |
|----|--------|------|
| `90000` | `SeedOwner` | Suma CRC32 identyfikatora użytkownika będącego właścicielem. Dla awatara innego gracza używa `PlayerDescriptor.ownerId` awatara, dla lokalnego awatara lokalnego `ownerId`, a dla rekwizytu jego `ownerId`. Wartość jest przechowywana jako `intValue`, żeby tryb `Mod` mógł wykonać operację na liczbach całkowitych. |
| `90001` | `SeedInstance` | Suma CRC32 identyfikatora `instanceId` rekwizytu. Tylko dla rekwizytów. |
| `90010` | `IsOwner` | `1`, gdy gracz oglądający awatara lub rekwizyt jest jego właścicielem. |

:::note[Coming in public-nightly]
Od kompilacji 27128313 (2026-12-03) dziewięć dodatkowych źródeł odczytuje kolory gracza będącego właścicielem. Wartości kanałów mieszczą się w zakresie od `0` do `1`. Są to `OwnerPrimaryColorR`, `G` i `B` (od `90100` do `90102`), `OwnerSecondaryColorR`, `G` i `B` (od `90103` do `90105`) oraz `OwnerEmissionColorR`, `G` i `B` (od `90106` do `90108`). Identyfikator właściciela pochodzi z `PlayerDescriptor.ownerId` awatara (jeśli go brak, z lokalnego `ownerId`) lub z `ownerId` rekwizytu. Kolor emisji jest taki jak kolor podstawowy, jeśli właściciel wybrał go jako kolor emisji. W przeciwnym razie używany jest kolor dodatkowy. Dla odwołania do `World` te źródła nadal zwracają `0`. Gdy właściciela nie ma w instancji, zwracają domyślne kolory ChilloutVR.
:::

## Tryby zapisu

| ID | Tryb | Działanie |
|----|------|-----------|
| `0` | `Override` | `output = value` |
| `10` | `AddToCurrent` | `output = currentTargetValue + value` |
| `21` | `AddToStatic` | `output = staticValue + value` |
| `30` | `SubtractFromCurrent` | `output = currentTargetValue - value` |
| `41` | `SubtractFromStatic` | `output = staticValue - value` |
| `50` | `SubtractWithCurrent` | `output = value - currentTargetValue` |
| `61` | `SubtractWithStatic` | `output = value - staticValue` |
| `70` | `MultiplyWithCurrent` | `output = value * currentTargetValue` |
| `81` | `MultiplyWithStatic` | `output = value * staticValue` |
| `91` / `101` / `111` / `121` / `131` | `CompareLessThen` / `CompareLessThenEquals` / `CompareEquals` / `CompareMoreThenEquals` / `CompareMoreThen` | `output = (value <op> staticValue) ? 1 : 0` |
| `141` | `Mod` | `output = value % max(abs(staticValue), 0.0001)` (dla ziaren działa na liczbach całkowitych) |
| `151` | `Pow` | `output = pow(value, staticValue)` |
| `200` | `Clamp` | `output = clamp(value, staticValue, staticValue2)` |
| `201` | `Remap` | `output = remap(value, 0, 1, staticValue, staticValue2)` |
| `202` | `ClampRemap` | Najpierw ogranicza wartość, potem przelicza ją na nowy zakres, korzystając ze wszystkich czterech argumentów `staticValue*`. |
