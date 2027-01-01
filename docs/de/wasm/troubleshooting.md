---
title: Fehlerbehebung
description: "Wenn ein Skript nicht funktioniert: häufige Build- und Laufzeitfehler bei CVR-WASM-Skripten, ihre Symptome und Möglichkeiten zur Behebung."
tags: [wasm, troubleshooting]
sourceHash: "f00f3ab34b0b"
---

Bei der Entwicklung von CVR-WASM-Skripten treten immer wieder ähnliche Fehler auf, die sich anhand ihrer Symptome eingrenzen und beheben lassen. Die Abschnitte behandeln Build-Fehler in Unity, Laufzeitfehler mit und ohne Eintrag im Log sowie Probleme mit Berechtigungen, Speicherung, Netzwerk und UnityEvents.

Unter [Compilerfehler und Debugging](errors-and-debugging.md) sind alle Validator-IDs und die C#-Compilerfehler mit ihren Ursachen in ChilloutVR aufgeführt. Dort ist auch beschrieben, wo das Spiellog liegt und nach welchen Zeilen gesucht werden sollte.

## Build-Fehler [#build-time]

### Warum bleibt der erste CCK-Build bei „Installing...“ stehen? [#first-cck-build-hangs-at-installing]

Beim ersten Build kann der Fortschrittsbalken mehrere Minuten lang „Installing .NET SDK“ oder „Installing WASI SDK“ anzeigen. Das CCK lädt dabei das .NET SDK, das WASI SDK und das CCK-WASM-Modul in den Ordner `ChilloutVR/CVRBuildTools/` unter den lokalen Anwendungsdaten herunter. Eine gewisse Wartezeit ist daher normal. Sobald der erste Build abgeschlossen ist, verwenden weitere Builds die bereits heruntergeladenen Dateien. Falls der Download tatsächlich nicht mehr vorankommt, lässt sich der unvollständige Ordner `local-dotnet` oder `wasi-sdk` löschen. Der nächste Build lädt die Dateien erneut herunter.

### Warum tritt `error CS0103` trotz importiertem Typ auf? [#error-cs0103-for-a-type-that-is-clearly-imported]

Die Unity-Konsole meldet `The name 'Foo' does not exist in the current context`, obwohl Unity das Skript erfolgreich kompiliert hat. Das CCK kompiliert die Skripte ein zweites Mal gegen das CCK-WASM-Modul, das nur die für Skripte verfügbaren Teile von Unity enthält. Andere Typen (etwa `UnityEngine.Application`) führen daher zu einem Compilerfehler. Die Verwendung des Typs muss entfallen oder durch eine verfügbare Alternative ersetzt werden. Unter [Nicht verfügbare APIs](api/not-exposed.md) sind die fehlenden APIs aufgeführt.

### Warum erscheint `error CS0104`: 'Object' is an ambiguous reference? [#error-cs0104-object-is-an-ambiguous-reference]

Bei der Kompilierung fügt das CCK jedem Skript `using System;` sowie einige weitere Namensräume hinzu, sodass `Object` sowohl `System.Object` als auch `UnityEngine.Object` bezeichnen kann. Der vollständige Typname `UnityEngine.Object` löst die Mehrdeutigkeit auf.

### Warum meldet `error NETSDK1005` ein fehlendes Zielframework? [#error-netsdk1005-no-matching-frameworks]

Das installierte .NET SDK entspricht nicht der vom CCK fest vorgegebenen Version (im aktuellen CCK `10.0.100-preview.5.25277.114`). Nach dem Löschen des Ordners `local-dotnet` in `CVRBuildTools` installiert der nächste Build wieder genau die erforderliche Version.

### Warum bricht der Build mit `WasmCompilationException: Failed To Compile Wasm` ab? [#wasmcompilationexception-failed-to-compile-wasm]

Wenn der CCK-Build mit dieser Ausnahme fehlschlägt, stehen unmittelbar darüber eine oder mehrere Zeilen mit `error`, meist `error CS`. Der Ausnahmetext enthält außerdem den Exitcode von `dotnet publish` und wiederholt alle Ausgabezeilen außer Warnungen. Die zu behebenden Fehler stehen weiter oben in der Unity-Konsole. Häufige Ursachen sind die Verwendung eines für Skripte nicht verfügbaren API-Elements, Code, der Reflection benötigt, obwohl sie deaktiviert ist (Standardeinstellung), oder ein fehlendes `partial` an einem `WasmBehaviour` (`CS0260`).

### Warum treten Warnungen oder Fehler zu Reflection auf? [#reflection-warnings-or-errors]

Die Meldungen `IL2026`, `IL3050` oder `IL3002` beziehen sich auf Reflection oder „Using dynamic code“. Ein Teil des Codes benötigt Reflection zur Laufzeit, die beim Build standardmäßig deaktiviert ist. Da Skripte fast nie auf Reflection angewiesen sind, empfiehlt es sich, den Code entsprechend anzupassen. Alternativ lässt sich `enableReflection` am `CCKWasmProjectDescriptor` aktivieren, wodurch das Modul allerdings erheblich größer wird.

## Laufzeitfehler mit Logeintrag [#runtime-an-error-in-the-log]

Wenn das Spiel einen Aufruf verweigert, nennt das Log den Aufruf und den Ausnahmetyp. Das Skript erhält die Ausnahme mit derselben Meldung (siehe [Ausnahmen im Skript](errors-and-debugging.md#exceptions-in-your-script)).

### Warum wird ein `catch` für einen bestimmten Ausnahmetyp nie ausgeführt oder lässt sich nicht kompilieren? [#a-catch-for-a-specific-exception-type-never-runs-or-does-not-compile]

Bei einem Release-Build (standardmäßig bei Build & Test und Uploads) erhält das Skript jede vom Spiel ausgelöste Ausnahme als `WasmScripting.WasmRemoteException`, unabhängig vom Typ im Log. Bei einem Debug-Build (CCK-Testmodus oder Enable Debugging am `CCKWasmProjectDescriptor`) wird jede Ausnahme in eine andere Ausnahme eingeschlossen, bevor sie bei `catch` ankommt. Die Angabe der konkreten Typen funktioniert ebenfalls nicht. In der CCK-Version, gegen die Unity die Skripte kompiliert, fehlt `WasmRemoteException`. Mit `catch (WasmAccessDeniedException)` schlägt der CCK-Build mit `CS0246` fehl. Stattdessen lässt sich `Exception` abfangen und die Meldung über `e.GetBaseException().Message` auslesen (siehe [Ausnahmen im Skript](errors-and-debugging.md#exceptions-in-your-script)).

### Wann erscheint `requires Self scope, the target object is ExternalContent.`? [#requires-self-scope-the-target-object-is-externalcontent]

Das Skript hat auf ein Objekt außerhalb des eigenen Inhalts geschrieben, etwa auf den Avatar eines anderen Spielers oder aus einem Prop heraus auf ein Weltobjekt. Lesezugriffe auf fremde Inhalte sind möglich, Schreibzugriffe setzen jedoch ein Objekt innerhalb der eigenen Welt, des eigenen Props oder Avatars voraus. Wird für das Zielobjekt `None` gemeldet, handelt es sich um ein Prefab-Asset. Für den Zugriff ist dann eine Instanz in der Szene erforderlich.

### Wann erscheint `requires Self owner context, this script runs as Other.`? [#requires-self-owner-context-this-script-runs-as-other]

Ein solcher Aufruf ist nur auf dem Client des Besitzers des Inhalts möglich, bei einem Prop also auf dem Client des Spielers, der es gespawnt hat. Ein Beispiel dafür ist `Prop.Destroy`. Vor dem Aufruf lässt sich der Besitzerkontext mit `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` prüfen. Alternativ kann eine Netzwerknachricht den Client des betreffenden Spielers veranlassen, den Aufruf auszuführen.

### Warum lösen alle Unity-Aufrufe in einem Avatarskript Ausnahmen aus? [#every-unity-call-throws-in-an-avatar-script]

Ein Avatarskript löst mit „this script runs as None“ selbst bei Gettern wie `transform.position` Ausnahmen aus, obwohl dasselbe Skript im CCK-Testmodus und in Props funktioniert. Im aktuellen Spiel-Build haben Avatarskripte keinen Besitzer, weshalb alle Aufrufe fehlschlagen, bei denen das Spiel die Zugriffsrechte des Skripts prüft. Das lässt sich durch Skriptcode nicht beheben (siehe [Berechtigungen](permissions.md#avatar-scripts)). Die Avatarlogik muss sich auf die dort funktionierenden Aufrufe beschränken (die CVR-Getter, `Networking`, `Debug.Log`) oder in ein Prop oder eine Welt verlagert werden.

### Warum erscheint eine `TrapException` im Log? [#trapexception-in-the-log]

Das Spiel hat einen Aufruf abgebrochen, weil das Rechenbudget überschritten wurde oder im Skript ein schwerwiegender Fehler aufgetreten ist. Erfolgt der Abbruch beim Erstellen der Behaviours eines Inhalts, gelten dessen Skripte als abgestürzt und werden danach nicht mehr ausgeführt. Ebenso endgültig ist ein Abbruch wegen Budgetüberschreitung mitten im Code eines späteren Ereignisses. Das Spiel führt zwar weiterhin Aufrufe aus, doch jeder weitere Aufruf für diesen Inhalt schlägt sofort fehl. Im Log erscheint daher in jedem Frame eine `TrapException`, und erst beim erneuten Laden des Inhalts laufen dessen Skripte wieder. Eine nicht abgefangene Ausnahme in `OnWorldPermissionsChanged` erzeugt ebenfalls eine `TrapException` im Log, in diesem Fall laufen die Skripte jedoch weiter.

Rechenintensive Arbeit lässt sich auf mehrere Frames verteilen. Lange Schleifen über Spieler oder Szenenobjekte sollten vermieden werden. Für Props und Avatare stehen höchstens 50 ms pro Aufruf und etwa 50 ms Rechenzeit pro Sekunde zur Verfügung. Bei Welten sind es 200 ms pro Aufruf und etwa 200 ms pro Sekunde (siehe [Grenzwerte](limits.md#compute-budget)).

### Warum tritt bei einem Textur-, Shader- oder Physikaufruf eine Ausnahme auf? [#an-exception-from-a-texture-shader-or-physics-call]

Eine Schutzprüfung hat die Argumente zurückgewiesen. Unzulässig sind Texturen mit mehr als 16384 Pixeln pro Seite oder mehr als 1 GiB, nicht initialisierte Texturen, globale Shader-Eigenschaften ohne eines der Präfixe `_CCK`, `_AudioTexture` oder `_Udon`, Schwerkraftwerte über 1000 sowie Zahlenwerte, die nicht endlich sind. Für die Argumente gelten die Vorgaben unter [Grenzwerte](limits.md#guards).

### Warum verhindert der Fehler eines Skripts die Ausführung von `Update` in anderen Skripten? [#one-scripts-error-stops-other-scripts-update]

Alle aktivierten Behaviours eines Inhalts erhalten `Update` (und die übrigen Frame-Ereignisse) in einem gemeinsamen Durchlauf nacheinander. Die Reihenfolge lässt sich nicht steuern (`[DefaultExecutionOrder]` hat keine Wirkung, siehe [Ausführungsreihenfolge](events.md#execution-order)). Eine nicht abgefangene Ausnahme in `Update` eines Behaviours beendet den Durchlauf für den aktuellen Frame. Dadurch wird `Update` auch bei den noch ausstehenden Behaviours nicht ausgeführt, und das Log enthält die Ausnahme in jedem Frame. Der Fehler muss behoben oder die Ausnahme innerhalb des betroffenen `Update` abgefangen werden.

## Laufzeitprobleme ohne Logeintrag [#runtime-nothing-in-the-log]

### Warum bleibt das Skript ohne Wirkung und ohne Logeintrag? [#the-script-silently-does-nothing]

Ein Aufruf hat keine Wirkung und erzeugt keinen Eintrag im Log. Folgende Ursachen kommen häufig infrage.

| Ursache | Prüfung |
| --- | --- |
| Der Aufruf ist nur in Welten verfügbar. Das Skript befindet sich in einem Prop oder Avatar, wo sich der Aufruf zwar kompilieren lässt, aber wirkungslos bleibt. | Kennzeichnung des API-Elements auf seiner Seite in der [Typreferenz](api/types/) oder in der [Übersicht der API-Bindungen](api/bindings-surface.mdx). |
| Das CCK-Modul enthält die API, doch im Spiel bleibt sie wirkungslos (`CVR.CVRClone`). | [Nicht verfügbare APIs](api/not-exposed.md#in-the-module-but-not-callable). |
| Ein nur in Welten verfügbarer Aufruf hat ein Objekt zurückgegeben. Da es nicht `null` ist, wird es bei der Nullprüfung nicht erkannt. Der nächste Aufruf an diesem Objekt schlägt fehl oder wirkt auf ein unbeteiligtes Objekt. | Vor dem Aufruf den Inhaltstyp prüfen. Eine nachträgliche Prüfung des Rückgabewerts reicht nicht aus. |
| Der Name einer Ereignismethode ist falsch geschrieben, weshalb das Spiel sie nie aufruft. | Abgleich mit der Seite [Ereignisse](events.md). Die Methode für das Berechtigungsereignis heißt `OnWorldPermissionsChanged`. In den Kommentaren des CCK steht noch der ältere Name `OnPermissionsResult`, unter dem die Methode nie aufgerufen wird. |
| Der Zielmethode eines UnityEvents fehlt `[ExternallyVisible]`. | Siehe [Warum erreichen UnityEvent-Aufrufe das Skript nicht?](#unityevent-calls-do-not-reach-the-script). |
| Eine Schutzprüfung hat den Wert begrenzt. Beispielsweise blendet `Light.cullingMask` die Layer 13 bis 15 aus und die Schattendistanz wird begrenzt. | [Grenzwerte](limits.md#guards). |
| Der Code läuft auf einer Kopie des Inhalts, bei der die Prüfung des Besitzerkontexts zum vorzeitigen Ende des Aufrufs führt. | Den Rückgabewert von `WasmUtils.GetOwnerContext()` auf jedem Client protokollieren. |

Mit `#if CVR_SCRIPTING_CONTEXT_WORLD` lässt sich Code, der nur in Welten sinnvoll ist, auf Welt-Builds beschränken. So enthält der Build eines Props oder Avatars keine wirkungslosen Aufrufe.

### Warum reagiert ein Prop nicht mehr, nachdem der Spieler, der es gespawnt hat, die Instanz verlassen hat? [#a-prop-stops-responding-after-its-spawner-leaves]

Der Besitzer eines Props wird beim Laden jeder Kopie festgelegt. Bleibt das Prop nach dem Verlassen dieses Spielers bestehen, laufen alle verbleibenden Kopien im Besitzerkontext `Other`. Code, der `Self` voraussetzt, wird daher nirgends ausgeführt, und der Vergleich von `Prop.GetCurrentProp().GetSpawner()` mit `null` ergibt true. Beim Verlassen der Instanz durch den Spieler, der das Prop gespawnt hat, lässt sich dessen Zustand über `OnPlayerLeft` einfrieren, wie unter [Prop-Skripting](prop-scripting.md#when-the-spawner-leaves) gezeigt.

## Serialisierung nach einem erneuten Build [#serialization-after-a-rebuild]

### Warum wird ein öffentliches Feld nach einem erneuten Build zurückgesetzt? [#public-field-reset-after-rebuild]

Ein im Unity-Inspector eingestellter Wert fällt nach einem CCK-Build auf den Standardwert zurück. Das Feld ist als `public` deklariert, hat aber einen nicht unterstützten Typ oder verwendet eine selbst definierte Klasse oder einen Struct mit einem nicht unterstützten Feld. Bereits ein privates Feld ohne `[SerializeField]`, eine automatisch implementierte Eigenschaft oder ein Feld mit einem nicht unterstützten Typ genügt, damit der gesamte Typ von der Serialisierung ausgeschlossen wird. Abhilfe schafft der Wechsel zu einem unterstützten Typ oder die Kennzeichnung des eigenen Typs mit `[Serializable]` und `partial` sowie die Anpassung seiner Felder (siehe [Serialisierung](serialization.md#your-own-classes-and-structs)).

### Warum verliert ein privates Feld seinen Inspector-Wert? [#private-field-loses-its-inspector-value]

Ein privates Feld enthält im Spiel den Standardwert anstelle des im Inspector eingestellten Werts. Wie in Unity erscheint das Feld mit `[SerializeField]` im Inspector, und sein Wert wird beim Build übernommen. Allein durch `[WasmSerialized]` wird das Feld nicht im Inspector angezeigt. Das Attribut übernimmt lediglich den Wert, den das Feld zum Zeitpunkt des Builds im Editor enthält. Keines der beiden Attribute speichert Werte, die das Skript zur Laufzeit ändert. Bei jedem Laden des Inhalts erhält das Feld wieder den beim Build gespeicherten Wert. Daten, die über einen Besuch hinaus erhalten bleiben sollen, gehören daher in den [Dateispeicher](file-storage.md).

### Warum behält ein öffentliches Feld unerwartet seinen Wert? [#public-field-unexpectedly-keeps-a-value]

Im umgekehrten Fall behält ein öffentliches Feld, das als Laufzeitzustand vorgesehen ist, seinen Wert aus dem Editor, weil öffentliche Felder standardmäßig serialisiert werden. Mit `[NonWasmSerialized]` am Feld lässt sich dies verhindern.

## Weltberechtigungen [#world-permissions]

### Warum erscheint die Berechtigungsabfrage nicht? [#the-permission-prompt-never-appears]

Das Spiel zeigt pro Ladevorgang einer Welt höchstens eine Abfrage an. Entspricht die Anfrage bereits der für diese Welt gespeicherten Auswahl des Spielers, erscheint keine Abfrage. Die folgenden Punkte werden der Reihe nach geprüft.

1. Prüfen, ob es sich um ein Weltskript handelt. In einem Prop oder Avatar hat `WorldPermissions.Request` keine Wirkung.
2. Sicherstellen, dass die Anfrage in `Start` oder später erfolgt. Anfragen aus `Awake` oder aus dem Aufruf von `OnWorldPermissionsChanged` beim Laden der Welt können verworfen werden.
3. Prüfen, ob während desselben Besuchs bereits eine andere Berechtigungsabfrage erfolgt ist. Nur die erste Anfrage, die eine Abfrage öffnet, zählt.
4. Prüfen, ob der Spieler die angeforderten Berechtigungen bereits in genau dieser Form bestätigt hat. Für einen erneuten Test der Abfrage die Datei `WasmPermissions.json` im Datenordner der Welt löschen (der Speicherort steht unter [Weltberechtigungen](world-permissions.md#testing)).
5. Prüfen, ob `Request` eine Ausnahme ausgelöst hat. Eine Domain in `HttpAllowedDomains`, die nicht mit `https://` beginnt, löst die Ausnahme mit der Meldung `only https protocol is allowed in http api` aus.

### Warum erscheint die Berechtigungsabfrage bei jedem Besuch? [#the-prompt-appears-on-every-visit]

Die gespeicherte Auswahl des Spielers weicht von der Anfrage ab, sodass bei jedem Besuch erneut nachgefragt wird. Entweder hat der Spieler eine Berechtigung deaktiviert oder der angeforderte Wert von `FileStorageStorageLimit` entspricht keiner Stufe des Schiebereglers, weshalb die gespeicherte Auswahl nie mit der Anfrage übereinstimmen kann. Für das Speicherkontingent eignet sich eine Stufe wie 64 KB, 1 MB oder 4 MB. Unter [Weltberechtigungen](world-permissions.md#asking) ist beschrieben, wie sich die Abfrage auf einen einmaligen Vorgang beschränken lässt.

### Warum wird `OnWorldPermissionsChanged` nie ausgelöst? [#onworldpermissionschanged-never-fires]

Entweder ist der Methodenname falsch geschrieben (er lautet `OnWorldPermissionsChanged`) oder das Skript befindet sich in einem Prop oder in der Kopie eines Avatars auf dem Client eines anderen Spielers. Dort wird die Methode nicht aufgerufen. Die Kopie auf dem Client des Avatarträgers erhält hingegen das Ereignis der Welt (siehe [Weltberechtigungen](world-permissions.md#props-and-avatars)). Auch wenn der Spieler in der Abfrage Ignore auswählt, bleibt der Aufruf aus. Sowohl `void OnWorldPermissionsChanged()` als auch `void OnWorldPermissionsChanged(WorldPermissions granted)` funktionieren unabhängig davon, ob die Methode privat oder öffentlich ist. Beim Laden der Welt wird sie auch ohne Berechtigungsanfrage einmal aufgerufen. Die Methode muss parameterlos sein oder genau einen Parameter vom Typ `WorldPermissions` haben. Bei anderen Parametertypen gelingt zwar der Build, doch bei jeder Zustellung des Ereignisses schlägt der Aufruf wegen einer ungültigen Typumwandlung fehl.

### Warum gibt `Player.GetUserId()` den Wert `00000000-0000-0000-0000-000000000000` zurück? [#playergetuserid-returns-00000000-0000-0000-0000-000000000000]

Der Spieler hat User Identity für diese Welt nicht erlaubt oder die Benutzer-ID wurde innerhalb des Aufrufs von `OnWorldPermissionsChanged` unmittelbar nach der Bestätigung mit Apply ausgelesen. Zu diesem Zeitpunkt gilt beim Abfragen der ID noch die vorherige Auswahl. Die Benutzer-ID lässt sich einen Frame später auslesen.

## Dateispeicher [#file-storage]

### Warum lösen Aufrufe von `FileStorage` Ausnahmen aus oder bleiben wirkungslos? [#filestorage-calls-throw-or-do-nothing]

In einem Prop oder Avatar bleiben die Aufrufe ohne Wirkung und geben leere Werte zurück, ohne einen Fehler zu melden. In einer Welt lösen sie die Ausnahme mit der Meldung „File Storage API is currently not permitted.“ aus, bis der Spieler die Berechtigung File Storage erteilt.

Der Dateispeicherzugriff lässt sich in ein Weltskript verlagern, das festlegt, welcher Client speichert. Dazu ruft das Weltskript `WorldPermissions.Request(...)` in `Start` auf und nutzt `FileStorage` erst, nachdem `OnWorldPermissionsChanged` die Berechtigung `FileStorageApiAllowed` gemeldet hat.

### Warum tritt beim ersten Speichern eine `ArgumentNullException` auf? [#the-first-save-throws-argumentnullexception]

Obwohl der Spieler File Storage erlaubt hat, löst das Schreiben einer noch nicht vorhandenen Datei eine `ArgumentNullException` aus. Dasselbe gilt für `ReadFile`, `GetFileSize` und `DeleteFile`, wenn unter dem angegebenen Namen keine Datei existiert. Im aktuellen Spiel-Build tritt dies auf, solange Read User Files (`FileStorageReadRawFiles`) nicht ebenfalls erlaubt ist. Daher müssen beide Berechtigungen angefordert werden. Vor dem Lesen lässt sich die Existenz der Datei mit `FileExists` prüfen. Im CCK-Testmodus im Editor tritt das Problem nicht auf, weil CCK 4.0.3-Preview.2-WASM eine neuere Implementierung des Dateispeichers enthält als das Spiel. Alle Unterschiede sind unter [Dateispeicher](file-storage.md#differences-in-the-current-game-build) aufgeführt.

### Warum schlagen Speichervorgänge nach einiger Zeit fehl? [#saves-stop-working-after-a-while]

Beim Schreiben tritt eine Ausnahme mit der Meldung „The directory size limit was reach...“ oder „The max file limit was reached...“ auf. Die gespeicherten Dateien der Welt würden zusammen mit ihren Headern und der Indexdatei des Spiels das vom Spieler gewählte Speicherkontingent überschreiten, oder es sind bereits 1000 Dateien für die Welt vorhanden. Nicht mehr benötigte Dateien lassen sich mit weniger Daten überschreiben und bestehende Namen wiederverwenden, statt neue Dateien anzulegen. Beim Überschreiben zählt nur die Größendifferenz, und `DeleteFile` kann im aktuellen Spiel-Build keine gespeicherte Datei entfernen. Weitere Möglichkeiten sind ein kompaktes Speicherformat oder die Anforderung eines größeren Speicherkontingents mit `WorldPermissions.Request`. Auch eine nachträgliche Verringerung des Kontingents durch den Spieler auf der Seite Permissions der Welt kommt als Ursache infrage.

### Warum lässt sich eine gespeicherte Datei nicht wiederfinden? [#a-saved-file-cannot-be-found-again]

Der Dateiname enthält Zeichen außerhalb des ASCII-Zeichensatzes, die der aktuelle Spiel-Build beim Speichern zulässt, beim Wiederfinden der Datei aber nicht unterstützt. Oder zwei Namen unterscheiden sich nur in Zeichen, die Windows in Dateinamen nicht zulässt (etwa `/`). Diese Zeichen werden entfernt, sodass beide Namen dieselbe Datei bezeichnen. Dateinamen sollten daher kurz sein und nur ASCII-Zeichen enthalten.

## Netzwerk [#networking]

### Warum schlägt `Networking.SendMessage` ohne Fehlermeldung fehl? [#networkingsendmessage-silently-fails]

Eine gesendete Nachricht kommt bei keinem anderen Client an. Möglicherweise überschreiten die Nutzdaten 8113 Byte oder die Warteschlange 256 KB. In beiden Fällen gibt `Networking.WillMessageBeDropped(size)` den Wert true zurück. Die Größe ist mit `BufferWriter.Position` zu bestimmen, nicht mit `Length`. Nachrichten können auch in der Warteschlange verbleiben, weil das Kurzzeitlimit ausgeschöpft ist. Das zeigt `Networking.NetworkCloggedPercentage()` an. Möglicherweise gehören alle IDs in `playerIds` zu Spielern, die die Instanz verlassen haben, oder die Liste enthält nur die ID des Absenders. Damit der sendende Client die eigene Nachricht ebenfalls empfängt, ist `loopback: true` erforderlich. Es kann auch sein, dass die Kopie des Inhalts auf dem empfangenden Client beim Eintreffen der Nachricht noch nicht geladen war.

Je nach Ursache lassen sich die Nutzdaten in kleinere Abschnitte aufteilen, Nachrichten seltener senden oder die Spielerliste aktualisieren. Später geladene Kopien können den aktuellen Zustand anfordern. Die vollständigen Regeln stehen unter [Netzwerk](networking.md).

### Warum kommen Nachrichten von einem Avatar nie an? [#messages-from-an-avatar-never-arrive]

Im aktuellen Spiel-Build kann die Kopie eines Avatars auf dem Client des Avatarträgers keine Nachrichten mit den übrigen Kopien austauschen, da sie eine andere Netzwerkadresse erhält. Die Netzwerklogik lässt sich in ein vom Avatar gespawntes Prop verlagern. Der Grund ist unter [Netzwerk](networking.md#avatar-scripts) erläutert.

### Warum laufen Ereignishandler auf dem falschen Client? [#handlers-run-on-the-wrong-client]

Logik, die für einen einzelnen Client vorgesehen ist, läuft auf allen Clients oder auf keinem. Alle Clients führen dasselbe Skript aus, und allein der Skriptcode bestimmt den zuständigen Spieler. Bei einer Beschränkung durch `Networking.GetInstanceOwner() == LocalPlayer.PlayerObject` wird die Logik nirgends ausgeführt. Im aktuellen Spiel-Build gibt `GetInstanceOwner()` ein Objekt zurück, das keinem tatsächlichen Spieler entspricht. Der Vergleich ergibt daher auf jedem Client false.

Der zuständige Spieler lässt sich im Skript bestimmen. Dazu ermittelt jeder Client aus `Player.GetAllPlayers()` den Spieler mit der niedrigsten Netzwerk-ID. Das Ergebnis ist auf allen Clients gleich. Wenn der ermittelte Spieler nicht `LocalPlayer.PlayerObject` entspricht, endet der Aufruf vorzeitig. Beim Empfang übernimmt das Skript ausschließlich Zustandsdaten dieses Spielers. Unter [Netzwerk](networking.md#authority-patterns) stehen die Hilfsfunktion und die Behandlung von Beitritten und Austritten. Bei einem Prop lässt sich die Zuständigkeit mit `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` auf den Spieler beschränken, der es gespawnt hat.

## UnityEvents [#unityevents]

### Warum erreichen UnityEvent-Aufrufe das Skript nicht? [#unityevent-calls-do-not-reach-the-script]

Eine Schaltfläche löst ihr Ereignis aus, doch die zugehörige Skriptmethode wird nicht ausgeführt. Häufig liegt eine der folgenden Ursachen vor.

| Ursache | Lösung |
| --- | --- |
| Der Methode fehlt `[ExternallyVisible]`. | Das Attribut ergänzen. Ohne dieses wird der Aufruf beim Build zwar weiterhin umgeleitet, das Skript findet die Methode jedoch nicht. |
| Die Methode ist nicht als `public` deklariert. | Die Methode öffentlich deklarieren. |
| Die Methode hat mehrere Parameter. Persistente Aufrufe übergeben höchstens ein Argument. | Die Methode parameterlos gestalten oder genau einen Parameter vom Typ `int`, `float`, `string`, `bool` oder `Object` verwenden. |
| Der Aufruf wurde beim Build nicht umgeleitet. | Erneut einen Build über das CCK erstellen und in den Zeilen mit `[RewireUnityEvents]` in der Unity-Konsole nach dem Ziel suchen. |

Unter [Umleitung von Unity-Ereignissen](unity-events-rewiring.md) sind das Verfahren und die Bedeutung der Konsolenausgaben beschrieben.

## Angaben für Fehlerberichte [#asking-for-help]

Zu einem Fehlerbericht gehören die Versionen von CCK und Unity, die geänderten Optionen am `CCKWasmProjectDescriptor` und der genaue Wortlaut der Fehlerzeile aus der Unity-Konsole bei Build-Fehlern oder aus `Player.log` bei Laufzeitfehlern. Der Speicherort des Logs ist unter [Compilerfehler und Debugging](errors-and-debugging.md#where-the-log-is) beschrieben. Ein möglichst kleines Skript, mit dem sich der Fehler reproduzieren lässt, erleichtert die Fehlersuche, idealerweise im Vergleich zu einem der [Beispiele](/wasm/examples/).

## Verwandte Themen [#related]

Unter [Berechtigungen](permissions.md) sind die Zugriffsrechte von Skripten beschrieben, unter [Weltberechtigungen](world-permissions.md) die Berechtigungsabfrage und die Antwortmöglichkeiten. [Dateispeicher](file-storage.md) erläutert die Besonderheiten der Speicherung und [Umleitung von Unity-Ereignissen](unity-events-rewiring.md) zeigt, wie persistente Aufrufe das Skript erreichen.
