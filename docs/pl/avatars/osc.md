---
title: "OSC i OSCQuery"
description: "Wszystkie adresy OSC odbierane i wysyłane przez ChilloutVR w bieżącym buildzie gry: parametry avatara, zmiana avatara i profilu, wysokość oczu, sterowanie, ChatBox i śledzenie twarzy, a także porty, opcje uruchamiania, OSCQuery, wpisy w logu oraz krótki przykład."
tags: [avatars, osc, oscquery, input, chatbox]
source: "ABI_RC.Systems.OSC.OSCServer (Assembly-CSharp.dll)"
sourceHash: "8b183c152b8c"
---

ChilloutVR uruchamia niewielki serwer OSC, aby programy działające na komputerze mogły sterować parametrami avatara, zmieniać avatar, poruszać graczem i wpisywać tekst w ChatBoxie. Gra odsyła im wartości parametrów avatara. Funkcje te przydają się przy tworzeniu avatarów współpracujących z narzędziami OSC (śledzenie twarzy, pomiar tętna, wizualizacje muzyki, aplikacje do sterowania) oraz podczas pisania takich narzędzi. Nazwy parametrów śledzenia twarzy i blok danych śledzenia twarzy szczegółowo opisuje strona [Śledzenie twarzy przez OSC](/avatars/osc-face-tracking/).

## Włączanie OSC [#turning-osc-on]

Przełącznik znajduje się w Settings > Implementation > OSC > Enable OSC (ustawienie `ImplementationOSCServerEnabled`) i jest domyślnie włączony. Zmiana ustawienia od razu uruchamia lub zatrzymuje serwer bez konieczności ponownego uruchamiania gry. Uruchomienie gry z opcją `--safe-mode` wyłącza i zapisuje to ustawienie, dlatego po sesji w trybie awaryjnym włącz je ponownie. Gra zapisuje wtedy w logu komunikat `OSC has been disabled in the settings, this happens when starting the game in safe mode.`.

W tej samej sekcji znajduje się opcja Enable Verbose Logging (`ImplementationOSCVerboseLoggingEnabled`, domyślnie wyłączona). Po jej włączeniu log gry zawiera każdy odebrany i wysłany komunikat, komunikaty, których nie przyjęła żadna część serwera, oraz przyczyny odrzucenia wartości. Włącz tę opcję w pierwszej kolejności, gdy narzędzie pozornie nic nie robi. Sekcja [Testowanie konfiguracji](#testing-your-setup) zawiera wpisy, których należy szukać.

## Porty, host i opcje uruchamiania [#ports-host-and-launch-arguments]

Gra nasłuchuje pakietów UDP na wszystkich interfejsach sieciowych i wysyła je przez to samo gniazdo, więc odpowiedzi wychodzą z portu nasłuchu.

| Ustawienie | Wartość domyślna | Opcja uruchamiania | Akceptowane wartości |
| --- | --- | --- | --- |
| Port nasłuchu (odbieranie przez grę) | `9000` | `--osc-listener-port=<port>` | od `1` do `65535` |
| Adres docelowy (wysyłanie przez grę) | `127.0.0.1` | `--osc-sender-ip=<ip or host>` | Adres IP lub nazwa hosta rozwiązywana raz przy uruchomieniu (używany jest pierwszy adres) |
| Port docelowy | `9001` | `--osc-sender-port=<port>` | od `1` do `65535` |
| Prefiks nazwy usługi OSCQuery | `ChilloutVR-GameClient` | `--osc-query-prefix=<name>` | Dowolny niepusty tekst |

Nieprawidłowa wartość lub wartość spoza zakresu trafia do logu, a gra ją ignoruje i zachowuje domyślną. Jeśli port 9000 zajmuje inny program, serwer się nie uruchomi, a log wskaże możliwość wyboru innego portu za pomocą `--osc-listener-port=`. Dodaj opcje uruchamiania we właściwościach gry w Steam, w sekcji Ogólne > Opcje uruchamiania, na przykład `--osc-listener-port=9010 --osc-sender-port=9011`.

## OSCQuery [#oscquery]

Przy uruchamianiu serwera gra uruchamia również usługę OSCQuery. Jej nazwa składa się z prefiksu, łącznika i sześciu losowych cyfr szesnastkowych, na przykład `ChilloutVR-GameClient-3FA91C`, i zmienia się przy każdym uruchomieniu serwera. Opcja `--osc-query-prefix=` zastępuje jedynie prefiks, ponieważ losowy sufiks jest zawsze dodawany. Zmiana prefiksu pomaga w przypadku aplikacji OSC, które szukają określonej nazwy usługi i nie rozpoznają ChilloutVR.

Gra ogłasza przez mDNS dwie usługi, `_oscjson._tcp` (serwer HTTP) i `_osc._udp` (port nasłuchu OSC), obie pod adresem `127.0.0.1`. Wykrywanie jest więc przeznaczone dla aplikacji działających na tym samym komputerze. Przy uruchomieniu gra wybiera wolny port TCP dla HTTP i zapisuje go w logu, we wpisie rozpoczynającym się od `Starting OSCQuery Server on`.

| Żądanie HTTP | Zwracane dane |
| --- | --- |
| `GET /?HOST_INFO` | `NAME`, `OSC_IP` (`127.0.0.1`), `OSC_PORT` (port nasłuchu), `OSC_TRANSPORT` (`UDP`) i obsługiwane rozszerzenia (`ACCESS`, `RANGE`, `TYPE`, `VALUE`) |
| `GET /` | Całe drzewo adresów z węzłami `avatar`, `input` i `chatbox` |
| `GET /avatar` i dowolny węzeł poniżej | Dany węzeł, na przykład `/avatar/parameters/<name>` lub `/avatar/eyeheight` |
| `GET /input` i `/input/<name>` | Węzeł sterowania lub pojedyncze wejście |

Każdy węzeł zawiera `FULL_PATH`, `ACCESS` (`0` brak dostępu, `1` tylko do odczytu, `2` tylko do zapisu, `3` do odczytu i zapisu), `TYPE` (`f`, `i`, `T` lub `s`), `VALUE`, a czasem także `DESCRIPTION` i `RANGE`. Gra przebudowuje węzeł avatara przy każdym wczytaniu avatara, więc `VALUE` zawiera aktualne wartości parametrów, a `ACCESS` wynosi `1` dla parametrów, których gra nie pozwala zapisywać. `/avatar/profile/change` zawiera w `RANGE` nazwy profili aktualnego avatara.

Gra wyszukuje też inne aplikacje ogłaszające usługę `_oscjson._tcp`. Dla każdej odczytuje `?HOST_INFO` i drzewo od węzła głównego, po czym oprócz zwykłego adresu docelowego wysyła wszystkie komunikaty wychodzące na `OSC_IP` i `OSC_PORT` tej aplikacji. Komunikaty spod `/avatar` trafiają tylko do aplikacji, których drzewo zawiera węzeł `avatar`. Gdy aplikacja przestaje być widoczna przez mDNS, gra przestaje wysyłać do niej komunikaty.

Gra pomija usługi o nazwie zaczynającej się od `ChilloutVR-GameClient` (niezależnie od wielkości liter), ponieważ są to inne klienty ChilloutVR, na przykład drugi klient działający na tym samym komputerze. Nic im nie wysyła i zapisuje w logu `Ignoring the service <name> because it's another ChilloutVR client`. Klient uruchomiony z innym `--osc-query-prefix=` nie spełnia tego warunku i gra traktuje go jak każdą inną aplikację.

## Typy wartości [#value-types]

| Typ OSC | Znacznik | Zastosowanie w grze |
| --- | --- | --- |
| 32-bitowa liczba zmiennoprzecinkowa | `f` | Parametry Float, osie, wysokość oczu |
| 32-bitowa liczba całkowita | `i` | Parametry Int, wartości emotek i przełączników |
| Wartość logiczna | `T` lub `F` | Parametry Bool, przyciski, flagi ChatBoxa |
| Ciąg znaków | `s` | Identyfikator avatara, nazwa profilu, tekst ChatBoxa, nazwa avatara |
| Blok danych (blob) | `b` | Blok danych śledzenia twarzy |
| Brak argumentu | | `/avatar/parameters/<name>` bez argumentu zapisuje `1` |

Gra przyjmuje pakiety zbiorcze i rozdziela je na komunikaty. Przy porównywaniu prefiksów adresów takich jak `/avatar/parameters/` i `/input/` pomija wielkość liter. Odebrane komunikaty stosuje raz na klatkę, kolejno według rodzaju. Komunikaty jednego rodzaju (na przykład zapisy parametrów zmiennoprzecinkowych) stosuje w kolejności nadejścia, ale każdy rodzaj przetwarza w osobnej partii. Nie należy więc zakładać określonej kolejności między zapisem liczby całkowitej a zapisem liczby zmiennoprzecinkowej w tej samej klatce. Jeśli w jednej klatce nadejdzie ponad 8192 komunikatów jednego typu parametru (1024 jednego rodzaju sterowania), gra odrzuca nadmiar. Do śledzenia twarzy przekazuje dodatkowo tylko pierwszych 128 wartości zmiennoprzecinkowych z danej klatki.

## Adresy avatara [#avatar-addresses]

Dotyczą wyłącznie lokalnego avatara.

### Odbierane [#received]

| Adres | Argumenty | Efekt |
| --- | --- | --- |
| `/avatar/parameters/<name>` | jeden argument `f`, `i` lub `T`/`F` albo brak argumentu | Zapisuje parametr `<name>`, patrz niżej. |
| `/avatar/change` | `s` identyfikator avatara (GUID) | Zmienia avatar gracza na wskazany i zapisuje w logu `Received OSC command to change avatar to <id>. Changing...`. Gra ignoruje polecenie przez 3 s od ostatniej zmiany avatara przez OSC (log ostrzega, że czas oczekiwania jeszcze nie minął) oraz gdy tekst nie jest identyfikatorem GUID. |
| `/avatar/profile/change` | `s` nazwa profilu | Wczytuje wskazany profil Advanced Avatar Settings (AAS). `default` wczytuje ustawienia domyślne. Gra pomija nieznaną nazwę, a w logu wymienia nazwy profili aktualnego avatara. |
| `/avatar/eyeheight` | `f` w metrach | Ustawia wysokość oczu (zobacz [Skalowanie](#scaling)). |

### Wysyłane [#sent]

| Adres | Typ | Kiedy |
| --- | --- | --- |
| `/avatar/parameters/<name>` | `f`, `i` lub `T`/`F`, zgodnie z typem parametru | Przy każdej zmianie wartości parametru, patrz niżej. |
| `/avatar/change` | `s` | Po zakończeniu wczytywania avatara i przy zmianie aktywnego modułu śledzenia oczu lub ust. |
| `/avatar/avatarfullfacetracking` | `T`/`F` | Bezpośrednio po każdym `/avatar/change`. |
| `/avatar/profile/change` | `s` | Przy wczytaniu avatara i każdej zmianie profilu. `default`, gdy żaden profil nie jest aktywny. |
| `/avatar/eyeheight` | `f` | Przy wczytaniu avatara i zmianie wysokości oczu gracza. |
| `/avatar/eyeheightmin`, `/avatar/eyeheightmax` | `f` | Przy wczytaniu avatara i opuszczeniu świata. Zawsze zgłaszają `0.2` i `5`, czyli zakres suwaka w grze, ponieważ w bieżącym buildzie światy nie mogą ustalać własnego zakresu. |
| `/avatar/eyeheightscalingallowed` | `T`/`F` | Tak samo jak powyżej. Zawsze `true` w bieżącym buildzie. |

### Adresy dostępne tylko przez OSCQuery [#oscquery-only]

`/avatar/name` to ciąg znaków tylko do odczytu z nazwą aktualnego avatara. Gra nigdy nie wysyła go jako komunikatu. Odczytaj go przez OSCQuery, które odświeża go przy przebudowie węzła avatara. Można tam też odczytać `/avatar/avatarfullfacetracking`.

### Parametry [#parameters]

Tekst po `/avatar/parameters/` musi dokładnie odpowiadać nazwie parametru komponentu Animator, z uwzględnieniem ukośników (`/avatar/parameters/v2/JawOpen` wskazuje parametr o nazwie `v2/JawOpen`) i wielkości liter. Gra szuka tej nazwy w komponencie Animator avatara. Jeśli avatar nie deklaruje parametru, gra pomija komunikat bez błędu, nawet przy włączonym szczegółowym logowaniu. Wartość zmiennoprzecinkowa nadal trafia wtedy do modułów śledzenia twarzy, dzięki czemu śledzenie przez OSC działa także na avatarach, które nie deklarują wszystkich ekspresji (zobacz [Śledzenie twarzy przez OSC](/avatars/osc-face-tracking/)). Gra odrzuca komunikaty z więcej niż jednym argumentem lub argumentem tekstowym.

Gra przelicza wartość na zadeklarowany typ parametru zgodnie z tabelą.

| Typ parametru | Wartość zapisywana przez OSC |
| --- | --- |
| Float | Liczba bez zmian, `T` oznacza `1`, a `F` oznacza `0` |
| Int | Liczba zaokrąglona do najbliższej liczby całkowitej |
| Bool | `true`, gdy wartość wynosi co najmniej `0.5` |
| Trigger | Wyzwala się przy wartości co najmniej `0.5`, w pozostałych przypadkach się resetuje |

Zapis przez OSC korzysta z tego samego mechanizmu zapisu parametrów co menu AAS, więc menu również się aktualizują (szczegóły na stronie [Mechanizmy zapisu parametrów](/avatars/parameter-setters/)). To parametr decyduje o tym, czy zmiana dociera do innych graczy, a nie OSC.

| Parametr | Zapis OSC | Widoczny dla innych graczy |
| --- | --- | --- |
| Zwykła nazwa w avatarze z włączonym Advanced Avatar Settings, w ramach budżetu synchronizacji | stosowany | tak |
| Nazwa zaczynająca się od `#` | stosowany | nie, tylko lokalnie |
| Trigger | stosowany | nie, wyzwalacze nigdy nie są synchronizowane |
| Przekroczony budżet synchronizacji lub wyłączone Advanced Avatar Settings | stosowany | nie |
| Jeden z parametrów podstawowych (`GestureLeft`, `Grounded` itd.) lub parametr sterowany krzywą animacji | ignorowany | |

Tabela opiera się na stronach [Parametry komponentu Animator](/avatars/animator-parameters/) i [Synchronizacja AAS i profile](/avatars/aas-bookkeeping/). Wartości zapisane przez OSC nigdy nie są samoczynnie zapisywane do profilu. Profil przechowuje wartości pozycji menu z chwili jego zapisania.

Gra zgłasza zadeklarowany parametr, gdy jego wartość faktycznie zmieni się za pośrednictwem mechanizmu zapisu parametrów w grze. Dotyczy to parametrów podstawowych takich jak `GestureLeft` i `MovementY`, zmian z menu, sterowników komponentu Animator, strumieni parametrów, wyzwalaczy, Lua oraz odsyłanych zapisów OSC. Gra nie zgłasza zapisu powtarzającego poprzednią wartość ani zapisów bezpośrednio w komponencie `Animator` Unity. Wysyła parametr tylko wtedy, gdy jego wartość różni się od ostatnio wysłanej. Po zmianie avatara czyści zapamiętane wartości, więc nowy avatar zgłasza każdą wartość ponownie przy jej zapisie.

## Skalowanie [#scaling]

`/avatar/eyeheight` żąda ustawienia wysokości oczu w metrach. Gra ignoruje wartość, jeśli liczba nie jest skończona, a w pozostałych przypadkach ogranicza ją do zakresu od `0.01` do `10000` metrów. Jest to szerszy zakres niż od `0.2` do `5` metrów, który dopuszcza suwak w grze i który zgłaszają `/avatar/eyeheightmin` i `/avatar/eyeheightmax`. W bieżącym buildzie światy nie mogą zawęzić żadnego z tych zakresów (zobacz [Zakres](/avatars/scaling-and-culling/#range)). Strona [Skalowanie i ukrywanie avatarów](/avatars/scaling-and-culling/) wyjaśnia, jak wysokość przekłada się na skalę avatara.

## Śledzenie twarzy [#face-tracking]

`/tracking/face/v1` przyjmuje jeden blok danych o długości dokładnie 102 bajtów, po jednym bajcie na ekspresję Unified Expressions. Gra pomija komunikaty w innym formacie i wykorzystuje tylko najnowszy blok w danej klatce. Odczytują go moduły śledzenia oczu i ust przez OSC. Wartości zmiennoprzecinkowe śledzenia twarzy mogą też przychodzić przez `/avatar/parameters/`.

Gra wysyła `/avatar/avatarfullfacetracking` jako `true`, gdy aktualny avatar ma komponent [CVR Face Tracking](/cck/components/cvr-face-tracking), żaden synchronizowany parametr nie ma nazwy zaczynającej się od `v2/` ani zawierającej `/v2/`, a moduł śledzenia oczu lub ust przez OSC działa. Nadawca może odczytać tę flagę, aby wybrać blok danych albo osobne parametry. Kolejność bajtów bloku, nazwy parametrów i dodatkowe wpisy `v2/` udostępniane przez OSCQuery opisuje strona [Śledzenie twarzy przez OSC](/avatars/osc-face-tracking/).

## Adresy sterowania [#input-addresses]

`/input/<name>` przekazuje sygnał do źródła sterowania działającego równolegle z klawiaturą i kontrolerami. Przy dopasowywaniu nazw gra pomija wielkość liter. Każda wartość jest zachowywana do chwili wysłania nowej, więc przycisk pozostaje wciśnięty do wysłania `F` lub `0`.

### Osie [#axes]

Oś przyjmuje liczbę zmiennoprzecinkową, całkowitą lub ciąg znaków reprezentujący liczbę. Gra ogranicza wartość do zakresu od `-1` do `1`.

| Nazwa | Efekt |
| --- | --- |
| `Horizontal` | Ruch w lewo (wartość ujemna) i w prawo (dodatnia). |
| `Vertical` | Ruch do tyłu (wartość ujemna) i do przodu (dodatnia). Steruje także przyspieszaniem i hamowaniem. |
| `LookHorizontal` | Obrót w lewo i w prawo. Tylko w trybie desktopowym. |
| `LookVertical` | Spojrzenie w dół i w górę. Tylko w trybie desktopowym. Skalowane zgodnie z czułością myszy. |
| `MoveHoldFB` | Wartość przewijania, służy do odsuwania i przyciągania trzymanych obiektów. |
| `GripLeftValue`, `GripRightValue` | Chwyt analogowy, dodatkowo ograniczony do zakresu od `0` do `1`. |

### Przyciski [#buttons]

Przycisk przyjmuje `T`/`F`, liczbę całkowitą `0` lub `1`, liczbę zmiennoprzecinkową `0` lub `1` albo ciąg znaków `0`, `1`, `true` lub `false`. Gra odrzuca inne wartości. Większość przycisków reaguje na naciśnięcie (zmianę stanu z wyłączonego na włączony).

| Nazwa | Efekt |
| --- | --- |
| `MoveForward`, `MoveBackward`, `MoveLeft`, `MoveRight` | Ruch podczas przytrzymania, sumowany z wartościami osi. |
| `LookLeft`, `LookRight`, `ComfortLeft`, `ComfortRight` | Obrót podczas przytrzymania. Tylko w trybie desktopowym. |
| `Jump` | Skakanie podczas przytrzymania, a w trybie lotu także wznoszenie. |
| `Run` | Sprint podczas przytrzymania. |
| `Crouch`, `Prone` | Przełączenie kucania lub leżenia po naciśnięciu. Przytrzymanie `Crouch` w trybie lotu powoduje także opadanie. |
| `UseLeft`, `UseRight` | Interakcja daną dłonią (spust). |
| `GrabLeft`, `GrabRight` | Chwyt daną dłonią. `GrabLeft` działa tylko w VR. |
| `DropLeft`, `DropRight` | Wymuszenie upuszczenia trzymanego obiektu. W trybie desktopowym oba przyciski upuszczają ten sam trzymany obiekt. |
| `QuickMenuToggleLeft` | Otwarcie lub zamknięcie Quick Menu. |
| `QuickMenuToggleRight` | Otwarcie lub zamknięcie Main Menu. |
| `Voice` | Działa jak przycisk mikrofonu. Przekazuje zarówno naciśnięcie, jak i stan przytrzymania, więc obsługuje tryb naciśnij i mów oraz tryb przełączania. |
| `IndependentHeadTurn` | Niezależny obrót głowy podczas przytrzymania. Naciśnij szybko dwa razy, aby przełączyć ten tryb. |
| `Zoom` | Przybliżenie obrazu podczas przytrzymania. |
| `Reload` | Ponowne wczytanie menu i HUD. |
| `ToggleNameplates`, `ToggleHUD` | Przełączenie widoczności plakietek z nazwami graczy lub HUD. |
| `SwitchMode` | Gra przyjmuje polecenie, ale w bieżącym buildzie nic na nie nie reaguje. |
| `ToggleFlightMode` | Przełączenie trybu lotu. |
| `Respawn` | Odrodzenie. |
| `ToggleCamera` | Przełączenie przenośnej kamery. |
| `ToggleSeated` | Przełączenie trybu gry na siedząco. |
| `PanicButton` | Ukrycie avatarów wszystkich innych graczy i usunięcie wszystkich propów. Ich przywrócenie może wymagać ponownego dołączenia do instancji. |
| `QuitGame` | Zamknięcie gry. |

### Wartości [#values]

Wejście tego rodzaju przyjmuje liczbę zmiennoprzecinkową, całkowitą lub ciąg znaków reprezentujący liczbę. Gra stosuje ją tylko wtedy, gdy różni się od poprzednio wysłanej wartości.

| Nazwa | Typ OSCQuery | Efekt |
| --- | --- | --- |
| `Emote` | `i` | Odtwarza emotkę o podanym numerze (wartość początkowa to `-1`, więc pierwsze `0` również liczy się jako zmiana). |
| `Toggle` | `i` | Ustawia stan przełącznika. |
| `GestureLeft`, `GestureRight` | `f` | Ustawia wartość gestu danej dłoni na skali opisanej na stronie [Gesty dłoni](/avatars/hand-gestures/). |

Wszystkie 44 nazwy wejść są widoczne w OSCQuery pod adresem `/input` jako węzły tylko do zapisu.

## ChatBox [#chatbox]

ChatBox ma dwa adresy. Oba wymagają włączonego ChatBoxa oraz opcji Settings > Audio & Comms > ChatBox > Enable OSC Msgs (`ChatBoxOSCMessagesEnabled`, domyślnie włączona). Gracze, którzy wyłączą to ustawienie, nie widzą też komunikatów OSC innych graczy, chyba że ustawią wyjątek dla danego gracza.

| Adres | Argumenty | Efekt |
| --- | --- | --- |
| `/chatbox/input` | `s` wiadomość, `T`/`F` wysłanie od razu, następnie opcjonalne `T`/`F` powiadomienie dźwiękowe (domyślnie wyłączone), `T`/`F` wyświetlenie w dymku ChatBoxa (domyślnie włączone), `T`/`F` wyświetlenie w oknie historii (domyślnie wyłączone) | Przy wyłączonym natychmiastowym wysyłaniu otwiera klawiaturę z wpisanym tekstem. Przy włączonym wysyła wiadomość od razu. |
| `/chatbox/typing` | `T`/`F` pisanie, następnie opcjonalne `T`/`F` powiadomienie dźwiękowe (domyślnie wyłączone) | Pokazuje lub ukrywa wskaźnik pisania nad graczem. |

Flagi muszą mieć typ logiczny. Gra odrzuca liczby całkowite. Przy nieprawidłowej liczbie lub typie argumentów wiadomości ChatBoxa gra zapisuje ostrzeżenie zaczynające się od `Attempted to send a ChatBox Msg`, `Attempted to set the ChatBox isTyping` lub `Attempted to set ChatBox typing notify value` i wskazuje nieprawidłowy argument, nawet przy wyłączonym szczegółowym logowaniu. Wiadomości wysyłane w ten sposób podlegają zwykłym ograniczeniom ChatBoxa. Maksymalnie 256 znaków, maksymalnie 1300 bajtów po zakodowaniu (znak spoza ASCII zajmuje do 4 bajtów) i maksymalnie 4 wiadomości w dowolnym przedziale 10 s (nadmiarowe są odrzucane bez komunikatu). Gra usuwa znaki sterujące poza znakami nowego wiersza i tabulatorami, a inni gracze widzą wiadomości OSC w turkusowym dymku.

## Proste narzędzie [#a-minimal-tool]

Ten przykład w Pythonie korzysta z pakietu `python-osc`. Ustawia parametr zmiennoprzecinkowy i logiczny avatara oraz wysyła wiadomość w ChatBoxie. `HairColor-r` i `HatOn` oznaczają parametry zadeklarowane przez avatar.

```python
from pythonosc.udp_client import SimpleUDPClient

client = SimpleUDPClient("127.0.0.1", 9000)
client.send_message("/avatar/parameters/HairColor-r", 0.5)
client.send_message("/avatar/parameters/HatOn", True)
client.send_message("/chatbox/input", ["Hello from my tool", True])
```

Aby odczytać dane zgłaszane przez grę, nasłuchuj na porcie, na który je wysyła.

```python
from pythonosc.dispatcher import Dispatcher
from pythonosc.osc_server import BlockingOSCUDPServer

dispatcher = Dispatcher()
dispatcher.map("/avatar/parameters/*", lambda address, *args: print(address, args))
BlockingOSCUDPServer(("127.0.0.1", 9001), dispatcher).serve_forever()
```

## Testowanie konfiguracji [#testing-your-setup]

Otwórz log gry (jego lokalizację opisuje strona [Logi gry](/logs/)) i poszukaj następujących wpisów.

| Wpis w logu | Znaczenie |
| --- | --- |
| `Stating OSC Server. Listener Port: 9000, Sender IP: 127.0.0.1, Sender Port: 9001, OSCQuery Service Name: ...` (pisownia oryginalna) | Serwer uruchamia się z tymi portami i nazwą usługi. |
| `OSC Server started successfully` | Serwer nasłuchuje. |
| `The port 9000 is already in use, we can't start the OSC Server Listener` | Inny program zajmuje port. Zamknij go lub użyj `--osc-listener-port=`. |
| `Found OSC Client for the service <name> :) HttpServer: ..., OSCServer: ...` | OSCQuery wykryło aplikację, która od tej chwili odbiera wychodzące komunikaty gry. |
| `Ignoring the service <name> because it's another ChilloutVR client` | OSCQuery wykryło innego klienta ChilloutVR i nic mu nie wysyła. |
| `[Receiving] Found handler and Queued action for <address> with the arguments: ...` | Tylko przy szczegółowym logowaniu. Gra przyjęła komunikat. |
| `[Receiving] Failed to find a valid handler for <address> ...` | Tylko przy szczegółowym logowaniu. Nieprawidłowy adres, liczba lub typ argumentów. |
| `[Sending] Sending OSC message to <address> with the arguments: ...` | Tylko przy szczegółowym logowaniu. Gra zgłosiła wartość. |

Jeśli gra przyjęła zapis parametru, ale avatar go nie deklaruje, nadal pojawia się wpis `[Receiving] Found handler`, po którym nic się nie dzieje. Jeśli po przyjęciu zapisu zadeklarowanego parametru nie pojawia się wpis `[Sending]` dla tego samego parametru, parametr jest tylko do odczytu (podstawowy lub sterowany krzywą animacji) albo wartość się nie zmieniła. Aby sprawdzić, co widzą inni gracze, obserwuj avatar z drugiego klienta. Drugi klient na tym samym komputerze wymaga własnej opcji `--osc-listener-port=`, ponieważ pierwszy zajmuje port 9000. Przy domyślnym prefiksie nazwy usługi drugi klient nie otrzymuje komunikatów OSC pierwszego przez OSCQuery.
