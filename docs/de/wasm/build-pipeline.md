---
title: Build erstellen
description: "WASM-Builds per Build & Test oder Build & Upload: Installation beim ersten Build, Auswertung von Build-Fehlern sowie Debug- und Release-Builds."
tags: [wasm, build]
source: "WasmBuildUtility (Assembly-CSharp-Editor.dll)"
sourceHash: "6bd203f7a9c0"
---

Bei jedem Build einer Welt, eines Props oder eines Avatars mit dem CCK werden die Skripte kompiliert, unabhängig davon, ob im CCK Control Panel Build & Test oder Build & Upload ausgewählt wird. Diese Seite beschreibt die Verarbeitung der Skripte beim Build, die Installation beim ersten Build, die Auswertung von Build-Fehlern und die Einstellungen des CCK Wasm Project Descriptor.

## Build-Ablauf [#what-happens-when-you-build]

Das CCK arbeitet mit einer Kopie des Inhalts, sodass die Skripte und Einstellungen in der Szene erhalten bleiben.

1. Alle Skriptkomponenten des Inhalts auf aktiven und inaktiven Objekten sowie die unter Included Scripts im Projektdeskriptor aufgeführten Skripte erfassen.
2. Die Inspector-Werte jedes Skripts speichern (siehe [Serialisierung](serialization.md)) und die UnityEvent-Aufrufe an diese Skripte umleiten (siehe [Skriptaufrufe über Unity-Ereignisse](unity-events-rewiring.md)).
3. Fehlende oder veraltete Build-Tools installieren.
4. Alle erfassten Skriptdateien gemeinsam zu einem Modul kompilieren. Der Fortschrittsbalken zeigt „Compiling Wasm“ und „Compiling Scripts“ an.
5. Das Ergebnis als `Assets/WasmModule.wasm` importieren („Importing Compiled Wasm Module“) und zusammen mit dem Inhalt verpacken.

Bei Inhalten ohne Skripte entfällt die Kompilierung. Nach einem erfolgreichen Build startet Build & Test ChilloutVR lokal mit dem Inhalt, während Build & Upload mit dem Upload fortfährt.

## Erster Build [#the-first-build]

Beim ersten Build auf einem Rechner werden drei Tools in einen Ordner namens CVRBuildTools heruntergeladen, die bei jedem weiteren Build wiederverwendet werden:

| Ordner | Inhalt | Download von |
| --- | --- | --- |
| `local-dotnet` | .NET SDK 10.0.100-preview.5.25277.114, der Compiler | `dot.net` |
| `wasi-sdk` | WASI SDK 25.0, die WebAssembly-Toolchain | `github.com` |
| `CCKWasmModule` | CCK-WASM-Modul 0.0.86, die Unity- und CVR-API, gegen die die Skripte kompiliert werden | `files.chilloutvr.net` |

Unter Windows liegt der Ordner unter `%LOCALAPPDATA%\ChilloutVR\CVRBuildTools`, unter Linux unter `~/.local/share/ChilloutVR/CVRBuildTools`. Während des Downloads zeigt der Fortschrittsbalken „Installing .NET SDK“, „Installing WASI SDK“ und „Installing CCK Wasm Module“ an. Bei der ersten Kompilierung werden außerdem die Compilerpakete heruntergeladen: der WebAssembly-Compiler aus dem Microsoft-Feed `dotnet-experimental` auf `pkgs.dev.azure.com`, die übrigen Pakete von `nuget.org`. Der erste Build dauert daher einige Minuten und setzt eine Internetverbindung zu beiden Hosts voraus. Gibt ein CCK-Update neuere Versionen der Tools vor, werden diese beim nächsten Build erneut heruntergeladen. Das CCK installiert die Tools nur in Unity-Editoren unter Windows und Linux.

Schlägt eine Installation fehl, erscheint in der Unity-Konsole die Meldung `Failed to install .NET SDK 10.0.100-preview.5.25277.114`, `Failed to install WASI SDK 25.0` oder `Failed to install latest CCK Wasm Module` zusammen mit der Ursache. Zur Behebung lässt sich prüfen, ob der Editor die oben genannten Hosts erreicht. Anschließend kann der fehlerhafte Unterordner in CVRBuildTools gelöscht und der Build erneut gestartet werden. Scheitert die erste Kompilierung beim Wiederherstellen der Pakete, ist zusätzlich die Erreichbarkeit von `pkgs.dev.azure.com` und `nuget.org` aus dem Editor zu prüfen.

## Anzeige von Build-Fehlern [#where-build-errors-appear]

Compilerfehler erscheinen in der Unity-Konsole als rote Zeilen, jeweils eine pro Problem, in folgendem Format:

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code 1.
```

Vor `: error` stehen der Dateiname sowie die Zeilen- und Spaltennummer, gefolgt vom Fehlercode und der Meldung. Danach bricht der Build mit einer `WasmCompilationException` ab, die die Compilerausgabe wiederholt. Ein Dialog mit dem Titel „Script Compilation Failed“ zeigt lediglich „Check logs for more info“ an. Die eigentliche Fehlerursache lässt sich weiter oben in den roten Zeilen nachlesen. Gelbe Warnmeldungen führen nicht zum Abbruch.

Unity kompiliert die Skripte ebenfalls, verwendet dafür aber die vollständige Unity-API. Die WASM-Kompilierung erfolgt gegen das kleinere CCK-WASM-Modul. Code, den Unity akzeptiert, kann daher bei dieser Kompilierung scheitern, häufig mit `CS0103` oder `CS0246`, wenn ein Typ oder API-Element in der Sandbox fehlt. Manche Fehler verweisen auf beim Build generierte Dateien wie `Door.WasmBehaviour.g.cs`. Ihre Ursache liegt in den eigenen Deklarationen, etwa in einem mit `public readonly` deklarierten Feld (`CS0192`) oder einer mit `private` deklarierten Ereignismethode in einer Basisklasse (`CS0122`). Unter [Compilerfehler und Debugging](errors-and-debugging.md) sind die häufigsten Fehlercodes erklärt. Der [Skriptvalidator](validator.mdx) meldet dieselben Fehler auch ohne Build in Unity.

Gelingt die Kompilierung, lässt sich das Modul jedoch nicht importieren, bricht der Build mit `FileNotFoundException: Compiled wasm module Assets/WasmModule.wasm was not found or failed to import.` ab.

## Debug- und Release-Builds [#debug-and-release-builds]

| Build | Verwendung | Ergebnis |
| --- | --- | --- |
| Release | Build & Test und Build & Upload, sofern Enable Debugging deaktiviert ist | Ein kleineres, schnelleres Modul. Ausnahmemeldungen enthalten keinen Stacktrace. |
| Debug | Bei aktiviertem Enable Debugging im Projektdeskriptor und grundsätzlich im Testmodus des CCK innerhalb des Editors | Ein größeres, langsameres Modul. Bei einer vom Skript protokollierten Ausnahme werden alle durchlaufenen Methoden mit Dateiname, Zeilennummer und der dort ausgeführten Anweisung angezeigt. |

Ein Debug-Build verändert zudem das Verhalten bei der Ausnahmebehandlung. Jede innerhalb eines `try`-Blocks ausgelöste Ausnahme erreicht die `catch`-Klauseln eingebettet in eine weitere Ausnahme, welche die ursprüngliche Ausnahme als `InnerException` enthält. Eine typisierte Klausel wie `catch (FormatException)` greift daher in einem Debug-Build nie. Auch `Message` der umschließenden Ausnahme entspricht nicht der ursprünglichen Meldung. Durch Abfangen von `Exception` und Auswertung von `e.GetBaseException()` lässt sich in beiden Build-Konfigurationen dieselbe Ausnahme ermitteln (siehe [Skriptausführung](architecture.md#when-your-script-throws)).

Für die Suche nach der Ursache einer Ausnahme empfiehlt es sich, Enable Debugging zu aktivieren und vor dem Upload wieder zu deaktivieren.

## Reflection [#reflection]

Beim Build werden die Reflection-Metadaten entfernt, um das Modul klein zu halten. Aufrufe wie `Type.GetType`, `GetMethod`, `Activator.CreateInstance` und ähnliche funktionieren daher nicht. Mit Enable Reflection im Projektdeskriptor bleiben die Metadaten erhalten, wodurch das Modul deutlich größer wird.

## Projektdeskriptor [#project-descriptor]

Der CCK Wasm Project Descriptor ist optional. Falls eine seiner Einstellungen benötigt wird, lässt er sich über Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor dem Wurzelobjekt des Inhalts hinzufügen, also dem Objekt mit CVR World, CVR Spawnable oder CVR Avatar. Er verbleibt im Editor und wird nicht hochgeladen.

| Feld | Beschreibung |
| --- | --- |
| Enable Debugging | Erstellt ein Debug-Modul (siehe oben). |
| Enable Reflection | Behält die Reflection-Metadaten im Modul bei. |
| Included Scripts | Skriptdateien, die auch dann in das Modul kompiliert werden, wenn sich keine entsprechende Komponente auf einem Objekt des Inhalts befindet. Jeder Eintrag lässt sich über ein Kontrollkästchen deaktivieren. |
| Project Defines | Zusätzliche Präprozessorsymbole für `#if`, jeweils mit einem Kontrollkästchen. |
| External Project Path | Ordner mit einem eigenen C#-Projekt, das anstelle des generierten Projekts erstellt wird (siehe unten). |

Included Scripts eignet sich für Hilfsklassen, die keine Komponenten sind. Das Hinzufügen eigener Skriptklassen zur Laufzeit mit `AddComponent<T>()` löst im aktuellen Spiel-Build eine Ausnahme aus. Solche Skripte werden daher direkt auf den Objekten platziert. Um Skripte schnell in den Projektdeskriptor aufzunehmen, lassen sie sich im Project-Fenster markieren und über Assets > ChilloutVR > Add To Wasm Project Descriptor dem gewünschten Inhalt zuordnen. Das CCK fügt den Deskriptor hinzu, falls er noch fehlt.

Project Defines werden auf Buchstaben, Ziffern und Unterstriche beschränkt. Jedes Präprozessorsymbol sollte mit einem Buchstaben oder Unterstrich beginnen. Muss das aktuelle CCK Zeichen am Anfang entfernen, kürzt es auch das Ende um dieselbe Anzahl von Zeichen. Die beim Build automatisch ergänzten Symbole für den jeweiligen Inhaltstyp sind unter [Präprozessorsymbole](authoring.md#compile-defines) aufgeführt.

## Externer Projektpfad [#external-project-path]

External Project Path ermöglicht die Nutzung von NuGet-Paketen oder einer eigenen Projektstruktur. Das CCK führt dann `dotnet publish` in diesem Ordner aus, ohne ein Projekt zu generieren. Die Skripte aus der Szene werden dabei nicht automatisch in dieses Projekt aufgenommen. Zur Wiederherstellung der Pakete gelten die eigenen NuGet-Einstellungen und zusätzlich die beiden von `WasmModule.props` hinzugefügten Quellen, `nuget.org` und der Feed `dotnet-experimental` auf `pkgs.dev.azure.com`. Vor jedem Build schreibt das CCK `UnityEventRegister.cs` in den Ordner und erwartet anschließend das Modul unter `Assets/WasmModule.wasm` im Unity-Projekt.

Das eigene Projekt muss daher die Datei `WasmModule.props` des CCK-WASM-Moduls importieren, den Assemblynamen `WasmModule` beibehalten, `WasmOutputPath` auf den Ordner `Assets` des Unity-Projekts setzen und das Präprozessorsymbol für den Inhaltstyp selbst definieren. Außerdem muss es `UnityEventRegister.cs` zusammen mit genau den vom Inhalt verwendeten Skriptklassen kompilieren. Da der Build die Skriptklassen anhand ihrer Namen nummeriert, führt eine zusätzliche, im Inhalt nicht verwendete `WasmBehaviour`-Klasse im Projekt dazu, dass das Spiel die falschen Skripte instanziiert.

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

Über die Schaltfläche Generate Project lässt sich ein Ordner auswählen, in dem das CCK eine vorbereitete `WasmModule.csproj` anlegt. Darin sind Ausgabepfad und Import bereits gesetzt. Reflection bleibt aktiviert, während das Präprozessorsymbol für den Inhaltstyp und die Skriptliste fehlen. Ein Projekt ohne Skriptliste kompiliert alle `.cs`-Dateien in seinem Ordner, einschließlich `UnityEventRegister.cs`.

## Verbose Wasm Build [#verbose-wasm-build]

Auf dem Tab Settings des CCK Control Panel befindet sich die Einstellung Verbose Wasm Build. Ist sie aktiviert, erscheint jede Ausgabezeile des Compilers in der Unity-Konsole. Zusätzlich schreibt der Compiler ein binäres Build-Log (`msbuild.binlog`) in den Projektordner. Das generierte Projekt liegt unter `Library/CCKWasmBuilds/` im Unity-Projekt in einem Ordner, dessen Name der vom CCK für den jeweiligen Inhalt vergebenen ID entspricht.

## Build-Ausgabe [#build-output]

| Ausgabe | Beschreibung |
| --- | --- |
| `Assets/WasmModule.wasm` | Das Modul des zuletzt erstellten Inhalts. Da jeder Build die Datei überschreibt, sollte sie weder manuell bearbeitet noch in die Versionsverwaltung aufgenommen werden. |
| `Library/CCKWasmBuilds/<id>/WasmModule.csproj` | Das generierte Projekt. Die Datei wird nur neu geschrieben, wenn sich ihr Inhalt ändert. |
| `Library/CCKWasmBuilds/<id>/UnityEventRegister.cs` | Wird aus den UnityEvent-Feldern der Skripte generiert und nur bei Änderungen neu geschrieben. |

## Verwandte Themen [#related]

Die [Skripterstellung](authoring.md) beschreibt den Aufbau von Skripten, [Compilerfehler und Debugging](errors-and-debugging.md) erläutert die einzelnen Fehlercodes und das Spiellog, und die [Fehlerbehebung](troubleshooting.md) behandelt häufige Probleme beim ersten Build.
