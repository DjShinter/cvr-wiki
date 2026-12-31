---
title: Błędy kompilatora i debugowanie
description: Diagnozowanie błędów skryptów WASM w ChilloutVR na podstawie kodów walidatora, komunikatów z budowania w Unity i wpisów w logu gry.
tags: [wasm, troubleshooting, validator, debugging, ai]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a4d470851bbd"
---

Problemy ze skryptem WASM mogą wystąpić na trzech etapach. Walidator cvr.wiki podaje kody kompilatora C# (`CS` i `WASM`) oraz kody ChilloutVR (`CVR`). Panel Console w Unity pokazuje, co poszło nie tak podczas budowania modułu przez CCK, a plik `Player.log` rejestruje działanie skryptu w grze. Najpierw usuń wszystkie błędy zgłoszone przez walidator, a następnie sprawdź błędy budowania w panelu Console. Jeśli skrypt się kompiluje, ale nie działa, skopiuj plik `Player.log` przed ponownym uruchomieniem gry.

## Etapy diagnozowania błędów [#where-errors-come-from]

Skrypt przechodzi trzy etapy kontroli, zanim zacznie działać w grze. Na każdym z nich komunikaty o problemach pojawiają się w innym miejscu.

| Etap | Miejsce wyświetlania | Kody lub znaczniki | Wykrywane problemy |
| --- | --- | --- | --- |
| 1. Walidator | [Walidator skryptów](validator.mdx), `POST https://cvr.wiki/api/validate` lub narzędzie MCP `validate_script` | `CS####`, `WASM####` (źródło `roslyn`) oraz `CVR####` (źródło `cvr`) | Błędy z rzeczywistej kompilacji C# z użyciem modułu WASM CCK 0.0.86 i jego generatora kodu źródłowego oraz naruszenia reguł ChilloutVR. Obejmują one API bez powiązania, wywołania dostępne tylko w światach użyte w propach lub avatarach, usuwane komponenty oraz brak `partial` lub `[ExternallyVisible]`. |
| 2. Budowanie w Unity za pomocą CCK | Panel Console w Unity, następnie okno „Script Compilation Failed” | `error CS`, `error NETSDK`, `error WASM`, `WasmCompilationException` | Te same błędy kompilatora, sprawdzane we wszystkich skryptach zebranych podczas budowania, a także problemy z pobieraniem i instalacją narzędzi kompilacji. |
| 3. Działanie w grze | `Player.log` w folderze danych gry | `WasmAccessDeniedException`, `TrapException`, `No WasmModuleAsset found` i inne | Wywołania odrzucone przez grę, przekroczenia budżetu czasu obliczeń, zadziałanie zabezpieczeń, brakujące moduły, uprawnienia świata, problemy z komunikacją sieciową oraz komunikaty skryptu z wywołań `Debug.Log`. |

Sprawdzaj skrypt w tej kolejności. Błąd `CS` lub `WASM` zgłoszony przez walidator przerwie również budowanie w CCK, ponieważ oba korzystają z tej samej kompilacji (wyjątkiem jest pominięcie skryptu, z którego korzystają pozostałe, zob. `CS0246` poniżej). Kontrole `CVR` są bardziej rygorystyczne niż kontrole podczas budowania. Wywołanie funkcji dostępnej tylko w światach przechodzi budowanie w skrypcie propa, ale nic nie robi, a użycie `System.IO.Path` zgłasza `CVR0003`, choć budowanie się udaje. Skrypt po pomyślnym zbudowaniu nadal może nie dawać żadnego efektu podczas działania. Jeśli na dwóch pierwszych etapach nie ma błędów, pozostaje sprawdzenie logu gry.

## Reguły ChilloutVR (kody CVR) [#chilloutvr-checks-cvr-ids]

Walidator oznacza te kody jako `source: "cvr"`, a każdy z nich ma stałe znaczenie. W trybie automatycznym obowiązuje pierwszy podany poziom ważności. Po wybraniu typu zawartości (`world`, `prop` lub `avatar`) poziom ważności kontroli zależnych od typu zawartości (od `CVR0101` do `CVR0104`) wzrasta do drugiego podanego w tabeli.

| Kod | Poziom ważności | Znaczenie | Rozwiązanie |
| --- | --- | --- | --- |
| `CVR0001` | Błąd | Brak pary dla nawiasu `{`, `(`, `[` lub brak zakończenia ciągu znaków, interpolowanego ciągu znaków, literału znaku lub komentarza blokowego. | Uzupełnij brakujący znak zamykający w miejscu wskazanym w komunikacie. Często usuwa to również kolejne błędy. |
| `CVR0002` | Błąd | Dyrektywa `using` odwołuje się do przestrzeni nazw niedostępnej w środowisku izolowanym, na przykład `System.IO`, `System.Net` lub `System.Runtime.InteropServices`. | Usuń dyrektywę `using` i kod, który jej wymaga. Dostępne zamienniki opisuje strona [Niedostępne API](api/not-exposed.md). |
| `CVR0003` | Błąd | Typ niedostępny w środowisku izolowanym, na przykład `UnityEngine.Application` lub `System.IO.File`. | Użyj odpowiednika z powiązaniem, na przykład `FileStorage` w świecie zamiast `File`. |
| `CVR0004` | Błąd | Atrybut `[DllImport]`. Moduł nie może ładować bibliotek natywnych. | Usuń atrybut. Moduł nie obsługuje współpracy z kodem natywnym. |
| `CVR0005` | Ostrzeżenie | Refleksja z użyciem `Activator.CreateInstance`, `Type.GetType`, `.GetMethod(`, `Reflection.Emit` lub `dynamic`. Domyślnie podczas budowania CCK ustawia `IlcDisableReflection`. | Użyj `switch` lub tablicy delegatów albo włącz `enableReflection` w `CCKWasmProjectDescriptor`, co zwiększy rozmiar modułu. |
| `CVR0006` | Błąd | Klasa dziedziczy po `MonoBehaviour`. | Ustaw `WasmScripting.WasmBehaviour` jako klasę bazową. |
| `CVR0007` | Ostrzeżenie | Żadna klasa w pliku nie dziedziczy po `WasmBehaviour`, więc podczas budowania CCK nie znajduje skryptu do uruchomienia. | W przypadku pliku pomocniczego zmiany są zbędne. W przeciwnym razie ustaw `WasmBehaviour` jako klasę bazową skryptu. |
| `CVR0008` | Ostrzeżenie | Klasa `WasmBehaviour` lub typ oznaczony atrybutem `[WasmSerialized]` nie ma modyfikatora `partial`. | Użyj deklaracji `public partial class`. W przypadku klasy `WasmBehaviour` kompilacja kończy się także błędem `CS0260`. |
| `CVR0009` | Ostrzeżenie | Zdarzenie Unity, którego WASM nigdy nie przekazuje, na przykład `OnGUI` lub `OnApplicationQuit`. W `WasmBehaviour` ma pustą implementację. | Przenieś kod do funkcji obsługi zdarzenia, które WASM przekazuje. Zob. [Zdarzenia](events.md). |
| `CVR0010` | Informacja | Wykaz zdarzeń Unity, dla których skrypt definiuje funkcje obsługi. | Komunikat nie wymaga poprawek. Sprawdź, czy wykaz zawiera wszystkie oczekiwane zdarzenia. Jeśli w nazwie zdarzenia jest literówka, nie pojawi się ono na liście. |
| `CVR0011` | Informacja | Wykaz zdarzeń gry, dla których skrypt definiuje funkcje obsługi. | Tak samo jak w przypadku `CVR0010`. |
| `CVR0012` | Błąd | Wywołanie składowej typu z API CVR, której brakuje w deklaracjach API CCK. Komunikat wskazuje istniejące metody i najbliższe dopasowanie. | Wybierz jedną z wymienionych metod. Używaj wyłącznie istniejących metod pomocniczych. |
| `CVR0013` | Ostrzeżenie | Składowa typu Unity dostępnego dla skryptów, której gra nie udostępnia. Komunikat wskazuje najbliższe dopasowanie. | Popraw literówkę lub wybierz składową z powiązaniem z [wykazu powiązań](api/bindings-surface.mdx). |
| `CVR0014` | Ostrzeżenie | Typ zmiennej lokalnej nie ma powiązania i nie występuje ani w CCK, ani w deklaracjach skryptu. | Dodaj brakującą dyrektywę `using` lub sprawdź typ, przekazując wszystkie skrypty razem (zob. `CS0246` poniżej). |
| `CVR0015` | Ostrzeżenie | Ten sam problem, tym razem w przypadku pola. | Tak samo jak w przypadku `CVR0014`. |
| `CVR0016` | Informacja | Prywatne pole bez atrybutu `[SerializeField]` lub `[WasmSerialized]` nie otrzymuje wartości z edytora. W grze ma początkowo wartość z inicjalizatora. | Jeśli wartość ma być ustawiana w panelu Inspector, dodaj `[SerializeField]`. Stan przechowywany podczas działania nie wymaga zmian. Zob. [Serializacja](serialization.md). |
| `CVR0017` | Ostrzeżenie | Skrypt odwołuje się do `UnityEngine.UI.Button`. Moduł WASM CCK nie zawiera typu `Button`, więc pole lub zmienna typu `Button` powoduje również błąd budowania CCK o kodzie `CS0246`. | W panelu Inspector przypisz do zdarzenia On Click przycisku metodę z atrybutem `[ExternallyVisible]`. Aby zmieniać `interactable` ze skryptu, zadeklaruj pole typu `Selectable` i przeciągnij na nie przycisk. |
| `CVR0018` | Informacja | Publiczna, niestatyczna metoda typu `void` z najwyżej jednym argumentem, która nie jest funkcją obsługi zdarzenia. Jeśli wywołuje ją UnityEvent, wymaga atrybutu `[ExternallyVisible]`. | Dodaj `[ExternallyVisible]` do każdej metody wywoływanej przez przycisk, przełącznik lub `CVRInteractable`. |
| `CVR0019` | Ostrzeżenie | Atrybut `[ExternallyVisible]` zastosowany do metody, która nie jest publiczna. | Ustaw modyfikator `public`. |
| `CVR0020` | Ostrzeżenie | Atrybut `[ExternallyVisible]` zastosowany do metody z więcej niż jednym argumentem. Trwałe wywołania przekazują najwyżej jeden argument. | Przyjmuj jeden argument typu `int`, `float`, `string`, `bool` lub `Object`. |
| `CVR0021` | Ostrzeżenie | Metoda wskazana w `TriggerScriptEvent("Name")` lub `SendCustomEvent("Name")` nie ma atrybutu `[ExternallyVisible]`, więc nie można jej wywołać według nazwy. | Dodaj `[ExternallyVisible]`. |
| `CVR0101` | Ostrzeżenie, błąd | API dostępne tylko w światach, użyte w propie lub avatarze. Moduł wczytuje się bez błędu, ale wywołanie nic nie robi i zwraca wartości domyślne. | Umieść wywołanie w bloku `#if CVR_SCRIPTING_CONTEXT_WORLD` lub przenieś kod do świata. |
| `CVR0102` | Ostrzeżenie, błąd | Typ komponentu usuwany z danego typu zawartości, więc `GetComponent` nigdy nie znajduje takiego komponentu. | Użyj komponentu z listy dozwolonych dla danego typu zawartości. |
| `CVR0103` | Informacja, błąd | API zgłaszające wyjątek w danym typie zawartości. W bieżącym buildzie gry dotyczy to każdej składowej z kontrolą dostępu w skrypcie avatara. | Unikaj wywołania w tym typie zawartości. Zob. [Uprawnienia i kontrola dostępu](permissions.md). |
| `CVR0104` | Informacja, ostrzeżenie | API działa częściowo w danym typie zawartości. Komponent pozostaje tylko na avatarze lokalnego gracza albo w propach i avatarach działają tylko niektóre przeciążenia składowej (w propie działa tylko ośmioargumentowy konstruktor `new Texture2D(...)`). | Użyj przeciążenia wskazanego w komunikacie lub uwzględnij brak komponentu w kopiach u innych graczy. |

Pole `success` w odpowiedzi przyjmuje wartość fałszywą, gdy przynajmniej jeden komunikat diagnostyczny z dowolnego źródła ma poziom ważności błędu. Kontrole CVR analizują jeden plik naraz, więc typ zadeklarowany w innym skrypcie powoduje zgłoszenie `CVR0014` lub `CVR0015`, chyba że wszystkie pliki zostaną przesłane razem w `files`.

## Błędy kompilatora C# [#c-compiler-errors]

Komunikaty diagnostyczne `roslyn` pochodzą z kompilacji skryptu z modułem WASM CCK, więc odpowiadają błędom wyświetlanym przez Unity podczas budowania w CCK. Poniższa tabela przedstawia najczęstsze z nich, wraz z rzeczywistymi komunikatami walidatora i przyczynami charakterystycznymi dla ChilloutVR.

| Kod | Komunikat (skrócony) | Przyczyna w ChilloutVR | Rozwiązanie |
| --- | --- | --- | --- |
| `CS0260` | Missing partial modifier on declaration of type 'Hello'; another partial declaration of this type exists | Generator kodu źródłowego CCK dodaje kolejną deklarację `partial` do każdej klasy `WasmBehaviour` na potrzeby serializacji i przekazywania zdarzeń. | Użyj deklaracji `public partial class Hello : WasmBehaviour`. |
| `CS1061` | 'Transform' does not contain a definition for 'positon' | Literówka lub składowa niedostępna w module WASM CCK. Błędowi towarzyszy `CVR0013` z propozycją poprawki. | Użyj wskazanej składowej lub sprawdź [wykaz powiązań](api/bindings-surface.mdx). |
| `CS0117` | 'Networking' does not contain a definition for 'SendMesage' | Składowa statyczna, której brakuje w danym typie z API CVR. Błędowi towarzyszy `CVR0012` z listą istniejących metod. | Wybierz metodę z listy. |
| `CS0246` | The type or namespace name 'DoorController' could not be found | Brak dyrektywy `using` lub typ zadeklarowany w innym skrypcie, którego nie uwzględniono w kompilacji. | Dodaj `using`. W walidatorze prześlij wszystkie skrypty w `files`. W Unity upewnij się, że drugi skrypt znajduje się na komponencie `WasmBehaviour` w hierarchii lub na liście `includedScripts` deskryptora `CCKWasmProjectDescriptor`. Klasy pomocnicze, które nie są komponentami skryptu, muszą znaleźć się na tej liście. |
| `CS0103` | The name 'Application' does not exist in the current context | Niezadeklarowana zmienna lub typ Unity niedostępny w warstwie pośredniej. Kompilator edytora Unity akceptuje taki typ, lecz kompilator WASM go odrzuca. W przypadku typów niedostępnych w środowisku izolowanym pojawia się też `CVR0003`. | Zadeklaruj zmienną lub zastąp typ odpowiednikiem z powiązaniem. |
| `CS0029` | Cannot implicitly convert type 'string' to 'int' | Błąd zgodności typów, często wynikający z błędnego założenia co do typu wartości zwracanej przez metodę CVR. | Sprawdź sygnaturę na stronie [API CVR](api/cvr-bindings.md) i zastosuj jawną konwersję. |
| `CS0115` | 'Hello.Update()': no suitable method found to override | W `WasmBehaviour` gra odnajduje funkcje obsługi zdarzeń Unity według nazwy, bez nadpisywania metod. | Usuń `override` i zapisz `void Update()`. |
| `CS7036` | There is no argument given that corresponds to the required parameter 'id' of 'MonoBehaviour.MonoBehaviour(long)' | Klasa dziedziczy po `MonoBehaviour`, który w warstwie pośredniej nie ma konstruktora bez parametrów. Pojawia się też `CVR0006`. Błąd występuje również wtedy, gdy jedyny konstruktor typu z atrybutem `[WasmSerialized]` wymaga parametrów, ponieważ wygenerowany kod wywołuje `new T()`. | Ustaw `WasmBehaviour` jako klasę bazową lub dodaj publiczny konstruktor bez parametrów do typu podlegającego serializacji. |
| `CS0122` | 'Data.Data()' is inaccessible due to its protection level | Typ z atrybutem `[WasmSerialized]` ma prywatny konstruktor bez parametrów. Pojawia się też `WASM0001`. | Ustaw dostęp publiczny dla konstruktora. |
| `WASM0001` | Class 'Hello' must have an accessible parameterless constructor | Generator kodu źródłowego CCK zgłasza błąd, gdy konstruktor bez parametrów klasy `WasmBehaviour` lub typu z atrybutem `[WasmSerialized]` jest niedostępny. Gra tworzy komponenty skryptu przez `new T()`. | Usuń konstruktor lub ustaw dla niego dostęp publiczny. Przenieś kod inicjalizacji z konstruktora do `Awake` lub `Start`. |

Ostrzeżenia, takie jak `CS0169` o nieużywanym polu, nie przerywają budowania. Moduł WASM CCK 0.0.86 definiuje tylko jeden kod diagnostyczny generatora, `WASM0001`.

## Błędy podczas budowania w Unity [#build-errors-in-unity]

Podczas budowania lub przesyłania zawartości CCK zbiera skrypty, w razie potrzeby instaluje narzędzia kompilacji i uruchamia `dotnet publish`. Strona [Proces budowania](build-pipeline.md) opisuje poszczególne etapy i generowany projekt, a ta sekcja omawia komunikaty pojawiające się w razie problemów.

Pasek postępu wskazuje bieżący etap. Komunikaty „Installing .NET SDK”, „Installing WASI SDK” i „Installing CCK Wasm Module” oznaczają jednorazowe pobieranie do `ChilloutVR/CVRBuildTools/` w folderze lokalnych danych aplikacji. „Compiling Wasm” wraz z „Compiling Scripts” oznacza, że trwa kompilacja, a „Importing Compiled Wasm Module” pojawia się po jej zakończeniu.

CCK odczytuje wiersz po wierszu standardowe wyjście i standardowe wyjście błędów kompilatora. Wiersz zawierający `: warning ` rejestruje jako ostrzeżenie. Wiersz zawierający `: error ` rejestruje jako błąd niezależnie od jego kodu, zarówno w przypadku `error CS` i `error NETSDK`, jak i `error WASM0001` z generatora kodu źródłowego. CCK przerywa budowanie, jeśli wystąpił wiersz z błędem albo `dotnet publish` zwrócił kod zakończenia inny niż 0. Zgłasza wtedy `WasmCompilationException` z kodem zakończenia i wszystkimi wierszami wyjścia poza ostrzeżeniami, po czym wyświetla okno „Script Compilation Failed” z komunikatem „Check logs for more info.” Samo okno nie podaje przyczyny. Wskazują ją czerwone wpisy i treść wyjątku.

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code <code>.
<every output line that is not a warning>
```

Odszukaj kod błędu w powyższych tabelach lub wklej skrypt do walidatora, który wyświetli ten sam błąd wraz z numerami wiersza i kolumny.

Wiersze wyjścia, które nie zawierają ostrzeżeń ani błędów, pojawiają się w panelu Console tylko po włączeniu opcji Verbose Wasm Build na karcie Settings panelu sterowania CCK. Jeśli budowanie się nie powiedzie, CCK dołącza je do treści wyjątku niezależnie od ustawienia. Gdy kompilacja się powiedzie, ale nadal brakuje pliku `Assets/WasmModule.wasm` lub nie uda się go zaimportować, budowanie kończy się wyjątkiem `FileNotFoundException` z nazwą pliku.

Przed wydaniem CCK 4.0.3-Preview.2-WASM CCK traktował jako błędy tylko wiersze zawierające `error CS` lub `error NETSDK` i ignorował kod zakończenia. Błąd `WASM0001` nie przerywał budowania, więc CCK korzystał z istniejącego już pliku `Assets/WasmModule.wasm`. Zawartość zbudowana starszą wersją CCK może zatem trafić do gry z nieaktualnym modułem lub bez niego. Jeśli zmiana skryptu nie daje efektu w grze lub gra rejestruje `No WasmModuleAsset found`, zbuduj zawartość ponownie za pomocą aktualnego CCK.

Problemy z pobieraniem sygnalizuje komunikat `Failed to install .NET SDK 10.0.100-preview.5.25277.114`, `Failed to install WASI SDK 25.0` lub `Failed to install latest CCK Wasm Module`, po którym pojawia się wyjątek (zwykle błąd sieci podczas pobierania) i to samo okno dialogowe. Sprawdź, czy edytor może połączyć się z `dot.net`, `github.com` i `files.chilloutvr.net`, a następnie ponów budowanie. CCK sprawdza kod zakończenia skryptu instalacyjnego .NET i polecenia `tar`, które rozpakowuje WASI SDK. Jeśli któraś operacja się nie powiedzie, CCK zgłasza wyjątek z treścią polecenia, jego kodem zakończenia i wyjściem. Jeśli po instalacji nadal pozostaje uszkodzony folder, usuń folder `local-dotnet` w `CVRBuildTools` i ponów budowanie. Tak samo postąp w przypadku uszkodzenia folderu `wasi-sdk` lub `CCKWasmModule`. CCK instaluje narzędzia kompilacji tylko w edytorach działających pod Windows i Linuksem. Jeśli pierwsze budowanie się zatrzymuje lub występuje `NETSDK1005`, zob. [problemy podczas budowania](troubleshooting.md#build-time).

Podczas budowania CCK rejestruje też po jednym wpisie `[RewireUnityEvents]` dla każdego trwałego wywołania UnityEvent wskazującego skrypt, na przykład `Door.Open() -> TriggerScriptEvent`. Jeśli przycisk nie reaguje, odszukaj wśród tych wpisów docelową metodę. Wpis kończący się tekstem `-> no-op (disabled)` albo ostrzeżenie `Unhandled argument mode` wyjaśnia przyczynę. Samo przepinanie wywołań opisuje strona [Przepinanie zdarzeń Unity](unity-events-rewiring.md).

W trybie testowym CCK moduł działa w edytorze, a komunikaty z `Debug.Log` trafiają do panelu Console w Unity. Wystarcza to do szybkich testów, ale potwierdź działanie również w grze, ponieważ reguły własności i sprawdzania dostępu działają tam inaczej, zwłaszcza w skryptach avatarów (przyczynę wyjaśnia strona [Uprawnienia i kontrola dostępu](permissions.md)). Mechanizm przechowywania plików w edytorze korzysta też z nowszego kodu niż gra ([Przechowywanie plików](file-storage.md#differences-in-the-current-game-build)).

## Debugowanie w grze [#runtime-debugging-in-the-game]

Po wczytaniu zawartości w grze wszystkie komunikaty gry i skryptu trafiają do logu zapisywanego przez Unity. Strona [Logi gry](/logs/) omawia log w całości, a ta sekcja skupia się na wpisach pozostawianych przez skrypty WASM.

### Lokalizacja pliku logu [#where-the-log-is]

Bieżący build gry zapisuje `Player.log` w folderze trwałych danych Unity. W przypadku ChilloutVR jest to folder `ChilloutVR\ChilloutVR` w `AppData\LocalLow`. W komunikatach o błędach gra podaje ścieżkę `AppData\LocalLow\ChilloutVR\ChilloutVR\player.log`.

| System | Folder |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux z Protonem | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` w bibliotece Steam, w której zainstalowano grę |

Przy każdym uruchomieniu gry Unity tworzy nowy plik `Player.log`, a poprzedniemu nadaje nazwę `Player-prev.log`, dlatego skopiuj log przed ponownym uruchomieniem. Jeśli gra została już raz uruchomiona ponownie, zapis sesji z problemem znajduje się w `Player-prev.log`. Po drugim ponownym uruchomieniu znika.

### Otwieranie folderu z logami [#opening-the-logs-folder]

W menu głównym znajduje się przycisk do otwierania folderu z logami. Otwórz Settings, wybierz kategorię Support i kliknij „Open Logs Folder”. W systemie Windows Eksplorator otworzy folder i zaznaczy plik `Player.log`. Pod Protonem przycisk uruchamia Eksplorator Wine, który może nie otworzyć menedżera plików środowiska graficznego, dlatego łatwiej przejść bezpośrednio do folderu wskazanego powyżej.

### Format wpisów w logu [#what-the-log-looks-like]

Wpisy rejestrowane przez grę zawierają znacznik czasu i nazwę metody zapisującej komunikat, na przykład `2026-12-08 21:44:10 (WasmScriptingBridge.Initialize:36 | Info) Scene loaded, setting up Wasm scripting for all objects.`. Wpisy z klasy `Debug` w Unity nie zawierają znacznika czasu i często następuje po nich kilka wierszy śladu stosu.

`Debug.Log`, `Debug.LogWarning` i `Debug.LogError` mają powiązania we wszystkich typach zawartości i przekazują tekst bez zmian do metod Unity `Debug.Log`, `LogWarning` i `LogError`. Wpis nie zawiera informacji o skrypcie, który go zapisał, dlatego zaczynaj każdy komunikat od znacznika, który można łatwo wyszukać, na przykład `[Door]`. Warto rejestrować również wartości, od których zależy działanie skryptu (kontekst właściciela, identyfikatory graczy, wynik `WorldPermissions.CurrentPermissions`), zamiast jedynie informacji o dotarciu do danego miejsca w kodzie.

Gdy gra odrzuci wywołanie lub nie uda się go wykonać, zapisuje wpis `threw ... dispatching to the wasm module to handle.` i przekazuje wyjątek do skryptu. Sekcja [Wyjątki w skrypcie](#exceptions-in-your-script) pokazuje, jak wygląda komunikat i jak przechwycić wyjątek.

### Wyjątki w skrypcie [#exceptions-in-your-script]

Gdy gra odrzuci wywołanie API Unity lub CVR albo nie uda się go wykonać, w logu pojawia się wpis z nazwą wywołania i typem wyjątku, a po nim sam wyjątek. Gra podaje wewnętrzną nazwę wywołania. `FileStorage_fn_FileExists_1` oznacza `FileStorage.FileExists`, a `Transform_set_position_1` to metoda zapisu właściwości `transform.position`.

```text
FileStorage_fn_FileExists_1 threw WasmAccessDeniedException, dispatching to the wasm module to handle.
WasmScripting.WasmAccessDeniedException: File Storage API is currently not permitted.
You must request permissions from the user and the user must accept.
```

Następnie wywołanie zgłasza wyjątek w skrypcie. To, co otrzymuje blok `catch`, zależy od sposobu zbudowania modułu przez CCK.

| Build | Wyjątek otrzymany przez `catch` |
| --- | --- |
| Release: Build & Test i przesyłanie zawartości, o ile opcja Enable Debugging jest wyłączona | W przypadku każdego wyjątku zgłoszonego przez grę blok otrzymuje `WasmScripting.WasmRemoteException` z komunikatem gry, niezależnie od typu wymienionego w logu. Wyjątki zgłaszane przez sam kod skryptu zachowują swoje typy. |
| Debug: tryb testowy CCK w Unity lub Enable Debugging w `CCKWasmProjectDescriptor` | Każdy wyjątek zgłoszony w kodzie skryptu jest opakowany w inny wyjątek, a właściwy wyjątek znajduje się w `InnerException`. Właściwość `Message` wyjątku opakowującego nie zawiera przydatnej informacji, a blok `catch` wskazujący konkretny typ nigdy nie przechwytuje właściwego wyjątku. |

Przechwytuj więc `Exception` i odczytuj `e.GetBaseException()`, które zwraca właściwy wyjątek w obu rodzajach buildu.

```csharp
using System;
using UnityEngine;
using WasmScripting;

public partial class SafeMove : WasmBehaviour
{
    public Transform target;

    public void MoveTarget(Vector3 position)
    {
        try
        {
            target.position = position;
        }
        catch (Exception e)
        {
            // GetBaseException() is the real exception in Debug and Release builds.
            // For a call the game refused, its message is the game's own text.
            Debug.LogWarning("[SafeMove] " + e.GetBaseException().Message);
        }
    }
}
```

Nie wskazuj typu `WasmRemoteException` ani `WasmAccessDeniedException` w bloku `catch`. Unity również kompiluje skrypty, korzystając z kopii API dostarczonej przez CCK. Nie ma w niej typu `WasmRemoteException`, więc kompilacja w Unity się nie powiedzie. Przy budowaniu WASM typ `WasmAccessDeniedException` nie należy do przestrzeni nazw `WasmScripting`, więc budowanie w CCK kończy się błędem `CS0246`.

Build z debugowaniem pomaga również w przypadku nieprzechwyconego wyjątku. Wpis błędu wskazuje wtedy pierwotny wyjątek i wymienia instrukcje kodu, przez które przeszedł, wraz z plikiem i numerem wiersza każdej z nich. Włącz Enable Debugging na czas szukania przyczyny błędu i wyłącz ponownie przed przesłaniem zawartości, ponieważ build z debugowaniem nie jest zoptymalizowany i wykonuje dodatkową pracę przy każdej instrukcji.

Jeśli kod skryptu nie przechwyci wyjątku, środowisko uruchomieniowe skryptów przechwytuje go na końcu obsługi zdarzenia i zapisuje jako błąd, a zawartość działa dalej. W przypadku zdarzeń wykonywanych co klatkę skutki wykraczają poza wywołanie jednego komponentu skryptu. Wszystkie włączone komponenty skryptu otrzymują `Update` (tak samo `LateUpdate`, `FixedUpdate` oraz zdarzenia po zakończeniu faz) jeden po drugim w jednym przebiegu, w kolejności, której twórca nie może ustalić (zob. [Kolejność wykonywania](events.md#execution-order)). Wyjątek w jednym komponencie kończy przebieg, więc komponenty, do których jeszcze nie dotarła kolej, pomijają tę klatkę. Przechwytuj wyjątki w kodzie wywołującym API gry w każdej klatce. Od tej reguły są dwa wyjątki. Środowisko uruchomieniowe nie przechwytuje automatycznie wyjątku z `OnWorldPermissionsChanged`, więc przekazywanie zdarzenia kończy się na skrypcie, który zgłosił wyjątek, a w logu zamiast tego wyjątku pojawia się `TrapException` (zob. [Uprawnienia świata](world-permissions.md#when-your-script-learns-the-answer)). Wyjątek w `OnAfterDeserialize`, konstruktorze lub inicjalizatorze pola zatrzymuje cały moduł (zob. [Działanie skryptów](architecture.md#when-your-script-throws)).

### Wpisy diagnostyczne w logu [#log-lines-to-search-for]

| Wpis do wyszukania | Znaczenie | Dalsze działanie |
| --- | --- | --- |
| `Scene loaded, setting up Wasm scripting for all objects.` | Wpis pojawia się przy wczytywaniu każdego świata, przed uruchomieniem jego skryptów. | Jeżeli zamiast niego pojawia się `World processing was done late`, sprawdź wiersz dotyczący tego komunikatu. |
| `Registering wasm for` | Gra przygotowuje do działania prop lub avatar ze skryptami. | Brak wpisu oznacza, że prop lub avatar został przesłany bez skryptów. |
| `No WasmModuleAsset found on` | Zawartość zbudowano ze skryptami, ale bez skompilowanego modułu, więc żaden ze skryptów się nie uruchomi. | Zbuduj zawartość ponownie za pomocą aktualnego CCK i usuń wszystkie zgłoszone błędy (zob. opis powyżej). |
| `World processing was done late, WASM will not be available for this world.` | Gra pominęła konfigurację skryptów dla całego świata. | Przyczyna nie leży w skrypcie. Dołącz ponownie do świata. |
| `requires Self scope, the target object is ExternalContent` | `WasmAccessDeniedException` oznacza, że skrypt próbował zmienić obiekt spoza świata, propa lub avatara, do którego należy. | Zmieniaj wyłącznie obiekty w obrębie zawartości, do której należy skrypt. Zob. [Uprawnienia i kontrola dostępu](permissions.md). |
| `requires Self owner context, this script runs as Other` | Wywołanie działa tylko na kliencie właściciela, na przykład gracza, który przywołał propa. | Najpierw sprawdź kontekst właściciela za pomocą `WasmUtils.GetOwnerContext()` lub wyślij właścicielowi wiadomość sieciową. |
| `this script runs as None` | Skrypt avatara wywołał funkcję, która sprawdza dostęp. W bieżącym buildzie gry wszystkie takie kontrole kończą się odmową. | Ogranicz kod avatara do wywołań bez sprawdzania dostępu lub przenieś go do propa albo świata. |
| `File Storage API is currently not permitted.` | Skrypt świata wywołał `FileStorage`, zanim użytkownik przyznał uprawnienie. | Poproś o uprawnienie za pomocą `WorldPermissions.Request` i poczekaj na `OnWorldPermissionsChanged`. Zob. [Uprawnienia świata](world-permissions.md). |
| `only https protocol is allowed in http api` | Żądanie uprawnień świata zawierało adres, który nie używa HTTPS. | Podawaj wyłącznie adresy `https://`. |
| `WasmVM threw a trap exception:` | Wywołanie przerwano podczas tworzenia komponentów skryptu zawartości i odtwarzania wartości ich pól. Gra oznacza skrypty zawartości jako zatrzymane wskutek awarii i nie przekazuje im kolejnych zdarzeń. | Sprawdź treść komunikatu. Ogranicz pracę wykonywaną przez konstruktory i inicjalizatory pól. |
| `TrapException` | Wywołanie przerwano z powodu przekroczenia [budżetu czasu obliczeń](limits.md#compute-budget), krytycznego błędu skryptu lub nieprzechwyconego wyjątku z `OnWorldPermissionsChanged`. Po przerwaniu kodu wskutek przekroczenia budżetu gra nie wznawia prawidłowego działania skryptów. Każde kolejne wywołanie w tej zawartości powoduje następny taki wpis, aż do ponownego wczytania zawartości. | Podziel kosztowne operacje między kilka klatek i przechwytuj wyjątki w `OnWorldPermissionsChanged`. |
| `threw NullReferenceException` | Skrypt wywołał składową zniszczonego obiektu. | Przed użyciem zapisanej referencji sprawdź `obj == null` (lub `obj.IsDestroyed()`). |
| `InvalidOperationException` z tekstem `capped at 1000`, `must be a finite number`, `Uninitialized texture creation is not allowed`, `Texture dimensions are out of range` lub `Global shader properties must use an id` | Zabezpieczenie odrzuciło argumenty. | Przekazuj argumenty zgodne z [ograniczeniami narzucanymi przez zabezpieczenia](limits.md#guards). |
| `NotImplementedException` | Wywołanie istnieje, ale bieżący build nie zawiera jego implementacji, na przykład `World.Name` lub `Player.SetOriginPosition`. | Zastosuj inne rozwiązanie. Zob. [API CVR](api/cvr-bindings.md). |
| `Purposely crashing the WasmVM.` | Skrypt wywołał `CVRUtils.CrashVM()`, co zatrzymuje skrypty zawartości. | Wpis jest oczekiwany, jeśli wywołanie było celowe. |
| `No WasmBehaviour Exists With Id:` | Zawartość odwołuje się do komponentu skryptu, którego nie ma w module. Zwykle oznacza to, że moduł jest starszy od sceny. | Zbuduj zawartość ponownie, aby moduł odpowiadał zawartości. |
| `Destroying the wrapper.` | Nie udało się utworzyć instancji obiektu ze skryptami, więc gra go usunęła. | Przeczytaj treść wyjątku w następnym wpisie. |
| `Failed to stub unresolved import` | Gra nie zdołała przygotować jednego z wywołań używanych przez moduł. | Zbuduj zawartość ponownie za pomocą aktualnego CCK. |
| `Failed to load cached Wasm module` lub `Failed to cache Wasm module for asset` | Awarii uległa tylko pamięć podręczna modułu, więc gra kompiluje moduł z pakietu zawartości. | Sam wpis nie wskazuje na problem z działaniem skryptów. |
| `[Outbound] Dropped` | W trakcie wysyłania partii wiadomości sieciowych wystąpił wyjątek i wiadomości utracono. | Ogranicz liczbę wysyłanych wiadomości. Zob. [Komunikacja sieciowa](networking.md). |

Nie wszystkie problemy pozostawiają ślad w logu. Wywołanie funkcji dostępnej tylko w światach nie daje efektu w propie lub avatarze, a gra bez komunikatu odrzuca wiadomość sieciową większą niż 8113 bajtów lub niemieszczącą się w kolejce o limicie 256 KB. UnityEvent nigdy nie wywołuje metody bez atrybutu `[ExternallyVisible]`, a zignorowanie przez gracza prośby o uprawnienia nie jest nigdzie odnotowywane. W tych przypadkach diagnostyka opiera się wyłącznie na walidatorze i oznaczonych znacznikami wpisach `Debug.Log` ze skryptu.

## Procedury dla asystentów AI [#for-ai-assistants]

Asystent AI piszący skrypty do ChilloutVR na zlecenie użytkownika powinien za każdym razem wykonać poniższe kroki.

1. Zapytaj, czy skrypt ma działać w świecie, propie czy avatarze, lub ustal to na podstawie kontekstu. Od typu zawartości zależy, które API działają.
2. Korzystaj wyłącznie z udokumentowanego API. Każdą składową CVR i Unity sprawdź w [przeglądarce powiązań](api/bindings-surface.mdx), w wykazie [API CVR](api/cvr-bindings.md) lub w walidatorze. Używaj wyłącznie istniejących API, przeciążeń i metod pomocniczych.
3. Jeśli cvr.wiki jest dostępna, sprawdź skrypt narzędziem `validate_script` na serwerze MCP pod adresem `https://cvr.wiki/api/mcp` lub wyślij żądanie `POST https://cvr.wiki/api/validate` z nagłówkiem `User-Agent` podającym nazwę klienta. Ustaw w `target` ustalony typ zawartości. Skrypty odwołujące się do siebie prześlij razem w `files`. Usuń wszystkie problemy o poziomie ważności błędu i ponawiaj walidację, aż `success` przyjmie wartość prawdziwą. Jeśli `compiler` ma wartość `unavailable`, poinformuj, że nie udało się sprawdzić kompilacji C#.
4. Jeśli cvr.wiki jest niedostępna, zakończ próby połączenia. Wiele środowisk izolowanych dla AI pozwala łączyć się tylko z witrynami z listy dozwolonych, więc żądanie może nie opuścić środowiska. Przekaż użytkownikowi skrypt i poproś o wklejenie go do [walidatora skryptów](validator.mdx) oraz przesłanie wszystkich zgłoszonych błędów. W claude.ai użytkownik może też dodać `cvr.wiki` do listy dozwolonych domen w ustawieniach lub skonfigurować `https://cvr.wiki/api/mcp` jako własny konektor.
5. Przejrzyj także ostrzeżenia. Kody `CVR0101`, `CVR0102` i `CVR0103` oznaczają, że skrypt się kompiluje, ale w którymś typie zawartości nie daje efektu lub zgłasza błąd. Kody `CVR0018` i `CVR0021` wskazują brak `[ExternallyVisible]`.
6. Na podstawie `summary` poinformuj użytkownika, w których typach zawartości skrypt działa i czego wymaga w panelu Inspector (konfiguracji wywołań UnityEvent, `includedScripts` lub uprawnień świata).

Jeśli użytkownik zgłasza, że skrypt się kompiluje, ale nie działa w grze, poproś o log, aby ustalić przyczynę na podstawie komunikatów.

1. Zapytaj, w jakim typie zawartości działa skrypt (świat, prop czy avatar), czy użytkownik jest jej właścicielem (czy przywołał propa lub przesłał świat), jakiego efektu oczekiwał i co wydarzyło się w grze.
2. Przekaż użytkownikowi poniższą instrukcję zebrania logu.
3. Poszukaj w logu wpisów z [powyższej tabeli](#log-lines-to-search-for), znaczników komunikatów `Debug.Log` oraz nazw klas i metod sprawdzanego skryptu.
4. Jeśli log nie zawiera wskazówek, dodaj oznaczone znacznikami wpisy `Debug.Log` przed problematycznym fragmentem kodu i po nim, ponownie sprawdź skrypt w walidatorze i poproś o nowy log.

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

Walidator nie widzi sceny, konfiguracji w panelu Inspector ani innych graczy, więc pomyślna kompilacja nie wystarcza do stwierdzenia, że skrypt działa. Polecaj wyłącznie API dostępne w przeglądarce powiązań lub w walidatorze, a w odpowiedzi dla użytkownika przytaczaj tylko wpisy logu związane z problemem.

## Powiązane strony [#related]

Strona [Walidator skryptów](validator.mdx) zawiera edytor i dokumentację jego API, a [Rozwiązywanie problemów](troubleshooting.md) porządkuje typowe problemy według objawów. [Proces budowania](build-pipeline.md) wyjaśnia przebieg budowania. Reguły działania w grze, których dotyczą wpisy w logu, opisują strony [Limity](limits.md), [Uprawnienia i kontrola dostępu](permissions.md), [Cykl życia skryptu](runtime-lifecycle.md) oraz [Komunikacja sieciowa](networking.md). Instrukcje dla narzędzi AI zawiera strona [Pisanie skryptów z pomocą AI](ai-assisted-authoring.md).
