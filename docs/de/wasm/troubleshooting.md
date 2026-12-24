---
title: Fehlerbehebung
description: Typische Build- und Laufzeitfehler in CVR-WASM-Skripten, ihre Ursachen und Möglichkeiten zur Behebung.
tags: [wasm, troubleshooting]
sourceHash: "46b629471d2f"
---

Anhand der Symptome lassen sich typische Fehler bei der Entwicklung von CVR-WASM-Skripten eingrenzen und gezielt beheben. Dazu gehören Fehler beim Build in Unity oder beim Publish-Schritt des CCK, Laufzeitfehler in CVR sowie Probleme in der Skriptlogik für Berechtigungen, Serialisierung, Netzwerk und Speicherung.

[Compilerfehler und Debugging](errors-and-debugging.md) führt alle Validator-IDs sowie die C#-Compilerfehler mit ihren jeweiligen Ursachen in ChilloutVR auf und zeigt, wo das Spiellog liegt und welche Zeilen für die Fehlersuche relevant sind.

## Build-Fehler [#build-time]

### Warum bleibt der erste CCK-Build bei „Installing...“ stehen? [#first-cck-build-hangs-at-installing]

Wenn der Fortschrittsbalken beim ersten Build länger als ein paar Minuten bei „Installing .NET SDK“ oder „Installing WASI SDK“ stehen bleibt, ist das zunächst normal. Das CCK lädt dabei das .NET SDK, das WASI SDK und das CCK-WASM-Modul in den Ordner `ChilloutVR/CVRBuildTools/` unter den lokalen Anwendungsdaten. Sobald der erste Build abgeschlossen ist, greift das CCK bei weiteren Builds auf die zwischengespeicherten Dateien zurück. Falls der Download tatsächlich feststeckt, lassen sich die unvollständigen Ordner `local-dotnet/` und `wasi-sdk/` löschen. Beim nächsten Build lädt `WasmBuildUtility.EnsureDotnetInstalled` die Dateien erneut herunter.

### Warum erscheint `error CS0103` in einer WasmBehaviour-Unterklasse? [#error-cs0103-inside-a-wasmbehaviour-subclass]

Die Unity-Konsole meldet `The name 'Foo' does not exist in the current context`, obwohl der Typ importiert wurde. Der WASM-Publish-Schritt läuft mit `Microsoft.NET.Sdk` und den Shim-Assemblies des CCK-WASM-Moduls. Fehlt in diesen Assemblies ein Typ aus der vollständigen `UnityEngine`-DLL wie `UnityEngine.Application`, führt seine Verwendung beim Veröffentlichen mit dotnet zu einem Fehler, obwohl Unity den Code im Editor kompilieren konnte. In diesem Fall muss der Zugriff entfallen oder durch einen Aufruf mit API-Bindung ersetzt werden. Eine Übersicht der fehlenden Bindungen steht unter [Nicht verfügbare APIs](api/not-exposed.md).

### Warum findet dotnet bei `error NETSDK1005` kein passendes Zielframework? [#error-netsdk1005-no-matching-frameworks]

Wenn dotnet beim Publish-Schritt ein unpassendes Zielframework meldet, stimmt die installierte dotnet-Version nicht mit der in `WasmBuildUtility.DotnetVersion` festgelegten Version überein (im aktuellen CCK `10.0.100-preview.5.25277.114`). Nach dem Löschen des Ordners `local-dotnet` in `CVRBuildTools` installiert der nächste Build genau die festgelegte Version.

### Warum bricht der Build mit `WasmCompilationException: Failed To Compile Wasm` ab? [#wasmcompilationexception-failed-to-compile-wasm]

Diese Ausnahme zeigt an, dass sich das Skript für WASM nicht kompilieren lässt. Die konkreten Fehler stehen in der Unity-Konsole direkt darüber in einer oder mehreren Zeilen mit `error`, meist `error CS*`. Der Ausnahmetext nennt außerdem den Exitcode von `dotnet publish` und gibt alle Ausgabezeilen außer Warnungen wieder. Für die Behebung sind die Fehlerzeilen oberhalb der Ausnahme maßgeblich. Zu den häufigsten Ursachen zählen APIs ohne Bindung (siehe oben), nicht aufgelöste generische Methoden, die bei gesetztem `IlcDisableReflection=true` Reflection benötigen, sowie `async void`-Methoden, bei denen ein `Task` über den Aufruf von `Update` oder eines Ereignishandlers hinausläuft.

### Warum behandelt der Build Reflection-Warnungen des ILC als Fehler? [#ilc-complains-about-reflection]

Wenn der Build die Warnungen `IL2026`, `IL3050` oder `IL3002` über dynamischen Code („Using dynamic code“) als Fehler ausgibt, benötigt ein Teil des Codes zur Laufzeit Reflection. In der .csproj-Datei ist diese jedoch standardmäßig mit `<IlcDisableReflection>true</IlcDisableReflection>` deaktiviert. Da die Unity-Bindungen fast immer ohne Reflection auskommen, sollte der betreffende Code nach Möglichkeit darauf verzichten. Mit `CCKWasmProjectDescriptor.enableReflection = true` lässt sich Reflection aktivieren, wobei das Modul dadurch deutlich größer wird.

## Laufzeitfehler im CVR-Log [#runtime-errors-visible-in-the-cvr-log]

Wenn eine Bindung eine Ausnahme an das Skript weitergibt, protokolliert der Host sie zusätzlich als `<import> threw <Type>, dispatching to the wasm module to handle.`. Damit lässt sich der Name des betroffenen Imports im CVR-Log ablesen, beispielsweise `Transform_set_position_1`.

### Wann tritt `WasmAccessDeniedException: X requires Self scope, the target object is ExternalContent.` auf? [#wasmaccessdeniedexception-x-requires-self-scope-the-target-object-is-externalcontent]

Die Ausnahme tritt auf, wenn ein Skript versucht, schreibend auf ein Objekt außerhalb des eigenen Wurzelobjekts zuzugreifen, etwa auf den Avatar eines anderen Spielers oder aus einem Prop heraus auf ein Objekt in der Welt. Solche externen Objekte lassen sich lesen. Ein Schreibzugriff setzt eine Referenz auf ein Objekt voraus, das dem eigenen Wurzelobjekt untergeordnet ist. Lautet der Geltungsbereich des Zielobjekts `None`, gehört es zu einem Prefab-Asset. Für den Zugriff wird in diesem Fall eine Instanz in der Szene benötigt.

### Wann tritt `WasmAccessDeniedException: X requires Self owner context, this script runs as Other.` auf? [#wasmaccessdeniedexception-x-requires-self-owner-context-this-script-runs-as-other]

Aufrufe wie `Prop.Destroy` sind nur auf dem Client des Besitzers zulässig. Bei einem Prop ist das der Client des Spielers, der es gespawnt hat. Vor dem Aufruf lässt sich der Besitzerkontext mit `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` prüfen. Alternativ kann eine Netzwerknachricht den Client des Besitzers veranlassen, den Aufruf auszuführen.

### Warum lösen in einem Avatarskript alle Unity-Aufrufe Ausnahmen aus? [#every-unity-call-throws-in-an-avatar-script]

Ein Avatarskript löst selbst bei Gettern wie `transform.position` eine `WasmAccessDeniedException` mit dem Text „this script runs as None“ aus, obwohl dasselbe Skript im CCK-Testmodus und in Props funktioniert. Das liegt daran, dass der Client dem Wurzelobjekt des Avatars den Objekt- und Besitzerkontext `None` zuordnet und keine Zugriffsmaske `None` zulässt (siehe [Berechtigungen](permissions.md#layer-2-the-script-context)). Im aktuellen Spiel-Build lässt sich das Problem im Skript nicht beheben. Die Logik im Avatarskript muss sich daher auf Aufrufe ohne Zugriffsprüfung beschränken. Alternativ lässt sie sich in ein Prop oder eine Welt verlagern.

### Warum bleibt das Skript ohne Wirkung und ohne Logeintrag? [#the-script-silently-does-nothing]

Wenn ein Aufruf wirkungslos bleibt und das Log keinen Eintrag dazu enthält, kommen vor allem die folgenden Ursachen infrage.

| Ursache | Prüfung |
| --- | --- |
| Die Funktion ist auf Welten beschränkt, das Skript läuft jedoch in einem Prop oder Avatar. Da die Funktion im Prop-Linker fehlt, ist der Import mit einem leeren Stub belegt. | [Bindungsübersicht](api/bindings-surface.mdx) und [Architektur](architecture.md#what-only-the-world-linker-has). |
| Der Client bindet die Funktion überhaupt nicht. | Die Bindung lässt sich im Spiel am Binder des Typs, etwa `WasmScripting.Bindings.UnityEngine.TransformLinks`, am Kompatibilitätsbinder `WasmScripting.Bindings.Legacy2022.Legacy2022Links` oder an den CVR-Binderklassen wie `PlayerBindings` prüfen. |
| Eine aufgerufene Überladung gehört nicht zu denen, die für Props und Avatare gebunden sind. Im aktuellen Spiel-Build betrifft das `new Texture2D(...)` und `Graphics.DrawMeshInstanced`. Für Props ist jeweils nur die Überladung gebunden, die über die Kompatibilitätsimporte für Unity 2022 bereitsteht. | Das Badge auf der Seite des API-Elements in der [Typreferenz](api/types/) nennt die nutzbare Überladung. |
| Das CCK-Modul deklariert eine API, für die das Spiel keine Bindung bereitstellt (`CVR.CVRClone`). | [Nicht verfügbare APIs](api/not-exposed.md#in-the-module-but-not-callable). |
| Der Aufruf eines Stubs hat ein Objekt mit dem Handle `0` zurückgegeben. Da dieses Handle nicht als null gilt, schlägt die Nullprüfung nicht an. Der nächste Aufruf kann deshalb fehlschlagen oder auf ein anderes, unbeteiligtes Objekt wirken. | Maßgeblich ist der Inhaltstyp vor dem Aufruf. Eine nachträgliche Prüfung des Rückgabewerts reicht hier nicht aus. |
| Der Name einer Ereignismethode weicht vom Eintrag in `UnityEvents` oder `GameEvents` ab. | Der korrekte Name lautet `OnWorldPermissionsChanged`. Der Name `OnPermissionsResult` wird nicht erkannt. |
| Die Umleitung eines persistenten UnityEvent-Aufrufs ist ausgeblieben. | Das Ziel muss eine Unterklasse von `WasmBehaviour` sein. Anschließend ist ein neuer Build erforderlich. |
| Eine Schutzprüfung hat den Wert begrenzt. So blendet `Light.cullingMask` beispielsweise die Layer 13 bis 15 aus, während für die Schattendistanz eine Obergrenze gilt. | [Grenzwerte](limits.md#guards). |

Die Namen der Ereignismethoden lassen sich mit den Enums `WasmScripting.Enums.UnityEvents` und `GameEvents` abgleichen. Ob die aufgerufenen APIs verfügbar sind, geht aus den Bindungslisten hervor. Code, der nur in Welten laufen darf, wird mit `#if CVR_SCRIPTING_CONTEXT_WORLD` auf Weltskripte beschränkt.

### Warum erscheint eine `TrapException` im Log? [#trapexception-in-the-log]

Entweder hat der Aufruf sein Rechenbudget überschritten, oder während der Ausführung ist im Gast ein Trap aufgetreten, etwa durch einen Zugriff außerhalb des Gastspeichers, eine Unreachable-Instruktion oder eine unbehandelte Ausnahme. Tritt der Trap beim Laden oder beim Erstellen eines Behaviours auf, gilt die VM als abgestürzt und verarbeitet keine weiteren Ereignisse. Bei einem späteren Ereignis wird der Trap protokolliert, während die VM weiterläuft. Wird etwa in `Update` das Budget überschritten, wiederholt sich der Fehler dadurch in jedem Frame.

Aufwendige Arbeitsschritte lassen sich auf mehrere Frames verteilen. Lange Schleifen über Spieler oder Szenenobjekte sollten vermieden und erwartete Ausnahmen direkt in den Ereignishandlern abgefangen werden. Für Props und Avatare stehen höchstens 50 ms Rechenzeit pro Aufruf und 50 ms pro Sekunde zur Verfügung, für Welten 200 ms pro Aufruf und 200 ms pro Sekunde (siehe [Grenzwerte](limits.md#compute-budget)).

### Warum tritt bei einem Textur-, Shader- oder Physikaufruf eine `InvalidOperationException` auf? [#invalidoperationexception-from-a-texture-shader-or-physics-call]

In diesem Fall hat eine Schutzprüfung die Argumente zurückgewiesen. Unzulässig sind Texturen mit mehr als 16384 Pixeln oder mehr als 1 GiB, nicht initialisierte Texturen, globale Shader-Eigenschaften ohne eines der Präfixe `_CCK`, `_AudioTexture` oder `_Udon` sowie Schwerkraftwerte über 1000 und nicht endliche Werte. Für die Argumente gelten die Vorgaben unter [Grenzwerte](limits.md#guards).

### Warum wird `OnWorldPermissionsChanged` nicht ausgelöst? [#onworldpermissionschanged-never-fires]

Wenn ein Spieler in der CVR-Oberfläche eine Berechtigung ändert und das Skript nicht reagiert, stimmt entweder der Methodenname nicht exakt mit dem Enum-Eintrag überein, oder die Methode ist statisch oder erwartet Parameter. Private Methoden sind zulässig, da die Suche `BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic` verwendet. Für dieses Ereignis muss die Methode parameterlos sein und exakt die Signatur `void OnWorldPermissionsChanged()` haben.

## Unbemerkte Verhaltensänderungen zur Laufzeit nach einem erneuten Build [#runtime-silent-behaviour-changes-after-rebuild]

### Warum wird ein öffentliches Feld nach einem erneuten Build zurückgesetzt? [#public-field-reset-after-rebuild]

Fällt ein im Inspector gesetzter Wert nach einem CCK-Build auf den Standardwert zurück, ist das Feld zwar als `public` deklariert, hat aber einen nicht unterstützten Typ oder gehört zu einer Klasse ohne `[WasmSerialized]`. Je nach Ursache lässt sich auf einen unterstützten Typ wechseln (siehe [Serialisierung](serialization.md)) oder die eigene Klasse mit `[WasmSerialized]` kennzeichnen.

### Warum wird ein privates Feld bei jedem Laden zurückgesetzt? [#private-field-resets-on-every-load]

Wenn ein privater Zähler oder Cache nach dem erneuten Laden des Skripts wieder den Wert 0 hat, liegt das daran, dass private Felder standardmäßig nicht serialisiert werden. Mit `[WasmSerialized]` am Feld lässt sich der Wert beim erneuten Laden erhalten.

### Warum bleibt der Wert eines öffentlichen Felds unerwartet erhalten? [#public-field-unexpectedly-persists]

Da öffentliche Felder standardmäßig serialisiert werden, bleibt beispielsweise der Zustand der Benutzeroberfläche oder der Wert eines Debug-Zählers erhalten, obwohl ein Zurücksetzen erwartet wird. Mit `[NonWasmSerialized]` lässt sich das betreffende Feld von der Serialisierung ausschließen.

## Netzwerk [#networking]

### Warum schlägt `Networking.SendMessage` ohne Fehlermeldung fehl? [#networkingsendmessage-silently-fails]

Wenn nach einem Aufruf von `Networking.SendMessage(...)` bei keinem anderen Client eine Nachricht ankommt, können die Nutzdaten größer als 8113 Byte sein oder die Warteschlange kann 256 KB überschreiten. In beiden Fällen liefert `Networking.WillMessageBeDropped(size)` den Wert true. Auch ein ausgeschöpftes Kurzzeitlimit kommt als Ursache infrage. Das lässt sich mit `Networking.NetworkCloggedPercentage()` prüfen. Solange der Wert hoch ist, sollte das Skript seltener senden. Möglicherweise verweist `playerIds` ausschließlich auf Spieler, die die Instanz bereits verlassen haben, oder enthält nur die ID des Absenders. Damit der sendende Client auch den eigenen Broadcast empfängt, ist `loopback: true` erforderlich.

Je nach Ursache lassen sich die Nutzdaten auf mehrere Nachrichten verteilen, die Sendehäufigkeit verringern oder die Spielerliste aktualisieren. Die vollständigen Regeln für das Verwerfen von Nachrichten stehen unter [Netzwerk](networking.md).

### Warum laufen Ereignishandler auf dem falschen Client? [#handlers-fire-on-the-wrong-client]

Logik, die nur für einen Client vorgesehen ist, kann auf allen Clients oder auf keinem laufen, weil alle dasselbe Skript ausführen. Welcher Spieler zuständig ist, bestimmt allein der Skriptcode. Kommt dafür die Bedingung `Networking.GetInstanceOwner() == LocalPlayer.PlayerObject` zum Einsatz, läuft die Logik auf keinem Client. Im aktuellen Spiel-Build ist `GetInstanceOwner()` ein Platzhalter, der keinen tatsächlichen Spieler zurückgibt, sodass der Vergleich überall falsch ausfällt.

Für die Auswahl im Skript ermittelt jeder Client aus `Player.GetAllPlayers()` den Spieler mit der niedrigsten Netzwerk-ID und erhält so dasselbe Ergebnis. Entspricht dieser Spieler nicht `LocalPlayer.PlayerObject`, wird der Aufruf vorzeitig beendet. Beim Empfang übernimmt das Skript nur Zustandsdaten, die von diesem Spieler stammen. Unter [Netzwerk](networking.md#authority-patterns) stehen die Hilfsfunktion und die Behandlung von Beitritten und Austritten. Bei einem Prop beschränkt die Bedingung `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` die Zuständigkeit auf den Spieler, der es gespawnt hat.

## Dateispeicher [#file-storage]

### Warum lösen Aufrufe von `FileStorage` Ausnahmen aus oder bleiben wirkungslos? [#filestorage-calls-throw-or-do-nothing]

In Props und Avataren fehlen die Funktionen für den Dateispeicher. Dort führen die Aufrufe nur zu leeren Stubs und lösen keine Ausnahme aus. In einer Welt lösen sie dagegen eine Ausnahme mit der Meldung „File Storage API is currently not permitted.“ aus, bis der Spieler die Berechtigung `FileStorageApiAllowed` erteilt.

Der Zugriff auf den Dateispeicher lässt sich aus einem Avatar- oder Prop-Skript in ein Weltskript verlagern, das dann festlegt, welcher Client speichert. Das Weltskript ruft dazu einmal in `Start` die Methode `WorldPermissions.Request(...)` auf und führt Aufrufe von `FileStorage` erst aus, wenn `CurrentPermissions.FileStorageApiAllowed` gesetzt ist.

### Warum tritt beim ersten Speichern eine `ArgumentNullException` auf? [#the-first-save-throws-argumentnullexception]

Beim Schreiben einer neuen Datei kann trotz erteilter Berechtigung für den Dateispeicher eine `ArgumentNullException` auftreten. Dasselbe gilt für `ReadFile`, `GetFileSize` und `DeleteFile`, wenn unter dem angegebenen Namen keine Datei existiert. Im aktuellen Spiel-Build liefert die Suche nach einem solchen Namen kein Ergebnis, solange die Berechtigung `FileStorageReadRawFiles` fehlt. Deshalb wird `FileStorageReadRawFiles = true` zusammen mit `FileStorageApiAllowed` angefordert und vor dem Lesen mit `FileExists` geprüft, ob die Datei vorhanden ist. Im CCK-Testmodus im Editor tritt das Problem nicht auf, weil CCK 4.0.3-Preview.2-WASM eine neuere Implementierung des Dateispeichers enthält als der Spiel-Build. Die vollständige Übersicht der Unterschiede steht unter [Dateispeicher](file-storage.md#differences-in-the-current-game-build).

### Warum schlagen Schreibzugriffe fehl, wenn das Speicherkontingent fast ausgeschöpft ist? [#quota-exceeded]

Ein Schreibzugriff schlägt fehl, sobald dadurch die Gesamtgröße der Dateien im Ordner `LocalStorage` der Welt den Wert von `FileStorageStorageLimit` überschreiten würde oder bereits 1000 Dateien gespeichert sind. Abhilfe schafft das Löschen von Dateien vor dem nächsten Schreibzugriff. Ein höheres Kontingent lässt sich anfordern, indem `WorldPermissions.Request` erneut mit einem größeren Wert für `FileStorageStorageLimit` aufgerufen wird.

## Umleitung von Unity-Ereignissen [#unityevent-rewiring]

### Warum erreicht ein persistenter Aufruf das Skript nicht? [#persistent-call-doesnt-reach-the-script]

Wenn die Schaltfläche in Unity ihr Ereignis auslöst, die zugehörige Methode in WASM aber nicht ausgeführt wird, liegt es meist an einem der folgenden Fälle.

| Ursache | Lösung |
| --- | --- |
| Der persistente Aufruf verweist noch auf den Typ `WasmBehaviour`. Das lässt sich nach dem Build im Inspector prüfen, wo `WasmRuntimeBehaviour` als Ziel angezeigt werden sollte. | Ein neuer Build über das CCK stößt die Umleitung der Aufrufe erneut an. |
| Die Methode im Skript ist nicht als `public` deklariert, obwohl die Umleitung öffentliche Methoden voraussetzt. | Die Methode muss öffentlich deklariert werden. |
| Die Methode hat mehrere Parameter. Umleiten lassen sich nur Methoden mit einem Parameter oder ohne Parameter. | Mehrere Argumente lassen sich in einem Struct zusammenfassen, das als einzelnes Argument in Form einer Zeichenkette oder Bytefolge übergeben wird. |

## Angaben für Fehlerberichte [#asking-for-help]

Zu einem Fehlerbericht gehören die Versionen von CCK und Unity, die gewählten Optionen in `CCKWasmProjectDescriptor` sowie der genaue Wortlaut der Fehlerzeile aus der Unity-Konsole bei Build-Fehlern oder aus `Player.log` bei Laufzeitfehlern. Der Speicherort des Logs ist unter [Compilerfehler und Debugging](errors-and-debugging.md#where-the-log-is) beschrieben. Ein möglichst kleines Skript, mit dem sich der Fehler reproduzieren lässt, erleichtert die Fehlersuche, idealerweise als Diff zu einem der [Beispiele](/wasm/examples/).

## Verwandte Themen [#related]

[Berechtigungen](permissions.md) erläutert die Aufteilung der Bindungen zwischen den Linkern und die Zugriffsprüfungen. Unter [Weltberechtigungen](world-permissions.md) ist beschrieben, wie Skripte Berechtigungen anfragen und Spieler sie erteilen. Die [Umleitung von Unity-Ereignissen](unity-events-rewiring.md) erklärt, wie persistente Aufrufe für WASM umgeschrieben werden.
