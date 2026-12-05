---
title: Fehlerbehebung
description: So erkennst und behebst du die häufigsten Build- und Laufzeitfehler in CVR-WASM-Skripten.
tags: [wasm, troubleshooting]
sourceHash: "9e8248ab9852"
---

Hier findest du typische Fehler beim Schreiben von CVR-WASM-Skripten, woran du sie erkennst und wie du sie behebst. Manche treten schon beim Build in Unity oder beim Publish-Schritt des CCK auf, andere erst zur Laufzeit in CVR oder in der Skriptlogik für Berechtigungen, Serialisierung, Netzwerk und Speicherung.

Unter [Compilerfehler und Debugging](errors-and-debugging.md) findest du alle Validator-IDs, die C#-Compilerfehler mit ihren Ursachen in ChilloutVR sowie den Pfad zum Spiellog und die Logzeilen, nach denen du suchen solltest.

## Beim Build

### Der erste CCK-Build hängt bei „Installing...“

Beim ersten Build bleibt der Fortschrittsbalken länger als ein paar Minuten bei „Installing .NET SDK“ oder „Installing WASI SDK“ stehen. Der erste Build lädt das .NET SDK, das WASI SDK und das CCK-WASM-Modul in den Ordner `ChilloutVR/CVRBuildTools/` unter deinen lokalen Anwendungsdaten. Dabei ist eine gewisse Wartezeit normal. Lass den ersten Build einmal durchlaufen. Bei weiteren Builds verwendet das CCK die zwischengespeicherten Dateien. Hängt der Download tatsächlich, lösche die unvollständigen Ordner `local-dotnet/` und `wasi-sdk/` und starte den Build erneut. `WasmBuildUtility.EnsureDotnetInstalled` lädt sie dann erneut herunter.

### `error CS0103` in einer WasmBehaviour-Unterklasse

Die Unity Console meldet `The name 'Foo' does not exist in the current context`, obwohl du den Typ importiert hast. Der WASM-Publish-Schritt nutzt `Microsoft.NET.Sdk` mit den Shim-Assemblies des CCK-WASM-Moduls. Typen aus der vollständigen `UnityEngine`-DLL, die im Shim fehlen, etwa `UnityEngine.Application`, führen deshalb beim Publish-Schritt von dotnet zu Fehlern, obwohl Unity sie im Editor akzeptiert. Entferne den Zugriff oder verwende eine API mit Bindung. Welche APIs fehlen, steht unter [Nicht verfügbare APIs](api/not-exposed.md).

### `error NETSDK1005`: Kein passendes Framework

Wenn dotnet beim Publish-Schritt das Zielframework beanstandet, weicht die installierte dotnet-Version von der in `WasmBuildUtility.DotnetVersion` festgelegten Version ab (im aktuellen CCK `10.0.100-preview.5.25277.114`). Lösche den Ordner `local-dotnet` in `CVRBuildTools`, damit der Build genau diese Version neu installiert.

### `WasmCompilationException: Failed To Compile Wasm`

Der CCK-Build bricht mit dieser Ausnahme ab. Direkt darüber stehen eine oder mehrere Zeilen mit `error`, meistens `error CS*`. Die Ausnahme nennt außerdem den Exitcode von `dotnet publish` und wiederholt alle Ausgabezeilen außer Warnungen. Dein Skript lässt sich für WASM nicht kompilieren. Scrolle in der Unity Console zu den Fehlerzeilen hoch und behebe die dort gemeldeten Fehler. Häufige Ursachen sind APIs ohne Bindung (siehe oben), nicht aufgelöste generische Methoden, die trotz `IlcDisableReflection=true` Reflection benötigen, und `async void`-Methoden, bei denen ein `Task` über den Aufruf von `Update` oder eines Ereignishandlers hinaus weiterläuft.

### ILC meldet Fehler wegen Reflection

Du bekommst die Warnungen `IL2026`, `IL3050` oder `IL3002` zum Einsatz von dynamischem Code („Using dynamic code“). Der Build behandelt sie als Fehler. Ein Teil deines Codes braucht Reflection zur Laufzeit, und in der .csproj steht standardmäßig `<IlcDisableReflection>true</IlcDisableReflection>`. Entferne nach Möglichkeit die Reflection, denn die Unity-Bindungen kommen fast immer ohne sie aus. Du kannst auch `CCKWasmProjectDescriptor.enableReflection = true` setzen. Dadurch wird das Modul allerdings deutlich größer.

## Laufzeitfehler im CVR-Log

Leitet eine Bindung eine Ausnahme an dein Skript weiter, schreibt der Host auch `<import> threw <Type>, dispatching to the wasm module to handle.` ins CVR-Log. Dort steht der Name des Imports, zum Beispiel `Transform_set_position_1`.

### `WasmAccessDeniedException: X requires Self scope, the target object is ExternalContent.`

Du hast versucht, ein Objekt außerhalb deines Wurzelobjekts zu ändern, etwa den Avatar eines anderen Spielers oder aus einem Prop heraus ein Objekt in der Welt. Du kannst fremde Objekte lesen. Zum Schreiben brauchst du eine Referenz auf ein Kindobjekt unter deinem eigenen Wurzelobjekt. Ist der Geltungsbereich des Ziels `None`, gehört das Objekt zu einem Prefab-Asset. Verwende dann eine Instanz in der Szene.

### `WasmAccessDeniedException: X requires Self owner context, this script runs as Other.`

Der Aufruf funktioniert nur auf dem Client des Besitzers. Bei einem Prop ist das der Spieler, der es gespawnt hat. Ein Beispiel dafür ist `Prop.Destroy`. Prüfe vor dem Aufruf `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` oder schicke dem Besitzer eine Netzwerknachricht, damit sein Client den Aufruf ausführt.

### Jeder Unity-Aufruf in einem Avatarskript löst eine Ausnahme aus

Ein Avatarskript wirft selbst bei Gettern wie `transform.position` eine `WasmAccessDeniedException` mit „this script runs as None“. Im CCK-Testmodus und in Props läuft dasselbe Skript. Der Client setzt den Objekt- und Besitzerkontext für das Wurzelobjekt eines Avatars auf `None`. Keine Zugriffsmaske lässt `None` zu (siehe [Berechtigungen](permissions.md#layer-2-the-script-context)). In diesem Spielbuild kannst du das im Skript nicht beheben. Beschränke die Logik im Avatarskript auf Aufrufe ohne Zugriffsprüfung oder verlagere sie in ein Prop oder eine Welt.

### Das Skript bleibt ohne Wirkung und meldet keinen Fehler

Ein Aufruf zeigt keine Wirkung, und im Log steht nichts dazu. Häufig liegt es an einem dieser Fälle.

| Ursache | Was du prüfen kannst |
| --- | --- |
| Die Funktion steht nur in Welten zur Verfügung, dein Skript läuft aber in einem Prop oder Avatar. Im Prop-Linker fehlt die Funktion, deshalb steckt hinter dem Import ein leerer Stub. | [Bindungsübersicht](api/bindings-surface.mdx) und [Architektur](architecture.md#what-only-the-world-linker-has). |
| In diesem Client gibt es für die Funktion überhaupt keine Bindung. | Suche im Spiel nach dem Binder für den Typ, etwa `WasmScripting.Bindings.UnityEngine.TransformLinks`, oder sieh in den CVR-Binderklassen wie `PlayerBindings` nach. |
| Für Props und Avatare sind nur bestimmte Überladungen gebunden, und du rufst eine andere auf. Im aktuellen Spielbuild gibt es keinen solchen Member. Das spielt erst eine Rolle, wenn ein späterer Build einen solchen Fall einführt. | Auf der Seite des Members in der [Typreferenz](api/types/) zeigt das Badge, welche Überladung funktioniert. |
| Das CCK-Modul deklariert die API, aber das Spiel stellt dafür keine Bindung bereit (`CVR.CVRClone`). | [Nicht verfügbare APIs](api/not-exposed.md#in-the-module-but-not-callable). |
| Ein Aufruf über einen Stub hat ein Objekt zurückgegeben. Der Stub liefert das Handle `0`. Es gilt nicht als null, deshalb greift deine Nullprüfung nicht. Der nächste Aufruf schlägt fehl oder wirkt auf ein ganz anderes Objekt. | Prüfe vor dem Aufruf den Inhaltstyp. |
| Der Methodenname eines Ereignisses stimmt nicht exakt mit `UnityEvents` oder `GameEvents` überein. | Verwende `OnWorldPermissionsChanged` statt `OnPermissionsResult`. |
| Ein persistenter UnityEvent-Aufruf wurde nicht umgeleitet. | Stelle sicher, dass das Ziel eine Unterklasse von `WasmBehaviour` ist, und starte den Build erneut. |
| Eine Schutzprüfung hat den Wert begrenzt. Zum Beispiel blendet `Light.cullingMask` die Layer 13 bis 15 aus, und die Schattendistanz wird begrenzt. | [Grenzwerte](limits.md#guards). |

Gleiche die Namen deiner Ereignismethoden mit den Enums `WasmScripting.Enums.UnityEvents` und `GameEvents` ab und suche deine Aufrufe in den Bindungslisten. Schließe Code, der nur in Welten läuft, in einen Block mit `#if CVR_SCRIPTING_CONTEXT_WORLD` ein.

### `TrapException` im Log

Entweder hat der Aufruf sein Rechenbudget überschritten oder im Gast ist ein Trap aufgetreten, etwa durch einen Zugriff außerhalb des Gastspeichers, eine Unreachable-Instruktion oder eine unbehandelte Ausnahme im Gast. Was danach passiert, hängt vom Zeitpunkt ab. Bei einem Trap während des Ladens oder beim Erstellen eines Behaviours gilt die VM als abgestürzt und führt keine weiteren Ereignisse aus. Tritt der Trap erst bei einem späteren Ereignis auf, landet er im Log und die VM läuft weiter. Überschreitet etwa `Update` das Budget, wiederholt sich das in jedem Frame.

Verteile aufwendige Arbeit auf mehrere Frames, vermeide lange Schleifen über Spieler oder Szenenobjekte und fange erwartete Ausnahmen in deinen Ereignishandlern ab. Props und Avatare haben höchstens 50 ms Rechenzeit pro Aufruf und 50 ms pro Sekunde. In Welten sind es 200 ms pro Aufruf und 200 ms pro Sekunde (siehe [Grenzwerte](limits.md#compute-budget)).

### `InvalidOperationException` bei einem Textur-, Shader- oder Physikaufruf

Eine Schutzprüfung hat die Argumente abgelehnt. Die Prüfungen weisen Texturen mit mehr als 16384 Pixeln oder mehr als 1 GiB, nicht initialisierte Texturen, globale Shader-Eigenschaften ohne Präfix `_CCK`, `_AudioTexture` oder `_Udon`, Schwerkraftwerte über 1000 und nicht endliche Werte ab. Halte dich an die Werte unter [Grenzwerte](limits.md#guards).

### `OnWorldPermissionsChanged` wird nie ausgelöst

Ein Spieler ändert eine Berechtigung in der CVR-Oberfläche, aber dein Skript reagiert nicht. Entweder stimmt der Methodenname nicht exakt mit dem Enum überein, oder die Methode ist statisch oder hat Parameter. Private Methoden funktionieren, weil die Suche `BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic` nutzt. Dieses Ereignis erwartet allerdings keine Parameter. Prüfe, ob die Signatur genau `void OnWorldPermissionsChanged()` lautet.

## Unbemerkte Verhaltensänderungen zur Laufzeit nach einem neuen Build

### Ein öffentliches Feld wird nach dem Build zurückgesetzt

Ein Wert, den du im Unity Inspector gesetzt hast, fällt nach einem CCK-Build auf seinen Standardwert zurück. Das Feld ist `public`, hat aber einen nicht unterstützten Typ, oder der Klasse, in der es steht, fehlt `[WasmSerialized]`. Wechsle zu einem unterstützten Typ (siehe [Serialisierung](serialization.md)) oder ergänze bei einer eigenen Klasse `[WasmSerialized]`.

### Ein privates Feld wird bei jedem Laden zurückgesetzt

Ein privater Zähler oder Cache soll beim erneuten Laden des Skripts erhalten bleiben, beginnt aber wieder bei 0. Private Felder werden standardmäßig nicht serialisiert. Ergänze `[WasmSerialized]` am Feld.

### Der Wert eines öffentlichen Felds bleibt unerwartet erhalten

Ein Feld für den Zustand der Benutzeroberfläche oder ein Zähler fürs Debugging setzt sich nicht zurück, weil öffentliche Felder standardmäßig serialisiert werden. Ergänze `[NonWasmSerialized]` am Feld.

## Netzwerk

### `Networking.SendMessage` schlägt ohne Fehlermeldung fehl

Du rufst `Networking.SendMessage(...)` auf, aber bei den anderen Clients kommt nichts an. Das kann mehrere Gründe haben. Die Nutzdaten können größer als 8113 Byte sein oder die Warteschlange kann über 256 KB liegen. In beiden Fällen liefert `Networking.WillMessageBeDropped(size)` den Wert true. Vielleicht ist das Kurzzeitlimit ausgeschöpft. Prüfe das mit `Networking.NetworkCloggedPercentage()` und sende seltener, solange der Wert hoch ist. Möglicherweise gehören alle IDs in `playerIds` zu Spielern, die schon gegangen sind, oder die Liste enthält nur deine eigene ID. Wenn du deinen eigenen Broadcast empfangen willst, brauchst du `loopback: true`.

Teile je nach Ursache die Nutzdaten auf, sende seltener oder aktualisiere die Spielerliste. Unter [Netzwerk](networking.md) findest du alle Regeln dafür, wann Nachrichten verworfen werden.

### Ereignishandler laufen auf dem falschen Client

Logik, die für einen einzigen Client gedacht war, läuft auf allen Clients oder auf keinem. Jeder Client führt dasselbe Skript aus. Dein Code legt fest, welcher Spieler zuständig ist. Verwendest du dafür die Bedingung `Networking.GetInstanceOwner() == LocalPlayer.PlayerObject`, läuft die Logik auf keinem Client. Im aktuellen Spielbuild ist `GetInstanceOwner()` ein Platzhalter, der keinen echten Spieler zurückgibt. Der Vergleich ist deshalb überall falsch.

Bestimme den zuständigen Spieler selbst. Jeder Client wählt aus `Player.GetAllPlayers()` den Spieler mit der niedrigsten Netzwerk-ID. So kommen alle zum selben Ergebnis. Beende den Aufruf frühzeitig, wenn der ausgewählte Spieler nicht `LocalPlayer.PlayerObject` ist. Übernimm beim Empfang nur Zustandsdaten von diesem Spieler. Unter [Netzwerk](networking.md#authority-patterns) findest du die Hilfsfunktion und den Umgang mit Spielern, die beitreten oder gehen. In einem Prop verwendest du die Bedingung `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`. Damit ist der Spieler zuständig, der das Prop gespawnt hat.

## Dateispeicher

### Aufrufe von `FileStorage` werfen Ausnahmen oder bleiben ohne Wirkung

In Props und Avataren sind die Funktionen nur leere Stubs, die keine Ausnahme werfen. In einer Welt melden sie „File Storage API is currently not permitted.“, bis der Spieler `FileStorageApiAllowed` erlaubt.

Verlagere den Zugriff auf den Dateispeicher aus deinem Avatar- oder Prop-Skript in ein Weltskript. Dort legst du fest, welcher Client speichert. Rufe im Weltskript einmal in `Start` die Methode `WorldPermissions.Request(...)` auf und lass Aufrufe von `FileStorage` erst zu, wenn `CurrentPermissions.FileStorageApiAllowed` gesetzt ist.

### Beim ersten Speichern tritt eine `ArgumentNullException` auf

Der Spieler hat den Dateispeicher erlaubt, aber beim Schreiben einer neuen Datei tritt eine `ArgumentNullException` auf. Dasselbe passiert bei `ReadFile`, `GetFileSize` und `DeleteFile`, wenn es keine Datei mit dem angegebenen Namen gibt. Im aktuellen Spielbuild liefert die Suche nach einem noch nicht vorhandenen Dateinamen ein leeres Ergebnis, solange `FileStorageReadRawFiles` nicht ebenfalls erlaubt ist. Fordere `FileStorageReadRawFiles = true` zusammen mit `FileStorageApiAllowed` an und prüfe vor dem Lesen `FileExists`. Im CCK-Testmodus im Editor tritt der Fehler nicht auf, weil CCK 4.0.3-Preview.2-WASM neueren Code für den Dateispeicher mitbringt als der Spielbuild. Unter [Dateispeicher](file-storage.md#differences-in-the-current-game-build) findest du alle Unterschiede.

### Speicherkontingent überschritten

Schreibzugriffe schlagen fehl, sobald sich die Welt ihrem Speicherkontingent nähert. Durch den Schreibzugriff würde die Gesamtgröße des Ordners `LocalStorage` der Welt den Wert von `FileStorageStorageLimit` überschreiten oder die Welt hat bereits 1000 Dateien. Lösche vor dem Schreiben Dateien oder fordere mit einem erneuten Aufruf von `WorldPermissions.Request` und einem höheren Wert für `FileStorageStorageLimit` mehr Speicher an.

## Umleitung von Unity-Ereignissen

### Ein persistenter Aufruf erreicht das Skript nicht

Der Unity-Button löst sein Ereignis aus, aber die Methode läuft in WASM nicht. Meist liegt es an einem dieser Fälle.

| Ursache | Lösung |
| --- | --- |
| Der persistente Aufruf verweist noch auf den Typ `WasmBehaviour`. Prüfe nach dem Build im Inspector, ob als Ziel `WasmRuntimeBehaviour` steht. | Starte den Build über das CCK erneut, damit es die Aufrufe noch einmal umleitet. |
| Die Methode im Skript ist nicht `public`. Die Umleitung setzt öffentliche Methoden voraus. | Mach die Methode öffentlich. |
| Die Methode hat mehrere Parameter. Nur Methoden mit höchstens einem Parameter lassen sich umleiten. | Fasse mehrere Argumente in einem Struct zusammen und übergib es als ein einziges Argument, als Zeichenkette oder als Bytes. |

## Um Hilfe bitten

Wenn du ein Problem meldest, nenne die Versionen von CCK und Unity, die gesetzten Optionen in `CCKWasmProjectDescriptor` und die genaue Fehlerzeile. Bei Build-Fehlern findest du sie in der Unity Console, bei Laufzeitfehlern in `Player.log`. Unter [Compilerfehler und Debugging](errors-and-debugging.md#where-the-log-is) steht, wo die Datei liegt. Ein möglichst kleines Skript, mit dem sich der Fehler reproduzieren lässt, hilft bei der Fehlersuche. Am besten zeigst du es als Diff zu einem der [Beispiele](/wasm/examples/).

## Siehe auch

Unter [Berechtigungen](permissions.md) findest du die Aufteilung zwischen den Linkern und die Zugriffsprüfungen. [Weltberechtigungen](world-permissions.md) beschreibt, wie Skripte Berechtigungen anfragen und Spieler sie erteilen. Unter [Umleitung von Unity-Ereignissen](unity-events-rewiring.md) steht, wie persistente Aufrufe umgeleitet werden.
