---
title: "OSC und OSCQuery"
description: "Alle OSC-Adressen, über die ChilloutVR im aktuellen Spiel-Build Avatar-Parameter, Avatar- und Profilwechsel, Augenhöhe, Eingaben, ChatBox und Face-Tracking empfängt oder sendet, sowie Ports, Startargumente und OSCQuery."
tags: [avatars, osc, oscquery, input, chatbox]
source: "ABI_RC.Systems.OSC.OSCServer (Assembly-CSharp.dll)"
sourceHash: "423a10ba56c0"
---

Über den OSC-Server von ChilloutVR können Anwendungen auf dem PC Avatar-Parameter steuern, den Avatar wechseln, Bewegungseingaben senden und Text in die ChatBox eingeben. Das Spiel meldet den Anwendungen die Parameterwerte des Avatars zurück. Die Schnittstelle dient zur Einrichtung eines Avatars für OSC-Anwendungen, etwa für Face-Tracking, Herzfrequenz, Musikvisualisierung oder Controller, sowie zur Entwicklung solcher Anwendungen. [Face-Tracking per OSC](/avatars/osc-face-tracking/) beschreibt die Parameternamen und den Face-Tracking-Blob im Detail.

## Aktivierung von OSC [#turning-osc-on]

OSC ist unter **Settings > Implementation > OSC > Enable OSC** standardmäßig aktiviert (Einstellung `ImplementationOSCServerEnabled`). Der Schalter startet oder stoppt den Server sofort, ohne Neustart. Beim Spielstart mit `--safe-mode` wird die Einstellung deaktiviert und in diesem Zustand gespeichert. Nach einer Sitzung im abgesicherten Modus muss sie erneut aktiviert werden.

Im selben Abschnitt steht **Enable Verbose Logging** (`ImplementationOSCVerboseLoggingEnabled`, standardmäßig aus). Bei aktiver Option protokolliert das Spiel alle empfangenen und gesendeten Nachrichten, alle Nachrichten, die kein Modul angenommen hat, und die Gründe für abgelehnte Werte. Bleibt eine Anwendung ohne Wirkung, sollte zuerst diese Option aktiviert werden.

## Ports, Zieladresse und Startargumente [#ports-host-and-launch-arguments]

Das Spiel empfängt UDP auf allen Netzwerkschnittstellen und sendet über denselben Socket. Antworten kommen daher vom Empfangsport.

| Einstellung | Standardwert | Startargument | Zulässige Werte |
| --- | --- | --- | --- |
| Empfangsport des Spiels | `9000` | `--osc-listener-port=<port>` | `1` bis `65535` |
| Zieladresse für ausgehende Nachrichten | `127.0.0.1` | `--osc-sender-ip=<ip or host>` | IP-Adresse oder Hostname, der beim Start einmal aufgelöst wird. Es gilt die erste ermittelte Adresse. |
| Sendeport | `9001` | `--osc-sender-port=<port>` | `1` bis `65535` |
| Präfix für den OSCQuery-Dienstnamen | `ChilloutVR-GameClient` | `--osc-query-prefix=<name>` | Beliebiger nicht leerer Text |

Ungültige Werte und Werte außerhalb des zulässigen Bereichs werden protokolliert und ignoriert. Der Standardwert bleibt bestehen. Ist Port 9000 bereits belegt, startet der Server nicht. Das Protokoll weist dann darauf hin, über `--osc-listener-port=` einen anderen Port zu wählen. Startargumente werden in Steam unter **Properties > General > Launch Options** des Spiels eingetragen, etwa `--osc-listener-port=9010 --osc-sender-port=9011`.

## OSCQuery [#oscquery]

Beim Serverstart startet das Spiel auch einen OSCQuery-Dienst (`ABI_RC.Systems.OSC.OSCQuery.OscQueryServer` in `OSCQuery.dll`). Sein Name besteht aus dem Präfix, einem Bindestrich und sechs zufälligen Hexadezimalziffern, etwa `ChilloutVR-GameClient-3FA91C`. Er ändert sich bei jedem Serverstart. `--osc-query-prefix=` ersetzt nur das Präfix. Der zufällige Suffix wird immer angehängt. Ein anderes Präfix kann bei OSC-Anwendungen helfen, die nach einem bestimmten Dienstnamen suchen und ChilloutVR nicht erkennen.

Das Spiel kündigt über mDNS zwei Dienste an, `_oscjson._tcp` für den HTTP-Server und `_osc._udp` für den OSC-Empfangsport. Beide werden unter `127.0.0.1` angekündigt, sodass die Erkennung für Anwendungen auf demselben PC vorgesehen ist. Das Spiel wählt beim Start einen freien TCP-Port für HTTP und protokolliert ihn in der Zeile, die mit `Starting OSCQuery Server on` beginnt.

| HTTP-Anfrage | Antwort |
| --- | --- |
| `GET /?HOST_INFO` | `NAME`, `OSC_IP` (`127.0.0.1`), `OSC_PORT` (Empfangsport), `OSC_TRANSPORT` (`UDP`) und unterstützte Erweiterungen (`ACCESS`, `RANGE`, `TYPE`, `VALUE`) |
| `GET /` | Vollständiger Adressbaum mit den Knoten `avatar`, `input` und `chatbox` |
| `GET /avatar` und beliebige untergeordnete Knoten | Der jeweilige Knoten, etwa `/avatar/parameters/<name>` oder `/avatar/eyeheight` |
| `GET /input` und `/input/<name>` | Der Eingabeknoten oder eine einzelne Eingabe |

Jeder Knoten enthält `FULL_PATH`, `ACCESS` (`0` kein Zugriff, `1` nur Lesen, `2` nur Schreiben, `3` Lesen und Schreiben), `TYPE` (`f`, `i`, `T` oder `s`) und `VALUE`, teilweise auch `DESCRIPTION` und `RANGE`. Der Avatar-Knoten wird bei jedem Laden eines Avatars neu aufgebaut. `VALUE` enthält die aktuellen Parameterwerte, und bei schreibgeschützten Parametern steht `ACCESS` auf `1`.

Das Spiel sucht auch nach anderen Anwendungen, die `_oscjson._tcp` ankündigen. Für jede liest es `?HOST_INFO` und den Adressbaum ab der Wurzel. Danach gehen ausgehende Nachrichten zusätzlich zur normalen Zieladresse an `OSC_IP` und `OSC_PORT` der jeweiligen Anwendung. Nachrichten unter `/avatar` werden nur gesendet, wenn deren Baum einen Knoten `avatar` enthält. Sobald die Anwendung nicht mehr über mDNS angekündigt wird, endet die Übertragung dorthin.

## Werttypen [#value-types]

| OSC-Typ | Tag | Verwendung im Spiel |
| --- | --- | --- |
| 32-Bit-Float | `f` | Float-Parameter, Achsen, Augenhöhe |
| 32-Bit-Int | `i` | Int-Parameter, Emote- und Toggle-Werte |
| Boolean | `T` oder `F` | Bool-Parameter, Tasten, ChatBox-Flags |
| String | `s` | Avatar-ID, Profilname, ChatBox-Text, Avatarname |
| Blob | `b` | Face-Tracking-Blob |
| Kein Argument | | `/avatar/parameters/<name>` ohne Argument schreibt `1` |

Bundles werden angenommen und in einzelne Nachrichten zerlegt. Bei Adresspräfixen wie `/avatar/parameters/` und `/input/` wird die Groß- und Kleinschreibung ignoriert. Der Netzwerk-Thread stellt Nachrichten in Warteschlangen ein. Der Hauptthread verarbeitet sie einmal pro Frame. Bei voller Warteschlange (8192 Nachrichten je Parametertyp, 1024 je Eingabeart) werden weitere Nachrichten verworfen.

## Avatar-Adressen [#avatar-addresses]

`ABI_RC.Systems.OSC.Modules.OSCAvatarModule` verarbeitet diese Adressen. Sie betreffen ausschließlich den lokalen Avatar.

### Empfangene Nachrichten [#received]

| Adresse | Argumente | Wirkung |
| --- | --- | --- |
| `/avatar/parameters/<name>` | Ein `f`, `i` oder `T`/`F` oder kein Argument | Schreibt den Parameter `<name>` wie unten beschrieben. |
| `/avatar/change` | `s` Avatar-ID (GUID) | Wechselt zum angegebenen Avatar. Wird innerhalb von drei Sekunden nach dem letzten Avatarwechsel per OSC sowie bei ungültiger GUID ignoriert. |
| `/avatar/profile/change` | `s` Profilname | Lädt das angegebene Profil der Advanced Avatar Settings. `default` lädt die Standardwerte. Unbekannte Namen werden protokolliert und ignoriert. |
| `/avatar/eyeheight` | `f` in Metern | Setzt die Augenhöhe (siehe [Skalierung](#scaling)). |

### Gesendete Nachrichten [#sent]

| Adresse | Typ | Zeitpunkt |
| --- | --- | --- |
| `/avatar/parameters/<name>` | `f`, `i` oder `T`/`F` entsprechend dem Parameter | Sobald der Parameter einen neuen Wert erhält, siehe unten. |
| `/avatar/change` | `s` | Nach dem Laden eines Avatars und beim Wechsel des aktiven Tracking-Moduls für Augen oder Mund. |
| `/avatar/avatarfullfacetracking` | `T`/`F` | Sofort nach jeder Nachricht an `/avatar/change`. |
| `/avatar/profile/change` | `s` | Beim Laden des Avatars und bei jedem Profilwechsel. `default`, wenn kein Profil aktiv ist. |
| `/avatar/eyeheight` | `f` | Beim Laden des Avatars und bei Änderung der Augenhöhe. |
| `/avatar/eyeheightmin`, `/avatar/eyeheightmax` | `f` | Beim Laden des Avatars und bei Änderungen der Skalierungsregeln der Welt. |
| `/avatar/eyeheightscalingallowed` | `T`/`F` | Zu denselben Zeitpunkten wie in der vorherigen Zeile. |

### Nur über OSCQuery [#oscquery-only]

`/avatar/name` enthält den Namen des aktuellen Avatars als schreibgeschützten String. Das Spiel sendet ihn nicht als Nachricht. Der Wert lässt sich über OSCQuery lesen und wird beim Neuaufbau des Avatar-Knotens aktualisiert. Auch `/avatar/avatarfullfacetracking` lässt sich dort abfragen.

### Parameter [#parameters]

Der Text hinter `/avatar/parameters/` entspricht genau dem Namen des Animator-Parameters, einschließlich Schrägstrichen und Groß- und Kleinschreibung. Beispielsweise spricht `/avatar/parameters/v2/JawOpen` den Parameter `v2/JawOpen` an. Das Spiel sucht den Namen im Animator des lokalen Avatars. Ist er dort nicht deklariert, wird die Nachricht auch bei ausführlicher Protokollierung ohne Fehlermeldung verworfen. Float-Werte gelangen in diesem Fall trotzdem an die Face-Tracking-Module. Dadurch funktioniert Face-Tracking per OSC auch bei Avataren, die nicht jedes Blendshape deklarieren (siehe [Face-Tracking per OSC](/avatars/osc-face-tracking/)). Nachrichten mit mehreren Argumenten oder einem String-Argument werden abgelehnt.

Der Wert wird in den deklarierten Typ des Parameters umgewandelt.

| Parametertyp | Geschriebener Wert |
| --- | --- |
| Float | Unveränderte Zahl. `T` wird zu `1`, `F` zu `0`. |
| Int | Auf die nächste Ganzzahl gerundeter Wert. |
| Bool | `true` ab einem Wert von `0.5`. |
| Trigger | Löst ab einem Wert von `0.5` aus, andernfalls wird er zurückgesetzt. |

Jeder Schreibzugriff läuft wie beim Menü der Advanced Avatar Settings über `PlayerSetup.ChangeAnimatorParam` mit der Quelle `OSC`. Dadurch werden auch die Menüs aktualisiert (siehe [Schreibzugriffe auf Animator-Parameter](/avatars/parameter-setters/)). Ob andere Spieler die Änderung erhalten, hängt vom Parameter ab.

| Parameter | OSC-Schreibzugriff | Für andere Spieler sichtbar |
| --- | --- | --- |
| Normaler Name an einem Avatar mit aktiven Advanced Avatar Settings, innerhalb des Synchronisierungsbudgets | übernommen | ja |
| Name beginnt mit `#` | übernommen | nein, nur lokal |
| Trigger | übernommen | nein, Trigger werden nie synchronisiert |
| Außerhalb des Synchronisierungsbudgets oder Advanced Avatar Settings am Avatar deaktiviert | übernommen | nein |
| Kernparameter wie `GestureLeft` oder `Grounded` oder ein über eine Animationskurve gesteuerter Parameter | ignoriert | |

Die Tabelle folgt den Regeln unter [Animator-Parameter](/avatars/animator-parameters/) und [AAS-Synchronisierung und Profile](/avatars/aas-bookkeeping/). Über OSC geschriebene Werte werden nie in einem Profil gespeichert.

Ausgehende Parameternachrichten stammen aus Änderungsereignissen des Animator-Managers. Das Spiel meldet jeden deklarierten Parameter, der darüber einen neuen Wert erhält. Dazu gehören Kernparameter wie `GestureLeft` oder `MovementY`, Menüänderungen, Animator-Driver, Parameter-Streams, Lua und zurückgespiegelte eigene OSC-Schreibzugriffe. Direkte Schreibzugriffe auf den `Animator` von Unity, etwa über Kontakte, Sensoren oder WASM, werden nicht gemeldet. Jeder Parameter wird nur gesendet, wenn sein Wert vom zuletzt gesendeten Wert abweicht. Beim Avatarwechsel wird dieser Speicher geleert, sodass der neue Avatar jeden Wert bei einem Schreibzugriff erneut meldet.

## Skalierung [#scaling]

`/avatar/eyeheight` fordert über `ABI_RC.Systems.AvatarScaling.UniversalScaling` mit der Quelle `External` eine Augenhöhe in Metern an. Die Anfrage wird ignoriert, wenn `/avatar/eyeheightscalingallowed` falsch ist, weil die Welt manuelle Skalierung deaktiviert hat, oder wenn die Zahl nicht endlich ist. Ansonsten wird der Wert auf das Minimum und Maximum der Welt begrenzt, sofern sie Grenzen vorgibt, sonst auf `0.01` bis `10000` Meter. Der Regler im Spiel erlaubt den engeren Bereich von `0.2` bis `5` Metern. Diesen melden auch `/avatar/eyeheightmin` und `/avatar/eyeheightmax`, wenn die Welt keine Grenzen festlegt.

## Face-Tracking [#face-tracking]

`/tracking/face/v1` nimmt genau ein Blob-Argument mit 102 Bytes entgegen, ein Byte pro Blendshape aus Unified Expressions. Andere Nachrichten werden ignoriert, und pro Frame wird nur der neueste Blob verwendet. Die OSC-Tracking-Module für Augen und Mund lesen ihn. Float-Werte für das Face-Tracking können auch über `/avatar/parameters/` eingehen.

Das Spiel sendet `/avatar/avatarfullfacetracking` als `true`, wenn der aktuelle Avatar Face-Tracking unterstützt, kein synchronisierter Parametername mit `v2/` beginnt oder `/v2/` enthält und ein OSC-Tracking-Modul für Augen oder Mund aktiv ist. Sendende Anwendungen können anhand des Flags zwischen dem Blob und einzelnen Parametern wählen. [Face-Tracking per OSC](/avatars/osc-face-tracking/) beschreibt die Reihenfolge der Blendshapes, die Parameternamen und die zusätzlichen `v2/`-Einträge in OSCQuery.

## Eingabeadressen [#input-addresses]

`/input/<name>` steuert `ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_OSC`, ein Eingabemodul, das parallel zu Tastatur und Controllern arbeitet. Die Groß- und Kleinschreibung der Namen spielt keine Rolle. Jeder Wert bleibt bis zur nächsten Nachricht bestehen. Eine Taste bleibt daher gedrückt, bis `F` oder `0` gesendet wird.

### Achsen [#axes]

Eine Achse nimmt einen Float, einen Int oder einen numerischen String an. Der Wert wird auf `-1` bis `1` begrenzt.

| Name | Wirkung |
| --- | --- |
| `Horizontal` | Bewegung nach links (negativ) oder rechts (positiv). |
| `Vertical` | Bewegung rückwärts (negativ) oder vorwärts (positiv). Steuert auch Gas und Bremse. |
| `LookHorizontal` | Drehung nach links oder rechts, nur im Desktop-Modus. |
| `LookVertical` | Blick nach unten oder oben, nur im Desktop-Modus. Wird mit der Mausempfindlichkeit skaliert. |
| `MoveHoldFB` | Scrollwert zum Wegschieben oder Heranziehen gehaltener Objekte. |
| `GripLeftValue`, `GripRightValue` | Analoger Grip, zusätzlich auf `0` bis `1` begrenzt. |

### Tasten [#buttons]

Eine Taste akzeptiert `T`/`F`, einen Int `0` oder `1`, einen Float `0` oder `1` sowie die Strings `0`, `1`, `true` und `false`. Andere Werte werden abgelehnt. Die meisten Tasten wirken beim Drücken, also beim Wechsel von aus zu ein.

| Name | Wirkung |
| --- | --- |
| `MoveForward`, `MoveBackward`, `MoveLeft`, `MoveRight` | Bewegung beim Halten, zusätzlich zu den Achsenwerten. |
| `LookLeft`, `LookRight`, `ComfortLeft`, `ComfortRight` | Drehung beim Halten, nur im Desktop-Modus. |
| `Jump` | Springen beim Halten. Im Flugmodus steigt der Spieler auf. |
| `Run` | Sprinten beim Halten. |
| `Crouch`, `Prone` | Wechselt beim Drücken zwischen Hocken bzw. Liegen und der vorherigen Haltung. Im Flugmodus sinkt der Spieler bei gehaltenem `Crouch`. |
| `UseLeft`, `UseRight` | Interaktion mit der jeweiligen Hand über den Trigger. |
| `GrabLeft`, `GrabRight` | Greifen mit der jeweiligen Hand. `GrabLeft` funktioniert nur in VR. |
| `DropLeft`, `DropRight` | Erzwingt das Loslassen des gehaltenen Pickups. Im Desktop-Modus lassen beide dasselbe gehaltene Objekt los. |
| `QuickMenuToggleLeft` | Öffnet oder schließt das Quick Menu. |
| `QuickMenuToggleRight` | Öffnet oder schließt das Main Menu. |
| `Voice` | Entspricht der Sprechtaste. Sowohl das Drücken als auch der gehaltene Zustand werden weitergegeben, sodass Push-to-Talk und Umschalten funktionieren. |
| `IndependentHeadTurn` | Unabhängige Kopfdrehung beim Halten. Zweimaliges schnelles Drücken schaltet sie um. |
| `Zoom` | Zoom beim Halten. |
| `Reload` | Lädt Menüs und HUD neu. |
| `ToggleNameplates`, `ToggleHUD` | Schaltet Namensschilder bzw. das HUD ein oder aus. |
| `SwitchMode` | Wird angenommen, bleibt im aktuellen Spiel-Build aber ohne Wirkung. |
| `ToggleFlightMode` | Schaltet den Flugmodus ein oder aus. |
| `Respawn` | Löst einen Respawn aus. |
| `ToggleCamera` | Schaltet die tragbare Kamera ein oder aus. |
| `ToggleSeated` | Schaltet den Sitzmodus ein oder aus. |
| `PanicButton` | Blendet die Avatare aller anderen Spieler aus und entfernt alle Props. Zur Wiederherstellung kann ein erneuter Instanzbeitritt erforderlich sein. |
| `QuitGame` | Beendet das Spiel. |

### Werte [#values]

Ein Wert wird als Float, Int oder numerischer String angenommen und nur angewendet, wenn er vom zuvor gesendeten Wert abweicht.

| Name | OSCQuery-Typ | Wirkung |
| --- | --- | --- |
| `Emote` | `i` | Spielt das Emote mit der angegebenen Nummer ab. Der Anfangswert ist `-1`, sodass auch die erste `0` als Änderung zählt. |
| `Toggle` | `i` | Setzt den Toggle-Zustand. |
| `GestureLeft`, `GestureRight` | `f` | Setzt den Gestenwert für die jeweilige Hand auf der unter [Handgesten](/avatars/hand-gestures/) beschriebenen Skala. |

Alle 44 Eingabenamen erscheinen in OSCQuery unter `/input` als Knoten mit reinem Schreibzugriff.

## ChatBox [#chatbox]

`ABI_RC.Systems.OSC.Modules.OSCChatBoxModule` verarbeitet zwei Adressen. Beide setzen eine aktive ChatBox und **Settings > Audio & Comms > ChatBox > Enable OSC Msgs** voraus (`ChatBoxOSCMessagesEnabled`, standardmäßig an). Ist diese Einstellung aus, werden auch OSC-Nachrichten anderer Spieler ausgeblendet, sofern keine Ausnahme für den jeweiligen Spieler gesetzt ist.

| Adresse | Argumente | Wirkung |
| --- | --- | --- |
| `/chatbox/input` | `s` Nachricht, `T`/`F` zum sofortigen Senden, danach optional `T`/`F` für akustische Benachrichtigung (Standard aus), `T`/`F` für Anzeige in der ChatBox-Blase (Standard an), `T`/`F` für Anzeige im Verlaufsfenster (Standard aus) | Ohne sofortiges Senden öffnet sich die Tastatur mit dem vorausgefüllten Text. Andernfalls wird die Nachricht sofort gesendet. |
| `/chatbox/typing` | `T`/`F` für den Eingabestatus, danach optional `T`/`F` für akustische Benachrichtigung (Standard aus) | Blendet die Eingabeanzeige über dem lokalen Spieler ein oder aus. |

Für Flags werden nur echte Bool-Werte angenommen. Ints werden abgelehnt. Für diese Nachrichten gelten die üblichen ChatBox-Grenzen in `ABI_RC.Systems.ChatBox.ChatBoxNetwork`. Erlaubt sind höchstens 256 Zeichen, nach der Kodierung höchstens 1300 Bytes und maximal vier Nachrichten in beliebigen zehn Sekunden. Weitere Nachrichten werden ohne Meldung verworfen. Außer Zeilenumbrüchen und Tabs werden alle Steuerzeichen entfernt. Andere Spieler sehen OSC-Nachrichten in einer blaugrünen Blase.
