---
title: "Lookalikes"
description: "Darstellung für andere Spieler bei ausgeblendetem Avatar: Lookalike jedes hochgeladenen Avatars, Ersatzfigur, eigene Lookalike-Einstellungen und Tests."
tags: [avatars, runtime, content-filter]
source: "ABI_RC.Systems.Lookalikes.LookalikeSystem (Assembly-CSharp.dll)"
sourceHash: "43b9e84eaffb"
---

Ein Lookalike ist eine ressourcenschonende Kopie eines hochgeladenen Avatars, die von den ChilloutVR-Servern erstellt wird. Andere Clients zeigen es anstelle des Avatars an, solange dieser heruntergeladen oder aufgrund der Entfernung ausgeblendet wird, wenn er durch Inhaltsfilter blockiert ist oder keine Version für die jeweilige Plattform vorliegt. In Unity ist dafür keine Einrichtung erforderlich. Der Avatarbesitzer entscheidet über die Freigabe des Lookalikes für andere Spieler und sollte dessen Darstellungsmöglichkeiten kennen.

## Eigenschaften eines Lookalikes [#what-a-lookalike-is]

CCK 4.0.3-Preview.2 enthält weder eine Lookalike-Komponente noch eine entsprechende Einstellung, da die Server das Lookalike aus dem hochgeladenen Avatar erstellen. Beim Anlegen eines Avatars laden alle Clients, die dessen Lookalike anzeigen dürfen, dieses wie andere Inhalte herunter. Es steht damit bei Bedarf als Ersatz für den Avatar bereit. Der Download des Lookalikes erfolgt auch dann, wenn der Avatar die Größenlimits des empfangenden Clients überschreitet, da diese Limits nur für den Avatar gelten.

Ein Lookalike besitzt bis zu drei Detailstufen. Jede besteht aus einem Mesh und einer komprimierten Textur mit höchstens 8192 mal 8192 Pixeln. Bei einem humanoiden Avatar wird das Mesh an eine Kopie des Skeletts gebunden. Bei einem generischen Avatar handelt es sich um ein statisches Modell. Die Datei enthält außerdem die Blick- und Sprachposition.

Das Spiel rendert Lookalikes mit einem eigenen Shader und ohne die Materialien des Avatars. Für die Beleuchtung werden die Lichtquellen und Light Probes der Welt verwendet. Reflection Probes bleiben unberücksichtigt. Auf dem PC erhält die höchste Detailstufe die vollständige Schattierung und wirft und empfängt Echtzeitschatten. Bei den beiden niedrigeren Detailstufen und auf Android bei allen Detailstufen erfolgt die Beleuchtung pro Vertex und ohne Schatten. Die Lookalikes anderer Spieler werden wie deren Avatare auf dem Layer `PlayerNetwork` (10) gerendert. Sie erscheinen daher auch in Spiegeln und Kameras, die andere Spieler anzeigen.

## Anzeige bei anderen Spielern [#when-other-players-see-it]

Für jeden anderen Spieler, dessen Avatar ausgeblendet ist, wählt der empfangende Client zwischen drei Darstellungen: dem Lookalike, der Ersatzfigur und dem generischen Ersatzmodell. Die Ersatzfigur ist ein im Spiel integriertes Modell. Sie wird in der Primär- und Sekundärfarbe des Spielers eingefärbt und bewegt sich wie ein Lookalike.

| Situation auf dem empfangenden Client | Darstellung |
| --- | --- |
| Der Avatar steht in der Warteschlange, wird heruntergeladen oder vorbereitet, oder die Kopie wartet auf den Client des Avatarträgers | Lookalike |
| Avatar Distance Disabling blendet den Avatar aus (Disable Avatars at Distance oder Max Shown Avatar Limit), auch nachdem Unload Hidden Avatars After ihn entladen hat | Lookalike, solange der Avatarträger im Sichtbereich liegt oder Cull Avatars by View ausgeschaltet ist |
| Cull Avatars by View blendet den Spieler außerhalb des Sichtbereichs aus | Keine Darstellung |
| Show Avatars for, das Limit für die Downloadgröße oder die Größe nach der Dekomprimierung oder ein Filter für die Tags Flashing Effects, Screen Effects oder Jumpscare blockiert den Avatar | Lookalike |
| Es gibt keine verwendbare Version (etwa bei einem reinen PC-Avatar auf Android), der Client kann den Upload nicht verwenden oder die Server verarbeiten ihn noch | Lookalike |
| Force Lookalike wurde für den Spieler oder den Avatar ausgewählt | Lookalike |
| Es ist kein Lookalike verfügbar, weil keines für den Avatar übermittelt wurde (etwa bei deaktivierter Freigabe) oder weil sich die Datei nicht herunterladen oder lesen ließ | Ersatzfigur |
| Die Einstellung Show Lookalikes for schließt den Spieler aus | Ersatzfigur |
| Der Avatar wurde ausdrücklich ausgeblendet | Ersatzfigur |
| Der Client blockiert den Avatar wegen nicht jugendfreier Inhalte oder aufgrund eines der Tags Explicit, Suggestive, Violence, Gore oder Horror, und der Besitzer hat die erstellte Lookalike-Version nicht als frei von den Inhalts-Tags des Avatars gekennzeichnet | Ersatzfigur |
| Der Avatar wurde entfernt oder seine Verarbeitung auf dem Server ist pausiert | Ersatzfigur |
| Der Spieler trägt einen Build & Test-Avatar oder testet sein eigenes Lookalike | Ersatzfigur (Lookalike nur, falls der Server eines übermittelt) |
| Die Kopie des Avatars konnte nicht geladen werden, die Verarbeitung auf dem Server schlug fehl oder der Client des Avatarträgers meldete einen Ladefehler | Ersatzfigur als rotes Hologramm |

Solange der Avatar noch lädt und kein Lookalike angezeigt wird (weil die Einstellungen den Spieler ausschließen, kein Lookalike für den Avatar vorhanden ist oder das Lookalike selbst noch lädt), erscheint die Ersatzfigur als Hologramm.

Trägt ein Spieler einen generischen Avatar oder konnte dessen Client die IK nicht einrichten, ersetzen andere Clients ein humanoides Lookalike oder die Ersatzfigur durch das auf die Körpergröße des Spielers skalierte generische Ersatzmodell des Spiels (siehe [Skalierung und Culling](/avatars/scaling-and-culling)). Lookalikes generischer Avatare werden unverändert verwendet. Das rote Hologramm bei einem Ladefehler wird nie ersetzt.

Wird ein Lookalike erst verfügbar, während der Avatar bereits getragen wird, wechseln andere Clients zu diesem, sobald der Server es übermittelt. Solange die Culling-Einstellungen der anderen Spieler den Avatar ausblenden, stellen deren Clients auch den Download des Avatars zurück. Das Lookalike bleibt daher sichtbar, bis sich der Avatarträger wieder in Reichweite befindet.

## Bewegungen [#how-it-moves]

In jedem Frame übernimmt das Lookalike seine Haltung aus den per Netzwerk übertragenen IK-Daten des Avatarträgers. Die humanoiden Knochen einschließlich der Finger folgen der vom empfangenden Client erhaltenen Pose. Auch die Hüfte folgt der übertragenen Pose, außer für einen kurzen Moment nach dem Wechsel des Modells auf dem Client des Avatarträgers, in dem sie in der Ruheposition bleibt. Knochen außerhalb des Humanoid-Rigs (Haare, Schwänze, Ohren, Röcke, Accessoires) bleiben in ihrer Ruhepose.

Ein Lookalike besitzt keine Blendshapes und zeigt daher keine Gesichtsausdrücke, Viseme, Lidschläge oder Augenbewegungen. Funktionen des Avatars wie Toggles, Materialanimationen, Partikel, Lichtquellen, Audio, Dynamic Bones, Magica Cloth, Constraints und Skripte sind auf dem Lookalike nicht aktiv.

Die Finger des Lookalikes übernehmen die Fingerhaltung des Avatars aus den per Netzwerk übertragenen IK-Daten. Gestenanimationen und Finger-Tracking wirken sich also auch auf dessen Finger aus, solange der empfangende Client die Fingerdaten erhält. Dazu muss sich der Avatarträger im Sichtbereich und in ausreichender Nähe befinden. Wird ein Spieler aufgrund seiner Entfernung oder seines Rangs in der Anzeigereihenfolge ausgeblendet und als Lookalike dargestellt, fordert der empfangende Client nur Körperdaten an. Die Finger folgen dann nicht mehr der Fingerhaltung des Avatars. Die zugehörige Gestenerkennung wird unter [Handgesten](/avatars/hand-gestures) beschrieben.

Die Größe des Lookalikes richtet sich nach der aktuellen Augenhöhe des Avatarträgers, sodass auch hier die universelle Skalierung greift. Lookalikes generischer Avatare sind statische Modelle, die auf die Körpergröße des Spielers skaliert werden. Während das Lookalike angezeigt wird, befindet sich das Namensschild über dessen Kopf. Die Sprach- und Blickposition folgen dem Kopf.

## Detailstufen [#detail-levels]

Welche Detailstufe angezeigt wird, hängt von der scheinbaren Größe des Lookalikes auf dem Bildschirm ab. Maßgeblich ist das Verhältnis seiner gesamten Höhe zur Bildschirmhöhe aus Sicht der nächstgelegenen Kamera, die beim Culling berücksichtigt wird (siehe [Berücksichtigte Kameras](/avatars/scaling-and-culling#cameras-that-count)).

| | PC | Android |
| --- | --- | --- |
| Höchste Detailstufe | Ab etwa 6 % der Bildschirmhöhe | Ab etwa 18 % |
| Mittlere Detailstufe | Ab etwa 2 % | Ab etwa 6 % |
| Niedrigste Detailstufe | Darunter | Darunter |
| Gleichzeitige Lookalikes auf der höchsten Detailstufe | Unbegrenzt | 20 |
| Vollständige Schattierung und Echtzeitschatten | Höchste Detailstufe | Keine |
| Zeitbudget für die Erstellung von Lookalikes pro Frame | 2 ms | 1 ms |

Das Spiel lädt zuerst die beiden niedrigeren Detailstufen und die höchste erst dann, wenn ein Lookalike auf dem Bildschirm groß genug dafür ist. Etwa 10 Sekunden, nachdem diese Detailstufe zuletzt benötigt wurde, wird sie wieder entladen. Bei Annäherung an ein Lookalike kann es daher einen Moment dauern, bis es schärfer dargestellt wird. In einer gut besuchten Instanz können einige Frames vergehen, bis neue Lookalikes erscheinen.

## Inhalts-Tags und Filter [#content-tags-and-filters]

Ein empfangender Client verwendet das Lookalike nur, wenn sämtliche Gründe für die Ausblendung des Avatars auf die folgenden Fälle beschränkt sind: Der Avatar lädt noch oder wird durch Avatar Distance Disabling ausgeblendet, die Einstellung Show Avatars for, das Limit für die Downloadgröße oder die Größe nach der Dekomprimierung, ein Filter für die Tags Flashing Effects, Screen Effects oder Jumpscare, ein inkompatibler oder noch in Verarbeitung befindlicher Upload, ein Build & Test-Avatar, eine Lookalike-Vorschau oder Force Lookalike. Zusätzlich muss die Einstellung Show Lookalikes for des empfangenden Clients den Avatarträger einschließen, sofern die Anzeige des Lookalikes nicht ausdrücklich erzwungen wurde.

Nicht jugendfreie Inhalte (ein Avatar mit dem Tag `Explicit` oder `Gore` bei deaktivierter Anzeige nicht jugendfreier Inhalte) sowie die Filter für die Tags `Explicit`, `Suggestive`, `Violence`, `Gore` und `Horror` blenden auch das Lookalike aus, sofern der Besitzer die aktuelle Lookalike-Version nicht als frei von den Inhalts-Tags des Avatars gekennzeichnet hat. Bei aktivierter Kennzeichnung ist das Lookalike auch in diesen Fällen zulässig. Ein Client, auf dem der Avatar ausdrücklich ausgeblendet wurde oder nicht geladen werden konnte, zeigt immer die Ersatzfigur.

Laut der offiziellen Lookalike-Dokumentation wird das Lookalike bei jedem blockierten Inhalts-Tag ausgeblendet. Im aktuellen Spiel-Build gilt dies für Explicit, Suggestive, Violence, Gore und Horror. Wer Flashing Effects, Screen Effects oder Jumpscare filtert, sieht weiterhin das Lookalike. Die vollständige Reihenfolge der Filterprüfungen ist unter [Inhaltsfilter](/cck/content-filtering#mature-content-and-content-tags) beschrieben.

## Einstellungen für die Anzeige [#what-players-choose]

| Einstellung | Speicherort | Wirkung |
| --- | --- | --- |
| Show Lookalikes for | Settings, Content Filters (gespeichert als `ContentFilterLookalikes`) | Nobody, Friends oder Everyone (Standard). Bei Friends muss der Avatarträger auf der eigenen Freundesliste stehen. Alle ausgeschlossenen Spieler werden in den Situationen, in denen ihr Lookalike erscheinen würde, als Ersatzfigur dargestellt. Änderungen an dieser Einstellung oder an der Freundesliste wirken sich sofort auf alle Spieler in der Instanz aus. |
| Avatar Visibility | Quick Menu, auf der Seite des Spielers | Force Hide, Force Lookalike, Use Content Filter (Standard) oder Force Show. |
| Self Moderation für einen Avatar | Self-Moderation-Einstellung des Avatars | Bietet dieselbe Auswahl für Lookalikes, die dann für alle Träger dieses Avatars gilt. Eine Einstellung für einen bestimmten Spieler hat Vorrang vor einer Einstellung für den Avatar. |
| Avatar Distance Disabling | Settings, Content Filters | Auf diese Weise ausgeblendete Avatare werden als Lookalikes dargestellt. Bei neuen Einstellungen ist die Funktion für eine Entfernung von 25 m aktiviert und gilt auch für Freunde (siehe [Skalierung und Culling](/avatars/scaling-and-culling#why-an-avatar-gets-culled)). |
| Highlight Players As Capsule | Spielereinstellung (`GeneralPlayerHighlightCapsule`, standardmäßig aus, auf Android immer an) | Beim Zeigen auf einen Spieler wird eine Kapsel anstelle seines Avatars hervorgehoben. Bei Spielern, die als Lookalike oder Ersatzfigur dargestellt werden, wird stets die Kapsel hervorgehoben. |

Force Lookalike zeigt immer das Lookalike des jeweiligen Spielers mit dem Status Lookalike an. Das gilt auch dann, wenn Show Lookalikes for den Spieler ausschließt. Sein Avatar wird auf diesem Client nie heruntergeladen. Die einzige Ausnahme sind nicht jugendfreie Inhalte. Trägt der Avatar den Tag `Explicit` oder `Gore` und ist die Anzeige nicht jugendfreier Inhalte deaktiviert, lautet der Status Mature. In diesem Fall ist das Lookalike nur sichtbar, wenn der Besitzer die erstellte Version als frei von den Inhalts-Tags des Avatars gekennzeichnet hat und Show Lookalikes for den Avatarträger einschließt. Andernfalls erscheint die Ersatzfigur. Force Hide zeigt die Ersatzfigur mit dem Status Self Moderation an. Bei Force Show erscheint der Status Shown, sobald der Avatar geladen ist.

## Status am Namensschild [#the-nameplate-status]

Der Grund für die Ausblendung eines Avatars und sein Ladefortschritt erscheinen als kurze Statuszeile am Namensschild des Spielers. Diese Zeile ist nur sichtbar, wenn auch das Namensschild angezeigt wird. Dazu muss sich der Spieler im Sichtbereich und innerhalb von 25 m befinden. Bei geladenen, aufgrund der Entfernung ausgeblendeten Avataren erscheint kein Status, außer wenn ihre Anzeige mit Force Show erzwungen wurde (Shown) oder das stattdessen angezeigte Lookalike noch lädt (Loading). Die folgenden Texte entsprechen der Anzeige im Spiel.

| Status | Bedeutung |
| --- | --- |
| Queued | Der Avatar wartet in der Download-Warteschlange oder darauf, dass der Spieler wieder in Reichweite kommt. |
| Downloading N% | Der Avatar wird heruntergeladen. |
| Loading | Der Avatar wurde heruntergeladen und wird vorbereitet oder das stattdessen angezeigte Lookalike lädt noch. |
| Waiting for wearer | Die Kopie ist bereit und wartet darauf, dass der Client des Avatarträgers den Avatar geladen und seine Pose und Avatar-Einstellungen übertragen hat (siehe [AAS-Synchronisierung und Profile](/avatars/aas-bookkeeping#how-values-reach-other-players)). |
| Processing | Die ChilloutVR-Server verarbeiten den Avatar noch. |
| Processing paused | Die Verarbeitung auf den Servern ist aufgrund von Wartungsarbeiten pausiert. |
| Failed to load | Das Bundle ließ sich nicht laden, die Vorbereitung schlug fehl (etwa wenn ein Lua- oder WASM-Skript seine Initialisierung nicht innerhalb von 30 Sekunden abschließen konnte), die Verarbeitung auf dem Server schlug fehl oder der Client des Avatarträgers meldete einen Ladefehler. |
| Removed | Der Avatar ist nicht mehr verfügbar. |
| Incompatible | Es gibt keine verwendbare Version für den empfangenden Client (falsche Plattform, nicht unterstützte Version, kein gültiger Schlüssel) oder der Spieler trägt einen Build & Test-Avatar oder testet sein Lookalike. |
| Download size, Decompressed size | Der Avatar überschreitet das Größenlimit für den Download oder für die dekomprimierten Daten des empfangenden Clients. |
| Mature | Der Avatar trägt den Tag `Explicit` oder `Gore` und die Anzeige nicht jugendfreier Inhalte ist auf dem empfangenden Client deaktiviert. |
| Lookalike | Auf dem empfangenden Client wurde Force Lookalike ausgewählt. |
| Self Moderation | Der empfangende Client blendet den Spieler oder den Avatar ausdrücklich aus. |
| Visibility | Die Einstellung Show Avatars for des empfangenden Clients blendet den Avatar aus. |
| Explicit, Suggestive, Flashing Effects, Screen Effects, Violence, Gore, Horror, Jumpscare | Ein auf dem empfangenden Client gefilterter Tag. |
| Shown | Auf dem empfangenden Client wurde Force Show ausgewählt und der Avatar ist geladen. |
| Not logged in | Eigenes Namensschild im Anmelderaum. |

Treffen mehrere Gründe zu, zeigt der Status den ersten davon in der Reihenfolge Self Moderation, Visibility und anschließend die Tags in der oben aufgeführten Reihenfolge an. Dabei wird ` +` angehängt, beispielsweise `Visibility +`.

## Lookalike-Einstellungen des Besitzers [#your-lookalike-settings]

Auf der Detailseite eines selbst hochgeladenen Avatars befindet sich ein Lookalike-Bereich, der bei Avataren anderer Besitzer fehlt. Der Bereich zeigt das Lookalike in seiner Ruhepose auf der höchsten Detailstufe, die das Spiel innerhalb von etwa 5 Sekunden laden konnte. Durch Ziehen lässt sich das Modell drehen. Zwei Schalter legen die Einstellungen fest, die auf den ChilloutVR-Servern für diesen Avatar gespeichert werden. Die Bezeichnungen in der folgenden Tabelle stammen aus der offiziellen Dokumentation.

| Schalter | Wirkung |
| --- | --- |
| Show my Lookalike to others | Legt fest, ob andere Spieler überhaupt das Lookalike erhalten. Bei deaktiviertem Schalter erhalten sie keines und sehen stattdessen in den entsprechenden Situationen die Ersatzfigur. |
| My Lookalike has none of my avatar's tags | Erlaubt die Anzeige des Lookalikes auch bei Spielern, die wegen nicht jugendfreier Inhalte des Avatars oder aufgrund der Tags Explicit, Suggestive, Violence, Gore oder Horror sonst die Ersatzfigur sehen würden. Die Einstellung gilt für eine bestimmte erstellte Lookalike-Version. |

Beim Speichern erscheint eine der folgenden Meldungen.

| Meldung | Bedeutung |
| --- | --- |
| Lookalike settings saved. Switch avatars or rejoin to update other players. | Gespeichert. Spieler, die sich bereits in derselben Instanz befinden, erhalten die Änderung erst nach einem Avatarwechsel oder erneutem Beitritt des Avatarträgers. |
| This lookalike was replaced. Check the new preview before confirming. | Die angezeigte Lookalike-Version wurde durch eine neuere ersetzt. Im Bereich erscheint nun die neue Version. |
| Could not save lookalike settings. | Das Speichern ist fehlgeschlagen. |
| Unable to load your lookalike settings. Try again. | Die Einstellungen konnten nicht abgerufen werden. |

Eine erneute Erstellung des Lookalikes lässt sich im Spiel selbst nicht anfordern. Wie die Server Lookalikes erstellen, wie eine Neuerstellung im Community Hub angefordert werden kann und welche Materialien bei der Erstellung zu Darstellungsproblemen führen, ist auf der offiziellen Seite [Lookalikes](https://docs.chilloutvr.net/cck/avatar/lookalikes/) beschrieben.

## Eigenes Lookalike tragen [#wearing-your-lookalike]

Über Wear Lookalike in diesem Bereich lässt sich der Avatar auf dem eigenen Client durch sein Lookalike ersetzen, um sich damit zu bewegen und es im Spiegel zu betrachten. Voraussetzung ist ein hochgeladener Avatar, der gerade getragen wird und vollständig geladen ist. Das Spiel ruft die Einstellungen erneut ab, wartet bis zu 5 Sekunden auf die höchste Detailstufe und ersetzt den Avatar anschließend durch das Lookalike mit einem Humanoid-Rig, das von der eigenen IK gesteuert wird (bei generischen Avataren wird das Lookalike als statisches Modell getragen). Dabei erscheint die Meldung „Wearing lookalike locally“.

| Meldung | Bedeutung |
| --- | --- |
| Load your regular avatar before previewing a lookalike. | Es wird kein hochgeladener Avatar getragen, er lädt noch, es wird ein Build & Test-Avatar getragen oder eine Vorschau ist bereits aktiv. |
| No owner preview is available for this avatar on this platform. | Das Spiel konnte die Lookalike-Einstellungen nicht abrufen oder für den Avatar existiert kein Lookalike auf der verwendeten Plattform. |
| The lookalike changed. Review the new bake first. | Die Lookalike-Version hat sich seit dem Öffnen des Bereichs geändert. Es wird nun die neue Version angezeigt. |
| Could not load the owner preview. | Beim Start der Vorschau ist ein Fehler aufgetreten. |
| Failed to wear the lookalike. | Die Datei konnte nicht geladen oder das Rig nicht erstellt werden. Im zweiten Fall wird der ursprüngliche Avatar erneut geladen. |

Während der Vorschau sehen andere Spieler den Avatarträger wie bei einem lokalen Test mit der Ersatzfigur in seinen Spielerfarben und dem Status Incompatible. Die Avatar-Einstellungen werden dabei nicht an andere Spieler übermittelt. Reload Avatar beendet die Vorschau, indem der zuvor getragene Avatar geladen wird. Auch ein Avatarwechsel beendet sie.

## Eigener Avatar während des Ladens [#your-own-avatar-while-it-loads]

Während der eigene Avatar heruntergeladen und geladen wird, erscheint die Ersatzfigur in den eigenen Spielerfarben als Hologramm. Ihr Humanoid-Rig wird durch die eigene IK gesteuert, und die eingestellte Körpergröße bleibt beim Modellwechsel erhalten. Am eigenen Namensschild erscheinen die Statusmeldungen Queued, Downloading N% und Loading. Kann der eigene Avatar nicht geladen werden oder wird er auf dem eigenen Client blockiert, erscheint, außer im Anmelderaum, stets die Ersatzfigur als rotes Hologramm. Im Anmelderaum erscheint die normale Ersatzfigur mit dem Status Not logged in. Die eigenen Größenlimits werden nie auf den eigenen Avatar angewendet.

Im Desktop-Modus behält die Ansicht während der Verwendung der Ladefigur ihren Versatz gegenüber der bisherigen Blickposition bei und geht nach dem Laden des neuen Avatars allmählich in dessen Blickposition über.

## Darstellungsmöglichkeiten eines Lookalikes [#what-a-bake-can-show]

Das Aussehen eines Lookalikes ergibt sich ausschließlich aus seiner erstellten Version mit einer Textur pro Detailstufe, die mit dem Shader des Spiels gerendert wird. Effekte, die zur Laufzeit die Shader, Blendshapes oder Animationen des Avatars benötigen, lassen sich ebenso wenig darstellen wie Partikel oder durch Skripte gerenderte Inhalte. Auch für generische Avatare werden Lookalikes erstellt, allerdings als statische Modelle.

Die Einstellung für die Inhalts-Tags wird pro erstellter Version gespeichert und gilt somit für die im Lookalike-Bereich betrachtete Version. Fehlt das Lookalike, ist es nicht verfügbar oder beschädigt, erscheint stattdessen die Ersatzfigur. Besitzt ein Avatar keine Version für die Plattform des empfangenden Clients, wird dennoch sein Lookalike angezeigt, sofern eines verfügbar ist.

## Pointer, Hervorhebung und Skripte [#pointers-highlighting-and-scripts]

Wenn ein anderer Spieler auf dem eigenen Client als Lookalike oder Ersatzfigur dargestellt wird, sind die Collider, Pointer und Kontakte seines Avatars dort nicht vorhanden. Das Spiel erzeugt diese auch für das Ersatzmodell nicht. Lediglich die Spielerkapsel bleibt erhalten. Hände und Kopf dieses Spielers können daher auf dem eigenen Client keine Trigger oder Kontakte auslösen, bis sein Avatar angezeigt wird. Die Ersatzfigur, die beim Laden des eigenen Avatars getragen wird, besitzt ein Humanoid-Rig und erhält die vom Spiel generierten Kontakte.

Skripte erhalten für einen Spieler, dessen Avatar auf dem jeweiligen Client nicht geladen ist, keinen Avatar. In WASM gibt `Player.GetWornAvatar()` den Wert `null` zurück, solange der Avatar noch lädt, auf seinen Träger wartet, blockiert oder gefiltert ist, durch Force Lookalike ersetzt wird oder nach zu langer Ausblendung entladen wurde. Bei einem Spieler, der nur aufgrund seiner Entfernung oder seines Rangs in der Anzeigereihenfolge als Lookalike dargestellt wird, liefert die Methode seinen Avatar mit inaktivem Wurzelobjekt, bis dieser entladen wird (siehe [Animator-Parameter](/avatars/animator-parameters#scripting-view)). Die Lua-Ereignisse für das Laden und Entfernen von Avataren werden nur für tatsächliche Avatare ausgelöst, nie für Lookalikes oder Ersatzfiguren. Die Blick- und Sprachposition eines anderen Spielers (in WASM `Player.GetViewPoint()` und `GetVoicePoint()`) folgen dem Kopf des Lookalikes, solange dieses angezeigt wird.

## Logzeilen [#log-lines]

Die folgenden Zeilen in `Player.log` (siehe [Spiellogs](/logs/)) geben Aufschluss darüber, warum ein Lookalike nicht angezeigt oder getragen werden konnte.

| Logzeile | Bedeutung |
| --- | --- |
| `Lookalike for avatar <id> could not be read: <reason>` | Die heruntergeladene Datei konnte nicht entschlüsselt oder gelesen werden (bei fehlgeschlagenem Download eines Lookalikes erscheint stattdessen `Unable to finish download job for lookalike/<id>`). Zu den möglichen Ursachen gehören `Not a lookalike file`, `Lookalike file is cut short`, `Lookalike file is damaged`, `Lookalike file has a broken header`, `Lookalike file has a broken level <n>` und `Lookalike file ended early`. Tritt der Fehler beim ersten Laden des Lookalikes auf, zeigt der betroffene Client die Ersatzfigur an. Tritt er später bei der höchsten Detailstufe auf, bleibt das Lookalike auf den niedrigeren Detailstufen sichtbar. |
| `Lookalike for avatar <id> could not be created: <reason>` | Die Datei wurde gelesen, aber eine Detailstufe ließ sich nicht einrichten. Es gelten dieselben Regeln. |
| `Lookalike <key> cannot be worn: its file could not be loaded` (oder `its rig could not be built`) | Wear Lookalike ist fehlgeschlagen. |
| `Lookalike of avatar <id> cannot be worn: <reason>` | Das Rig für Wear Lookalike konnte nicht erstellt werden, beispielsweise wegen `its file has no usable humanoid`. |
| `Could not display lookalike: <reason>` | Die Vorschau im Lookalike-Bereich ist fehlgeschlagen. |
| `Avatar announced for <name>: reason ..., avatar <id>, number <n>, failed job <id>` | Der Server hat einen Avatar angekündigt, dessen Verarbeitung fehlgeschlagen ist. Bei einer Fehlermeldung an den Support die Job-ID angeben. |

## Testen [#testing]

1. Die Detailseite des eigenen hochgeladenen Avatars öffnen, zum Lookalike-Bereich wechseln und die Vorschau drehen, um die erstellte Version zu prüfen.
2. Wear Lookalike auswählen, sich vor einem Spiegel bewegen und dabei die Verformung des Lookalikes betrachten.
3. Den eigenen Avatar erneut laden und anschließend einer Instanz mit einem zweiten Client oder einem Freund beitreten. Im Quick Menu des anderen Clients für den eigenen Spieler Avatar Visibility auf Force Lookalike setzen und prüfen, ob das Lookalike mit dem Status Lookalike angezeigt wird. In der Nähe des anderen Spielers Handgesten ausführen. Die Finger des Lookalikes folgen denen des Avatars, während sich das Gesicht nicht bewegt.
4. Falls der Avatar Inhalts-Tags besitzt, die Darstellung mit einem Benutzerkonto prüfen, das diese Tags filtert, jeweils vor und nach dem Ändern des Schalters für die Inhalts-Tags. Andere Spieler erhalten die gespeicherte Änderung erst nach einem Avatarwechsel oder erneutem Beitritt des Avatarträgers.
5. Avatar Visibility wieder auf Use Content Filter setzen.

## Verwandte Themen [#related]

[Skalierung und Culling](/avatars/scaling-and-culling) behandelt die entfernungsabhängige Ausblendung und generische Avatare, [Inhaltsfilter](/cck/content-filtering) die Filter und die Reihenfolge ihrer Prüfung und [Test- und Performance-Werkzeuge](/cck/testing-and-performance#local-test-avatars-and-other-players) die Darstellung bei anderen Spielern während lokaler Tests.
