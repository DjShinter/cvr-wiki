---
title: "Strumienie parametrów"
description: "Pełny wykaz źródeł CVRParameterStreamEntry.Type, z których komponent CVRParameterStream pobiera dane w grze i zapisuje je w parametrze komponentu Animator, buforze zmiennych, własnej zmiennej typu float propa lub parametrze komponentu Animator avatara."
tags: [avatars, animator, parameter-stream, runtime]
source: "ABI.CCK.Components.CVRParameterStreamEntry (Assembly-CSharp.dll)"
sourceHash: "964b4ade2b96"
---

Komponent `CVRParameterStream` przekazuje do zawartości dane z gry, między innymi czas, stan gogli, ping, prędkość i punkty zdrowia. Każdy wpis strumienia pobiera dane z jednego ze źródeł i zapisuje wynik w parametrze komponentu Animator, buforze `CVRVariableBuffer`, własnej zmiennej typu float propa lub parametrze komponentu Animator avatara. Tabele obejmują wszystkie wartości typu wyliczeniowego `CVRParameterStreamEntry.Type` wraz z identyfikatorami liczbowymi. W numeracji występują przerwy, ponieważ tabele podają identyfikatory w postaci serializowanej przez Unity.

## Działanie wpisu strumienia [#how-a-stream-entry-works]

Pola wpisu określają źródło danych, sposób ich przetworzenia i miejsce zapisu.

| Pole | Zastosowanie |
|------|--------------|
| `type` | Wybór źródła z katalogu poniżej. |
| `targetType` | Typ celu. Dostępne wartości to `Animator`, `VariableBuffer`, `AvatarAnimator` i `CustomFloat`. |
| `applicationType` | Tryb zapisu, na przykład `Override`, `AddToCurrent`, `MultiplyWithStatic`, `Clamp`, `Remap` lub `CompareEquals`. |
| `staticValue` (do `staticValue4` włącznie) | Argumenty używane przy dodawaniu, mnożeniu, porównywaniu, ograniczaniu wartości i przeliczaniu jej na inny zakres. |
| `parameterName`, `target` | Cel, w którym strumień zapisuje wynik. |

Metoda `CVRParameterStreamEntry.CheckUpdate(stream, slowUpdate)` działa przy każdej aktualizacji Unity, a dla celów typu `VariableBuffer` tylko w cyklu aktualizacji wykonywanym rzadziej. Umieszcza odczytaną wartość w lokalnej zmiennej `value` lub w `intValue`, jeśli źródło zwraca ziarno, po czym przetwarza ją zgodnie z wybranym trybem i zapisuje wynik.

Dla celu typu `AvatarAnimator` zapis jest możliwy tylko wtedy, gdy strumień należy do avatara lokalnego gracza. Gra korzysta wówczas z `PlayerSetup.ChangeAnimatorParam`, więc pomija parametry podstawowe, a wartości parametrów synchronizowanych przekazuje innym graczom (zob. [Mechanizmy zapisu parametrów](/avatars/parameter-setters/)). Dla celu typu `Animator` strumień zapisuje wartość bezpośrednio w komponencie `Animator` w Unity, a dla `CustomFloat` zapisuje ją w `syncValues` propa.

## Katalog źródeł danych [#source-catalogue]

### Czas [#time]

| ID | Źródło | Opis |
|----|--------|------|
| `0` | `TimeSeconds` | Liczba sekund od północy według czasu lokalnego. |
| `10` | `TimeSecondsUtc` | Liczba sekund od północy według czasu UTC. |
| `11` | `DateTimeSecondsUtc` | Liczba sekund od początku 1 stycznia 1970 r. czasu UTC (czas uniksowy). |

### Gogle, aktywność okna i przybliżenie [#headset-focus-zoom]

| ID | Źródło | Opis |
|----|--------|------|
| `20` | `DeviceMode` | W trybie VR zwraca `1`, a w trybie desktopowym `0`. |
| `30` | `HeadsetOnHead` | Zwraca `1`, dopóki czujnik zbliżeniowy wykrywa założone gogle. |
| `31` | `GameFocused` | Zwraca `1`, dopóki okno gry jest aktywne. |
| `40` | `ZoomFactor` | Aktualny współczynnik przybliżenia celownika lub widoku. |
| `50` | `ZoomFactorCurve` | Wynik przeliczenia `ZoomFactor` według krzywej. |
| `130` | `TimeSinceHeadsetRemoved` | Czas od zdjęcia gogli w sekundach (`Time.time - HeadsetLastOnHead`). |
| `131` | `TimeSinceGameUnfocused` | Czas od ostatniej zmiany aktywności okna gry, w sekundach (`Time.time - LastFocusChangeTime`). |
| `132` | `TimeSinceAFK` | Zwraca `Time.time - TimeAFKStarted` pod nieobecność gracza (AFK), a w pozostałych przypadkach `0`. |

### Ruch oczu, mruganie i wizemy [#vision-eye--viseme]

| ID | Źródło | Opis |
|----|--------|------|
| `60` / `70` | `EyeMovementLeftX` / `EyeMovementLeftY` | Kąty ruchu lewego oka (`EyeAngleInOut` i `EyeAngleDownUp`). |
| `80` / `90` | `EyeMovementRightX` / `EyeMovementRightY` | Odpowiednie kąty ruchu prawego oka. |
| `100` / `110` | `EyeBlinkingLeft` / `EyeBlinkingRight` | Postęp mrugnięcia lewego i prawego oka (`blinkProgressLeft` i `blinkProgressRight`). |
| `120` | `VisemeLevel` | `LipSyncManager._visemeLoudness`. |

### Pomiary avatara i czas od wczytania [#avatar-metrics]

| ID | Źródło | Opis |
|----|--------|------|
| `400` | `AvatarHeight` | Wysokość avatara z automatycznej kalibracji. |
| `401` | `AvatarUpright` | Iloczyn skalarny wektorów wskazujących kierunek w górę dla avatara i świata. |
| `140` | `TimeSinceLocalAvatarLoaded` | Czas od wczytania lokalnego avatara (`Time.time - timeAvatarLoaded`). |

### Stan lokalnego gracza [#local-player-state]

| ID | Źródło | Opis |
|----|--------|------|
| `150` | `LocalWorldDownloadPercentage` | Podczas wczytywania świata podaje postęp pobierania jako ułamek z zakresu `0..1`. |
| `160` | `LocalFPS` | Liczba klatek na sekundę obliczana jako `1f / Time.deltaTime`. |
| `170` | `LocalPing` | Ping odczytany z `NetworkManager.GameNetworkPing`. |
| `180` | `LocalPlayerCount` | Liczba graczy łącznie z lokalnym graczem (`NetworkPlayers.Count + 1`). |
| `190` / `200` | `LocalTimeSinceFirstWorldJoin` / `LocalTimeSinceWorldJoin` | Liczba sekund od dołączenia odpowiednio do pierwszego świata w sesji i do bieżącego świata. |
| `210` | `LocalPlayerMuted` | Stan wyciszenia mikrofonu uwzględniający odtwarzanie mowy syntetycznej. |
| `220` | `LocalPlayerHudEnabled` | Wartość ustawienia `GeneralShowHud`. |
| `230` | `LocalPlayerNameplatesEnabled` | Wynik metody `ShouldDisplayRemoteNameplate()`. |
| `240` | `LocalPlayerHeight` | Wysokość gracza zapisana w `playerHeight`. |
| `250` / `251` | `LocalPlayerLeftControllerType` / `LocalPlayerRightControllerType` | Typ lewego lub prawego kontrolera zapisany jako wartość typu wyliczeniowego `eXRControllerType`. |
| `260` | `LocalPlayerFullBodyEnabled` | Stan śledzenia całego ciała według `BodySystem.FullBodyActive`. |

### Spust, chwyt i trzymane obiekty [#trigger-grip-grabbed-object]

| ID | Źródło | Opis |
|----|--------|------|
| `270` / `280` | `TriggerLeftValue` / `TriggerRightValue` | Wartości `interactLeftValue` i `interactRightValue`. Odczyt po lewej stronie jest dostępny tylko w VR. |
| `290` / `300` | `GripLeftValue` / `GripRightValue` | Wartości `gripLeftValue` i `gripRightValue`. Odczyt po lewej stronie jest dostępny tylko w VR. |
| `310` / `320` | `GrippedObjectLeft` / `GrippedObjectRight` | Zwraca `1`, jeśli gracz trzyma obiekt lewą lub prawą ręką, zależnie od źródła. |

### Transform [#transform]

Źródłem danych jest komponent Transform obiektu GameObject wskazanego w polu `target`.

| ID | Źródło | Opis |
|----|--------|------|
| `500` / `501` / `502` | `TransformGlobalPositionX/Y/Z` | Współrzędne pozycji w układzie świata. |
| `510` / `511` / `512` | `TransformGlobalRotationX/Y/Z` | Obrót w układzie współrzędnych świata, wyrażony kątami Eulera. |
| `520` / `521` / `522` | `TransformLocalPositionX/Y/Z` | Współrzędne pozycji w układzie lokalnym. |
| `530` / `531` / `532` | `TransformLocalRotationX/Y/Z` | Obrót w lokalnym układzie współrzędnych, wyrażony kątami Eulera. |

### Obszar cieczy [#fluid-volume]

Przy odwołaniu typu `Avatar` dane pochodzą z `BetterBetterCharacterController`, a przy odwołaniu typu `Spawnable` z powiązanego komponentu `FluidInfluencer`.

| ID | Źródło | Opis |
|----|--------|------|
| `600` | `FluidVolumeSubmerged` | Zwraca `1`, jeśli avatar jest zanurzony po ramiona lub obiekt z komponentem FluidInfluencer znajduje się w cieczy. |
| `601` | `FluidVolumeDepth` | Głębokość zwracana przez `GetImmersionDepth()` lub `GetDepth()`. |
| `602` | `FluidVolumeTimeSinceEntered` | Liczba sekund od zdarzenia wejścia do cieczy. |
| `603` | `FluidVolumeTimeSinceExit` | Liczba sekund od zdarzenia wyjścia z cieczy. |

### Sygnały sterowania [#input]

| ID | Źródło | Opis |
|----|--------|------|
| `1000` / `1001` / `1002` / `1003` / `1004` | `InputCarSteering` / `Accelerate` / `Brake` / `Handbrake` / `Boost` | Sygnały sterowania pojazdem. |
| `1100` / `1101` | `InputMovementX` / `InputMovementY` | Wartości `movementVector.x` i `.z` przed przetworzeniem. |
| `1110` / `1111` | `InputLookX` / `InputLookY` | Nieprzetworzona wartość odpowiedniej osi rozglądania się. |
| `1120` | `InputJump` | Zwraca `1`, dopóki gracz trzyma wciśnięty przycisk skoku. |

### Instancja [#instance]

| ID | Źródło | Opis |
|----|--------|------|
| `1400` | `CurrentInstanceType` | Poziom prywatności instancji jako wartość typu wyliczeniowego `InstancePrivacyType`. |
| `1401` | `IsPrivateInstance` | Zwraca `1` dla instancji prywatnej. |
| `1402` | `IsPublicInstance` | Zwraca `1`, jeśli instancja nie jest prywatna. |
| `1403` | `IsGroupInstance` | Zwraca `1` dla instancji grupowej. |

### Rigidbody [#rigidbody]

Źródła korzystają z komponentu Rigidbody wskazanego w `stream.rigidBody`.

| ID | Źródło | Opis |
|----|--------|------|
| `1600` | `RigidBodySpeed` | Długość wektora prędkości (`velocity.magnitude`). |
| `1601` / `1602` / `1603` | `RigidBodyVelocityX/Y/Z` | Składowe wektora prędkości w układzie współrzędnych świata. |
| `1604` / `1605` / `1606` | `RigidBodyLocalVelocityX/Y/Z` | Składowe prędkości po przeliczeniu na lokalny układ współrzędnych (`InverseTransformDirection`). |
| `1610` | `RigidBodyAcceleration` | `deltaVelocity.magnitude`. |
| `1611` / `1612` / `1613` | `RigidBodyAccelerationX/Y/Z` | Składowe wektora przyspieszenia w układzie współrzędnych świata. |
| `1614` / `1615` / `1616` | `RigidBodyLocalAccelerationX/Y/Z` | Składowe wektora przyspieszenia w lokalnym układzie współrzędnych. |

### Kontrolery kół [#wheel-controllers]

| ID | Źródło | Opis |
|----|--------|------|
| `1700` | `WheelHubControllerForwardSpeed` | Prędkość w kierunku jazdy do przodu, zwracana przez `GetForwardSpeed()`. |
| `1701` | `WheelHubControllerSpeedFactor` | Współczynnik prędkości zwracany przez `GetSpeedFactor()`. |
| `1710` | `WheelHubControllerGrounded` | Zwraca `1`, jeśli którekolwiek koło ma kontakt z podłożem. |
| `1720` | `WheelControllerGrounded` | Stan kontaktu danego koła z podłożem. |
| `1721` | `WheelControllerRPM` | Prędkość obrotowa danego koła w obrotach na minutę. |

### Walka [#combat]

| ID | Źródło | Opis |
|----|--------|------|
| `1800` | `CurrentHealth` | Bieżące punkty zdrowia z `CombatSystem.currentHealth` dla avatara lub z `objectHealth.currentHealth` dla propa. |
| `1801` | `CurrentArmor` | Bieżąca wartość pancerza, odczytywana na tej samej zasadzie co punkty zdrowia. |
| `1802` | `CurrentShield` | Bieżąca wartość tarczy, odczytywana na tej samej zasadzie co punkty zdrowia. |

### Agent NavMesh [#navmesh-agent]

| ID | Źródło | Opis |
|----|--------|------|
| `1900` | `NavMeshAgentSpeed` | Długość wektora prędkości agenta (`velocity.magnitude`). |
| `1901` | `NavMeshAgentRemainingDistance` | Odległość pozostała do pokonania (`remainingDistance`). |
| `1902` | `NavMeshAgentHasPath` | Zwraca `1`, jeśli agent ma wyznaczoną ścieżkę (`hasPath`). |
| `1903` | `NavMeshAgentOnOffMeshLink` | Zwraca `1`, gdy agent znajduje się na połączeniu poza siatką nawigacji. |
| `1904` | `NavMeshAgentOffMeshLinkType` | Typ aktualnie używanego połączenia, o ile jest ono prawidłowe. |

### Pozostałe źródła [#misc]

| ID | Źródło | Opis |
|----|--------|------|
| `2000` | `LegIsOnGround` | Stan kontaktu danej stopy z podłożem, odczytywany za pomocą `CVRLeg.IsFootOnGround()`. |
| `3000` | `IsAnyMenuOpen` | Stan otwarcia dowolnego menu według `ViewManager.IsAnyMenuOpen`. |
| `3001` | `IsMainMenuOpen` | Stan otwarcia menu głównego według `ViewManager.IsViewShown`. |
| `3002` | `IsQuickMenuOpen` | Stan otwarcia menu podręcznego według `CVR_MenuManager.IsViewShown`. |
| `10000` | `ChatBoxIsTyping` | Stan wskaźnika pisania w czacie według `LocalPlayerBubble.IsTypingIndicatorActive`. |

### Stałe ziarna i identyfikacja właściciela [#stable-seeds--ownership]

| ID | Źródło | Opis |
|----|--------|------|
| `90000` | `SeedOwner` | Suma kontrolna CRC32 identyfikatora użytkownika będącego właścicielem. Dla avatara innego gracza źródło odczytuje `PlayerDescriptor.ownerId`, dla lokalnego avatara wybiera lokalny `ownerId`, a dla propa używa jego `ownerId`. Źródło zapisuje wynik w `intValue`, dzięki czemu tryb `Mod` może wykonać obliczenie na liczbach całkowitych. |
| `90001` | `SeedInstance` | Suma kontrolna CRC32 identyfikatora instancji `instanceId` propa. Źródło dostępne tylko dla propów. |
| `90010` | `IsOwner` | Zwraca `1`, jeśli gracz oglądający avatara lub propa jest jego właścicielem. |

### Kolory gracza będącego właścicielem [#owner-player-colors]

Te dziewięć źródeł odczytuje kanały kolorów właściciela w zakresie od `0` do `1`. Właściciela wskazuje `PlayerDescriptor.ownerId` avatara (w razie braku tej wartości obowiązuje lokalny `ownerId`) albo `ownerId` propa. Przy odwołaniu `World` źródła zwracają `0`, a jeśli właściciela nie ma w instancji, zwracają domyślne kolory ChilloutVR.

| ID | Źródło | Opis |
|----|--------|------|
| od `90100` do `90102` | `OwnerPrimaryColorR`, `G`, `B` | Kanały koloru podstawowego. |
| od `90103` do `90105` | `OwnerSecondaryColorR`, `G`, `B` | Kanały koloru dodatkowego. |
| od `90106` do `90108` | `OwnerEmissionColorR`, `G`, `B` | Kanały koloru emisji. Gra używa koloru podstawowego, jeśli właściciel wybrał go jako kolor emisji, a w pozostałych przypadkach używa koloru dodatkowego. |

## Tryby zapisu [#application-modes]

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
| `141` | `Mod` | `output = value % max(abs(staticValue), 0.0001)` (w przypadku ziaren oblicza wynik na liczbach całkowitych) |
| `151` | `Pow` | `output = pow(value, staticValue)` |
| `200` | `Clamp` | `output = clamp(value, staticValue, staticValue2)` |
| `201` | `Remap` | `output = remap(value, 0, 1, staticValue, staticValue2)` |
| `202` | `ClampRemap` | Ogranicza wartość, po czym przelicza ją na inny zakres, używając w obu operacjach łącznie czterech argumentów `staticValue*`. |
