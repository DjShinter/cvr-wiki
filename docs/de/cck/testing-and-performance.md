---
title: "Werkzeuge für Tests und Leistungsanalyse"
description: "Werkzeuge zum Testen und Optimieren von Inhalten im Spiel, darunter Shader Performance Viewer, das Non-SPI-Ersatzverfahren, MockHMD, Laufzeit-Gizmos, Logs, lokale Testinhalte, Lookalike-Vorschau, Offline-Props und Startoptionen."
tags: [cck, testing, performance, debugging, shaders]
source: "ABI_RC.Systems.ShaderPerformanceViewer.ShaderPerformanceViewer (Assembly-CSharp.dll)"
sourceHash: "6a4b05ab0bc3"
---

ChilloutVR bietet mehrere Werkzeuge zur Prüfung von Inhalten direkt im Spiel, über die Möglichkeiten des Unity-Editors hinaus. Diese Seite beschreibt die verfügbaren Werkzeuge, ihre Anzeigen, die für die Prüfung von Inhalten relevanten Logs und die Darstellung während eines Tests auf den Clients anderer Spieler.

Die meisten Rendering-Werkzeuge befinden sich im Quick Menu auf der Registerkarte Toolbox in der Kategorie Developer Tools. Dazu zählen Toggle MockHMD, Force Multi-Pass und die Seite Shader Performance Viewer.

## Shader Performance Viewer [#shader-performance-viewer]

Der Shader Performance Viewer stellt den Rechenaufwand der Shader als Heatmap direkt in der Spielansicht dar, sowohl im Desktop-Modus als auch in VR. Die Seite Shader Performance Viewer lässt sich im Quick Menu unter Toolbox in der Kategorie Developer Tools öffnen. Über den großen Schalter oben auf der Seite wird die Anzeige ein- und ausgeschaltet.

Bei jedem Ein- oder Ausschalten wird die aktuelle Welt neu geladen und der Schalter für fünf Sekunden gesperrt. Beim ersten Einschalten innerhalb einer Sitzung bereitet das Spiel sämtliche Shader vor dem Laden der Welt vor, sodass dieser Ladevorgang erheblich länger dauern kann. Die dafür benötigte Zeit steht im Log in einer Zeile, die mit `Shader warmup completed in` beginnt.

Der Viewer bietet vier Ansichten, von denen jeweils nur eine aktiv ist. Die Schaltfläche der aktiven Ansicht ist ausgegraut. Standardmäßig ist Instructions ausgewählt.

| Ansicht | Anzeige pro Pixel | Standardbereich der Heatmap |
| --- | --- | --- |
| Instruction Visualizer | Gesamtzahl der für das Pixel ausgeführten Shader-Anweisungen, summiert über alle Draw Calls, die das Pixel betreffen. | 8192 |
| Texture Fetch Visualizer | Anzahl der Texturabfragen, die Shader für das Pixel durchgeführt haben. | 256 |
| Overdraw Visualizer | Anzahl der Schreibvorgänge auf das Pixel. | 128 |
| Surface Instruction Visualizer | Anzahl der Anweisungen des letzten Draw Calls, der das Pixel beschrieben hat. Angezeigt wird somit der Rechenaufwand für den Shader der sichtbaren Oberfläche allein. | 2048 |

Der Schieberegler Heatmap Range bestimmt den Wert, der dem oberen Ende der Heatmap entspricht. Die Skala verläuft exponentiell nach `2^(16 × slider)` und reicht von 16 in der niedrigsten bis 65536 in der höchsten Einstellung. Der eingestellte Zahlenwert erscheint über dem Schieberegler. Höhere Werte als der Grenzwert werden in Cyan dargestellt. Bei Auswahl einer Ansicht wird der Schieberegler auf den in der Tabelle angegebenen Standardwert zurückgesetzt.

Für die Leistungsanalyse eignet sich folgendes Vorgehen.

1. Den Avatar oder die Welt laden und eine für den Inhalt typische Betrachtungsposition einnehmen.
2. Den Viewer aktivieren und das erneute Laden der Welt abwarten.
3. Zunächst mit Surface Instruction das aufwendigste einzelne Material bestimmen. Anschließend zu Instructions wechseln, um den kumulierten Aufwand übereinanderliegender transparenter Effekte zu untersuchen.
4. Partikel, Haarflächen, Fellschichten und übereinanderliegende transparente Ebenen mit Overdraw prüfen, da es bei diesen häufig zu mehreren Schreibvorgängen pro Pixel kommt.
5. Nach der Prüfung den Viewer deaktivieren. Die Welt wird dabei erneut geladen.

## Inhalte ohne Unterstützung für Single Pass Instanced [#content-without-single-pass-instanced-support]

Für die stereoskopische Darstellung in VR verwendet das Spiel Single Pass Instanced (SPI). Ältere Inhalte aus der Zeit vor der Umstellung können in VR fehlerhaft erscheinen, beispielsweise nur auf einem Auge. Die API kann einen Upload weiterhin als Non-SPI kennzeichnen. Das Spiel gibt allerdings keine Warnung mehr für solche Uploads aus und ersetzt auch deren Shader nicht. Laut den Versionshinweisen zu 2026.6.0 passen die Server von ChilloutVR diese Inhalte inzwischen für die Darstellung mit SPI an (siehe [Inhaltsfilterung](/cck/content-filtering#shaders-without-single-pass-instanced-support)). Die Kennzeichnung stammt aus dem Upload. Eine Prüfung der Shader durch das Spiel findet nicht statt.

| Situation | Verhalten |
| --- | --- |
| Non-SPI-Welt in VR | Das Spiel nutzt das manuelle Multi-Pass-Ersatzverfahren. Beim Wechsel in den VR-Modus in dieser Welt ist keine Bestätigung mehr erforderlich. |
| Desktop | Es wird keine Kompatibilitätsmaßnahme ausgeführt. |

Mit Force Multi-Pass unter Developer Tools lässt sich das manuelle Multi-Pass-Ersatzverfahren in jeder Welt erzwingen, als wäre sie eine Non-SPI-Welt. Die Einstellung wirkt sich nur in VR aus, verdoppelt den Rendering-Aufwand und erfordert beim erstmaligen Aktivieren eine Bestätigung. Damit lässt sich die Darstellung der Inhalte mit und ohne das Ersatzverfahren vergleichen.

## MockHMD [#mockhmd]

MockHMD simuliert im Desktop-Modus stereoskopisches VR-Rendering für das linke und rechte Auge. So lässt sich die korrekte Stereodarstellung von Shadern auch ohne Headset prüfen. Die Option Toggle MockHMD befindet sich in der Kategorie Developer Tools. Das Spiel fordert eine Bestätigung und bei aktivem VR eine weitere, weil der Wechsel den VR-Modus beendet. Durch erneutes Betätigen wird der normale Desktop-Modus wiederhergestellt.

Bei aktivem MockHMD behandelt das Spiel den lokalen Spieler weiterhin als Desktop-Spieler, sodass Steuerung und Menüs wie im Desktop-Modus funktionieren. Die im vorherigen Abschnitt beschriebenen Non-SPI-Kompatibilitätsmaßnahmen greifen in diesem Modus nicht. Dadurch lässt sich genau prüfen, wie die ursprünglichen Shader der Inhalte in Stereo dargestellt werden. Aus demselben Grund können ältere Inhalte anderer Ersteller bei aktivem MockHMD fehlerhaft aussehen.

Über die Startoption `--xrloader=mockhmd` lässt sich das Spiel direkt im MockHMD-Modus starten. Der im CCK in Unity verfügbare Typ `CVRCameraRenderingMode` mit dem Wert `MockHMD` fehlt in der API, gegen die WASM-Skripte kompiliert werden. Der Build eines Skripts, das diesen Typ verwendet, schlägt daher fehl (siehe [CVR Camera](/wasm/api/cvr-camera)).

## Laufzeit-Gizmos [#runtime-gizmos]

Laufzeit-Gizmos visualisieren im laufenden Spiel die Form und den Zustand verschiedener CCK-Komponenten, etwa Triggerbereiche, Pointer-Formen, Greifbereiche für Pickups, Interaktionsreichweiten, Movement Parents, Physics Influencer und Schadensstrahlen. Standardmäßig sind sie deaktiviert. Unter Settings auf der Registerkarte Experimental lassen sie sich im Abschnitt Runtime Gizmos einschalten. Dort verfügt auch jeder Gizmo-Typ über einen eigenen Schalter.

| Einstellung | Standardwert | Wirkung |
| --- | --- | --- |
| Enable Gizmos | aus | Hauptschalter. Bei deaktivierter Einstellung werden keine Gizmos gezeichnet. |
| Render on Top | aus | Zeichnet Gizmos vor der Geometrie, sodass sie nicht verdeckt werden. |
| Show Text | an | Zeigt die Textbeschriftungen einzelner Gizmos, beispielsweise die Tags von Pointern und Triggern. |
| Show Own Gizmos | an | Zeichnet Gizmos für Objekte am lokalen Avatar. Die Einstellung lässt sich deaktivieren, wenn die lokalen Trigger und Pointer den Blick auf andere Objekte erschweren. |

Die Schalter für die einzelnen Typen sind standardmäßig aktiviert.

| Einstellung für den Gizmo-Typ | Geltungsbereich |
| --- | --- |
| Physics Influencer | [Physics Influencer](/cck/components/physics-influencer) |
| Pointer | Alle Pointer, einschließlich der Pointer, die das Spiel den Spielern hinzufügt (siehe [CVR Pointer](/cck/components/cvr-pointer)). |
| Advanced Avatar Trigger | Trigger an Avataren ([CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger)). |
| Spawnable Trigger | Trigger an Props ([CVR Spawnable Trigger](/cck/components/cvr-spawnable-trigger)). |
| Interactable | [CVR Interactable](/cck/components/cvr-interactable) |
| Movement Parent | [CVR Movement Parent](/cck/components/cvr-movement-parent) |
| Pickup Object | [CVR Pickup Object](/cck/components/cvr-pickup-object) |
| Force Applicator | [Force Applicator](/cck/components/force-applicator) |
| Damage Raycaster | [CVR Damage Raycaster](/cck/components/cvr-damage-raycaster) sowie Schadenszahlen an [Object Health](/cck/components/object-health). |
| Leg | [CVR Leg](/cck/components/cvr-leg) |
| Wheels | [CVR Wheel Controller](/cck/components/cvr-wheel-controller) und [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller) |
| LUA Scripts | Lua-Skripte, die eigene Gizmos zeichnen (siehe [DebugAPI](/lua/api/debug-api)). |

Pointer- und Trigger-Gizmos werden nur innerhalb von 15 Metern um die lokale Kamera gezeichnet. Trigger-Gizmos erscheinen bei Triggern an Avataren und Props. Trigger, die zur Welt gehören, werden damit nicht visualisiert.

Die Einstellung Show Own Gizmos wirkt anhand des Layers. Bei deaktivierter Einstellung werden Gizmos auf Layer 8, dem Layer des lokalen Spielers, auf dem sich auch dessen Avatar befindet, nicht gezeichnet.

### Gizmos eines einzelnen Objekts ausblenden [#hiding-one-objects-gizmo]

Um Laufzeit-Gizmos für die Komponenten eines GameObjects auszublenden, lässt sich `[NoGizmo]` an beliebiger Stelle in dessen Namen einfügen. Bei der einmaligen Prüfung während der ersten Aktivierung der Komponente wird zwischen Groß- und Kleinschreibung unterschieden. Eine spätere Umbenennung zur Laufzeit bleibt daher ohne Wirkung. Die Regel gilt für Interactables, Pickups, Movement Parents, Physics Influencer, Force Applicator, Damage Raycaster, Beine, Räder und Lua-Behaviours. Bei Pointer- und Trigger-Gizmos wird der Name nicht geprüft, sodass `[NoGizmo]` diese nicht ausblendet.

## Logs zu fehlenden Inhalten [#logs-that-explain-missing-content]

Zwei weitere Schalter auf der Registerkarte Experimental veranlassen zusätzliche Einträge in `Player.log` (siehe [Spiellogs](/logs/) für den Speicherort). In einer belebten Instanz erzeugen beide zahlreiche Einträge und sollten nach der Prüfung wieder deaktiviert werden.

| Einstellung | Logeinträge |
| --- | --- |
| Content Filter, Enable Verbose Logging | Alle Komponenten, die das Spiel von einem Avatar, Prop oder einer Welt entfernt, und alle deaktivierten Aufrufe von Unity-Ereignissen, jeweils mit Begründung. Außerdem die Dauer der Prüfung für jeden Ladevorgang. [Ermittlung der entfernten Komponenten](/cck/allowed-components#finding-out-what-was-removed) führt die Logzeilen auf. |
| Synced Objects, Enable Verbose Logging | Mit `[sync]` beginnende Zeilen zu synchronisierten Props und Weltobjekten: Besitz und Beanspruchung der Objekte, verpasste Aktualisierungen (`missed 1 relay(s), asking for a resync`) sowie Abweichungen eines synchronisierten Werts vom zugehörigen Animator-Parameter. Letzterer Eintrag endet mit „so something is writing the parameter without going through the spawnable“. |

Weitere Einträge werden grundsätzlich geschrieben. Falls ein Avatar oder dessen Lookalike nicht angezeigt wird, lassen sich die folgenden Logzeilen suchen.

| Logzeile | Bedeutung |
| --- | --- |
| `Blocked download for <asset id> - <reasons>` | Die lokalen Filter haben den Download eines Avatars verhindert. Als Gründe erscheinen Bezeichnungen wie `Visibility`, `Explicit`, `MaxDownloadSize` oder `MaxDecompressedSize`. |
| `Avatar announced for <name>: reason ..., avatar <id>, number <n>` | Der Server hat den Avatar eines Spielers angekündigt. Bei fehlgeschlagener serverseitiger Verarbeitung endet die Zeile mit `, failed job <id>`. |
| `Lookalike for avatar <id> could not be read: <reason>` | Eine heruntergeladene Lookalike-Datei ließ sich nicht lesen. Bei einem fehlgeschlagenen Download erscheint hingegen `Unable to finish download job for lookalike/<id>`. Tritt der Fehler beim ersten Laden auf, zeigt der lokale Client für den betreffenden Spieler die Ersatzfigur an. |
| `Lookalike for avatar <id> could not be created: <reason>` | Die Lookalike-Datei wurde gelesen, aber eine Detailstufe ließ sich nicht einrichten. Hier gilt dieselbe Regel zur Darstellung der Ersatzfigur. |
| `Lookalike <key> cannot be worn: its file could not be loaded` (oder `its rig could not be built`) | Wear Lookalike ist fehlgeschlagen. |

Die Seite [Lookalikes](/avatars/lookalikes#log-lines) beschreibt die Gründe. Unter [Serverseitige Verarbeitung](/cck/content-filtering#server-processing) sind die Logzeilen für Uploads mit fehlgeschlagener Verarbeitung aufgeführt.

## Lokale Test-Builds [#testing-local-builds]

Die Schaltfläche Build & Test im CCK erstellt den Inhalt und übergibt das Bundle über einen Link der Form `chilloutvr://test/...` an das laufende Spiel. Auf diese Weise lassen sich Avatare und Welten ohne Upload testen. Im HUD erscheint „Loading local test avatar“ oder „Loading local test world“. Bei Props funktioniert dies im aktuellen Spiel-Build nicht. Im HUD erscheint zwar „Loading local test prop“, das Prop wird jedoch nicht gespawnt und andere Spieler erhalten keine Daten. Zum Testen muss das Prop deshalb hochgeladen und gespawnt werden. Dies funktioniert auch offline (siehe [Offline-Spawnen von Props](#spawning-props-offline)).

Beim Laden einer lokalen Testwelt wird zunächst die Verbindung zur aktuellen Instanz getrennt. In der lokalen Testinstanz befindet sich ausschließlich der lokale Spieler und die Instanzdetailseite meldet lediglich, dass keine Details verfügbar sind.

### Lokale Testavatare und andere Spieler [#local-test-avatars-and-other-players]

Beim Laden eines lokalen Testavatars in einer Online-Instanz meldet das Spiel dem Server den Wechsel als lokalen Test, ohne das Bundle zu übertragen. Andere Spieler laden den Test-Build nie herunter. Ihre Clients zeigen anstelle des Avatars die Ersatzfigur in den Spielerfarben an (das Lookalike nur, wenn der Server eines sendet). Unter dem Namensschild erscheint der Status Incompatible.

Solange ein lokaler Testavatar getragen wird, überträgt das Spiel keine Advanced Avatar Settings. Andere Spieler erhalten somit keine Parameterwerte. Die Häufigkeit von Avatarwechseln ist begrenzt. Bei zu schnell aufeinanderfolgenden Build- und Testvorgängen zeigt das HUD „Switching avatar too fast“ zusammen mit „Others still see your previous avatar“ an.

Wird ein lokaler Testavatar erneut geladen, liest das Spiel wieder dieselbe lokale Datei, ohne den zuletzt hochgeladenen Avatar abzurufen. Wenn die Datei fehlt, weil beispielsweise das CCK bei der Erstellung eines neuen Test-Bundles das vorherige löscht, findet kein erneutes Laden statt und es erscheint ein entsprechender Logeintrag. Zur Unterscheidung lokaler Test-Bundles verwendet das Spiel Dateiname, Dateigröße und Zeitpunkt der letzten Änderung. Daher wird auch ein neu erstelltes Bundle mit unveränderter Dateigröße als neues Bundle geladen.

### Lookalike-Vorschau [#previewing-your-lookalike]

Die Schaltfläche Wear Lookalike im Bereich Lookalike auf der Detailseite eines hochgeladenen eigenen Avatars legt dessen Lookalike auf dem lokalen Client an (siehe [Lookalikes](/avatars/lookalikes#wearing-your-lookalike)). Für andere Spieler gilt dies als lokaler Test. Sie sehen die Ersatzfigur mit dem Status Incompatible und das Spiel überträgt keine Avatar-Einstellungen. Reload Avatar beendet die Vorschau, indem der zuvor getragene Avatar erneut geladen wird. Auch ein Avatarwechsel beendet die Vorschau.

## Offline-Spawnen von Props [#spawning-props-offline]

Bereits hochgeladene Props lassen sich auch ohne Verbindung zu einer Instanz spawnen, beispielsweise in einer lokalen Testwelt. Das Spiel ruft die Prop-Details über die API ab und spawnt das Prop ausschließlich lokal. Es findet keine Synchronisierung statt. Da der lokale Spieler als der Spieler gilt, der das Prop gespawnt hat, wird auch die diesem Spieler vorbehaltene Logik ausgeführt.

Wird das Prop noch von den Servern von ChilloutVR verarbeitet, erscheint im HUD Prop is being processed. Sobald die Verarbeitung abgeschlossen ist, wird das Prop gespawnt, sofern sich der lokale Spieler weiterhin in derselben Welt befindet. Ist die Verarbeitung fehlgeschlagen oder pausiert, zeigt das HUD Cannot spawn prop zusammen mit dem Grund an (siehe [Serverseitige Verarbeitung](/cck/content-filtering#server-processing)).

Die üblichen Prüfungen gelten auch offline. Props müssen in der Welt und im lokalen Inhaltsfilter zugelassen sein. Die Welt darf die Props für den lokalen Spieler nicht ausblenden und auch offline gespawnte Props zählen zum Prop-Limit pro Spieler.

Offline-Props und Instanz-Props werden getrennt verwaltet. Beim Verbinden mit einer Instanz werden sämtliche offline gespawnten Props zerstört. Beim Trennen der Verbindung werden die in der Instanz gespawnten Props zerstört.

## Startoptionen für Tests [#launch-options-for-testing]

Startoptionen werden in Steam in den Eigenschaften des Spiels eingetragen. Die Seite [ChilloutVR unter Linux](/linux) führt die Video- und VR-Optionen auf.

| Startoption | Wirkung |
| --- | --- |
| `--xrloader=mockhmd` | Startet das Spiel im MockHMD-Modus. |
| `--safe-mode` | Lädt anstelle des eigenen Avatars und der eigenen Heimatwelt den Standardavatar und die Standard-Heimatwelt. Außerdem wird die Einstellung für den OSC-Server deaktiviert. Dies ist hilfreich, wenn der eigene Avatar oder die Heimatwelt einen Absturz des Spiels verursacht. Werden beim Betreten der Welt nach der Anmeldung Left Ctrl, Left Shift und S gedrückt gehalten, werden auch ohne die Startoption der Standardavatar und die Standard-Heimatwelt geladen. |
| `--profile=<name>` | Speichert die Anmeldung in einer separaten Datei für den angegebenen Profilnamen. So kann neben dem Hauptkonto auch ein Testkonto angemeldet bleiben. In Dateinamen unzulässige Zeichen werden entfernt. |
| `--videoplayer-debug` | Aktiviert die ausführliche Protokollierung im VLC-Video-Backend, etwa zur Fehlersuche bei einem Videoplayer in einer Welt. |
