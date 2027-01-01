---
title: Rozwiązywanie problemów
description: "Gdy skrypt nie działa: najczęstsze problemy podczas budowania i działania skryptów CVR WASM, ich objawy i sposoby rozwiązania."
tags: [wasm, troubleshooting]
sourceHash: "f00f3ab34b0b"
---

Przewodnik opisuje problemy występujące przy pisaniu skryptów CVR WASM, ich objawy, przyczyny i sposoby rozwiązania. Problemy podzielono według okoliczności wystąpienia: podczas budowania w Unity, podczas działania skryptu z błędem w logu lub bez wpisu w logu oraz w związku z uprawnieniami, przechowywaniem plików, komunikacją sieciową i zdarzeniami UnityEvent.

W artykule [Błędy kompilatora i debugowanie skryptów WASM](errors-and-debugging.md) znajduje się pełny wykaz kodów diagnostycznych walidatora oraz błędów kompilatora C# wraz z ich przyczynami w ChilloutVR. Artykuł wskazuje też lokalizację logu gry i wpisy, których należy w nim szukać.

## Problemy podczas budowania [#build-time]

### Dlaczego CCK przy pierwszej próbie zbudowania projektu zatrzymuje się na komunikacie „Installing...”? [#first-cck-build-hangs-at-installing]

Przy pierwszej próbie zbudowania projektu pasek postępu może wyświetlać komunikat „Installing .NET SDK” lub „Installing WASI SDK” dłużej niż kilka minut. CCK pobiera wtedy .NET SDK, WASI SDK i moduł WASM dla CCK do folderu `ChilloutVR/CVRBuildTools/` w lokalnym katalogu danych aplikacji, więc oczekiwanie jest normalne. Poczekaj na zakończenie pobierania. Przy kolejnych próbach CCK skorzysta z pobranych plików. Jeśli pobieranie rzeczywiście się zatrzymało, usuń niekompletny folder `local-dotnet` lub `wasi-sdk` i ponów budowanie, aby CCK pobrał pliki od nowa.

### Dlaczego pojawia się `error CS0103`, mimo że typ został zaimportowany? [#error-cs0103-for-a-type-that-is-clearly-imported]

Panel Console w Unity wyświetla komunikat `The name 'Foo' does not exist in the current context`, mimo że kompilator Unity zaakceptował skrypt. CCK kompiluje skrypty po raz drugi z użyciem modułu WASM dla CCK, który zawiera tylko te elementy Unity, z których mogą korzystać skrypty. Typy spoza tego zakresu (na przykład `UnityEngine.Application`) powodują błąd. Usuń odwołanie do takiego typu albo zastąp go dostępnym odpowiednikiem. Brakujące elementy wymienia artykuł [Niedostępne API](api/not-exposed.md).

### Co oznacza `error CS0104` z komunikatem 'Object' is an ambiguous reference? [#error-cs0104-object-is-an-ambiguous-reference]

Podczas kompilacji CCK dodaje do każdego skryptu `using System;` oraz kilka innych przestrzeni nazw, więc sama nazwa `Object` może oznaczać zarówno `System.Object`, jak i `UnityEngine.Object`. Wpisz pełną nazwę `UnityEngine.Object`.

### Co oznacza `error NETSDK1005` z komunikatem No matching frameworks? [#error-netsdk1005-no-matching-frameworks]

Zainstalowany .NET SDK ma inną wersję niż wymagana przez CCK (w obecnej wersji CCK jest to `10.0.100-preview.5.25277.114`). Usuń folder `local-dotnet` znajdujący się w `CVRBuildTools` i ponów budowanie, aby CCK zainstalował dokładnie tę wersję.

### Co oznacza `WasmCompilationException: Failed To Compile Wasm`? [#wasmcompilationexception-failed-to-compile-wasm]

Budowanie w CCK kończy się tym wyjątkiem, bezpośrednio nad którym znajduje się co najmniej jeden wpis zawierający `error`, zwykle `error CS`. Treść wyjątku podaje też kod zakończenia polecenia `dotnet publish` i przytacza wszystkie wiersze jego wyjścia poza ostrzeżeniami. Przewiń panel Console w Unity w górę do wpisów z błędami i popraw wskazane problemy. Najczęstsze przyczyny to użycie składowej niedostępnej dla skryptów, kod wymagający refleksji, gdy jest ona wyłączona (ustawienie domyślne), oraz brak modyfikatora `partial` w klasie `WasmBehaviour` (`CS0260`).

### Dlaczego kompilator zgłasza ostrzeżenia lub błędy dotyczące refleksji? [#reflection-warnings-or-errors]

Pojawiają się komunikaty `IL2026`, `IL3050` lub `IL3002` dotyczące refleksji lub „Using dynamic code”. Kod wymaga refleksji podczas działania skryptu, a domyślnie podczas budowania jest ona wyłączona. Najlepiej usuń użycie refleksji, ponieważ skrypty prawie nigdy jej nie potrzebują. Można też włączyć `enableReflection` w komponencie `CCKWasmProjectDescriptor`, ale znacznie zwiększa to rozmiar modułu.

## Błędy podczas działania widoczne w logu [#runtime-an-error-in-the-log]

Gdy gra odrzuca wywołanie, w logu pojawia się nazwa wywołania i typ wyjątku. Skrypt otrzymuje wyjątek z tym samym komunikatem (zobacz [Wyjątki w skrypcie](errors-and-debugging.md#exceptions-in-your-script)).

### Dlaczego blok `catch` dla konkretnego typu wyjątku nigdy się nie wykonuje lub nie kompiluje? [#a-catch-for-a-specific-exception-type-never-runs-or-does-not-compile]

W buildzie Release (domyślnie przy Build & Test oraz przesyłaniu zawartości) każdy wyjątek zgłaszany przez grę w skrypcie dociera jako `WasmScripting.WasmRemoteException`, niezależnie od typu wskazanego w logu. W buildzie Debug (tryb testowy CCK lub opcja Enable Debugging w komponencie `CCKWasmProjectDescriptor`) każdy wyjątek zostaje opakowany w inny wyjątek, zanim trafi do bloku `catch`. Bezpośrednie użycie nazw typów również nie działa. Typu `WasmRemoteException` brakuje w kopii bibliotek CCK, z którą Unity kompiluje skrypty, a zapis `catch (WasmAccessDeniedException)` powoduje błąd `CS0246` podczas budowania w CCK. Przechwyć `Exception` i odczytaj `e.GetBaseException().Message` (zobacz [Wyjątki w skrypcie](errors-and-debugging.md#exceptions-in-your-script)).

### Co oznacza `requires Self scope, the target object is ExternalContent.`? [#requires-self-scope-the-target-object-is-externalcontent]

Skrypt próbuje zapisać wartość w obiekcie spoza zawartości, do której należy, na przykład w avatarze innego gracza albo w obiekcie świata ze skryptu propa. Odczyt danych z innej zawartości działa, ale zapis wymaga obiektu należącego do tego samego świata, propa lub avatara co skrypt. Jeśli zakres obiektu docelowego to `None`, obiekt jest prefabem jako zasobem projektu. Użyj jego instancji na scenie.

### Co oznacza `requires Self owner context, this script runs as Other.`? [#requires-self-owner-context-this-script-runs-as-other]

Wywołanie działa tylko na kliencie właściciela zawartości, czyli w przypadku propa u gracza, który go przywołał. Przykładem jest `Prop.Destroy`. Przed wywołaniem sprawdź warunek `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` lub wyślij wiadomość sieciową do gracza, który przywołał propa, aby jego klient wykonał wywołanie.

### Dlaczego każde wywołanie API Unity w skrypcie avatara zgłasza wyjątek? [#every-unity-call-throws-in-an-avatar-script]

Skrypt avatara zgłasza wyjątek z komunikatem „this script runs as None” nawet przy odczycie właściwości takich jak `transform.position`, choć ten sam skrypt działa w trybie testowym CCK i w propach. W bieżącym buildzie gry skrypty avatarów nie mają przypisanego właściciela, więc gra odrzuca każde wywołanie sprawdzające dostęp skryptu do obiektów. Tego problemu nie można rozwiązać z poziomu skryptu (zobacz [Uprawnienia i kontrola dostępu](permissions.md#avatar-scripts)). W skrypcie avatara korzystaj tylko z działających tam wywołań (metod odczytu CVR, `Networking`, `Debug.Log`) lub przenieś tę logikę do propa albo świata.

### Dlaczego w logu pojawia się `TrapException`? [#trapexception-in-the-log]

Gra przerwała wywołanie z powodu przekroczenia budżetu czasu obliczeń lub błędu krytycznego w skrypcie. Jeśli przerwanie nastąpi w trakcie tworzenia komponentów skryptów danej zawartości, gra oznaczy jej skrypty jako uszkodzone i przestanie je wykonywać. Równie poważne skutki ma przekroczenie budżetu w trakcie wykonywania kodu przy obsłudze późniejszego zdarzenia. Gra nadal wywołuje skrypty, ale każde kolejne wywołanie w tej zawartości natychmiast kończy się błędem. W logu co klatkę pojawia się więc `TrapException` i żaden z jej skryptów nie działa do czasu ponownego wczytania zawartości. Nieprzechwycony wyjątek w `OnWorldPermissionsChanged` również powoduje wpis `TrapException` w logu, lecz w tym przypadku skrypty nadal działają.

Rozłóż kosztowne operacje na kilka klatek i unikaj długich pętli po liście graczy lub obiektów sceny. Propy i avatary mają do dyspozycji maksymalnie 50 ms na wywołanie i około 50 ms obliczeń na sekundę, a światy odpowiednio 200 ms na wywołanie i około 200 ms na sekundę (zobacz [Limity](limits.md#compute-budget)).

### Dlaczego wywołanie związane z teksturą, shaderem lub fizyką zgłasza wyjątek? [#an-exception-from-a-texture-shader-or-physics-call]

Zabezpieczenie odrzuciło argumenty. Zabezpieczenia odrzucają tekstury przekraczające 16384 piksele na bok lub 1 GiB, niezainicjalizowane tekstury, globalne właściwości shadera bez prefiksu `_CCK`, `_AudioTexture` lub `_Udon`, grawitację powyżej 1000 i wartości, które nie są liczbami skończonymi. Przestrzegaj ograniczeń podanych w artykule [Limity](limits.md#guards).

### Dlaczego błąd jednego skryptu zatrzymuje `Update` innych skryptów? [#one-scripts-error-stops-other-scripts-update]

Każdy włączony komponent skryptu danej zawartości otrzymuje `Update` (i pozostałe zdarzenia klatkowe) w jednym przebiegu, kolejno, w porządku, którego nie można ustalić (`[DefaultExecutionOrder]` nie ma wpływu na kolejność, zobacz [Kolejność wykonywania](events.md#execution-order)). Jeśli wyjątek w `Update` jednego z komponentów nie zostanie przechwycony, przebieg dla tej klatki się kończy. Komponenty, na które jeszcze nie przyszła kolej, również nie otrzymują swojego `Update`, a w logu wyjątek pojawia się w każdej klatce. Usuń przyczynę wyjątku lub przechwyć go wewnątrz metody `Update`, w której występuje.

## Problemy podczas działania bez wpisu w logu [#runtime-nothing-in-the-log]

### Dlaczego skrypt nie działa, choć nie zgłasza błędu? [#the-script-silently-does-nothing]

Wywołanie nie przynosi efektu i nie pojawia się żaden wpis w logu. Najczęstsze przyczyny zestawiono w tabeli.

| Przyczyna | Sposób sprawdzenia |
| --- | --- |
| Wywołanie jest dostępne tylko w światach, a skrypt znajduje się w propie lub avatarze, gdzie się kompiluje, ale nic nie robi. | Sprawdź oznaczenie składowej w [dokumentacji typów](api/types/) lub [wykaz powiązań API](api/bindings-surface.mdx). |
| Moduł CCK udostępnia API, ale gra nie wykonuje związanych z nim operacji (`CVR.CVRClone`). | Zobacz [Niedostępne API](api/not-exposed.md#in-the-module-but-not-callable). |
| Wywołanie dostępne tylko w światach zwróciło obiekt. Obiekt nie ma wartości `null`, więc sprawdzenie tej wartości nie wykrywa problemu, a następne wywołanie na obiekcie kończy się błędem lub działa na innym, niepowiązanym obiekcie. | Przed wywołaniem sprawdź typ zawartości, zamiast sprawdzać zwróconą wartość. |
| Nazwa metody obsługi zdarzenia zawiera literówkę, więc gra nigdy jej nie wywołuje. | Porównaj nazwę z artykułem [Zdarzenia](events.md). Zdarzenie dotyczące uprawnień to `OnWorldPermissionsChanged`. W komentarzach samego CCK nadal widnieje starsza nazwa `OnPermissionsResult`, której gra nigdy nie wywołuje. |
| Metoda docelowa zdarzenia UnityEvent nie ma atrybutu `[ExternallyVisible]`. | Zobacz [Dlaczego wywołania UnityEvent nie docierają do skryptu?](#unityevent-calls-do-not-reach-the-script). |
| Zabezpieczenie ograniczyło wartość, na przykład `Light.cullingMask` pomija warstwy od 13 do 15, a odległość renderowania cieni ma określoną granicę. | Zobacz [Limity](limits.md#guards). |
| Kod działa w kopii, w której sprawdzenie właściciela powoduje wcześniejsze zakończenie metody. | Zapisz wynik `WasmUtils.GetOwnerContext()` w logu każdego klienta. |

Umieść kod przeznaczony wyłącznie dla świata w bloku `#if CVR_SCRIPTING_CONTEXT_WORLD`, aby podczas budowania propa lub avatara CCK pominął go i nie dołączał wywołań, które nie przynoszą efektu.

### Dlaczego prop przestaje reagować, gdy gracz, który go przywołał, opuszcza instancję? [#a-prop-stops-responding-after-its-spawner-leaves]

Właściciel propa jest ustalany przy wczytywaniu każdej kopii. Jeśli prop pozostaje w instancji po wyjściu gracza, który go przywołał, każda pozostała kopia działa w kontekście `Other`. Kod wymagający kontekstu `Self` nie wykonuje się więc na żadnym kliencie, a wynik porównania `Prop.GetCurrentProp().GetSpawner()` z `null` jest prawdziwy. Obsłuż `OnPlayerLeft` dla gracza, który przywołał propa, i zatrzymaj działanie propa zgodnie z przykładem w artykule [Skrypty WASM w propach](prop-scripting.md#when-the-spawner-leaves).

## Serializacja po ponownym zbudowaniu [#serialization-after-a-rebuild]

### Dlaczego pole publiczne po ponownym zbudowaniu wraca do wartości domyślnej? [#public-field-reset-after-rebuild]

Wartość ustawiona w panelu Inspector w Unity po zbudowaniu przez CCK wraca do wartości domyślnej. Pole jest oznaczone jako `public`, ale ma nieobsługiwany typ, lub ma typ własnej klasy albo struktury, której jedno z pól nie jest obsługiwane. Wystarczy jedno pole prywatne bez `[SerializeField]`, jedna właściwość automatyczna lub jedno pole nieobsługiwanego typu, aby pominąć cały typ. Użyj obsługiwanego typu, oznacz własny typ atrybutem `[Serializable]` i modyfikatorem `partial` oraz popraw jego pola (zobacz [Serializacja](serialization.md#your-own-classes-and-structs)).

### Dlaczego pole prywatne traci wartość z panelu Inspector? [#private-field-loses-its-inspector-value]

Prywatne pole ma w grze wartość domyślną zamiast wartości ustawionej w panelu Inspector. Dodaj atrybut `[SerializeField]`, tak jak w Unity. Pole pojawi się w panelu Inspector, a jego wartość zostanie uwzględniona w buildzie. Sam atrybut `[WasmSerialized]` nie pokazuje pola w panelu Inspector. Uwzględnia jedynie wartość, którą pole ma w edytorze podczas budowania. Żaden z tych atrybutów nie zapisuje wartości zmienianych przez działający skrypt. Przy każdym wczytaniu zawartości pole wraca do wartości z buildu. Dane, które mają przetrwać między wizytami w świecie, zapisuj za pomocą mechanizmu [Przechowywanie plików](file-storage.md).

### Dlaczego pole publiczne nieoczekiwanie zachowuje wartość? [#public-field-unexpectedly-keeps-a-value]

W odwrotnym przypadku pole publiczne przeznaczone na stan skryptu podczas działania zachowuje wartość z edytora, ponieważ pola publiczne domyślnie podlegają serializacji. Dodaj do pola atrybut `[NonWasmSerialized]`.

## Uprawnienia świata [#world-permissions]

### Dlaczego okno z prośbą o uprawnienia nigdy się nie pojawia? [#the-permission-prompt-never-appears]

Gra wyświetla najwyżej jedno okno z prośbą o uprawnienia na każde wczytanie świata. Okno nie pojawia się, gdy żądanie odpowiada zapisanym wcześniej wyborom gracza dla danego świata. Przeprowadź sprawdzenia w tej kolejności.

1. Sprawdź, czy skrypt należy do świata. W propie lub avatarze `WorldPermissions.Request` nic nie robi.
2. Sprawdź, czy żądanie jest wykonywane w `Start` lub później. Gra może odrzucić żądanie z `Awake` lub z wywołania `OnWorldPermissionsChanged`, które świat otrzymuje podczas wczytywania.
3. Sprawdź, czy żaden inny skrypt nie wystąpił o uprawnienia wcześniej podczas tej samej wizyty. Liczy się tylko pierwsze żądanie, które otwiera okno.
4. Sprawdź, czy zapisana odpowiedź gracza nie odpowiada dokładnie żądaniu. Usuń plik `WasmPermissions.json` z folderu danych świata, aby ponownie przetestować okno (jego lokalizację podaje artykuł [Uprawnienia świata](world-permissions.md#testing)).
5. Sprawdź, czy `Request` nie zgłosiło wyjątku. Domena w `HttpAllowedDomains`, która nie zaczyna się od `https://`, powoduje wyjątek z komunikatem `only https protocol is allowed in http api`.

### Dlaczego okno z prośbą o uprawnienia pojawia się przy każdej wizycie? [#the-prompt-appears-on-every-visit]

Zapisana odpowiedź gracza różni się od żądania, więc gra ponawia prośbę przy każdej wizycie. Gracz wyłączył część uprawnień albo wartość `FileStorageStorageLimit` nie odpowiada żadnej z dostępnych pozycji suwaka i zapisana wartość nigdy nie będzie zgodna z żądaniem. Wystąp o jedną z dostępnych wartości, na przykład 64 KB, 1 MB lub 4 MB. Sposób jednokrotnego składania prośby opisuje artykuł [Uprawnienia świata](world-permissions.md#asking).

### Dlaczego `OnWorldPermissionsChanged` nigdy się nie wykonuje? [#onworldpermissionschanged-never-fires]

Nazwa metody zawiera literówkę (poprawna nazwa to `OnWorldPermissionsChanged`) albo skrypt znajduje się w propie lub w kopii avatara u innego gracza, gdzie zdarzenie nie jest obsługiwane (kopia avatara u gracza, który z niego korzysta, otrzymuje zdarzenie świata, zobacz [Uprawnienia świata](world-permissions.md#props-and-avatars)). Metoda nie wykonuje się również, gdy gracz wybiera Ignore w oknie. Działają zarówno `void OnWorldPermissionsChanged()`, jak i `void OnWorldPermissionsChanged(WorldPermissions granted)`, niezależnie od tego, czy metoda jest prywatna, czy publiczna. Metoda wykonuje się raz podczas wczytywania świata, nawet jeśli skrypt nie wystąpił o żadne uprawnienia. Użyj metody bez parametrów lub z dokładnie jednym parametrem typu `WorldPermissions`. Przy każdym innym typie parametru budowanie nadal się powiedzie, ale każde wywołanie zdarzenia zakończy się błędem nieprawidłowego rzutowania.

### Dlaczego `Player.GetUserId()` zwraca `00000000-0000-0000-0000-000000000000`? [#playergetuserid-returns-00000000-0000-0000-0000-000000000000]

Gracz nie przyznał uprawnienia User Identity dla tego świata lub odczyt następuje wewnątrz wywołania `OnWorldPermissionsChanged` po wybraniu przez gracza Apply, kiedy metoda nadal zwraca wynik zgodny z poprzednim wyborem gracza. Odczytaj wartość klatkę później.

## Przechowywanie plików [#file-storage]

### Dlaczego wywołania `FileStorage` zgłaszają wyjątek albo nie przynoszą efektu? [#filestorage-calls-throw-or-do-nothing]

W propie lub avatarze wywołania nie przynoszą efektu i zwracają puste wartości bez błędu. W świecie zgłaszają wyjątek z komunikatem „File Storage API is currently not permitted.”, dopóki gracz nie przyzna uprawnienia File Storage.

Przenieś obsługę plików do skryptu świata i w nim ustal, który klient zapisuje dane. W skrypcie świata wywołaj `WorldPermissions.Request(...)` w `Start` i korzystaj z `FileStorage` dopiero wtedy, gdy `OnWorldPermissionsChanged` zgłosi przyznanie uprawnienia `FileStorageApiAllowed`.

### Dlaczego pierwsza próba zapisu zgłasza `ArgumentNullException`? [#the-first-save-throws-argumentnullexception]

Gracz przyznał uprawnienie File Storage, ale zapis pliku, który jeszcze nie istnieje, zgłasza `ArgumentNullException`. Ten sam wyjątek zgłaszają `ReadFile`, `GetFileSize` i `DeleteFile`, gdy podana nazwa nie odpowiada istniejącemu plikowi. W bieżącym buildzie gry dzieje się tak, jeśli gracz nie przyznał również uprawnienia Read User Files (`FileStorageReadRawFiles`). Wystąp o oba uprawnienia i przed odczytem wywołaj `FileExists`. Problem nie występuje w trybie testowym CCK w edytorze, ponieważ CCK 4.0.3-Preview.2-WASM zawiera nowszy kod obsługi plików niż gra. Pełne zestawienie różnic zawiera artykuł [Przechowywanie plików](file-storage.md#differences-in-the-current-game-build).

### Dlaczego po pewnym czasie zapis przestaje działać? [#saves-stop-working-after-a-while]

Zapis zgłasza wyjątek z komunikatem „The directory size limit was reach...” lub „The max file limit was reached...”. Łączny rozmiar zapisanych plików świata, ich nagłówków i pliku indeksu gry przekroczyłby limit miejsca wybrany przez gracza albo świat ma już 1000 plików. Nadpisz niepotrzebne pliki mniejszą ilością danych i ponownie używaj ich nazw (przy nadpisywaniu liczy się tylko różnica rozmiarów, a w bieżącym buildzie gry `DeleteFile` nie może usunąć zapisanego pliku). Ograniczaj rozmiar danych lub wystąp o większy limit przez `WorldPermissions.Request`. Gracz mógł też zmniejszyć limit na stronie Permissions danego świata.

### Dlaczego zapisanego pliku nie można ponownie odnaleźć? [#a-saved-file-cannot-be-found-again]

Nazwa zawiera znaki spoza ASCII, które bieżący build gry zapisuje, ale później nie potrafi odnaleźć pliku o takiej nazwie. Możliwe też, że dwie nazwy różnią się tylko znakami niedozwolonymi przez Windows w nazwach plików (takimi jak `/`). Gra usuwa te znaki, więc obie nazwy wskazują ten sam plik. Używaj krótkich nazw zawierających wyłącznie znaki ASCII.

## Komunikacja sieciowa [#networking]

### Dlaczego `Networking.SendMessage` nie wysyła wiadomości, choć nie zgłasza błędu? [#networkingsendmessage-silently-fails]

Skrypt wysyła wiadomość, ale żaden inny klient jej nie odbiera. Dane wiadomości mogą przekraczać 8113 bajtów lub kolejka może przekraczać 256 KB. W obu przypadkach `Networking.WillMessageBeDropped(size)` zwraca true (zmierz rozmiar przez `BufferWriter.Position`, zamiast używać `Length`). Wiadomości mogą czekać z powodu wyczerpania chwilowego limitu wysyłania, na co wskazuje wynik `Networking.NetworkCloggedPercentage()`. Wszystkie identyfikatory w `playerIds` mogą należeć do graczy, którzy wyszli, lub tylko do lokalnego gracza. Odbiór własnej wiadomości wymaga ustawienia `loopback: true`. Możliwe również, że w chwili dotarcia wiadomości kopia zawartości u odbiorcy nie była jeszcze wczytana.

Zależnie od przyczyny podziel dane na mniejsze części, wysyłaj wiadomości rzadziej, odśwież listę graczy lub zadbaj o to, aby kopie wczytane później występowały o aktualny stan. Wszystkie reguły opisuje artykuł [Komunikacja sieciowa](networking.md).

### Dlaczego wiadomości z avatara nigdy nie docierają? [#messages-from-an-avatar-never-arrive]

W bieżącym buildzie gry kopia avatara u gracza, który z niego korzysta, nie może wymieniać wiadomości z pozostałymi kopiami, ponieważ otrzymuje inny adres sieciowy. Przenieś logikę komunikacji sieciowej do propa przywoływanego przez avatar. Przyczynę opisuje artykuł [Komunikacja sieciowa](networking.md#avatar-scripts).

### Dlaczego funkcje obsługi zdarzeń wykonują się na niewłaściwych klientach? [#handlers-run-on-the-wrong-client]

Logika przeznaczona dla jednego klienta wykonuje się u wszystkich graczy lub u żadnego. Każdy klient uruchamia ten sam skrypt, a o tym, kto zarządza stanem, decyduje sam kod skryptu. Warunek `Networking.GetInstanceOwner() == LocalPlayer.PlayerObject` uniemożliwia wykonanie kodu na wszystkich klientach. W bieżącym buildzie gry `GetInstanceOwner()` zwraca obiekt, który nie odpowiada rzeczywistemu graczowi, więc porównanie zawsze daje fałsz.

Wyznacz gracza zarządzającego stanem w skrypcie. Na każdym kliencie wybierz gracza o najniższym identyfikatorze sieciowym spośród wyników `Player.GetAllPlayers()`, co zapewnia identyczny wybór na każdym kliencie. Zakończ obsługę, jeśli wybrany gracz nie jest równy `LocalPlayer.PlayerObject`. Przy odbiorze przyjmuj stan wyłącznie od wyznaczonego gracza. Funkcję pomocniczą oraz sposób obsługi dołączania i wychodzenia graczy opisuje artykuł [Komunikacja sieciowa](networking.md#authority-patterns). W propie zastosuj warunek `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`, aby stanem zarządzał gracz, który przywołał propa.

## Zdarzenia UnityEvent [#unityevents]

### Dlaczego wywołania UnityEvent nie docierają do skryptu? [#unityevent-calls-do-not-reach-the-script]

Przycisk wyzwala zdarzenie, ale metoda skryptu się nie wykonuje. Zwykle przyczyną jest jeden z poniższych problemów.

| Przyczyna | Rozwiązanie |
| --- | --- |
| Metoda nie ma atrybutu `[ExternallyVisible]`. | Dodaj atrybut. Bez niego CCK nadal przepina wywołanie podczas budowania, ale skrypt nigdy nie odnajduje metody. |
| Metoda nie ma modyfikatora `public`. | Oznacz metodę jako publiczną. |
| Metoda przyjmuje więcej niż jeden parametr. Trwałe wywołania przekazują zero lub jeden argument. | Użyj metody z jednym argumentem typu `int`, `float`, `string`, `bool` lub `Object` albo bez argumentów. |
| Wywołanie nie zostało przepięte podczas budowania. | Zbuduj ponownie przez CCK i poszukaj celu wywołania we wpisach `[RewireUnityEvents]` w panelu Console. |

Artykuł [Przepinanie zdarzeń Unity](unity-events-rewiring.md) opisuje przepinanie wywołań i znaczenie wpisów w panelu Console.

## Zgłaszanie problemów [#asking-for-help]

Podaj w zgłoszeniu wersje CCK i Unity, zmienione opcje komponentu `CCKWasmProjectDescriptor` oraz dokładną treść wpisu z błędem z panelu Console w Unity (w przypadku problemów podczas budowania) lub z pliku `Player.log` (w przypadku problemów podczas działania, jego lokalizację podaje artykuł [Błędy kompilatora i debugowanie skryptów WASM](errors-and-debugging.md#where-the-log-is)). Dołącz możliwie krótki skrypt odtwarzający problem, najlepiej wraz z porównaniem z jednym z [przykładów](/wasm/examples/).

## Powiązane artykuły [#related]

Artykuł [Uprawnienia i kontrola dostępu](permissions.md) opisuje, do czego skrypt ma dostęp, [Uprawnienia świata](world-permissions.md) omawiają okno z prośbą o uprawnienia i odpowiedzi gracza, [Przechowywanie plików](file-storage.md) wyjaśnia szczególne przypadki obsługi plików, a [Przepinanie zdarzeń Unity](unity-events-rewiring.md) pokazuje, jak trwałe wywołania docierają do skryptu.
