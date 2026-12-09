---
title: "Inhaltsgrenzen"
description: "Feste Grenzen, die der aktuelle Spiel-Build beim Laden von Avataren, Props und Welten durchsetzt, mit Grenzwerten und den Folgen einer Überschreitung."
tags: [cck, avatars, props, worlds, limits, reference]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "42c587c92313"
---

Bevor ein Avatar, Prop oder eine Welt erscheint, entfernt das Spiel über einen Inhaltsfilter unzulässige Komponenten und setzt feste Grenzen durch. Die folgende Übersicht nennt die Grenzen pro Inhaltstyp, damit Projekte bereits im Editor darauf ausgelegt werden können.

Die Angaben wurden mit der stabilen Version 2026.4.0 (public, Build 27217636) und dem zugehörigen Skripting-Build (public-scripting, Build 27217775) abgeglichen. Welche Komponenten grundsätzlich zulässig sind, steht unter [Zulässige Komponenten](/cck/allowed-components).

## Anwendung der Grenzen durch den Filter [#how-the-filter-applies-limits]

Der Filter (`ABI_RC.Core.Util.ContentFiltering.ContentFilter`) durchläuft alle Komponenten unter dem Wurzelobjekt des Inhalts in der Reihenfolge von Unitys `GetComponentsInChildren`, einschließlich inaktiver Objekte. Besteht eine Komponente eine Prüfung nicht, wird sie zusammen mit allen Komponenten desselben GameObjects zerstört, die sie über `[RequireComponent]` voraussetzen. Bei einer Höchstzahl bleiben die ersten Komponenten in dieser Reihenfolge erhalten. Spätere Komponenten entfallen, etwa eine Audioquelle an einem tiefer liegenden oder später durchlaufenen Kindobjekt.

Avatare und Props werden zweimal gefiltert, bei der Vorbereitung des Bundle-Prefabs und erneut je erzeugter Kopie. Bei Welten laufen beide Durchgänge zusammen beim Laden der Szene. Das Anlegen von Materialinstanzen und die Prüfung der Höchstzahlen je Kopie verteilen sich auf mehrere Frames. Alle laufenden Ladevorgänge teilen sich dafür 3 ms pro Frame. Bei aktivierter ausführlicher Protokollierung des experimentellen Inhaltsfilters hält das Spiel jede zerstörte Komponente mit dem jeweiligen Grund fest. So lässt sich schnell ermitteln, warum eine Komponente im Spiel fehlt.

## Avatare [#avatars]

| Grenze | Wert | Folge bei Überschreitung |
|-------|-------|----------------------|
| Audioquellen | 100 je Avatar | Die 101. `AudioSource` und alle weiteren werden entfernt. |
| Audiofilter | 100 je Avatar | Gezählt werden die sechs Unity-Audiofilter und `SteamAudioSource`. Weitere werden entfernt. |
| Aktive Pointer und Trigger | 256 am eigenen Avatar, 64 an Avataren anderer Spieler | Der älteste registrierte Kontakt an diesem Avatar wird abgemeldet. Siehe [Pointer und Trigger](#pointers-and-triggers). |
| Kameras | Target Texture erforderlich | Kameras ohne Zieltextur werden entfernt. Depth wird auf 1 bis 99 begrenzt. |
| `RectTransform` | Nicht zulässig | Das gesamte GameObject einschließlich seiner Kinder wird gelöscht, da der Filter unzulässige Transforms über das zugehörige GameObject entfernt. |
| Layer | Vom Spiel festgelegt | Alle Objekte des lokalen Avatars werden auf Layer 8 (PlayerLocal) verschoben, die anderer Avatare auf Layer 10 (PlayerNetwork). |
| Tags | Zurückgesetzt | Jedes GameObject wird auf `Untagged` gesetzt. |
| Renderer-Sortierung | Standard-Sortierlayer, Sortierreihenfolge höchstens 1 | `sortingLayerID` wird zurückgesetzt und `sortingOrder` auf 1 begrenzt. |
| Collider ohne Trigger-Funktion | Unter dem Hüftknochen am lokalen Avatar | Collider in diesem Bereich werden entfernt. Verbleibende Collider erhalten einen kinematischen `Rigidbody`, sofern noch keiner vorhanden ist. Trigger-Collider am lokalen Avatar sind von dieser Regel ausgenommen. |
| Partikelkollision | Keine Kollision mit Layer 2 (Ignore Raycast) | Der Layer wird aus `collidesWith` entfernt und `colliderForce` auf 1.000.000 begrenzt. |
| Skriptstart | 30 Sekunden | Im Skripting-Build müssen die Lua-Skripte am Avatar innerhalb von `ContentLoadMeta.TaskTimeoutSeconds` starten. Andernfalls schlägt das Laden des Avatars mit „Async Error“ fehl. |

Komponenten, die nur am lokalen Avatar zulässig sind, etwa [FPR Exclusion](/cck/components/fpr-exclusion) und [CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger), werden aus den Kopien für andere Spieler entfernt.

## Props [#props]

| Grenze | Wert | Folge bei Überschreitung |
|-------|-------|----------------------|
| Audioquellen | 100 je Prop | Weitere `AudioSource`-Komponenten werden entfernt. |
| Audiofilter | 100 je Prop | Es gilt dieselbe Zählweise wie bei Avataren. |
| Videoplayer | 1 je Prop | Nur der erste [CVR Video Player](/cck/components/cvr-video-player) bleibt erhalten. |
| Aktive Pointer und Trigger | 64 je Prop | Der älteste registrierte Kontakt an diesem Prop wird abgemeldet. |
| Canvases | Nur World Space | Ein `Canvas` im Modus Screen Space Overlay oder Screen Space Camera wird mit seinem GameObject und allen Kindern gelöscht. |
| Kameras | Target Texture erforderlich | Kameras ohne Zieltextur werden entfernt. Depth wird auf 1 bis 99 begrenzt. |
| Layer | 0, 1, 2, 4, 5, 6, 7, 11 und 12 | Alle anderen Layer werden auf 0 (Default) gesetzt. |
| Tags | Zurückgesetzt | Jedes GameObject wird auf `Untagged` gesetzt. |
| Renderer-Sortierung | Standard-Sortierlayer, Sortierreihenfolge höchstens 1 | Wie bei Avataren. |
| Verschachtelte Wurzelkomponenten | Nicht zulässig | Der [CVR Spawnable](/cck/components/cvr-spawnable) am Wurzelobjekt definiert das Prop. Weitere `CVRSpawnable`-Komponenten oder ein `CVRAvatar` innerhalb des Props werden entfernt. |
| [CVR Interactable](/cck/components/cvr-interactable) | Nur Prop-Trigger | Trigger außerhalb der Prop-Liste werden entfernt. Jede Aktion wird auf Local Not Networked gesetzt und Operationen vom Typ Spawn Object werden entfernt. |
| Lokale Lua-Skripte | Nur beim Spieler, der das Prop gespawnt hat | Ein `CVRLuaClientBehaviour` mit aktivem Local Only wird auf allen anderen Clients entfernt. |
| Partikelkollision | Wie bei Avataren | Layer 2 wird entfernt und `colliderForce` auf 1.000.000 begrenzt. |
| Skriptstart | 30 Sekunden | Wie bei Avataren schlägt das Laden mit „Async Error“ fehl. |

Zulässig sind die Layer Default (0), TransparentFX (1), Ignore Raycast (2), Water (4), UI (5), PassPlayer (6), BlockPlayer (7), MirrorReflection (11) und CameraOnly (12).

## Welten [#worlds]

| Grenze | Wert | Folge bei Überschreitung |
|-------|-------|----------------------|
| Audioquellen, Audiofilter und Videoplayer | Keine Höchstzahl | Das Weltprofil legt keine Höchstzahlen fest. |
| Aktive Pointer und Trigger | Verbleibende Kapazität von 4096 | Welten haben keine eigene Obergrenze. Sie teilen sich die Gesamtkapazität der Szene mit allen Avataren und Props. |
| Reservierte Layer | 9, 13, 14 und 15 | Objekte auf PlayerClone (9), den beiden reservierten CVR-Layern (13, 14) oder UIInternal (15) werden nach Layer 0 verschoben. Das gilt auch für Baum-Prefabs auf einem `Terrain`. |
| Tags | Zurückgesetzt | Jedes GameObject wird auf `Untagged` gesetzt. |
| Kameras | Depth 1 bis 99 | Depth wird begrenzt. Eine Kamera ohne Target Texture bleibt erhalten, wird aber deaktiviert. |
| `CVRWorld` | Genau eine Komponente erforderlich | Ohne [CVR World](/cck/components/cvr-world) in der Szene schlägt der Ladevorgang fehl. |
| LOD Bias | 2 bei 60 Grad Sichtfeld | Wird bei jedem Laden einer Welt als `2 * tan(fov / 2) / tan(30)` gesetzt und damit an das Sichtfeld der aktiven Kamera angepasst. |

## Pointer und Trigger [#pointers-and-triggers]

[CVR Pointer](/cck/components/cvr-pointer) und die Trigger-Komponenten verwenden keine Unity-Collider mehr. Sie werden zu Kontaktsendern oder Kontaktempfängern in `NAK.Contacts.ContactManager`. Für dieses System gelten die festen Kapazitäten aus `NAK.Contacts.ContactLimits`.

| Grenze | Wert | Folge bei Überschreitung |
|-------|-------|----------------------|
| Kontakte in der Szene | 4096 | Bei voller Szene werden neu aktivierte Pointer und Trigger nicht registriert. |
| Eigener Avatar | 256 | Wird ein weiterer Kontakt aktiviert, wird der älteste registrierte Kontakt dieses Avatars abgemeldet. |
| Avatare anderer Spieler | Je 64 | Überschüssige Kontakte werden auf dieselbe Weise abgemeldet. |
| Je Prop | 64 | Überschüssige Kontakte werden auf dieselbe Weise abgemeldet. |
| Welt | Keine eigene Obergrenze | Es gilt nur die Gesamtgrenze von 4096. |
| Automatisch hinzugefügte Spieler-Pointer | Zählen nicht zum Avatar-Limit | Die automatischen Pointer Head, Hand, Finger, Foot, Torso und Mouth sind dem Spieler zugeordnet. Sie zählen daher nur zur Gesamtgrenze von 4096, nicht zu den 256 oder 64 Kontakten je Avatar. |
| Typen je Trigger | 16 | Nur die ersten 16 Einträge der erlaubten Typen werden verwendet. Eine Liste erlaubter Pointer ersetzt die Typenliste und wird ebenfalls auf 16 Einträge begrenzt. |
| Partikel-Pointer | Je 2 Kontakte | Ein Pointer am Particle System nutzt einen Pool mit zwei kugelförmigen Sendern. Er übernimmt je Trigger-Ereignis höchstens zwei eintretende Partikel, und jeder Sender bleibt 10 Frames aktiv. |
| Neue Kollisionspaare | 512 pro Frame | Weitere Paare werden in diesem Frame nicht erfasst. |

Nur aktive Kontakte zählen. Ein abgemeldeter Pointer bleibt unregistriert, bis sein GameObject oder seine Komponente deaktiviert und erneut aktiviert wird. Tags werden in Kleinschreibung verglichen, sodass `Hand` und `hand` übereinstimmen.

## Rendering und Texturen [#rendering-and-textures]

| Einstellung | Wert | Wirkung |
|---------|-------|--------|
| Skin-Gewichte | 4 Knochen je Vertex | Beide Qualitätsstufen des Spiels (Low PC und High PC) verwenden vier Skin-Gewichte. Weitere Gewichte entfallen. |
| Mipmap-Streaming | Standardmäßig aktiv | Das Texturbudget beträgt 80 Prozent des Grafikkartenspeichers in MB. Liegt es unter 2048 MB, wird Streaming deaktiviert. In den experimentellen Einstellungen lässt es sich abschalten. |
| Absenkung der Mipmap-Stufe | Höchstens 2 | Die Qualitätseinstellungen erlauben dem Streaming-System, eine Textur um höchstens zwei Mipmap-Stufen herabzusetzen. |
| Render Queue für Namensschilder | 3010 | Namensschildtexte, Statusanzeigen und Chatblasen werden in Queue 3010 gerendert. Materialien mit höherer Queue folgen danach und können sie verdecken. |
| Kamera-Depth | 1 bis 99 | Gilt für Kameras aller Inhaltstypen. |

Mipmap-Streaming betrifft nur Texturen, die mit aktivem Streaming Mipmaps importiert wurden. Die Skin-Gewichte und die maximale Absenkung der Mipmap-Stufe kommen aus den Qualitätseinstellungen des Spiels.

## Spielerskalierung und Weltgrenzen [#player-scaling-and-world-bounds]

| Grenze | Wert | Folge bei Überschreitung |
|-------|-------|----------------------|
| Selbst gewählte Avatarhöhe | 0,2 m bis 5 m | Skalierung per Geste oder Menü wird auf `UniversalScaling.UserMinHeight` und `UserMaxHeight` begrenzt. |
| Avatarhöhe aus anderen Quellen | 0,01 m bis 10.000 m | `AbsoluteMinHeight` und `AbsoluteMaxHeight` gelten für Höhen, die per OSC oder vom Spiel selbst gesetzt werden. |
| Entfernung vom Weltursprung | 50.000 m | `CVRTools.MaxWorldBounds`. Teleports und Bewegungen mit einem Ziel jenseits der Grenze werden abgelehnt. Das Platznehmen auf einem Sitz jenseits der Grenze sowie der Aufenthalt eines Spielers jenseits der Grenze lösen einen Respawn aus. |

Die Respawn-Höhe wird separat geprüft und ist unter [CVR World](/cck/components/cvr-world) beschrieben.

## Vom Betrachter festgelegte Grenzen [#limits-viewers-set]

Einige Komponenten können abhängig von den Einstellungen des Betrachters entfernt werden. In den Inhaltsfiltern lässt sich getrennt für Freunde und alle anderen festlegen, ob Kategorien wie Audio, Audiofilter, weitreichendes Audio, Partikel, Kameras, Lichter, Collider, Dynamic Bones, Skripte oder benutzerdefinierte Shader für Avatare und Props herausgefiltert werden. Welche Kategorie für eine Komponente gilt, steht unter [Zulässige Komponenten](/cck/allowed-components). Als weitreichendes Audio gilt eine Audioquelle mit Spatial Blend unter 1.

Außerdem lässt sich eine maximale Downloadgröße festlegen. Sie gilt nur für Avatare, ist standardmäßig deaktiviert (0) und greift nie für den eigenen Avatar. Überschreitet ein Avatar die Grenze, erscheint „Blocked by Max Size“.

Die experimentelle Option Advanced Safety legt weitere Grenzen für Avatare und Props fest. Sie ist standardmäßig aus und gilt für Freunde nur, wenn dies ausdrücklich aktiviert wird. Die Tabelle enthält die Standardwerte.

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

Bei aktivem Advanced Safety begrenzt das Spiel außerdem Partikelausbrüche auf 10.000, Partikel-Kollisionsformen auf 256, Polygone für Mesh-Partikel auf 100.000, Materialien auf 750 und Spring-Joint-Werte auf 512.000. Es behält zuerst Komponenten auf aktiven, in der Hierarchie höher liegenden Objekten und entfernt die übrigen.

## Grenzen aus älteren Versionshinweisen [#limits-from-older-release-notes]

Einige für frühere Versionen angekündigte Grenzen gelten im aktuellen Build nicht mehr. Beim Laden und Filtern werden Renderer nicht mehr gezählt. Die Grenze von 1000 Renderern je Avatar oder Prop (2025r181) ist damit entfallen. Auch die RectMask2D-Regel für Props aus 2022r170 ist entfallen. Sie erlaubte eine RectMask2D je Prop mit höchstens 250 untergeordneten Renderern. `RectMask2D` ist für Props und Welten zulässig. Die in 2026r181 angekündigte Grenze von 256 Pointern pro Avatar gilt nur für den eigenen Avatar. Für Avatare anderer Spieler gilt die Grenze von 64.

## Verwandte Themen [#related]

Zuständig sind `ABI_RC.Core.Util.ContentFiltering.ContentFilter`, `ABI_RC.Core.Util.ContentFiltering.ComponentHandlers`, `ABI_RC.Core.Util.ContentFiltering.ContentProfiles`, `ABI_RC.Core.Util.ContentFiltering.ContentPermissions`, `ABI_RC.Core.Util.ContentFiltering.AdvancedSafety`, `ABI_RC.Systems.ContentLoading.ContentLoadMeta`, `NAK.Contacts.ContactManager`, `NAK.Contacts.ContactLimits`, `ABI_RC.Systems.AvatarScaling.UniversalScaling` und `ABI_RC.Core.CVRTools` in `Assembly-CSharp.dll`. [Zulässige Komponenten](/cck/allowed-components) führt die vom Filter zugelassenen Komponenten auf. Die Grenzen für Skripte stehen unter [WASM-Grenzen](/wasm/limits).
