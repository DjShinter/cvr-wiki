---
title: "OSC i OSCQuery"
description: "Adresy OSC odbierane i wysyłane przez ChilloutVR: parametry, zmiana avatara i profilu, wysokość oczu, sterowanie, ChatBox i śledzenie twarzy oraz konfiguracja portów, opcji uruchamiania i OSCQuery."
tags: [avatars, osc, oscquery, input, chatbox]
source: "ABI_RC.Systems.OSC.OSCServer (Assembly-CSharp.dll)"
sourceHash: "423a10ba56c0"
---

Serwer OSC w ChilloutVR umożliwia aplikacjom na tym samym komputerze sterowanie parametrami avatara, zmianę avatara, przekazywanie sygnałów ruchu i wpisywanie tekstu w ChatBox. Gra odsyła aplikacjom wartości parametrów. OSC przydaje się przy tworzeniu avatarów współpracujących ze śledzeniem twarzy, pomiarami tętna, wizualizatorami muzyki i aplikacjami sterującymi, a także przy pisaniu takich aplikacji. Nazwy parametrów i blok danych twarzy opisuje strona [Śledzenie twarzy przez OSC](/avatars/osc-face-tracking/).

## Włączanie OSC [#turning-osc-on]

Przełącznik **Settings > Implementation > OSC > Enable OSC** (ustawienie `ImplementationOSCServerEnabled`) jest domyślnie włączony. Uruchamia i zatrzymuje serwer od razu, bez ponownego uruchamiania gry. Opcja uruchamiania `--safe-mode` wyłącza OSC i zapisuje zmianę, więc po sesji w trybie awaryjnym włącz OSC ponownie.

W tej samej sekcji znajduje się domyślnie wyłączona opcja **Enable Verbose Logging** (`ImplementationOSCVerboseLoggingEnabled`). Po włączeniu dziennik gry zawiera wszystkie odebrane i wysłane komunikaty, wiadomości nieprzyjęte przez żaden moduł oraz przyczyny odrzucania wartości. Jeśli aplikacja nie wywołuje spodziewanej reakcji, zacznij od włączenia tego ustawienia.

## Porty, host i opcje uruchamiania [#ports-host-and-launch-arguments]

Gra nasłuchuje pakietów UDP na wszystkich interfejsach sieciowych i wysyła je przez to samo gniazdo, więc odpowiedzi wychodzą z portu nasłuchu.

| Ustawienie | Wartość domyślna | Opcja uruchamiania | Dopuszczalne wartości |
| --- | --- | --- | --- |
| Port nasłuchu (odbieranie przez grę) | `9000` | `--osc-listener-port=<port>` | Od `1` do `65535` |
| Adres docelowy (wysyłanie przez grę) | `127.0.0.1` | `--osc-sender-ip=<ip or host>` | Adres IP lub nazwa hosta rozwiązywana raz przy uruchomieniu. Gra używa pierwszego adresu. |
| Port docelowy | `9001` | `--osc-sender-port=<port>` | Od `1` do `65535` |
| Prefiks nazwy usługi OSCQuery | `ChilloutVR-GameClient` | `--osc-query-prefix=<name>` | Dowolny niepusty tekst |

Gra odnotowuje w dzienniku nieprawidłowe wartości i wartości spoza zakresu, po czym zachowuje ustawienia domyślne. Gdy inny program zajmuje port 9000, serwer się nie uruchamia, a dziennik wskazuje, że należy wybrać inny port za pomocą `--osc-listener-port=`. Dodaj opcje w Steam w **Properties > General > Launch Options** gry, na przykład `--osc-listener-port=9010 --osc-sender-port=9011`.

## OSCQuery [#oscquery]

Razem z serwerem gra uruchamia usługę OSCQuery (`ABI_RC.Systems.OSC.OSCQuery.OscQueryServer` w bibliotece `OSCQuery.dll`). Jej nazwa składa się z prefiksu, łącznika i sześciu losowych cyfr szesnastkowych i zmienia się przy każdym uruchomieniu serwera. Przykładowa nazwa to `ChilloutVR-GameClient-3FA91C`. Opcja `--osc-query-prefix=` zastępuje tylko prefiks. Zmień go, jeśli aplikacja OSC szuka określonej nazwy usługi i przez to nie rozpoznaje ChilloutVR.

Gra ogłasza przez mDNS dwie usługi na adresie `127.0.0.1`, czyli `_oscjson._tcp` (serwer HTTP) i `_osc._udp` (port nasłuchu OSC). Wykrywanie jest przeznaczone dla aplikacji na tym samym komputerze. Przy uruchomieniu gra wybiera wolny port TCP dla HTTP i zapisuje go w dzienniku w wierszu zaczynającym się od `Starting OSCQuery Server on`.

| Żądanie HTTP | Odpowiedź |
| --- | --- |
| `GET /?HOST_INFO` | `NAME`, `OSC_IP` (`127.0.0.1`), `OSC_PORT` (port nasłuchu), `OSC_TRANSPORT` (`UDP`) i obsługiwane rozszerzenia (`ACCESS`, `RANGE`, `TYPE`, `VALUE`) |
| `GET /` | Całe drzewo adresów z węzłami `avatar`, `input` i `chatbox` |
| `GET /avatar` i dowolny węzeł poniżej | Wskazany węzeł, na przykład `/avatar/parameters/<name>` lub `/avatar/eyeheight` |
| `GET /input` i `/input/<name>` | Węzeł sterowania lub pojedyncze wejście |

Każdy węzeł ma pola `FULL_PATH`, `ACCESS` (`0` brak dostępu, `1` tylko odczyt, `2` tylko zapis, `3` odczyt i zapis), `TYPE` (`f`, `i`, `T` lub `s`) i `VALUE`, a niekiedy także `DESCRIPTION` i `RANGE`. Gra przebudowuje węzeł avatara przy każdym wczytaniu avatara. Pole `VALUE` zawiera bieżącą wartość parametru, a `ACCESS` ma wartość `1` dla parametrów, których gra nie pozwala zapisywać.

Gra wyszukuje też inne aplikacje ogłaszające `_oscjson._tcp`. Dla każdej odczytuje `?HOST_INFO` i drzewo od jego korzenia. Komunikaty wychodzące wysyła na zwykły adres docelowy oraz na `OSC_IP` i `OSC_PORT` aplikacji. Komunikaty pod `/avatar` trafiają tylko do aplikacji, której drzewo ma węzeł `avatar`. Gdy aplikacja przestaje ogłaszać się przez mDNS, gra przestaje wysyłać do niej komunikaty.

## Typy wartości [#value-types]

| Typ OSC | Znacznik | Zastosowanie w grze |
| --- | --- | --- |
| 32-bitowa liczba zmiennoprzecinkowa | `f` | Parametry Float, osie, wysokość oczu |
| 32-bitowa liczba całkowita | `i` | Parametry Int, wartości emotek i przełączników |
| Wartość logiczna | `T` lub `F` | Parametry Bool, przyciski, flagi ChatBox |
| Ciąg znaków | `s` | Identyfikator avatara, nazwa profilu, tekst ChatBox, nazwa avatara |
| Blok danych | `b` | Blok danych śledzenia twarzy |
| Brak argumentu | | `/avatar/parameters/<name>` bez argumentu zapisuje `1` |

Gra przyjmuje pakiety zbiorcze i rozdziela je na komunikaty. Przy porównywaniu prefiksów adresów takich jak `/avatar/parameters/` i `/input/` pomija wielkość liter. Wątek sieciowy dodaje komunikaty do kolejki, a wątek główny stosuje je raz na klatkę. Po zapełnieniu kolejki (8192 komunikaty na typ parametru, 1024 na rodzaj wejścia) gra odrzuca nadmiar.

## Adresy avatara [#avatar-addresses]

Adresy obsługuje `ABI_RC.Systems.OSC.Modules.OSCAvatarModule`. Wpływają wyłącznie na lokalny avatar.

### Komunikaty odbierane [#received]

| Adres | Argumenty | Działanie |
| --- | --- | --- |
| `/avatar/parameters/<name>` | Jedno `f`, `i` lub `T`/`F`, ewentualnie bez argumentu | Zapisuje parametr `<name>` zgodnie z zasadami poniżej. |
| `/avatar/change` | Identyfikator avatara jako `s` (GUID) | Zmienia avatar. Gra pomija żądanie przez 3 sekundy od poprzedniej zmiany przez OSC lub jeśli tekst nie jest identyfikatorem GUID. |
| `/avatar/profile/change` | Nazwa profilu jako `s` | Wczytuje profil Advanced Avatar Settings. Nazwa `default` wczytuje wartości domyślne. Nieznaną nazwę gra zapisuje w dzienniku i pomija. |
| `/avatar/eyeheight` | `f` w metrach | Ustawia wysokość oczu. Zobacz [Skalowanie](#scaling). |

### Komunikaty wysyłane [#sent]

| Adres | Typ | Moment wysłania |
| --- | --- | --- |
| `/avatar/parameters/<name>` | `f`, `i` lub `T`/`F`, zgodnie z typem parametru | Gdy parametr otrzymuje nową wartość, zgodnie z opisem poniżej. |
| `/avatar/change` | `s` | Po wczytaniu avatara lub zmianie aktywnego modułu śledzenia oczu albo ust. |
| `/avatar/avatarfullfacetracking` | `T`/`F` | Bezpośrednio po każdym `/avatar/change`. |
| `/avatar/profile/change` | `s` | Przy wczytaniu avatara i każdej zmianie profilu. Wartość `default`, jeśli żaden profil nie jest aktywny. |
| `/avatar/eyeheight` | `f` | Przy wczytaniu avatara i zmianie wysokości oczu. |
| `/avatar/eyeheightmin`, `/avatar/eyeheightmax` | `f` | Przy wczytaniu avatara i zmianie reguł skalowania świata. |
| `/avatar/eyeheightscalingallowed` | `T`/`F` | Przy wczytaniu avatara i zmianie reguł skalowania świata. |

### Dane dostępne w OSCQuery [#oscquery-only]

`/avatar/name` to ciąg znaków tylko do odczytu z nazwą bieżącego avatara. Gra nie wysyła go jako komunikatu. Odczytaj go przez OSCQuery, które odświeża wartość podczas przebudowy węzła avatara. Można tam odczytać także `/avatar/avatarfullfacetracking`.

### Parametry [#parameters]

Tekst po `/avatar/parameters/` musi dokładnie odpowiadać nazwie parametru komponentu Animator, z uwzględnieniem ukośników i wielkości liter. Na przykład `/avatar/parameters/v2/JawOpen` wskazuje parametr `v2/JawOpen`. Gra szuka tej nazwy w komponencie Animator lokalnego avatara. Jeśli parametr nie jest zadeklarowany, gra pomija komunikat bez błędu, także przy włączonym szczegółowym zapisie w dzienniku. Wartość zmiennoprzecinkowa nadal trafia do modułów śledzenia twarzy, dzięki czemu śledzenie działa także na avatarach bez deklaracji wszystkich ekspresji (zobacz [Śledzenie twarzy przez OSC](/avatars/osc-face-tracking/)). Gra odrzuca komunikaty z więcej niż jednym argumentem oraz argumenty tekstowe.

Gra konwertuje wartość do zadeklarowanego typu parametru.

| Typ parametru | Wartość zapisywana przez OSC |
| --- | --- |
| Float | Liczba bez zmian. `T` daje `1`, a `F` daje `0`. |
| Int | Liczba zaokrąglona do najbliższej liczby całkowitej. |
| Bool | `true`, gdy wartość wynosi co najmniej `0.5`. |
| Trigger | Uruchomienie przy wartości co najmniej `0.5`, w przeciwnym razie reset. |

Każdy zapis przechodzi przez `PlayerSetup.ChangeAnimatorParam` ze źródłem `OSC`, czyli tą samą drogą co zapis z menu Advanced Avatar Settings. Menu także się aktualizuje, zgodnie z opisem na stronie [Mechanizmy zapisu parametrów](/avatars/parameter-setters/). O synchronizacji zmiany decyduje parametr.

| Parametr | Zapis przez OSC | Widoczność dla innych graczy |
| --- | --- | --- |
| Zwykła nazwa, włączone Advanced Avatar Settings i dostępne miejsce w budżecie synchronizacji | stosowany | tak |
| Nazwa zaczyna się od `#` | stosowany | tylko lokalnie |
| Trigger | stosowany | bez synchronizacji |
| Przekroczony budżet synchronizacji lub wyłączone Advanced Avatar Settings | stosowany | nie |
| Parametr podstawowy (np. `GestureLeft` lub `Grounded`) lub parametr sterowany krzywą animacji | pomijany | |

Reguły opisują strony [Parametry komponentu Animator](/avatars/animator-parameters/) i [Synchronizacja AAS i profile](/avatars/aas-bookkeeping/). Gra nie zapisuje w profilu wartości ustawionych przez OSC.

Komunikaty wychodzące pochodzą ze zdarzeń zmiany menedżera animacji. Gra zgłasza każdy zadeklarowany parametr zapisany przez ten menedżer, w tym parametry podstawowe takie jak `GestureLeft` i `MovementY`, zmiany z menu, sterowników, strumieni parametrów i Lua oraz odsyłane zapisy OSC. Pomija zapisy bezpośrednio w komponencie `Animator` Unity, na przykład przez kontakty, czujniki lub WASM. Wysyła parametr tylko wtedy, gdy wartość różni się od ostatnio wysłanej. Po zmianie avatara czyści zapamiętane wartości, więc kolejny avatar zgłasza każdą wartość przy jej zapisie.

## Skalowanie [#scaling]

`/avatar/eyeheight` żąda ustawienia wysokości oczu w metrach przez `ABI_RC.Systems.AvatarScaling.UniversalScaling` ze źródłem `External`. Gra pomija żądanie, gdy `/avatar/eyeheightscalingallowed` ma wartość fałszywą (świat wyłączył ręczne skalowanie) lub liczba nie jest skończona. W pozostałych przypadkach ogranicza ją do zakresu ustawionego w świecie, a przy braku takiego ustawienia do zakresu od `0.01` do `10000` metrów. Suwak w grze ma węższy zakres od `0.2` do `5` metrów i właśnie te granice zgłaszają `/avatar/eyeheightmin` i `/avatar/eyeheightmax`, gdy świat nie narzuca własnych.

## Śledzenie twarzy [#face-tracking]

`/tracking/face/v1` przyjmuje jeden blok dokładnie 102 bajtów, po jednym bajcie na ekspresję Unified Expressions. Gra pomija komunikaty w innym formacie i wykorzystuje tylko najnowszy blok w danej klatce. Odczytują go moduły OSC śledzenia oczu i ust. Wartości zmiennoprzecinkowe śledzenia twarzy mogą też przychodzić przez `/avatar/parameters/`.

Gra wysyła `/avatar/avatarfullfacetracking` jako `true`, gdy bieżący avatar obsługuje śledzenie twarzy, żaden synchronizowany parametr nie zaczyna się od `v2/` ani nie zawiera `/v2/`, a moduł OSC śledzenia oczu lub ust jest aktywny. Nadawca może na tej podstawie wybrać blok danych albo osobne parametry. Kolejność ekspresji, nazwy parametrów i dodatkowe wpisy `v2/` w OSCQuery opisuje strona [Śledzenie twarzy przez OSC](/avatars/osc-face-tracking/).

## Adresy sterowania [#input-addresses]

`/input/<name>` przekazuje sygnały do `ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_OSC`, modułu działającego równolegle z klawiaturą i kontrolerami. Moduł porównuje nazwy bez uwzględniania wielkości liter i zachowuje każdą wartość do nadejścia nowej. Przycisk pozostaje więc wciśnięty do odebrania `F` lub `0`.

### Osie [#axes]

Oś przyjmuje liczbę zmiennoprzecinkową, całkowitą lub ciąg znaków zawierający liczbę i ogranicza wartość do zakresu od `-1` do `1`.

| Nazwa | Działanie |
| --- | --- |
| `Horizontal` | Ruch w lewo przy wartości ujemnej i w prawo przy dodatniej. |
| `Vertical` | Ruch do tyłu przy wartości ujemnej i do przodu przy dodatniej. Zasila też sygnały przyspieszania i hamowania. |
| `LookHorizontal` | Obrót w lewo i w prawo. Tylko w trybie Desktop. |
| `LookVertical` | Spojrzenie w dół i w górę. Tylko w trybie Desktop, z uwzględnieniem czułości myszy. |
| `MoveHoldFB` | Wartość przewijania używana do odsuwania i przybliżania trzymanych obiektów. |
| `GripLeftValue`, `GripRightValue` | Analogowy chwyt, dodatkowo ograniczony do zakresu od `0` do `1`. |

### Przyciski [#buttons]

Przycisk przyjmuje `T`/`F`, liczbę całkowitą `0` lub `1`, liczbę zmiennoprzecinkową `0` lub `1` albo ciąg znaków `0`, `1`, `true` lub `false`. Gra odrzuca inne argumenty. Większość przycisków reaguje na wciśnięcie, czyli przejście ze stanu wyłączonego do włączonego.

| Nazwa | Działanie |
| --- | --- |
| `MoveForward`, `MoveBackward`, `MoveLeft`, `MoveRight` | Ruch podczas przytrzymania, dodawany do wartości osi. |
| `LookLeft`, `LookRight`, `ComfortLeft`, `ComfortRight` | Obrót podczas przytrzymania. Tylko w trybie Desktop. |
| `Jump` | Skok podczas przytrzymania. W trybie lotu powoduje wznoszenie. |
| `Run` | Sprint podczas przytrzymania. |
| `Crouch`, `Prone` | Przełączenie kucania lub leżenia po wciśnięciu. W trybie lotu przytrzymanie `Crouch` powoduje opadanie. |
| `UseLeft`, `UseRight` | Interakcja daną dłonią (spust). |
| `GrabLeft`, `GrabRight` | Chwyt daną dłonią. `GrabLeft` działa tylko w VR. |
| `DropLeft`, `DropRight` | Wymuszenie puszczenia obiektu. W trybie Desktop obie komendy upuszczają jedyny trzymany obiekt. |
| `QuickMenuToggleLeft` | Otwarcie lub zamknięcie Quick Menu. |
| `QuickMenuToggleRight` | Otwarcie lub zamknięcie Main Menu. |
| `Voice` | Działa jak przycisk głosu. Przekazuje zarówno wciśnięcie, jak i przytrzymanie, więc obsługuje tryb przytrzymania i przełącznik. |
| `IndependentHeadTurn` | Niezależny obrót głowy podczas przytrzymania. Naciśnij dwa razy szybko, aby go przełączyć. |
| `Zoom` | Przybliżenie podczas przytrzymania. |
| `Reload` | Ponowne wczytanie menu i HUD. |
| `ToggleNameplates`, `ToggleHUD` | Przełączenie plakietek z nazwami graczy lub HUD. |
| `SwitchMode` | Gra przyjmuje sygnał, ale w bieżącym buildzie go nie wykorzystuje. |
| `ToggleFlightMode` | Przełączenie trybu lotu. |
| `Respawn` | Odrodzenie gracza. |
| `ToggleCamera` | Przełączenie przenośnej kamery. |
| `ToggleSeated` | Przełączenie trybu gry na siedząco. |
| `PanicButton` | Ukrycie avatarów wszystkich innych graczy i usunięcie wszystkich propów. Przywrócenie może wymagać ponownego dołączenia do instancji. |
| `QuitGame` | Zamknięcie gry. |

### Wartości [#values]

Wejście tego rodzaju przyjmuje liczbę zmiennoprzecinkową, całkowitą lub ciąg znaków zawierający liczbę. Gra stosuje wartość tylko wtedy, gdy różni się od poprzedniej.

| Nazwa | Typ OSCQuery | Działanie |
| --- | --- | --- |
| `Emote` | `i` | Odtwarza emotkę o danym numerze. Wartość początkowa to `-1`, więc pierwsze `0` również liczy się jako zmiana. |
| `Toggle` | `i` | Ustawia stan przełącznika. |
| `GestureLeft`, `GestureRight` | `f` | Ustawia wartość gestu danej dłoni w skali opisanej na stronie [Gesty dłoni](/avatars/hand-gestures/). |

OSCQuery udostępnia wszystkie 44 nazwy wejść pod `/input` jako węzły tylko do zapisu.

## ChatBox [#chatbox]

`ABI_RC.Systems.OSC.Modules.OSCChatBoxModule` obsługuje dwa adresy. Oba wymagają włączonego ChatBox oraz domyślnie włączonej opcji **Settings > Audio & Comms > ChatBox > Enable OSC Msgs** (`ChatBoxOSCMessagesEnabled`). Gracze, którzy ją wyłączą, nie widzą też komunikatów OSC od innych graczy, chyba że ustawią wyjątek dla konkretnego użytkownika.

| Adres | Argumenty | Działanie |
| --- | --- | --- |
| `/chatbox/input` | Wiadomość jako `s`, natychmiastowe wysłanie jako `T`/`F`, następnie opcjonalnie powiadomienie dźwiękowe jako `T`/`F` (domyślnie wyłączone), wyświetlenie w dymku ChatBox jako `T`/`F` (domyślnie włączone), wyświetlenie w oknie historii jako `T`/`F` (domyślnie wyłączone) | Gdy flaga natychmiastowego wysłania jest fałszywa, otwiera klawiaturę z uzupełnionym tekstem. Gdy jest prawdziwa, od razu wysyła wiadomość. |
| `/chatbox/typing` | Pisanie jako `T`/`F`, następnie opcjonalnie powiadomienie dźwiękowe jako `T`/`F` (domyślnie wyłączone) | Pokazuje lub ukrywa wskaźnik pisania nad graczem. |

Flagi muszą być wartościami logicznymi. Gra odrzuca liczby całkowite. Komunikaty podlegają standardowym limitom ChatBox w `ABI_RC.Systems.ChatBox.ChatBoxNetwork`: do 256 znaków, do 1300 bajtów po zakodowaniu i do 4 wiadomości w ciągu dowolnych 10 sekund. Nadmiarowe wiadomości gra pomija bez ostrzeżenia. Usuwa też znaki sterujące poza znakami końca wiersza i tabulatorami. Pozostali gracze widzą wiadomości OSC w turkusowym dymku.
