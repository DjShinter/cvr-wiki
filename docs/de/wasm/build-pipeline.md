---
title: WASM-Build-Pipeline
description: Das CCK kompiliert C#-Skripte mit NativeAOT aus der Vorschau von .NET 10, dem WASI SDK 25 und dem CCK-WASM-Modul 0.0.86 zu einem .wasm-Modul.
tags: [wasm, build]
source: "WasmBuildUtility (Assembly-CSharp-Editor.dll)"
sourceHash: "89994f09ee9f"
---

Bei jedem CCK-Build für einen Avatar, ein Prop oder eine Welt erfasst `WasmBuildProcessor` sämtliche `WasmBehaviour`-Komponenten und alle unter `CCKWasmProjectDescriptor.includedScripts` eingetragenen Skripte. Aus dieser Auswahl erzeugt der Build-Prozessor die Projektdatei `WasmModule.csproj`, für die er anschließend `dotnet publish` ausführt. Die dabei erzeugte Datei `Assets/WasmModule.wasm` wird im `WasmVMAnchor` des Wurzelobjekts hinterlegt. Sobald ein Build die Toolchain zum ersten Mal benötigt, lädt das CCK das Preview-SDK für .NET 10, das WASI SDK 25 und das CCK-WASM-Modul 0.0.86 in den Unterordner `ChilloutVR/CVRBuildTools/` der lokalen Anwendungsdaten herunter.

## Festgelegte Versionen der Build-Tools [#pinned-tool-versions]

Die Build-Tool-Versionen sind in `WasmBuildUtility` als Konstanten definiert.

```csharp
private const string DotnetVersion          = "10.0.100-preview.5.25277.114";
private const string WasiVersion            = "25.0";
private const string CCKWasmModuleVersion   = "0.0.86";
```

| Tool | Aufgabe |
|------|------|
| .NET SDK 10.0.100-preview | NativeAOT-Compiler (ILC) mit WASI/WASM als Zielplattform. |
| WASI SDK 25.0 | Toolchain mit `clang` und `wasm-ld`. |
| CCK-WASM-Modul 0.0.86 (CCK 4.0.3-Preview.2-WASM) | `WasmModule.props` und Shim-Assemblies, gegen die die Skripte kompiliert werden. |

## Installationspfad der Build-Tools [#tool-install-location]

Das CCK installiert die Build-Tools in `ChilloutVR/CVRBuildTools/` unterhalb des durch `Environment.SpecialFolder.LocalApplicationData` bestimmten Ordners. Unter Windows ist das `%LOCALAPPDATA%`.

```text
CVRBuildTools
  local-dotnet       dotnet SDK 10 preview
  wasi-sdk           clang and sysroot, version pinned in .version
  CCKWasmModule      WasmModule.props and shim assemblies, version pinned in .version
```

Die Methoden `EnsureDotnetInstalled`, `EnsureWasiInstalled` und `EnsureCCKWasmModuleInstalled` in `WasmBuildUtility` prüfen jeweils die installierte Version und laden bei Abweichungen die vorgegebene Version herunter. Für das .NET SDK (x64) verwendet das CCK die offiziellen Installationsskripte `dotnet-install.ps1` oder `dotnet-install.sh`. Das WASI SDK bezieht es aus den veröffentlichten Versionen unter `github.com/WebAssembly/wasi-sdk` und das CCK-WASM-Modul als `release-0.0.86.zip` von `files.chilloutvr.net/wasm_module/`. Ist die Editor-Einstellung `UseDevWasmModule` aktiv, entfällt der Moduldownload und die Projektdatei bindet stattdessen `CCKWasmModule-dev` ein.

## Generierte Projektdatei [#generated-csproj]

Im Standardablauf ist `externalProjectPath` leer, sodass `WasmBuildUtility.GenerateCsproj` die folgende Projektdatei erzeugt.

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

Den größten Teil der Konfiguration übernimmt die Projektdatei aus `WasmModule.props`. Der Import liefert das Zielframework und die RID für WASI/WASM, die Shim-Assemblies für die Unity-Typen und die CVR-API, die ILC-Optionen sowie den Ausgabepfad `{WasmOutputPath}WasmModule.wasm`.

## Skriptauswahl und Kompilierung [#script-discovery]

Der Ablauf von `WasmBuildProcessor.BuildScripts` beim Aufruf von `OnPreProcess{Avatar|Spawnable|World}` gliedert sich in sieben Schritte.

1. Für jede `WasmBehaviour`-Komponente in der aktuellen Hierarchie den Dateipfad des zugehörigen `MonoScript` für die Kompilierung erfassen. Ein `WasmRuntimeBehaviour` mit `CCKCommonTools.AddComponentInPlace` an derselben Position in der Komponentenliste einfügen und den Wert von `enabled` sowie die serialisierten Felddaten übernehmen. Die ursprüngliche Komponente entfernen, sobald Referenzen und UnityEvents umgeleitet sind.
2. Aus `CCKWasmProjectDescriptor.includedScripts` den Dateipfad jedes `MonoScript` für die Kompilierung übernehmen. Dabei abstrakte Typen und Typen überspringen, die nicht von `WasmBehaviour` erben.
3. Alle ermittelten Typen per Reflection untersuchen. `ScanForUnityEvents` sucht zu jedem Flag des Enums `UnityEvents` eine gleichnamige Methode und setzt bei einem Treffer das entsprechende Bit. `ScanForGameEvents` verfährt ebenso mit `GameEvents`. Das Ergebnis in `WasmBehaviourInfo { behaviourId, definedEvents, definedGameEvents }` speichern.
4. Die Klassen nach dem mit `WasmBuildUtility.GetHash` berechneten FNV-1a-Hash des Klassennamens sortieren und ab 0 nummerieren. Der Index dient als `behaviourId`.
5. `UnityEventRegister.cs` aus dem `UnityEventSerializationContext` erzeugen und im selben Ordner wie die Projektdatei ablegen. Die erzeugte Datei registriert alle in der Szene gefundenen persistenten Ereignis-Listener.
6. `dotnet publish -c Release` ausführen, beim Debugging oder im Play Mode stattdessen `-c Debug` verwenden. Für ein generiertes Projekt zusätzlich `--source https://api.nuget.org/v3/index.json` übergeben. Standardausgabe und Standardfehlerausgabe zeilenweise lesen und über `Debug.LogWarning` (Zeilen mit `: warning `) oder `Debug.LogError` (Zeilen mit `: error `) protokollieren. Bei ausführlicher Build-Ausgabe die übrigen Zeilen über `Debug.Log` protokollieren. Sobald eine Fehlerzeile auftritt oder der Prozess einen Exitcode ungleich null liefert, bricht der Build mit `WasmCompilationException` ab.
7. Die erzeugte Datei `Assets/WasmModule.wasm` importieren. Fehlt sie oder schlägt der Import fehl, bricht der Build mit `FileNotFoundException` ab. Dem Wurzelobjekt bei Bedarf einen `WasmVMAnchor` hinzufügen und dort `moduleAsset`, `behaviourInfos`, die Vereinigungsmenge aller `definedGameEvents` sowie `bindingVersion` (`WasmBuildProcessor.CurrentBindingInterfaceVersion`, derzeit `1`) setzen.

Liegen keine Skriptpfade vor, endet der Vorgang vor der Kompilierung und der Inhalt wird ohne Modul ausgeliefert.

## Ablage des generierten Projekts [#project-directory]

Ist kein externes Projekt eingerichtet, legt das CCK das generierte Projekt im Unity-Projekt unter `Library/CCKWasmBuilds/{localEditorIdentifier}/` ab. Damit die inkrementelle Kompilierung auch bei unveränderten Builds greift, schreibt das CCK die Projektdatei und `UnityEventRegister.cs` nur neu, wenn sich ihr jeweiliger Inhalt ändert.

## Module für Props und Avatare [#prop-and-avatar-modules]

Bis auf das Präprozessorsymbol `CVR_SCRIPTING_CONTEXT_*` ist der Build-Ablauf für alle Inhaltstypen gleich. Beim Laden kommt für Weltmodule der Welt-Linker zum Einsatz, für Module von Props und Avataren der Prop-Linker. Auch wenn ein Prop- oder Avatar-Modul APIs aufruft, die nur in Welten verfügbar sind, lässt es sich kompilieren und laden. Die betreffenden Aufrufe bleiben dabei wirkungslos. Der Architekturabschnitt [Zwei Linker für Welten und Props](architecture.md#two-linkers-world-and-prop) erklärt den Grund dafür.

## Externer Projektpfad [#external-project-path]

Ist `CCKWasmProjectDescriptor.externalProjectPath` gesetzt, überspringt die Build-Pipeline die Erzeugung der Projektdatei und führt `dotnet publish` für das externe Projekt aus. Das eignet sich für Projekte mit NuGet-Paketen, mit eigener Ordnerstruktur oder für WASM-Modulprojekte, die auch mit Tools außerhalb von Unity verwendet werden sollen. Die Zeilen mit `<PackageReference>` für NuGet-Pakete werden von Hand ergänzt. Da der Publish-Schritt beim externen Projekt ohne `--source` läuft, gelten beim Wiederherstellen der Pakete die Quellen aus der NuGet-Konfiguration des Projekts. Das generierte Projekt bezieht seine Pakete stets von nuget.org.

Vor dem Start von `dotnet` entfernt das CCK eine gegebenenfalls vorhandene Variable `MSBuildSDKsPath` aus der Prozessumgebung, die der Editor weitergibt. Ein an anderer Stelle auf dem Rechner gesetzter SDK-Pfad kann den Build dadurch nicht auf ein anderes SDK umleiten.

## Build-Konfigurationen Debug und Release [#debug-vs-release]

| Konfiguration | Bedingung | Befehl | Ergebnis |
|---------------|------|---------|--------|
| Release | `enableDebugging == false` bei inaktivem Play Mode | `dotnet publish -c Release` | Kleinere `.wasm`-Datei ohne Debug-Informationen, deren Code schneller läuft. |
| Debug | `enableDebugging == true` oder Play Mode | `dotnet publish -c Debug` | Größere `.wasm`-Datei mit DWARF-Sektionen. Mit der Wasmtime-Option `WithDebugInfo(true)` in der Konfiguration von `WasmManager` lassen sich die Stacktraces auswerten. |

Ist `CCKEditorPrefs.WasmVerboseBuild` aktiv, ergänzt das CCK den Publish-Befehl um `-bl` für ein binäres Log und protokolliert jede Ausgabezeile über `Debug.Log`.

## Reflection [#reflection]

Die Projektdatei setzt standardmäßig `<IlcDisableReflection>true</IlcDisableReflection>`, sodass ILC die Metadatentabellen für Reflection entfernt. Das hält das Modul klein, führt aber dazu, dass Zugriffe auf Typen per Reflection fehlschlagen. Mit `CCKWasmProjectDescriptor.enableReflection` entfällt die Einstellung in der Projektdatei. Das veröffentlichte Modul unterstützt dann Reflection in vollem Umfang, fällt jedoch deutlich größer aus.

## Umleitung von Unity-Ereignissen [#unity-event-rewiring]

Während `BuildScripts` prüft der Build-Prozessor auch jede `SerializedProperty` vom Typ `PersistentCall`, in der Unity die Daten zu einem Ereignishandler speichert. Verweist ein Eintrag auf eine Instanz von `WasmBehaviour`, setzt der Prozessor als neues Ziel die Instanz von `WasmRuntimeBehaviour` ein und hinterlegt den Methodennamen als Zeichenkette. Die Einzelheiten stehen unter [Umleitung von Unity-Ereignissen](unity-events-rewiring.md).

## Build-Ausgabe [#output]

| Ausgabe | Beschreibung |
|--------|-------------|
| `Assets/WasmModule.wasm` | Binärdatei des Moduls. Da sie bei jedem Build neu entsteht, sollte sie weder in Commits aufgenommen noch von Hand bearbeitet werden. |
| `WasmVMAnchor` auf dem Wurzelobjekt | Enthält die Metadaten der Behaviours und verweist zur Laufzeit auf das Modul. |
| `{projectDirectory}/UnityEventRegister.cs` | Registriert persistente UnityEvent-Listener und wird nur neu geschrieben, wenn sich der Dateiinhalt ändert. |
| `{projectDirectory}/WasmModule.csproj` | Die Projektdatei wird nur bei geändertem Inhalt neu geschrieben. |

## Häufige Build- und Laufzeitprobleme [#common-issues]

Bleibt der Fortschrittsbalken bei 50 % stehen, wird in der Regel gerade das .NET SDK oder das WASI SDK zum ersten Mal installiert. Steht am Balken „Installing .NET SDK“, läuft der Download noch.

Tritt `error CS0103` in Klassen des `WasmModule` auf, liegt das daran, dass für die Projektdatei `Microsoft.NET.Sdk` anstelle des Unity-Compilers zum Einsatz kommt. Typen wie `UnityEngine.Object` stammen dabei aus den über `WasmModule.props` eingebundenen Shim-Assemblies. Entsprechen die Namensräume im Code nicht den Namensräumen, die der Shim bereitstellt, schlägt der Build fehl, selbst wenn der Code im Unity-Editor erfolgreich kompiliert wurde.

Einige Bindungen lösen weiterhin `NotImplementedException` aus, darunter `Player.SetOriginPosition`. Eine Liste steht unter [CVR-Hostfunktionen](api/cvr-bindings.md). Lässt sich ein Aufruf kompilieren, bleibt aber in einem Prop oder Avatar wirkungslos, ist die betreffende API nur in Welten verfügbar. Ob das zutrifft, lässt sich in der [Bindungsübersicht](api/bindings-surface.mdx) nachsehen.

## Verwandte Themen [#related]

Die Seite zur [Skripterstellung](authoring.md) beschreibt, wie WASM-Skripte geschrieben werden. Der [Laufzeitzyklus](runtime-lifecycle.md) erläutert, was nach dem Build mit dem Modul geschieht, und die Seite zu den [Grenzwerten](limits.md) erklärt die Folgen eines zu langen Aufrufs.
