---
title: Proces budowania modułu WASM
description: Budowanie modułu .wasm ze skryptów C# w CCK przy użyciu NativeAOT z testowej wersji .NET 10, WASI SDK 25 i modułu WASM CCK 0.0.86.
tags: [wasm, build]
source: "WasmBuildUtility (Assembly-CSharp-Editor.dll)"
sourceHash: "89994f09ee9f"
---

Przy każdym budowaniu avatara, propa lub świata w CCK procesor `WasmBuildProcessor` zbiera komponenty `WasmBehaviour` oraz skrypty wskazane w `CCKWasmProjectDescriptor.includedScripts`, po czym generuje `WasmModule.csproj` i uruchamia dla niego `dotnet publish`. Powstały plik `Assets/WasmModule.wasm` zapisuje w komponencie `WasmVMAnchor` na obiekcie głównym. Gdy narzędzia kompilacji są potrzebne po raz pierwszy, CCK pobiera testową wersję .NET 10 SDK, WASI SDK 25 oraz moduł WASM CCK 0.0.86 do katalogu `ChilloutVR/CVRBuildTools/` w lokalnym katalogu danych aplikacji.

## Wymagane wersje narzędzi [#pinned-tool-versions]

Wymagane wersje poszczególnych narzędzi określają stałe zdefiniowane w `WasmBuildUtility`.

```csharp
private const string DotnetVersion          = "10.0.100-preview.5.25277.114";
private const string WasiVersion            = "25.0";
private const string CCKWasmModuleVersion   = "0.0.86";
```

| Narzędzie | Zastosowanie |
|------|------|
| .NET SDK 10.0.100-preview | Kompilator NativeAOT (ILC) generujący kod dla WASI/WASM. |
| WASI SDK 25.0 | Zestaw narzędzi kompilacji `clang`/`wasm-ld`. |
| Moduł WASM CCK 0.0.86 (CCK 4.0.3-Preview.2-WASM) | Plik `WasmModule.props` oraz biblioteki warstwy pośredniej używane do kompilacji skryptów. |

## Katalog instalacji narzędzi [#tool-install-location]

CCK instaluje narzędzia w podkatalogu `ChilloutVR/CVRBuildTools/` katalogu `Environment.SpecialFolder.LocalApplicationData`, któremu w systemie Windows odpowiada `%LOCALAPPDATA%`.

```text
CVRBuildTools
  local-dotnet       dotnet SDK 10 preview
  wasi-sdk           clang and sysroot, version pinned in .version
  CCKWasmModule      WasmModule.props and shim assemblies, version pinned in .version
```

Metody `EnsureDotnetInstalled`, `EnsureWasiInstalled` i `EnsureCCKWasmModuleInstalled` w `WasmBuildUtility` sprawdzają, czy zainstalowano wymagane wersje, a w razie rozbieżności pobierają właściwą wersję danego narzędzia. .NET SDK dla x64 instaluje oficjalny skrypt `dotnet-install.ps1` lub `dotnet-install.sh`. Pakiet WASI SDK pochodzi z wydań publikowanych w `github.com/WebAssembly/wasi-sdk`, a moduł WASM CCK z archiwum `release-0.0.86.zip` udostępnionego w `files.chilloutvr.net/wasm_module/`. Przy włączonym ustawieniu edytora `UseDevWasmModule` CCK pomija pobieranie modułu, a plik csproj importuje `CCKWasmModule-dev`.

## Generowanie pliku csproj [#generated-csproj]

W standardowym procesie budowania, gdy pole `externalProjectPath` jest puste, metoda `WasmBuildUtility.GenerateCsproj` zapisuje poniższy plik projektu.

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <WasmOutputPath>{Unity Application.dataPath}/</WasmOutputPath>
    <DefineConstants>CVR_SCRIPTING_CONTEXT_{AVATAR|PROP|WORLD};{custom defines}</DefineConstants>
    <!-- Added only if enableReflection == false on the descriptor: -->
    <IlcDisableReflection>true</IlcDisableReflection>
  </PropertyGroup>

  <ItemGroup>
    <Compile Include="{absolute path 1}" />
    <Compile Include="{absolute path 2}" />
    <!-- ... one line per script path collected ... -->
  </ItemGroup>

  <Import Project="{CVRBuildTools/CCKWasmModule[-dev]}/WasmModule.props" />
</Project>
```

Większość ustawień wczytywanych jest z importowanego pliku `WasmModule.props`, który określa platformę docelową .NET i identyfikator środowiska uruchomieniowego (RID) dla WASI/WASM, biblioteki warstwy pośredniej udostępniające typy Unity i API CVR, opcje ILC oraz ścieżkę wyjściową `{WasmOutputPath}WasmModule.wasm`.

## Wyszukiwanie i budowanie skryptów [#script-discovery]

Metoda `WasmBuildProcessor.BuildScripts` uruchamia się przy `OnPreProcess{Avatar|Spawnable|World}`. Poniższe kroki przedstawiają algorytm wykonywany automatycznie przez procesor.

1. Przejrzyj wszystkie komponenty `WasmBehaviour` w bieżącej hierarchii. Dla każdego z nich dołącz ścieżkę źródłowego `MonoScript` do zestawu plików do kompilacji i wstaw w to samo miejsce komponent `WasmRuntimeBehaviour` za pomocą `CCKCommonTools.AddComponentInPlace`, kopiując stan `enabled` oraz zserializowane dane pól. Usuń pierwotny komponent dopiero po przepisaniu odwołań i przepięciu wywołań zdarzeń UnityEvent.
2. Przejrzyj `CCKWasmProjectDescriptor.includedScripts` i dołącz ścieżkę pliku każdego `MonoScript`, pomijając typy abstrakcyjne oraz typy, które nie dziedziczą po `WasmBehaviour`.
3. Zbadaj przez refleksję każdy zebrany typ. Dla każdej flagi typu wyliczeniowego `UnityEvents` metoda `ScanForUnityEvents` szuka metody o nazwie zgodnej z nazwą flagi i ustawia odpowiedni bit, jeśli ją znajdzie. Metoda `ScanForGameEvents` działa tak samo dla `GameEvents`. Zapisz wynik w `WasmBehaviourInfo { behaviourId, definedEvents, definedGameEvents }`.
4. Posortuj klasy według wartości zwracanej przez `WasmBuildUtility.GetHash` (skrót FNV-1a nazwy klasy) i ponumeruj je od zera. Indeks na tej liście to `behaviourId`.
5. Wygeneruj `UnityEventRegister.cs` na podstawie `UnityEventSerializationContext` i zapisz go obok pliku csproj. Wygenerowany kod rejestruje wszystkie znalezione na scenie metody trwale przypisane do zdarzeń.
6. Uruchom `dotnet publish -c Release`, a przy debugowaniu lub w trybie Play Mode użyj `-c Debug`. W przypadku wygenerowanego projektu dodaj argument `--source https://api.nuget.org/v3/index.json`. Odczytaj wiersz po wierszu standardowe wyjście i standardowe wyjście błędów. Wiersze zawierające `: warning ` zapisz przez `Debug.LogWarning`, a wiersze z `: error ` przez `Debug.LogError`. Przy włączonym szczegółowym logowaniu budowania zapisz pozostałe wiersze przez `Debug.Log`. Jeśli pojawi się wiersz z błędem lub proces zwróci niezerowy kod zakończenia, przerwij budowanie, zgłaszając `WasmCompilationException`.
7. Zaimportuj plik `Assets/WasmModule.wasm`, zgłaszając `FileNotFoundException`, jeśli pliku brakuje lub import się nie powiedzie. Jeśli obiekt główny nie ma komponentu `WasmVMAnchor`, dodaj go. Ustaw `moduleAsset`, `behaviourInfos`, sumę flag ze wszystkich `definedGameEvents` oraz `bindingVersion` (`WasmBuildProcessor.CurrentBindingInterfaceVersion`, obecnie `1`).

Jeśli procesor nie znajdzie żadnej ścieżki do skryptu, kończy pracę przed kompilacją, a zawartość trafia do gry bez modułu.

## Katalog projektu [#project-directory]

Gdy nie ma projektu zewnętrznego, CCK umieszcza wygenerowany projekt w katalogu `Library/CCKWasmBuilds/{localEditorIdentifier}/` wewnątrz projektu Unity. Plik csproj i plik `UnityEventRegister.cs` zapisuje ponownie tylko po zmianie treści, dzięki czemu przy budowaniu bez zmian można wykorzystać wyniki z poprzedniego buildu.

## Moduły propów i avatarów [#prop-and-avatar-modules]

Proces budowania przebiega tak samo dla wszystkich typów zawartości z wyjątkiem symbolu preprocesora `CVR_SCRIPTING_CONTEXT_*`. Dopiero przy wczytywaniu moduły światów korzystają z linkera świata, a moduły propów i avatarów z linkera propa. Moduł propa lub avatara można zbudować i wczytać nawet wtedy, gdy wywołuje API dostępne tylko w światach. Takie wywołania nie przynoszą jednak żadnego skutku. Działanie obu linkerów opisuje [sekcja o linkerach na stronie Architektura](architecture.md#two-linkers-world-and-prop).

## Ścieżka do projektu zewnętrznego [#external-project-path]

Jeśli pole `CCKWasmProjectDescriptor.externalProjectPath` zawiera ścieżkę, CCK pomija generowanie pliku csproj i uruchamia `dotnet publish` bezpośrednio dla wskazanego projektu. To rozwiązanie pozwala korzystać z pakietów NuGet, zachować własny układ katalogów lub używać projektu modułu WASM w narzędziach działających poza Unity. Aby dodać pakiety NuGet, wpisz samodzielnie odpowiednie deklaracje `<PackageReference>`. Przy publikowaniu projektu zewnętrznego CCK pomija argument `--source`, więc pakiety są pobierane ze źródeł wskazanych w konfiguracji NuGet tego projektu. Wygenerowany projekt zawsze pobiera pakiety z nuget.org.

Zanim CCK uruchomi `dotnet`, usuwa zmienną `MSBuildSDKsPath` ze środowiska dziedziczonego po edytorze. Ścieżka do SDK ustawiona poza edytorem nie może więc skierować procesu budowania do innej instalacji.

## Konfiguracje Debug i Release [#debug-vs-release]

| Konfiguracja | Warunek | Polecenie | Wynik |
|---------------|------|---------|--------|
| Release | `enableDebugging == false` i wyłączony tryb Play Mode | `dotnet publish -c Release` | Mniejszy moduł `.wasm`, który działa szybciej i nie zawiera informacji debugowania. |
| Debug | `enableDebugging == true` lub aktywny tryb Play Mode | `dotnet publish -c Debug` | Większy moduł `.wasm` z sekcjami DWARF. Opcja Wasmtime `WithDebugInfo(true)` w konfiguracji `WasmManager` umożliwia odczyt śladów stosu. |

Po włączeniu `CCKEditorPrefs.WasmVerboseBuild` CCK dodaje do polecenia publikowania opcję `-bl` (log binarny) i zapisuje każdy wiersz wyjścia za pomocą `Debug.Log`.

## Refleksja [#reflection]

Plik csproj domyślnie zawiera ustawienie `<IlcDisableReflection>true</IlcDisableReflection>`, które nakazuje kompilatorowi ILC usunąć tabele metadanych refleksji. Dzięki temu moduł zajmuje mniej miejsca, ale kod korzystający z refleksji do badania typów przestaje działać. Po włączeniu `CCKWasmProjectDescriptor.enableReflection` CCK pomija tę właściwość i publikuje moduł z pełną obsługą refleksji, co znacznie zwiększa rozmiar pliku.

## Przepinanie wywołań zdarzeń Unity [#unity-event-rewiring]

W trakcie `BuildScripts` procesor sprawdza też wszystkie właściwości `SerializedProperty` typu `PersistentCall`, w których Unity zapisuje dane funkcji obsługi zdarzeń. Wywołania skierowane do instancji `WasmBehaviour` procesor przepina na zastępujący ją komponent `WasmRuntimeBehaviour`, przekazując nazwę metody jako ciąg znaków. Szczegóły opisuje strona [Przepinanie wywołań zdarzeń Unity](unity-events-rewiring.md).

## Wyniki budowania [#output]

| Wynik | Opis |
|--------|-------------|
| `Assets/WasmModule.wasm` | Plik binarny modułu. Ponieważ CCK generuje go przy każdym budowaniu, nie edytuj go ręcznie ani nie dodawaj do repozytorium. |
| Komponent `WasmVMAnchor` na głównym obiekcie GameObject | Wskazuje moduł używany przez grę i przechowuje metadane komponentów skryptu. |
| `{projectDirectory}/UnityEventRegister.cs` | Rejestruje metody trwale przypisane do zdarzeń UnityEvent. CCK zapisuje plik ponownie tylko po zmianie treści. |
| `{projectDirectory}/WasmModule.csproj` | CCK zapisuje plik ponownie tylko po zmianie treści. |

## Rozwiązywanie problemów [#common-issues]

Gdy pasek postępu zatrzymuje się na 50%, zwykle trwa pierwsza instalacja .NET SDK lub WASI SDK. Sprawdź komunikat przy pasku postępu. „Installing .NET SDK” oznacza, że pobieranie jeszcze trwa.

Błąd `error CS0103` w klasach `WasmModule` wynika z różnic między środowiskami kompilacji. Projekt csproj kompiluje kod za pomocą `Microsoft.NET.Sdk` zamiast kompilatora Unity, a typy takie jak `UnityEngine.Object` pochodzą z bibliotek warstwy pośredniej wskazanych w `WasmModule.props`. Jeśli kod odwołuje się do przestrzeni nazw, których te biblioteki nie udostępniają, kompilacja zakończy się błędem nawet wtedy, gdy ten sam kod kompiluje się w edytorze Unity.

Niektóre powiązania nadal zgłaszają wyjątek `NotImplementedException`. Należy do nich `Player.SetOriginPosition`, a pozostałe wymienia strona [Funkcje hosta CVR](api/cvr-bindings.md). Jeśli wywołanie przechodzi kompilację, ale w propie lub avatarze nie daje żadnego efektu, dana funkcja API jest dostępna tylko w światach. Jej dostępność można potwierdzić w [wykazie powiązań](api/bindings-surface.mdx).

## Powiązane strony [#related]

Strona [Pisanie skryptów](authoring.md) opisuje tworzenie skryptów, [Cykl życia modułu](runtime-lifecycle.md) przedstawia działanie modułu po zbudowaniu, a [Limity](limits.md) wyjaśniają, co dzieje się, gdy wywołanie trwa zbyt długo.
