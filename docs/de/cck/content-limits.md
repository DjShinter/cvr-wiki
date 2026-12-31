---
title: "Inhaltsgrenzen"
description: "Alle festen Grenzwerte, die der aktuelle Spiel-Build beim Laden von Avataren, Props und Welten anwendet, und die Folgen ihrer Überschreitung."
tags: [cck, avatars, props, worlds, limits, reference]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "1c1a7abab867"
---

Bevor ein Avatar, Prop oder eine Welt erscheint, entfernt das Spiel unzulässige Komponenten und wendet feste Obergrenzen an. Die folgende Übersicht führt diese je Inhaltstyp auf, damit sich die Grenzen bereits bei der Erstellung berücksichtigen lassen und der Inhalt auch außerhalb des Editors funktioniert.

Die Angaben wurden anhand des öffentlichen Builds 27800784 (31. Dezember 2026) überprüft. Die Angaben zum Skriptstart beziehen sich auf den Skripting-Build (public-scripting, Build 27800895). Welche Komponenten grundsätzlich verwendet werden dürfen, ist unter [Zulässige Komponenten](/cck/allowed-components) aufgeführt.

## Anwendung der Grenzen [#how-limits-are-applied]

Das Spiel prüft sämtliche Komponenten unter dem Wurzelobjekt des Inhalts, einschließlich inaktiver Objekte, in der von Unitys `GetComponentsInChildren` gelieferten Reihenfolge (Tiefensuche in Hierarchiereihenfolge). Besteht eine Komponente eine Prüfung nicht, werden auch alle Komponenten auf demselben GameObject entfernt, die sie über `[RequireComponent]` voraussetzen. Sobald eine Höchstzahl erreicht ist, bleiben die zuerst durchlaufenen Komponenten erhalten, während die übrigen entfallen. So kann beispielsweise eine Quelle an einem tiefer liegenden oder später geprüften untergeordneten Objekt verschwinden.

Höchstzahlen gelten beim Spawnen für jede Kopie eines Avatars oder Props auf jedem Client. Damit gelten für alle Kopien dieselben Grenzwerte. Das Entfernen von Komponenten wird dem Spieler nicht angezeigt. Welche Komponenten entfallen sind, lässt sich im Log nachlesen, wenn unter Content Filter in den Experimental-Einstellungen die Option Enable Verbose Logging aktiviert ist. Der Abschnitt [Entfernte Komponenten ermitteln](/cck/allowed-components#finding-out-what-was-removed) beschreibt dieses Vorgehen.

## Avatare [#avatars]

| Grenze | Wert | Folge bei Überschreitung |
|-------|-------|----------------------|
| Audioquellen | 100 pro Avatar | Ab der 101. `AudioSource` werden alle weiteren entfernt. |
| Audiofilter | 100 pro Avatar | Gezählt werden die sechs Audiofilter-Komponenten von Unity sowie `SteamAudioSource`. Überschüssige Komponenten werden entfernt. |
| Aktive Pointer und Trigger | 256 am eigenen Avatar, 64 an Avataren anderer Spieler | Der älteste registrierte Kontakt dieses Avatars wird abgemeldet, um Platz für den neuen zu schaffen. Siehe [Pointer und Trigger](#pointers-and-triggers). |
| Kameras | Target Texture erforderlich | Kameras ohne Zieltextur werden entfernt. Depth wird auf den Bereich von 1 bis 99 begrenzt. |
| `RectTransform` | Nicht zulässig | Das gesamte GameObject einschließlich aller untergeordneten Objekte wird gelöscht, da der Filter einen unzulässigen Transform durch Löschen seines GameObjects entfernt. |
| Layer | Vom Spiel vorgegeben | Alle Objekte des eigenen Avatars werden auf Layer 8 (PlayerLocal) verschoben, bei Avataren anderer Spieler auf Layer 10 (PlayerNetwork). |
| Tags | Zurückgesetzt | Jedes GameObject erhält den Tag `Untagged`. |
| Renderer-Sortierung | Standard-Sortier-Layer, Sortierreihenfolge höchstens 1 | `sortingLayerID` wird zurückgesetzt und `sortingOrder` auf höchstens 1 begrenzt. |
| Collider ohne Trigger-Funktion | Unter dem Hüftknochen am eigenen Avatar | Werden entfernt. Verbleibende Collider erhalten einen kinematischen `Rigidbody`, falls keiner vorhanden ist. Trigger-Collider am eigenen Avatar sind von dieser Regel ausgenommen. |
| Partikelkollision | Keine Kollision mit Layer 2 (Ignore Raycast) | Der Layer wird aus `collidesWith` entfernt und `colliderForce` auf 1.000.000 begrenzt. |
| Skriptstart | 30 Sekunden | Im Skripting-Build muss die Einrichtung der Lua- und WASM-Skripte am Avatar binnen 30 Sekunden abgeschlossen sein. Andernfalls schlägt das Laden des Avatars auf dem betreffenden Client fehl und im Log erscheint `Async tasks of ... did not finish in 30 seconds`. Andere Spieler sehen dann die Ersatzfigur als rotes Hologramm mit dem Status Failed to load am Namensschild. Auf dem eigenen Client trägt der betroffene Spieler selbst die rote Ersatzfigur. Auch eine Ausnahme bei der Einrichtung eines Lua-Skripts führt zum Fehlschlagen des Ladevorgangs. Ein Einrichtungsfehler bei WASM wird lediglich im Log erfasst und der Avatar wird mit gestoppten WASM-Skripten geladen. |
| Synchronisierte Parameter | 3200 Bit | Parameter außerhalb des Budgets bleiben ohne Warnung lokal. Siehe [AAS-Synchronisierung](/avatars/aas-bookkeeping/). |

Komponenten, die ausschließlich am lokalen Avatar zulässig sind, beispielsweise [FPR Exclusion](/cck/components/fpr-exclusion) und [CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger), entfernt das Spiel aus den für andere Spieler sichtbaren Kopien.

## Props [#props]

| Grenze | Wert | Folge bei Überschreitung |
|-------|-------|----------------------|
| Audioquellen | 100 pro Prop | Überschüssige `AudioSource`-Komponenten werden entfernt. |
| Audiofilter | 100 pro Prop | Dieselbe Zählweise wie bei Avataren. |
| Videoplayer | 1 pro Prop | Nur der erste [CVR Video Player](/cck/components/cvr-video-player) bleibt erhalten. |
| Aktive Pointer und Trigger | 64 pro Prop | Der älteste registrierte Kontakt des Props wird abgemeldet. |
| Canvases | Nur World Space | Ein `Canvas` im Modus Screen Space Overlay oder Screen Space Camera wird gemeinsam mit seinem GameObject und dessen untergeordneten Objekten gelöscht. |
| Kameras | Target Texture erforderlich | Kameras ohne Zieltextur werden entfernt. Depth wird auf den Bereich von 1 bis 99 begrenzt. |
| Layer | 0, 1, 2, 4, 5, 6, 7, 11 und 12 | Alle anderen Layer werden durch Layer 0 (Default) ersetzt. |
| Tags | Zurückgesetzt | Jedes GameObject erhält den Tag `Untagged`. |
| Renderer-Sortierung | Standard-Sortier-Layer, Sortierreihenfolge höchstens 1 | Wie bei Avataren. |
| Verschachtelte Wurzelkomponenten | Nicht zulässig | Die Komponente [CVR Spawnable](/cck/components/cvr-spawnable) am Wurzelobjekt definiert das Prop selbst. Eine zusätzliche Komponente vom Typ `CVRSpawnable` oder `CVRAvatar` innerhalb des Props wird entfernt. |
| [CVR Interactable](/cck/components/cvr-interactable) | Nur Prop-Trigger | Trigger außerhalb der für Props vorgesehenen Liste werden entfernt, sämtliche Aktionen werden auf Local Not Networked gesetzt und Operationen vom Typ Spawn Object entfallen. |
| Lua-Skripte mit Local Only | Nur beim Spieler, der das Prop gespawnt hat | Ein [CVR Lua Client Behaviour](/cck/components/cvr-lua-client-behaviour) mit aktiviertem Local Only wird für alle anderen Spieler entfernt. |
| Partikelkollision | Wie bei Avataren | Layer 2 wird ausgeschlossen und `colliderForce` auf 1.000.000 begrenzt. |
| Skriptstart | 30 Sekunden | Es gilt dieselbe Regel wie bei Avataren, mit einer Prüfung auf jedem Client. Tritt der Fehler auf dem Client des Spielers auf, der das Prop gespawnt hat, erscheint dort im HUD Prop Failed to Load mit dem Grund Async Error und das Prop wird für alle Spieler gelöscht. Auf dem Client eines anderen Spielers erscheint das Prop lediglich nicht, ohne dass jemand eine Meldung erhält. In der Prop-Liste des Quick Menu wird es als `Prop failed to load` gekennzeichnet, sobald die Liste alle bekannten Props anstelle nur der gespawnten anzeigt. |
| Synchronisierungswerte und Sub-Syncs | 160 Byte, höchstens 160 Einträge pro Liste | Zuerst werden die Synchronisierungswerte gezählt, danach die Sub-Syncs. Ab dem ersten Eintrag, der das Budget überschreitet, werden keine weiteren Einträge synchronisiert. Im Log erscheint `<prop name> is over the sync limit, only the first <n> of its <total> sync values will sync` (beziehungsweise die entsprechende Meldung für Sub-Syncs). Eine Liste mit mehr als 160 Einträgen wird vollständig verworfen. Siehe [CVR Spawnable](/cck/components/cvr-spawnable). |

Zulässig sind die Layer Default (0), TransparentFX (1), Ignore Raycast (2), Water (4), UI (5), PassPlayer (6), BlockPlayer (7), MirrorReflection (11) und CameraOnly (12).

## Welten [#worlds]

| Grenze | Wert | Folge bei Überschreitung |
|-------|-------|----------------------|
| Audioquellen, Audiofilter und Videoplayer | Keine Obergrenze | Für Welten gelten keine Höchstzahlen dieser Komponenten. |
| Aktive Pointer und Trigger | Verbleibende Kapazität von 4096 | Für Welten gilt keine eigene Obergrenze. Sie teilen sich die Gesamtkapazität der Szene mit allen Avataren und Props. |
| Reservierte Layer | 9, 13, 14 und 15 | Objekte auf PlayerClone (9), den beiden reservierten CVR-Layern (13, 14) oder UIInternal (15) werden auf Layer 0 verschoben. Dies gilt auch für Baum-Prefabs auf einem `Terrain`. |
| Tags | Zurückgesetzt | Jedes GameObject erhält den Tag `Untagged`. |
| Kameras | Depth 1 bis 99 | Depth wird begrenzt. Kameras ohne Target Texture bleiben erhalten, werden jedoch deaktiviert. |
| `CVRWorld` | Genau eine Komponente erforderlich | Fehlt in der Szene ein [CVR World](/cck/components/cvr-world), schlägt der Ladevorgang fehl. Im Log erscheint `The world scene has no CVRWorld!`. |
| [Game Instance Controller](/cck/components/game-instance-controller) | 5 pro Welt mit jeweils 16 Teams | Ein Controller mit mehr als 16 Teams wird beim Laden der Welt entfernt. Sind bereits fünf Controller registriert, ignoriert das Spiel weitere und protokolliert `Ignoring game instance controller <id>, the world already has 5`. |
| LOD Bias | 2 bei 60 Grad Sichtfeld | Wird bei jedem Laden der Welt als `2 * tan(fov / 2) / tan(30)` gesetzt und dadurch an das Sichtfeld der aktiven Kamera angepasst. |
| Downloadgröße und entpackte Größe | Nicht angewendet | Die Größenlimits der Betrachter gelten ausschließlich für Avatare und Props. |

## Einmalige Geräusche [#one-shot-sounds]

[CVR Particle Sound](/cck/components/cvr-particle-sound) und [Gun Controller](/cck/components/gun-controller) geben ihre Clips als einmalige Geräusche wieder. Das Spiel begrenzt pro Kategorie die Anzahl gleichzeitig abgespielter Geräusche dieser Art über alle geladenen Inhalte hinweg.

| Kategorie | Gleichzeitige Geräusche |
|----------|----------------|
| Avatare | 10 |
| Props | 25 |
| Welten | 50 |

Ist die Kapazität einer Kategorie ausgeschöpft, sucht das Spiel innerhalb dieser Kategorie nach einem anderen Inhalt (Avatar, Prop oder Welt), der mehr Plätze für einmalige Geräusche belegt, als der anfordernde Inhalt einschließlich des neuen Geräuschs belegen würde. Wird ein solcher Inhalt gefunden, beendet das Spiel das älteste Geräusch des Inhalts mit den meisten belegten Plätzen und spielt das neue ab. Andernfalls entfällt das neue Geräusch. Auch Geräusche, deren Wiedergabe sich aufgrund der Schallgeschwindigkeit verzögert, belegen bereits einen Platz. Ein Platz wird freigegeben, sobald das Geräusch nicht mehr abgespielt wird oder seit dem vorgesehenen Wiedergabebeginn die Cliplänge geteilt durch den Absolutbetrag der Tonhöhe (mindestens 0,1) zuzüglich einer Sekunde verstrichen ist, je nachdem, was zuerst eintritt. Wird die Partikelgeräusch- oder Waffenkomponente zerstört, die das Geräusch gestartet hat, endet dessen Wiedergabe.

Ein einzelner Avatar kann somit die anderen nicht dauerhaft von allen Plätzen ausschließen. Jeder Client spielt aber gleichzeitig höchstens zehn einmalige Avatar-Geräusche ab, deren Plätze sich alle geladenen Avatare teilen. Kurze Clips und zeitlich verteilte Auslösungen helfen zu vermeiden, dass Geräusche vorzeitig abbrechen oder gar nicht hörbar sind.

## Pointer und Trigger [#pointers-and-triggers]

[CVR Pointer](/cck/components/cvr-pointer) und die Trigger-Komponenten verwenden keine Unity-Collider mehr. Das Spiel erfasst alle aktivierten Pointer und Trigger in einem eigenen Kontaktsystem mit festen Kapazitätsgrenzen.

| Grenze | Wert | Folge bei Überschreitung |
|-------|-------|----------------------|
| Kontakte in der Szene | 4096 | Ist die Kapazität der Szene ausgeschöpft, werden neu aktivierte Pointer und Trigger nicht registriert. |
| Eigener Avatar | 256 | Beim Aktivieren eines weiteren Kontakts wird der älteste registrierte Kontakt des Avatars abgemeldet. |
| Avatare anderer Spieler | Je 64 | Kontakte werden auf dieselbe Weise abgemeldet. |
| Je Prop | 64 | Kontakte werden auf dieselbe Weise abgemeldet. |
| Welt | Keine eigene Obergrenze | Es gilt nur die Gesamtkapazität von 4096 Kontakten. |
| Automatisch vom Spiel hinzugefügte Spieler-Pointer | Zählen nicht zur Obergrenze pro Avatar | Die automatisch hinzugefügten Pointer Head, Hand, Finger, Foot, Torso und Mouth sind dem Spieler zugeordnet. Sie zählen daher zur Gesamtgrenze von 4096, aber nicht zu den 256 beziehungsweise 64 Kontakten pro Avatar. |
| Typen pro Trigger | 16 | Nur die ersten 16 Einträge der zulässigen Typen eines Triggers werden verwendet. Ist eine Liste zulässiger Pointer vorhanden, ersetzt sie die Typenliste und wird ebenfalls auf 16 Einträge begrenzt. |
| Partikel-Pointer | Je 2 Kontakte | Ein Pointer an einem Particle System berührt Trigger mit höchstens zwei Partikeln gleichzeitig. Aus jedem Enter-Trigger-Ereignis des Partikelsystems werden höchstens zwei Partikel übernommen. An ihrer jeweiligen Position wird eine Kugel platziert, deren Größe sich aus der Partikelgröße multipliziert mit Radius Scale des Trigger-Moduls ergibt. Jede Kugel bleibt zehn Frames lang aktiv. |
| Geprüfte Überlappungen | 512 pro Frame | Das Spiel prüft pro Frame höchstens 512 Überlappungen von Pointern und Triggern in der gesamten Szene. Bereits bestehende Berührungen behalten ihren Platz. Neue Überlappungen oberhalb der Grenze werden in diesem Frame nicht erfasst. |

Es zählen nur aktivierte Kontakte. Ein abgemeldeter Pointer bleibt unregistriert, bis sein GameObject oder seine Komponente deaktiviert und erneut aktiviert wird. Tags werden in Kleinschreibung verglichen, sodass `Hand` und `hand` übereinstimmen.

## Rendering und Texturen [#rendering-and-textures]

| Einstellung | Wert | Wirkung |
|---------|-------|--------|
| Skin-Gewichte | 4 Knochen pro Vertex | Beide mitgelieferten Qualitätsstufen des Spiels (Low PC und High PC) verwenden vier Skin-Gewichte. Ab dem fünften Gewicht entfallen alle weiteren. |
| Mipmap-Streaming | Standardmäßig aktiviert | Das Texturbudget entspricht 80 Prozent des Grafikkartenspeichers in MB. Ergibt das weniger als 2048 MB, wird das Streaming deaktiviert. Spieler können es in den experimentellen Einstellungen ausschalten. |
| Absenkung der Mipmap-Stufe | Höchstens 2 | Die Qualitätseinstellungen des Spiels erlauben dem Streaming-System, die Texturauflösung um höchstens zwei Mip-Stufen zu reduzieren. |
| Render Queue der Namensschilder | 3010 | Namensschildtexte, Statusanzeigen und Chatblasen werden in Render Queue 3010 gezeichnet. Materialien mit einer höheren Queue werden danach gezeichnet und können sie verdecken. |
| Kamera-Depth | 1 bis 99 | Gilt für Kameras aller Inhaltstypen. |

Mipmap-Streaming betrifft ausschließlich Texturen, bei deren Import Streaming Mipmaps aktiviert war. Die Skin-Gewichte und die Reduzierung der Mipmap-Stufe ergeben sich aus den Qualitätseinstellungen des Spiels und werden nicht per Skript festgelegt.

## Spielerskalierung und Weltgrenzen [#player-scaling-and-world-bounds]

| Grenze | Wert | Folge bei Überschreitung |
|-------|-------|----------------------|
| Selbst festgelegte Avatarhöhe | 0,2 m bis 5 m | Die Skalierung per Geste und Menü wird auf diesen Bereich begrenzt. |
| Avatarhöhe aus anderen Quellen | 0,01 m bis 10.000 m | Per OSC oder vom Spiel selbst gesetzte Höhen werden auf diesen Bereich begrenzt. |
| Entfernung vom Weltursprung | 50.000 m | Teleports und Bewegungen mit einem Ziel jenseits dieser Grenze werden abgelehnt. Der Versuch, auf einem Sitz außerhalb der Grenze Platz zu nehmen, bleibt wirkungslos. Überschreitet ein Spieler die Grenze dennoch, wird er respawnt. |

Die Respawn-Höhe wird gesondert geprüft, wie unter [CVR World](/cck/components/cvr-world) beschrieben.

## Vom Betrachter festgelegte Grenzen [#limits-viewers-set]

Je nach Einstellungen des Betrachters können weitere Komponenten entfernt werden. Jeder Spieler kann in seinen Inhaltsfiltern getrennt für Freunde und alle anderen Spieler festlegen, ob Kategorien wie Audio, Audiofilter, Audio mit großer Reichweite, Partikel, Kameras, Lichter, Collider, Dynamic Bones, Skripte oder benutzerdefinierte Shader aus Avataren und Props entfernt werden. Welche Kategorie auf welche Komponente zutrifft, steht unter [Zulässige Komponenten](/cck/allowed-components). Die Kategorie für Audio mit großer Reichweite entfernt keine Komponenten, sondern kennzeichnet Audio von Avataren und Props als Audio mit kurzer Reichweite, wie unter [Inhaltsfilter](/cck/content-filtering#audio) beschrieben.

Zudem verfügt jeder Spieler über zwei getrennt für Avatare und Props einstellbare Größenlimits: die Downloadgröße mit standardmäßig 200 MB und die entpackte Größe mit standardmäßig 500 MB. Die Downloadgröße entspricht der Dateigröße. Die entpackte Größe ist der von den ChilloutVR-Servern für den Upload gemeldete Wert, den die Versionshinweise zu 2026.6.0 als geschätzten Speicherbedarf beschreiben. Das Spiel prüft zuerst die Downloadgröße. Bei einem Upload ohne Angabe der entpackten Größe gilt die zweite Prüfung stets als bestanden. Der Wert 0 deaktiviert das jeweilige Limit. Wurde bereits in der früheren Einstellung für ein einzelnes Größenlimit (Max Avatar Size oder Max Prop Size) ein Wert festgelegt, wird dieser als Limit für die Downloadgröße übernommen. Für alle anderen Spieler beträgt das anfängliche Limit der Downloadgröße 200 MB, für die entpackte Größe bei allen Spielern 500 MB.

Der eigene Avatar ist einschließlich Build & Test-Avataren von den eigenen Größenlimits ausgenommen. Dasselbe gilt für Avatare und Props, deren Anzeige der jeweilige Spieler in Self Moderation erzwingt. Für Welten gelten keine Größenlimits.

Überschreitet ein Avatar eines dieser Limits beim Betrachter, lädt dessen Client den Avatar nicht herunter. Der Betrachter sieht stattdessen das [Lookalike](/avatars/lookalikes), falls eines vorhanden und die Anzeige von Lookalikes für den betreffenden Avatarträger aktiviert ist, andernfalls die Ersatzfigur. Am Namensschild des Avatarträgers erscheint der Status Download size oder Decompressed size. Welches Limit den Ladevorgang verhindert hat, lässt sich im Log des Betrachters anhand von `Blocked download for <avatar id> - MaxDownloadSize` (oder `MaxDecompressedSize`) ermitteln.

Ein Prop oberhalb eines Limits wird auf dem betreffenden Client nicht gespawnt. Sobald die Prop-Liste im Quick Menu alle bekannten Props anstelle nur der gespawnten anzeigt, erscheint dort die Kennzeichnung `Prop was filtered: Blocked by Download Size` (oder `Blocked by Decompressed Size`). Eigene Props unterliegen den eigenen Limits, solange deren Filterung aktiviert ist (`PlayerLocalPropFiltering`, standardmäßig aktiv). Die Spawn-Anfrage enthält dann die eigenen Größenlimits für Props. Bei einer Überschreitung wird sie mit der HUD-Meldung Prop spawn refused und dem Hinweis „Over your max download size“ oder „Over your max decompressed size“ abgelehnt. Ein eigenes Prop, das dennoch oberhalb eines Limits ankommt, wird entfernt. Im HUD erscheint Your prop was removed mit dem Grund Blocked by Download Size oder Blocked by Decompressed Size. Ist diese Einstellung deaktiviert, sind eigene Props von beiden Größenlimits ausgenommen.

Die experimentelle Option Advanced Safety legt zusätzliche Obergrenzen für Avatare und Props fest. Sie ist standardmäßig deaktiviert und wird nur dann auch auf Freunde angewendet, wenn der Spieler dies ausdrücklich aktiviert. Es gelten folgende Standardwerte.

| Grenze in Advanced Safety | Standardwert |
|-----------------------|---------|
| Transforms | 3000 |
| Hierarchietiefe | 50 |
| Audioquellen | 128 |
| Rigidbodies | 32 |
| Constraints | 512 |
| Collider | 256 |
| Animatoren | 64 |
| Lichter (ohne Lichter mit Not Important) | 2 |
| Partikel | 1.000.000 |
| Partikelbänder | 10.000 |
| Meshes | 100 |
| Polygone | 2.000.000 |
| Projektoren | 20 |

Bei aktiviertem Advanced Safety begrenzt das Spiel außerdem Partikelstöße auf 10.000, Partikel-Kollisionsformen auf 256, Polygone von Mesh-Partikeln auf 100.000, Materialien auf 750 und Spring-Joint-Werte auf 512.000. Komponenten auf aktiven und in der Hierarchie höher liegenden Objekten bleiben bevorzugt erhalten, die übrigen werden entfernt.

## Grenzen aus älteren Versionshinweisen [#limits-from-older-release-notes]

Einige in früheren Versionen angekündigte Grenzen gelten im aktuellen Build nicht mehr. Die Obergrenze von 1000 Renderern pro Avatar oder Prop (2025r181) ist entfallen. Der aktuelle Spiel-Build begrenzt Renderer ausschließlich über die oben aufgeführten optionalen Advanced-Safety-Grenzen. Auch die RectMask2D-Regel für Props (eine pro Prop mit höchstens 250 untergeordneten Renderern, aus 2022r170) ist entfallen. `RectMask2D` ist für Props und Welten zulässig. Die in 2026r181 angekündigte Obergrenze von 256 Pointern pro Avatar gilt ausschließlich für den eigenen Avatar, bei anderen Spielern sind es 64.

## Verwandte Themen [#related]

Unter [Zulässige Komponenten](/cck/allowed-components) ist aufgeführt, welche Komponenten grundsätzlich erhalten bleiben. [Inhaltsfilter](/cck/content-filtering) beschreibt die Filtereinstellungen der Spieler und [WASM-Grenzen](/wasm/limits) die Budgets für Skripte.
