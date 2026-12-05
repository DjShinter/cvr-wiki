---
title: Build-Pipeline
description: Wie das CCK deine C#-Skripte mit NativeAOT aus der .NET 10 Preview, dem WASI SDK 25 und dem CCK-WASM-Modul 0.0.86 in ein .wasm-Modul kompiliert.
tags: [wasm, build]
source: "WasmBuildUtility (Assembly-CSharp-Editor.dll)"
sourceHash: "89994f09ee9f"
---

Wenn du mit dem CCK einen Avatar, ein Prop oder eine Welt baust, sammelt `WasmBuildProcessor` alle `WasmBehaviour`-Komponenten und alle Skripte in `CCKWasmProjectDescriptor.includedScripts`. Daraus erzeugt er eine `WasmModule.csproj` und führt dafür `dotnet publish` aus. Die fertige Datei `Assets/WasmModule.wasm` wird im `WasmVMAnchor` des Wurzelobjekts hinterlegt. Beim ersten Build, der die Toolchain braucht, lädt das CCK das .NET 10 Preview SDK, das WASI SDK 25 und das CCK-WASM-Modul 0.0.86 nach `ChilloutVR/CVRBuildTools/` im Ordner für lokale Anwendungsdaten herunter.

## Festgelegte Toolversionen

Die Versionen sind als Konstanten in `WasmBuildUtility` hinterlegt.

```csharp
private const string DotnetVersion          = "10.0.100-preview.5.25277.114";
private const string WasiVersion            = "25.0";
private const string CCKWasmModuleVersion   = "0.0.86";
```

| Tool | Aufgabe |
|------|------|
| .NET SDK 10.0.100-preview | Der NativeAOT-Compiler (ILC) für WASI/WASM. |
| WASI SDK 25.0 | Die Toolchain aus `clang` und `wasm-ld`. |
| CCK-WASM-Modul 0.0.86 (CCK 4.0.3-Preview.2-WASM) | `WasmModule.props` und die Shim-Assemblies, gegen die deine Skripte kompiliert werden. |

## Installationsordner der Tools

Die Tools landen in `ChilloutVR/CVRBuildTools/` unter `Environment.SpecialFolder.LocalApplicationData`. Unter Windows entspricht das `%LOCALAPPDATA%`.

```text
CVRBuildTools
  local-dotnet       dotnet SDK 10 preview
  wasi-sdk           clang and sysroot, version pinned in .version
  CCKWasmModule      WasmModule.props and shim assemblies, version pinned in .version
```

`EnsureDotnetInstalled`, `EnsureWasiInstalled` und `EnsureCCKWasmModuleInstalled` in `WasmBuildUtility` prüfen jeweils die installierte Version und laden bei Abweichungen die festgelegte Version herunter. Das .NET SDK wird über das offizielle Skript `dotnet-install.ps1` oder `dotnet-install.sh` installiert (x64). Das WASI SDK stammt aus den Releases von `github.com/WebAssembly/wasi-sdk`, das CCK-WASM-Modul kommt als `release-0.0.86.zip` von `files.chilloutvr.net/wasm_module/`. Wenn die Editor-Einstellung `UseDevWasmModule` aktiv ist, überspringt das CCK den Download des Moduls und importiert in der csproj stattdessen `CCKWasmModule-dev`.

## Generierte csproj

Im Standardablauf bleibt `externalProjectPath` leer. Dann schreibt `WasmBuildUtility.GenerateCsproj` diese Projektdatei.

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

Der Import von `WasmModule.props` liefert den Großteil der Konfiguration. Dazu gehören das Zielframework und die RID für WASI/WASM, die Shim-Assemblies für die Unity-Typen und die CVR-API, die ILC-Optionen und der Ausgabepfad `{WasmOutputPath}WasmModule.wasm`.

## Skripte ermitteln

`WasmBuildProcessor.BuildScripts` läuft bei `OnPreProcess{Avatar|Spawnable|World}` diese Schritte durch.

1. Der Build-Prozessor geht alle `WasmBehaviour`-Komponenten in der aktuellen Hierarchie durch und merkt sich den Pfad ihres `MonoScript` für die Kompilierung. Er setzt eine `WasmRuntimeBehaviour`-Komponente an dieselbe Stelle. Dazu verwendet er `CCKCommonTools.AddComponentInPlace` und übernimmt `enabled` sowie die serialisierten Felddaten. Sobald die Referenzen und UnityEvents umgeleitet sind, entfernt er die ursprüngliche Komponente.
2. Er geht `CCKWasmProjectDescriptor.includedScripts` durch und nimmt den Dateipfad jedes `MonoScript` auf. Abstrakte Typen und Typen, die nicht von `WasmBehaviour` erben, überspringt er.
3. Er untersucht alle gefundenen Typen per Reflection. `ScanForUnityEvents` sucht zu jedem Flag des Enums `UnityEvents` eine gleichnamige Methode und setzt bei einem Treffer das entsprechende Bit. `ScanForGameEvents` macht dasselbe für `GameEvents`. Das Ergebnis landet in `WasmBehaviourInfo { behaviourId, definedEvents, definedGameEvents }`.
4. Er sortiert die Klassen nach `WasmBuildUtility.GetHash` (FNV-1a-Hash des Klassennamens) und nummeriert sie ab 0. Dieser Index ist die `behaviourId`.
5. Er erzeugt `UnityEventRegister.cs` aus dem `UnityEventSerializationContext` und legt die Datei neben die csproj. Sie registriert alle persistenten Listener, die er in der Szene gefunden hat.
6. Er führt `dotnet publish -c Release` aus. Beim Debugging oder im Play Mode verwendet er `-c Debug`. Beim generierten Projekt kommt `--source https://api.nuget.org/v3/index.json` hinzu. Er liest die Standardausgabe und die Standardfehlerausgabe zeilenweise und protokolliert sie über `Debug.LogWarning` (Zeilen mit `: warning `) oder `Debug.LogError` (Zeilen mit `: error `). Bei ausführlicher Build-Ausgabe laufen alle übrigen Zeilen über `Debug.Log`. Eine Fehlerzeile oder ein Exitcode ungleich null bricht den Build mit `WasmCompilationException` ab.
7. Er importiert die erzeugte Datei `Assets/WasmModule.wasm`. Fehlt sie oder schlägt der Import fehl, bricht der Build mit `FileNotFoundException` ab. Falls das Wurzelobjekt noch keinen `WasmVMAnchor` hat, fügt der Build-Prozessor einen hinzu. Er setzt `moduleAsset`, `behaviourInfos`, die Vereinigung aller `definedGameEvents` und `bindingVersion` (`WasmBuildProcessor.CurrentBindingInterfaceVersion`, derzeit `1`).

Wenn der Build-Prozessor keine Skriptpfade gefunden hat, endet der Vorgang vor dem Kompilieren. Der Inhalt wird dann ohne Modul ausgeliefert.

## Projektordner

Ohne externes Projekt liegt das generierte Projekt unter `Library/CCKWasmBuilds/{localEditorIdentifier}/` in deinem Unity-Projekt. Der Build-Prozessor schreibt die csproj und `UnityEventRegister.cs` nur neu, wenn sich ihr Inhalt ändert. So bleiben Builds ohne Änderungen inkrementell.

## Module für Props und Avatare

Abgesehen vom Präprozessorsymbol `CVR_SCRIPTING_CONTEXT_*` läuft der Build für alle Inhaltstypen gleich ab. Erst beim Laden gibt es einen Unterschied. Module für Welten binden an den Welt-Linker, Module für Props und Avatare an den Prop-Linker. Ein Prop- oder Avatar-Modul lässt sich auch dann bauen und laden, wenn es APIs aufruft, die nur für Welten verfügbar sind. Diese Aufrufe bleiben wirkungslos. Der Abschnitt [Zwei Linker für Welten und Props](architecture.md#two-linkers-world-and-prop) auf der Architektur-Seite erklärt, warum.

## Externer Projektpfad

Wenn `CCKWasmProjectDescriptor.externalProjectPath` gesetzt ist, überspringt die Build-Pipeline die Generierung der csproj und führt `dotnet publish` für dein eigenes Projekt aus. Das eignet sich, wenn du NuGet-Pakete brauchst, deine eigene Ordnerstruktur verwenden willst oder das WASM-Modulprojekt auch mit Tools außerhalb von Unity nutzen möchtest. Füge für NuGet-Pakete die `<PackageReference>`-Zeilen selbst hinzu. Dein Projekt wird ohne das Argument `--source` veröffentlicht und bezieht seine Pakete daher aus den Quellen deiner NuGet-Konfiguration. Das generierte Projekt bezieht seine Pakete immer von nuget.org.

Vor dem Start von `dotnet` entfernt das CCK die Variable `MSBuildSDKsPath` aus der Umgebung, die der Prozess vom Editor erbt. So kann ein an anderer Stelle gesetzter SDK-Pfad den Build nicht auf ein anderes SDK umleiten.

## Debug und Release

| Konfiguration | Wann | Befehl | Ergebnis |
|---------------|------|---------|--------|
| Release | `enableDebugging == false` und außerhalb des Play Mode | `dotnet publish -c Release` | Kleinere, schnellere `.wasm`-Datei ohne Debug-Informationen. |
| Debug | `enableDebugging == true` oder Play Mode | `dotnet publish -c Debug` | Größere `.wasm`-Datei mit DWARF-Sektionen. Die Wasmtime-Option `WithDebugInfo(true)` in der Konfiguration von `WasmManager` macht die Stacktraces auswertbar. |

`CCKEditorPrefs.WasmVerboseBuild` ergänzt den Publish-Befehl um `-bl` für ein binäres Log und protokolliert jede Ausgabezeile über `Debug.Log`.

## Reflection

Standardmäßig setzt die csproj `<IlcDisableReflection>true</IlcDisableReflection>`. Damit entfernt ILC die Metadatentabellen für Reflection. Das Modul bleibt klein, doch sobald dein Code per Reflection auf Typen zugreift, schlägt der Zugriff fehl. Mit `CCKWasmProjectDescriptor.enableReflection` entfernst du diese Einstellung aus der csproj. Das resultierende Modul unterstützt Reflection vollständig, ist aber deutlich größer.

## Unity-Ereignisse umleiten

Während `BuildScripts` prüft der Build-Prozessor auch jede `SerializedProperty` vom Typ `PersistentCall`. Darin speichert Unity die Daten zu Ereignishandlern. Verweist ein solcher Eintrag auf eine `WasmBehaviour`-Instanz, leitet der Prozessor ihn auf die ersetzende `WasmRuntimeBehaviour`-Instanz um und hinterlegt den Methodennamen als Zeichenkette. Unter [Umleitung von Unity-Ereignissen](unity-events-rewiring.md) findest du die Details.

## Ausgabedateien und Komponenten

| Ausgabe | Beschreibung |
|--------|-------------|
| `Assets/WasmModule.wasm` | Die Binärdatei des Moduls. Jeder Build erzeugt sie neu. Lass sie aus deinen Commits heraus und bearbeite sie nie von Hand. |
| `WasmVMAnchor` auf dem Wurzelobjekt | Verweist zur Laufzeit auf das Modul und enthält die Metadaten der Behaviours. |
| `{projectDirectory}/UnityEventRegister.cs` | Registriert persistente UnityEvent-Listener. Die Datei wird neu geschrieben, wenn sich ihr Inhalt ändert. |
| `{projectDirectory}/WasmModule.csproj` | Wird neu geschrieben, wenn sich der Inhalt ändert. |

## Häufige Probleme

Wenn ein Build bei 50 % stehen bleibt, läuft meist die Erstinstallation des .NET SDK oder des WASI SDK. Schau auf den Text am Fortschrittsbalken. Wenn dort „Installing .NET SDK“ steht, läuft der Download noch.

Ein `error CS0103` in `WasmModule`-Klassen hängt damit zusammen, dass die csproj mit `Microsoft.NET.Sdk` kompiliert wird. Typen wie `UnityEngine.Object` kommen dabei aus den Shim-Assemblies von `WasmModule.props`. Wenn dein Code einen Namensraum nutzt, den der Shim anders oder gar nicht bereitstellt, kann dieser Build fehlschlagen, obwohl Unity den Code im Editor erfolgreich kompiliert hat.

Einige Bindungen lösen noch `NotImplementedException` aus, etwa `Player.SetOriginPosition`. Welche das sind, steht unter [CVR-Hostfunktionen](api/cvr-bindings.md). Wenn ein Aufruf kompiliert, aber in einem Prop oder Avatar wirkungslos bleibt, steht die API nur Welten zur Verfügung. Das kannst du in der [Bindungsübersicht](api/bindings-surface.mdx) nachsehen.

## Weiterführende Seiten

Unter [Skripte schreiben](authoring.md) erfährst du, wie du Skripte erstellst. Der [Laufzeitzyklus](runtime-lifecycle.md) beschreibt, was nach dem Build mit dem Modul passiert. Unter [Grenzen](limits.md) steht, was passiert, wenn ein Aufruf zu lange dauert.
