---
title: Błędy kompilatora i debugowanie
description: Diagnozowanie błędów skryptów WASM w ChilloutVR na podstawie kodów walidatora, komunikatów CCK podczas budowania w Unity i wpisów w logu gry.
tags: [wasm, troubleshooting, validator, debugging, ai]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "bd832f3ae8cf"
---

Problemy ze skryptem WASM można rozpoznać na trzech etapach. Walidator cvr.wiki podaje kody kompilatora C# (`CS` i `WASM`) oraz kody ChilloutVR (`CVR`). Panel Console w Unity pokazuje błędy, które CCK napotyka podczas budowania modułu, a `Player.log` dokumentuje działanie skryptu w grze. Najpierw usuń wszystkie błędy zgłoszone przez walidator, a potem sprawdź komunikaty z budowania w panelu Console. Jeśli skrypt się kompiluje, ale nie działa, skopiuj `Player.log` przed ponownym uruchomieniem gry.

## Etapy diagnozowania błędów [#where-errors-come-from]

Zanim skrypt zadziała w grze, przechodzi trzy etapy kontroli, a komunikaty z każdego z nich pojawiają się w innym miejscu.

| Etap | Miejsce wyświetlania | Kody lub znaczniki | Wykrywane problemy |
| --- | --- | --- | --- |
| 1. Walidator | [Walidator skryptów](validator.mdx), `POST https://cvr.wiki/api/validate` lub narzędzie MCP `validate_script` | `CS####` i `WASM####` (źródło `roslyn`) oraz `CVR####` (źródło `cvr`) | Błędy z rzeczywistej kompilacji C# z użyciem modułu WASM CCK 0.0.86 i jego generatora kodu źródłowego oraz naruszenia reguł ChilloutVR. Walidator wykrywa użycie API bez powiązania, wywołania dostępne tylko w światach użyte w skryptach propów i avatarów, użycie komponentów usuwanych z zawartości oraz brak `partial` lub `[ExternallyVisible]`. |
| 2. Budowanie w Unity za pomocą CCK | Panel Console w Unity, następnie okno „Script Compilation Failed” | `error CS`, `error NETSDK`, `error WASM` i `WasmCompilationException` | Te same błędy kompilatora, tym razem we wszystkich skryptach zebranych przez CCK, a także problemy z pobieraniem i instalacją narzędzi kompilacji. |
| 3. Działanie w grze | `Player.log` w folderze danych gry | `WasmAccessDeniedException`, `TrapException`, `No WasmModuleAsset found` i inne | Odmowy dostępu, przekroczenia budżetu czasu obliczeń, zadziałanie zabezpieczeń, brakujące moduły, problemy z uprawnieniami świata i z komunikacją sieciową oraz komunikaty skryptu z wywołań `Debug.Log`. |

Sprawdzaj skrypt w tej kolejności. Błąd zgłoszony przez walidator przerwie też budowanie w CCK, a skrypt, który udało się zbudować, wciąż może nie dawać żadnego efektu w grze. Jeśli na dwóch pierwszych etapach nie ma błędów, jedynym źródłem informacji pozostaje log gry.

## Reguły ChilloutVR (kody CVR) [#chilloutvr-checks-cvr-ids]

Walidator oznacza te komunikaty jako `source: "cvr"`, a każdy kod ma stałe znaczenie. W trybie automatycznym obowiązuje pierwszy poziom ważności podany w tabeli. Po wybraniu typu zawartości (`world`, `prop` lub `avatar`) walidator stosuje drugi poziom dla reguł zależnych od tego typu (od `CVR0101` do `CVR0104`).

| Kod | Poziom ważności | Znaczenie | Rozwiązanie |
| --- | --- | --- | --- |
| `CVR0001` | Błąd | Brak pary dla nawiasu `{`, `(` lub `[` albo brak zakończenia ciągu znaków, ciągu interpolowanego, literału znaku lub komentarza blokowego. | Uzupełnij brakujący znak zamykający w miejscu wskazanym w komunikacie. Często usuwa to również kolejne błędy. |
| `CVR0002` | Błąd | Dyrektywa `using` odwołuje się do przestrzeni nazw niedostępnej w środowisku izolowanym, na przykład `System.IO`, `System.Net` lub `System.Runtime.InteropServices`. | Usuń dyrektywę `using` i zależny od niej kod. Dostępne zamienniki opisuje strona [Niedostępne API](api/not-exposed.md). |
| `CVR0003` | Błąd | Środowisko izolowane nie udostępnia danego typu, na przykład `UnityEngine.Application` lub `System.IO.File`. | Wybierz odpowiednik z powiązaniem, na przykład `FileStorage` zamiast `File` w skrypcie świata. |
| `CVR0004` | Błąd | Atrybut `[DllImport]` jest niedostępny, ponieważ moduł nie może ładować bibliotek natywnych. | Usuń atrybut, ponieważ moduł nie obsługuje współpracy z kodem natywnym. |
| `CVR0005` | Ostrzeżenie | Skrypt korzysta z refleksji przez `Activator.CreateInstance`, `Type.GetType`, `.GetMethod(`, `Reflection.Emit` lub `dynamic`. Przy budowaniu CCK domyślnie ustawia `IlcDisableReflection`. | Użyj `switch` lub tablicy delegatów. Można też włączyć `enableReflection` w `CCKWasmProjectDescriptor`, co zwiększy rozmiar modułu. |
| `CVR0006` | Błąd | Klasa używa `MonoBehaviour` jako klasy bazowej. | Ustaw jako klasę bazową `WasmScripting.WasmBehaviour`. |
| `CVR0007` | Ostrzeżenie | W pliku nie ma klasy dziedziczącej po `WasmBehaviour`, więc podczas budowania CCK nie znajduje w nim skryptu do uruchomienia. | Jeśli to plik pomocniczy, zmiany są zbędne. W przeciwnym przypadku ustaw `WasmBehaviour` jako klasę bazową skryptu. |
| `CVR0008` | Ostrzeżenie | Klasa `WasmBehaviour` lub typ oznaczony atrybutem `[WasmSerialized]` nie ma modyfikatora `partial`. | Użyj deklaracji `public partial class`. Brak modyfikatora w klasie `WasmBehaviour` przerywa również kompilację z błędem `CS0260`. |
| `CVR0009` | Ostrzeżenie | WASM nigdy nie przekazuje tego zdarzenia Unity do skryptu. Dotyczy to na przykład `OnGUI` i `OnApplicationQuit`, które mają puste implementacje w `WasmBehaviour`. | Przenieś kod do funkcji obsługi zdarzenia, które WASM przekazuje. Pełny wykaz zawiera strona [Zdarzenia](events.md). |
| `CVR0010` | Informacja | Wykaz zdarzeń Unity, dla których skrypt definiuje funkcje obsługi. | Komunikat nie wymaga poprawek. Sprawdź, czy wykaz zawiera wszystkie oczekiwane zdarzenia, ponieważ walidator pomija zdarzenie, jeśli w jego nazwie jest literówka. |
| `CVR0011` | Informacja | Wykaz zdarzeń gry, dla których skrypt definiuje funkcje obsługi. | Tak samo jak w przypadku `CVR0010`. |
| `CVR0012` | Błąd | Skrypt wywołuje składową typu z API CVR, której nie ma w deklaracjach API dostarczanych przez CCK. Komunikat wymienia dostępne metody i wskazuje najbliższe dopasowanie. | Wybierz metodę z listy i używaj wyłącznie istniejących metod pomocniczych. |
| `CVR0013` | Ostrzeżenie | Typ Unity ma powiązanie, lecz mechanizm powiązań gry nie udostępnia wskazanej składowej. Komunikat wskazuje najbliższe dopasowanie. | Popraw literówkę lub wybierz dostępną składową z [wykazu powiązań](api/bindings-surface.mdx). |
| `CVR0014` | Ostrzeżenie | Typ zmiennej lokalnej nie ma powiązania, a CCK ani skrypt go nie deklaruje. | Dodaj brakującą dyrektywę `using` albo przekaż do sprawdzenia wszystkie skrypty razem, aby walidator mógł rozpoznać typ (zob. `CS0246` poniżej). |
| `CVR0015` | Ostrzeżenie | Ten sam problem, tym razem w przypadku typu pola. | Tak samo jak w przypadku `CVR0014`. |
| `CVR0016` | Informacja | Serializacja pomija prywatne pole, które nie ma atrybutu `[WasmSerialized]`. | Dodaj `[WasmSerialized]`, jeśli wartość pola ma przetrwać zapis i wczytanie. W pozostałych przypadkach pomiń komunikat. Szczegóły opisuje [Serializacja](serialization.md). |
| `CVR0017` | Ostrzeżenie | Typ interfejsu, na przykład `UnityEngine.UI.Button` lub `TMP_InputField`, nie ma własnego mechanizmu powiązań. | W panelu Inspector połącz interfejs ze skryptem przez trwałe wywołania UnityEvent. Nie wywołuj metod interfejsu ze skryptu. |
| `CVR0018` | Informacja | Publiczna metoda instancji zwracająca `void` przyjmuje co najwyżej jeden argument i nie jest funkcją obsługi zdarzenia. Jeśli wywołuje ją UnityEvent, metoda wymaga atrybutu `[ExternallyVisible]`. | Oznacz atrybutem `[ExternallyVisible]` każdą metodę wywoływaną przez przycisk, przełącznik lub `CVRInteractable`. |
| `CVR0019` | Ostrzeżenie | Metoda oznaczona atrybutem `[ExternallyVisible]` nie jest publiczna. | Dodaj do deklaracji metody modyfikator `public`. |
| `CVR0020` | Ostrzeżenie | Metoda z atrybutem `[ExternallyVisible]` przyjmuje więcej niż jeden argument, chociaż trwałe wywołanie może przekazać co najwyżej jeden. | Zadeklaruj jeden argument typu `int`, `float`, `string`, `bool` lub `Object`. |
| `CVR0021` | Ostrzeżenie | W metodzie wskazanej przez `TriggerScriptEvent("Name")` lub `SendCustomEvent("Name")` brakuje atrybutu `[ExternallyVisible]`, więc mechanizm wywoływania metod po nazwie jej nie znajdzie. | Oznacz metodę atrybutem `[ExternallyVisible]`. |
| `CVR0101` | Ostrzeżenie, błąd | Skrypt propa lub avatara korzysta z API dostępnego wyłącznie w światach. Moduł się wczyta, ale wywołanie zwróci wartość domyślną i nie wywoła efektu. | Umieść wywołanie w bloku `#if CVR_SCRIPTING_CONTEXT_WORLD` albo przenieś je do skryptu świata. |
| `CVR0102` | Ostrzeżenie, błąd | Gra usuwa komponenty tego typu z danej zawartości, dlatego `GetComponent` nigdy ich w niej nie znajdzie. | Wybierz komponent dozwolony dla danego typu zawartości. |
| `CVR0103` | Informacja, błąd | Wywołanie API w danym typie zawartości zgłasza wyjątek. W bieżącym buildzie gry dotyczy to wszystkich składowych, które sprawdzają dostęp, gdy wywołuje je skrypt avatara. | Pomiń wywołanie w tym typie zawartości. Szczegóły opisuje strona [Uprawnienia i kontrola dostępu](permissions.md). |
| `CVR0104` | Informacja, ostrzeżenie | Gra zachowuje komponent wyłącznie w lokalnym avatarze. | Uwzględnij brak tego komponentu w kopiach avatara u innych graczy. |
| `CVR0105` | Informacja, ostrzeżenie | W propach i avatarach powiązania ma tylko część przeciążeń danej składowej. W bieżącym buildzie gry nie ma takiej składowej, więc komunikat nie powinien się pojawić. | Wybierz przeciążenie podane w dokumentacji typu albo przenieś wywołanie do skryptu świata. |

Pole `success` w odpowiedzi ma wartość fałszywą, jeśli choć jeden komunikat diagnostyczny z któregokolwiek źródła ma rangę błędu. Walidator stosuje reguły CVR do każdego pliku z osobna. Jeśli typ jest zadeklarowany w innym skrypcie, walidator zgłosi `CVR0014` lub `CVR0015`, chyba że wszystkie pliki trafią razem do `files`.

## Błędy kompilatora C# [#c-compiler-errors]

Komunikaty diagnostyczne ze źródła `roslyn` powstają podczas kompilowania skryptu z modułem WASM CCK, dlatego zawierają te same błędy, które Unity wyświetla podczas budowania w CCK. Tabela zestawia najczęstsze błędy twórców, rzeczywiste komunikaty walidatora i przyczyny poszczególnych błędów w ChilloutVR.

| Kod | Komunikat (skrócony) | Przyczyna w ChilloutVR | Rozwiązanie |
| --- | --- | --- | --- |
| `CS0260` | Missing partial modifier on declaration of type 'Hello'; another partial declaration of this type exists | Generator kodu źródłowego CCK dodaje drugą deklarację `partial` każdej klasy `WasmBehaviour`, aby obsłużyć serializację i przekazywanie zdarzeń. | Użyj deklaracji `public partial class Hello : WasmBehaviour`. |
| `CS1061` | 'Transform' does not contain a definition for 'positon' | Przyczyną jest literówka albo brak składowej w bibliotekach warstwy pośredniej. Wraz z błędem pojawia się `CVR0013` z podpowiedzią. | Użyj sugerowanej składowej albo sprawdź [wykaz powiązań](api/bindings-surface.mdx). |
| `CS0117` | 'Networking' does not contain a definition for 'SendMesage' | Typ z API CVR nie udostępnia wskazanej składowej statycznej. Komunikat `CVR0012` podaje dostępne metody. | Użyj jednej z metod podanych w komunikacie. |
| `CS0246` | The type or namespace name 'DoorController' could not be found | Brakuje dyrektywy `using` albo kompilator nie otrzymał skryptu, w którym zadeklarowano typ. | Dodaj dyrektywę `using`. W walidatorze prześlij wszystkie skrypty w `files`. W Unity sprawdź, czy drugi skrypt jest przypisany do komponentu `WasmBehaviour` w hierarchii albo figuruje na liście `includedScripts` w `CCKWasmProjectDescriptor`. Umieść na tej liście wszystkie klasy pomocnicze, które nie są komponentami skryptu. |
| `CS0103` | The name 'Application' does not exist in the current context | Brakuje deklaracji zmiennej albo typ Unity jest niedostępny w warstwie pośredniej. Kompilator w edytorze Unity akceptuje ten typ, lecz kompilator WASM go odrzuca. Przy typach niedostępnych w środowisku izolowanym pojawia się również `CVR0003`. | Zadeklaruj zmienną albo zastąp typ innym, który ma powiązanie. |
| `CS0029` | Cannot implicitly convert type 'string' to 'int' | Typy są niezgodne, często z powodu błędnego założenia co do tego, jaki typ zwraca metoda CVR. | Sprawdź sygnaturę w dokumentacji [funkcji hosta CVR](api/cvr-bindings.md) i zastosuj jawną konwersję. |
| `CS0115` | 'Hello.Update()': no suitable method found to override | CCK wyszukuje metody obsługi zdarzeń Unity w `WasmBehaviour` na podstawie nazwy. Metody te nie przesłaniają metod klasy bazowej. | Usuń `override` i zadeklaruj metodę jako `void Update()`. |
| `CS7036` | There is no argument given that corresponds to the required parameter 'id' of 'MonoBehaviour.MonoBehaviour(long)' | Klasa dziedziczy po `MonoBehaviour`, a jego odpowiednik w warstwie pośredniej nie udostępnia konstruktora bez parametrów. Wraz z tym błędem pojawia się `CVR0006`. Błąd występuje także wtedy, gdy jedyny konstruktor typu z atrybutem `[WasmSerialized]` wymaga parametrów, ponieważ wygenerowany kod wywołuje `new T()`. | Zmień klasę bazową na `WasmBehaviour` lub dodaj publiczny konstruktor bez parametrów do typu podlegającego serializacji. |
| `CS0122` | 'Data.Data()' is inaccessible due to its protection level | Typ z atrybutem `[WasmSerialized]` ma prywatny konstruktor bez parametrów, dlatego pojawia się też `WASM0001`. | Ustaw dostęp publiczny dla konstruktora. |
| `WASM0001` | Class 'Hello' must have an accessible parameterless constructor | Generator kodu źródłowego CCK zgłasza błąd, gdy konstruktor bez parametrów klasy `WasmBehaviour` lub typu z atrybutem `[WasmSerialized]` jest niedostępny. Gra tworzy komponenty skryptu przez `new T()`. | Usuń konstruktor albo ustaw dla niego dostęp publiczny. Kod inicjalizacji przenieś z konstruktora do `Awake` lub `Start`. |

Ostrzeżenia, takie jak `CS0169` o nieużywanym polu, nie przerywają budowania. Moduł WASM CCK w wersji 0.0.86 definiuje dla generatora tylko jeden kod diagnostyczny, `WASM0001`.

## Błędy podczas budowania w Unity [#build-errors-in-unity]

Przy budowaniu lub przesyłaniu zawartości CCK zbiera skrypty, w razie potrzeby instaluje narzędzia kompilacji, a następnie uruchamia `dotnet publish`. Strona [Proces budowania](build-pipeline.md) opisuje poszczególne etapy i generowany projekt, a ta sekcja skupia się na komunikatach wyświetlanych w razie niepowodzenia.

Pasek postępu wskazuje bieżący etap. Komunikaty „Installing .NET SDK”, „Installing WASI SDK” i „Installing CCK Wasm Module” oznaczają jednorazowe pobieranie do `ChilloutVR/CVRBuildTools/` w folderze lokalnych danych aplikacji. „Compiling Wasm” wraz z „Compiling Scripts” oznacza, że trwa właściwa kompilacja, a „Importing Compiled Wasm Module” pojawia się po jej zakończeniu.

`WasmBuildUtility` w `Assembly-CSharp-Editor.dll` odczytuje wiersz po wierszu standardowe wyjście i standardowe wyjście błędów kompilatora. Wiersz zawierający `: warning ` rejestruje jako ostrzeżenie, a wiersz zawierający `: error ` jako błąd niezależnie od kodu. Dotyczy to zarówno `error CS` i `error NETSDK`, jak i `error WASM0001` z generatora kodu źródłowego. CCK przerywa budowanie, jeśli pojawi się wiersz z błędem albo `dotnet publish` zwróci kod zakończenia inny niż 0. Zgłasza wówczas `WasmCompilationException` z kodem zakończenia i wszystkimi wierszami wyjścia poza ostrzeżeniami, po czym wyświetla okno „Script Compilation Failed” z komunikatem „Check logs for more info.” Przyczynę wskazują czerwone wpisy w panelu Console i treść wyjątku.

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code <code>.
<every output line that is not a warning>
```

Odszukaj kod w tabelach powyżej albo wklej skrypt do walidatora, aby uzyskać ten sam komunikat wraz z numerami wiersza i kolumny.

Panel Console pokazuje pozostałe wiersze wyjścia, które nie zawierają ostrzeżeń ani błędów, dopiero po włączeniu opcji Verbose Wasm Build na karcie Settings panelu CCK. Gdy budowanie się nie powiedzie, CCK dołącza te wiersze do treści wyjątku niezależnie od ustawienia. Jeśli po udanej kompilacji nadal brakuje pliku `Assets/WasmModule.wasm` albo nie powiedzie się jego import, CCK przerywa budowanie i zgłasza `FileNotFoundException` z nazwą pliku.

W wersjach wcześniejszych niż CCK 4.0.3-Preview.2-WASM CCK rozpoznawał jako błędy tylko wiersze z `error CS` i `error NETSDK` i ignorował kod zakończenia. Błąd `WASM0001` nie przerywał budowania, więc CCK korzystał z pliku `Assets/WasmModule.wasm`, jeśli taki plik już istniał. Z tego powodu zawartość zbudowana starszym CCK może trafić do gry z nieaktualnym modułem lub bez niego. Zbuduj zawartość ponownie za pomocą aktualnego CCK, jeśli zmiana skryptu nie daje efektu w grze albo w logu pojawia się `No WasmModuleAsset found`.

Niepowodzenie pobierania sygnalizuje komunikat `Failed to install .NET SDK 10.0.100-preview.5.25277.114`, `Failed to install WASI SDK 25.0` lub `Failed to install latest CCK Wasm Module`, po którym pojawia się wyjątek (zwykle błąd sieci podczas pobierania) i to samo okno dialogowe. Sprawdź, czy edytor może połączyć się z `dot.net`, `github.com` i `files.chilloutvr.net`, a następnie ponów budowanie. CCK sprawdza kody zakończenia skryptu instalacyjnego .NET i polecenia `tar`, które rozpakowuje WASI SDK. Jeśli któraś operacja się nie powiedzie, CCK zgłasza wyjątek z treścią polecenia, jego kodem zakończenia i wyjściem. Jeśli po instalacji nadal pozostaje uszkodzony folder `local-dotnet` w `CVRBuildTools`, usuń go i ponów budowanie. Tak samo postąp w przypadku uszkodzenia folderu `wasi-sdk` lub `CCKWasmModule`. CCK instaluje narzędzia kompilacji tylko w edytorze działającym w systemie Windows lub Linux. Jeśli pierwsze budowanie się zatrzymuje albo pojawia się `NETSDK1005`, zob. [problemy podczas budowania](troubleshooting.md#build-time).

Podczas budowania CCK zapisuje po jednym wpisie `[RewireUnityEvents]` dla każdego trwałego wywołania UnityEvent wskazującego skrypt, na przykład `Door.Open() -> TriggerScriptEvent`. Jeśli przycisk nie reaguje na kliknięcie, odszukaj w tych wpisach metodę, którą powinien wywołać. Wpis zakończony tekstem `-> no-op (disabled)` albo ostrzeżenie `Unhandled argument mode` wskaże przyczynę. Sposób przepinania wywołań opisuje strona [Przepinanie zdarzeń Unity](unity-events-rewiring.md).

W trybie testowym CCK moduł działa w edytorze, a wpisy z `Debug.Log` trafiają do panelu Console w Unity. Tryb ten pozwala szybko sprawdzić skrypt, ale potwierdź jego działanie także w grze, ponieważ obowiązują tam inne reguły własności i sprawdzania dostępu, zwłaszcza w przypadku skryptów avatarów. Przyczynę wyjaśnia strona [Uprawnienia i kontrola dostępu](permissions.md).

## Debugowanie w grze [#runtime-debugging-in-the-game]

Po uruchomieniu zawartości w grze wszystkie komunikaty hosta i skryptu trafiają do logu gry zapisywanego przez Unity. Strona [Logi gry](/logs/) omawia log w całości, a poniższe sekcje opisują wpisy związane z WASM.

### Lokalizacja pliku logu [#where-the-log-is]

Bieżący build gry zapisuje `Player.log` w folderze trwałych danych Unity. Dla ChilloutVR jest to `ChilloutVR\ChilloutVR` w `AppData\LocalLow`, a w komunikatach o błędach gra podaje ścieżkę `AppData\LocalLow\ChilloutVR\ChilloutVR\player.log`.

| System | Folder |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux z Protonem | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` w bibliotece Steam zawierającej instalację gry |

Przy każdym uruchomieniu gry Unity tworzy nowy `Player.log`, a poprzedniemu nadaje nazwę `Player-prev.log`, dlatego zapisz kopię przed ponownym uruchomieniem. Po pierwszym ponownym uruchomieniu zapis sesji, w której wystąpił problem, jest dostępny w `Player-prev.log`. Po drugim uruchomieniu log z tej sesji zostanie nadpisany.

### Otwieranie folderu z logami [#opening-the-logs-folder]

Z menu głównego otwórz Settings, wybierz kategorię Support i kliknij przycisk Open Logs Folder. W systemie Windows Eksplorator otworzy folder i zaznaczy `Player.log`. Pod Protonem przycisk uruchamia Eksplorator Wine, który może nie otworzyć menedżera plików środowiska graficznego. W takim przypadku łatwiej otworzyć bezpośrednio folder podany wyżej.

### Format wpisów w logu [#what-the-log-looks-like]

Własne wpisy gry zawierają znacznik czasu i nazwę metody, która zapisała komunikat, na przykład `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.`. Z kolei wpisy z klasy `Debug` w Unity nie zawierają znacznika czasu, a po nich często znajduje się kilka wierszy śladu stosu.

`Debug.Log`, `Debug.LogWarning` i `Debug.LogError` mają powiązania we wszystkich typach zawartości i przekazują tekst bez zmian do metod Unity `Debug.Log`, `LogWarning` i `LogError`. Ponieważ sam wpis nie wskazuje skryptu, który go zapisał, zaczynaj każdy komunikat od znacznika, który można łatwo wyszukać, na przykład `[Door]`. Poza samym dotarciem do danego miejsca rejestruj też wartości, od których zależy działanie skryptu, na przykład kontekst właściciela, identyfikatory graczy czy wynik `WorldPermissions.CurrentPermissions`.

Gdy powiązanie zgłasza wyjątek, host zapisuje `<import> threw <ExceptionType>, dispatching to the wasm module to handle.` wraz z pełnymi informacjami o wyjątku, a następnie przekazuje wyjątek do skryptu, który może go przechwycić. Nazwa importu (na przykład `FileStorage_fn_FileExists_1`) wskazuje, które wywołanie API się nie powiodło. Jeśli skrypt nie przechwyci wyjątku, zwykle tuż po pierwszym wpisie pojawia się drugi z tym samym komunikatem, poprzedzony adresem szesnastkowym.

### Wpisy diagnostyczne w logu [#log-lines-to-search-for]

| Wpis | Znaczenie | Dalsze działanie |
| --- | --- | --- |
| `Scene loaded, setting up Wasm scripting for all objects.` | Gra inicjalizuje moduł świata. | Jeśli świat zawiera skrypty, a wpisu brakuje, w świecie nie ma `WasmVMAnchor`. Zbuduj świat ponownie. |
| `Registering wasm for` | Gra rozpoczyna inicjalizację propa lub avatara wyposażonego w moduł. | Brak wpisu oznacza, że prop lub avatar został przesłany bez modułu. |
| `No WasmModuleAsset found on` | Zawartość ma `WasmVMAnchor`, lecz brakuje modułu, więc żaden skrypt tej zawartości się nie uruchomi. | Zbuduj zawartość ponownie za pomocą aktualnego CCK i usuń wszystkie zgłoszone błędy zgodnie z opisem powyżej. |
| `World processing was done late, WASM will not be available for this world.` | Host pominął konfigurację WASM dla całego świata. | Dołącz ponownie do świata, ponieważ problem nie wynika ze skryptu. |
| `requires Self scope, the target object is ExternalContent` | `WasmAccessDeniedException` oznacza, że skrypt próbował zmienić obiekt spoza hierarchii zawartości, do której należy. | Modyfikuj wyłącznie obiekty w hierarchii obiektu głównego tej zawartości. Reguły opisuje strona [Uprawnienia i kontrola dostępu](permissions.md). |
| `requires Self owner context, this script runs as Other` | Funkcja działa wyłącznie na kliencie właściciela, na przykład gracza, który przywołał propa. | Najpierw ustal kontekst właściciela za pomocą `WasmUtils.GetOwnerContext()` albo wyślij właścicielowi wiadomość sieciową. |
| `this script runs as None` | Skrypt avatara wywołał funkcję, która sprawdza dostęp. W bieżącym buildzie gry każde takie sprawdzenie w skrypcie avatara kończy się odmową. | W skrypcie avatara używaj tylko funkcji, które nie sprawdzają dostępu, albo przenieś kod do skryptu propa lub świata. |
| `File Storage API is currently not permitted.` | Skrypt świata wywołał `FileStorage`, zanim użytkownik przyznał uprawnienie. | Poproś o uprawnienie za pomocą `WorldPermissions.Request`, a następnie poczekaj na `OnWorldPermissionsChanged`. Szczegóły opisują [Uprawnienia świata](world-permissions.md). |
| `only https protocol is allowed in http api` | Żądanie uprawnień świata obejmowało adres, który nie używa HTTPS. | Podaj wyłącznie adresy `https://`. |
| `WasmVM threw a trap exception:` | Podczas tworzenia lub wczytywania komponentu skryptu wystąpiła pułapka WASM. Gra oznacza maszynę wirtualną jako zatrzymaną wskutek awarii i nie przekazuje jej kolejnych zdarzeń. | Sprawdź treść komunikatu. Ogranicz pracę w `Awake`, `Start` i inicjalizatorach pól oraz przechwytuj w nich wyjątki. |
| `TrapException` | Pułapka WASM podczas obsługi zdarzenia. Wywołanie przekroczyło [budżet czasu obliczeń](limits.md#compute-budget), wystąpił nieobsłużony wyjątek w module WASM albo moduł wykonał niedozwoloną operację dostępu do pamięci. Maszyna wirtualna działa dalej, więc błąd może wystąpić ponownie. | Podziel kosztowne operacje między kilka klatek i przechwytuj wyjątki, których można się spodziewać. |
| `WasmInvalidHandleException` z tekstem `is stale` | Skrypt odwołał się do zniszczonego obiektu. | Przed użyciem zapisanej referencji sprawdź obiekt za pomocą `obj.IsDestroyed()`. |
| `InvalidOperationException` z tekstem `capped at 1000`, `must be a finite number`, `Uninitialized texture creation is not allowed`, `Texture dimensions are out of range` lub `Global shader properties must use an id` | Argument wywołania narusza warunki sprawdzane przez zabezpieczenie. | Przekaż argumenty zgodne z [ograniczeniami narzucanymi przez zabezpieczenia](limits.md#guards). |
| `NotImplementedException` | Powiązanie jest dostępne, ale ten build gry nie zawiera jego implementacji. | Zastosuj inne rozwiązanie, korzystając z dokumentacji [funkcji hosta CVR](api/cvr-bindings.md). |
| `Purposely crashing the WasmVM.` | Skrypt wywołał metodę `WasmUtils.CrashVM()`. | Wpis jest oczekiwany, jeśli skrypt wykonał wywołanie celowo. |
| `No WasmBehaviour Exists With Id:` | W module nie ma komponentu skryptu wskazanego przez zawartość. Zwykle oznacza to, że moduł jest starszy od sceny. | Zbuduj zawartość ponownie, aby moduł odpowiadał zawartości. |
| `Destroying the wrapper.` | Host usunął instancję obiektu ze skryptami, ponieważ nie udało się jej utworzyć. | Przeczytaj treść wyjątku w kolejnym wpisie. |
| `Failed to stub unresolved import` | Host nie zdołał podstawić pustej implementacji za funkcję importowaną przez moduł. | Zbuduj zawartość ponownie za pomocą aktualnego CCK. |
| `Failed to load cached Wasm module` lub `Failed to cache Wasm module for asset` | Awarii uległa tylko pamięć podręczna modułu, dlatego gra kompiluje go bezpośrednio z pakietu zawartości. | Jeśli to jedyny objaw, wpis nie wymaga działania. |
| `[Outbound] Dropped` | W trakcie wysyłania partii wiadomości sieciowych wystąpił wyjątek, wskutek czego wiadomości utracono. | Ogranicz liczbę wysyłanych wiadomości. Szczegóły opisuje [Komunikacja sieciowa](networking.md). |

Nie każdy problem ma odpowiednik w logu. Wywołanie funkcji dostępnej tylko w światach nie daje efektu w propie ani avatarze, a gra bez komunikatu odrzuca wiadomości sieciowe większe niż 8113 bajtów lub niemieszczące się w kolejce o limicie 256 KB. UnityEvent nie wywoła też metody bez atrybutu `[ExternallyVisible]`. W tych przypadkach diagnostyka opiera się wyłącznie na walidatorze i oznaczonych znacznikami wpisach `Debug.Log` ze skryptu.

## Procedury dla asystentów AI [#for-ai-assistants]

Przy pisaniu skryptów do ChilloutVR na zlecenie użytkownika asystent AI powinien za każdym razem wykonać poniższe kroki.

1. Zapytaj, czy skrypt ma działać w świecie, propie czy avatarze, albo ustal to na podstawie kontekstu. Od typu zawartości zależy dostępność API.
2. Korzystaj wyłącznie z udokumentowanych powiązań. Każdą składową CVR i Unity sprawdź w [przeglądarce powiązań](api/bindings-surface.mdx), w wykazie [funkcji hosta CVR](api/cvr-bindings.md) lub w walidatorze. Używaj wyłącznie istniejących API, przeciążeń i metod pomocniczych.
3. Jeśli cvr.wiki jest dostępna, sprawdź skrypt narzędziem `validate_script` na serwerze MCP pod adresem `https://cvr.wiki/api/mcp` lub wyślij żądanie `POST https://cvr.wiki/api/validate` z nagłówkiem `User-Agent` podającym nazwę klienta. Ustaw w `target` ustalony typ zawartości, a skrypty odwołujące się do siebie prześlij razem w `files`. Popraw każdy problem o poziomie ważności „błąd” i ponawiaj walidację, aż `success` będzie mieć wartość prawdziwą. Jeśli `compiler` ma wartość `unavailable`, poinformuj, że kompilacja C# nie została sprawdzona.
4. Jeśli cvr.wiki jest niedostępna, zakończ próby połączenia. Wiele środowisk izolowanych dla AI pozwala łączyć się tylko z witrynami z listy dozwolonych, więc żądanie może zostać odrzucone, zanim opuści środowisko. Przekaż użytkownikowi skrypt i poproś o wklejenie go do [walidatora skryptów](validator.mdx), a następnie o przesłanie zgłoszonych błędów. W claude.ai użytkownik może też dodać `cvr.wiki` do listy dozwolonych domen w ustawieniach lub skonfigurować `https://cvr.wiki/api/mcp` jako własny konektor.
5. Przejrzyj również ostrzeżenia. Kody `CVR0101`, `CVR0102` i `CVR0103` oznaczają, że skrypt przechodzi kompilację, lecz w którymś typie zawartości nie daje efektu lub zgłasza błąd. Z kolei `CVR0018` i `CVR0021` wskazują brak `[ExternallyVisible]`.
6. Na podstawie `summary` poinformuj użytkownika, w których typach zawartości działa skrypt i czego wymaga w panelu Inspector (konfiguracji wywołań UnityEvent, `includedScripts` lub uprawnień świata).

Jeśli użytkownik zgłasza, że skrypt przechodzi kompilację, lecz nie działa w grze, poproś o log, aby ustalić przyczynę na podstawie komunikatów.

1. Zapytaj, w jakim typie zawartości działa skrypt (świat, prop czy avatar) i czy użytkownik jest właścicielem tej zawartości, czyli na przykład przywołał propa lub przesłał świat. Ustal też, jakiego efektu oczekiwał i co wydarzyło się w grze.
2. Przekaż użytkownikowi poniższą instrukcję zebrania logu.
3. Poszukaj w logu wpisów z [tabeli powyżej](#log-lines-to-search-for), znaczników komunikatów `Debug.Log` oraz nazw klas i metod sprawdzanego skryptu.
4. Jeśli log nie zawiera wskazówek, dodaj oznaczone znacznikami wpisy `Debug.Log` przed problematycznym fragmentem kodu i po nim. Sprawdź skrypt ponownie w walidatorze i poproś o nowy log.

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

Pomyślna kompilacja nie wystarcza do potwierdzenia działania skryptu, ponieważ walidator nie widzi sceny, konfiguracji wywołań w panelu Inspector ani innych graczy. Polecaj wyłącznie API dostępne w przeglądarce powiązań lub w walidatorze, a w odpowiedzi dla użytkownika przytaczaj tylko wpisy związane z problemem.

## Powiązane strony [#related]

Strona [Walidator skryptów](validator.mdx) zawiera edytor i dokumentację jego API. [Rozwiązywanie problemów](troubleshooting.md) porządkuje typowe problemy według objawów, a [Proces budowania](build-pipeline.md) omawia poszczególne etapy budowania. Reguły działania gry, do których odnoszą się komunikaty w logu, opisują strony [Limity](limits.md), [Uprawnienia i kontrola dostępu](permissions.md), [Cykl życia skryptu](runtime-lifecycle.md) i [Komunikacja sieciowa](networking.md). Instrukcje dla narzędzi AI zawiera strona [Pisanie skryptów z pomocą AI](ai-assisted-authoring.md).
