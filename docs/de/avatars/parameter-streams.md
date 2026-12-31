---
title: "Parameter-Streams"
description: "Alle Typen von CVR Parameter Stream mit der im CCK gespeicherten Nummer, den jeweiligen Datenquellen und Wertebereichen, den Verarbeitungsmodi und dem Verhalten am Avatar."
tags: [avatars, animator, parameter-stream, runtime]
source: "ABI.CCK.Components.CVRParameterStreamEntry (Assembly-CSharp.dll)"
sourceHash: "b1f0f46ba12b"
---

Mit [CVR Parameter Stream](/cck/components/cvr-parameter-stream) lassen sich aktuelle Spieldaten wie die Uhrzeit, der Status der Mikrofonstummschaltung, der Ping oder die Geschwindigkeit eines Rigidbody ohne Skript in Animator-Parameter übertragen. Diese Seite führt jeden Stream-Typ mit der im CCK gespeicherten Nummer, der Datenquelle und dem Wertebereich auf, gefolgt von den Verarbeitungsmodi. Die Komponentenseite beschreibt die Felder, die Bedingungen für die Aktualisierung und die zusätzlich benötigten Komponenten der einzelnen Kategorien.

## Parameter-Streams am Avatar [#streams-on-an-avatar]

Ein Parameter-Stream am Avatar läuft ausschließlich auf dem Client des Avatarträgers, da das Spiel die Komponente beim Laden der Kopien auf anderen Clients entfernt. Bei einem Avatar bietet der Inspector zwei Ausgaben an.

| Output | Schreibzugriff | Für andere Spieler sichtbar |
| --- | --- | --- |
| Avatar Animator | Ein Parameter des eigenen `Animator` des Avatars, über dieselbe Funktion wie im Menü Advanced Settings | Ja, wenn der Parameter einen Platz im Synchronisierungslayout hat |
| Sub Animator | Ein Parameter eines anderen `Animator` innerhalb des Avatars, direkt gesetzt | Nein |

Für die Ausgabe Avatar Animator gelten die [Regeln für Schreibzugriffe auf Parameter](/avatars/parameter-setters/). Kernparameter werden ignoriert, der Wert wird in den Parametertyp umgewandelt und erreicht andere Spieler nur, wenn der Parameter einen Platz im Synchronisierungslayout hat (siehe [AAS-Synchronisierung](/avatars/aas-bookkeeping/)). Ein vorangestelltes `#` im Parameternamen sorgt dafür, dass der Wert nur auf dem Client des Avatarträgers wirksam wird, etwa bei einem Symbol für die eigene Mikrofonstummschaltung.

Da der Stream nur auf dem Client des Avatarträgers läuft, beziehen sich alle Typen, die Daten des lokalen Spielers lesen, auf den Avatarträger. Bei einem Prop oder in einer Welt läuft der Stream auf jedem Client mit dessen eigenen Werten, sofern keine der Aktualisierungsbedingungen der Komponente dies verhindert. Local Ping an einem Prop zeigt deshalb jedem Betrachter den eigenen Ping an.

Die meisten Typen werden in jedem Frame aktualisiert. Einträge, die in einen CVR Variable Buffer schreiben, werden nur im langsameren Aktualisierungsintervall von etwa zweimal pro Sekunde ausgeführt.

## Uhrzeit [#time]

| ID | Name im Inspector | Wert |
|----|----------------|-------|
| `0` | Time Seconds | Ortszeit in Sekunden seit Mitternacht, mit Millisekunden als Nachkommastellen. |
| `10` | Time Seconds Utc | Derselbe Wert nach UTC. |

## Headset, Fensterfokus und Zoom [#headset-focus-and-zoom]

| ID | Name im Inspector | Wert |
|----|----------------|-------|
| `20` | Device Mode | `1` im VR-Modus, `0` im Desktop-Modus. |
| `30` | Headset On Head | `1`, solange der Näherungssensor des Headsets meldet, dass es getragen wird. |
| `31` | Game Focused | `1`, solange das Spielfenster den Fokus hat. |
| `40` | Zoom Factor | Aktueller Zoomwert im Desktop-Modus. Ohne Zoom beträgt er `0` und nähert sich beim standardmäßigen Zoomen allmählich `0.5`. Durch Scrollen während des Zoomens lässt sich der Wert zwischen `0` und `0.9` verändern. |
| `50` | Zoom Factor Curve | Derselbe Wert wie Zoom Factor. |
| `130` | Time Since Headset Removed | Sekunden seit dem Absetzen des Headsets, `0`, solange es getragen wird. |
| `131` | Time Since Game Unfocused | Sekunden seit dem Verlust des Fensterfokus, `0`, solange das Spielfenster den Fokus hat. |
| `132` | Time Since AFK | Sekunden seit Beginn der Abwesenheit (AFK), sonst `0`. |

## Augen und Lippensynchronisierung [#eyes-and-lip-sync]

| ID | Name im Inspector | Wert |
|----|----------------|-------|
| `60`, `70` | Eye Movement Left X, Left Y | Blickrichtung des linken Avatarauges nach innen und außen (X) sowie nach unten und oben (Y), normiert auf den Bereich `-1` bis `1` innerhalb der Winkelgrenzen des Auges. |
| `80`, `90` | Eye Movement Right X, Right Y | Dieselben Werte für das rechte Auge. |
| `100`, `110` | Eye Blinking Left, Right | Grad des Lidschlusses des jeweiligen Auges von `0` bis `1`. |
| `120` | Viseme Level | Lautstärke für die Lippensynchronisierung, entspricht dem Kernparameter `VisemeLoudness`. |

## Avatar und lokaler Spieler [#avatar-and-local-player]

| ID | Name im Inspector | Wert |
|----|----------------|-------|
| `140` | Time Since Local Avatar Loaded | Sekunden seit der letzten Zuweisung eines Körpers an den lokalen Spieler. Dazu zählen der Abschluss des Ladevorgangs eines Avatars, die Ersatzfigur zu Beginn jedes Avatarwechsels und das als Vorschau getragene Lookalike. Am eigenen Avatar beginnt die Zählung mit dem Laden dieses Avatars, bei einem Prop oder in einer Welt beginnt sie bereits zu Beginn eines Avatarwechsels erneut. Ein niedriger Wert bedeutet daher nicht zwangsläufig, dass der neue Avatar geladen ist. |
| `150` | Local World Download Percentage | Downloadfortschritt der Welt, der gerade beigetreten wird, von `0` bis `1`, sonst `0`. |
| `160` | Local FPS | Bildrate des lokalen Spielers, berechnet aus der Dauer des letzten Frames. |
| `170` | Local Ping | Aktueller Ping zum Spielserver der Instanz, `0`, solange keine Verbindung besteht. |
| `180` | Local Player Count | Anzahl der Spieler in der Instanz einschließlich des lokalen Spielers. |
| `190` | Local Time Since First World Join | Sekunden seit dem ersten Beitritt zu einer Welt in der laufenden Sitzung. |
| `200` | Local Time Since World Join | Sekunden seit dem Beitritt zur aktuellen Welt. |
| `210` | Local Player Muted | `1`, solange das eigene Mikrofon stummgeschaltet ist oder die Sprachausgabe eine eigene Nachricht vorbereitet oder abspielt. |
| `220` | Local Player Hud Enabled | `1`, solange das HUD angezeigt wird. |
| `230` | Local Player Nameplates Enabled | `1`, solange die Namensschilder anderer Spieler angezeigt werden. |
| `240` | Local Player Height | Wert der Einstellung Player Height in Metern, geteilt durch `1.084`. |
| `250`, `251` | Local Player Left Controller Type, Right Controller Type | Numerischer Typ des Controllers in der jeweiligen Hand. Die Komponentenseite führt die Werte auf. |
| `260` | Local Player Full Body Enabled | `1`, solange Full-Body-Tracking aktiv ist. |
| `265` | Local Player Eye Tracking | `1`, solange dem Spiel Eye-Tracking-Daten des lokalen Spielers vorliegen. |
| `266` | Local Player Mouth Tracking | `1`, solange dem Spiel Tracking-Daten für die Mundbewegungen des lokalen Spielers vorliegen. |
| `400` | Avatar Height | Höhe der Blickposition (Augenhöhe) des Avatars in Metern, einschließlich Skalierung. |
| `401` | Avatar Upright | Aktuelle Höhe der Blickposition geteilt durch die Höhe im Stehen, von `0` bis `1`. Beim Hocken, Hinlegen oder Neigen sinkt der Wert. |

## Hände und Eingaben [#hands-and-input]

| ID | Name im Inspector | Wert |
|----|----------------|-------|
| `270`, `280` | Trigger Left Value, Trigger Right Value | Betätigung des Triggers von `0` bis `1`. Im Desktop-Modus beträgt der linke Wert stets `0`. |
| `290`, `300` | Grip Left Value, Grip Right Value | Betätigung des Grip von `0` bis `1`. Im Desktop-Modus beträgt der linke Wert stets `0`. |
| `310`, `320` | Gripped Object Left, Gripped Object Right | `1`, solange die jeweilige Hand ein Objekt hält. Im Desktop-Modus gibt der rechte Wert an, ob das eine im Desktop-Modus gehaltene Objekt vorhanden ist, während der linke Wert auf `0` bleibt. |
| `1000` bis `1004` | Input Car Steering, Accelerate, Brake, Handbrake, Boost | Fahreingaben des lokalen Spielers. |
| `1100`, `1101` | Input Movement X, Y | Bewegungseingabe des lokalen Spielers seitwärts (X) und vorwärts (Y). |
| `1110`, `1111` | Input Look X, Y | Unverarbeitete Eingabewerte für die Blickrichtung. |
| `1120` | Input Jump | `1`, solange die Sprungtaste gedrückt ist. |
| `1150`, `1151` | Input Gesture Left, Right | Geste der jeweiligen Hand, entspricht den Werten von `GestureLeft` und `GestureRight` (siehe [Handgesten](/avatars/hand-gestures/)). |

## Transform [#transform]

Diese Typen lesen den Transform des GameObjects, an dem sich die Komponente Parameter Stream befindet.

| ID | Name im Inspector | Wert |
|----|----------------|-------|
| `500` bis `502` | Transform Global Position X, Y, Z | Position im Weltkoordinatensystem. |
| `510` bis `512` | Transform Global Rotation X, Y, Z | Eulerwinkel im Weltkoordinatensystem, von `0` bis `360`. |
| `513` bis `515` | Transform Global Scale X, Y, Z | Skalierung im Weltkoordinatensystem (näherungsweise). |
| `520` bis `522` | Transform Local Position X, Y, Z | Position im lokalen Koordinatensystem. |
| `530` bis `532` | Transform Local Rotation X, Y, Z | Eulerwinkel im lokalen Koordinatensystem, von `0` bis `360`. |
| `533` bis `535` | Transform Local Scale X, Y, Z | Lokale Skalierung. |

## Flüssigkeitsbereiche [#fluid-volumes]

Bei einem Avatar lesen diese Typen die Werte des lokalen Spielers, bei einem Prop die Werte des [Physics Influencer](/cck/components/physics-influencer) am GameObject des Streams oder an einem übergeordneten GameObject.

| ID | Name im Inspector | Wert |
|----|----------------|-------|
| `600` | Fluid Volume Submerged | `1`, solange der Avatar bis zu den Schultern eingetaucht ist oder sich das Prop in einer Flüssigkeit befindet. |
| `601` | Fluid Volume Depth | Eintauchtiefe des Avatars oder Props in der Flüssigkeit. |
| `602` | Fluid Volume Time Since Entered | Sekunden seit dem Eintritt in eine Flüssigkeit. |
| `603` | Fluid Volume Time Since Exit | Sekunden seit dem Verlassen einer Flüssigkeit. |

## Instanz und Menüs [#instance-and-menus]

| ID | Name im Inspector | Wert |
|----|----------------|-------|
| `1400` | Current Instance Type | Die Privatsphäre-Einstellung der Instanz als numerischer Wert. Die Komponentenseite führt die Werte auf. |
| `1401` | Is Private Instance | `1` in einer privaten Instanz. |
| `1402` | Is Public Instance | `1`, wenn die Instanz nicht privat ist. |
| `1403` | Is Group Instance | `1` in einer Gruppeninstanz. |
| `3000` | Is Any Menu Open | `1`, solange ein beliebiges Spielmenü geöffnet ist. |
| `3001` | Is Main Menu Open | `1`, solange das Main Menu geöffnet ist. |
| `3002` | Is Quick Menu Open | `1`, solange das Quick Menu geöffnet ist. |
| `10000` | ChatBox Is Typing | `1`, solange die Tippanzeige des lokalen Spielers sichtbar ist. |

## Physik, Fahrzeuge, Kampf und Navigation [#physics-vehicles-combat-and-navigation]

Jeder dieser Typen liest eine Komponente am GameObject des Streams oder an einem übergeordneten GameObject. Fehlt die Komponente, bleibt der Wert auf `0`.

| ID | Name im Inspector | Datenquelle | Wert |
|----|----------------|-------|-------|
| `1600` | Rigidbody/Speed | `Rigidbody` | Geschwindigkeit in Metern pro Sekunde. |
| `1601` bis `1603` | Rigidbody/Velocity X, Y, Z | `Rigidbody` | Geschwindigkeit im Weltkoordinatensystem. |
| `1604` bis `1606` | Rigidbody/Local Velocity X, Y, Z | `Rigidbody` | Geschwindigkeit im lokalen Koordinatensystem des Rigidbody. |
| `1610` | Rigidbody/Acceleration | `Rigidbody` | Betrag der Geschwindigkeitsänderung pro Sekunde. |
| `1611` bis `1613` | Rigidbody/Acceleration X, Y, Z | `Rigidbody` | Beschleunigung im Weltkoordinatensystem. |
| `1614` bis `1616` | Rigidbody/Local Acceleration X, Y, Z | `Rigidbody` | Beschleunigung im lokalen Koordinatensystem. |
| `1700` | WheelHubController/Current Speed | [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller) | Längsgeschwindigkeit. |
| `1701` | WheelHubController/Speed Factor | Wheel Hub Controller | Geschwindigkeitsfaktor. |
| `1710` | WheelHubController/Is Grounded | Wheel Hub Controller | `1`, solange mindestens ein Rad Bodenkontakt hat. |
| `1720` | WheelController/Is Grounded | [CVR Wheel Controller](/cck/components/cvr-wheel-controller) | `1`, solange dieses Rad Bodenkontakt hat. |
| `1721` | WheelController/RPM | Wheel Controller | Drehzahl dieses Rades in Umdrehungen pro Minute. |
| `1800` bis `1802` | Current Health, Current Armor, Current Shield | Bei einem Avatar das [Combat System](/cck/components/combat-system) der Welt, bei einem Prop [Object Health](/cck/components/object-health) | Aktuelle Lebenspunkte, Rüstungs- bzw. Schildwert. |
| `1900` | NavMeshAgent/Speed | `NavMeshAgent` | Geschwindigkeit. |
| `1901` | NavMeshAgent/Remaining Distance | `NavMeshAgent` | Verbleibende Strecke auf dem Pfad. |
| `1902` | NavMeshAgent/Has Path | `NavMeshAgent` | `1`, solange dem Agenten ein Pfad vorliegt. |
| `1903` | NavMeshAgent/On OffMeshLink | `NavMeshAgent` | `1`, solange sich der Agent auf einem Off Mesh Link befindet. |
| `1904` | NavMeshAgent/OffMeshLink Type | `NavMeshAgent` | Typ des aktuell verwendeten Links, sofern einer aktiv ist. |
| `2000` | Leg/Is on ground | [CVR Leg](/cck/components/cvr-leg) | `1`, solange der jeweilige Fuß Bodenkontakt hat. |

## Besitzer, Zufallsstartwerte und Spielerfarben [#owner-seeds-and-player-colours]

Diese Typen funktionieren bei Avataren und Props. In einer Welt bleiben die Werte auf `0`. Als Besitzer gilt der Avatarträger oder der Spieler, der das Prop gespawnt hat.

| ID | Name im Inspector | Wert |
|----|----------------|-------|
| `90000` | Seed Owner | CRC32 der Benutzer-ID des Besitzers, auf jedem Client dieselbe Zahl. |
| `90001` | Seed Instance | CRC32 der Instanz-ID des Props. Nur bei Props verfügbar. |
| `90010` | Is Owner | `1` bei selbst gespawnten Props, `0` bei Props anderer Spieler. Bei einem Avatar beträgt der Wert stets `1`, da der Stream nur auf der Kopie des Avatarträgers läuft. |
| `90100` bis `90102` | Owner Primary Color R, G, B | Primärfarbe des Besitzers, von `0` bis `1` pro Kanal. |
| `90103` bis `90105` | Owner Secondary Color R, G, B | Sekundärfarbe des Besitzers. |
| `90106` bis `90108` | Owner Emission Color R, G, B | Emissionsfarbe des Besitzers. Wenn dieser die Primärfarbe als Emissionsfarbe gewählt hat, wird die Primärfarbe verwendet, andernfalls die Sekundärfarbe. |

Ein CRC32-Wert ist eine Ganzzahl bis etwa 4,3 Milliarden. Ein Float kann Ganzzahlen nur bis etwa 16,7 Millionen exakt darstellen, und die Hälfte aller CRC32-Werte liegt außerhalb des Wertebereichs eines Int-Parameters. Für Zufallsstartwerte eignet sich daher der unten beschriebene Modus `Mod`, der mit der Ganzzahl rechnet. Seed Owner mit `Mod` und einem statischen Wert von `4` ergibt für jeden Spieler einen konstanten Wert von `0` bis `3`. Ist der Besitzer nicht in der Instanz, werden die Standardfarben von ChilloutVR verwendet.

## Verarbeitungsmodi [#application-modes]

Jeder Eintrag kombiniert den gelesenen Wert mit einer Konstanten (Static Value) oder dem aktuellen Wert des Ziels, bevor das Ergebnis gesetzt wird.

| ID | Modus | Ergebnis |
|----|------|--------|
| `0` | Override | `value` |
| `10` | AddToCurrent | `current + value` |
| `21` | AddToStatic | `static + value` |
| `30` | SubtractFromCurrent | `current - value` |
| `41` | SubtractFromStatic | `static - value` |
| `50` | SubtractWithCurrent | `value - current` |
| `61` | SubtractWithStatic | `value - static` |
| `70` | MultiplyWithCurrent | `value * current` |
| `81` | MultiplyWithStatic | `value * static` |
| `91`, `101`, `111`, `121`, `131` | CompareLessThen, CompareLessThenEquals, CompareEquals, CompareMoreThenEquals, CompareMoreThen | `1`, wenn `value` kleiner als, höchstens so groß wie, gleich, mindestens so groß wie oder größer als `static` ist, sonst `0` |
| `141` | Mod | `value % static`, wobei der Betrag von `static` verwendet und auf mindestens `0.0001` begrenzt wird. Bei Seed Owner und Seed Instance erfolgt die Modulo-Berechnung mit Ganzzahlen. Dazu wird der Betrag von `static` auf eine Ganzzahl gekürzt und auf mindestens `1` begrenzt. |
| `151` | Pow | `value` hoch `static` |

Das CCK zeigt das Feld Static Value nur bei den Modi an, deren ID auf `1` endet. Die vier `Current`-Modi lesen bei jeder Aktualisierung den aktuellen Wert des Ziels. Bei Avatar Animator ist dies der Parameter des eigenen Avatars (ein Bool als `1` oder `0`), bei einem `Animator` der Float-Wert des benannten Parameters, bei einem Variable Buffer der Pufferwert und bei einem benutzerdefinierten Float der synchronisierte Wert. Vor Build 27541677 (2026-12-20) wurde bei Zielen vom Typ `Animator` stets `0` gelesen, und SubtractWithCurrent las bei allen Zielen `0`.
