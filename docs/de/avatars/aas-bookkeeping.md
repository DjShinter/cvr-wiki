---
title: "AAS-Synchronisierung und Profile"
description: "Synchronisierung von Animator-Parametern über Advanced Avatar Settings, Belegung des Bitbudgets von 3200 Bit, Übertragungsintervalle, Namensregeln im AAS-Menü, Profile und Logmeldungen bei Synchronisierungsfehlern."
tags: [avatars, animator, aas, sync]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "a160c41863ae"
---

Über die Advanced Avatar Settings (AAS) werden eigene Animator-Parameter an andere Spieler übertragen. Die Synchronisierung eigener Parameter setzt voraus, dass das Kontrollkästchen Advanced Settings am [CVR Avatar](/cck/components/cvr-avatar) aktiviert ist. Es befindet sich in der Kopfzeile des ausklappbaren Bereichs Advanced Settings. Insgesamt stehen 3200 Bit zur Verfügung. Jeder synchronisierte Float- oder Int-Wert belegt 32 Bit, jede Gruppe aus bis zu acht Bool-Werten belegt 8 Bit. Parameter, die nicht mehr ins Budget passen, bleiben lokal. Farb- und Joystick-Einträge im Menü benötigen Namenssuffixe (`-r`, `-g`, `-b` und `-x`, `-y`, `-z`). Nur Parameter, die einem Menüeintrag zugeordnet sind, werden in Profilen gespeichert.

## Voraussetzungen für die Synchronisierung [#which-parameters-sync]

Beim Laden des Avatars prüft das Spiel einmal die Parameter seines `Animator` in der Reihenfolge des Animator Controllers. Ein Parameter wird nur dann synchronisiert, wenn alle Bedingungen erfüllt sind. Das Kontrollkästchen Advanced Settings am CVR Avatar muss aktiviert sein. Der Name darf nicht mit `#` beginnen, der Parameter darf weder ein Trigger noch ein [Kernparameter](/avatars/animator-parameters/) sein und von keiner Animationskurve gesteuert werden. Außerdem muss er noch ins Bitbudget passen.

Da die Synchronisierung unabhängig vom AAS-Menü alle geeigneten Parameter im Animator Controller berücksichtigt, belegen auch nicht mehr verwendete Parameter weiterhin einen Teil des Budgets. Ist das Kontrollkästchen Advanced Settings am Avatar deaktiviert, bleiben sämtliche eigenen Parameter lokal.

## Bitbudget [#bit-budget]

| Parametertyp | Bitbedarf |
| --- | --- |
| Float | 32 Bit |
| Int | 32 Bit (der gesamte Ganzzahlbereich wird synchronisiert) |
| Bool | 8 Bit für den ersten Bool-Wert jeder Achtergruppe, `0` für die folgenden sieben |
| Trigger | 0 Bit (immer lokal) |

Das Spiel prüft die Parameter einzeln in der Reihenfolge des Animator Controllers. Würde die Summe durch einen weiteren Parameter 3200 Bit überschreiten, wird dieser übersprungen und bleibt lokal. Nachfolgende Parameter mit geringerem Bitbedarf können weiterhin aufgenommen werden, etwa ein Bool-Wert, der in eine bereits begonnene Achtergruppe passt. Da das Spiel bei übersprungenen Parametern keine Warnung ausgibt, empfiehlt sich ein gewisser Puffer.

Das CCK zeigt die Belegung im ausklappbaren Bereich Advanced Settings am CVR Avatar als `(current, generated) of 3200 Synced Bits used` an. Die erste Zahl gibt den Bedarf des aktuell unter Animation Overrides zugewiesenen Controllers an. Die zweite entspricht dem Bedarf des Controllers, den das CCK aus den Menüeinträgen erzeugen würde. Das CCK berücksichtigt auch Parameter, die von Animationskurven gesteuert werden. Dadurch kann seine Angabe etwas höher ausfallen als die tatsächliche Belegung im Spiel.

## Übertragung der Werte an andere Spieler [#how-values-reach-other-players]

Andere Clients übernehmen die Werte des Avatarträgers nur, wenn ihre Kopie des Avatars dieselben synchronisierten Parameter mit identischen Namen und Typen in derselben Reihenfolge enthält. Das ist der Fall, wenn alle Clients denselben Upload geladen haben. Weicht eine Kopie ab, meist weil ein Client noch eine ältere Version geladen hat, behält sie ihre Standardwerte bei und ignoriert die übertragenen Werte. Das Log enthält dann die zweite Meldung unter [Synchronisierungsfehler](#when-sync-fails).

Der Client des Avatarträgers sendet geänderte Synchronisierungswerte etwa alle vier Server-Ticks (zehnmal pro Sekunde bei der Standard-Tickrate von 40, die der Server ändern kann). Ändert sich ein Wert zwischen zwei Übertragungen und nimmt wieder seinen ursprünglichen Wert an, wird diese Änderung möglicherweise nie empfangen. Ein Client, der erstmals Werte dieses Avatars empfängt oder eine Aktualisierung verpasst hat, erhält zunächst einen vollständigen Satz der Werte und ignoriert Änderungen, bis dieser vorliegt.

Hat ein anderer Client die Kopie des Avatars bereits vor dem Client des Avatarträgers fertig geladen, bleibt sie ausgeblendet, bis der Avatarträger den Avatar geladen hat oder dessen erste Pose und Parameterwerte eingetroffen sind. Komponenten und Skripte am Avatar führen `Awake` und `OnEnable` trotzdem schon vor der Übernahme dieser Werte aus. Zu diesem Zeitpunkt gelten daher die Standardwerte des Controllers. Vor 2026.4.0 aktivierte der empfangende Client den Avatar und blendete ihn während der Wartezeit erneut aus.

Währenddessen sieht der andere Spieler den [Lookalike](/avatars/lookalikes) des Avatarträgers oder die Ersatzfigur, mit dem Hinweis Waiting for wearer unter dessen Namensschild. Eine wartende Kopie verzögert das Laden anderer Avatare auf diesem Client nicht mehr. Meldet der Client des Avatarträgers einen Ladefehler, etwa weil ein Skript seine Einrichtung nicht abschließt oder die eigenen Filter den Avatar blockieren, brechen andere Clients das Laden ihrer Kopie ab und zeigen einen Ladefehler an. Die Ersatzfigur erscheint als rotes Hologramm mit Failed to load unter dem Namensschild. Meldet der Client des Avatarträgers später einen erfolgreichen Ladevorgang, laden die anderen Clients die Kopie erneut. Während des Downloads meldet der Client des Avatarträgers mindestens alle 20 Sekunden den Fortschritt, solange dieser zunimmt. Ein langsamer Download erscheint daher bei anderen Spielern nicht mehr als Ladefehler.

## Advanced-Settings-Einträge und Parameternamen [#advanced-settings-entries-and-parameter-names]

Das Spiel liest alle Einträge der Advanced Settings aus und ermittelt aus dem jeweiligen Parameternamen die zugehörigen Animator-Parameter.

| Eintragstyp | Animator-Parameter |
| --- | --- |
| Color | `<name>-r`, `<name>-g`, `<name>-b` |
| Joystick 3D, Input Vector 3 | `<name>-x`, `<name>-y`, `<name>-z` |
| Joystick 2D, Input Vector 2 | `<name>-x`, `<name>-y` |
| Alle übrigen (Toggle, Dropdown, Slider, Input Single) | `<name>` |

Eine Farbauswahl namens `HairColor` benötigt daher die Float-Parameter `HairColor-r`, `HairColor-g` und `HairColor-b` im Controller. Ein einzelner Parameter namens `HairColor` erhält keine Werte aus der Farbauswahl. Die Zuordnung über den Namen eines Menüeintrags ist Voraussetzung für die Speicherung in Profilen.

## Profile [#profiles]

Ein Profil speichert alle Parameter, die einem Menüeintrag zugeordnet sind und weder Kernparameter noch durch Animationskurven gesteuerte Parameter sind, mit ihren Werten zum Zeitpunkt des Speicherns. Parameter, die ausschließlich über Trigger, Driver, Parameter-Streams oder OSC gesetzt werden, werden bei ausreichendem Budget synchronisiert, aber nie in Profilen gespeichert.

Beim Laden des Avatars übernimmt das Spiel zunächst die Standardwerte der Menüeinträge und lädt anschließend das zuletzt für diesen Avatar ausgewählte Profil, sofern eines vorhanden ist. Beim Laden eines Profils über das Menü oder den OSC-Befehl `/avatar/profile/change` werden die gespeicherten Werte auf demselben Weg gesetzt wie über das Menü und entsprechend synchronisiert. Standardwerte und Profile werden so ausschließlich auf den eigenen Avatar angewendet. Andere Clients erhalten die Werte über die Synchronisierung.

Die Profile eines Avatars werden in einer Datei namens `<avatar id>.advavtr` im Ordner `AvatarsAdvancedSettingsProfiles` innerhalb des Datenverzeichnisses des Spiels gespeichert (dem Verzeichnis mit `Player.log`, siehe [Spiellogs](/logs/)). Durch Löschen dieser Datei lässt sich ein Avatar auf seine Standardwerte ohne gespeicherte Profile zurücksetzen. Ein Profil ordnet die Werte lediglich anhand der Parameternamen zu. Nach dem Umbenennen eines Parameters wird dieser daher von älteren Profilen nicht mehr gesetzt.

## Synchronisierungsfehler [#when-sync-fails]

Folgende Meldungen im Spiellog weisen auf Probleme bei der Synchronisierung hin.

| Logzeile | Bedeutung |
| --- | --- |
| `Could not lay out the synced parameters of <avatar>, none of them will sync: <reason>` | Der Client des Avatarträgers konnte das Synchronisierungslayout nicht erstellen. Keiner der eigenen Parameter des Avatars wird synchronisiert. |
| `Ignoring <player>'s avatar settings, their copy of the avatar has different parameters from ours` | Die Kopie des Avatars auf dem empfangenden Client enthält andere synchronisierte Parameter, meist weil die beiden Clients unterschiedliche Versionen des Avatars geladen haben. Diese Kopie behält ihre Standardwerte. |

Zum Prüfen der Synchronisierung lässt sich ein Menüeintrag auf einem Client ändern und der Avatar auf einem zweiten Client in derselben Instanz beobachten. Parameter, deren Änderungen nur auf dem eigenen Client sichtbar sind, bleiben lokal. In diesem Fall sind das Präfix `#`, der Parametertyp, das Bitbudget und das Kontrollkästchen Advanced Settings am CVR Avatar zu prüfen. Die Prüfung muss mit dem hochgeladenen Avatar erfolgen. Ein über Build & Test geladener Avatar erscheint bei anderen Spielern als Incompatible (mit der Ersatzfigur), und das Spiel sendet keine seiner Parameterwerte (siehe [Lokale Builds testen](/cck/testing-and-performance#testing-local-builds)).
