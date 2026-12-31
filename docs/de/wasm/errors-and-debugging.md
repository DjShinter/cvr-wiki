---
title: Compilerfehler und Debugging
description: Fehler bei WASM-Skripten in ChilloutVR anhand der Kennungen des Skriptvalidators, der Build-Fehler in Unity und der Meldungen im Spiellog eingrenzen und beheben.
tags: [wasm, troubleshooting, validator, debugging, ai]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a4d470851bbd"
---

Fehler in WASM-Skripten können an drei Stellen auftreten. Der Validator auf cvr.wiki meldet Fehlerkennungen des C#-Compilers (`CS` und `WASM`) und von ChilloutVR (`CVR`). Die Unity-Konsole zeigt Fehler beim Erstellen des Moduls mit dem CCK, während das Spiel Meldungen zur Laufzeit in `Player.log` protokolliert. Zuerst sollten alle Fehler des Validators behoben und anschließend etwaige Build-Fehler in der Unity-Konsole untersucht werden. Lässt sich ein Skript kompilieren, funktioniert aber im Spiel nicht, sollte `Player.log` vor dem nächsten Spielstart gesichert werden.

## Fehlerquellen [#where-errors-come-from]

Auf dem Weg ins Spiel durchläuft ein Skript drei Prüfungen, deren Meldungen an unterschiedlichen Stellen erscheinen.

| Phase | Fundstelle | Kennungen oder Suchbegriffe | Erfasste Probleme |
| --- | --- | --- | --- |
| 1. Validierung | [Skriptvalidator](validator.mdx), `POST https://cvr.wiki/api/validate` oder das MCP-Tool `validate_script` | `CS####`, `WASM####` (Quelle `roslyn`) und `CVR####` (Quelle `cvr`) | C#-Fehler aus der tatsächlichen Kompilierung mit dem WASM-Modul 0.0.86 des CCK und dessen Quellcodegenerator. Hinzu kommen Verstöße gegen ChilloutVR-Regeln, etwa fehlende API-Bindungen, nur in Welten verfügbare Aufrufe in Props oder Avataren, entfernte Komponenten sowie fehlendes `partial` oder `[ExternallyVisible]`. |
| 2. CCK-Build in Unity | Unity-Konsole, anschließend der Dialog „Script Compilation Failed“ | `error CS`, `error NETSDK`, `error WASM`, `WasmCompilationException` | Dieselben Compilerfehler für sämtliche vom Build erfassten Skripte sowie Fehler beim Herunterladen und Installieren der Toolchain. |
| 3. Laufzeit im Spiel | `Player.log` im Datenordner des Spiels | `WasmAccessDeniedException`, `TrapException`, `No WasmModuleAsset found` und weitere | Vom Spiel abgelehnte Aufrufe, überschrittene Rechenbudgets, Schutzprüfungen, fehlende Module, Weltberechtigungen, Netzwerkfehler und Ausgaben der Skripte über `Debug.Log`. |

Die Prüfungen sollten in dieser Reihenfolge erfolgen. Ein Fehler der Kategorie `CS` oder `WASM` im Validator führt auch beim CCK-Build zum Abbruch, da die Meldung aus demselben Kompiliervorgang stammt (es sei denn, bei der Validierung fehlt ein Skript, das die anderen Skripte benötigen, siehe `CS0246` unten). Die Prüfungen der Kategorie `CVR` sind strenger als der Build. Ein nur in Welten verfügbarer Aufruf lässt sich in einem Propskript kompilieren, bleibt aber wirkungslos. Bei `System.IO.Path` erscheint trotz erfolgreichem Build die Diagnose `CVR0003`. Bleibt ein Skript trotz erfolgreicher Kompilierung zur Laufzeit ohne Wirkung, liefert nach Abschluss der ersten beiden Prüfungen nur noch das Spiellog weitere Anhaltspunkte.

## ChilloutVR-Prüfungen anhand von CVR-IDs [#chilloutvr-checks-cvr-ids]

Der Validator kennzeichnet diese Diagnosen mit `source: "cvr"`. Die Bedeutung einer ID bleibt unverändert. Im Automatikmodus gilt jeweils die zuerst genannte Stufe. Bei Auswahl eines Inhaltstyps (`world`, `prop` oder `avatar`) gilt für die inhaltsspezifischen Prüfungen (`CVR0101` bis `CVR0104`) die zweite Stufe.

| ID | Stufe | Bedeutung | Abhilfe |
| --- | --- | --- | --- |
| `CVR0001` | Fehler | Klammern ohne Gegenstück (`{` `(` `[`) oder eine nicht abgeschlossene Zeichenkette, interpolierte Zeichenkette, ein Zeichenliteral oder ein Blockkommentar. | Die in der Meldung bezeichnete Klammer bzw. das Literal schließen. Dadurch entfallen häufig weitere Fehler. |
| `CVR0002` | Fehler | Eine `using`-Direktive verweist auf einen in der Sandbox nicht verfügbaren Namensraum, etwa `System.IO`, `System.Net` oder `System.Runtime.InteropServices`. | Die Direktive `using` samt dem davon abhängigen Code entfernen. Alternativen sind unter [Nicht verfügbare APIs](api/not-exposed.md) beschrieben. |
| `CVR0003` | Fehler | Ein in der Sandbox nicht verfügbarer Typ, etwa `UnityEngine.Application` oder `System.IO.File`. | Eine Alternative mit API-Bindung verwenden, in einer Welt etwa `FileStorage` anstelle von `File`. |
| `CVR0004` | Fehler | Das Attribut `[DllImport]`. Das Modul kann keine nativen Bibliotheken laden. | Das Attribut entfernen, da der Zugriff auf nativen Code nicht unterstützt wird. |
| `CVR0005` | Warnung | Reflection über `Activator.CreateInstance`, `Type.GetType`, `.GetMethod(`, `Reflection.Emit` oder `dynamic`. Beim Standard-Build ist `IlcDisableReflection` gesetzt. | Auf `switch` oder eine Tabelle mit Delegates ausweichen. Alternativ die Einstellung `enableReflection` am `CCKWasmProjectDescriptor` aktivieren und dabei ein größeres Modul in Kauf nehmen. |
| `CVR0006` | Fehler | Eine Klasse erbt von `MonoBehaviour`. | Als Basisklasse `WasmScripting.WasmBehaviour` verwenden. |
| `CVR0007` | Warnung | Keine Klasse in der Datei erbt von `WasmBehaviour`, sodass beim Build keine ausführbare Skriptklasse gefunden wird. | Bei einer Datei mit Hilfscode ist das zulässig. Andernfalls die Skriptklasse von `WasmBehaviour` ableiten. |
| `CVR0008` | Warnung | Bei einer Klasse vom Typ `WasmBehaviour` oder einem mit `[WasmSerialized]` markierten Typ fehlt `partial`. | Den Typ als `public partial class` deklarieren. Bei einem `WasmBehaviour` schlägt auch die Kompilierung mit `CS0260` fehl. |
| `CVR0009` | Warnung | WASM stellt ein Unity-Ereignis nicht zu, etwa `OnGUI` oder `OnApplicationQuit`. In `WasmBehaviour` ist dafür lediglich ein leerer Stub vorhanden. | Die Logik in ein unterstütztes Ereignis verlagern, siehe [Ereignisse](events.md). |
| `CVR0010` | Info | Liste der im Skript implementierten Unity-Ereignisse. | Keine Korrektur erforderlich. Die Liste mit den erwarteten Ereignissen abgleichen, da falsch geschriebene Ereignisnamen darin fehlen. |
| `CVR0011` | Info | Liste der im Skript implementierten Spielereignisse. | Dieselbe Prüfung wie bei `CVR0010`. |
| `CVR0012` | Fehler | Das aufgerufene API-Element eines CVR-Typs fehlt in den CCK-Stubs. Die Meldung nennt die verfügbaren Methoden und den ähnlichsten Treffer. | Eine der aufgeführten Methoden verwenden. Keine Hilfsmethoden erfinden. |
| `CVR0013` | Warnung | Das Spiel stellt ein API-Element eines für Skripte verfügbaren Unity-Typs nicht bereit. Die Meldung nennt den ähnlichsten Treffer. | Den Tippfehler berichtigen oder ein gebundenes API-Element aus der [Übersicht der API-Bindungen](api/bindings-surface.mdx) verwenden. |
| `CVR0014` | Warnung | Der Typ einer lokalen Variablen hat keine API-Bindung, ist im CCK nicht vorhanden und im Skript nicht deklariert. | Das fehlende `using` ergänzen oder den Typ gemeinsam mit allen Skripten prüfen (siehe `CS0246` unten). |
| `CVR0015` | Warnung | Dasselbe Problem bei einem Feld. | Dieselbe Korrektur wie bei `CVR0014`. |
| `CVR0016` | Info | Ein privates Feld ohne `[SerializeField]` oder `[WasmSerialized]` übernimmt keinen Wert aus dem Editor und erhält im Spiel den Wert seines Initialisierers. | Um das Feld im Inspector zu belegen, `[SerializeField]` ergänzen. Bei reinen Laufzeitzuständen ist keine Änderung erforderlich. Siehe [Serialisierung](serialization.md). |
| `CVR0017` | Warnung | Das Skript verwendet `UnityEngine.UI.Button`. Da der Typ `Button` im WASM-Modul des CCK fehlt, führt ein Feld oder eine Variable vom Typ `Button` auch beim CCK-Build zum Fehler `CS0246`. | On Click der Schaltfläche im Inspector mit einer Methode verbinden, die mit `[ExternallyVisible]` markiert ist. Um `interactable` aus dem Skript zu ändern, das Feld als `Selectable` deklarieren und die Schaltfläche auf das Feld ziehen. |
| `CVR0018` | Info | Eine öffentliche, nicht statische `void`-Methode mit höchstens einem Argument, die kein Ereignis implementiert. Wird sie über ein UnityEvent aufgerufen, benötigt sie `[ExternallyVisible]`. | Das Attribut `[ExternallyVisible]` an allen Methoden ergänzen, die von einer Schaltfläche, einem Toggle oder einem `CVRInteractable` aufgerufen werden. |
| `CVR0019` | Warnung | Eine mit `[ExternallyVisible]` markierte Methode ist nicht öffentlich. | Die Methode als `public` deklarieren. |
| `CVR0020` | Warnung | Eine mit `[ExternallyVisible]` markierte Methode erwartet mehr als ein Argument. Persistente Aufrufe übergeben höchstens eines. | Ein Argument vom Typ `int`, `float`, `string`, `bool` oder `Object` vorsehen. |
| `CVR0021` | Warnung | Einer in `TriggerScriptEvent("Name")` oder `SendCustomEvent("Name")` genannten Methode fehlt `[ExternallyVisible]`, sodass sie sich anhand ihres Namens nicht aufrufen lässt. | Das Attribut `[ExternallyVisible]` ergänzen. |
| `CVR0101` | Warnung, Fehler | Ein Prop oder Avatar verwendet eine API, die nur in Welten verfügbar ist. Das Modul wird geladen, doch der Aufruf bleibt wirkungslos und liefert Standardwerte. | Den Aufruf mit `#if CVR_SCRIPTING_CONTEXT_WORLD` auf Welten beschränken oder die Logik in eine Welt verlagern. |
| `CVR0102` | Warnung, Fehler | Das Spiel entfernt Komponenten dieses Typs aus dem betreffenden Inhaltstyp, sodass `GetComponent` keine Instanz findet. | Eine Komponente verwenden, die für diesen Inhaltstyp auf der Positivliste steht. |
| `CVR0103` | Info, Fehler | Eine API löst bei diesem Inhaltstyp eine Ausnahme aus. Im aktuellen Spiel-Build gilt dies in Avatarskripten für jedes API-Element mit Zugriffsprüfung. | Den Aufruf in diesem Inhaltstyp vermeiden, siehe [Berechtigungen](permissions.md). |
| `CVR0104` | Info, Warnung | Eine API ist in diesem Inhaltstyp nur teilweise verfügbar. Entweder bleibt eine Komponente nur auf dem eigenen Avatar erhalten oder es funktionieren nur bestimmte Überladungen eines API-Elements in Props und Avataren (in Props funktioniert ausschließlich der Konstruktor `new Texture2D(...)` mit acht Argumenten). | Die in der Meldung genannte Überladung verwenden oder berücksichtigen, dass die Komponente in den Kopien auf den Clients anderer Spieler fehlt. |

Sobald eine der beiden Quellen eine Diagnose der Stufe Fehler meldet, nimmt `success` in der Antwort den Wert false an. Die CVR-Prüfungen lesen jeweils eine Datei, sodass ein in einem anderen Skript deklarierter Typ die Diagnose `CVR0014` oder `CVR0015` auslöst, sofern die Dateien nicht gemeinsam in `files` übergeben werden.

## C#-Compilerfehler [#c-compiler-errors]

Die Diagnosen von `roslyn` entstehen bei der Kompilierung mit dem WASM-Modul des CCK und entsprechen deshalb den Fehlermeldungen von Unity beim CCK-Build. Die Tabelle nennt die häufigsten Fehler mit Originalmeldungen des Validators und den jeweiligen Ursachen in ChilloutVR.

| ID | Meldung (gekürzt) | Ursache in ChilloutVR | Abhilfe |
| --- | --- | --- | --- |
| `CS0260` | Missing partial modifier on declaration of type 'Hello'; another partial declaration of this type exists | Der Quellcodegenerator des CCK ergänzt eine zweite `partial`-Deklaration für jedes `WasmBehaviour`, um die Serialisierung und Ereigniszustellung zu ermöglichen. | Die Klasse als `public partial class Hello : WasmBehaviour` deklarieren. |
| `CS1061` | 'Transform' does not contain a definition for 'positon' | Ein Tippfehler oder ein API-Element, das im WASM-Modul des CCK fehlt. Zusätzlich erscheint ein Korrekturvorschlag unter `CVR0013`. | Das vorgeschlagene API-Element verwenden oder in der [Übersicht der API-Bindungen](api/bindings-surface.mdx) nachschlagen. |
| `CS0117` | 'Networking' does not contain a definition for 'SendMesage' | Ein statisches API-Element, das der CVR-Typ nicht besitzt. Zusätzlich nennt `CVR0012` die verfügbaren Methoden. | Eine aufgeführte Methode verwenden. |
| `CS0246` | The type or namespace name 'DoorController' could not be found | Ein fehlendes `using` oder ein Typ aus einem anderen Skript, das bei der Kompilierung nicht berücksichtigt wurde. | Das fehlende `using` ergänzen. Im Validator alle Skripte in `files` übergeben. In Unity sicherstellen, dass das andere Skript als `WasmBehaviour` in der Hierarchie vorhanden oder in `includedScripts` am `CCKWasmProjectDescriptor` eingetragen ist. Hilfsklassen, die keine Behaviours sind, müssen dort eingetragen werden. |
| `CS0103` | The name 'Application' does not exist in the current context | Eine nicht deklarierte Variable oder ein Unity-Typ, der im WASM-Modul fehlt. Der Code lässt sich im Unity-Editor kompilieren, scheitert aber bei der Kompilierung für WASM. Bei in der Sandbox nicht verfügbaren Typen erscheint zusätzlich `CVR0003`. | Die Variable deklarieren oder einen Typ mit API-Bindung verwenden. |
| `CS0029` | Cannot implicitly convert type 'string' to 'int' | Ein Typfehler, häufig bedingt durch einen fälschlich angenommenen Rückgabetyp einer CVR-Methode. | Die Signatur unter [CVR-API](api/cvr-bindings.md) prüfen und eine explizite Typkonvertierung vornehmen. |
| `CS0115` | 'Hello.Update()': no suitable method found to override | Unity-Ereignisse in `WasmBehaviour` werden anhand ihres Namens gefunden und nicht überschrieben. | `override` entfernen und die Methode als `void Update()` deklarieren. |
| `CS7036` | There is no argument given that corresponds to the required parameter 'id' of 'MonoBehaviour.MonoBehaviour(long)' | Die Klasse erbt von `MonoBehaviour`, dessen WASM-Variante keinen parameterlosen Konstruktor besitzt. Dazu erscheint `CVR0006`. Bei einem mit `[WasmSerialized]` markierten Typ, dessen einziger Konstruktor Parameter verlangt, tritt der Fehler ebenfalls auf, weil der generierte Code `new T()` aufruft. | Von `WasmBehaviour` ableiten oder dem serialisierten Typ einen öffentlichen parameterlosen Konstruktor hinzufügen. |
| `CS0122` | 'Data.Data()' is inaccessible due to its protection level | Der parameterlose Konstruktor eines mit `[WasmSerialized]` markierten Typs ist privat. Dazu erscheint `WASM0001`. | Den Konstruktor öffentlich machen. |
| `WASM0001` | Class 'Hello' must have an accessible parameterless constructor | Der Quellcodegenerator des CCK meldet diesen Fehler, wenn der parameterlose Konstruktor eines `WasmBehaviour` oder eines mit `[WasmSerialized]` markierten Typs nicht zugänglich ist. Das Spiel erzeugt Behaviours mit `new T()`. | Den Konstruktor entfernen oder öffentlich machen. Die Initialisierung aus dem Konstruktor nach `Awake` oder `Start` verlagern. |

Warnungen wie `CS0169` (ein Feld wird nie verwendet) lassen den Build weiterlaufen. Das WASM-Modul 0.0.86 des CCK definiert für den Quellcodegenerator nur die Fehlerkennung `WASM0001`.

## Build-Fehler in Unity [#build-errors-in-unity]

Beim Erstellen eines Builds oder beim Upload sammelt das CCK die Skripte, installiert bei Bedarf die Toolchain und führt `dotnet publish` aus. Die [Build-Pipeline](build-pipeline.md) beschreibt die einzelnen Schritte und das generierte Projekt. Fehler lassen sich anhand der Meldungen in Unity eingrenzen.

Der Fortschrittsbalken nennt den aktuellen Schritt. „Installing .NET SDK“, „Installing WASI SDK“ und „Installing CCK Wasm Module“ bezeichnen einmalige Downloads nach `ChilloutVR/CVRBuildTools/` im lokalen Anwendungsdatenordner. Während der Kompilierung erscheinen „Compiling Wasm“ und „Compiling Scripts“. „Importing Compiled Wasm Module“ zeigt an, dass die Kompilierung abgeschlossen ist.

Das CCK liest die Standardausgabe und die Standardfehlerausgabe des Compilers zeilenweise. Enthält eine Zeile `: warning `, wird sie als Warnung protokolliert. Eine Zeile mit `: error ` zählt unabhängig von ihrer Kennung als Fehler, also auch bei `error CS`, `error NETSDK` oder `error WASM0001` aus dem Quellcodegenerator. Der Build schlägt fehl, wenn die Ausgabe eine Fehlerzeile enthält oder `dotnet publish` mit einem Exitcode ungleich 0 endet. Das CCK löst dann eine `WasmCompilationException` aus, die den Exitcode und alle Ausgabezeilen außer Warnungen enthält. Darauf folgt der Dialog „Script Compilation Failed“ mit dem Hinweis „Check logs for more info.“ Die Ursache steht in den rot dargestellten Zeilen und im Text der Ausnahme.

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code <code>.
<every output line that is not a warning>
```

Die Fehlerkennung lässt sich in den obigen Tabellen nachschlagen. Alternativ kann das Skript im Validator geprüft werden, der denselben Fehler mit Zeilen- und Spaltennummer meldet.

Ausgabezeilen ohne Warnung oder Fehler erscheinen nur dann in der Unity-Konsole, wenn im CCK-Kontrollfenster unter Settings die Option „Verbose Wasm Build“ aktiviert ist. Bei einem fehlgeschlagenen Build stehen sie unabhängig davon im Text der Ausnahme. Verläuft die Kompilierung erfolgreich, fehlt aber `Assets/WasmModule.wasm` weiterhin oder lässt sich die Datei nicht importieren, bricht der Build mit einer `FileNotFoundException` ab, die den Dateinamen enthält.

Vor CCK 4.0.3-Preview.2-WASM wertete das CCK nur Zeilen mit `error CS` und `error NETSDK` als Fehler und ließ den Exitcode unberücksichtigt. Bei einem Fehler wie `WASM0001` wurde der Build deshalb mit einer gegebenenfalls vorhandenen `Assets/WasmModule.wasm` fortgesetzt. Mit älteren CCK-Versionen erstellte Inhalte können daher ein veraltetes Modul enthalten oder ganz ohne Modul vorliegen. Bleibt eine Skriptänderung im Spiel ohne Wirkung oder erscheint `No WasmModuleAsset found` im Spiellog, sollte der Inhalt mit dem aktuellen CCK neu erstellt werden.

Bei Downloadfehlern erscheint `Failed to install .NET SDK 10.0.100-preview.5.25277.114`, `Failed to install WASI SDK 25.0` oder `Failed to install latest CCK Wasm Module`, gefolgt von der Ausnahme (meist einem Netzwerkfehler beim Herunterladen) und demselben Dialog. Vor einem erneuten Build sollte geprüft werden, ob der Editor `dot.net`, `github.com` und `files.chilloutvr.net` erreichen kann. Das CCK prüft die Exitcodes des .NET-Installationsskripts und des Aufrufs von `tar` zum Entpacken des WASI SDK. Schlägt einer der Aufrufe fehl, enthält die Ausnahme den Befehl, seinen Exitcode und seine Ausgabe. Hat die Installation dennoch den Ordner `local-dotnet` in `CVRBuildTools` in einem fehlerhaften Zustand hinterlassen, sollte er vor einem erneuten Build gelöscht werden. Dasselbe gilt für `wasi-sdk` oder `CCKWasmModule`, wenn einer dieser Ordner betroffen ist. Das CCK installiert die Toolchain nur in den Editor-Versionen für Windows und Linux. Hilfe bei einem stehen gebliebenen ersten Build oder bei `NETSDK1005` bietet der [Abschnitt zu Build-Problemen](troubleshooting.md#build-time).

Das CCK protokolliert beim Build außerdem für jeden persistenten UnityEvent-Aufruf mit einem Skript als Ziel eine Zeile mit `[RewireUnityEvents]`, etwa `Door.Open() -> TriggerScriptEvent`. Bleibt eine Schaltfläche ohne Wirkung, lässt sich hier nach ihrer Zielmethode suchen. Eine Zeile, die mit `-> no-op (disabled)` endet, oder eine Warnung mit `Unhandled argument mode` erklärt die Ursache. Den Vorgang beschreibt [Umleitung von Unity-Ereignissen](unity-events-rewiring.md).

Im CCK-Testmodus läuft das Modul im Editor, sodass Ausgaben über `Debug.Log` in der Unity-Konsole erscheinen. Das genügt für eine schnelle Prüfung. Die abschließende Kontrolle sollte im Spiel erfolgen, weil Besitzverhältnisse und Zugriffsprüfungen dort vor allem bei Avatarskripten anders funktionieren ([Berechtigungen](permissions.md) erläutert die Gründe) und der Dateispeicher im Editor eine neuere Implementierung als im Spiel verwendet ([Dateispeicher](file-storage.md#differences-in-the-current-game-build)).

## Debugging zur Laufzeit im Spiel [#runtime-debugging-in-the-game]

Sobald der Inhalt im Spiel geladen ist, protokolliert Unity die Meldungen des Spiels und der Skripte im Spiellog. Allgemeine Informationen dazu stehen unter [Spiellogs](/logs/). Die folgenden Abschnitte behandeln die Einträge zu WASM-Skripten.

### Speicherort des Spiellogs [#where-the-log-is]

Der aktuelle Spiel-Build legt `Player.log` in Unitys Ordner für dauerhafte Daten ab. Bei ChilloutVR ist das der Ordner `ChilloutVR\ChilloutVR` unter `AppData\LocalLow`. In den Fehlermeldungen des Spiels erscheint der Pfad als `AppData\LocalLow\ChilloutVR\ChilloutVR\player.log`.

| Betriebssystem | Ordner |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux mit Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` in der Steam-Bibliothek der Spielinstallation |

Unity legt bei jedem Spielstart eine neue Datei `Player.log` an und benennt die bisherige in `Player-prev.log` um. Das Log sollte daher vor einem Neustart des Spiels gesichert werden. Nach einem Neustart enthält `Player-prev.log` noch die Sitzung mit dem Fehler. Beim zweiten Neustart geht sie verloren.

### Zugriff auf den Logordner [#opening-the-logs-folder]

Im Hauptmenü befindet sich unter Settings in der Kategorie Support die Schaltfläche „Open Logs Folder“. Unter Windows öffnet sie den Explorer und markiert dort `Player.log`. Unter Proton startet die Schaltfläche den Explorer von Wine, der den Dateimanager der Desktop-Umgebung möglicherweise nicht öffnet. In diesem Fall lässt sich der oben genannte Ordner direkt aufrufen.

### Aufbau der Logeinträge [#what-the-log-looks-like]

Die Meldungen des Spiels enthalten einen Zeitstempel und den Namen der Methode, aus der die Meldung stammt, etwa `2026-12-08 21:44:10 (WasmScriptingBridge.Initialize:36 | Info) Scene loaded, setting up Wasm scripting for all objects.`. Bei Logzeilen aus Unitys Klasse `Debug` fehlt der Zeitstempel. Häufig folgen darauf einige Zeilen des Stacktraces.

`Debug.Log`, `Debug.LogWarning` und `Debug.LogError` sind in allen Inhaltstypen gebunden und übergeben den Text unverändert an Unitys `Debug.Log`, `LogWarning` und `LogError`. Da aus der Zeile nicht hervorgeht, welches Skript sie geschrieben hat, sollte jede Meldung mit einem durchsuchbaren Kürzel wie `[Door]` beginnen. Aussagekräftiger als eine bloße Bestätigung, dass eine bestimmte Stelle im Code erreicht wurde, sind die Werte, von denen das Skript abhängt (Besitzerkontext, Spieler-IDs, das Ergebnis von `WorldPermissions.CurrentPermissions`).

Lehnt das Spiel einen Aufruf ab oder schlägt dieser fehl, protokolliert es eine Zeile mit `threw ... dispatching to the wasm module to handle.` und reicht die Ausnahme an das Skript weiter. Der Abschnitt [Ausnahmen im Skript](#exceptions-in-your-script) zeigt, wie diese Meldung aussieht und wie sich die Ausnahme abfangen lässt.

### Ausnahmen im Skript [#exceptions-in-your-script]

Lehnt das Spiel einen Unity- oder CVR-Aufruf ab oder schlägt der Aufruf fehl, erscheinen im Log eine Zeile mit dem Namen des Aufrufs und dem Ausnahmetyp sowie anschließend die Ausnahme selbst. Der Name entspricht der internen Bezeichnung des Aufrufs im Spiel. So steht `FileStorage_fn_FileExists_1` für `FileStorage.FileExists` und `Transform_set_position_1` für das Setzen von `transform.position`.

```text
FileStorage_fn_FileExists_1 threw WasmAccessDeniedException, dispatching to the wasm module to handle.
WasmScripting.WasmAccessDeniedException: File Storage API is currently not permitted.
You must request permissions from the user and the user must accept.
```

Der Aufruf löst daraufhin im Skript eine Ausnahme aus. Welche Ausnahme in `catch` ankommt, hängt davon ab, wie das CCK das Modul erstellt hat.

| Build | Ausnahme in `catch` |
| --- | --- |
| Release: Build & Test und Uploads, sofern Enable Debugging deaktiviert ist | Bei jeder vom Spiel ausgelösten Ausnahme eine `WasmScripting.WasmRemoteException` mit der Meldung des Spiels, unabhängig vom Ausnahmetyp im Log. Ausnahmen aus dem eigenen Code behalten ihre Typen. |
| Debug: CCK-Testmodus in Unity oder Enable Debugging am `CCKWasmProjectDescriptor` | Jede innerhalb des Skriptcodes ausgelöste Ausnahme ist in einem Wrapper gekapselt, die eigentliche Ausnahme steht in `InnerException`. Die eigene Meldung `Message` des Wrappers enthält keine aussagekräftigen Informationen, und ein `catch` mit einem bestimmten Ausnahmetyp greift nicht. |

Daher sollte `Exception` abgefangen und `e.GetBaseException()` ausgewertet werden. Damit lässt sich bei beiden Build-Varianten die eigentliche Ausnahme ermitteln.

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

Die Typen `WasmRemoteException` und `WasmAccessDeniedException` dürfen in einem `catch` nicht angegeben werden. Unity kompiliert die Skripte ebenfalls, verwendet dazu jedoch die API des CCK. Dort fehlt `WasmRemoteException`, sodass die Kompilierung in Unity fehlschlägt. Beim WASM-Build befindet sich `WasmAccessDeniedException` nicht im Namensraum `WasmScripting`, sodass der CCK-Build mit `CS0246` fehlschlägt.

Ein Debug-Build hilft auch bei nicht abgefangenen Ausnahmen. Die protokollierte Fehlermeldung nennt die ursprüngliche Ausnahme und listet die durchlaufenen Anweisungen des Skriptcodes jeweils mit Datei und Zeilennummer auf. Für die Fehlersuche sollte Enable Debugging aktiviert und vor dem Upload wieder deaktiviert werden, weil ein Debug-Build nicht optimiert ist und bei jeder Anweisung zusätzlichen Aufwand verursacht.

Wird eine Ausnahme im Skriptcode nicht abgefangen, fängt die Laufzeitumgebung sie am Ende des Ereignisses ab, protokolliert sie als Fehler und der Inhalt bleibt in Betrieb. Bei Ereignissen, die in jedem Frame zugestellt werden, betrifft das mehr als nur den Aufruf eines einzelnen Behaviours. Alle aktivierten Behaviours erhalten `Update` (ebenso `LateUpdate`, `FixedUpdate` und die nachgelagerten Phasen) nacheinander in einem einzigen Durchlauf, dessen Reihenfolge sich nicht beeinflussen lässt (siehe [Ausführungsreihenfolge](events.md#execution-order)). Eine Ausnahme beendet den Durchlauf, sodass die noch ausstehenden Behaviours in diesem Frame keinen Aufruf erhalten. Deshalb sollten Ausnahmen in pro Frame ausgeführtem Code, der Funktionen des Spiels aufruft, abgefangen werden. Zwei Fälle weichen davon ab. Eine Ausnahme aus `OnWorldPermissionsChanged` wird von der Laufzeitumgebung nicht abgefangen. Das Ereignis endet daher beim auslösenden Skript und im Log erscheint eine `TrapException` anstelle der ursprünglichen Ausnahme (siehe [Weltberechtigungen](world-permissions.md#when-your-script-learns-the-answer)). Eine Ausnahme in `OnAfterDeserialize`, einem Konstruktor oder einem Feldinitialisierer beendet das gesamte Modul (siehe [Skriptausführung](architecture.md#when-your-script-throws)).

### Relevante Logzeilen [#log-lines-to-search-for]

| Suchbegriff | Bedeutung | Abhilfe |
| --- | --- | --- |
| `Scene loaded, setting up Wasm scripting for all objects.` | Erscheint beim Laden jeder Welt, bevor ihre Skripte starten. | Erscheint stattdessen `World processing was done late`, gilt der entsprechende Tabelleneintrag. |
| `Registering wasm for` | Ein Prop oder Avatar mit Skripten wird eingerichtet. | Fehlt die Zeile, wurde das Prop oder der Avatar ohne Skripte hochgeladen. |
| `No WasmModuleAsset found on` | Der Inhalt wurde mit Skripten, aber ohne kompiliertes Modul erstellt, sodass keines seiner Skripte läuft. | Den Inhalt mit dem aktuellen CCK neu erstellen und alle gemeldeten Fehler beheben (siehe oben). |
| `World processing was done late, WASM will not be available for this world.` | Das Spiel hat die Einrichtung der Skripte für die gesamte Welt übersprungen. | Die Ursache liegt außerhalb des Skripts. Die Welt erneut betreten. |
| `requires Self scope, the target object is ExternalContent` | `WasmAccessDeniedException`: Das Skript hat auf ein Objekt außerhalb seiner eigenen Welt, seines Props oder Avatars geschrieben. | Änderungen auf Objekte innerhalb des eigenen Inhalts beschränken. Siehe [Berechtigungen](permissions.md). |
| `requires Self owner context, this script runs as Other` | Der Aufruf funktioniert nur auf dem Client des Besitzers, etwa des Spielers, der das Prop gespawnt hat. | Zuerst `WasmUtils.GetOwnerContext()` prüfen oder eine Netzwerknachricht an den Besitzer senden. |
| `this script runs as None` | Ein Avatarskript hat eine Zugriffsprüfung ausgelöst. Im aktuellen Spiel-Build schlagen diese Prüfungen bei Avatarskripten ausnahmslos fehl. | Avatarskripte auf Aufrufe ohne Zugriffsprüfung beschränken oder die Logik in ein Prop oder eine Welt verlagern. |
| `File Storage API is currently not permitted.` | Eine Welt hat `FileStorage` aufgerufen, bevor der Spieler den Zugriff genehmigt hat. | Die Berechtigung mit `WorldPermissions.Request` anfordern und auf `OnWorldPermissionsChanged` warten. Siehe [Weltberechtigungen](world-permissions.md). |
| `only https protocol is allowed in http api` | Eine Anfrage für Weltberechtigungen enthielt eine Adresse ohne HTTPS. | Ausschließlich Adressen verwenden, die mit `https://` beginnen. |
| `WasmVM threw a trap exception:` | Beim Erzeugen der Behaviours des Inhalts und beim Wiederherstellen ihrer Feldwerte wurde ein Aufruf abgebrochen. Die Skripte des Inhalts gelten als abgestürzt und erhalten keine weiteren Ereignisse. | Den Meldungstext auswerten. Konstruktoren und Feldinitialisierer kurz halten. |
| `TrapException` | Ein Aufruf wurde abgebrochen, weil sein [Rechenbudget](limits.md#compute-budget) überschritten wurde, ein schwerwiegender Skriptfehler auftrat oder eine Ausnahme aus `OnWorldPermissionsChanged` nicht abgefangen wurde. Nach einem Abbruch mitten im Code aufgrund einer Budgetüberschreitung lässt sich die Ausführung nicht fortsetzen. Jeder weitere Aufruf des Inhalts protokolliert erneut einen Trap, bis der Inhalt neu geladen wird. | Rechenaufwendige Arbeit auf mehrere Frames verteilen und Ausnahmen in `OnWorldPermissionsChanged` abfangen. |
| `threw NullReferenceException` | Das Skript hat ein API-Element eines bereits zerstörten Objekts aufgerufen. | Vor der Verwendung einer gespeicherten Referenz mit `obj == null` (oder `obj.IsDestroyed()`) prüfen, ob das Objekt noch existiert. |
| `InvalidOperationException` mit `capped at 1000`, `must be a finite number`, `Uninitialized texture creation is not allowed`, `Texture dimensions are out of range` oder `Global shader properties must use an id` | Die Argumente haben eine Schutzprüfung nicht bestanden. | Die Argumente an die [Vorgaben der Schutzprüfungen](limits.md#guards) anpassen. |
| `NotImplementedException` | Der Aufruf ist vorhanden, in diesem Build aber noch nicht implementiert, etwa `World.Name` oder `Player.SetOriginPosition`. | Einen anderen Ansatz wählen. Siehe [CVR-API](api/cvr-bindings.md). |
| `Purposely crashing the WasmVM.` | Das Skript hat mit `CVRUtils.CrashVM()` die Skripte des Inhalts beendet. | Bei einem beabsichtigten Aufruf ist die Meldung zu erwarten. |
| `No WasmBehaviour Exists With Id:` | Der Inhalt benötigt ein Behaviour, das im Modul fehlt. Meist ist das Modul älter als die Szene. | Den Inhalt neu erstellen, damit Modul und Inhalt denselben Stand haben. |
| `Destroying the wrapper.` | Ein Objekt mit Skripten ließ sich nicht instanziieren und wurde vom Spiel entfernt. | Die folgende Ausnahme auswerten. |
| `Failed to stub unresolved import` | Das Spiel konnte einen der vom Modul verwendeten Aufrufe nicht vorbereiten. | Den Inhalt mit dem aktuellen CCK neu erstellen. |
| `Failed to load cached Wasm module` oder `Failed to cache Wasm module for asset` | Nur der Zugriff auf den Modulcache ist fehlgeschlagen. Das Modul wird daraufhin aus dem Bundle kompiliert. | Die Meldung allein ist unbedenklich. |
| `[Outbound] Dropped` | Beim Versand eines Bündels von Netzwerknachrichten trat eine Ausnahme auf, sodass die Nachrichten verloren gingen. | Weniger Nachrichten senden. Siehe [Netzwerk](networking.md). |

Manche Fehler hinterlassen keine Spuren im Log. Ein nur in Welten verfügbarer Aufruf bleibt in Props und Avataren wirkungslos. Das Spiel verwirft eine Netzwerknachricht ohne Logeintrag, wenn sie größer als 8113 Bytes ist oder nicht mehr in die 256 KB große Warteschlange passt. Ein UnityEvent ruft eine Zielmethode ohne `[ExternallyVisible]` nie auf. Auch eine vom Spieler ignorierte Berechtigungsanfrage wird nirgends protokolliert. In diesen Fällen liefern nur der Validator und die mit einem Kürzel versehenen Ausgaben der Skripte über `Debug.Log` Anhaltspunkte.

## Arbeitsablauf für KI-Assistenten [#for-ai-assistants]

Bei der KI-gestützten Erstellung von ChilloutVR-Skripten gilt für jedes Skript derselbe Ablauf.

1. Den vorgesehenen Inhaltstyp erfragen oder ermitteln. Ob das Skript für eine Welt, ein Prop oder einen Avatar bestimmt ist, entscheidet darüber, welche APIs funktionieren.
2. Das Skript ausschließlich mit dokumentierten APIs schreiben. Jedes API-Element von CVR und Unity in der interaktiven [Übersicht der API-Bindungen](api/bindings-surface.mdx), unter [CVR-API](api/cvr-bindings.md) oder im Validator nachschlagen. Keine APIs, Überladungen oder Hilfsmethoden erfinden.
3. Bei erreichbarem cvr.wiki das Skript prüfen. Dazu das Tool `validate_script` am MCP-Server unter `https://cvr.wiki/api/mcp` aufrufen oder `POST https://cvr.wiki/api/validate` mit einem `User-Agent` verwenden, der den Client identifiziert. `target` auf den vorgesehenen Inhaltstyp setzen. Skripte, die aufeinander verweisen, gemeinsam in `files` übergeben. Alle Diagnosen der Stufe Fehler beheben und die Prüfung wiederholen, bis `success` den Wert true annimmt. Hat `compiler` den Wert `unavailable`, darauf hinweisen, dass die C#-Kompilierung nicht geprüft werden konnte.
4. Ist cvr.wiki nicht erreichbar, auf weitere Versuche verzichten. Viele KI-Sandboxes erlauben nur Zugriffe auf eine feste Liste von Websites, sodass die Anfrage bereits in der Sandbox scheitert. Das Skript weitergeben und darum bitten, es in den [Skriptvalidator](validator.mdx) einzufügen und die gemeldeten Fehler zurückzusenden. Auf claude.ai lässt sich alternativ `cvr.wiki` in den Einstellungen zu den erlaubten Domains hinzufügen oder `https://cvr.wiki/api/mcp` als benutzerdefinierter Connector einrichten.
5. Auch die Warnungen prüfen. `CVR0101`, `CVR0102` und `CVR0103` bedeuten, dass sich das Skript zwar kompilieren lässt, aber in bestimmten Inhaltstypen wirkungslos bleibt oder fehlschlägt. `CVR0018` und `CVR0021` weisen auf fehlendes `[ExternallyVisible]` hin.
6. Anhand von `summary` mitteilen, in welchen Inhaltstypen das Skript funktioniert und welche Einrichtung im Inspector erforderlich ist (Verknüpfungen der UnityEvents, `includedScripts`, Weltberechtigungen).

Lässt sich ein Skript laut Rückmeldung kompilieren, funktioniert aber im Spiel nicht, sollte zur Diagnose das Spiellog angefordert werden.

1. Den Inhaltstyp (Welt, Prop oder Avatar), die Besitzverhältnisse (wer das Prop gespawnt bzw. die Welt hochgeladen hat) sowie das erwartete und tatsächliche Verhalten erfragen.
2. Mit dem folgenden Nachrichtentext erklären, wie sich das Spiellog sichern lässt.
3. Im Log nach den Zeilen aus der [obigen Tabelle](#log-lines-to-search-for), den Kürzeln der eigenen `Debug.Log`-Meldungen sowie den Namen der eigenen Klassen und Methoden suchen.
4. Enthält das Log keine Hinweise, vor und nach der fehlerhaften Stelle Ausgaben mit einem Kürzel über `Debug.Log` ergänzen, das Skript erneut validieren und ein neues Log anfordern.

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

Eine erfolgreiche Kompilierung allein reicht als Nachweis für ein funktionierendes Skript nicht aus, weil der Validator weder die Szene noch die Verknüpfungen im Inspector oder die anderen Spieler kennt. Empfohlen werden sollten ausschließlich APIs, die in der interaktiven Übersicht der API-Bindungen oder im Validator zu finden sind. Bei Rückmeldungen zum Log genügen die relevanten Zeilen als Zitat.

## Verwandte Themen [#related]

Der [Skriptvalidator](validator.mdx) enthält den Editor und die zugehörige API-Referenz, während die [Fehlerbehebung](troubleshooting.md) häufige Fehler nach Symptomen ordnet. Die [Build-Pipeline](build-pipeline.md) erklärt den Build. Die zu den Logmeldungen gehörenden Laufzeitregeln stehen unter [Grenzwerte](limits.md), [Berechtigungen](permissions.md), [Laufzeitzyklus](runtime-lifecycle.md) und [Netzwerk](networking.md). Die Vorgaben für KI-Assistenten finden sich unter [KI-gestützte Skripterstellung](ai-assisted-authoring.md).
