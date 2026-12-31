---
title: "Inhaltsfilterung"
description: "Laden von Avataren, Props und Welten in ChilloutVR: Filtereinstellungen, Größenlimits, Blockieren, Lookalikes, serverseitige Verarbeitung, Shader-Filter."
tags: [cck, avatars, props, worlds, content-filter, shaders]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "6862615d6623"
---

Jeder Avatar, jedes Prop und jede Welt durchläuft beim Laden in die Szene den Inhaltsfilter des Spiels. Dabei entfernt das Spiel unzulässige Komponenten sowie Komponenten, die der Betrachter in seinen Einstellungen deaktiviert hat, ersetzt bei Bedarf Shader und legt Materialinstanzen für die geladenen Kopien an. Diese Regeln erklären, warum bestimmte Funktionen im Editor verfügbar sind, im Spiel aber fehlen. Sie helfen dabei, Inhalte so zu gestalten, dass sie auch für andere Spieler wie vorgesehen dargestellt werden.

## Ablauf beim Laden von Inhalten [#what-happens-when-content-loads]

1. Falls ChilloutVRs Server den Upload noch verarbeiten, zunächst den Abschluss der Verarbeitung abwarten (siehe [Serverseitige Verarbeitung](#server-processing)).
2. Vor dem Download eines Avatars prüfen, ob dieser für den Betrachter überhaupt angezeigt werden darf. Berücksichtigt werden Self Moderation, Inhalts-Tags, die Einstellung Show Avatars for sowie die Limits für die Downloadgröße und die entpackte Größe. Ist die Anzeige gesperrt, den Download überspringen und stattdessen das Lookalike des Avatarträgers oder die Ersatzfigur anzeigen. Der Grund erscheint als Status auf dem Namensschild des Trägers (siehe [Blockierte Inhalte, Lookalikes und Status auf dem Namensschild](#blocked-content-lookalikes-and-the-nameplate-status)). Der eigene Avatar wird immer heruntergeladen und unterliegt keinen eigenen Größenlimits. Beim Laden gelten jedoch die Einstellung für nicht jugendfreie Inhalte und, bei aktiviertem Filter Own Avatar, die Tag-Filter (siehe [Nicht jugendfreie Inhalte und Inhalts-Tags](#mature-content-and-content-tags)). Wird der eigene Avatar dadurch blockiert, erscheint an seiner Stelle die Ersatzfigur als rotes Hologramm.
3. Beim Laden des Bundles prüfen, ob der Upload als Non-SPI gekennzeichnet ist. Die Kennzeichnung hat keine Auswirkungen mehr auf Avatare oder Props. Bei Welten entscheidet sie lediglich über den Einsatz des manuellen Multi-Pass-Renderings in VR (siehe [Shader ohne Unterstützung für Single Pass Instanced](#shaders-without-single-pass-instanced-support)). Das Spiel nimmt beim Laden älterer Bundles keine [Kompatibilitätskorrekturen](#legacy-content-fixes) mehr vor.
4. Einmal pro Bundle alle für den jeweiligen Inhaltstyp unzulässigen Komponenten entfernen (siehe die Listen unter [Zulässige Komponenten](/cck/allowed-components)), unzulässige Unity-Ereignisaufrufe deaktivieren, alle GameObject-Tags auf `Untagged` zurücksetzen und die Layer korrigieren.
5. Jede gespawnte Kopie für den Betrachter vorbereiten. Dazu die Filtereinstellungen des Betrachters anwenden, die Grenzwerte pro Kopie prüfen, Avatare auf die Spieler-Layer verschieben und bei Bedarf Materialien kopieren. Werden viele Inhalte gleichzeitig geladen, verteilt das Spiel diese Arbeit auf mehrere Frames. Es kann daher einen Moment dauern, bis die Inhalte erscheinen.
6. Falls die Vorbereitung einer Kopie fehlschlägt, den Avatar entfernen und für die Betrachter die Ersatzfigur als rotes Hologramm darstellen. Auf dem Namensschild des Trägers erscheint Failed to load. Schlägt lediglich die Verarbeitung einer einzelnen Komponente fehl, diese Komponente entfernen und den Vorgang für den übrigen Inhalt fortsetzen.

Bei Welten laufen die Schritte 4 und 5 gemeinsam beim Laden der Szene und erneut für jedes später instanziierte Prefab ab. Die Filtereinstellungen des Betrachters gelten ausschließlich für Avatare und Props. Keine der folgenden Einstellungen entfernt etwas aus einer Welt.

## Filtereinstellungen [#filter-settings]

Die Filter werden pro Spieler unter Settings auf der Registerkarte Content Filters eingestellt, getrennt nach Avataren und Props. Einige Kollisionseinstellungen für Avatare befinden sich auf der Registerkarte Interactions. Jeder Filter bietet drei Optionen.

| Option | Bedeutung |
|--------|---------|
| Hide (bei den Kollisionseinstellungen Disable) | Wird bei allen Spielern entfernt. |
| Friends | Wird nur bei Freunden beibehalten. Bei Avataren zählt der Träger, bei Props der Spieler, der das Prop gespawnt hat. Eigene Avatare und Props werden wie die von Freunden behandelt. |
| Show (bei den Kollisionseinstellungen Everyone) | Wird nie entfernt. |

Die Tabelle zeigt, was die jeweilige Einstellung entfernt und welcher Standardwert gilt. Ein leeres Feld in der Spalte für Props bedeutet, dass die Einstellung für Props nicht verfügbar ist.

| Menüeinstellung | Auswirkung | Standard für Avatare | Standard für Props |
|--------------|-----------|----------------|--------------|
| Loud Audio | Entfernt jede `AudioSource`, jede [CVR Particle Sound](/cck/components/cvr-particle-sound)-Komponente und alle Audiofilter unabhängig von der Lautstärke | Show | Show |
| Audio Filters | Unity-Audiofilter (Chorus, Distortion, Echo, High Pass, Low Pass, Reverb) und `SteamAudioSource` | Friends | Friends |
| Long Range Audio | Kennzeichnet `AudioSource` und [CVR Particle Sound](/cck/components/cvr-particle-sound) am Avatar oder Prop als Audioquellen mit kurzer Reichweite (siehe [Audio](#audio)). Die Komponenten bleiben erhalten. | Show | Show |
| Particle Systems | `ParticleSystem`, zugehöriger Renderer und Kraftfelder | Show | Show |
| Cameras | `Camera`, `Projector`, [CVR Blitter](/cck/components/cvr-blitter), [CVR Blitter Controller](/cck/components/cvr-blitter-controller), [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater), [CVR Material Data Provider](/cck/components/cvr-material-data-provider), [CVR Render Controller](/cck/components/cvr-render-controller), [CVR Texture Property Parser](/cck/components/cvr-texture-property-parser) | Show | Show |
| Lights | `Light`, außerdem wird das Modul Lights der Partikelsysteme deaktiviert | Show | Show |
| Collider/Trigger (bei Props unter Prop Animator Triggers Interaction) | Box Collider, Capsule Collider, Sphere Collider und Mesh Collider, bei Avataren zusätzlich Wheel Collider | Show | Show |
| Enable Colliders (bei Avataren auf der Registerkarte Interactions, bei Props unter Prop Physics Intercollision) | Avatare: alle Collider mit Ausnahme der Trigger am eigenen Avatar. Props: feste Collider. Trigger und Wheel Collider bleiben erhalten, kollidieren jedoch nicht mehr mit dem lokalen Spieler. | Everyone | Everyone |
| Enable Selfcollision (Schalter auf der Registerkarte Interactions) | Entfernt bei deaktivierter Einstellung feste Collider am eigenen Avatar | On | |
| Enable Particle Collision (bei Avataren auf der Registerkarte Interactions, bei Props unter Prop Physics Intercollision) | Partikelkollisionen mit dem Layer des lokalen Spielers | Everyone | Everyone |
| Bone Dynamics | Dynamic Bone sowie Bone Cloth und Bone Spring von Magica Cloth | Show | Show |
| Cloth Dynamics | Mesh Cloth von Magica Cloth | Show | Show |
| Dynamics Colliders | Collider von Dynamic Bone und Magica Cloth | Show | Show |
| Enable Movement Parent (Registerkarte Interactions, gemeinsame Einstellung für Avatare und Props) | [CVR Movement Parent](/cck/components/cvr-movement-parent) | Everyone | Everyone |
| Video Players | [CVR Video Player](/cck/components/cvr-video-player) | | Friends |
| Wind Zones | Windzonen von Unity und Magica | | Show |
| Fluid Volumes | [Fluid Volume](/cck/components/fluid-volume) | | Show |
| Gravity Zones | [Gravity Zone](/cck/components/gravity-zone) | | Friends |
| Custom Shaders | Ersetzt Shader, ohne Komponenten zu entfernen (siehe unten) | Show | Show |
| Scripts | Verhindert den Start von Lua-Skripten. Im Branch mit Skripting-Unterstützung werden zusätzlich WASM-Skripte entfernt. | Friends | Friends |

Einige Beschreibungen im Menü sind ungenau. Loud Audio entfernt sämtliche Audioquellen unabhängig von ihrer Lautstärke. Long Range Audio begrenzt hingegen die Reichweite der Audioquellen.

Im Skripting-Branch (public-scripting) entfernt der Filter Scripts WASM-Skripte aus Avataren und Props. Auf dem Client eines Betrachters, dessen Einstellung diese Skripte ausblendet, ist somit keine Kopie des Skripts vorhanden. Mit den Standardwerten laufen die Skripte beim Avatarträger bzw. beim Spieler, der das Prop gespawnt hat, und bei deren Freunden. Da die persönlichen Filter für Welten grundsätzlich nicht gelten, laufen Weltskripte für alle Spieler.

In der Spielerliste des Quick Menu bietet Avatar Visibility die Optionen Force Hide, Force Lookalike, Use Content Filter (Standard) und Force Show. Unter Prop Visibility stehen Force Hide, Use Content Filter und Force Show zur Verfügung. Wird über Self Moderation für einen Spieler oder einen bestimmten Avatar Force Show ausgewählt, bleiben Kameras, Lichter, Dynamic Bones, Dynamic Mesh, Dynamik-Collider und Skripte unabhängig von den entsprechenden Filtern erhalten. Die Filter für Audio, Partikel, Collider und Shader gelten weiterhin. Bei Props hebt Force Show keinen dieser Komponentenfilter auf.

Filter Own Avatar (standardmäßig aktiviert) wendet diese Filter auch auf den eigenen Avatar an. Dabei gelten dieselben Regeln wie für Freunde. Bei deaktivierter Einstellung wird der eigene Avatar wie bei ausgewähltem Force Show behandelt. Bei Tests hängt die Darstellung des eigenen Avatars daher von den eigenen Friends-Einstellungen ab.

Im Standard-Branch `public` fehlen Lua- und WASM-Skripte grundsätzlich in der Positivliste. Sie werden daher aus allen Avataren, Props und Welten entfernt und laufen nur im Skripting-Branch (public-scripting).

Verbleibende Collider an Avataren erhalten einen kinematischen `Rigidbody` ohne Schwerkraft, sofern noch keiner vorhanden ist. Feste Collider unter dem Hüftknochen des eigenen Avatars werden immer entfernt, damit sie den lokalen Spieler nicht verschieben können. Partikel von Avataren und Props kollidieren nie mit Layer 2 (`Ignore Raycast`). Die Kollisionskraft wird auf `1000000` begrenzt.

Show Lookalikes for (Nobody, Friends oder Everyone, standardmäßig Everyone, gespeichert als `ContentFilterLookalikes`) entfernt keine Komponenten. Die Einstellung legt fest, für welche Spieler bei einem nicht angezeigten Avatar das Lookalike erscheint. Bei allen übrigen Spielern erscheint die Ersatzfigur (siehe [Lookalikes](/avatars/lookalikes)).

### Größenlimits [#size-limits]

Jeder Spieler legt außerdem jeweils zwei Größenlimits für Avatare und Props fest. Das Limit für die Downloadgröße beträgt standardmäßig `200` MB (`ContentFilterMaxDownloadSize` bzw. `ContentFilterPropsMaxDownloadSize` bei Props), das Limit für die entpackte Größe `500` MB (`ContentFilterMaxDecompressedSize` und `ContentFilterPropsMaxDecompressedSize`). Ein MB entspricht hier 1.048.576 Bytes. Die Downloadgröße entspricht der Dateigröße. Die entpackte Größe wird von ChilloutVRs Servern für den Upload gemeldet und in den Versionshinweisen zu 2026.6.0 als geschätzter Speicherbedarf beschrieben. Das Spiel prüft zuerst das Limit für die Downloadgröße. Der Wert `0` bedeutet unbegrenzt. Liegt für einen Upload keine Angabe zur entpackten Größe vor, gilt dieses Limit als eingehalten. Bei Spielern, die zuvor in der älteren Einstellung ein einziges Größenlimit festgelegt hatten, wird dieser Wert als Limit für die Downloadgröße übernommen.

Die Größenlimits gelten weder für den eigenen Avatar noch für Avatare aus Build & Test, über Self Moderation ausdrücklich angezeigte Avatare und Props oder Welten. Eigene Props unterliegen den eigenen Limits, solange die Filterung eigener Props aktiviert ist (`PlayerLocalPropFiltering`, standardmäßig aktiviert). Ein zu großes Prop lässt sich nicht spawnen. Es erscheint Prop spawn refused mit „Over your max download size“ oder „Over your max decompressed size“. Wird dennoch ein Prop geladen, das eines der Limits überschreitet, wird es mit der Meldung Your prop was removed entfernt.

## Grenzwerte bei der Filterung [#limits-applied-while-filtering]

Einige Komponenten werden je geladener Kopie gezählt. Überschüssige Komponenten werden entfernt. Pro Avatar oder Prop sind 100 Audioquellen und 100 Audiofilter zulässig, pro Prop zusätzlich ein Videoplayer. Die übrigen Grenzwerte sowie die optionalen Grenzen der experimentellen Einstellung Advanced Safety stehen unter [Inhaltsgrenzen](/cck/content-limits).

## Audio [#audio]

Bei der Vorbereitung jeder Kopie wird jede `AudioSource` an die entsprechende Mixergruppe für Avatare, Props oder Welten geleitet und erhält eine anfängliche Priorität. Für Welten beträgt sie 64, für Avatare 128 und für Props 192. Das Spiel setzt die Priorität einmal beim Laden und ändert sie danach nicht mehr.

Bei Audioquellen an Avataren und Props wird Spatialize unabhängig von Spatial Blend aktiviert. Sie werden über den Spatializer des Spiels wiedergegeben. Dieser begrenzt die Reichweite auf 40 m für Audioquellen an Avataren, 80 m für solche an Props und 15 m für Audioquellen mit kurzer Reichweite. Blendet die Einstellung Long Range Audio des Betrachters Audio mit großer Reichweite für den betreffenden Avatar oder das Prop aus, bleibt die Audioquelle mit begrenzter Reichweite erhalten. Audioquellen in Welten behalten die im Inspector festgelegte Einstellung Spatialize. Für Geräusche aus [CVR Particle Sound](/cck/components/cvr-particle-sound) gelten dieselben Regeln, je nachdem, ob die Komponente zu einem Avatar, einem Prop oder einer Welt gehört.

## Blockierte Inhalte, Lookalikes und Status auf dem Namensschild [#blocked-content-lookalikes-and-the-nameplate-status]

Wenn ein Avatar für einen Betrachter nicht geladen werden kann oder darf, erscheint an seiner Stelle das [Lookalike](/avatars/lookalikes) des Trägers oder die Ersatzfigur des Spiels, die mit den Spielerfarben des Trägers eingefärbt ist. Der Grund wird als Statuszeile auf dem Namensschild des Trägers angezeigt. Die frühere Anzeige des Grundes direkt auf dem Ersatzavatar entfällt. Verwendet der Träger einen generischen Avatar, wird ein humanoides Lookalike oder die Ersatzfigur durch das generische Ersatzmodell des Spiels ersetzt.

Ein Lookalike kommt nur dann zum Einsatz, wenn sämtliche Gründe zu den folgenden Fällen gehören: inkompatible Inhalte, ein Avatar aus Build & Test oder eine Lookalike-Vorschau, Überschreitung eines der Größenlimits, die Einstellung Show Avatars for, die Tags Flashing Effects, Screen Effects oder Jumpscare, serverseitige Verarbeitung oder Force Lookalike. Hat der Creator angegeben, dass das Lookalike keinen der Tags des Avatars trägt, lässt es sich auch bei blockierten nicht jugendfreien Inhalten und den Tags Explicit, Suggestive, Violence, Gore und Horror anzeigen. Abgesehen von Force Lookalike muss die Einstellung Show Lookalikes for des Betrachters auch den jeweiligen Avatarträger einschließen. Bei Auswahl von Force Hide erscheint immer die Ersatzfigur. Schlägt das Laden der Kopie auf dem Client des Betrachters fehl, erscheint sie ebenfalls, in diesem Fall als rotes Hologramm.

Den früheren Texten auf dem Ersatzavatar entsprechen folgende Statusmeldungen auf dem Namensschild.

| Früherer Text auf dem Ersatzavatar | Status auf dem Namensschild |
|---------------------------------|------------------|
| Not Logged In | Not logged in, auf dem eigenen Namensschild im Anmelderaum |
| Avatar Removed | Removed |
| Failed to load Avatar, Bundle Load Failure, Async Error, Error | Failed to load, auch bei fehlgeschlagener serverseitiger Verarbeitung und wenn der Client des Trägers den Avatar nicht laden konnte |
| Content Incompatible | Incompatible, gilt auch für Avatare aus Build & Test und mittlerweile für Lookalike-Vorschauen |
| Blocked by Max Size | Download size oder Decompressed size |
| Avatar Blocked by Self Moderation | Self Moderation, erscheint auch bei Force Hide |
| Avatar Blocked by Visibility | Visibility, aufgrund der Einstellung Show Avatars for |
| Avatar Blocked for Mature Content | Mature |
| Avatar Blocked by (Namen der Tags) | Name des Tags, gefolgt von ` +`, wenn weitere Gründe vorliegen |

Neue Statusmeldungen geben Auskunft über den Ladefortschritt und Self Moderation: Queued, Downloading N%, Loading, Waiting for wearer, Processing, Processing paused, Lookalike und Shown. Unter [Lookalikes](/avatars/lookalikes#the-nameplate-status) sind sämtliche Statusmeldungen mit ihrer Bedeutung aufgeführt.

Kann der eigene Avatar nicht geladen werden, erscheint an seiner Stelle die Ersatzfigur als rotes Hologramm. Lookalikes und Ersatzfiguren durchlaufen weder die Filterung noch die übrige Vorbereitung von Avataren. Sie werden auf denselben Spieler-Layern gerendert: `PlayerLocal` (8) für den eigenen Avatar und `PlayerNetwork` (10) für die der anderen Spieler.

Bei Props gibt es kein Ersatzmodell. Blockierte Props werden nicht gespawnt. Handelt es sich um ein eigenes Prop, erscheint im HUD die Meldung Your prop was removed mit dem Grund („Prop Blocked by Self Moderation“, „Blocked by Download Size“, „Blocked by Decompressed Size“ oder den Namen der Tags). Eigene Props sind vom Sichtbarkeitsfilter ausgenommen. Vom System gespawnte Props werden nie blockiert.

## Nicht jugendfreie Inhalte und Inhalts-Tags [#mature-content-and-content-tags]

Die Tags stammen aus den beim Upload festgelegten Metadaten des Inhalts: `Gore`, `Horror`, `Jumpscare`, `Explicit` (Nacktheit), `Suggestive`, `Violence`, `FlashingEffects`, `LoudAudio`, `ScreenEffects` und `LongRangeAudio`. Das Spiel führt die Prüfungen in folgender Reihenfolge durch.

1. Bei einem Avatar, für den in Self Moderation auf Spieler- oder Avatarebene Force Lookalike ausgewählt wurde, vor allen anderen Prüfungen das Lookalike anzeigen (oder die Ersatzfigur, falls keines vorhanden ist). Der Status lautet Lookalike. Trägt der Avatar den Tag `Explicit` oder `Gore` und sind nicht jugendfreie Inhalte beim Betrachter deaktiviert, den Avatar stattdessen als nicht jugendfreien Inhalt blockieren (Status Mature). Für den eigenen Avatar gilt Force Lookalike nie.
2. Avatare oder Props blockieren, für die Force Hide ausgewählt wurde. Beim Avatar erscheint der Status Self Moderation, beim Prop Prop Blocked by Self Moderation.
3. Inhalte mit dem Tag `Explicit` oder `Gore` als nicht jugendfrei behandeln. Sind nicht jugendfreie Inhalte beim Spieler nicht aktiviert (die Freischaltung muss für das Konto vorliegen und eingeschaltet sein), den Inhalt blockieren. Der Status lautet Mature (bei Props Prop Blocked for Mature Content). Force Show in Self Moderation hebt diese Sperre nicht auf.
4. Inhalte, für die Force Show ausgewählt wurde, ab dieser Prüfung anzeigen.
5. Bei jedem der Tags `Explicit`, `Suggestive`, `FlashingEffects`, `ScreenEffects`, `Violence`, `Gore`, `Horror` und `Jumpscare` den Inhalt blockieren, wenn die zugehörige Einstellung unter Avatar Tag Blocking oder Prop Tag Blocking den Inhalt für den jeweiligen Avatarträger bzw. Spieler, der das Prop gespawnt hat, ausblendet. Für Explicit sowie Gore, Death, Cruelty gilt standardmäßig Hide, für alle übrigen Show.
6. Die Einstellung Show Avatars for bzw. Show Props for anwenden (Status Visibility). Eigene Avatare und Props sind davon ausgenommen.
7. Avatare und Props, die alle Prüfungen bestanden haben, zuerst auf das Limit für die Downloadgröße und anschließend auf das Limit für die entpackte Größe prüfen. Ausgenommen sind Inhalte mit Force Show sowie der eigene Avatar.

Die Schritte 5 und 6 können beide zur Blockierung führen. Im Status steht dann zuerst Visibility, gefolgt von ` +`. Bei Avataren wird das Lookalike des Trägers weiterhin angezeigt, sofern die Blockierung auf Force Lookalike, Visibility, die Größenlimits oder die Tags Flashing Effects, Screen Effects und Jumpscare zurückgeht. Außer bei Force Lookalike muss auch hier die Einstellung Show Lookalikes for des Betrachters den Träger einschließen. Bei nicht jugendfreien Inhalten und den übrigen Tags erscheint das Lookalike nur, wenn der Creator angegeben hat, dass es keinen der Tags des Avatars trägt. Bei Force Hide erscheint immer die Ersatzfigur. Weitere Einzelheiten stehen unter [Lookalikes](/avatars/lookalikes#content-tags-and-filters).

Die Tags `LoudAudio` und `LongRangeAudio` blockieren nie den gesamten Avatar oder das gesamte Prop. Die Audiofilter in der obigen Tabelle wirken unabhängig von den Tags auf die jeweiligen Komponenten.

Bei Avataren lassen sich über [Advanced Tagging](/cck/components/cvr-avatar) einzelne GameObjects kennzeichnen. Die Einträge werden nur bei aktiviertem Enable Advanced Tagging (`enableAdvancedTagging`) berücksichtigt. Bei deaktivierter Einstellung wird auch eine ausgefüllte Liste bei sämtlichen folgenden Prüfungen ignoriert. Bei der Vorbereitung einer Kopie zerstört das Spiel jedes Objekt, dessen Eintrag einen vom Betrachter gefilterten Tag enthält, und aktiviert das zugehörige `fallbackGameObject`. Einträge mit `Explicit` oder `Gore` werden auch bei deaktivierten nicht jugendfreien Inhalten entfernt. Fehlt die Freischaltung im Konto, geschieht dies bereits beim Laden des Bundles.

## Serverseitige Verarbeitung [#server-processing]

ChilloutVRs Server verarbeiten hochgeladene Avatare, Props und Welten. Meldet die API, dass ein Upload noch verarbeitet wird, wartet das Spiel ohne Zeitlimit auf den Abschluss des Vorgangs, bevor es die Datei herunterlädt. Laut den Versionshinweisen zu 2026.6.0 werden dabei Inhalte für die aktuelle Unity-Version korrigiert und Non-SPI-Shader so angepasst, dass sie in VR korrekt rendern. Ein Bundle aus Build & Test wird vom lokalen Datenträger geladen und durchläuft keine serverseitige Verarbeitung.

| Inhalt | Während der Verarbeitung | Verarbeitung fehlgeschlagen | Verarbeitung pausiert |
|---------|-----------------------|-------------------|-------------------|
| Welt | Die Ladeanzeige zeigt Server Processing World. | HUD-Meldung World unavailable, „Processing it failed, job <id>“. Die Ladeanzeige zeigt Processing Failed. | HUD-Meldung World unavailable, „Processing is paused for maintenance“. Die Ladeanzeige zeigt Processing Paused. |
| Eigener Avatar | Die Ersatzfigur erscheint anstelle des eigenen Avatars. Auf dem Namensschild steht Processing. | HUD-Meldung Avatar unavailable, „Processing it failed, job <id>“. Die Ersatzfigur erscheint als rotes Hologramm. | HUD-Meldung Avatar unavailable, „Processing is paused for maintenance“. Die Ersatzfigur erscheint als rotes Hologramm. |
| Avatar eines anderen Spielers | Der Status lautet Processing. Das Lookalike des Trägers oder die Ersatzfigur erscheint. | Failed to load, Ersatzfigur als rotes Hologramm | Processing paused, Ersatzfigur |
| Prop in einer Instanz | Das Prop bleibt für alle Spieler im Ladezustand und wird nach Abschluss der Verarbeitung geladen. | Der Spieler, der das Prop gespawnt hat, erhält die Meldung Your prop was removed, „Processing it failed, job <id>“. Das Prop wird gelöscht. | Das Prop wird nicht geladen. |
| Offline gespawntes Prop | HUD-Meldung Prop is being processed, „It spawns once it's ready“. Das Prop wird nur gespawnt, wenn sich der Spieler weiterhin in derselben Welt befindet. | HUD-Meldung Cannot spawn prop, „Processing it failed, job <id>“. | HUD-Meldung Cannot spawn prop, „Processing is paused for maintenance“. |

Ein verweigerter Spawn eines Props kann auch die Meldung Prop spawn refused mit „Prop is being processed“, „Processing it failed“ oder „Processing is paused for maintenance“ auslösen. Bei fehlgeschlagener Verarbeitung einer Welt erscheint im Log `Server side processing failed for world <name> (<id>). This content will be unavailable. You can report this with job ID <id>`, bei pausierter Verarbeitung `Server side processing is paused for maintenance. World <name> (<id>) will be unavailable until it resumes` und bei fehlgeschlagener Verarbeitung eines Props `Prop <prop id> (<instance id>) failed processing, job <id>`. Bei einer Fehlermeldung zu einem fehlgeschlagenen Upload sollte die Job-ID angegeben werden.

## Filterung benutzerdefinierter Shader [#custom-shader-filtering]

Wenn die Einstellung Custom Shaders die Shader eines Avatars oder Props ausblendet, erhält jedes Material der betreffenden Kopie eine eigene Instanz. Deren Shader wird anhand seines Namens erneut mit `Shader.Find` gesucht. Wird ein Shader mit diesem Namen gefunden, verwendet das Material den gefundenen Shader. Andernfalls wird der Shader `Standard` von Unity eingesetzt. Dies gilt auch für Materialien, die ausschließlich bei Materialwechseln in Animationen zum Einsatz kommen. Der ursprüngliche Shader lässt sich daher durch einen Materialwechsel nicht wiederherstellen. In der Avatar-Vorschau der Menüs werden nur die Filter für Partikel und benutzerdefinierte Shader angewendet.

`Standard` übernimmt Eigenschaften mit übereinstimmenden Namen. Speichert ein Material seine Haupttextur in `_MainTex` und seine Farbe in `_Color`, bleibt sein Erscheinungsbild beim Einsatz des Ersatzshaders weitgehend erhalten.

## Shader ohne Unterstützung für Single Pass Instanced [#shaders-without-single-pass-instanced-support]

ChilloutVR verwendet in VR das stereoskopische Renderverfahren Single Pass Instanced (SPI). Shader für das ältere Double-Wide-Stereo-Verfahren können dabei nur auf einem Auge sichtbar sein. Die API kann einen Upload weiterhin als Non-SPI kennzeichnen. Auf den Detailseiten erscheint jedoch keine entsprechende Warnung mehr, und das Spiel ersetzt die Shader von Non-SPI-Avataren und -Props in keiner Welt mehr. Laut den Versionshinweisen zu 2026.6.0 passen ChilloutVRs Server Non-SPI-Inhalte inzwischen so an, dass sie unter SPI gerendert werden können.

Bei Welten, die das Spiel weiterhin als Non-SPI behandelt, kommt in VR manuelles Multi-Pass-Rendering als Ersatzverfahren zum Einsatz. Für jedes Auge rendert eine eigene Kamera und das globale Shader-Keyword `CVR_NON_SPI_HACK` ist aktiv. Im Log erscheint `World loaded, non-SPI world detected. Manual multi-pass mitigation strategy selected.` Beim Wechsel in den VR-Modus in einer solchen Welt entfällt die bisherige Bestätigungsabfrage. Der Desktop-Modus ist davon unberührt. Ältere Inhalte sollten daher in VR getestet werden.

## Kompatibilitätskorrekturen für ältere Inhalte [#legacy-content-fixes]

Der aktuelle Spiel-Build korrigiert ältere Bundles beim Laden nicht mehr. Ein `MeshCollider` mit nicht lesbarem Mesh bleibt unverändert. Als Non-SPI gekennzeichnete Inhalte behalten ihre Shader. Gras auf Terrain in Welten aus Unity 2019 erhält den Shader aus dem Bundle für die Grasbewegung nicht mehr zurück. Bei TextMeshPro-Texten in Inhalten aus Unity-Versionen vor Unity 6 wird `keepGammaVertexColors` nicht mehr gesetzt. Laut den Versionshinweisen zu 2026.6.0 korrigieren stattdessen ChilloutVRs Server die Uploads für die aktuelle Unity-Version (siehe [Serverseitige Verarbeitung](#server-processing)). Bei Welten aus Unity-Versionen vor Unity 6 werden die Shader der TextMeshPro-Materialien weiterhin anhand ihres Namens neu gesucht.

Unity benötigt lesbare Meshes, um einen Mesh Collider mit von den Standardwerten abweichenden Cooking Options oder ungleichmäßiger Skalierung zu erstellen. Für diese Meshes muss deshalb Read/Write aktiviert werden, da das Spiel keine lesbare Kopie mehr erstellt.

## Materialinstanziierung [#material-instancing]

Avatare und Props erhalten nur unter bestimmten Voraussetzungen eigene Kopien sämtlicher Materialien. Bei aktiviertem Minimal Instancing (Settings, Experimental, Content Filter, standardmäßig aktiviert) erhält eine geladene Kopie nur für Materialien mit einer Render-Textur eine eigene Materialinstanz. Alle Materialien werden kopiert, wenn der Inhalt ein Lua- oder WASM-Skript enthält, wenn der Filter für benutzerdefinierte Shader die Shader ersetzt oder wenn der Spieler die Einstellung deaktiviert. In allen übrigen Fällen wird das gemeinsam genutzte Material aus dem Bundle verwendet, auf das sämtliche geladenen Kopien dieses Avatars oder Props zugreifen.

Render-Texturen in kopierten Materialien, Zieltexturen von Kameras und Ausgabetexturen von Videoplayern erhalten ebenfalls eigene Kopien. Custom Render Textures im Modus Realtime werden vom Spiel selbst aktualisiert. Sobald ein Material kopiert wird, kopiert das Spiel auch den Animator Controller, damit Animationen bei Materialwechseln auf die Kopien verweisen. Bei Welten werden keine separaten Materialinstanzen pro Kopie angelegt.

Schreibzugriffe auf ein gemeinsam genutztes Material verändern alle Kopien in der Instanz. Auch [CVR Material Driver](/cck/components/cvr-material-driver) schreibt in das gemeinsam genutzte Material. Für eine individuelle Darstellung pro Avatar lassen sich stattdessen die Materialeigenschaften am Renderer animieren. Unity wendet die Änderungen dann pro Renderer an, ohne das Asset zu verändern.

## Weitere feste Filterregeln [#other-things-the-filter-always-does]

| Geltungsbereich | Änderung |
|----|--------|
| Alle Inhalte | Alle GameObject-Tags werden auf `Untagged` gesetzt. UnityEvent-Aufrufe ohne Ziel, Aufrufe von für den jeweiligen Inhaltstyp unzulässigen Typen oder Methoden sowie Aufrufe von Objekten außerhalb des Inhalts werden deaktiviert. |
| Avatare und Props | Renderer erhalten den Sortier-Layer `0` und eine Sortierreihenfolge von höchstens `1`. Eine `Camera` ohne Zieltextur wird entfernt. Die Kameratiefe wird auf `1` bis `99` begrenzt. Bei allen Audioquellen wird Spatialize aktiviert (siehe [Audio](#audio)). |
| Welten | Eine `Camera` ohne Zieltextur wird deaktiviert. Objekte auf reservierten Layern werden nach `Default` verschoben (siehe [Layer](/cck/layers)). |
| Props | Objekte auf für Props unzulässigen Layern werden nach `Default` verschoben (siehe [Layer](/cck/layers)). |
| Avatare | Jedes Objekt wird auf den Layer des lokalen Spielers oder der anderen Spieler verschoben. |

## Gestaltung filterverträglicher Inhalte [#making-your-content-survive-the-filter]

| Einsatzbereich | Vorgehen |
|------------|---------|
| Audio | Weniger als 100 Audioquellen verwenden und Geräusche auf die Reichweitenlimits des Spatializers abstimmen (siehe [Audio](#audio)). Spatial Blend ermöglicht keine unbegrenzte Reichweite mehr. Die Funktion sollte nicht von Audiofiltern abhängen, da die meisten Spieler diese nur bei Freunden zulassen. |
| Kameras und Projektoren | Jeder Kamera eine Render-Zieltextur zuweisen und die Darstellung auch bei gefilterten Kameras prüfen. |
| Benutzerdefinierte Shader | `_MainTex` und `_Color` belegen, damit die Darstellung mit `Standard` erhalten bleibt. Shader mit SPI-Unterstützung verwenden. |
| Alte Uploads | Mit einem aktuellen CCK erneut hochladen. Das Spiel korrigiert ältere Inhalte beim Laden nicht mehr selbst. |
| Mesh Collider | Read/Write für Meshes aktivieren, die von einem Mesh Collider mit von den Standardwerten abweichenden Cooking Options oder ungleichmäßiger Skalierung verwendet werden. |
| Gekennzeichnete Teile | Den Avatar zutreffend kennzeichnen und Advanced-Tagging-Einträge mit einem `fallbackGameObject` anlegen, damit gefilterte Teile ersetzt werden. |
| Collider, Stoffsimulation und Lichter | Als optional behandeln. Jede dieser Funktionen kann vom Betrachter deaktiviert werden. |
| Skripte | Inhalte auch bei ausbleibender Skriptausführung nutzbar halten. Standardmäßig starten Lua-Skripte nur beim Avatarträger bzw. beim Spieler, der das Prop gespawnt hat, und deren Freunden. Im Skripting-Branch sind WASM-Skripte nur bei diesen Spielern überhaupt vorhanden. Der Branch public entfernt Lua- und WASM-Skripte vollständig. |
| Dateigröße | Avatare und Props unter den Standardlimits von 200 MB Downloadgröße und 500 MB entpackter Größe halten. Für Spieler mit niedrigeren Limits sind entsprechend kleinere Uploads erforderlich. |
| Darstellung bei ausgeblendetem Avatar | Das [Lookalike](/avatars/lookalikes) des Avatars prüfen, das anderen Spielern bei gefiltertem, ausgeblendetem oder noch nicht geladenem Avatar angezeigt wird. |
| GameObject-Tags | Die Funktion unabhängig von Tags gestalten. Alle Tags werden auf `Untagged` zurückgesetzt. |
| UnityEvents | Nur zulässige Ziele innerhalb des eigenen Inhalts aufrufen. |
| Gemeinsam genutzte Materialien | Berücksichtigen, dass Materialänderungen an allen Kopien sichtbar sind, sofern keine eigene Materialinstanz angelegt wurde (siehe oben). |

## Kameras mit Render-Zieltextur [#cameras-that-render-to-a-texture]

Sobald eine Kamera erstmals in eine `targetTexture` gerendert hat, koppelt das Spiel ihren Aktivierungszustand an das zugehörige GameObject. Wird dieses GameObject deaktiviert, wird eine zuvor aktive Kamera ausgeschaltet. Bei erneuter Aktivierung des GameObjects wird die Kamera wieder eingeschaltet, selbst wenn ein Skript oder eine Animation sie zwischenzeitlich deaktiviert hat. Wird die Komponente einer solchen Kamera bei inaktivem GameObject deaktiviert, ist daher damit zu rechnen, dass sie beim Aktivieren des GameObjects wieder eingeschaltet wird.

## Verwandte Themen [#related]

[Zulässige Komponenten](/cck/allowed-components) führt auf, welche Komponenten bei den einzelnen Inhaltstypen erhalten bleiben dürfen und wie sich entfernte Komponenten ermitteln lassen. Unter [Inhaltsgrenzen](/cck/content-limits) stehen die Grenzwerte pro Inhalt, unter [Layer](/cck/layers) die Layer-Regeln. [Lookalikes](/avatars/lookalikes) beschreibt, was Spieler sehen, wenn ein Avatar für sie nicht angezeigt wird. Die Seiten unter [CCK-Komponenten](/cck/components/) nennen die Filterkategorie der jeweiligen Komponente.
