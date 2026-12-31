---
title: "Strumienie parametrów"
description: "Wszystkie typy CVR Parameter Stream: zapisywane numery, źródła i zakresy odczytywanych wartości, tryby zapisu i działanie strumienia na avatarze."
tags: [avatars, animator, parameter-stream, runtime]
source: "ABI.CCK.Components.CVRParameterStreamEntry (Assembly-CSharp.dll)"
sourceHash: "add4fa130a4f"
---

Komponent [CVR Parameter Stream](/cck/components/cvr-parameter-stream) przekazuje bieżące dane z gry, takie jak czas, stan wyciszenia mikrofonu, ping czy prędkość obiektu z komponentem Rigidbody, do parametrów komponentu Animator bez użycia skryptów. Na tej stronie zestawiono wszystkie typy strumieni wraz z numerami zapisywanymi przez CCK, źródłami i zakresami wartości, a następnie tryby zapisu. Dokumentacja komponentu opisuje jego pola, warunki aktualizacji oraz dodatkowe komponenty wymagane przez poszczególne kategorie strumieni.

## Strumienie na avatarze [#streams-on-an-avatar]

Strumień parametrów na avatarze działa wyłącznie na lokalnej kopii u gracza korzystającego z avatara. Gra usuwa ten komponent z kopii wczytywanych u innych graczy. W przypadku avatara panel Inspector udostępnia dwa wyjścia:

| Output | Cel zapisu | Widoczność u innych graczy |
| --- | --- | --- |
| Avatar Animator | Parametr głównego komponentu `Animator` avatara, zapisywany przez ten sam mechanizm co w menu Advanced Settings | Tak, jeśli parametr ma slot synchronizacji |
| Sub Animator | Parametr innego komponentu `Animator` w hierarchii avatara, zapisywany bezpośrednio | Nie |

Wyjście Avatar Animator podlega [zasadom zapisu parametrów](/avatars/parameter-setters/). Parametry podstawowe są pomijane, wartość jest konwertowana na typ parametru i trafia do innych graczy tylko wtedy, gdy parametr ma slot synchronizacji ([Synchronizacja AAS i profile](/avatars/aas-bookkeeping/)). Rozpocznij nazwę parametru od `#`, jeśli zmiana ma być widoczna tylko u gracza korzystającego z avatara, na przykład w przypadku ikony wyciszenia potrzebnej wyłącznie temu graczowi.

Ponieważ strumień działa tylko na kliencie gracza korzystającego z avatara, każdy typ odczytujący dane lokalnego gracza pobiera dane właśnie tej osoby. W propie lub świecie każdy klient wykonuje strumień, korzystając z własnych wartości, chyba że któryś z warunków aktualizacji komponentu blokuje jego działanie. Dlatego Local Ping na propie pokazuje każdemu obserwatorowi jego własny ping.

Większość typów aktualizuje się w każdej klatce. Wpisy zapisujące wartości w komponencie CVR Variable Buffer aktualizują się tylko w rzadszym cyklu aktualizacji, mniej więcej dwa razy na sekundę.

## Czas [#time]

| ID | Nazwa w panelu Inspector | Wartość |
|----|----------------|-------|
| `0` | Time Seconds | Czas lokalny w sekundach od północy, z milisekundami w części ułamkowej. |
| `10` | Time Seconds Utc | Ta sama wartość według czasu UTC. |

## Gogle, aktywność okna i przybliżenie [#headset-focus-and-zoom]

| ID | Nazwa w panelu Inspector | Wartość |
|----|----------------|-------|
| `20` | Device Mode | `1` w VR, `0` w trybie desktopowym. |
| `30` | Headset On Head | `1`, dopóki czujnik zbliżeniowy wykrywa założone gogle. |
| `31` | Game Focused | `1`, dopóki okno gry jest aktywne. |
| `40` | Zoom Factor | Bieżące przybliżenie w trybie desktopowym: `0` bez przybliżenia, z płynnym przejściem do `0.5` przy domyślnym przybliżeniu. Przewijanie w trakcie przybliżania zmienia tę wartość w zakresie od `0` do `0.9`. |
| `50` | Zoom Factor Curve | Ta sama wartość co Zoom Factor. |
| `130` | Time Since Headset Removed | Liczba sekund od zdjęcia gogli, `0`, gdy gogle są założone. |
| `131` | Time Since Game Unfocused | Liczba sekund od utraty aktywności okna gry, `0`, gdy okno jest aktywne. |
| `132` | Time Since AFK | Liczba sekund od przejścia gracza w stan AFK, `0` poza tym stanem. |

## Oczy i synchronizacja ruchu ust [#eyes-and-lip-sync]

| ID | Nazwa w panelu Inspector | Wartość |
|----|----------------|-------|
| `60`, `70` | Eye Movement Left X, Left Y | Kierunek spojrzenia lewego oka avatara, do wewnątrz i na zewnątrz (X) oraz w dół i w górę (Y), w zakresie od `-1` do `1` odpowiadającym granicznym kątom ruchu oka. |
| `80`, `90` | Eye Movement Right X, Right Y | Odpowiednie wartości dla prawego oka. |
| `100`, `110` | Eye Blinking Left, Right | Stopień zamknięcia danego oka, od `0` do `1`. |
| `120` | Viseme Level | Poziom głośności używany do synchronizacji ruchu ust, równy wartości parametru podstawowego `VisemeLoudness`. |

## Avatar i lokalny gracz [#avatar-and-local-player]

| ID | Nazwa w panelu Inspector | Wartość |
|----|----------------|-------|
| `140` | Time Since Local Avatar Loaded | Liczba sekund od ostatniego przypisania graczowi modelu postaci przez grę. Obejmuje zakończenie wczytywania avatara, ale także przypisanie postaci zastępczej na początku każdej zmiany avatara oraz modelu Lookalike używanego przez gracza w ramach podglądu. Na lokalnym avatarze odliczanie rozpoczyna się po jego wczytaniu, a w propie lub świecie zeruje się już na początku zmiany avatara, więc mała wartość nie świadczy o gotowości nowego avatara. |
| `150` | Local World Download Percentage | Od `0` do `1` podczas pobierania świata, do którego gracz dołącza, w pozostałych przypadkach `0`. |
| `160` | Local FPS | Liczba klatek na sekundę u lokalnego gracza, obliczana na podstawie czasu ostatniej klatki. |
| `170` | Local Ping | Bieżący ping do serwera gry obsługującego instancję, `0` przy braku połączenia. |
| `180` | Local Player Count | Liczba graczy w instancji, łącznie z lokalnym graczem. |
| `190` | Local Time Since First World Join | Liczba sekund od pierwszego dołączenia gracza do świata w bieżącej sesji. |
| `200` | Local Time Since World Join | Liczba sekund od dołączenia do bieżącego świata. |
| `210` | Local Player Muted | `1`, gdy mikrofon gracza jest wyciszony oraz podczas przygotowywania lub odtwarzania wiadomości przez syntezę mowy. |
| `220` | Local Player Hud Enabled | `1`, gdy HUD jest widoczny. |
| `230` | Local Player Nameplates Enabled | `1`, gdy plakietki z nazwami innych graczy są widoczne. |
| `240` | Local Player Height | Wartość ustawienia Player Height w metrach, podzielona przez `1.084`. |
| `250`, `251` | Local Player Left Controller Type, Right Controller Type | Numer odpowiadający typowi kontrolera w danej dłoni. Numery zestawiono na stronie komponentu. |
| `260` | Local Player Full Body Enabled | `1`, gdy śledzenie całego ciała jest aktywne. |
| `265` | Local Player Eye Tracking | `1`, gdy gra ma dane śledzenia oczu gracza. |
| `266` | Local Player Mouth Tracking | `1`, gdy gra ma dane śledzenia ust gracza. |
| `400` | Avatar Height | Wysokość punktu widoku (oczu) avatara w metrach, z uwzględnieniem skali. |
| `401` | Avatar Upright | Bieżąca wysokość punktu widoku gracza podzielona przez jego wysokość w pozycji stojącej, od `0` do `1`. Wartość maleje podczas kucania, leżenia lub pochylania się. |

## Dłonie i sygnały sterowania [#hands-and-input]

| ID | Nazwa w panelu Inspector | Wartość |
|----|----------------|-------|
| `270`, `280` | Trigger Left Value, Trigger Right Value | Stopień wciśnięcia spustu, od `0` do `1`. W trybie desktopowym lewa wartość zawsze wynosi `0`. |
| `290`, `300` | Grip Left Value, Grip Right Value | Stopień wciśnięcia przycisku chwytu, od `0` do `1`. W trybie desktopowym lewa wartość zawsze wynosi `0`. |
| `310`, `320` | Gripped Object Left, Gripped Object Right | `1`, gdy dana dłoń trzyma obiekt. W trybie desktopowym prawa wartość odpowiada jedynemu trzymanemu obiektowi, a lewa pozostaje równa `0`. |
| od `1000` do `1004` | Input Car Steering, Accelerate, Brake, Handbrake, Boost | Sygnały sterowania pojazdem. |
| `1100`, `1101` | Input Movement X, Y | Sygnały sterowania ruchem w bok (X) i do przodu (Y). |
| `1110`, `1111` | Input Look X, Y | Nieprzetworzone sygnały sterowania kierunkiem patrzenia. |
| `1120` | Input Jump | `1`, dopóki przycisk skoku jest wciśnięty. |
| `1150`, `1151` | Input Gesture Left, Right | Gest danej dłoni, odpowiadający wartości parametru `GestureLeft` lub `GestureRight` (zob. [Gesty dłoni](/avatars/hand-gestures/)). |

## Transform [#transform]

Źródła odczytują transformację obiektu, na którym znajduje się komponent CVR Parameter Stream.

| ID | Nazwa w panelu Inspector | Wartość |
|----|----------------|-------|
| od `500` do `502` | Transform Global Position X, Y, Z | Pozycja w układzie współrzędnych świata. |
| od `510` do `512` | Transform Global Rotation X, Y, Z | Kąty Eulera w układzie współrzędnych świata, od `0` do `360`. |
| od `513` do `515` | Transform Global Scale X, Y, Z | Przybliżona skala w układzie współrzędnych świata. |
| od `520` do `522` | Transform Local Position X, Y, Z | Pozycja w lokalnym układzie współrzędnych. |
| od `530` do `532` | Transform Local Rotation X, Y, Z | Kąty Eulera w lokalnym układzie współrzędnych, od `0` do `360`. |
| od `533` do `535` | Transform Local Scale X, Y, Z | Skala lokalna. |

## Obszary cieczy [#fluid-volumes]

Na avatarze te źródła odczytują dane gracza, który z niego korzysta, a na propie korzystają z komponentu [Physics Influencer](/cck/components/physics-influencer) na obiekcie GameObject strumienia lub obiekcie nadrzędnym.

| ID | Nazwa w panelu Inspector | Wartość |
|----|----------------|-------|
| `600` | Fluid Volume Submerged | `1`, gdy gracz jest zanurzony w cieczy po ramiona (w przypadku avatara) lub prop znajduje się w cieczy. |
| `601` | Fluid Volume Depth | Głębokość zanurzenia gracza lub propa w cieczy. |
| `602` | Fluid Volume Time Since Entered | Liczba sekund od wejścia do cieczy. |
| `603` | Fluid Volume Time Since Exit | Liczba sekund od wyjścia z cieczy. |

## Instancja i menu [#instance-and-menus]

| ID | Nazwa w panelu Inspector | Wartość |
|----|----------------|-------|
| `1400` | Current Instance Type | Poziom prywatności instancji w postaci liczby. Numery zestawiono na stronie komponentu. |
| `1401` | Is Private Instance | `1` w instancji prywatnej. |
| `1402` | Is Public Instance | `1`, gdy instancja nie jest prywatna. |
| `1403` | Is Group Instance | `1` w instancji grupowej. |
| `3000` | Is Any Menu Open | `1`, gdy dowolne menu gry jest otwarte. |
| `3001` | Is Main Menu Open | `1`, gdy Main Menu jest otwarte. |
| `3002` | Is Quick Menu Open | `1`, gdy Quick Menu jest otwarte. |
| `10000` | ChatBox Is Typing | `1`, gdy wyświetla się wskaźnik pisania w czacie lokalnego gracza. |

## Fizyka, pojazdy, walka i nawigacja [#physics-vehicles-combat-and-navigation]

Każde z tych źródeł odczytuje dane z komponentu na obiekcie GameObject strumienia lub obiekcie nadrzędnym. Przy braku tego komponentu wartość pozostaje równa `0`.

| ID | Nazwa w panelu Inspector | Źródło | Wartość |
|----|----------------|-------|-------|
| `1600` | Rigidbody/Speed | `Rigidbody` | Prędkość w metrach na sekundę. |
| od `1601` do `1603` | Rigidbody/Velocity X, Y, Z | `Rigidbody` | Składowe prędkości w układzie współrzędnych świata. |
| od `1604` do `1606` | Rigidbody/Local Velocity X, Y, Z | `Rigidbody` | Składowe prędkości w lokalnym układzie współrzędnych obiektu z komponentem Rigidbody. |
| `1610` | Rigidbody/Acceleration | `Rigidbody` | Wielkość zmiany prędkości w ciągu sekundy. |
| od `1611` do `1613` | Rigidbody/Acceleration X, Y, Z | `Rigidbody` | Składowe przyspieszenia w układzie współrzędnych świata. |
| od `1614` do `1616` | Rigidbody/Local Acceleration X, Y, Z | `Rigidbody` | Składowe przyspieszenia w lokalnym układzie współrzędnych. |
| `1700` | WheelHubController/Current Speed | [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller) | Prędkość jazdy do przodu. |
| `1701` | WheelHubController/Speed Factor | CVR Wheel Hub Controller | Współczynnik prędkości. |
| `1710` | WheelHubController/Is Grounded | CVR Wheel Hub Controller | `1`, gdy którekolwiek koło dotyka podłoża. |
| `1720` | WheelController/Is Grounded | [CVR Wheel Controller](/cck/components/cvr-wheel-controller) | `1`, gdy dane koło dotyka podłoża. |
| `1721` | WheelController/RPM | CVR Wheel Controller | Prędkość obrotowa danego koła w obrotach na minutę. |
| od `1800` do `1802` | Current Health, Current Armor, Current Shield | W przypadku avatara [Combat System](/cck/components/combat-system) świata, w przypadku propa [Object Health](/cck/components/object-health) | Bieżąca wartość. |
| `1900` | NavMeshAgent/Speed | `NavMeshAgent` | Prędkość. |
| `1901` | NavMeshAgent/Remaining Distance | `NavMeshAgent` | Odległość pozostała do pokonania wzdłuż ścieżki. |
| `1902` | NavMeshAgent/Has Path | `NavMeshAgent` | `1`, gdy agent ma wyznaczoną ścieżkę. |
| `1903` | NavMeshAgent/On OffMeshLink | `NavMeshAgent` | `1`, gdy agent znajduje się na połączeniu poza siatką nawigacji. |
| `1904` | NavMeshAgent/OffMeshLink Type | `NavMeshAgent` | Typ bieżącego połączenia, o ile jest aktywne. |
| `2000` | Leg/Is on ground | [CVR Leg](/cck/components/cvr-leg) | `1`, gdy dana stopa dotyka podłoża. |

## Właściciel, ziarna i kolory gracza [#owner-seeds-and-player-colours]

Te źródła działają na avatarach i propach, a w świecie zwracają zawsze `0`. Właścicielem jest gracz korzystający z avatara lub gracz, który przywołał prop.

| ID | Nazwa w panelu Inspector | Wartość |
|----|----------------|-------|
| `90000` | Seed Owner | Suma kontrolna CRC32 identyfikatora użytkownika będącego właścicielem, identyczna na każdym kliencie. |
| `90001` | Seed Instance | Suma kontrolna CRC32 identyfikatora instancji propa. Tylko dla propów. |
| `90010` | Is Owner | `1` na propach przywołanych przez lokalnego gracza, `0` na propach innych graczy. Na avatarze zawsze `1`, ponieważ strumień działa tylko na kopii u gracza korzystającego z avatara. |
| od `90100` do `90102` | Owner Primary Color R, G, B | Kolor główny właściciela, od `0` do `1` na kanał. |
| od `90103` do `90105` | Owner Secondary Color R, G, B | Kolor dodatkowy właściciela. |
| od `90106` do `90108` | Owner Emission Color R, G, B | Kolor emisji właściciela: kolor główny, jeśli gracz wybrał go jako kolor emisji, w przeciwnym razie kolor dodatkowy. |

Suma kontrolna CRC32 jest liczbą całkowitą o wartości do około 4,3 miliarda. Typ zmiennoprzecinkowy float może dokładnie przechowywać liczby całkowite tylko do około 16,7 miliona, a połowa wszystkich wartości CRC32 w ogóle nie mieści się w zakresie parametru Int. Dlatego użyj ziaren w opisanym poniżej trybie `Mod`, który wykonuje obliczenia na liczbie całkowitej: Seed Owner w trybie `Mod` ze stałą wartością `4` przypisuje każdemu graczowi stałą liczbę od `0` do `3`. Jeśli właściciela nie ma w instancji, strumień zwraca domyślne kolory ChilloutVR.

## Tryby zapisu [#application-modes]

Każdy wpis przed zapisem łączy wartość ze strumienia ze stałą (Static Value) lub z bieżącą wartością docelową.

| ID | Tryb | Wynik |
|----|------|--------|
| `0` | Override | `value` |
| `10` | AddToCurrent | `current + value` |
| `21` | AddToStatic | `static + value` |
| `30` | SubtractFromCurrent | `current - value` |
| `41` | SubtractFromStatic | `static - value` |
| `50` | SubtractWithCurrent | `value - current` |
| `61` | SubtractWithStatic | `value - static` |
| `70` | MultiplyWithCurrent | `value * current` |
| `81` | MultiplyWithStatic | `value * static` |
| `91`, `101`, `111`, `121`, `131` | CompareLessThen, CompareLessThenEquals, CompareEquals, CompareMoreThenEquals, CompareMoreThen | `1`, gdy `value` jest odpowiednio mniejsze, mniejsze lub równe, równe, większe lub równe albo większe od `static`. W przeciwnym razie `0` |
| `141` | Mod | `value % static`, z użyciem wartości bezwzględnej `static`, ograniczonej od dołu do `0.0001`. W przypadku Seed Owner i Seed Instance oblicza resztę z dzielenia całkowitego przez wartość bezwzględną `static` po odrzuceniu części ułamkowej, z minimum równym `1`. |
| `151` | Pow | `value` podniesione do potęgi `static` |

CCK wyświetla pole Static Value tylko w trybach, których ID kończy się na `1`. Cztery tryby z członem `Current` odczytują wartość docelową przy każdej aktualizacji. Dla Avatar Animator jest to parametr lokalnego avatara (wartość logiczna jako `1` lub `0`), dla komponentu `Animator` wartość zmiennoprzecinkowa parametru o podanej nazwie, dla Variable Buffer wartość z bufora, a dla własnej zmiennej typu float jej synchronizowana wartość. Przed buildem 27541677 (2026-12-20) cele typu `Animator` zawsze zwracały przy tym odczycie `0`, a tryb SubtractWithCurrent odczytywał `0` dla każdego typu celu.
