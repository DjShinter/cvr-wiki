---
title: Compilerfehler und Debugging
description: "Fehlerdiagnose für WASM-Skripte in ChilloutVR anhand der Kennungen des Skriptvalidators, der Build-Fehler in Unity und der Meldungen im Spiellog."
tags: [wasm, troubleshooting, validator, debugging, ai]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "bd832f3ae8cf"
---

Fehler in WASM-Skripten fallen an drei Stellen auf. Der Skriptvalidator auf cvr.wiki meldet Diagnosen des C#-Compilers (`CS` und `WASM`) sowie Verstöße gegen ChilloutVR-Regeln (`CVR`). Die Unity-Konsole zeigt Fehler beim Erstellen des Moduls mit dem CCK, während das Spiel Meldungen zur Laufzeit in `Player.log` schreibt. Zuerst sollten alle Validatorfehler behoben und anschließend die Build-Fehler in der Unity-Konsole untersucht werden. Lässt sich das Skript kompilieren, funktioniert aber im Spiel nicht, sollte `Player.log` vor dem nächsten Spielstart gesichert werden.

## Fehlerquellen und Diagnose [#where-errors-come-from]

Auf dem Weg ins Spiel durchläuft ein Skript drei Prüfungen, deren Meldungen an unterschiedlichen Stellen erscheinen.

| Phase | Fundstelle | Kennungen oder Suchbegriffe | Erfasste Probleme |
| --- | --- | --- | --- |
| 1. Validierung | [Skriptvalidator](validator.mdx), `POST https://cvr.wiki/api/validate` oder das MCP-Tool `validate_script` | `CS####`, `WASM####` (Quelle `roslyn`) und `CVR####` (Quelle `cvr`) | C#-Fehler aus der tatsächlichen Kompilierung mit dem WASM-Modul 0.0.86 des CCK und dessen Quellcodegenerator. Hinzu kommen Verstöße gegen ChilloutVR-Regeln, etwa fehlende API-Bindungen, nur in Welten verfügbare Aufrufe in Props oder Avataren, entfernte Komponenten sowie fehlendes `partial` oder `[ExternallyVisible]`. |
| 2. CCK-Build in Unity | Unity-Konsole, anschließend der Dialog „Script Compilation Failed“ | `error CS`, `error NETSDK`, `error WASM`, `WasmCompilationException` | Dieselben Compilerfehler, jetzt für alle vom Build erfassten Skripte, sowie Fehler beim Herunterladen und Installieren der Toolchain. |
| 3. Laufzeit im Spiel | `Player.log` im Datenordner des Spiels | Unter anderem `WasmAccessDeniedException`, `TrapException` und `No WasmModuleAsset found` | Zugriffsprüfungen, überschrittene Rechenbudgets, Schutzprüfungen, fehlende Module, Weltberechtigungen, Netzwerkfehler und Ausgaben des Skripts über `Debug.Log`. |

Die Diagnose erfolgt in dieser Reihenfolge, weil ein Skript mit Validatorfehlern auch beim CCK-Build scheitert. Bleibt es trotz erfolgreichem Build zur Laufzeit ohne Wirkung, ist das Spiellog nach den ersten beiden Prüfungen die einzige weitere Anlaufstelle.

## ChilloutVR-Prüfungen anhand von CVR-IDs [#chilloutvr-checks-cvr-ids]

Der Validator kennzeichnet diese Diagnosen mit `source: "cvr"`. Die Bedeutung einer ID bleibt unverändert. Im Automatikmodus gilt jeweils die zuerst genannte Stufe. Ist ein Inhaltstyp (`world`, `prop` oder `avatar`) ausgewählt, gilt für die inhaltsspezifischen Prüfungen `CVR0101` bis `CVR0104` die zweite Stufe.

| ID | Stufe | Bedeutung | Abhilfe |
| --- | --- | --- | --- |
| `CVR0001` | Fehler | Klammern ohne Gegenstück (`{` `(` `[`) oder ein fehlender Abschluss bei einer Zeichenkette, einer interpolierten Zeichenkette, einem Zeichenliteral oder einem Blockkommentar. | Die in der Meldung bezeichnete Klammer bzw. das Literal schließen. Dadurch entfallen häufig auch nachfolgende Fehler. |
| `CVR0002` | Fehler | Eine `using`-Direktive verweist auf einen Namensraum, den es in der Sandbox nicht gibt, etwa `System.IO`, `System.Net` oder `System.Runtime.InteropServices`. | Das betreffende `using` samt dem davon abhängigen Code entfernen. Alternativen stehen unter [Nicht verfügbare APIs](api/not-exposed.md). |
| `CVR0003` | Fehler | Der Typ ist in der Sandbox nicht verfügbar, etwa `UnityEngine.Application` oder `System.IO.File`. | Eine Alternative mit API-Bindung verwenden, in einer Welt etwa `FileStorage` anstelle von `File`. |
| `CVR0004` | Fehler | Das Attribut `[DllImport]` ist unzulässig, weil das Modul keine nativen Bibliotheken laden kann. | Das Attribut entfernen, da der Zugriff auf nativen Code nicht unterstützt wird. |
| `CVR0005` | Warnung | Verwendung von Reflection über `Activator.CreateInstance`, `Type.GetType`, `.GetMethod(`, `Reflection.Emit` oder `dynamic`. Beim Standard-Build ist `IlcDisableReflection` gesetzt. | Auf `switch` oder eine Tabelle mit Delegates ausweichen. Alternativ am `CCKWasmProjectDescriptor` die Einstellung `enableReflection` aktivieren, wodurch das Modul größer wird. |
| `CVR0006` | Fehler | Die Klasse erbt von `MonoBehaviour`. | Als Basisklasse `WasmScripting.WasmBehaviour` verwenden. |
| `CVR0007` | Warnung | Da keine Klasse in der Datei von `WasmBehaviour` erbt, findet die Build-Suche darin keine ausführbare Skriptklasse. | Bei einer Datei mit Hilfscode ist das erwartbar. Andernfalls die Skriptklasse von `WasmBehaviour` ableiten. |
| `CVR0008` | Warnung | Bei einer `WasmBehaviour`-Klasse oder einem mit `[WasmSerialized]` markierten Typ fehlt `partial`. | Den Typ als `public partial class` deklarieren. Bei einem `WasmBehaviour` bricht auch die Kompilierung mit `CS0260` ab. |
| `CVR0009` | Warnung | WASM löst das Unity-Ereignis nicht aus, etwa `OnGUI` oder `OnApplicationQuit`. In `WasmBehaviour` ist dafür nur ein leerer Stub vorhanden. | Die Logik in ein Ereignis verlagern, das WASM auslöst. Die verfügbaren Aufrufe beschreibt [Ereignisse](events.md). |
| `CVR0010` | Info | Liste der im Skript implementierten Unity-Ereignisse. | Keine Korrektur erforderlich. Die Liste lässt sich mit den erwarteten Ereignissen abgleichen, da falsch geschriebene Ereignisnamen darin fehlen. |
| `CVR0011` | Info | Liste der im Skript implementierten Spielereignisse. | Dieselbe Prüfung wie bei `CVR0010`. |
| `CVR0012` | Fehler | Das aufgerufene API-Element eines CVR-Typs fehlt in den CCK-Stubs. Die Meldung nennt die vorhandenen Methoden und den ähnlichsten Treffer. | Eine der aufgeführten Methoden verwenden und sich auf dokumentierte Hilfsmethoden beschränken. |
| `CVR0013` | Warnung | Der Binder des Spiels stellt ein API-Element eines gebundenen Unity-Typs nicht bereit. Die Meldung nennt den ähnlichsten Treffer. | Den Tippfehler berichtigen oder ein gebundenes API-Element aus der [Übersicht der API-Bindungen](api/bindings-surface.mdx) verwenden. |
| `CVR0014` | Warnung | Der Typ einer lokalen Variablen hat keine API-Bindung, ist im CCK nicht vorhanden und ist im Skript nicht deklariert. | Das fehlende `using` ergänzen oder den Typ gemeinsam mit allen Skripten prüfen (siehe `CS0246` weiter unten). |
| `CVR0015` | Warnung | Bei einem Feld fehlt der Typ in den API-Bindungen, im CCK und im Skript. | Dieselbe Korrektur wie bei `CVR0014`. |
| `CVR0016` | Info | Der Inhalt eines privaten Felds ohne `[WasmSerialized]` bleibt bei der Serialisierung nicht erhalten. | Falls der Wert erhalten bleiben muss, `[WasmSerialized]` ergänzen. Andernfalls ist keine Änderung nötig. Einzelheiten stehen unter [Serialisierung](serialization.md). |
| `CVR0017` | Warnung | Für einen Oberflächentyp wie `UnityEngine.UI.Button` oder `TMP_InputField` gibt es keinen eigenen Binder. | Die Oberfläche im Inspector über persistente UnityEvents mit dem Skript verknüpfen und direkte Methodenaufrufe aus dem Skript vermeiden. |
| `CVR0018` | Info | Eine öffentliche, nicht statische `void`-Methode mit höchstens einem Argument, die kein Ereignis implementiert. Wird sie über ein UnityEvent aufgerufen, ist `[ExternallyVisible]` erforderlich. | Das Attribut `[ExternallyVisible]` an allen Methoden ergänzen, die von einer Schaltfläche, einem Toggle oder einem `CVRInteractable` aufgerufen werden. |
| `CVR0019` | Warnung | Die mit `[ExternallyVisible]` markierte Methode ist nicht öffentlich. | Die Methode als `public` deklarieren. |
| `CVR0020` | Warnung | Eine mit `[ExternallyVisible]` markierte Methode erwartet mehr als ein Argument, obwohl persistente Aufrufe höchstens eines übergeben. | Ein einzelnes Argument vom Typ `int`, `float`, `string`, `bool` oder `Object` vorsehen. |
| `CVR0021` | Warnung | Die Aufrufe `TriggerScriptEvent("Name")` oder `SendCustomEvent("Name")` finden die Methode nicht anhand ihres Namens, da ihr `[ExternallyVisible]` fehlt. | Die Zielmethode mit `[ExternallyVisible]` markieren. |
| `CVR0101` | Warnung, Fehler | Ein Prop oder Avatar ruft eine API auf, die nur in Welten verfügbar ist. Das Modul wird geladen, doch der Aufruf bleibt wirkungslos und liefert Standardwerte. | Den Aufruf mit `#if CVR_SCRIPTING_CONTEXT_WORLD` auf Welten beschränken oder die Logik in eine Welt verlagern. |
| `CVR0102` | Warnung, Fehler | Das Spiel entfernt Komponenten dieses Typs aus dem betreffenden Inhaltstyp, sodass `GetComponent` keine Instanz findet. | Eine Komponente verwenden, die für diesen Inhaltstyp auf der Positivliste steht. |
| `CVR0103` | Info, Fehler | Die API löst bei diesem Inhaltstyp eine Ausnahme aus. Im aktuellen Spiel-Build gilt das in Avatarskripten für jedes API-Element mit Zugriffsprüfung. | Den Aufruf in diesem Inhaltstyp vermeiden. Einzelheiten stehen unter [Berechtigungen](permissions.md). |
| `CVR0104` | Info, Warnung | Die Komponente bleibt nur auf dem lokalen Avatar erhalten. | Berücksichtigen, dass die Komponente in den Kopien des Avatars auf anderen Clients fehlt. |
| `CVR0105` | Info, Warnung | Für Props und Avatare sind nur bestimmte Überladungen eines API-Elements gebunden. Im aktuellen Spiel-Build gibt es keinen solchen Fall, deshalb ist diese Diagnose derzeit nicht zu erwarten. | Die auf der Typseite genannte Überladung verwenden oder den Aufruf in ein Weltskript verlagern. |

Sobald eine der beiden Quellen eine Diagnose der Stufe Fehler meldet, nimmt `success` in der Antwort den Wert false an. Da die CVR-Prüfungen Dateien einzeln lesen, müssen alle beteiligten Skripte gemeinsam in `files` übergeben werden. Andernfalls kann ein Typ aus einem anderen Skript die Diagnose `CVR0014` oder `CVR0015` auslösen.

## C#-Compilerfehler [#c-compiler-errors]

Die Diagnosen von `roslyn` entstehen bei der Kompilierung mit dem WASM-Modul des CCK und entsprechen deshalb den Fehlermeldungen von Unity beim CCK-Build. Die Tabelle nennt häufige Fehler mit Originalmeldungen des Skriptvalidators und der jeweiligen Ursache in ChilloutVR.

| ID | Meldung (gekürzt) | Ursache in ChilloutVR | Abhilfe |
| --- | --- | --- | --- |
| `CS0260` | Missing partial modifier on declaration of type 'Hello'; another partial declaration of this type exists | Für Serialisierung und Ereigniszustellung ergänzt der Quellcodegenerator des CCK jedes `WasmBehaviour` um eine zweite `partial`-Deklaration. | Die Klasse als `public partial class Hello : WasmBehaviour` deklarieren. |
| `CS1061` | 'Transform' does not contain a definition for 'positon' | Ein Tippfehler oder ein API-Element, das in den Shim-Assemblies fehlt. Dazu erscheint `CVR0013` mit einem Vorschlag. | Das vorgeschlagene API-Element verwenden oder in der [Übersicht der API-Bindungen](api/bindings-surface.mdx) nachschlagen. |
| `CS0117` | 'Networking' does not contain a definition for 'SendMesage' | Das statische API-Element fehlt am CVR-Typ. Die zusätzlich ausgegebene Diagnose `CVR0012` nennt die vorhandenen Methoden. | Eine der aufgeführten Methoden verwenden. |
| `CS0246` | The type or namespace name 'DoorController' could not be found | Entweder fehlt ein `using` oder der Typ ist in einem anderen Skript deklariert, das bei der Kompilierung nicht berücksichtigt wurde. | Das fehlende `using` ergänzen. Im Skriptvalidator alle Skripte in `files` übergeben. In Unity muss das andere Skript zu einem `WasmBehaviour` in der Hierarchie gehören oder im `CCKWasmProjectDescriptor` unter `includedScripts` aufgeführt sein. Hilfsklassen, die keine Behaviours sind, müssen dort eingetragen werden. |
| `CS0103` | The name 'Application' does not exist in the current context | Eine Variable ist nicht deklariert oder ein Unity-Typ fehlt im Shim. Im zweiten Fall akzeptiert der Unity-Editor den Code bei seiner eigenen Kompilierung, während die WASM-Kompilierung fehlschlägt. Bei Typen, die in der Sandbox fehlen, erscheint zusätzlich `CVR0003`. | Die Variable deklarieren oder den Typ durch einen Typ mit API-Bindung ersetzen. |
| `CS0029` | Cannot implicitly convert type 'string' to 'int' | Die Typen sind nicht kompatibel. Häufig wurde dabei ein falscher Rückgabetyp für eine CVR-Methode angenommen. | Die Signatur unter [CVR-Hostfunktionen](api/cvr-bindings.md) nachschlagen und die Typumwandlung explizit vornehmen. |
| `CS0115` | 'Hello.Update()': no suitable method found to override | Unity-Ereignisse in `WasmBehaviour` werden am Namen erkannt und erfordern daher keine überschriebene Methode. | `override` entfernen und die Methode als `void Update()` deklarieren. |
| `CS7036` | There is no argument given that corresponds to the required parameter 'id' of 'MonoBehaviour.MonoBehaviour(long)' | Die Basisklasse `MonoBehaviour` hat im Shim keinen parameterlosen Konstruktor, weshalb auch `CVR0006` erscheint. Bei einem `[WasmSerialized]`-Typ, dessen einziger Konstruktor Parameter verlangt, tritt derselbe Fehler auf, weil der generierte Code `new T()` aufruft. | Von `WasmBehaviour` ableiten oder dem serialisierten Typ einen öffentlichen parameterlosen Konstruktor hinzufügen. |
| `CS0122` | 'Data.Data()' is inaccessible due to its protection level | Der parameterlose Konstruktor eines `[WasmSerialized]`-Typs ist privat. Dazu erscheint `WASM0001`. | Den Konstruktor öffentlich machen. |
| `WASM0001` | Class 'Hello' must have an accessible parameterless constructor | Der Quellcodegenerator des CCK meldet diesen Fehler, wenn der parameterlose Konstruktor eines `WasmBehaviour` oder eines `[WasmSerialized]`-Typs nicht zugänglich ist. Das Spiel erzeugt Behaviours mit `new T()`. | Den Konstruktor entfernen oder öffentlich machen. Die Initialisierung aus dem Konstruktor nach `Awake` oder `Start` verlagern. |

Warnungen wie `CS0169` für ungenutzte Felder lassen den Build weiterlaufen. Das WASM-Modul 0.0.86 des CCK definiert für den Quellcodegenerator nur die Fehlerkennung `WASM0001`.

## Build-Fehler in Unity [#build-errors-in-unity]

Beim Erstellen eines Builds oder beim Upload sammelt das CCK die Skripte, installiert bei Bedarf die Toolchain und führt `dotnet publish` aus. Die [Build-Pipeline](build-pipeline.md) beschreibt die einzelnen Schritte und das generierte Projekt. Fehler lassen sich anhand des angezeigten Schritts und der Meldungen in der Unity-Konsole eingrenzen.

Der Fortschrittsbalken nennt den aktuellen Schritt. „Installing .NET SDK“, „Installing WASI SDK“ und „Installing CCK Wasm Module“ bezeichnen einmalige Downloads nach `ChilloutVR/CVRBuildTools/` im lokalen Anwendungsdatenordner. Während der Kompilierung erscheinen „Compiling Wasm“ und „Compiling Scripts“. „Importing Compiled Wasm Module“ zeigt an, dass die Kompilierung abgeschlossen ist.

`WasmBuildUtility` in `Assembly-CSharp-Editor.dll` liest die Standardausgabe und die Standardfehlerausgabe des Compilers zeilenweise. Eine Zeile mit `: warning ` wird als Warnung protokolliert. Enthält eine Zeile `: error `, zählt sie unabhängig von ihrer Kennung als Fehler, also auch bei `error CS`, `error NETSDK` oder `error WASM0001` aus dem Quellcodegenerator. Der Build schlägt fehl, wenn die Ausgabe eine Fehlerzeile enthält oder `dotnet publish` mit einem Exitcode ungleich null endet. Das CCK löst dann eine `WasmCompilationException` aus, die den Exitcode und alle Ausgabezeilen außer Warnungen enthält. Darauf folgt der Dialog „Script Compilation Failed“ mit dem Hinweis „Check logs for more info.“ Die Ursache steht ausschließlich in den roten Zeilen und im Text der Ausnahme.

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code <code>.
<every output line that is not a warning>
```

Die Fehlerkennung lässt sich in den Tabellen oben nachschlagen. Alternativ kann das Skript in den Skriptvalidator eingefügt werden, der denselben Fehler mit Zeilen- und Spaltennummer meldet.

Ausgabezeilen ohne Warnung oder Fehler erscheinen nur dann in der Konsole, wenn im CCK-Kontrollfenster unter Settings die Option „Verbose Wasm Build“ aktiv ist. Bei einem fehlgeschlagenen Build stehen diese Zeilen unabhängig von der Einstellung im Text der Ausnahme. Verläuft die Kompilierung erfolgreich, fehlt aber `Assets/WasmModule.wasm` oder lässt sich die Datei nicht importieren, bricht der Build mit einer `FileNotFoundException` ab, die den Dateinamen enthält.

Vor CCK 4.0.3-Preview.2-WASM wertete das CCK nur Zeilen mit `error CS` und `error NETSDK` als Fehler und ließ den Exitcode unberücksichtigt. Bei einem Fehler vom Typ `WASM0001` wurde der Build deshalb mit einer gegebenenfalls vorhandenen `Assets/WasmModule.wasm` fortgesetzt. Mit älteren CCK-Versionen erstellte Inhalte können daher ein veraltetes Modul enthalten oder ganz ohne Modul vorliegen. Bleibt eine Skriptänderung im Spiel ohne Wirkung oder erscheint `No WasmModuleAsset found` im Spiellog, sollte der Inhalt mit dem aktuellen CCK neu erstellt werden.

Bei einem Downloadfehler erscheint `Failed to install .NET SDK 10.0.100-preview.5.25277.114`, `Failed to install WASI SDK 25.0` oder `Failed to install latest CCK Wasm Module`, gefolgt von der Ausnahme und demselben Dialog. Meist nennt die Ausnahme einen Netzwerkfehler beim Herunterladen. Vor einem erneuten Build sollte geprüft werden, ob der Editor `dot.net`, `github.com` und `files.chilloutvr.net` erreichen kann. Das CCK prüft sowohl den Exitcode des .NET-Installationsskripts als auch den des `tar`-Aufrufs zum Entpacken des WASI SDK. Schlägt einer der Aufrufe fehl, enthält die Ausnahme den Befehl, seinen Exitcode und seine Ausgabe. Hat die Installation den Ordner `local-dotnet` in `CVRBuildTools` in einem fehlerhaften Zustand hinterlassen, sollte er vor einem erneuten Build gelöscht werden. Dasselbe gilt für `wasi-sdk` oder `CCKWasmModule`, wenn einer dieser Ordner betroffen ist. Die Toolchain wird nur in den Editor-Versionen für Windows und Linux installiert. Hilfe bei einem stehen gebliebenen ersten Build oder bei `NETSDK1005` bietet der [Abschnitt zu Build-Problemen](troubleshooting.md#build-time).

Beim Build protokolliert das CCK für jeden persistenten UnityEvent-Aufruf mit einem Skript als Ziel eine Zeile mit `[RewireUnityEvents]`, etwa `Door.Open() -> TriggerScriptEvent`. Bleibt eine Schaltfläche ohne Wirkung, lässt sich hier nach der Zielmethode suchen. Endet die Zeile mit `-> no-op (disabled)` oder erscheint eine Warnung mit `Unhandled argument mode`, steht dort die Ursache. Den Ablauf beschreibt [Umleitung von Unity-Ereignissen](unity-events-rewiring.md).

Im CCK-Testmodus läuft das Modul im Editor, sodass Ausgaben über `Debug.Log` in der Unity-Konsole erscheinen. Das genügt für eine schnelle Prüfung. Die abschließende Kontrolle sollte im Spiel erfolgen, weil Besitz und Zugriffsprüfungen dort vor allem bei Avatarskripten anders funktionieren. Die Gründe erläutert [Berechtigungen](permissions.md).

## Debugging zur Laufzeit [#runtime-debugging-in-the-game]

Sobald der Inhalt im Spiel geladen ist, schreibt Unity die Meldungen des Hosts und des Skripts in das Spiellog. Allgemeine Informationen zur Datei stehen unter [Spiellogs](/logs/). Die folgenden Abschnitte behandeln die Einträge zu WASM-Skripten.

### Speicherort des Spiellogs [#where-the-log-is]

Der aktuelle Spiel-Build legt `Player.log` im Unity-Ordner für dauerhafte Daten ab. Bei ChilloutVR ist das der Ordner `ChilloutVR\ChilloutVR` unter `AppData\LocalLow`. In den Fehlermeldungen des Spiels erscheint der Pfad als `AppData\LocalLow\ChilloutVR\ChilloutVR\player.log`.

| Betriebssystem | Ordner |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux mit Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` in der Steam-Bibliothek der ChilloutVR-Installation |

Bei jedem Spielstart legt Unity eine neue Datei `Player.log` an und benennt die bisherige Datei in `Player-prev.log` um. Daher sollte das Spiellog vor einem Neustart gesichert werden. Nach einem Neustart steht die Sitzung mit dem Fehler noch in `Player-prev.log`. Beim zweiten Neustart geht sie verloren.

### Zugriff auf den Logordner [#opening-the-logs-folder]

Im Hauptmenü befindet sich die Schaltfläche „Open Logs Folder“ unter Settings in der Kategorie Support. Unter Windows öffnet sie den Explorer und markiert dort `Player.log`. Unter Proton startet sie den Explorer von Wine, der den Dateimanager der Desktop-Umgebung möglicherweise nicht öffnet. In diesem Fall lässt sich der oben genannte Ordner direkt aufrufen.

### Aufbau der Logeinträge [#what-the-log-looks-like]

Die Meldungen des Spiels enthalten einen Zeitstempel und die Methode, aus der die Meldung stammt, etwa `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` Bei Einträgen aus Unitys Klasse `Debug` fehlt der Zeitstempel. Häufig folgen darauf einige Zeilen des Stacktraces.

`Debug.Log`, `Debug.LogWarning` und `Debug.LogError` sind in allen Inhaltstypen gebunden und übergeben den Text unverändert an Unitys `Debug.Log`, `LogWarning` und `LogError`. Da aus der Zeile nicht hervorgeht, welches Skript sie geschrieben hat, sollte jede Meldung mit einem durchsuchbaren Kürzel wie `[Door]` beginnen. Eine Meldung, die nur bestätigt, dass der Code bis zu einer bestimmten Stelle ausgeführt wurde, reicht zur Diagnose oft nicht aus. Aussagekräftiger sind Werte, von denen das Skript abhängt, etwa der Besitzerkontext, Spieler-IDs oder das Ergebnis von `WorldPermissions.CurrentPermissions`.

Löst eine Bindung eine Ausnahme aus, protokolliert der Host `<import> threw <ExceptionType>, dispatching to the wasm module to handle.` zusammen mit der vollständigen Ausnahme und reicht diese anschließend an das Skript weiter, das sie abfangen kann. Am Namen des Imports, beispielsweise `FileStorage_fn_FileExists_1`, lässt sich die fehlgeschlagene API erkennen. Fängt das Skript die Ausnahme nicht ab, wird die Meldung meist unmittelbar danach erneut ausgegeben, diesmal mit einer vorangestellten Hexadezimaladresse.

### Relevante Logzeilen [#log-lines-to-search-for]

| Suchbegriff | Bedeutung | Abhilfe |
| --- | --- | --- |
| `Scene loaded, setting up Wasm scripting for all objects.` | Das Spiel richtet das Modul der Welt ein. | Fehlt die Zeile in einer Welt mit Skripten, hat die Welt keinen `WasmVMAnchor` und muss neu erstellt werden. |
| `Registering wasm for` | Das Spiel richtet ein Prop oder einen Avatar mit einem WASM-Modul ein. | Fehlt die Zeile, wurde der Inhalt ohne Modul hochgeladen. |
| `No WasmModuleAsset found on` | Der Inhalt hat zwar einen `WasmVMAnchor`, enthält aber kein Modul, sodass keines seiner Skripte läuft. | Den Inhalt mit dem aktuellen CCK neu erstellen und alle gemeldeten Fehler beheben (siehe oben). |
| `World processing was done late, WASM will not be available for this world.` | Der Host hat die Einrichtung von WASM für die gesamte Welt übersprungen. | Die Welt erneut betreten, da die Ursache außerhalb des Skripts liegt. |
| `requires Self scope, the target object is ExternalContent` | Die `WasmAccessDeniedException` tritt auf, wenn das Skript auf ein Objekt außerhalb des Wurzelobjekts seines Inhalts schreibt. | Änderungen auf Objekte unterhalb des eigenen Wurzelobjekts beschränken. Einzelheiten stehen unter [Berechtigungen](permissions.md). |
| `requires Self owner context, this script runs as Other` | Der Aufruf ist nur auf dem Client des Besitzers möglich, etwa auf dem Client des Spielers, der das Prop gespawnt hat. | Zuerst `WasmUtils.GetOwnerContext()` prüfen oder eine Netzwerknachricht an den Besitzer senden. |
| `this script runs as None` | Ein Avatarskript hat eine Zugriffsprüfung ausgelöst. Im aktuellen Spiel-Build schlägt jede solche Prüfung in Avatarskripten fehl. | Avatarskripte auf Aufrufe ohne Zugriffsprüfung beschränken oder die Logik in ein Prop oder eine Welt verlagern. |
| `File Storage API is currently not permitted.` | Die Welt hat `FileStorage` aufgerufen, bevor der Spieler den Zugriff erlaubt hat. | Die Berechtigung über `WorldPermissions.Request` anfordern und auf `OnWorldPermissionsChanged` warten. Einzelheiten stehen unter [Weltberechtigungen](world-permissions.md). |
| `only https protocol is allowed in http api` | Eine Anfrage für Weltberechtigungen enthielt eine Adresse ohne HTTPS. | Ausschließlich Adressen verwenden, die mit `https://` beginnen. |
| `WasmVM threw a trap exception:` | Beim Erzeugen oder Laden eines Behaviours ist ein Trap aufgetreten, sodass die VM als abgestürzt gilt und keine weiteren Ereignisse empfängt. | Den Text der Meldung auswerten. `Awake`, `Start` und Feldinitialisierer kurz halten und Ausnahmen dort abfangen. |
| `TrapException` | Während eines Ereignisses ist ein Trap aufgetreten. Der Aufruf hat entweder sein [Rechenbudget](limits.md#compute-budget) überschritten oder im Gast kam es zu einer unbehandelten Ausnahme bzw. zu einem ungültigen Speicherzugriff. Die VM läuft weiter, sodass der Fehler erneut auftreten kann. | Rechenaufwendige Arbeit auf mehrere Frames verteilen und erwartete Ausnahmen abfangen. |
| `WasmInvalidHandleException` mit `is stale` | Das Skript hat ein bereits zerstörtes Objekt verwendet. | Vor der Verwendung einer gespeicherten Referenz mit `obj.IsDestroyed()` prüfen, ob das Objekt noch existiert. |
| `InvalidOperationException` mit `capped at 1000`, `must be a finite number`, `Uninitialized texture creation is not allowed`, `Texture dimensions are out of range` oder `Global shader properties must use an id` | Die Argumente haben eine Schutzprüfung nicht bestanden. | Die Argumente an die [Vorgaben der Schutzprüfungen](limits.md#guards) anpassen. |
| `NotImplementedException` | Die Bindung ist vorhanden, in diesem Build aber noch nicht implementiert. | Einen anderen Ansatz wählen. Die verfügbaren Bindungen sind unter [CVR-Hostfunktionen](api/cvr-bindings.md) dokumentiert. |
| `Purposely crashing the WasmVM.` | Das Skript hat `WasmUtils.CrashVM()` ausgeführt. | Bei beabsichtigtem Aufruf ist die Meldung erwartbar. |
| `No WasmBehaviour Exists With Id:` | Der Inhalt benötigt ein Behaviour, das im Modul fehlt. In der Regel ist das Modul älter als die Szene. | Den Inhalt neu erstellen, damit Inhalt und Modul denselben Stand haben. |
| `Destroying the wrapper.` | Ein Objekt mit Skripten ließ sich nicht instanziieren und wurde vom Host entfernt. | Die unmittelbar folgende Ausnahme auswerten. |
| `Failed to stub unresolved import` | Das Modul importiert eine Funktion, für die der Host keinen Stub bereitstellen konnte. | Den Inhalt mit dem aktuellen CCK neu erstellen. |
| `Failed to load cached Wasm module` oder `Failed to cache Wasm module for asset` | Nur der Zugriff auf den Modulcache ist fehlgeschlagen. Das Spiel kompiliert das Modul daraufhin aus dem Bundle. | Die Meldung allein erfordert keine Korrektur. |
| `[Outbound] Dropped` | Beim Versand eines Nachrichtenbündels ist eine Ausnahme aufgetreten, sodass die Nachrichten verloren gingen. | Weniger Nachrichten senden. Einzelheiten stehen im Abschnitt [Netzwerk](networking.md). |

Manche Fehler erzeugen keinen Logeintrag. So bleiben Aufrufe einer nur in Welten verfügbaren API in Props und Avataren wirkungslos, und das Spiel verwirft Nachrichten ohne Meldung, wenn sie größer als 8113 Bytes sind oder nicht mehr in die 256 KB große Warteschlange passen. Ein UnityEvent ruft eine Zielmethode ohne `[ExternallyVisible]` nie auf. Hinweise liefern in diesen Fällen nur der Skriptvalidator und die mit einem Kürzel versehenen Ausgaben des Skripts über `Debug.Log`.

## Arbeitsablauf für KI-Assistenten [#for-ai-assistants]

Bei der KI-gestützten Erstellung von ChilloutVR-Skripten gilt für jedes Skript derselbe Ablauf.

1. Den vorgesehenen Inhaltstyp erfragen oder ermitteln. Ob das Skript für eine Welt, ein Prop oder einen Avatar bestimmt ist, entscheidet darüber, welche APIs funktionieren.
2. Das Skript ausschließlich mit dokumentierten APIs schreiben. Jedes API-Element von CVR und Unity in der interaktiven [Übersicht der API-Bindungen](api/bindings-surface.mdx), unter [CVR-Hostfunktionen](api/cvr-bindings.md) oder im Skriptvalidator nachschlagen. Keine APIs, Überladungen oder Hilfsmethoden erfinden.
3. Bei erreichbarem cvr.wiki das Skript prüfen. Dazu das Tool `validate_script` am MCP-Server unter `https://cvr.wiki/api/mcp` aufrufen oder `POST https://cvr.wiki/api/validate` mit einem `User-Agent` verwenden, der den Client identifiziert. `target` auf den vorgesehenen Inhaltstyp setzen. Skripte, die aufeinander verweisen, gemeinsam in `files` übergeben. Alle Diagnosen der Stufe Fehler beheben und die Prüfung wiederholen, bis `success` wahr ist. Hat `compiler` den Wert `unavailable`, darauf hinweisen, dass die C#-Kompilierung nicht geprüft werden konnte.
4. Ist cvr.wiki nicht erreichbar, auf wiederholte Versuche verzichten. Viele KI-Sandboxes gestatten nur Zugriffe auf eine feste Liste von Websites, sodass die Anfrage bereits in der Sandbox scheitert. Das Skript weitergeben und darum bitten, es im [Skriptvalidator](validator.mdx) zu prüfen und die gemeldeten Fehler zurückzusenden. Auf claude.ai lässt sich alternativ `cvr.wiki` in den Einstellungen zu den erlaubten Domains hinzufügen oder `https://cvr.wiki/api/mcp` als benutzerdefinierter Connector einrichten.
5. Auch die Warnungen prüfen. Bei `CVR0101`, `CVR0102` und `CVR0103` lässt sich das Skript kompilieren, bleibt aber in bestimmten Inhaltstypen wirkungslos oder schlägt dort fehl. `CVR0018` und `CVR0021` weisen auf fehlendes `[ExternallyVisible]` hin.
6. Anhand von `summary` mitteilen, in welchen Inhaltstypen das Skript funktioniert und welche Einrichtung im Inspector nötig ist (Verknüpfungen der UnityEvents, `includedScripts`, Weltberechtigungen).

Wird ein Skript zwar kompiliert, bleibt aber laut Rückmeldung im Spiel ohne Wirkung, sollte für die Diagnose das Spiellog angefordert werden.

1. Den Inhaltstyp (Welt, Prop oder Avatar), die Besitzverhältnisse (wer das Prop gespawnt bzw. die Welt hochgeladen hat) sowie das erwartete und das tatsächliche Verhalten erfragen.
2. Mit dem folgenden Nachrichtentext erklären, wie sich das Spiellog sichern lässt.
3. Im Log nach den Zeilen aus der [obigen Tabelle](#log-lines-to-search-for), den Kürzeln der eigenen `Debug.Log`-Meldungen sowie den Namen der eigenen Klassen und Methoden suchen.
4. Enthält das Log keine Hinweise, vor und nach der fehlerhaften Stelle Ausgaben mit einem Kürzel über `Debug.Log` ergänzen, das Skript erneut validieren und um ein neues Log bitten.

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

Eine erfolgreiche Kompilierung allein reicht als Nachweis für ein funktionierendes Skript nicht aus, weil der Skriptvalidator weder die Szene noch die Verknüpfungen im Inspector oder die anderen Spieler kennt. Empfohlen werden sollten nur APIs, die in der interaktiven Übersicht der API-Bindungen oder im Skriptvalidator zu finden sind. Bei Rückfragen zum Spiellog genügen die relevanten Zeilen als Zitat.

## Verwandte Themen [#related]

Der [Skriptvalidator](validator.mdx) enthält den Editor und die zugehörige API-Referenz. Die [Fehlerbehebung](troubleshooting.md) ordnet häufige Probleme nach Symptomen, und die [Build-Pipeline](build-pipeline.md) erklärt die einzelnen Schritte des Builds. Die zu den Logeinträgen gehörenden Laufzeitregeln stehen unter [Grenzwerte](limits.md), [Berechtigungen](permissions.md), [Laufzeitzyklus](runtime-lifecycle.md) und [Netzwerk](networking.md). Die Vorgaben für KI-Assistenten finden sich unter [KI-gestützte Skripterstellung](ai-assisted-authoring.md).
