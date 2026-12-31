---
title: "Lookalikes"
description: "Widok ukrytego avatara u innych graczy: model Lookalike tworzony dla każdego przesłanego avatara, postać zastępcza, ustawienia Lookalike i testowanie."
tags: [avatars, runtime, content-filter]
source: "ABI_RC.Systems.Lookalikes.LookalikeSystem (Assembly-CSharp.dll)"
sourceHash: "43b9e84eaffb"
---

Lookalike to uproszczona kopia przesłanego avatara, którą tworzą serwery ChilloutVR. Klienci innych graczy wyświetlają ją w miejscu avatara podczas jego pobierania, po ukryciu ze względu na odległość, w przypadku blokady przez filtry lub gdy brakuje wersji avatara na ich platformę. Lookalike nie wymaga konfiguracji w Unity. Właściciel avatara decyduje jednak, czy inni gracze otrzymają jego kopię, dlatego warto znać możliwości i ograniczenia tego modelu.

## Budowa modelu Lookalike [#what-a-lookalike-is]

CCK 4.0.3-Preview.2 nie zawiera komponentu ani ustawień Lookalike. Model powstaje na serwerach z przesłanego avatara. Gdy gracz zakłada avatar, każdy klient, który może pokazać jego Lookalike, pobiera ten model tak samo jak pozostałą zawartość, żeby był dostępny w razie ukrycia avatara. Klient oglądającego pobiera Lookalike nawet wtedy, gdy avatar przekracza ustalone przez niego limity rozmiaru, ponieważ limity dotyczą tylko samego avatara.

Lookalike ma maksymalnie trzy poziomy szczegółowości. Na każdy przypada jedna siatka z jedną skompresowaną teksturą o rozmiarze do 8192 na 8192 pikseli. W przypadku avatara humanoidalnego siatka jest powiązana z kopią jego szkieletu, a w przypadku avatara typu Generic jest statycznym modelem. Plik zawiera również punkt widoku i punkt emisji głosu.

Gra renderuje Lookalike własnym shaderem, bez użycia materiałów avatara. Model korzysta ze świateł świata i sond oświetlenia, ale nie z sond odbić. Na PC najwyższy poziom szczegółowości wykorzystuje pełne cieniowanie oraz rzuca i odbiera cienie w czasie rzeczywistym. Dwa prostsze poziomy, a na Androidzie wszystkie poziomy, korzystają z oświetlenia obliczanego dla wierzchołków i nie mają cieni. Modele Lookalike innych graczy są renderowane na warstwie `PlayerNetwork` (10), tak samo jak ich avatary, więc widać je również w lustrach i kamerach pokazujących innych graczy.

## Widoczność dla innych graczy [#when-other-players-see-it]

Dla każdego innego gracza, którego avatar jest ukryty, klient oglądającego wybiera jeden z trzech modeli: Lookalike tego gracza, postać zastępczą lub model zastępczy dla avatarów typu Generic. Postać zastępcza jest wbudowanym modelem gry. Przyjmuje kolor główny i dodatkowy gracza oraz porusza się tak samo jak Lookalike.

| Sytuacja na kliencie oglądającego | Widoczny model |
| --- | --- |
| Avatar oczekuje w kolejce, trwa jego pobieranie lub przygotowywanie albo jego kopia czeka na klienta gracza korzystającego z avatara | Lookalike gracza |
| Ustawienie Avatar Distance Disabling ukrywa avatar (Disable Avatars at Distance lub Max Shown Avatar Limit), również po usunięciu go z pamięci przez Unload Hidden Avatars After | Lookalike gracza, dopóki znajduje się on w polu widzenia oglądającego lub opcja Cull Avatars by View jest wyłączona |
| Opcja Cull Avatars by View ukrywa gracza znajdującego się poza polem widzenia | Brak modelu |
| Ustawienie Show Avatars for, limit rozmiaru pobierania lub rozmiaru po dekompresji albo filtr tagu Flashing Effects, Screen Effects lub Jumpscare blokuje avatar | Lookalike gracza |
| Brak wersji dostępnej dla oglądającego (np. avatar tylko na PC oglądany na Androidzie), przesłana wersja jest nieobsługiwana przez jego grę lub trwa jej przetwarzanie na serwerach | Lookalike gracza |
| Oglądający wybrał Force Lookalike dla gracza lub jego avatara | Lookalike gracza |
| Brak dostępnego modelu Lookalike, ponieważ nie przesłano go dla avatara (np. właściciel wyłączył jego udostępnianie) albo nie udało się pobrać lub odczytać pliku | Postać zastępcza |
| Ustawienie Show Lookalikes for nie obejmuje gracza | Postać zastępcza |
| Oglądający wymusił ukrycie avatara | Postać zastępcza |
| Oglądający blokuje avatar z powodu zawartości dla dorosłych lub tagu Explicit, Suggestive, Violence, Gore lub Horror, a właściciel nie oznaczył wypieczonego modelu jako wolnego od tagów avatara | Postać zastępcza |
| Avatar został usunięty lub jego przetwarzanie na serwerze zostało wstrzymane | Postać zastępcza |
| Gracz korzysta z avatara Build & Test lub podglądu własnego modelu Lookalike | Postać zastępcza (Lookalike tylko wtedy, gdy serwer go prześle) |
| Nie udało się wczytać kopii avatara, przetwarzanie na serwerze zakończyło się błędem lub klient gracza korzystającego z avatara zgłosił nieudane wczytanie | Postać zastępcza jako czerwony hologram |

Jeśli avatar nadal się wczytuje, a w jego miejscu nie ma modelu Lookalike (ustawienia oglądającego nie obejmują gracza, avatar nie ma modelu Lookalike lub ten model jeszcze się wczytuje), gra wyświetla postać zastępczą w formie hologramu.

W przypadku avatara typu Generic lub avatara, dla którego własny klient gracza nie zdołał skonfigurować IK, klienci pozostałych graczy zastępują humanoidalny model Lookalike lub postać zastępczą wbudowanym modelem zastępczym dla avatarów typu Generic, przeskalowanym do wysokości gracza (zob. [Skalowanie i ukrywanie avatarów](/avatars/scaling-and-culling)). Lookalike utworzony z avatara typu Generic pozostaje w swojej pierwotnej postaci, a czerwonego hologramu sygnalizującego błąd gra nigdy nie zastępuje.

Jeśli Lookalike staje się dostępny dopiero podczas korzystania z avatara, klienci pozostałych graczy przełączają się na ten model po otrzymaniu go z serwera. Dopóki ich ustawienia ukrywania avatarów obejmują danego gracza, wstrzymują też pobieranie jego avatara. Lookalike pozostaje więc widoczny do czasu powrotu gracza w zasięg.

## Ruch modelu Lookalike [#how-it-moves]

W każdej klatce gra ustawia model Lookalike na podstawie sieciowych danych IK gracza. Kości humanoidalne, w tym palce, przyjmują pozycję przekazywaną do klienta oglądającego. Biodra również podążają za pozycją gracza z danych sieciowych, z wyjątkiem krótkiej chwili po założeniu przez klienta gracza nowego modelu, kiedy pozostają w położeniu spoczynkowym. Kości spoza szkieletu humanoidalnego (włosy, ogony, uszy, spódnice i akcesoria) pozostają w pozycji spoczynkowej.

Lookalike nie ma blendshape’ów, więc nie odtwarza ekspresji twarzy, wizemów, mrugania ani ruchu oczu. Na tym modelu nie działają też żadne funkcje avatara, w tym przełączniki, animacje materiałów, cząstki, światła, dźwięk, Dynamic Bones, Magica Cloth, komponenty Constraint i skrypty.

Palce modelu przejmują ułożenie palców avatara z sieciowych danych IK. Odzwierciedlają wpływ animacji gestów i śledzenia palców, ale tylko dopóki klient oglądającego odbiera dane palców, czyli gdy obserwowany gracz znajduje się dostatecznie blisko i w jego polu widzenia. Jeśli gra ukrywa avatar ze względu na odległość lub limit liczby wyświetlanych avatarów i zastępuje go modelem Lookalike, klient oglądającego żąda wyłącznie danych ciała, więc palce przestają odzwierciedlać ruchy avatara. Sposób rozpoznawania gestów opisano na stronie [Gesty dłoni](/avatars/hand-gestures).

Rozmiar modelu zależy od aktualnej wysokości oczu gracza, więc działa na niego uniwersalne skalowanie. Lookalike utworzony z avatara typu Generic jest statycznym modelem przeskalowanym do wysokości gracza. Podczas wyświetlania modelu Lookalike plakietka z nazwą gracza znajduje się nad jego głową, a punkt emisji głosu i punkt widoku gracza podążają za głową modelu.

## Poziomy szczegółowości [#detail-levels]

Poziom szczegółowości zależy od tego, jak wysoki wydaje się Lookalike na ekranie oglądającego. Gra porównuje pełną wysokość modelu z wysokością ekranu z perspektywy najbliższej kamery uwzględnianej przy ukrywaniu avatarów (zob. [Uwzględniane kamery](/avatars/scaling-and-culling#cameras-that-count)).

| | PC | Android |
| --- | --- | --- |
| Najwyższy poziom szczegółowości | Od około 6% wysokości ekranu | Od około 18% |
| Średni poziom szczegółowości | Od około 2% | Od około 6% |
| Najprostszy poziom | Poniżej tego progu | Poniżej tego progu |
| Liczba jednocześnie wyświetlanych modeli Lookalike na najwyższym poziomie szczegółowości | Bez limitu | 20 |
| Pełne cieniowanie i cienie w czasie rzeczywistym | Najwyższy poziom szczegółowości | Brak |
| Budżet czasu na przygotowanie modeli Lookalike w jednej klatce | 2 ms | 1 ms |

Gra wczytuje najpierw dwa prostsze poziomy, a najwyższy tylko wtedy, gdy Lookalike zajmuje dostatecznie dużo miejsca na ekranie. Zwalnia go ponownie około 10 sekund po tym, gdy przestaje być potrzebny. Po podejściu do modelu jego obraz może nabrać ostrości z krótkim opóźnieniem, a w zatłoczonej instancji nowe modele mogą pojawiać się po kilku klatkach.

## Tagi i filtry zawartości [#content-tags-and-filters]

Klient oglądającego wyświetla Lookalike tylko wtedy, gdy wszystkie przyczyny ukrycia avatara należą do następujących: trwa wczytywanie avatara lub ukrywa go Avatar Distance Disabling, obowiązuje ustawienie Show Avatars for, limit rozmiaru pobierania lub rozmiaru po dekompresji, filtr tagu Flashing Effects, Screen Effects lub Jumpscare, przesłana wersja jest niezgodna lub jeszcze przetwarzana, gracz korzysta z avatara Build & Test lub podglądu Lookalike albo wybrano Force Lookalike. Ponadto ustawienie Show Lookalikes for oglądającego musi obejmować danego gracza, chyba że oglądający wymusił wyświetlenie jego modelu Lookalike.

Blokada zawartości dla dorosłych (avatar z tagiem `Explicit` lub `Gore`, gdy oglądający wyłączył zawartość dla dorosłych) oraz filtry tagów `Explicit`, `Suggestive`, `Violence`, `Gore` i `Horror` ukrywają również Lookalike, chyba że właściciel avatara oznaczył aktualny wypieczony model jako wolny od tagów avatara. Po włączeniu tej opcji wymienione powody blokady również pozwalają wyświetlić Lookalike. Oglądający, który wymusił ukrycie gracza lub u którego nie udało się wczytać kopii avatara, zawsze widzi postać zastępczą.

Oficjalna dokumentacja Lookalikes podaje, że każdy zablokowany tag zawartości ukrywa również Lookalike. W aktualnym buildzie gry dotyczy to tagów Explicit, Suggestive, Violence, Gore i Horror, ale oglądający, który blokuje Flashing Effects, Screen Effects lub Jumpscare, nadal widzi Lookalike gracza. Pełną kolejność sprawdzania filtrów opisano na stronie [Filtrowanie zawartości](/cck/content-filtering#mature-content-and-content-tags).

## Opcje dostępne dla graczy [#what-players-choose]

| Opcja | Lokalizacja | Działanie |
| --- | --- | --- |
| Show Lookalikes for | Settings, Content Filters (zapis jako `ContentFilterLookalikes`) | Nobody, Friends lub Everyone (domyślnie). Friends obejmuje graczy korzystających z avatarów, którzy są znajomymi oglądającego. W przypadku pozostałych graczy w miejscu ich modeli Lookalike pojawia się postać zastępcza. Zmiana ustawienia lub listy znajomych ma natychmiastowy skutek dla wszystkich graczy w instancji. |
| Avatar Visibility | Quick Menu, na stronie gracza | Force Hide, Force Lookalike, Use Content Filter (domyślnie) lub Force Show. |
| Indywidualne ustawienie moderacji avatara | Ustawienie moderacji danego avatara | Zawiera tę samą opcję Lookalike, która obejmuje wszystkich graczy korzystających z danego avatara. Ustawienie dla konkretnego gracza ma pierwszeństwo przed ustawieniem dla avatara. |
| Avatar Distance Disabling | Settings, Content Filters | Ukryte w ten sposób avatary są wyświetlane jako modele Lookalike. Przy nowych ustawieniach funkcja jest włączona z odległością 25 m i obejmuje też znajomych (zob. [Skalowanie i ukrywanie avatarów](/avatars/scaling-and-culling#why-an-avatar-gets-culled)). |
| Highlight Players As Capsule | Ustawienie gracza (`GeneralPlayerHighlightCapsule`, domyślnie wyłączone, na Androidzie zawsze włączone) | Wskazanie dowolnego gracza podświetla kapsułę zamiast jego avatara. W przypadku gracza wyświetlanego jako Lookalike lub postać zastępcza podświetlana jest zawsze kapsuła. |

Force Lookalike zawsze wyświetla Lookalike danego gracza ze stanem Lookalike, nawet gdy gracza nie obejmuje ustawienie Show Lookalikes for, a klient oglądającego nigdy nie pobiera jego avatara. Jedyny wyjątek stanowi zawartość dla dorosłych. Gdy avatar ma tag `Explicit` lub `Gore`, a oglądający wyłączył zawartość dla dorosłych, widoczny jest stan Mature. Lookalike pojawia się tylko wtedy, gdy właściciel avatara oznaczył wypieczony model jako wolny od tagów avatara, a ustawienie Show Lookalikes for obejmuje tego gracza. W przeciwnym razie widoczna jest postać zastępcza. Force Hide pokazuje postać zastępczą ze stanem Self Moderation, natomiast Force Show dodaje stan Shown po wczytaniu avatara.

## Stan na plakietce z nazwą gracza [#the-nameplate-status]

Powód ukrycia avatara i postęp jego wczytywania pojawiają się w krótkim wierszu stanu na plakietce z nazwą gracza. Wiersz jest widoczny tylko razem z plakietką, czyli gdy gracz znajduje się w polu widzenia i w odległości do 25 m. Gdy wczytany avatar gracza jest ukryty ze względu na odległość, stan się nie pojawia, chyba że oglądający wymusił jego wyświetlenie (Shown) albo model Lookalike wyświetlany w jego miejscu jeszcze się wczytuje (Loading). Poniżej podano dokładne teksty wyświetlane przez grę:

| Stan | Kiedy się pojawia |
| --- | --- |
| Queued | Avatar czeka na swoją kolej pobierania lub na powrót gracza w zasięg. |
| Downloading N% | Trwa pobieranie avatara. |
| Loading | Avatar został pobrany i trwa jego przygotowywanie albo nadal wczytuje się model Lookalike wyświetlany w jego miejscu. |
| Waiting for wearer | Kopia jest gotowa i czeka, aż klient gracza korzystającego z avatara wczyta go oraz wyśle jego pozycję i ustawienia (zob. [Synchronizacja AAS i profile](/avatars/aas-bookkeeping#how-values-reach-other-players)). |
| Processing | Serwery ChilloutVR nadal przetwarzają avatar. |
| Processing paused | Przetwarzanie na serwerze wstrzymano na czas prac konserwacyjnych. |
| Failed to load | Nie udało się wczytać pakietu lub przygotować avatara (np. skrypt Lua lub WASM nie zakończył konfiguracji w ciągu 30 sekund), przetwarzanie na serwerze zakończyło się błędem lub klient gracza korzystającego z avatara zgłosił nieudane wczytanie. |
| Removed | Avatar nie jest już dostępny. |
| Incompatible | Brak wersji dostępnej dla oglądającego (niewłaściwa platforma, nieobsługiwana wersja, brak prawidłowego klucza) albo gracz korzysta z avatara Build & Test lub podglądu własnego modelu Lookalike. |
| Download size, Decompressed size | Avatar przekracza limit rozmiaru pobierania lub rozmiaru po dekompresji u oglądającego. |
| Mature | Avatar ma tag `Explicit` lub `Gore`, a oglądający wyłączył zawartość dla dorosłych. |
| Lookalike | Oglądający wybrał Force Lookalike. |
| Self Moderation | Oglądający wymusił ukrycie gracza lub avatara. |
| Visibility | Avatar jest ukryty przez ustawienie Show Avatars for u oglądającego. |
| Explicit, Suggestive, Flashing Effects, Screen Effects, Violence, Gore, Horror, Jumpscare | Tag objęty filtrem oglądającego. |
| Shown | Oglądający wybrał Force Show i avatar został wczytany. |
| Not logged in | Plakietka z nazwą lokalnego gracza w pokoju logowania. |

Gdy występuje kilka powodów jednocześnie, gra wyświetla pierwszy w kolejności Self Moderation, Visibility, następnie tagi w kolejności z tabeli, po czym dodaje ` +`, np. `Visibility +`.

## Ustawienia modelu Lookalike [#your-lookalike-settings]

Strona szczegółów avatara przesłanego przez lokalnego gracza zawiera panel Lookalike. W przypadku avatarów innych osób panel nie jest dostępny. Pokazuje model Lookalike w pozycji spoczynkowej na najwyższym poziomie szczegółowości, jaki udało się wczytać w ciągu około 5 sekund. Model można obracać przez przeciąganie. Panel zawiera dwa przełączniki, których stan jest zapisany dla danego avatara na serwerach ChilloutVR. Poniższe etykiety pochodzą z oficjalnej dokumentacji:

| Przełącznik | Działanie |
| --- | --- |
| Show my Lookalike to others | Określa, czy inni gracze w ogóle otrzymują Lookalike tego avatara. Po wyłączeniu opcji nie otrzymują modelu, więc w miejscu, w którym pojawiłby się Lookalike, widzą postać zastępczą. |
| My Lookalike has none of my avatar's tags | Umożliwia wyświetlanie modelu Lookalike graczom, którzy w przeciwnym razie widzieliby postać zastępczą z powodu zawartości dla dorosłych lub tagu Explicit, Suggestive, Violence, Gore lub Horror. Ustawienie dotyczy jednego wypieczonego modelu. |

Po próbie zapisania ustawień pojawia się jeden z poniższych komunikatów:

| Komunikat | Znaczenie |
| --- | --- |
| Lookalike settings saved. Switch avatars or rejoin to update other players. | Ustawienia zapisano. Gracze przebywający już w tej samej instancji otrzymają zmianę dopiero po zmianie avatara przez jego właściciela lub po jego ponownym dołączeniu do instancji. |
| This lookalike was replaced. Check the new preview before confirming. | Nowszy wypieczony model zastąpił ten oglądany dotychczas. Panel pokazuje teraz nowy model. |
| Could not save lookalike settings. | Nie udało się zapisać ustawień. |
| Unable to load your lookalike settings. Try again. | Panel nie zdołał pobrać ustawień. |

Z poziomu gry nie można zlecić ponownego wypiekania. Sposób wypiekania modeli Lookalike na serwerach i zlecania go ponownie w Community Hub oraz informacje o materiałach, które źle się wypiekają, znajdują się na oficjalnej stronie [Lookalikes](https://docs.chilloutvr.net/cck/avatar/lookalikes/).

## Zakładanie własnego modelu Lookalike [#wearing-your-lookalike]

Opcja Wear Lookalike w panelu pozwala założyć Lookalike danego avatara wyłącznie na lokalnym kliencie, dzięki czemu można obejrzeć go w lustrze i sprawdzić podczas poruszania się. Wymaga korzystania z przesłanego avatara, który już się wczytał. Gra ponownie pobiera ustawienia, czeka maksymalnie 5 sekund na najwyższy poziom szczegółowości, a następnie zastępuje avatar modelem Lookalike na humanoidalnym szkielecie sterowanym przez IK gracza (Lookalike avatara typu Generic pozostaje statycznym modelem) i wyświetla komunikat „Wearing lookalike locally”.

| Komunikat | Znaczenie |
| --- | --- |
| Load your regular avatar before previewing a lookalike. | Gracz nie korzysta z przesłanego avatara, avatar jeszcze się wczytuje, gracz korzysta z avatara Build & Test lub ma już włączony podgląd. |
| No owner preview is available for this avatar on this platform. | Gra nie zdołała pobrać ustawień Lookalike albo brak modelu tego avatara na platformę lokalnego gracza. |
| The lookalike changed. Review the new bake first. | Wypieczony model zmienił się od czasu otwarcia panelu. Panel pokazuje teraz nowy model. |
| Could not load the owner preview. | Wystąpił błąd podczas uruchamiania podglądu. |
| Failed to wear the lookalike. | Nie udało się wczytać pliku lub utworzyć szkieletu. W drugim przypadku gra ponownie wczytuje avatar gracza. |

Podczas podglądu inni gracze widzą lokalnego gracza tak samo jak podczas lokalnego testu, czyli jako postać zastępczą w kolorach gracza ze stanem Incompatible, i nie otrzymują żadnych ustawień jego avatara. Opcja Reload Avatar kończy podgląd i wczytuje poprzednio używany avatar. Zmiana avatara również kończy podgląd.

## Własny avatar podczas wczytywania [#your-own-avatar-while-it-loads]

Podczas pobierania i wczytywania własnego avatara lokalny gracz korzysta z postaci zastępczej w swoich kolorach, wyświetlanej jako hologram na humanoidalnym szkielecie sterowanym przez jego IK. Przy zmianie modelu zostaje zachowana wybrana wysokość gracza. Jego własna plakietka pokazuje stany Queued, Downloading N% i Loading. Jeśli nie uda się wczytać avatara lub własny klient gracza go zablokuje z dowolnego powodu, poza pokojem logowania, gracz otrzyma postać zastępczą w formie czerwonego hologramu. W pokoju logowania pojawia się zwykła postać zastępcza ze stanem Not logged in. Gra nigdy nie sprawdza własnego avatara gracza względem jego limitów rozmiaru.

W trybie desktopowym widok zachowuje przesunięcie względem poprzedniego punktu widoku podczas korzystania z postaci zastępczej na czas wczytywania, a po wczytaniu nowego avatara płynnie przechodzi do jego punktu widoku.

## Wygląd wypieczonego modelu [#what-a-bake-can-show]

Wygląd Lookalike zależy wyłącznie od wyniku wypiekania: jednej tekstury na poziom szczegółowości, renderowanej przez shader gry. Elementy wymagające działania shaderów avatara w grze, jego blendshape’ów lub animacji nie mogą pojawić się na modelu, podobnie jak cząstki i wszystko, co renderuje skrypt. Avatary typu Generic również otrzymują modele Lookalike, ale są one statyczne.

Ustawienie dotyczące tagów jest zapisywane osobno dla każdego wypieczonego modelu, więc odnosi się do modelu widocznego w panelu. W przypadku braku modelu Lookalike, jego niedostępności lub uszkodzenia gra wyświetla postać zastępczą. Jeśli avatar nie ma wersji na platformę oglądającego, gra nadal pokazuje mu model Lookalike, o ile jest dostępny.

## Wskaźniki, podświetlanie i skrypty [#pointers-highlighting-and-scripts]

Gdy lokalny klient wyświetla innego gracza jako Lookalike lub postać zastępczą, na tym modelu nie ma koliderów, wskaźników ani kontaktów jego avatara. Gra nie dodaje ich też do modelu zastępczego. Pozostaje jedynie kapsuła gracza, więc jego dłonie i głowa nie mogą aktywować wyzwalaczy ani kontaktów na lokalnym kliencie do czasu wyświetlenia avatara. Postać zastępcza używana przez lokalnego gracza podczas wczytywania własnego avatara ma humanoidalny szkielet i otrzymuje kontakty generowane przez grę.

Skrypty nie widzą avatara gracza, jeśli nie jest on wczytany na danym kliencie. W WASM metoda `Player.GetWornAvatar()` zwraca `null`, dopóki avatar jest wczytywany, oczekuje na klienta gracza korzystającego z avatara, podlega blokadzie lub filtrowaniu, wymuszono wyświetlanie jego Lookalike albo został usunięty z pamięci po zbyt długim ukrywaniu. W przypadku gracza wyświetlanego jako Lookalike wyłącznie ze względu na odległość lub limit liczby wyświetlanych avatarów metoda nadal zwraca jego avatar z nieaktywnym obiektem głównym, aż do usunięcia avatara z pamięci (zob. [Parametry komponentu Animator](/avatars/animator-parameters#scripting-view)). Zdarzenia Lua dotyczące wczytania i usunięcia avatara wywołują się tylko dla właściwych avatarów, nigdy dla Lookalike ani postaci zastępczej. Punkt widoku i punkt emisji głosu innego gracza (w WASM `Player.GetViewPoint()` i `GetVoicePoint()`) podążają za głową modelu Lookalike podczas jego wyświetlania.

## Wpisy w logu [#log-lines]

Poniższe wpisy w pliku `Player.log` (zob. [Logi gry](/logs/)) pomagają ustalić, dlaczego model Lookalike się nie pojawił lub nie można było go założyć:

| Wpis w logu | Znaczenie |
| --- | --- |
| `Lookalike for avatar <id> could not be read: <reason>` | Nie udało się odszyfrować lub odczytać pobranego pliku (w przypadku nieudanego pobrania modelu Lookalike pojawia się zamiast tego wpis `Unable to finish download job for lookalike/<id>`). Możliwe przyczyny to `Not a lookalike file`, `Lookalike file is cut short`, `Lookalike file is damaged`, `Lookalike file has a broken header`, `Lookalike file has a broken level <n>` oraz `Lookalike file ended early`. Jeśli błąd wystąpi podczas pierwszego wczytywania modelu, klient, który go zapisał w logu, pokazuje postać zastępczą. Jeśli wystąpi później przy wczytywaniu najwyższego poziomu szczegółowości, Lookalike pozostaje na prostszych poziomach. |
| `Lookalike for avatar <id> could not be created: <reason>` | Plik został odczytany, ale nie udało się przygotować poziomu szczegółowości. Obowiązuje ta sama zasada co wyżej. |
| `Lookalike <key> cannot be worn: its file could not be loaded` (lub `its rig could not be built`) | Operacja Wear Lookalike zakończyła się niepowodzeniem. |
| `Lookalike of avatar <id> cannot be worn: <reason>` | Nie udało się utworzyć szkieletu dla Wear Lookalike, np. z powodu `its file has no usable humanoid`. |
| `Could not display lookalike: <reason>` | Podgląd w panelu Lookalike zakończył się błędem. |
| `Avatar announced for <name>: reason ..., avatar <id>, number <n>, failed job <id>` | Serwer poinformował o avatarze, którego przetwarzanie się nie powiodło. Przy zgłaszaniu błędu podaj identyfikator zadania. |

## Testowanie [#testing]

1. Otwórz stronę szczegółów przesłanego przez siebie avatara, przejdź do panelu Lookalike i obróć podgląd, aby sprawdzić rezultat wypiekania.
2. Naciśnij Wear Lookalike i obserwuj swoje odbicie w lustrze podczas poruszania się, aby sprawdzić, jak zgina się model Lookalike.
3. Wczytaj ponownie avatar, a następnie dołącz do instancji z drugim klientem lub znajomym. W Quick Menu drugiego klienta ustaw Avatar Visibility dla testowanego gracza na Force Lookalike i sprawdź, czy widać jego model Lookalike ze stanem Lookalike. Wykonaj gesty blisko oglądającego. Palce modelu Lookalike powinny podążać za palcami avatara, a twarz pozostawać nieruchoma.
4. Jeśli avatar ma tagi zawartości, sprawdź jego wygląd z konta, które je blokuje, przed zmianą ustawienia dotyczącego tagów i po niej. Pamiętaj, że inni gracze otrzymują zapisaną zmianę dopiero po zmianie avatara przez jego właściciela lub po jego ponownym dołączeniu do instancji.
5. Przywróć ustawienie Avatar Visibility do Use Content Filter.

## Powiązane strony [#related]

[Skalowanie i ukrywanie avatarów](/avatars/scaling-and-culling) opisuje ukrywanie na podstawie odległości i avatary typu Generic, [Filtrowanie zawartości](/cck/content-filtering) omawia filtry i kolejność ich sprawdzania, a [Narzędzia do testowania i pomiaru wydajności](/cck/testing-and-performance#local-test-avatars-and-other-players) wyjaśniają, co widzą inni gracze podczas testowania avatara.
