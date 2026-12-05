---
title: Compilerfehler und Debugging
description: So findest du Fehler in ChilloutVR-WASM-Skripten anhand von Validator-IDs, Build-Fehlern in Unity und Meldungen im Spiellog.
tags: [wasm, troubleshooting, validator, debugging, ai]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "bd832f3ae8cf"
---

Ein WASM-Skript kann an drei Stellen scheitern. Der Validator von cvr.wiki meldet IDs des C#-Compilers (`CS` und `WASM`) und von ChilloutVR (`CVR`), die Unity Console zeigt Fehler beim Bau des Moduls mit dem CCK, und in `Player.log` steht, was zur Laufzeit im Spiel passiert. Behebe zuerst alle Fehler im Validator und prüfe dann die Unity Console auf Build-Fehler. Wenn das Skript kompiliert, aber im Spiel nicht funktioniert, sichere `Player.log` vor dem nächsten Spielstart.

## Wo Fehler auftreten

Bevor ein Skript im Spiel läuft, durchläuft es drei Prüfungen. Jede meldet Probleme an einer anderen Stelle.

| Phase | Wo du die Meldungen findest | IDs oder Suchbegriffe | Was geprüft wird |
| --- | --- | --- | --- |
| 1. Validator | [Skriptvalidator](validator.mdx), `POST https://cvr.wiki/api/validate` oder das MCP-Tool `validate_script` | `CS####`, `WASM####` (Quelle `roslyn`) und `CVR####` (Quelle `cvr`) | Der Validator kompiliert das Skript mit dem CCK-WASM-Modul 0.0.86 und dessen Quellcodegenerator. Er prüft auch ChilloutVR-Regeln, etwa auf ungebundene APIs, Aufrufe von APIs für Welten in Props und Avataren, entfernte Komponenten sowie fehlendes `partial` oder `[ExternallyVisible]`. |
| 2. CCK-Build in Unity | Unity Console, danach der Dialog „Script Compilation Failed“ | `error CS`, `error NETSDK`, `error WASM`, `WasmCompilationException` | Dieselben Compilerfehler, diesmal für alle Skripte, die der Build einsammelt. Dazu kommen Probleme beim Herunterladen und Installieren der Toolchain. |
| 3. Laufzeit im Spiel | `Player.log` im Datenordner des Spiels | `WasmAccessDeniedException`, `TrapException`, `No WasmModuleAsset found` und weitere | Zugriffsprüfungen, Überschreitungen des Rechenbudgets, Schutzprüfungen, fehlende Module, Weltberechtigungen, Netzwerkfehler und deine eigenen Ausgaben über `Debug.Log`. |

Geh die Prüfungen in dieser Reihenfolge durch. Scheitert ein Skript im Validator, scheitert es auch beim CCK-Build. Ein erfolgreicher Build kann im Spiel trotzdem wirkungslos bleiben. Wenn die ersten beiden Prüfungen durchlaufen, such im Spiellog weiter.

## ChilloutVR-Prüfungen (CVR-IDs)

Der Validator meldet diese IDs mit `source: "cvr"`. Jede ID hat eine feste Bedeutung. Im automatischen Modus gilt jeweils die erste angegebene Stufe. Wenn du einen Inhaltstyp auswählst (`world`, `prop` oder `avatar`), gilt für die Prüfungen des Inhaltstyps (`CVR0101` bis `CVR0104`) die zweite Stufe.

| ID | Stufe | Bedeutung | Abhilfe |
| --- | --- | --- | --- |
| `CVR0001` | Fehler | Die Klammern `{` `(` `[` sind unausgeglichen oder ein Stringliteral, ein interpolierter String, ein Zeichenliteral oder ein Blockkommentar wurde nicht geschlossen. | Schließe die Klammer, das Literal oder den Kommentar an der gemeldeten Stelle. Folgefehler verschwinden dadurch oft von selbst. |
| `CVR0002` | Fehler | Ein `using` verweist auf einen Namensraum, den die Sandbox nicht bereitstellt, etwa `System.IO`, `System.Net` oder `System.Runtime.InteropServices`. | Entferne das `using` und den Code, der es braucht. Alternativen findest du unter [Nicht verfügbare APIs](api/not-exposed.md). |
| `CVR0003` | Fehler | Die Sandbox stellt einen Typ wie `UnityEngine.Application` oder `System.IO.File` nicht bereit. | Verwende eine gebundene Alternative, in einer Welt etwa `FileStorage` statt `File`. |
| `CVR0004` | Fehler | `[DllImport]`. Das Modul kann keine nativen Bibliotheken laden. | Entferne das Attribut. Aufrufe nativer Bibliotheken werden nicht unterstützt. |
| `CVR0005` | Warnung | Reflection über `Activator.CreateInstance`, `Type.GetType`, `.GetMethod(`, `Reflection.Emit` oder `dynamic`. Standardmäßig setzt der Build `IlcDisableReflection`. | Verwende ein `switch` oder eine Tabelle mit Delegates. Wenn du im `CCKWasmProjectDescriptor` die Option `enableReflection` aktivierst, wird das Modul größer. |
| `CVR0006` | Fehler | Eine Klasse erbt von `MonoBehaviour`. | Erbe von `WasmScripting.WasmBehaviour`. |
| `CVR0007` | Warnung | Keine Klasse in der Datei erbt von `WasmBehaviour`. Beim Build wird daher keine Klasse zum Ausführen gefunden. | Bei einer Hilfsdatei ist das in Ordnung. Leite die Skriptklasse sonst von `WasmBehaviour` ab. |
| `CVR0008` | Warnung | Eine `WasmBehaviour`-Klasse oder ein `[WasmSerialized]`-Typ ist ohne `partial` deklariert. | Deklariere die Klasse mit `public partial class`. Bei einem `WasmBehaviour` scheitert auch die Kompilierung mit `CS0260`. |
| `CVR0009` | Warnung | WASM löst ein Unity-Ereignis wie `OnGUI` oder `OnApplicationQuit` nie aus. In `WasmBehaviour` gibt es dafür nur einen leeren Stub. | Verschiebe die Logik in ein Ereignis, das WASM auslöst. Siehe [Ereignisse](events.md). |
| `CVR0010` | Info | Listet die Unity-Ereignisse auf, die das Skript implementiert. | Prüfe, ob alle erwarteten Ereignisse in der Liste stehen. Ein falsch geschriebener Name fehlt hier. |
| `CVR0011` | Info | Listet die Spielereignisse auf, die das Skript implementiert. | Wie bei `CVR0010`. |
| `CVR0012` | Fehler | Der Aufruf verwendet einen Member eines CVR-API-Typs, den die CCK-Stubs nicht enthalten. Die Meldung nennt die vorhandenen Methoden und den ähnlichsten Treffer. | Verwende eine der aufgeführten Methoden. Erfinde keine Hilfsmethoden. |
| `CVR0013` | Warnung | Der Binder des Spiels stellt einen Member eines gebundenen Unity-Typs nicht bereit. Die Meldung nennt den ähnlichsten Treffer. | Korrigiere den Tippfehler oder wähle einen gebundenen Member aus der [Bindungsübersicht](api/bindings-surface.mdx). |
| `CVR0014` | Warnung | Der Typ einer lokalen Variable ist ungebunden. Er fehlt im CCK und ist im Skript nicht deklariert. | Ergänze das fehlende `using` oder prüfe den Typ zusammen mit all deinen Skripten (siehe `CS0246` unten). |
| `CVR0015` | Warnung | Dieselbe Prüfung für ein Feld. | Wie bei `CVR0014`. |
| `CVR0016` | Info | Ein privates Feld ohne `[WasmSerialized]` bleibt bei der Serialisierung nicht erhalten. | Ergänze `[WasmSerialized]`, wenn der Wert erhalten bleiben soll. Sonst kannst du den Hinweis ignorieren. Siehe [Serialisierung](serialization.md). |
| `CVR0017` | Warnung | Ein UI-Typ wie `UnityEngine.UI.Button` oder `TMP_InputField` hat keinen eigenen Binder. | Verknüpfe die UI im Inspector über persistente UnityEvents mit dem Skript und rufe die Methoden des UI-Typs nicht aus dem Skript auf. |
| `CVR0018` | Info | Eine öffentliche, nicht statische `void`-Methode mit höchstens einem Argument, die kein Ereignis ist. Wenn ein UnityEvent sie aufruft, braucht sie `[ExternallyVisible]`. | Ergänze `[ExternallyVisible]` bei jeder Methode, die ein Button, ein Toggle oder ein `CVRInteractable` aufruft. |
| `CVR0019` | Warnung | `[ExternallyVisible]` steht an einer Methode, die nicht öffentlich ist. | Deklariere die Methode als `public`. |
| `CVR0020` | Warnung | `[ExternallyVisible]` steht an einer Methode mit mehr als einem Argument. Persistente Aufrufe übergeben höchstens eines. | Verwende ein einzelnes Argument vom Typ `int`, `float`, `string`, `bool` oder `Object`. |
| `CVR0021` | Warnung | Der in `TriggerScriptEvent("Name")` oder `SendCustomEvent("Name")` genannten Methode fehlt `[ExternallyVisible]`. Der Aufruf findet sie deshalb nicht anhand ihres Namens. | Ergänze `[ExternallyVisible]`. |
| `CVR0101` | Warnung, Fehler | Ein Prop oder Avatar verwendet eine API, die nur in Welten verfügbar ist. Das Modul lädt, aber der Aufruf bleibt wirkungslos und liefert Standardwerte. | Schließe den Aufruf mit `#if CVR_SCRIPTING_CONTEXT_WORLD` ein oder verschiebe die Logik in eine Welt. |
| `CVR0102` | Warnung, Fehler | Das Spiel entfernt Komponenten dieses Typs aus diesem Inhaltstyp. `GetComponent` findet sie daher nie. | Verwende eine Komponente, die für diesen Inhaltstyp auf der Positivliste steht. |
| `CVR0103` | Info, Fehler | Eine API löst bei diesem Inhaltstyp eine Ausnahme aus. Im aktuellen Spielbuild betrifft das jeden Member mit Zugriffsprüfung in einem Avatarskript. | Vermeide den Aufruf bei diesem Inhaltstyp. Siehe [Berechtigungen](permissions.md). |
| `CVR0104` | Info, Warnung | Das Spiel behält eine Komponente nur auf deinem eigenen Avatar bei. | Rechne damit, dass die Komponente in den Kopien bei anderen Spielern fehlt. |
| `CVR0105` | Info, Warnung | Nur ein Teil der Überladungen eines Members ist für Props und Avatare gebunden. Im aktuellen Spielbuild gibt es keinen solchen Member, daher sollte die Meldung derzeit nicht erscheinen. | Verwende die Überladung, die auf der Seite des Typs steht, oder verschiebe den Aufruf in ein Weltskript. |

In der Antwort ist `success` falsch, sobald eine Diagnose aus einer der beiden Quellen die Stufe Fehler hat. Die CVR-Prüfungen lesen jeweils eine Datei. Übergib deine Skripte gemeinsam in `files`, sonst können Typen aus anderen Dateien zu `CVR0014` oder `CVR0015` führen.

## C#-Compilerfehler

Die Diagnosen von `roslyn` stammen aus der Kompilierung mit dem CCK-WASM-Modul. Deshalb meldet Unity beim CCK-Build dieselben Fehler. In der Tabelle stehen häufige Compilerfehler mit echten Meldungen aus dem Validator und den jeweiligen Ursachen in ChilloutVR.

| ID | Meldung (gekürzt) | Ursache in ChilloutVR | Abhilfe |
| --- | --- | --- | --- |
| `CS0260` | Missing partial modifier on declaration of type 'Hello'; another partial declaration of this type exists | Der Quellcodegenerator des CCK ergänzt jedes `WasmBehaviour` um einen zweiten `partial`-Teil für die Serialisierung und Ereignisaufrufe. | Schreib `public partial class Hello : WasmBehaviour`. |
| `CS1061` | 'Transform' does not contain a definition for 'positon' | Ein Tippfehler oder ein Member, der in den Shim-Assemblies fehlt. Zusammen damit erscheint `CVR0013` mit einem Vorschlag. | Verwende den vorgeschlagenen Member oder prüfe die [Bindungsübersicht](api/bindings-surface.mdx). |
| `CS0117` | 'Networking' does not contain a definition for 'SendMesage' | Der CVR-API-Typ hat den statischen Member nicht. Zusammen damit erscheint `CVR0012` mit den vorhandenen Methoden. | Wähle eine der aufgeführten Methoden. |
| `CS0246` | The type or namespace name 'DoorController' could not be found | Ein `using` fehlt oder der Typ ist in einem anderen deiner Skripte deklariert, das bei der Kompilierung fehlt. | Ergänze das `using`. Übergib dem Validator jedes Skript in `files`. Achte in Unity darauf, dass das andere Skript zu einem `WasmBehaviour` in der Hierarchie gehört oder im `CCKWasmProjectDescriptor` unter `includedScripts` aufgeführt ist. Hilfsklassen, die keine Behaviours sind, müssen dort stehen. |
| `CS0103` | The name 'Application' does not exist in the current context | Eine Variable wurde nicht deklariert oder ein Unity-Typ fehlt im Shim. Unity kann solchen Code im Editor kompilieren, doch die WASM-Kompilierung scheitert daran. Bei Typen, die in der Sandbox fehlen, erscheint auch `CVR0003`. | Deklariere die Variable oder ersetze den Typ durch einen gebundenen Typ. |
| `CS0029` | Cannot implicitly convert type 'string' to 'int' | Ein Typfehler, oft weil der Rückgabetyp einer CVR-Methode falsch angenommen wurde. | Prüfe die Signatur unter [CVR-Hostfunktionen](api/cvr-bindings.md) und führe die Typumwandlung explizit durch. |
| `CS0115` | 'Hello.Update()': no suitable method found to override | Unity-Ereignisse in `WasmBehaviour` werden über ihren Namen erkannt. Dafür muss keine Methode überschrieben werden. | Entferne `override` und schreib `void Update()`. |
| `CS7036` | There is no argument given that corresponds to the required parameter 'id' of 'MonoBehaviour.MonoBehaviour(long)' | Die Klasse erbt von `MonoBehaviour`, dessen Shim keinen parameterlosen Konstruktor hat. Zusammen damit erscheint `CVR0006`. Der Fehler tritt auch bei einem `[WasmSerialized]`-Typ auf, dessen einziger Konstruktor Parameter erwartet, weil der generierte Code `new T()` aufruft. | Erbe von `WasmBehaviour` oder füge dem serialisierten Typ einen öffentlichen parameterlosen Konstruktor hinzu. |
| `CS0122` | 'Data.Data()' is inaccessible due to its protection level | Ein privater parameterloser Konstruktor in einem `[WasmSerialized]`-Typ. Zusammen damit erscheint `WASM0001`. | Mach den Konstruktor öffentlich. |
| `WASM0001` | Class 'Hello' must have an accessible parameterless constructor | Der Quellcodegenerator des CCK meldet einen `WasmBehaviour`- oder `[WasmSerialized]`-Typ, dessen parameterloser Konstruktor nicht zugänglich ist. Das Spiel erzeugt Behaviours mit `new T()`. | Entferne den Konstruktor oder mach ihn öffentlich. Verschiebe die Initialisierung aus dem Konstruktor nach `Awake` oder `Start`. |

Warnungen wie `CS0169` für ein ungenutztes Feld stoppen den Build nicht. `WASM0001` ist die einzige ID, die der Quellcodegenerator im CCK-WASM-Modul 0.0.86 definiert.

## Build-Fehler in Unity [#build-errors-in-unity]

Wenn du Inhalte baust oder hochlädst, sammelt das CCK die Skripte, installiert bei Bedarf die Toolchain und führt `dotnet publish` aus. Unter [Build-Pipeline](build-pipeline.md) findest du die Schritte und das generierte Projekt. Hier geht es um die Meldungen, die bei Problemen erscheinen.

Der Fortschrittsbalken zeigt den aktuellen Schritt an. Bei „Installing .NET SDK“, „Installing WASI SDK“ und „Installing CCK Wasm Module“ lädt das CCK die Werkzeuge einmalig nach `ChilloutVR/CVRBuildTools/` im Ordner für lokale Anwendungsdaten herunter. Bei „Compiling Wasm“ mit „Compiling Scripts“ läuft die Kompilierung. Sobald „Importing Compiled Wasm Module“ erscheint, ist sie abgeschlossen.

`WasmBuildUtility` in `Assembly-CSharp-Editor.dll` liest die Standardausgabe und die Standardfehlerausgabe des Compilers Zeile für Zeile. Eine Zeile mit `: warning ` landet als Warnung im Log. Jede Zeile mit `: error ` gilt unabhängig von ihrer ID als Fehler. Das gilt für `error CS`, `error NETSDK` und auch für `error WASM0001` aus dem Quellcodegenerator. Der Build bricht ab, wenn eine Fehlerzeile vorkommt oder `dotnet publish` einen Exitcode ungleich null liefert. Dann löst das CCK eine `WasmCompilationException` mit dem Exitcode und allen Ausgabezeilen außer Warnungen aus. Darauf folgt der Dialog „Script Compilation Failed“ mit dem Text „Check logs for more info.“ Die Ursache findest du in den roten Zeilen und im Text der Ausnahme.

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code <code>.
<every output line that is not a warning>
```

Schlag die ID in den Tabellen oben nach oder füge das Skript in den Validator ein. Dort siehst du denselben Fehler mit Zeile und Spalte.

In der Konsole erscheinen sonstige Ausgabezeilen nur, wenn du im CCK-Kontrollfenster auf dem Tab Settings die Option „Verbose Wasm Build“ aktivierst. Scheitert der Build, stehen diese Zeilen auch ohne die Option im Text der Ausnahme. Wenn die Kompilierung klappt und `Assets/WasmModule.wasm` trotzdem fehlt oder sich nicht importieren lässt, stoppt der Build mit einer `FileNotFoundException`, die die Datei nennt.

Vor CCK 4.0.3-Preview.2-WASM behandelte das CCK nur Zeilen mit `error CS` und `error NETSDK` als Fehler und ignorierte den Exitcode. Bei einem Fehler mit `WASM0001` lief der Build mit der vorhandenen Datei `Assets/WasmModule.wasm` weiter. Inhalte aus älteren CCK-Versionen können deshalb ein veraltetes Modul oder gar keines enthalten. Wenn eine Skriptänderung im Spiel wirkungslos bleibt oder `No WasmModuleAsset found` im Spiellog steht, bau den Inhalt mit dem aktuellen CCK erneut.

Bei Problemen mit dem Download erscheint `Failed to install .NET SDK 10.0.100-preview.5.25277.114`, `Failed to install WASI SDK 25.0` oder `Failed to install latest CCK Wasm Module`. Danach folgen die Ausnahme, meist ein Netzwerkfehler beim Download, und derselbe Dialog. Prüfe, ob der Editor `dot.net`, `github.com` und `files.chilloutvr.net` erreichen kann, und starte den Build erneut. Das CCK prüft den Exitcode des .NET-Installationsskripts und des `tar`-Aufrufs, der das WASI SDK entpackt. Wenn einer davon scheitert, nennt die Ausnahme den Befehl, seinen Exitcode und seine Ausgabe. Hat eine Installation einen defekten Ordner hinterlassen, lösche `local-dotnet` in `CVRBuildTools` und starte den Build erneut. Geh bei einem defekten Ordner `wasi-sdk` oder `CCKWasmModule` genauso vor. Das CCK installiert die Toolchain nur im Editor unter Windows und Linux. Wenn der erste Build hängen bleibt oder `NETSDK1005` erscheint, lies den [Abschnitt zu Build-Problemen](troubleshooting.md#build-time).

Beim Build schreibt das CCK außerdem für jeden persistenten UnityEvent-Aufruf, der auf ein Skript zielt, eine Zeile mit `[RewireUnityEvents]`, zum Beispiel `Door.Open() -> TriggerScriptEvent`. Wenn ein Button nichts auslöst, such hier nach seiner Zielmethode. Ein Zeilenende mit `-> no-op (disabled)` oder eine Warnung mit `Unhandled argument mode` erklärt die Ursache. Unter [Umleitung von Unity-Ereignissen](unity-events-rewiring.md) steht, wie das CCK die Aufrufe umleitet.

Im Testmodus des CCK läuft das Modul im Editor und seine Ausgaben über `Debug.Log` erscheinen in der Unity Console. Für einen schnellen Test reicht das. Prüfe das Skript anschließend im Spiel, weil Besitz und Zugriffsprüfungen dort anders funktionieren, besonders bei Avatarskripten. Unter [Berechtigungen](permissions.md) findest du die Gründe.

## Debugging zur Laufzeit im Spiel

Sobald der Inhalt im Spiel ist, landen die Meldungen des Hosts und deines Skripts im Spiellog von Unity. Unter [Spiellogs](/logs/) findest du allgemeine Informationen zum Log. Hier geht es um die Meldungen von WASM-Skripten.

### Wo das Log liegt [#where-the-log-is]

Der aktuelle Spielbuild schreibt `Player.log` in den Ordner für dauerhafte Daten von Unity. Für ChilloutVR ist das der Ordner `ChilloutVR\ChilloutVR` unter `AppData\LocalLow`. In den Fehlermeldungen des Spiels steht der Pfad als `AppData\LocalLow\ChilloutVR\ChilloutVR\player.log`.

| System | Ordner |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux mit Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` in der Steam-Bibliothek, in der das Spiel installiert ist |

Bei jedem Spielstart legt Unity eine neue `Player.log` an und benennt die vorige Datei in `Player-prev.log` um. Sichere das Log deshalb vor dem Neustart. Hast du schon einmal neu gestartet, findest du die Sitzung mit dem Fehler in `Player-prev.log`. Nach dem zweiten Neustart ist sie weg.

### Logordner öffnen

Öffne im Hauptmenü Settings, wähle Support und drücke auf „Open Logs Folder“. Unter Windows öffnet sich der Explorer mit ausgewählter `Player.log`. Unter Proton startet die Schaltfläche den Explorer von Wine, der den Dateimanager deines Desktops möglicherweise nicht öffnet. Öffne den oben genannten Ordner in diesem Fall direkt.

### Wie das Log aussieht

Meldungen des Spiels selbst enthalten einen Zeitstempel und die Methode, die sie ausgegeben hat, zum Beispiel `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` Zeilen aus der Unity-Klasse `Debug` haben keinen Zeitstempel. Oft folgen ihnen ein paar Zeilen Stacktrace.

`Debug.Log`, `Debug.LogWarning` und `Debug.LogError` sind für jeden Inhaltstyp gebunden und reichen deinen Text unverändert an `Debug.Log`, `LogWarning` und `LogError` in Unity weiter. Das Log nennt das Skript nicht. Setz deshalb vor jede Meldung ein Kürzel, nach dem du suchen kannst, etwa `[Door]`. Schreib auch die Werte ins Log, von denen dein Skript abhängt, etwa den Besitzerkontext, Spieler-IDs oder das Ergebnis von `WorldPermissions.CurrentPermissions`. Ein bloßes „bis hierhin gekommen“ verrät dir diese Werte nicht.

Wenn eine Bindung eine Ausnahme auslöst, schreibt der Host `<import> threw <ExceptionType>, dispatching to the wasm module to handle.` zusammen mit der vollständigen Ausnahme ins Log. Danach reicht er sie an dein Skript weiter, wo du sie abfangen kannst. Am Namen des Imports (zum Beispiel `FileStorage_fn_FileExists_1`) erkennst du, welche API fehlgeschlagen ist. Fängt das Skript die Ausnahme nicht ab, erscheint die Meldung meist direkt danach noch einmal, diesmal mit einer Hex-Adresse am Anfang.

### Nach diesen Zeilen kannst du im Log suchen [#log-lines-to-search-for]

| Suchbegriff | Bedeutung | Was du tun kannst |
| --- | --- | --- |
| `Scene loaded, setting up Wasm scripting for all objects.` | Das Spiel richtet das Modul der Welt ein. | Fehlt die Zeile in einer Welt mit Skripten, hat die Welt keinen `WasmVMAnchor`. Bau sie erneut. |
| `Registering wasm for` | Das Spiel richtet ein Prop oder einen Avatar mit Modul ein. | Fehlt die Zeile, wurde das Prop oder der Avatar ohne Modul hochgeladen. |
| `No WasmModuleAsset found on` | Der Inhalt hat einen `WasmVMAnchor`, aber kein Modul. Keines seiner Skripte läuft. | Bau den Inhalt mit dem aktuellen CCK erneut und behebe alle gemeldeten Fehler (siehe oben). |
| `World processing was done late, WASM will not be available for this world.` | Der Host hat die WASM-Einrichtung für die ganze Welt übersprungen. | Die Ursache liegt außerhalb des Skripts. Betritt die Welt erneut. |
| `requires Self scope, the target object is ExternalContent` | `WasmAccessDeniedException` tritt hier auf, weil das Skript auf ein Objekt außerhalb des eigenen Wurzelobjekts geschrieben hat. | Ändere nur Objekte unter dem eigenen Wurzelobjekt. Siehe [Berechtigungen](permissions.md). |
| `requires Self owner context, this script runs as Other` | Der Aufruf funktioniert nur auf dem Client des Besitzers, etwa auf dem Client des Spielers, der das Prop gespawnt hat. | Prüfe zuerst `WasmUtils.GetOwnerContext()` oder sende eine Netzwerknachricht an den Besitzer. |
| `this script runs as None` | Ein Avatarskript hat eine Zugriffsprüfung ausgelöst. Im aktuellen Spielbuild schlagen diese Prüfungen für Avatarskripte immer fehl. | Beschränke die Logik im Avatarskript auf Aufrufe ohne Zugriffsprüfung oder verschiebe sie in ein Prop oder eine Welt. |
| `File Storage API is currently not permitted.` | Eine Welt hat `FileStorage` aufgerufen, bevor der Spieler die Berechtigung erteilt hat. | Fordere die Berechtigung mit `WorldPermissions.Request` an und warte auf `OnWorldPermissionsChanged`. Siehe [Weltberechtigungen](world-permissions.md). |
| `only https protocol is allowed in http api` | In einer Anfrage für Weltberechtigungen stand eine Adresse ohne HTTPS. | Verwende nur Adressen mit `https://`. |
| `WasmVM threw a trap exception:` | Beim Erzeugen oder Laden eines Behaviours ist ein Trap aufgetreten. Die VM gilt als abgestürzt und empfängt keine weiteren Ereignisse. | Lies die Meldung. Halte `Awake`, `Start` und Feldinitialisierer kurz und fange dort Ausnahmen ab. |
| `TrapException` | Bei einem Ereignis ist ein Trap aufgetreten. Der Aufruf hat sein [Rechenbudget](limits.md#compute-budget) überschritten, oder der Gast hatte eine unbehandelte Ausnahme oder einen ungültigen Speicherzugriff. Die VM läuft weiter, daher kann sich der Fehler wiederholen. | Verteile aufwendige Arbeit auf mehrere Frames und fange erwartete Ausnahmen ab. |
| `WasmInvalidHandleException` mit `is stale` | Das Skript hat auf ein zerstörtes Objekt zugegriffen. | Prüfe `obj.IsDestroyed()`, bevor du eine gespeicherte Referenz verwendest. |
| `InvalidOperationException` mit `capped at 1000`, `must be a finite number`, `Uninitialized texture creation is not allowed`, `Texture dimensions are out of range` oder `Global shader properties must use an id` | Eine Schutzprüfung hat die Argumente abgelehnt. | Halte die [Vorgaben der Schutzprüfungen](limits.md#guards) ein. |
| `NotImplementedException` | Die Bindung existiert, ist aber in diesem Build noch nicht implementiert. | Wähle einen anderen Ansatz. Siehe [CVR-Hostfunktionen](api/cvr-bindings.md). |
| `Purposely crashing the WasmVM.` | Das Skript hat `WasmUtils.CrashVM()` aufgerufen. | Wenn das beabsichtigt war, ist die Meldung zu erwarten. |
| `No WasmBehaviour Exists With Id:` | Der Inhalt hat ein Behaviour angefordert, das im Modul fehlt. Meist ist das Modul älter als die Szene. | Bau den Inhalt erneut, damit Modul und Inhalt zusammenpassen. |
| `Destroying the wrapper.` | Das Instanziieren eines Objekts mit Skripten ist fehlgeschlagen und der Host hat es entfernt. | Lies die Ausnahme, die danach folgt. |
| `Failed to stub unresolved import` | Das Modul importiert eine Funktion, für die der Host keinen Stub bereitstellen konnte. | Bau den Inhalt mit dem aktuellen CCK erneut. |
| `Failed to load cached Wasm module` oder `Failed to cache Wasm module for asset` | Das Laden aus dem Modulcache oder das Speichern darin ist fehlgeschlagen. Das Spiel kompiliert das Modul stattdessen aus dem Bundle. | Für sich genommen ist die Meldung harmlos. |
| `[Outbound] Dropped` | Beim Senden mehrerer Netzwerknachrichten ist eine Ausnahme aufgetreten. Die Nachrichten sind verloren gegangen. | Sende weniger Nachrichten und lies [Netzwerk](networking.md). |

Manche Fehler hinterlassen keine Spur im Log. Ruft ein Prop oder Avatar eine API auf, die nur in Welten verfügbar ist, bleibt der Aufruf wirkungslos. Ist eine Netzwerknachricht größer als 8113 Bytes oder passt sie nicht mehr in die 256 KB große Warteschlange, verwirft das Spiel sie ohne Logmeldung. Ein UnityEvent ruft seine Zielmethode nie auf, wenn ihr `[ExternallyVisible]` fehlt. In diesen Fällen helfen dir nur der Validator und deine eigenen, mit einem Kürzel versehenen Ausgaben über `Debug.Log`.

## Für KI-Assistenten

Wenn du als KI-Assistent ChilloutVR-Skripte für jemanden schreibst, geh jedes Mal so vor.

1. Kläre, für welchen Inhaltstyp das Skript gedacht ist. Ob es für eine Welt, ein Prop oder einen Avatar bestimmt ist, entscheidet darüber, welche APIs funktionieren.
2. Verwende im Skript nur dokumentierte APIs. Prüfe jeden CVR- und Unity-Member in der interaktiven [Bindungsübersicht](api/bindings-surface.mdx), unter [CVR-Hostfunktionen](api/cvr-bindings.md) oder im Validator. Erfinde keine APIs, Überladungen oder Hilfsmethoden.
3. Wenn du cvr.wiki erreichst, prüfe das Skript. Rufe das Tool `validate_script` auf dem MCP-Server unter `https://cvr.wiki/api/mcp` auf oder nutze `POST https://cvr.wiki/api/validate` mit einem `User-Agent`, der deinen Client nennt. Setze `target` auf den Inhaltstyp. Schick Skripte, die sich gegenseitig referenzieren, gemeinsam in `files`. Behebe alle Diagnosen der Stufe Fehler und prüfe erneut, bis `success` wahr ist. Wenn `compiler` den Wert `unavailable` hat, sag, dass du die C#-Kompilierung nicht prüfen konntest.
4. Wenn du cvr.wiki nicht erreichst, versuche es nicht immer wieder. Viele KI-Sandboxes erlauben nur Zugriffe auf eine feste Liste von Websites. Die Anfrage scheitert dann, bevor sie deine Umgebung verlässt. Gib der Person das Skript und bitte sie, es in den [Skriptvalidator](validator.mdx) einzufügen und dir alle gemeldeten Fehler zu schicken. Auf claude.ai kann die Person auch `cvr.wiki` in den Einstellungen zu den erlaubten Domains hinzufügen oder `https://cvr.wiki/api/mcp` als benutzerdefinierten Connector einrichten.
5. Lies auch die Warnungen. Bei `CVR0101`, `CVR0102` und `CVR0103` kompiliert das Skript, bleibt aber bei bestimmten Inhaltstypen wirkungslos oder schlägt fehl. `CVR0018` und `CVR0021` weisen auf fehlendes `[ExternallyVisible]` hin.
6. Sag der Person anhand von `summary`, in welchen Inhaltstypen das Skript funktioniert und was im Inspector eingerichtet werden muss (Verknüpfung der UnityEvents, `includedScripts`, Weltberechtigungen).

Wenn die Person meldet, dass das Skript kompiliert, aber im Spiel nicht funktioniert, bitte sie um das Spiellog.

1. Frag nach dem Inhaltstyp (Welt, Prop oder Avatar), ob der Person der Inhalt gehört (ob sie das Prop gespawnt oder die Welt hochgeladen hat), was sie erwartet hat und was tatsächlich passiert ist.
2. Erkläre ihr mit der Nachricht unten, wie sie das Log sichert.
3. Suche im Log nach den Zeilen aus der [Tabelle oben](#log-lines-to-search-for), den Kürzeln deiner eigenen `Debug.Log`-Meldungen und den Namen deiner Klassen und Methoden.
4. Wenn du im Log nichts findest, füge vor und nach der fehlerhaften Stelle Ausgaben über `Debug.Log` mit einem Kürzel ein, prüfe das Skript erneut im Validator und bitte um ein neues Log.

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

Der Validator sieht weder die Szene noch die Verknüpfungen im Inspector oder die anderen Spieler. Behaupte also nicht allein aufgrund einer erfolgreichen Kompilierung, dass ein Skript funktioniert. Empfiehl nur APIs, die du in der interaktiven Bindungsübersicht oder im Validator gefunden hast. Wenn du aus dem Log zitierst, schick der Person nur die relevanten Zeilen.

## Weiterführende Seiten

Beim [Skriptvalidator](validator.mdx) findest du den Editor und die zugehörige API-Referenz. Unter [Fehlerbehebung](troubleshooting.md) sind häufige Probleme nach Symptomen geordnet. Die [Build-Pipeline](build-pipeline.md) erklärt den Build. Die Laufzeitregeln hinter den Logmeldungen stehen unter [Limits](limits.md), [Berechtigungen](permissions.md), [Laufzeitzyklus](runtime-lifecycle.md) und [Netzwerk](networking.md). Unter [Skripte mit KI-Unterstützung schreiben](ai-assisted-authoring.md) findest du die Vorgaben für KI-Assistenten.
