---
title: Budowanie
description: "Budowanie WASM przez Build & Test lub Build & Upload: instalacja przy pierwszym budowaniu, odczyt błędów budowania oraz buildy Debug i Release."
tags: [wasm, build]
source: "WasmBuildUtility (Assembly-CSharp-Editor.dll)"
sourceHash: "6bd203f7a9c0"
---

CCK kompiluje skrypty przy każdym budowaniu świata, propa lub avatara, zarówno po wybraniu Build & Test, jak i Build & Upload w panelu CCK. Na tej stronie opisano przetwarzanie skryptów podczas budowania, instalację przy pierwszym uruchomieniu tego procesu, odczytywanie błędów oraz ustawienia komponentu CCK Wasm Project Descriptor.

## Przebieg budowania [#what-happens-when-you-build]

CCK pracuje na kopii zawartości, więc skrypty i ustawienia na scenie pozostają bez zmian.

1. CCK zbiera wszystkie komponenty skryptów w zawartości, zarówno na aktywnych, jak i nieaktywnych obiektach, oraz skrypty z listy Included Scripts w deskryptorze projektu.
2. Następnie zapisuje wartości pól każdego skryptu ustawione w panelu Inspector (patrz [Serializacja](serialization.md)) i przepina wywołania UnityEvent skierowane do skryptów (patrz [Wywoływanie skryptów ze zdarzeń Unity](unity-events-rewiring.md)).
3. Instaluje brakujące lub nieaktualne narzędzia budowania.
4. Kompiluje wszystkie zebrane pliki skryptów razem do jednego modułu. Na pasku postępu pojawiają się komunikaty "Compiling Wasm" i "Compiling Scripts".
5. Importuje wynik jako `Assets/WasmModule.wasm` ("Importing Compiled Wasm Module") i pakuje go wraz z zawartością.

W przypadku zawartości bez skryptów CCK pomija kompilację. Po udanym budowaniu Build & Test uruchamia grę ChilloutVR z zawartością wczytaną lokalnie, a Build & Upload rozpoczyna przesyłanie.

## Pierwsze budowanie [#the-first-build]

Podczas pierwszego budowania na danym komputerze CCK pobiera trzy narzędzia do folderu CVRBuildTools. Kolejne buildy korzystają z już pobranych narzędzi.

| Folder | Zawartość | Źródło pobierania |
| --- | --- | --- |
| `local-dotnet` | .NET SDK 10.0.100-preview.5.25277.114, kompilator | `dot.net` |
| `wasi-sdk` | WASI SDK 25.0, narzędzia kompilacji WebAssembly | `github.com` |
| `CCKWasmModule` | Moduł WASM CCK 0.0.86, zawierający API Unity i CVR, względem którego kompilowane są skrypty | `files.chilloutvr.net` |

W Windows jest to folder `%LOCALAPPDATA%\ChilloutVR\CVRBuildTools`, a w Linuksie `~/.local/share/ChilloutVR/CVRBuildTools`. Podczas pobierania na pasku postępu pojawiają się komunikaty "Installing .NET SDK", "Installing WASI SDK" i "Installing CCK Wasm Module". Przy pierwszej kompilacji pobierane są również pakiety kompilatora. Kompilator WebAssembly pochodzi ze źródła `dotnet-experimental` firmy Microsoft na `pkgs.dev.azure.com`, a pozostałe pakiety z `nuget.org`. Pierwsze budowanie trwa więc kilka minut i wymaga połączenia z internetem umożliwiającego dostęp do obu źródeł. Gdy aktualizacja CCK wprowadza nowsze wymagane wersje narzędzi, następny build pobiera je ponownie. CCK instaluje narzędzia tylko w edytorze Unity działającym w Windows lub Linuksie.

Jeśli instalacja się nie powiedzie, w panelu Console pojawia się komunikat `Failed to install .NET SDK 10.0.100-preview.5.25277.114`, `Failed to install WASI SDK 25.0` lub `Failed to install latest CCK Wasm Module` wraz z przyczyną błędu. Sprawdź, czy edytor ma dostęp do wymienionych wyżej serwerów, usuń folder niepoprawnie zainstalowanego narzędzia z CVRBuildTools i ponów budowanie. Jeśli pierwsza kompilacja kończy się błędem podczas przywracania pakietów, sprawdź również dostęp edytora do `pkgs.dev.azure.com` oraz `nuget.org`.

## Komunikaty o błędach budowania [#where-build-errors-appear]

Błędy kompilatora pojawiają się w panelu Console w Unity jako czerwone wiersze, po jednym dla każdego problemu, w następującej postaci.

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code 1.
```

Fragment przed `: error` wskazuje plik, numer wiersza i kolumnę. Dalej znajduje się kod błędu i komunikat. Budowanie kończy się następnie wyjątkiem `WasmCompilationException`, który powtarza wyjście kompilatora, oraz oknem "Script Compilation Failed" zawierającym jedynie tekst "Check logs for more info". Przewiń więc zawsze log w górę do czerwonych wierszy. Żółte wiersze z ostrzeżeniami nie przerywają budowania.

Unity również kompiluje skrypty, korzystając z pełnego API Unity. Kompilacja WASM korzysta z mniejszego modułu WASM CCK, więc kod akceptowany przez Unity może tutaj zgłaszać błędy, najczęściej `CS0103` lub `CS0246` dotyczące typu lub składowej niedostępnej w środowisku izolowanym. Niektóre błędy wskazują wygenerowane pliki, takie jak `Door.WasmBehaviour.g.cs`, lecz ich przyczyną są deklaracje w skrypcie, na przykład pole `public readonly` (`CS0192`) lub metoda obsługi zdarzenia oznaczona jako `private` w klasie bazowej (`CS0122`). Strona [Błędy kompilatora i debugowanie](errors-and-debugging.md) objaśnia najczęstsze kody błędów, a [walidator skryptów](validator.mdx) zgłasza te same błędy bez budowania w Unity.

Jeśli kompilacja się powiedzie, ale nie można zaimportować modułu, budowanie kończy się komunikatem `FileNotFoundException: Compiled wasm module Assets/WasmModule.wasm was not found or failed to import.`

## Konfiguracje Debug i Release [#debug-and-release-builds]

| Konfiguracja | Kiedy jest używana | Wynik |
| --- | --- | --- |
| Release | Build & Test oraz Build & Upload, jeśli opcja Enable Debugging jest wyłączona | Mniejszy i szybszy moduł. Tekst wyjątku nie zawiera śladu stosu. |
| Debug | Gdy w deskryptorze projektu włączono Enable Debugging oraz zawsze w trybie testowym CCK w edytorze | Większy i wolniejszy moduł. Logowane wyjątki zawierają wykaz wszystkich metod, przez które wyjątek przeszedł, wraz z nazwą pliku, numerem wiersza i treścią wykonywanej tam instrukcji. |

Build Debug zmienia jedno widoczne w kodzie zachowanie. Każdy wyjątek zgłoszony wewnątrz bloku `try` dociera do klauzul `catch` w postaci innego wyjątku, który zawiera pierwotny wyjątek jako `InnerException`. Klauzula określająca konkretny typ, na przykład `catch (FormatException)`, nigdy nie pasuje w buildzie Debug, a `Message` wyjątku opakowującego zawiera inny komunikat niż pierwotny. Przechwyć `Exception` i odczytaj `e.GetBaseException()`, które zwraca ten sam wyjątek w obu konfiguracjach (patrz [Działanie skryptów](architecture.md#when-your-script-throws)).

Włącz Enable Debugging na czas szukania przyczyny wyjątku i wyłącz ponownie przed przesłaniem zawartości.

## Refleksja [#reflection]

Podczas budowania usuwane są metadane refleksji, co zmniejsza rozmiar modułu. Z tego powodu `Type.GetType`, `GetMethod`, `Activator.CreateInstance` i podobne wywołania nie działają. Opcja Enable Reflection w deskryptorze projektu pozwala zachować metadane kosztem znacznie większego modułu.

## Deskryptor projektu [#project-descriptor]

Komponent CCK Wasm Project Descriptor jest opcjonalny. Aby skorzystać z jego ustawień, dodaj go do obiektu głównego zawartości, czyli obiektu z komponentem CVR World, CVR Spawnable lub CVR Avatar, za pomocą Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor. Deskryptor pozostaje w edytorze i nie jest przesyłany do gry.

| Pole | Działanie |
| --- | --- |
| Enable Debugging | Buduje moduł w konfiguracji Debug (opis powyżej). |
| Enable Reflection | Zachowuje metadane refleksji w module. |
| Included Scripts | Pliki skryptów kompilowane do modułu, nawet jeśli żaden obiekt w zawartości ich nie zawiera. Każdy wpis ma pole wyboru umożliwiające jego wyłączenie. |
| Project Defines | Dodatkowe symbole preprocesora dla `#if`, każdy z osobnym polem wyboru. |
| External Project Path | Folder z własnym projektem C#, który ma zostać zbudowany w miejsce wygenerowanego projektu (opis poniżej). |

Użyj Included Scripts dla klas pomocniczych, które nie są komponentami. W obecnym buildzie gry dodawanie własnych klas skryptów podczas działania za pomocą `AddComponent<T>()` zgłasza wyjątek, więc takie skrypty umieść na obiektach. Aby szybko dodać skrypty do listy, zaznacz je w oknie Project i wybierz Assets > ChilloutVR > Add To Wasm Project Descriptor, a następnie wskaż zawartość. CCK doda brakujący deskryptor.

CCK usuwa z Project Defines wszystkie znaki poza literami, cyframi i podkreśleniami. Rozpoczynaj każdy symbol od litery lub podkreślenia. Jeśli CCK musi usunąć znaki z początku, w obecnej wersji usuwa również tyle samo znaków z końca. Symbole typu zawartości dodawane automatycznie podczas budowania wymieniono w sekcji [Symbole preprocesora](authoring.md#compile-defines).

## Ścieżka do projektu zewnętrznego [#external-project-path]

Ustaw External Project Path, aby korzystać z pakietów NuGet lub własnego układu projektu. CCK uruchamia wtedy `dotnet publish` w tym folderze zamiast generować projekt. Nie dodaje do niego skryptów ze sceny. Przywracanie pakietów korzysta z ustawień NuGet własnego projektu oraz dwóch źródeł dodawanych przez `WasmModule.props`, czyli `nuget.org` i źródła `dotnet-experimental` na `pkgs.dev.azure.com`. Przed każdym budowaniem CCK zapisuje w folderze plik `UnityEventRegister.cs`, a po jego zakończeniu oczekuje modułu pod ścieżką `Assets/WasmModule.wasm` w projekcie Unity.

Projekt musi więc importować plik `WasmModule.props` z modułu WASM CCK, zachować nazwę zestawu `WasmModule`, ustawiać `WasmOutputPath` na folder `Assets` projektu Unity, samodzielnie definiować symbol typu zawartości i kompilować `UnityEventRegister.cs` wraz z dokładnie tymi klasami skryptów, których używa zawartość. Proces budowania numeruje klasy skryptów według nazw, więc dodatkowa klasa `WasmBehaviour`, której zawartość nie używa, powoduje utworzenie niewłaściwych skryptów w grze.

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <WasmOutputPath>{your Unity project}/Assets/</WasmOutputPath>
    <DefineConstants>CVR_SCRIPTING_CONTEXT_WORLD</DefineConstants>
  </PropertyGroup>
  <ItemGroup>
    <Compile Include="{your Unity project}/Assets/Scripts/World/*.cs" />
    <PackageReference Include="{package}" Version="{version}" />
  </ItemGroup>
  <Import Project="{CVRBuildTools}/CCKWasmModule/WasmModule.props" />
</Project>
```

Przycisk Generate Project otwiera wybór folderu i zapisuje w nim początkowy plik `WasmModule.csproj` z ustawioną już ścieżką wyjściową i importem, włączoną refleksją, bez symbolu typu zawartości i bez listy skryptów. Projekt bez listy skryptów kompiluje każdy plik `.cs` w swoim folderze, w tym `UnityEventRegister.cs`.

## Verbose Wasm Build [#verbose-wasm-build]

Na karcie Settings w panelu CCK znajduje się przełącznik Verbose Wasm Build. Po jego włączeniu każdy wiersz wyjścia kompilatora trafia do panelu Console, a kompilator zapisuje binarny log budowania (`msbuild.binlog`) w folderze projektu. Wygenerowany projekt znajduje się w katalogu `Library/CCKWasmBuilds/` wewnątrz projektu Unity, w folderze nazwanym identyfikatorem nadanym przez CCK danej zawartości.

## Wyniki budowania [#build-output]

| Plik wyjściowy | Uwagi |
| --- | --- |
| `Assets/WasmModule.wasm` | Moduł ostatnio zbudowanej zawartości. Każdy build go nadpisuje, więc nie edytuj go ani nie przechowuj w systemie kontroli wersji. |
| `Library/CCKWasmBuilds/<id>/WasmModule.csproj` | Wygenerowany projekt. CCK zapisuje go ponownie tylko po zmianie treści. |
| `Library/CCKWasmBuilds/<id>/UnityEventRegister.cs` | Plik generowany z pól UnityEvent w skryptach. CCK zapisuje go ponownie tylko po zmianie treści. |

## Powiązane strony [#related]

Strona [Pisanie skryptów](authoring.md) opisuje tworzenie skryptów, [Błędy kompilatora i debugowanie](errors-and-debugging.md) omawia wszystkie kody błędów i log gry, a [Rozwiązywanie problemów](troubleshooting.md) przedstawia typowe problemy przy pierwszym budowaniu.
