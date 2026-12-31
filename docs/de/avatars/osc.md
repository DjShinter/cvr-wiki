---
title: "OSC und OSCQuery"
description: "Alle OSC-Adressen zum Empfangen und Senden in ChilloutVR: Avatar-Parameter, Avatarwechsel, Eingaben, ChatBox und Face-Tracking sowie Ports und OSCQuery."
tags: [avatars, osc, oscquery, input, chatbox]
source: "ABI_RC.Systems.OSC.OSCServer (Assembly-CSharp.dll)"
sourceHash: "6c745cd2124d"
---

Über den OSC-Server von ChilloutVR können Anwendungen auf dem PC Parameter des lokalen Avatars steuern, den Avatar wechseln, den Spieler bewegen und Text in die ChatBox eingeben. Das Spiel meldet den Anwendungen die Parameterwerte des Avatars zurück. Die Schnittstelle dient zur Erstellung von Avataren für OSC-Anwendungen wie Face-Tracking, Herzfrequenzmessung, Musikvisualisierung oder Controller-Anwendungen sowie zur Entwicklung solcher Anwendungen. [Face-Tracking per OSC](/avatars/osc-face-tracking/) beschreibt die Parameternamen und den Face-Tracking-Blob im Detail.

## Aktivierung von OSC [#turning-osc-on]

Der Schalter Settings > Implementation > OSC > Enable OSC (Einstellung `ImplementationOSCServerEnabled`) ist standardmäßig aktiviert. Beim Umschalten startet oder stoppt der Server sofort, ohne Neustart des Spiels. Beim Spielstart mit `--safe-mode` wird die Einstellung deaktiviert und in diesem Zustand gespeichert. Nach einer Sitzung im abgesicherten Modus muss die Einstellung daher erneut aktiviert werden. Im Log erscheint in diesem Fall `OSC has been disabled in the settings, this happens when starting the game in safe mode.`

Im selben Abschnitt befindet sich Enable Verbose Logging (`ImplementationOSCVerboseLoggingEnabled`, standardmäßig aus). Bei aktivierter Option protokolliert das Spiel alle empfangenen und gesendeten Nachrichten, alle von keinem Teil des Servers angenommenen Nachrichten sowie die Gründe für abgelehnte Werte. Bleibt eine Anwendung ohne Wirkung, sollte zuerst diese Option aktiviert werden. Unter [Funktionsprüfung](#testing-your-setup) sind die relevanten Logzeilen aufgeführt.

## Ports, Zieladresse und Startargumente [#ports-host-and-launch-arguments]

Das Spiel empfängt UDP auf allen Netzwerkschnittstellen und sendet über denselben Socket. Antworten kommen daher vom Empfangsport.

| Einstellung | Standardwert | Startargument | Zulässige Werte |
| --- | --- | --- | --- |
| Empfangsport des Spiels | `9000` | `--osc-listener-port=<port>` | `1` bis `65535` |
| Zieladresse für ausgehende Nachrichten | `127.0.0.1` | `--osc-sender-ip=<ip or host>` | IP-Adresse oder Hostname, der beim Start einmal aufgelöst wird. Es gilt die erste ermittelte Adresse. |
| Sendeport | `9001` | `--osc-sender-port=<port>` | `1` bis `65535` |
| Präfix des OSCQuery-Dienstnamens | `ChilloutVR-GameClient` | `--osc-query-prefix=<name>` | Beliebiger nicht leerer Text |

Ungültige Werte und Werte außerhalb des zulässigen Bereichs werden protokolliert und ignoriert, sodass der Standardwert erhalten bleibt. Belegt eine andere Anwendung Port 9000, startet der Server nicht. Das Log weist dann darauf hin, über `--osc-listener-port=` einen anderen Port zu wählen. Startargumente werden in Steam unter Eigenschaften > Allgemein > Startoptionen des Spiels eingetragen, beispielsweise `--osc-listener-port=9010 --osc-sender-port=9011`.

## OSCQuery [#oscquery]

Beim Serverstart startet das Spiel auch einen OSCQuery-Dienst. Der Dienstname besteht aus dem Präfix, einem Bindestrich und sechs zufälligen Hexadezimalziffern, beispielsweise `ChilloutVR-GameClient-3FA91C`. Er ändert sich bei jedem Serverstart. `--osc-query-prefix=` ersetzt nur das Präfix. Der zufällige Suffix wird immer angehängt. Ein anderes Präfix kann bei OSC-Anwendungen helfen, die nach einem bestimmten Dienstnamen suchen und ChilloutVR nicht erkennen.

Das Spiel kündigt über mDNS zwei Dienste an, `_oscjson._tcp` für den HTTP-Server und `_osc._udp` für den OSC-Empfangsport. Beide werden unter `127.0.0.1` angekündigt, sodass die Dienstsuche für Anwendungen auf demselben PC vorgesehen ist. Für HTTP wählt das Spiel beim Start einen freien TCP-Port und protokolliert ihn in der Zeile, die mit `Starting OSCQuery Server on` beginnt.

| HTTP-Anfrage | Rückgabe |
| --- | --- |
| `GET /?HOST_INFO` | `NAME`, `OSC_IP` (`127.0.0.1`), `OSC_PORT` (Empfangsport), `OSC_TRANSPORT` (`UDP`) und die unterstützten Erweiterungen (`ACCESS`, `RANGE`, `TYPE`, `VALUE`) |
| `GET /` | Vollständiger Adressbaum mit den Knoten `avatar`, `input` und `chatbox` |
| `GET /avatar` und beliebige untergeordnete Knoten | Der jeweilige Knoten, beispielsweise `/avatar/parameters/<name>` oder `/avatar/eyeheight` |
| `GET /input` und `/input/<name>` | Der Eingabeknoten oder eine einzelne Eingabe |

Jeder Knoten enthält `FULL_PATH`, `ACCESS` (`0` kein Zugriff, `1` nur Lesen, `2` nur Schreiben, `3` Lesen und Schreiben), `TYPE` (`f`, `i`, `T` oder `s`) und `VALUE`, teilweise auch `DESCRIPTION` und `RANGE`. Der Avatar-Knoten wird beim Laden jedes Avatars neu aufgebaut. `VALUE` enthält die aktuellen Parameterwerte. Bei Parametern, für die das Spiel keine Schreibzugriffe zulässt, steht `ACCESS` auf `1`. Unter `/avatar/profile/change` sind in `RANGE` die Profilnamen des aktuellen Avatars aufgeführt.

Das Spiel sucht auch nach anderen Anwendungen, die `_oscjson._tcp` ankündigen. Für jede liest es `?HOST_INFO` und den vollständigen Adressbaum. Anschließend sendet es jede ausgehende Nachricht zusätzlich zur regulären Zieladresse an `OSC_IP` und `OSC_PORT` der Anwendung. Nachrichten unter `/avatar` erreichen nur Anwendungen, deren Adressbaum einen Knoten `avatar` enthält. Sobald die Anwendung nicht mehr über mDNS angekündigt wird, beendet das Spiel die Übertragung an sie.

Dienste mit Namen, die mit `ChilloutVR-GameClient` beginnen, werden unabhängig von der Groß- und Kleinschreibung übersprungen. Sie gehören zu anderen ChilloutVR-Clients, beispielsweise einem zweiten Client auf demselben PC. Das Spiel sendet ihnen keine Nachrichten und protokolliert `Ignoring the service <name> because it's another ChilloutVR client`. Ein mit einem anderen `--osc-query-prefix=` gestarteter Client erfüllt diese Bedingung nicht und wird wie jede andere Anwendung behandelt.

## Werttypen [#value-types]

| OSC-Typ | Tag | Verwendung im Spiel |
| --- | --- | --- |
| 32-Bit-Float | `f` | Float-Parameter, Achsen, Augenhöhe |
| 32-Bit-Int | `i` | Int-Parameter, Emote- und Toggle-Werte |
| Boolean | `T` oder `F` | Bool-Parameter, Tasten, ChatBox-Flags |
| String | `s` | Avatar-ID, Profilname, ChatBox-Text, Avatarname |
| Blob | `b` | Face-Tracking-Blob |
| Kein Argument | | `/avatar/parameters/<name>` ohne Argument schreibt `1` |

Bundles werden angenommen und in einzelne Nachrichten zerlegt. Bei Adresspräfixen wie `/avatar/parameters/` und `/input/` spielt die Groß- und Kleinschreibung keine Rolle. Das Spiel wendet empfangene Nachrichten einmal pro Frame an, jeweils getrennt nach Nachrichtenart. Nachrichten derselben Art, beispielsweise Schreibzugriffe auf Float-Parameter, werden in der Empfangsreihenfolge verarbeitet. Jede Art wird jedoch als eigener Block verarbeitet. Bei einem Int- und einem Float-Schreibzugriff im selben Frame ist die Reihenfolge daher nicht garantiert. Gehen innerhalb eines Frames mehr als 8192 Parameternachrichten desselben Typs oder mehr als 1024 Nachrichten einer Eingabeart ein, werden die überschüssigen Nachrichten verworfen. Nur die ersten 128 Float-Werte eines Frames werden zusätzlich an das Face-Tracking weitergegeben.

## Avatar-Adressen [#avatar-addresses]

Diese Adressen betreffen ausschließlich den lokalen Avatar.

### Empfangene Nachrichten [#received]

| Adresse | Argumente | Wirkung |
| --- | --- | --- |
| `/avatar/parameters/<name>` | Ein `f`, `i` oder `T`/`F` oder kein Argument | Setzt den Parameter `<name>` wie unten beschrieben. |
| `/avatar/change` | `s` Avatar-ID (GUID) | Wechselt zum angegebenen Avatar und protokolliert `Received OSC command to change avatar to <id>. Changing...`. Innerhalb von drei Sekunden nach dem letzten OSC-Avatarwechsel wird die Nachricht ignoriert (das Log meldet die noch laufende Wartezeit). Texte, die keine GUID sind, werden ebenfalls ignoriert. |
| `/avatar/profile/change` | `s` Profilname | Lädt das angegebene Profil der Advanced Avatar Settings. `default` lädt die Standardwerte. Unbekannte Namen werden ignoriert. Das Log listet die Profilnamen des aktuellen Avatars auf. |
| `/avatar/eyeheight` | `f` in Metern | Setzt die Augenhöhe, siehe [Skalierung](#scaling). |

### Gesendete Nachrichten [#sent]

| Adresse | Typ | Zeitpunkt |
| --- | --- | --- |
| `/avatar/parameters/<name>` | `f`, `i` oder `T`/`F` entsprechend dem Parameter | Sobald der Parameter einen neuen Wert erhält, siehe unten. |
| `/avatar/change` | `s` | Nach Abschluss des Ladevorgangs eines Avatars und beim Wechsel des aktiven Tracking-Moduls für Augen oder Mund. |
| `/avatar/avatarfullfacetracking` | `T`/`F` | Unmittelbar nach jeder Nachricht an `/avatar/change`. |
| `/avatar/profile/change` | `s` | Beim Laden des Avatars und bei jedem Profilwechsel. `default`, wenn kein Profil aktiv ist. |
| `/avatar/eyeheight` | `f` | Beim Laden des Avatars und bei Änderung der Augenhöhe. |
| `/avatar/eyeheightmin`, `/avatar/eyeheightmax` | `f` | Beim Laden des Avatars und beim Verlassen einer Welt. Die Werte lauten immer `0.2` und `5`, entsprechend dem Bereich des Reglers im Spiel, da Welten im aktuellen Spiel-Build keinen eigenen Bereich festlegen können. |
| `/avatar/eyeheightscalingallowed` | `T`/`F` | Zu denselben Zeitpunkten wie in der vorherigen Zeile. Im aktuellen Spiel-Build immer `true`. |

### Nur über OSCQuery [#oscquery-only]

`/avatar/name` enthält den Namen des aktuellen Avatars als schreibgeschützte Zeichenkette. Das Spiel sendet diesen Wert nie als Nachricht. Er lässt sich über OSCQuery abfragen und wird beim Neuaufbau des Avatar-Knotens aktualisiert. Auch `/avatar/avatarfullfacetracking` lässt sich dort lesen.

### Parameter [#parameters]

Der Text hinter `/avatar/parameters/` entspricht genau dem Namen des Animator-Parameters, einschließlich Schrägstrichen und Groß- und Kleinschreibung. Beispielsweise spricht `/avatar/parameters/v2/JawOpen` einen Parameter namens `v2/JawOpen` an. Das Spiel sucht den Namen im Animator des lokalen Avatars. Ist der Parameter dort nicht deklariert, wird die Nachricht selbst bei ausführlicher Protokollierung ohne Fehlermeldung verworfen. Float-Werte werden in diesem Fall dennoch an die Face-Tracking-Module weitergegeben. Dadurch funktioniert Face-Tracking per OSC auch bei Avataren, die nicht jeden Gesichtsausdruck deklarieren (siehe [Face-Tracking per OSC](/avatars/osc-face-tracking/)). Nachrichten mit mehreren Argumenten oder einem Argument vom Typ String werden abgelehnt.

Der Wert wird in den deklarierten Typ des Parameters umgewandelt.

| Parametertyp | Von OSC geschriebener Wert |
| --- | --- |
| Float | Unveränderte Zahl. `T` entspricht `1`, `F` entspricht `0`. |
| Int | Auf die nächste Ganzzahl gerundete Zahl |
| Bool | `true` bei einem Wert von mindestens `0.5` |
| Trigger | Löst bei einem Wert von mindestens `0.5` aus, andernfalls wird er zurückgesetzt. |

OSC setzt Parameter auf demselben Weg wie das Menü der Advanced Avatar Settings. Dadurch werden auch die Menüs aktualisiert (siehe [Schreibzugriffe auf Avatar-Parameter](/avatars/parameter-setters/)). Ob andere Spieler die Änderung erhalten, hängt vom jeweiligen Parameter ab:

| Parameter | OSC-Schreibzugriff | Für andere Spieler sichtbar |
| --- | --- | --- |
| Regulärer Name an einem Avatar mit aktivierten Advanced Avatar Settings, innerhalb des Synchronisierungsbudgets | übernommen | ja |
| Name beginnt mit `#` | übernommen | nein, nur lokal |
| Trigger | übernommen | nein, Trigger werden nie synchronisiert |
| Außerhalb des Synchronisierungsbudgets oder Advanced Avatar Settings am Avatar deaktiviert | übernommen | nein |
| Einer der Kernparameter (`GestureLeft`, `Grounded` und weitere) oder ein über eine Animationskurve gesteuerter Parameter | ignoriert | |

Die Tabelle folgt den Regeln unter [Animator-Parameter](/avatars/animator-parameters/) und [AAS-Synchronisierung und Profile](/avatars/aas-bookkeeping/). Über OSC gesetzte Werte werden nie automatisch in einem Profil gespeichert. Beim Speichern eines Profils werden die aktuellen Werte der Menüeinträge übernommen.

Das Spiel meldet jeden deklarierten Parameter, dessen Wert sich durch den spieleigenen Schreibzugriff tatsächlich ändert. Dazu zählen Kernparameter wie `GestureLeft` oder `MovementY`, Änderungen im Menü, Animator-Driver, Parameter-Streams, Trigger, Lua und die Rückmeldung eigener OSC-Schreibzugriffe. Schreibzugriffe, die den letzten Wert lediglich wiederholen, sowie direkte Schreibzugriffe auf den `Animator` von Unity werden nicht gemeldet. Ein Parameter wird nur gesendet, wenn sein Wert vom zuletzt gesendeten Wert abweicht. Beim Avatarwechsel wird dieser Speicher geleert, sodass der neu geladene Avatar jeden Wert beim nächsten Schreibzugriff erneut meldet.

## Skalierung [#scaling]

`/avatar/eyeheight` fordert eine Augenhöhe in Metern an. Bei einer nicht endlichen Zahl wird die Anfrage ignoriert, ansonsten wird der Wert auf `0.01` bis `10000` Meter begrenzt. Der Wertebereich ist größer als der Bereich von `0.2` bis `5` Metern des Reglers im Spiel, den auch `/avatar/eyeheightmin` und `/avatar/eyeheightmax` melden. Im aktuellen Spiel-Build können Welten keinen der beiden Wertebereiche einschränken (siehe [Wertebereich](/avatars/scaling-and-culling/#range)). Unter [Skalierung und Culling](/avatars/scaling-and-culling/) ist beschrieben, wie die Augenhöhe die Skalierung des Avatars bestimmt.

## Face-Tracking [#face-tracking]

`/tracking/face/v1` nimmt genau ein Blob-Argument mit 102 Bytes entgegen, je ein Byte pro Gesichtsausdruck aus Unified Expressions. Andere Nachrichten werden ignoriert. Pro Frame wird nur der neueste Blob verwendet. Die OSC-Tracking-Module für Augen und Mund lesen den Blob. Float-Werte für das Face-Tracking können auch über `/avatar/parameters/` eingehen.

Das Spiel sendet `/avatar/avatarfullfacetracking` als `true`, wenn der aktuelle Avatar eine Komponente [CVR Face Tracking](/cck/components/cvr-face-tracking) besitzt, kein synchronisierter Parametername mit `v2/` beginnt oder `/v2/` enthält und mindestens eines der OSC-Tracking-Module für Augen oder Mund läuft. Eine sendende Anwendung kann anhand dieses Flags zwischen dem Blob und einzelnen Parametern wählen. Die Byte-Reihenfolge des Blobs, die Parameternamen und die zusätzlichen `v2/`-Einträge in OSCQuery sind unter [Face-Tracking per OSC](/avatars/osc-face-tracking/) aufgeführt.

## Eingabeadressen [#input-addresses]

`/input/<name>` steuert eine Eingabequelle, die parallel zu Tastatur und Controllern arbeitet. Bei den Namen spielt die Groß- und Kleinschreibung keine Rolle. Jeder Wert bleibt bis zum Empfang eines neuen Werts erhalten. Eine Taste bleibt daher gedrückt, bis `F` oder `0` gesendet wird.

### Achsen [#axes]

Eine Achse nimmt einen Float, einen Int oder eine numerische Zeichenkette an. Der Wert wird auf `-1` bis `1` begrenzt.

| Name | Wirkung |
| --- | --- |
| `Horizontal` | Bewegung nach links (negativ) und rechts (positiv). |
| `Vertical` | Bewegung rückwärts (negativ) und vorwärts (positiv). Steuert auch Gas und Bremse. |
| `LookHorizontal` | Drehung nach links und rechts, nur im Desktop-Modus. |
| `LookVertical` | Blick nach unten und oben, nur im Desktop-Modus. Wird entsprechend der Mausempfindlichkeit skaliert. |
| `MoveHoldFB` | Scrollwert zum Wegschieben und Heranziehen gehaltener Objekte. |
| `GripLeftValue`, `GripRightValue` | Analoger Grip, zusätzlich auf `0` bis `1` begrenzt. |

### Tasten [#buttons]

Eine Taste akzeptiert `T`/`F`, einen Int `0` oder `1`, einen Float `0` oder `1` sowie die Zeichenketten `0`, `1`, `true` oder `false`. Andere Werte werden abgelehnt. Die meisten Tasten wirken beim Drücken, also beim Wechsel von aus zu an.

| Name | Wirkung |
| --- | --- |
| `MoveForward`, `MoveBackward`, `MoveLeft`, `MoveRight` | Bewegung beim Halten, zusätzlich zu den Achsenwerten. |
| `LookLeft`, `LookRight`, `ComfortLeft`, `ComfortRight` | Drehung beim Halten, nur im Desktop-Modus. |
| `Jump` | Springen beim Halten, im Flugmodus auch Aufsteigen. |
| `Run` | Sprinten beim Halten. |
| `Crouch`, `Prone` | Schaltet beim Drücken die Hock- bzw. Liegehaltung um. Im Flugmodus sinkt der Spieler zudem bei gehaltenem `Crouch`. |
| `UseLeft`, `UseRight` | Interaktion über den Trigger der jeweiligen Hand. |
| `GrabLeft`, `GrabRight` | Greifen mit der jeweiligen Hand. `GrabLeft` funktioniert nur in VR. |
| `DropLeft`, `DropRight` | Erzwingt das Loslassen des gehaltenen Pickups. Im Desktop-Modus lassen beide dasselbe gehaltene Objekt los. |
| `QuickMenuToggleLeft` | Öffnet oder schließt das Quick Menu. |
| `QuickMenuToggleRight` | Öffnet oder schließt das Main Menu. |
| `Voice` | Entspricht der Sprechtaste. Sowohl das Drücken als auch der gehaltene Zustand werden weitergegeben, sodass Push-to-Talk und Umschalten funktionieren. |
| `IndependentHeadTurn` | Unabhängige Kopfdrehung beim Halten. Zweimaliges schnelles Drücken schaltet sie um. |
| `Zoom` | Zoom beim Halten. |
| `Reload` | Lädt Menüs und HUD neu. |
| `ToggleNameplates`, `ToggleHUD` | Schaltet Namensschilder bzw. HUD ein oder aus. |
| `SwitchMode` | Wird angenommen, bleibt im aktuellen Spiel-Build aber ohne Wirkung. |
| `ToggleFlightMode` | Schaltet den Flugmodus ein oder aus. |
| `Respawn` | Löst einen Respawn aus. |
| `ToggleCamera` | Schaltet die tragbare Kamera ein oder aus. |
| `ToggleSeated` | Schaltet den Sitzmodus ein oder aus. |
| `PanicButton` | Blendet die Avatare aller anderen Spieler aus und entfernt alle Props. Zur Wiederherstellung kann ein erneuter Instanzbeitritt erforderlich sein. |
| `QuitGame` | Beendet das Spiel. |

### Werte [#values]

Ein Wert wird als Float, Int oder numerische Zeichenkette angenommen und nur angewendet, wenn er vom zuvor gesendeten Wert abweicht.

| Name | OSCQuery-Typ | Wirkung |
| --- | --- | --- |
| `Emote` | `i` | Spielt das Emote mit der angegebenen Nummer ab. Der Anfangswert ist `-1`, sodass auch die erste `0` als Änderung zählt. |
| `Toggle` | `i` | Setzt den Toggle-Zustand. |
| `GestureLeft`, `GestureRight` | `f` | Setzt den Gestenwert der jeweiligen Hand auf der unter [Handgesten](/avatars/hand-gestures/) beschriebenen Skala. |

Alle 44 Eingabenamen erscheinen in OSCQuery unter `/input` als Knoten mit reinem Schreibzugriff.

## ChatBox [#chatbox]

Die ChatBox verfügt über zwei Adressen. Beide setzen eine aktive ChatBox und die aktivierte Einstellung Settings > Audio & Comms > ChatBox > Enable OSC Msgs (`ChatBoxOSCMessagesEnabled`, standardmäßig an) voraus. Spieler, die diese Einstellung deaktivieren, sehen auch keine OSC-Nachrichten anderer Spieler, sofern keine Ausnahme für den jeweiligen Spieler festgelegt ist.

| Adresse | Argumente | Wirkung |
| --- | --- | --- |
| `/chatbox/input` | `s` Nachricht, `T`/`F` zum sofortigen Senden, danach optional `T`/`F` für akustische Benachrichtigung (standardmäßig aus), `T`/`F` für Anzeige in der ChatBox-Blase (standardmäßig an), `T`/`F` für Anzeige im Verlaufsfenster (standardmäßig aus) | Ohne sofortiges Senden öffnet sich die Tastatur mit dem vorausgefüllten Text. Andernfalls wird die Nachricht sofort gesendet. |
| `/chatbox/typing` | `T`/`F` für den Eingabestatus, danach optional `T`/`F` für akustische Benachrichtigung (standardmäßig aus) | Blendet die Eingabeanzeige über dem lokalen Spieler ein oder aus. |

Für die Flags sind echte Bool-Werte erforderlich. Ints werden abgelehnt. Bei ChatBox-Nachrichten mit falscher Anzahl oder falschem Typ der Argumente wird auch bei deaktivierter ausführlicher Protokollierung eine Warnung ausgegeben, die mit `Attempted to send a ChatBox Msg`, `Attempted to set the ChatBox isTyping` oder `Attempted to set ChatBox typing notify value` beginnt und das fehlerhafte Argument nennt. Für diese Nachrichten gelten die üblichen ChatBox-Grenzen. Erlaubt sind höchstens 256 Zeichen, nach der Kodierung höchstens 1300 Bytes (ein Nicht-ASCII-Zeichen beansprucht bis zu 4 Bytes) sowie maximal vier Nachrichten innerhalb beliebiger zehn Sekunden. Weitere Nachrichten werden ohne Meldung verworfen. Außer Zeilenumbrüchen und Tabulatoren werden alle Steuerzeichen entfernt. Andere Spieler sehen OSC-Nachrichten in einer blaugrünen Blase.

## Beispiel einer minimalen Anwendung [#a-minimal-tool]

Dieses Python-Beispiel verwendet das Paket `python-osc`. Es setzt einen Float- und einen Bool-Parameter am lokalen Avatar und sendet eine ChatBox-Nachricht. `HairColor-r` und `HatOn` stehen für Parameter, die am Avatar deklariert sind.

```python
from pythonosc.udp_client import SimpleUDPClient

client = SimpleUDPClient("127.0.0.1", 9000)
client.send_message("/avatar/parameters/HairColor-r", 0.5)
client.send_message("/avatar/parameters/HatOn", True)
client.send_message("/chatbox/input", ["Hello from my tool", True])
```

Für den Empfang der Rückmeldungen des Spiels wird am Sendeport auf Nachrichten gewartet:

```python
from pythonosc.dispatcher import Dispatcher
from pythonosc.osc_server import BlockingOSCUDPServer

dispatcher = Dispatcher()
dispatcher.map("/avatar/parameters/*", lambda address, *args: print(address, args))
BlockingOSCUDPServer(("127.0.0.1", 9001), dispatcher).serve_forever()
```

## Funktionsprüfung [#testing-your-setup]

Im Spiellog (Speicherort siehe [Spiellogs](/logs/)) kann nach folgenden Zeilen gesucht werden.

| Logzeile | Bedeutung |
| --- | --- |
| `Stating OSC Server. Listener Port: 9000, Sender IP: 127.0.0.1, Sender Port: 9001, OSCQuery Service Name: ...` (sic) | Der Server startet mit diesen Ports und diesem Dienstnamen. |
| `OSC Server started successfully` | Der Server ist empfangsbereit. |
| `The port 9000 is already in use, we can't start the OSC Server Listener` | Eine andere Anwendung belegt den Port. Diese Anwendung schließen oder `--osc-listener-port=` verwenden. |
| `Found OSC Client for the service <name> :) HttpServer: ..., OSCServer: ...` | OSCQuery hat eine Anwendung erkannt, die nun die ausgehenden Nachrichten empfängt. |
| `Ignoring the service <name> because it's another ChilloutVR client` | OSCQuery hat einen anderen ChilloutVR-Client erkannt. Das Spiel sendet keine Nachrichten an ihn. |
| `[Receiving] Found handler and Queued action for <address> with the arguments: ...` | Nur bei ausführlicher Protokollierung. Die Nachricht wurde angenommen. |
| `[Receiving] Failed to find a valid handler for <address> ...` | Nur bei ausführlicher Protokollierung. Falsche Adresse oder falsche Anzahl bzw. falscher Typ der Argumente. |
| `[Sending] Sending OSC message to <address> with the arguments: ...` | Nur bei ausführlicher Protokollierung. Das Spiel hat einen Wert gemeldet. |

Auch bei einem angenommenen Schreibzugriff auf einen am Avatar nicht deklarierten Parameter erscheint die Zeile `[Receiving] Found handler`. Danach erfolgt keine weitere Aktion. Folgt bei einem angenommenen Schreibzugriff auf einen deklarierten Parameter keine Zeile `[Sending]` für denselben Parameter, ist dieser schreibgeschützt (Kernparameter oder durch eine Animationskurve gesteuert) oder der Wert hat sich nicht geändert. Was andere Spieler sehen, lässt sich durch Beobachtung des Avatars von einem zweiten Client aus prüfen. Ein zweiter Client auf demselben PC benötigt ein eigenes `--osc-listener-port=`, da der erste Client bereits Port 9000 belegt. Mit dem Standardpräfix für den Dienstnamen empfängt der zweite Client die OSC-Nachrichten des ersten Clients nicht über OSCQuery.
