---
title: Proces kompilacji
description: Jak CCK kompiluje skrypty C# do modułu .wasm przy użyciu NativeAOT z wersji zapoznawczej .NET 10, WASI SDK 25 i modułu WASM CCK 0.0.86.
tags: [wasm, build]
source: "WasmBuildUtility (Assembly-CSharp-Editor.dll)"
sourceHash: "89994f09ee9f"
---

Za każdym razem, gdy kompilujesz awatar, rekwizyt lub świat w CCK, `WasmBuildProcessor` zbiera wszystkie komponenty `WasmBehaviour` i skrypty z `CCKWasmProjectDescriptor.includedScripts`, generuje `WasmModule.csproj` i uruchamia dla niego `dotnet publish`. Wynikowy plik `Assets/WasmModule.wasm` trafia do komponentu `WasmVMAnchor` na głównym obiekcie. Przy pierwszym użyciu CCK pobiera narzędzia kompilacji (wersję zapoznawczą .NET 10 SDK, WASI SDK 25 i moduł WASM CCK 0.0.86) do `ChilloutVR/CVRBuildTools/` w lokalnym folderze danych aplikacji.

## Wymagane wersje narzędzi

Numery wersji są zapisane jako stałe w `WasmBuildUtility`.

```csharp
private const string DotnetVersion          = "10.0.100-preview.5.25277.114";
private const string WasiVersion            = "25.0";
private const string CCKWasmModuleVersion   = "0.0.86";
```

| Narzędzie | Rola |
|------|------|
| .NET SDK 10.0.100-preview | Kompilator NativeAOT (ILC) dla WASI/WASM. |
| WASI SDK 25.0 | Narzędzia kompilacji `clang`/`wasm-ld`. |
| Moduł WASM CCK 0.0.86 (CCK 4.0.3-Preview.2-WASM) | `WasmModule.props` i biblioteki warstwy pośredniej, z których korzysta kompilator skryptów. |

## Folder instalacji narzędzi

Narzędzia trafiają do `ChilloutVR/CVRBuildTools/` w folderze `Environment.SpecialFolder.LocalApplicationData`, czyli `%LOCALAPPDATA%` w Windows.

```text
CVRBuildTools
  local-dotnet       dotnet SDK 10 preview
  wasi-sdk           clang and sysroot, version pinned in .version
  CCKWasmModule      WasmModule.props and shim assemblies, version pinned in .version
```

Metody `EnsureDotnetInstalled`, `EnsureWasiInstalled` i `EnsureCCKWasmModuleInstalled` w `WasmBuildUtility` sprawdzają zainstalowane wersje. Gdy któraś się różni, pobierają wymaganą wersję. Oficjalny skrypt `dotnet-install.ps1` lub `dotnet-install.sh` pobiera .NET SDK dla x64. WASI SDK pochodzi z wydań w `github.com/WebAssembly/wasi-sdk`, a moduł WASM CCK z archiwum `release-0.0.86.zip` w `files.chilloutvr.net/wasm_module/`. Jeśli w ustawieniach edytora włączysz `UseDevWasmModule`, CCK pominie pobieranie modułu, a plik csproj zaimportuje `CCKWasmModule-dev`.

## Generowany plik csproj

Przy standardowej kompilacji, gdy `externalProjectPath` jest puste, `WasmBuildUtility.GenerateCsproj` zapisuje taki plik projektu.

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

Większość konfiguracji pochodzi z importowanego pliku `WasmModule.props`. Określa on docelowy framework i RID dla WASI/WASM, biblioteki warstwy pośredniej dla typów Unity i API CVR, opcje ILC oraz ścieżkę wyjściową `{WasmOutputPath}WasmModule.wasm`.

## Wyszukiwanie skryptów

`WasmBuildProcessor.BuildScripts` uruchamia się przy `OnPreProcess{Avatar|Spawnable|World}` i wykonuje poniższe kroki.

1. Przegląda wszystkie komponenty `WasmBehaviour` w bieżącej hierarchii. Dodaje ścieżkę źródłowego `MonoScript` do zestawu plików do kompilacji i wstawia na miejsce komponentu `WasmRuntimeBehaviour` za pomocą `CCKCommonTools.AddComponentInPlace`, kopiując `enabled` i dane zserializowanych pól. Po przepisaniu odwołań i zdarzeń UnityEvent usuwa pierwotny komponent.
2. Przegląda `CCKWasmProjectDescriptor.includedScripts` i dodaje ścieżkę pliku każdego `MonoScript`. Pomija typy abstrakcyjne i typy, które nie dziedziczą po `WasmBehaviour`.
3. Sprawdza każdy zebrany typ przez refleksję. Dla każdej flagi typu wyliczeniowego `UnityEvents` metoda `ScanForUnityEvents` szuka metody o odpowiadającej jej nazwie i ustawia bit, jeśli ją znajdzie. `ScanForGameEvents` robi to samo dla `GameEvents`. Wynik trafia do `WasmBehaviourInfo { behaviourId, definedEvents, definedGameEvents }`.
4. Sortuje klasy według `WasmBuildUtility.GetHash` (skrót FNV-1a nazwy klasy) i numeruje je od 0. Indeks klasy staje się jej `behaviourId`.
5. Generuje `UnityEventRegister.cs` na podstawie `UnityEventSerializationContext` i zapisuje go obok pliku csproj. Wygenerowany kod rejestruje wszystkie metody trwale przypisane do zdarzeń znalezione na scenie.
6. Uruchamia `dotnet publish -c Release` lub używa `-c Debug` podczas debugowania albo w Play Mode. Dla wygenerowanego projektu dodaje `--source https://api.nuget.org/v3/index.json`. Czyta standardowe wyjście i standardowy strumień błędów wiersz po wierszu. Zapisuje wiersze zawierające `: warning ` przez `Debug.LogWarning`, a te z `: error ` przez `Debug.LogError`. Przy włączonym szczegółowym logowaniu kompilacji zapisuje pozostałe wiersze przez `Debug.Log`. Wiersz błędu lub niezerowy kod zakończenia przerywa kompilację z wyjątkiem `WasmCompilationException`.
7. Importuje wynikowy `Assets/WasmModule.wasm` (gdy pliku brakuje lub import się nie powiedzie, kompilacja zgłasza wyjątek `FileNotFoundException`), dodaje `WasmVMAnchor` do głównego obiektu, jeśli jeszcze go tam nie ma, i ustawia `moduleAsset`, `behaviourInfos`, sumę flag ze wszystkich `definedGameEvents` oraz `bindingVersion` (`WasmBuildProcessor.CurrentBindingInterfaceVersion`, obecnie `1`).

Jeśli procesor nie znajdzie żadnej ścieżki skryptu, pominie kompilację, a zawartość trafi do gry bez modułu.

## Katalog projektu

Gdy kompilujesz bez zewnętrznego projektu, wygenerowane pliki trafiają do `Library/CCKWasmBuilds/{localEditorIdentifier}/` w twoim projekcie Unity. CCK zapisuje plik csproj i `UnityEventRegister.cs` ponownie tylko wtedy, gdy zmieni się ich treść. Dzięki temu przy kolejnej kompilacji można wykorzystać wyniki z poprzedniej.

## Moduły rekwizytów i awatarów

Poza symbolem preprocesora `CVR_SCRIPTING_CONTEXT_*` proces jest taki sam dla każdego typu zawartości. Różnica pojawia się przy wczytywaniu. Moduły światów korzystają z linkera światów, a moduły rekwizytów i awatarów z linkera rekwizytów. Moduł rekwizytu lub awatara, który używa API dostępnego tylko dla światów, skompiluje się i wczyta, ale te wywołania nic nie zrobią. Działanie obu linkerów opisuje [sekcja o dwóch linkerach na stronie Architektura](architecture.md#two-linkers-world-and-prop).

## Ścieżka zewnętrznego projektu

Jeśli ustawisz `CCKWasmProjectDescriptor.externalProjectPath`, CCK pominie generowanie pliku csproj i uruchomi `dotnet publish` dla twojego projektu. Skorzystaj z tej opcji, jeśli chcesz użyć pakietów NuGet (samodzielnie dodaj wpisy `<PackageReference>`), mieć własny układ folderów lub używać tego samego projektu modułu WASM także w narzędziach poza Unity. Przy publikowaniu własnego projektu CCK pomija argument `--source`, więc pakiety są pobierane ze źródeł wskazanych w twojej konfiguracji NuGet. Wygenerowany projekt zawsze pobiera je z nuget.org.

Przed uruchomieniem `dotnet` CCK usuwa zmienną `MSBuildSDKsPath` ze środowiska, które proces dziedziczy po edytorze. Dzięki temu ścieżka SDK ustawiona poza edytorem nie wpływa na kompilację.

## Konfiguracje Debug i Release

| Konfiguracja | Kiedy | Polecenie | Wynik |
|---------------|------|---------|--------|
| Release | `enableDebugging == false` i poza Play Mode | `dotnet publish -c Release` | Mniejszy i szybszy moduł `.wasm` bez informacji debugowania. |
| Debug | `enableDebugging == true` lub w Play Mode | `dotnet publish -c Debug` | Większy moduł `.wasm` z sekcjami DWARF. Ustawienie Wasmtime `WithDebugInfo(true)` w konfiguracji `WasmManager` pozwala odczytać ślady stosu. |

`CCKEditorPrefs.WasmVerboseBuild` dodaje `-bl` (log binarny) do polecenia publikowania i zapisuje każdy wiersz wyjścia przez `Debug.Log`.

## Refleksja

Domyślnie plik csproj ustawia `<IlcDisableReflection>true</IlcDisableReflection>`, przez co ILC usuwa tabele metadanych refleksji. Moduł zajmuje mniej miejsca, ale fragmenty kodu używające refleksji do sprawdzania typów przestają działać. Gdy włączysz `CCKWasmProjectDescriptor.enableReflection`, CCK pominie tę właściwość i opublikuje moduł z pełną obsługą refleksji. Plik będzie znacznie większy.

## Przepinanie zdarzeń Unity

Podczas `BuildScripts` procesor sprawdza też wszystkie `SerializedProperty` typu `PersistentCall`, czyli zserializowane dane procedur obsługi zdarzeń Unity. Każde wywołanie skierowane do instancji `WasmBehaviour` przepina na zastępujący ją komponent `WasmRuntimeBehaviour`, podając nazwę metody jako ciąg znaków. Szczegóły znajdziesz na stronie [Przepinanie zdarzeń Unity](unity-events-rewiring.md).

## Wyniki kompilacji

| Wynik | Opis |
|--------|-------------|
| `Assets/WasmModule.wasm` | Plik binarny modułu. Każda kompilacja tworzy go od nowa, więc nie edytuj go ręcznie ani nie dodawaj do repozytorium. |
| `WasmVMAnchor` na głównym obiekcie GameObject | Przechowuje metadane komponentów skryptowych i wskazuje moduł, którego gra używa podczas działania. |
| `{projectDirectory}/UnityEventRegister.cs` | Zapisywany ponownie po zmianie treści. Rejestruje metody trwale przypisane do zdarzeń UnityEvent. |
| `{projectDirectory}/WasmModule.csproj` | Zapisywany ponownie po zmianie treści. |

## Typowe problemy

Jeśli kompilacja zatrzymuje się na 50%, zwykle trwa pierwsza instalacja .NET SDK lub WASI SDK. Sprawdź etykietę paska postępu. Jeśli widzisz „Installing .NET SDK”, pobieranie wciąż trwa.

Błąd `error CS0103` w klasach `WasmModule` wynika z tego, że plik csproj kompiluje kod za pomocą `Microsoft.NET.Sdk`, a typy takie jak `UnityEngine.Object` pochodzą z bibliotek warstwy pośredniej wskazanych w `WasmModule.props`. Jeśli przestrzenie nazw w kodzie nie odpowiadają tym udostępnionym przez warstwę pośrednią, kompilacja się nie powiedzie, nawet gdy kod kompiluje się w edytorze Unity.

Kilka powiązań nadal zgłasza wyjątek `NotImplementedException`. Jednym z nich jest `Player.SetOriginPosition`, a resztę znajdziesz na stronie [Funkcje hosta CVR](api/cvr-bindings.md). Jeśli wywołanie się kompiluje, lecz nie działa w rekwizycie lub awatarze, jest dostępne tylko dla światów. Możesz to sprawdzić w [wykazie powiązań](api/bindings-surface.mdx).

## Powiązane strony

Na stronie [Pisanie skryptów](authoring.md) dowiesz się, jak tworzyć skrypty. [Cykl życia modułu](runtime-lifecycle.md) opisuje działanie gotowego modułu, a [Limity](limits.md) wyjaśniają, co się dzieje, gdy wywołanie trwa zbyt długo.
