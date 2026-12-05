---
title: Błędy kompilatora i debugowanie
description: Jak znaleźć przyczynę błędów skryptów WASM w ChilloutVR na podstawie kodów walidatora, komunikatów kompilacji w Unity i logu gry.
tags: [wasm, troubleshooting, validator, debugging, ai]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "bd832f3ae8cf"
---

Problemy ze skryptem WASM mogą wyjść na jaw na trzech etapach. Walidator cvr.wiki pokazuje kody kompilatora C# (`CS` i `WASM`) oraz kody ChilloutVR (`CVR`). W panelu Console w Unity zobaczysz błędy zgłaszane podczas kompilowania modułu przez CCK, a w pliku `Player.log` znajdziesz wpisy z działania gry. Najpierw popraw wszystkie błędy z walidatora, a potem szukaj błędów kompilacji w panelu Console. Jeśli skrypt się kompiluje, ale nie działa, zapisz kopię `Player.log`, zanim uruchomisz grę ponownie.

## Skąd biorą się błędy

Zanim skrypt zadziała w grze, przechodzi trzy etapy sprawdzania. Na każdym z nich komunikatów szukasz w innym miejscu.

| Etap | Gdzie szukać | Kody lub znaczniki | Co wykrywa |
| --- | --- | --- | --- |
| 1. Walidator | [Walidator skryptów](validator.mdx), `POST https://cvr.wiki/api/validate` lub narzędzie MCP `validate_script` | `CS####`, `WASM####` (źródło `roslyn`) i `CVR####` (źródło `cvr`) | Błędy C# z rzeczywistej kompilacji z modułem WASM CCK w wersji 0.0.86 i jego generatorem kodu źródłowego oraz naruszenia reguł ChilloutVR. Wykrywa API bez powiązania, wywołania dostępne tylko w światach użyte w rekwizytach lub awatarach, usuwane komponenty oraz brak `partial` lub `[ExternallyVisible]`. |
| 2. Kompilacja CCK w Unity | Panel Console w Unity, a potem okno „Script Compilation Failed” | `error CS`, `error NETSDK`, `error WASM`, `WasmCompilationException` | Te same błędy kompilatora, tym razem we wszystkich skryptach zebranych przez CCK, oraz problemy z pobieraniem i instalacją narzędzi kompilacji. |
| 3. Działanie w grze | `Player.log` w folderze danych gry | `WasmAccessDeniedException`, `TrapException`, `No WasmModuleAsset found` i inne | Wyniki sprawdzania dostępu, przekroczenia budżetu czasu wykonywania, zadziałanie zabezpieczeń, brakujące moduły, uprawnienia świata, awarie sieci i wpisy z twoich wywołań `Debug.Log`. |

Sprawdzaj skrypt w tej kolejności. Jeśli walidator zgłasza błąd, kompilacja w CCK też się nie powiedzie. Skrypt, który się kompiluje, nadal może nic nie robić w grze. Gdy przez pierwsze dwa etapy przejdzie bez błędów, przyczyny szukaj już w logu gry.

## Reguły ChilloutVR (kody CVR)

Walidator zwraca te kody z oznaczeniem `source: "cvr"`. Każdy kod ma stałe znaczenie. W trybie automatycznym obowiązuje pierwszy z podanych poziomów ważności. Gdy wybierzesz typ zawartości (`world`, `prop` lub `avatar`), dla reguł zależnych od tego typu (od `CVR0101` do `CVR0104`) obowiązuje drugi poziom.

| Kod | Poziom ważności | Znaczenie | Jak naprawić |
| --- | --- | --- | --- |
| `CVR0001` | Błąd | Niedopasowane nawiasy `{` `(` `[` albo niedomknięty literał ciągu znaków, ciągu interpolowanego lub znaku bądź niedomknięty komentarz blokowy. | Domknij nawias, literał lub komentarz we wskazanym miejscu. Kolejne błędy często wtedy znikają. |
| `CVR0002` | Błąd | Dyrektywa `using` wskazuje przestrzeń nazw niedostępną w środowisku izolowanym, na przykład `System.IO`, `System.Net` lub `System.Runtime.InteropServices`. | Usuń dyrektywę `using` i kod, który jej potrzebuje. Zamienniki znajdziesz na stronie [Niedostępne API](api/not-exposed.md). |
| `CVR0003` | Błąd | Typ niedostępny w środowisku izolowanym, na przykład `UnityEngine.Application` lub `System.IO.File`. | Użyj zamiennika z powiązaniem, na przykład w skrypcie świata użyj `FileStorage` zamiast `File`. |
| `CVR0004` | Błąd | `[DllImport]`. Moduł nie może ładować bibliotek natywnych. | Usuń ten atrybut. Moduł nie obsługuje wywołań kodu natywnego. |
| `CVR0005` | Ostrzeżenie | Użycie refleksji przez `Activator.CreateInstance`, `Type.GetType`, `.GetMethod(`, `Reflection.Emit` lub `dynamic`. Domyślnie kompilacja ustawia `IlcDisableReflection`. | Użyj `switch` albo tablicy delegatów. Możesz też włączyć `enableReflection` w `CCKWasmProjectDescriptor`, co zwiększy rozmiar modułu. |
| `CVR0006` | Błąd | Klasa dziedziczy po `MonoBehaviour`. | Zmień klasę bazową na `WasmScripting.WasmBehaviour`. |
| `CVR0007` | Ostrzeżenie | Żadna klasa w pliku nie dziedziczy po `WasmBehaviour`, więc CCK przy kompilacji nie znajduje w nim skryptu do uruchomienia. | Jeśli to plik pomocniczy, zostaw go tak, jak jest. W przeciwnym razie ustaw `WasmBehaviour` jako klasę bazową skryptu. |
| `CVR0008` | Ostrzeżenie | Klasie `WasmBehaviour` lub typowi z atrybutem `[WasmSerialized]` brakuje modyfikatora `partial`. | Zadeklaruj klasę jako `public partial class`. W przypadku `WasmBehaviour` kompilator zgłosi też `CS0260`. |
| `CVR0009` | Ostrzeżenie | Zdarzenie Unity, którego WASM nie przekazuje skryptowi, na przykład `OnGUI` lub `OnApplicationQuit`. W `WasmBehaviour` ma pustą implementację. | Przenieś kod do funkcji obsługującej zdarzenie, które WASM przekazuje. Zobacz [Zdarzenia](events.md). |
| `CVR0010` | Informacja | Lista zdarzeń Unity obsługiwanych przez skrypt. | Sprawdź, czy lista zawiera wszystkie zdarzenia, których oczekujesz. Jeśli w nazwie jest literówka, zdarzenie się tu nie pojawi. |
| `CVR0011` | Informacja | Lista zdarzeń gry obsługiwanych przez skrypt. | Tak samo jak przy `CVR0010`. |
| `CVR0012` | Błąd | Wywołanie składowej typu z API CVR, której brakuje w pustych implementacjach CCK. Komunikat podaje dostępne metody i najbliższe dopasowanie. | Użyj jednej z podanych metod. Korzystaj z faktycznie dostępnych metod pomocniczych. |
| `CVR0013` | Ostrzeżenie | Składowa typu Unity, który ma powiązanie, ale mechanizm powiązań gry jej nie udostępnia. Komunikat podaje najbliższe dopasowanie. | Popraw literówkę albo wybierz udostępnioną składową z [zakresu powiązań](api/bindings-surface.mdx). |
| `CVR0014` | Ostrzeżenie | Typ zmiennej lokalnej nie ma powiązania, nie występuje w CCK i nie jest zadeklarowany w tym skrypcie. | Dodaj brakującą dyrektywę `using` lub sprawdź typ, przekazując wszystkie skrypty razem (zobacz `CS0246` poniżej). |
| `CVR0015` | Ostrzeżenie | Ten sam problem dotyczy typu pola. | Tak samo jak przy `CVR0014`. |
| `CVR0016` | Informacja | Prywatne pole bez atrybutu `[WasmSerialized]`. Serializacja pomija jego wartość. | Dodaj `[WasmSerialized]`, jeśli wartość ma się zachować. W pozostałych przypadkach zignoruj komunikat. Zobacz [Serializacja](serialization.md). |
| `CVR0017` | Ostrzeżenie | Typ interfejsu bez własnego mechanizmu powiązań, na przykład `UnityEngine.UI.Button` lub `TMP_InputField`. | Połącz interfejs ze skryptem w panelu Inspector za pomocą trwałych wywołań UnityEvent. Wywołuj metody skryptu z interfejsu, unikaj bezpośrednich wywołań metod interfejsu ze skryptu. |
| `CVR0018` | Informacja | Publiczna metoda niestatyczna typu `void`, która przyjmuje co najwyżej jeden argument i nie jest funkcją obsługi zdarzenia. Jeśli wywołuje ją UnityEvent, wymaga atrybutu `[ExternallyVisible]`. | Dodaj `[ExternallyVisible]` do każdej metody wywoływanej przez przycisk, przełącznik lub `CVRInteractable`. |
| `CVR0019` | Ostrzeżenie | Atrybut `[ExternallyVisible]` na metodzie, która nie jest publiczna. | Nadaj metodzie modyfikator `public`. |
| `CVR0020` | Ostrzeżenie | Atrybut `[ExternallyVisible]` na metodzie z więcej niż jednym argumentem. Trwałe wywołanie przekazuje co najwyżej jeden argument. | Przyjmij jeden argument typu `int`, `float`, `string`, `bool` lub `Object`. |
| `CVR0021` | Ostrzeżenie | Metoda wskazana w `TriggerScriptEvent("Name")` lub `SendCustomEvent("Name")` nie ma atrybutu `[ExternallyVisible]`, więc wywołanie po nazwie jej nie znajdzie. | Dodaj `[ExternallyVisible]`. |
| `CVR0101` | Ostrzeżenie, błąd | API dostępne tylko w światach, użyte w rekwizycie lub awatarze. Ładuje się, ale nic nie robi i zwraca wartości domyślne. | Obejmij wywołanie dyrektywą `#if CVR_SCRIPTING_CONTEXT_WORLD` lub przenieś kod do skryptu świata. |
| `CVR0102` | Ostrzeżenie, błąd | Gra usuwa komponent tego typu z danej zawartości, więc `GetComponent` go nie znajdzie. | Użyj komponentu z listy dozwolonych dla danego typu zawartości. |
| `CVR0103` | Informacja, błąd | API zgłasza wyjątek w tym typie zawartości. W obecnej kompilacji gry w skryptach awatarów dotyczy to każdej składowej, która sprawdza dostęp. | Unikaj tego wywołania w danym typie zawartości. Zobacz [Uprawnienia i kontrola dostępu](permissions.md). |
| `CVR0104` | Informacja, ostrzeżenie | Komponent pozostaje tylko na twoim własnym awatarze. | Uwzględnij w skrypcie, że na kopiach awatara widocznych u innych graczy go zabraknie. |
| `CVR0105` | Informacja, ostrzeżenie | Tylko część przeciążeń składowej ma powiązania dla rekwizytów i awatarów. W obecnej kompilacji gry żadna składowa nie ma takiego podziału, więc ten komunikat nie powinien się pojawić. | Użyj przeciążenia wskazanego w dokumentacji typu lub przenieś wywołanie do skryptu świata. |

Pole `success` w odpowiedzi przyjmuje wartość fałszywą, gdy choć jeden komunikat diagnostyczny z dowolnego źródła ma poziom błędu. Reguły CVR są sprawdzane po jednym pliku, więc typ zadeklarowany w innym skrypcie wywoła `CVR0014` lub `CVR0015`, chyba że przekażesz wszystkie pliki razem w `files`.

## Błędy kompilatora C#

Komunikaty diagnostyczne ze źródła `roslyn` pochodzą z kompilacji skryptu z modułem WASM CCK. Te same błędy zobaczysz w Unity podczas kompilacji w CCK. Poniżej znajdziesz najczęstsze błędy, ich rzeczywiste komunikaty z walidatora oraz przyczyny w ChilloutVR.

| Kod | Komunikat (skrócony) | Przyczyna w ChilloutVR | Jak naprawić |
| --- | --- | --- | --- |
| `CS0260` | Missing partial modifier on declaration of type 'Hello'; another partial declaration of this type exists | Generator kodu źródłowego CCK dodaje drugą deklarację `partial` do każdej klasy `WasmBehaviour` na potrzeby serializacji i przekazywania zdarzeń. | Zapisz deklarację jako `public partial class Hello : WasmBehaviour`. |
| `CS1061` | 'Transform' does not contain a definition for 'positon' | Literówka albo składowa niedostępna w bibliotekach warstwy pośredniej. Pojawia się razem z `CVR0013` i podpowiedzią. | Użyj sugerowanej składowej lub sprawdź [zakres powiązań](api/bindings-surface.mdx). |
| `CS0117` | 'Networking' does not contain a definition for 'SendMesage' | Typ z API CVR nie ma takiej składowej statycznej. Pojawia się razem z `CVR0012`, który podaje dostępne metody. | Wybierz metodę z listy. |
| `CS0246` | The type or namespace name 'DoorController' could not be found | Brakuje dyrektywy `using` albo typ zadeklarowano w innym skrypcie, którego kompilacja nie objęła. | Dodaj dyrektywę `using`. W walidatorze przekaż wszystkie skrypty w `files`. W Unity sprawdź, czy drugi skrypt jest przypisany do `WasmBehaviour` w hierarchii albo znajduje się na liście `includedScripts` w `CCKWasmProjectDescriptor`. Klasy pomocnicze, które nie są komponentami skryptu, muszą znaleźć się na tej liście. |
| `CS0103` | The name 'Application' does not exist in the current context | Niezadeklarowana zmienna albo typ Unity niedostępny w warstwie pośredniej. Kompilacja w samym edytorze Unity akceptuje taki typ, ale kompilacja WASM go odrzuca. Przy typach niedostępnych w środowisku izolowanym pojawia się też `CVR0003`. | Zadeklaruj zmienną lub użyj typu z powiązaniem. |
| `CS0029` | Cannot implicitly convert type 'string' to 'int' | Niezgodność typów, często po przyjęciu błędnego założenia o typie zwracanym przez metodę CVR. | Sprawdź sygnaturę w [funkcjach hosta CVR](api/cvr-bindings.md) i użyj jawnej konwersji. |
| `CS0115` | 'Hello.Update()': no suitable method found to override | Funkcje obsługi zdarzeń Unity w `WasmBehaviour` są wyszukiwane po nazwie. Nie wymagają przesłaniania metod klasy bazowej. | Usuń `override` i zapisz `void Update()`. |
| `CS7036` | There is no argument given that corresponds to the required parameter 'id' of 'MonoBehaviour.MonoBehaviour(long)' | Klasa dziedziczy po `MonoBehaviour`, którego odpowiednik w warstwie pośredniej nie ma konstruktora bez parametrów. Pojawia się razem z `CVR0006`. Ten błąd występuje również wtedy, gdy jedyny konstruktor typu z atrybutem `[WasmSerialized]` wymaga parametrów, ponieważ wygenerowany kod wywołuje `new T()`. | Ustaw `WasmBehaviour` jako klasę bazową lub dodaj do serializowanego typu publiczny konstruktor bez parametrów. |
| `CS0122` | 'Data.Data()' is inaccessible due to its protection level | Prywatny konstruktor bez parametrów w typie z atrybutem `[WasmSerialized]`. Pojawia się razem z `WASM0001`. | Zmień dostęp konstruktora na publiczny. |
| `WASM0001` | Class 'Hello' must have an accessible parameterless constructor | Generator kodu źródłowego CCK zgłasza ten błąd, gdy klasa `WasmBehaviour` lub typ z atrybutem `[WasmSerialized]` nie ma dostępnego konstruktora bez parametrów. Gra tworzy komponenty skryptu przez `new T()`. | Usuń konstruktor lub zmień jego dostęp na publiczny. Kod inicjalizacji umieść w `Awake` lub `Start`. |

Ostrzeżenia takie jak `CS0169` (nieużywane pole) nie przerywają kompilacji. `WASM0001` to jedyny kod diagnostyczny generatora w module WASM CCK w wersji 0.0.86.

## Błędy kompilacji w Unity [#build-errors-in-unity]

Gdy kompilujesz lub przesyłasz zawartość, CCK zbiera skrypty, w razie potrzeby instaluje narzędzia kompilacji i uruchamia `dotnet publish`. Strona [Proces kompilacji](build-pipeline.md) opisuje kolejne kroki i generowany projekt. Tutaj znajdziesz komunikaty, które pojawiają się w razie problemów.

Pasek postępu pokazuje nazwę bieżącego kroku. „Installing .NET SDK”, „Installing WASI SDK” i „Installing CCK Wasm Module” oznaczają jednorazowe pobieranie do folderu `ChilloutVR/CVRBuildTools/` w lokalnym folderze danych aplikacji. „Compiling Wasm” z komunikatem „Compiling Scripts” oznacza właściwą kompilację, a „Importing Compiled Wasm Module” pojawia się po jej zakończeniu.

`WasmBuildUtility` w `Assembly-CSharp-Editor.dll` czyta po jednym wierszu ze standardowego wyjścia i standardowego wyjścia błędów kompilatora. Wiersz zawierający `: warning ` zapisuje jako ostrzeżenie w panelu Console. Wiersz z `: error ` zapisuje jako błąd niezależnie od kodu, więc dotyczy to zarówno `error CS` i `error NETSDK`, jak i `error WASM0001` z generatora kodu źródłowego. Kompilacja kończy się niepowodzeniem, gdy pojawi się wiersz z błędem lub gdy `dotnet publish` zakończy się kodem innym niż 0. CCK zgłasza wtedy `WasmCompilationException` z kodem zakończenia i wszystkimi wierszami wyjścia poza ostrzeżeniami, a potem wyświetla okno „Script Compilation Failed” z komunikatem „Check logs for more info.” Przyczynę znajdziesz w czerwonych wierszach konsoli i w treści wyjątku.

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code <code>.
<every output line that is not a warning>
```

Odszukaj kod w tabelach powyżej albo wklej skrypt do walidatora, który pokaże ten sam błąd z numerem wiersza i kolumny.

Wiersze wyjścia bez ostrzeżeń i błędów pojawią się w panelu Console po włączeniu opcji „Verbose Wasm Build” na karcie Settings panelu CCK. Gdy kompilacja się nie powiedzie, te wiersze znajdziesz też w treści wyjątku. Jeśli kompilator zakończy pracę pomyślnie, lecz brakuje pliku `Assets/WasmModule.wasm` albo import pliku się nie powiedzie, CCK przerywa kompilację i zgłasza `FileNotFoundException` z nazwą pliku.

Przed wersją CCK 4.0.3-Preview.2-WASM CCK rozpoznawał jako błędy tylko wiersze z `error CS` i `error NETSDK` oraz ignorował kod zakończenia. Po błędzie `WASM0001` kompilacja trwała dalej i korzystała z tego, co już było w `Assets/WasmModule.wasm`. Zawartość skompilowana starszym CCK może więc zawierać nieaktualny moduł albo trafić do gry bez modułu. Jeśli zmiana skryptu nie daje efektu w grze lub w logu pojawia się `No WasmModuleAsset found`, skompiluj zawartość ponownie za pomocą aktualnego CCK.

Problemy z pobieraniem dają komunikat `Failed to install .NET SDK 10.0.100-preview.5.25277.114`, `Failed to install WASI SDK 25.0` lub `Failed to install latest CCK Wasm Module`. Potem pojawia się wyjątek (zwykle błąd sieci podczas pobierania) i to samo okno dialogowe. Sprawdź, czy edytor może połączyć się z `dot.net`, `github.com` i `files.chilloutvr.net`, po czym ponów kompilację. CCK sprawdza kody zakończenia skryptu instalacyjnego .NET oraz polecenia `tar`, które rozpakowuje WASI SDK. W razie niepowodzenia zgłasza wyjątek zawierający polecenie, jego kod zakończenia i wyjście. Jeśli po nieudanej instalacji został uszkodzony folder `local-dotnet` w `CVRBuildTools`, usuń go i ponownie uruchom kompilację. Tak samo postąp z folderami `wasi-sdk` i `CCKWasmModule`, jeśli to one są uszkodzone. CCK instaluje narzędzia kompilacji tylko w edytorze na Windowsie i Linuksie. Jeśli pierwsza kompilacja się zawiesza lub widzisz `NETSDK1005`, zajrzyj do [sekcji o kompilacji na stronie Rozwiązywanie problemów](troubleshooting.md#build-time).

Podczas kompilacji CCK zapisuje po jednym wierszu z `[RewireUnityEvents]` na każde trwałe wywołanie UnityEvent skierowane do skryptu, na przykład `Door.Open() -> TriggerScriptEvent`. Jeśli przycisk nic nie robi, odszukaj w logu metodę, którą ma wywołać. Wiersz zakończony na `-> no-op (disabled)` lub ostrzeżenie `Unhandled argument mode` wyjaśni przyczynę. Sam mechanizm opisuje strona [Przepinanie zdarzeń Unity](unity-events-rewiring.md).

W trybie testowym CCK moduł działa w edytorze, a wpisy z `Debug.Log` trafiają do panelu Console w Unity. Możesz w ten sposób szybko sprawdzić zmiany, ale potwierdź działanie w grze. Własność obiektów i sprawdzanie dostępu działają tam inaczej, zwłaszcza w przypadku skryptów awatarów. Szczegóły znajdziesz na stronie [Uprawnienia i kontrola dostępu](permissions.md).

## Debugowanie w grze

Gdy zawartość jest już w grze, wszystkie komunikaty hosta i twojego skryptu trafiają do logu gry zapisywanego przez Unity. Strona [Logi gry](/logs/) opisuje go ogólnie. Tutaj znajdziesz wpisy związane ze skryptami WASM.

### Gdzie znaleźć log [#where-the-log-is]

Obecna kompilacja gry zapisuje `Player.log` w folderze trwałych danych Unity. W przypadku ChilloutVR to folder `ChilloutVR\ChilloutVR` w `AppData\LocalLow`. W komunikatach o błędach sama gra podaje ścieżkę `AppData\LocalLow\ChilloutVR\ChilloutVR\player.log`.

| System | Folder |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux z Protonem | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` w bibliotece Steam, w której masz zainstalowaną grę |

Przy każdym uruchomieniu gry Unity tworzy nowy `Player.log`, a poprzedni zapisuje jako `Player-prev.log`. Zapisz kopię logu, zanim ponownie uruchomisz grę. Jeśli masz już za sobą jedno ponowne uruchomienie gry, sesję z problemem znajdziesz w `Player-prev.log`. Kolejne uruchomienie nadpisze ten log.

### Jak otworzyć folder z logami

W menu głównym otwórz Settings, wybierz kategorię Support i naciśnij „Open Logs Folder”. W systemie Windows otworzy się Eksplorator z zaznaczonym plikiem `Player.log`. Pod Protonem przycisk uruchamia Eksplorator Wine i może nie otworzyć menedżera plików twojego środowiska graficznego. Łatwiej wtedy przejść bezpośrednio do folderu podanego wyżej.

### Jak wygląda log

Wpisy generowane przez samą grę zawierają datę, godzinę i nazwę metody, która je zapisała, na przykład `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` Wpisy z klasy `Debug` w Unity nie mają daty ani godziny. Często tuż pod nimi znajdziesz kilka wierszy śladu stosu.

`Debug.Log`, `Debug.LogWarning` i `Debug.LogError` mają powiązania w każdym typie zawartości i przekazują tekst bez zmian do metod Unity `Debug.Log`, `LogWarning` i `LogError`. Sam wpis nie zdradza, który skrypt go zapisał, więc zaczynaj każdy komunikat od znacznika, który łatwo wyszukać, na przykład `[Door]`. Poza informacją, że skrypt dotarł do danego miejsca, zapisuj też wartości, od których zależy jego działanie, takie jak kontekst właściciela, identyfikatory graczy lub wynik `WorldPermissions.CurrentPermissions`.

Gdy powiązanie zgłosi wyjątek, host zapisuje `<import> threw <ExceptionType>, dispatching to the wasm module to handle.` wraz z pełną treścią wyjątku. Następnie przekazuje wyjątek do skryptu, gdzie możesz go przechwycić. Nazwa importu (na przykład `FileStorage_fn_FileExists_1`) wskazuje, które API zawiodło. Jeśli skrypt nie przechwyci wyjątku, komunikat zazwyczaj pojawi się od razu drugi raz, poprzedzony adresem szesnastkowym.

### Jakich wpisów szukać w logu [#log-lines-to-search-for]

| Szukaj wpisu | Znaczenie | Co zrobić |
| --- | --- | --- |
| `Scene loaded, setting up Wasm scripting for all objects.` | Trwa inicjalizacja modułu świata. | Jeśli w świecie ze skryptami brakuje tego wpisu, świat nie ma `WasmVMAnchor`. Skompiluj świat ponownie. |
| `Registering wasm for` | Trwa inicjalizacja rekwizytu lub awatara z modułem. | Jeśli brakuje wpisu, rekwizyt lub awatar przesłano bez modułu. |
| `No WasmModuleAsset found on` | Zawartość ma `WasmVMAnchor`, ale nie ma modułu. Żaden jej skrypt się nie uruchomi. | Skompiluj zawartość ponownie za pomocą aktualnego CCK i popraw wszystkie zgłoszone błędy (zobacz wyżej). |
| `World processing was done late, WASM will not be available for this world.` | Host pominął inicjalizację WASM w całym świecie. | Dołącz ponownie do świata. Problem powstał poza skryptem. |
| `requires Self scope, the target object is ExternalContent` | `WasmAccessDeniedException` oznacza, że skrypt próbował zmodyfikować obiekt spoza hierarchii głównego obiektu własnej zawartości. | Modyfikuj wyłącznie obiekty w hierarchii głównego obiektu własnej zawartości. Zobacz [Uprawnienia i kontrola dostępu](permissions.md). |
| `requires Self owner context, this script runs as Other` | Wywołanie działa tylko na kliencie właściciela, na przykład gracza, który przywołał rekwizyt. | Najpierw sprawdź `WasmUtils.GetOwnerContext()` albo wyślij właścicielowi wiadomość sieciową. |
| `this script runs as None` | Skrypt awatara trafił na sprawdzanie dostępu. W obecnej kompilacji gry wszystkie takie sprawdzenia w skryptach awatarów odmawiają dostępu. | Ogranicz skrypt awatara do wywołań bez sprawdzania dostępu lub przenieś kod do rekwizytu albo świata. |
| `File Storage API is currently not permitted.` | Skrypt świata wywołał `FileStorage`, zanim gracz udzielił uprawnienia. | Poproś o uprawnienie przez `WorldPermissions.Request` i poczekaj na `OnWorldPermissionsChanged`. Zobacz [Uprawnienia świata](world-permissions.md). |
| `only https protocol is allowed in http api` | Żądanie uprawnień świata zawierało adres bez HTTPS. | Używaj wyłącznie adresów `https://`. |
| `WasmVM threw a trap exception:` | Pułapka WASM podczas tworzenia lub ładowania komponentu skryptu. Gra oznacza maszynę wirtualną jako uszkodzoną i przestaje przekazywać jej zdarzenia. | Przeczytaj komunikat. Ogranicz ilość pracy wykonywanej w `Awake`, `Start` i inicjalizatorach pól oraz przechwytuj tam wyjątki. |
| `TrapException` | Pułapka WASM podczas obsługi zdarzenia. Wywołanie przekroczyło [budżet czasu wykonywania](limits.md#compute-budget) albo moduł WASM napotkał nieobsłużony wyjątek lub wykonał niedozwolony dostęp do pamięci. Maszyna wirtualna działa dalej, więc problem może się powtarzać. | Rozłóż kosztowne operacje na kilka klatek i przechwytuj spodziewane wyjątki. |
| `WasmInvalidHandleException` z `is stale` | Skrypt użył obiektu, który został zniszczony. | Wywołaj `obj.IsDestroyed()`, zanim użyjesz zapisanej referencji. |
| `InvalidOperationException` z `capped at 1000`, `must be a finite number`, `Uninitialized texture creation is not allowed`, `Texture dimensions are out of range` lub `Global shader properties must use an id` | Zabezpieczenie odrzuciło argumenty. | Dostosuj argumenty do [ograniczeń narzucanych przez zabezpieczenia](limits.md#guards). |
| `NotImplementedException` | Powiązanie istnieje, ale w tej kompilacji brakuje jego implementacji. | Użyj innego rozwiązania. Zobacz [Funkcje hosta CVR](api/cvr-bindings.md). |
| `Purposely crashing the WasmVM.` | Skrypt wywołał `WasmUtils.CrashVM()`. | Jeśli wywołanie było celowe, to normalne. |
| `No WasmBehaviour Exists With Id:` | Zawartość odwołuje się do komponentu skryptu, którego nie ma w module. Zwykle moduł jest starszy niż scena. | Skompiluj zawartość ponownie, żeby moduł do niej pasował. |
| `Destroying the wrapper.` | Nie udało się utworzyć instancji obiektu ze skryptami i host ją usunął. | Przeczytaj wyjątek w następnym wpisie. |
| `Failed to stub unresolved import` | Moduł importuje funkcję, której host nie mógł zastąpić pustą implementacją. | Skompiluj zawartość ponownie za pomocą aktualnego CCK. |
| `Failed to load cached Wasm module` lub `Failed to cache Wasm module for asset` | Problem dotyczy tylko pamięci podręcznej. Gra kompiluje moduł z pakietu zawartości. | Jeśli to jedyny objaw, możesz go zignorować. |
| `[Outbound] Dropped` | Wysyłanie partii wiadomości sieciowych zgłosiło wyjątek i wiadomości przepadły. | Wysyłaj mniej wiadomości. Zobacz [Komunikacja sieciowa](networking.md). |

Niektóre problemy nie zostawiają śladu w logu. Wywołanie dostępne tylko w światach nic nie robi w rekwizycie ani w awatarze. Gra odrzuca wiadomość sieciową większą niż 8113 bajtów albo niemieszczącą się w kolejce o limicie 256 KB i nie zapisuje wtedy żadnego wpisu. UnityEvent pomija metodę bez `[ExternallyVisible]`. W takich przypadkach pozostaje ci walidator i własne wpisy `Debug.Log` ze znacznikami.

## Dla asystentów AI

Jeśli jako asystent AI piszesz dla kogoś skrypt do ChilloutVR, za każdym razem wykonaj poniższe kroki.

1. Ustal, czy skrypt ma działać w świecie, rekwizycie czy awatarze. Od typu zawartości zależy, które API zadziałają.
2. Pisz skrypt wyłącznie z użyciem udokumentowanych powiązań. Każdą składową CVR i Unity sprawdź w [przeglądarce powiązań](api/bindings-surface.mdx), w dokumentacji [funkcji hosta CVR](api/cvr-bindings.md) lub w walidatorze. Korzystaj wyłącznie z istniejących API, przeciążeń i metod pomocniczych.
3. Jeśli masz dostęp do cvr.wiki, sprawdź skrypt narzędziem `validate_script` na serwerze MCP pod adresem `https://cvr.wiki/api/mcp` albo wyślij żądanie `POST https://cvr.wiki/api/validate` z nagłówkiem `User-Agent` zawierającym nazwę twojego klienta. Ustaw `target` na ustalony typ zawartości. Skrypty, które się do siebie odwołują, wyślij razem w `files`. Popraw wszystkie błędy i ponawiaj sprawdzanie, aż `success` przyjmie wartość prawdziwą. Jeśli `compiler` ma wartość `unavailable`, poinformuj, że nie udało się sprawdzić kompilacji C#.
4. Jeśli nie masz dostępu do cvr.wiki, zakończ próby połączenia. Wiele środowisk izolowanych dla AI dopuszcza tylko określone witryny, więc żądanie może zostać odrzucone jeszcze w twoim środowisku. Przekaż skrypt użytkownikowi i poproś, by wkleił go do [walidatora skryptów](validator.mdx) i przesłał ci zgłoszone błędy. W claude.ai użytkownik może też dodać `cvr.wiki` do dozwolonych domen w ustawieniach lub dodać `https://cvr.wiki/api/mcp` jako własny konektor.
5. Przeczytaj też ostrzeżenia. Kody `CVR0101`, `CVR0102` i `CVR0103` oznaczają, że skrypt się kompiluje, ale w którymś typie zawartości nic nie robi lub kończy się błędem. Kody `CVR0018` i `CVR0021` wskazują na brak `[ExternallyVisible]`.
6. Na podstawie `summary` powiedz użytkownikowi, w których typach zawartości skrypt działa i czego wymaga w panelu Inspector (powiązania wywołań UnityEvent, `includedScripts`, uprawnienia świata).

Gdy użytkownik zgłosi, że skrypt się kompiluje, ale nie działa w grze, poproś o log, zanim spróbujesz ustalić przyczynę.

1. Zapytaj o typ zawartości (świat, rekwizyt czy awatar), czy użytkownik jest jej właścicielem (przywołał rekwizyt lub przesłał świat), jakiego działania oczekiwał i co faktycznie się stało.
2. Wyślij instrukcję zebrania logu, korzystając z wiadomości poniżej.
3. W logu wyszukaj wpisy z [tabeli powyżej](#log-lines-to-search-for), znaczniki twoich komunikatów `Debug.Log` oraz nazwy swoich klas i metod.
4. Jeśli log niczego nie wyjaśnia, dodaj wpisy `Debug.Log` ze znacznikami przed fragmentem kodu, który zawodzi, i po nim. Sprawdź skrypt ponownie w walidatorze i poproś o nowy log.

```text
Could you send me the game log so I can see what the script is doing?

1. In ChilloutVR, open the main menu, go to Settings, choose Support, and press "Open Logs Folder".
   On Linux with Proton, open this folder in your Steam library instead:
   steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/
   (On Windows it is %USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\)
2. Send me Player.log. If you restarted the game after the problem happened, send Player-prev.log instead.
   Please do this before restarting the game again, because each launch replaces the old log.

Also tell me:
- Is the script on a world, a prop or an avatar, and did you upload or spawn it yourself?
- What did you expect to happen, and what happened instead?
```

Walidator nie widzi sceny, ustawień wywołań w panelu Inspector ani innych graczy. Pomyślna kompilacja pozwala potwierdzić tylko to, że skrypt się kompiluje. Polecaj wyłącznie API znalezione w przeglądarce powiązań lub w walidatorze. Gdy odpowiadasz użytkownikowi, cytuj tylko wiersze logu związane z problemem.

## Zobacz też

Na stronie [Walidator skryptów](validator.mdx) znajdziesz edytor i dokumentację jego API. [Rozwiązywanie problemów](troubleshooting.md) grupuje typowe usterki według objawów, a [Proces kompilacji](build-pipeline.md) opisuje przebieg kompilacji. Działanie gry opisane w tych wpisach wyjaśniają strony [Limity](limits.md), [Uprawnienia i kontrola dostępu](permissions.md), [Cykl życia skryptu](runtime-lifecycle.md) i [Komunikacja sieciowa](networking.md). Na stronie [Pisanie skryptów z pomocą AI](ai-assisted-authoring.md) znajdziesz instrukcje dla narzędzi AI.
