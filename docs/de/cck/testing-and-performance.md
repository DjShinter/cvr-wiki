---
title: "Werkzeuge für Tests und Leistungsanalyse"
description: "Werkzeuge zum Testen und Optimieren von Inhalten im Spiel, darunter Shader Performance Viewer, Non-SPI-Warnungen, MockHMD, Laufzeit-Gizmos, lokale Testinhalte, Offline-Props und Startoptionen."
tags: [cck, testing, performance, debugging, shaders]
source: "ABI_RC.Systems.ShaderPerformanceViewer.ShaderPerformanceViewer (Assembly-CSharp.dll)"
sourceHash: "08a196c60258"
---

ChilloutVR enthält Werkzeuge, mit denen Inhalte direkt im Spiel geprüft werden können. Die folgenden Abschnitte beschreiben, wo die Werkzeuge zu finden sind, was sie anzeigen und wie sich lokale Tests für andere Spieler auswirken.

Die meisten Rendering-Werkzeuge befinden sich im Quick Menu auf der Registerkarte Toolbox in der Kategorie Developer Tools. Dazu gehören Toggle MockHMD, Force Multi-Pass und die Seite Shader Performance Viewer.

## Shader Performance Viewer [#shader-performance-viewer]

Der Shader Performance Viewer legt eine Heatmap mit den Shader-Kosten über die Spielansicht, im Desktop-Modus wie in VR. Die Seite Shader Performance Viewer befindet sich unter Quick Menu, Toolbox, Developer Tools. Der große Schalter oben auf der Seite aktiviert oder deaktiviert die Anzeige.

Beim Ein- und Ausschalten wird die aktuelle Welt neu geladen. Der Schalter bleibt nach jeder Betätigung fünf Sekunden gesperrt. Beim ersten Einschalten in einer Sitzung bereitet das Spiel vor dem Laden der Welt alle Shader vor. Das erste Neuladen kann daher deutlich länger dauern. Das Protokoll enthält die Dauer in einer Zeile, die mit `Shader warmup completed in` beginnt.

Der Viewer hat vier Ansichten. Es ist jeweils nur eine aktiv, und deren Schaltfläche ist ausgegraut. Die Standardansicht ist Instructions.

| Ansicht | Anzeige je Pixel | Standardbereich der Heatmap |
| --- | --- | --- |
| Instruction Visualizer | Gesamtzahl der Shader-Anweisungen für das Pixel, summiert über alle Draw Calls, die es betreffen. | 8192 |
| Texture Fetch Visualizer | Anzahl der Texturabfragen, die Shader für das Pixel ausgeführt haben. | 256 |
| Overdraw Visualizer | Anzahl der Schreibvorgänge auf das Pixel. | 128 |
| Surface Instruction Visualizer | Anzahl der Anweisungen nur des letzten Draw Calls, der das Pixel geschrieben hat. Die Anzeige entspricht damit den Shader-Kosten der sichtbaren Oberfläche. | 2048 |

Der Regler Heatmap Range legt den Wert am oberen Ende der Heatmap fest. Die Skala ist exponentiell (`2^(16 × slider)`) und reicht von 16 bis 65536. Der aktuelle Wert steht über dem Regler. Werte oberhalb des Bereichs erscheinen cyanfarben. Bei jedem Ansichtswechsel springt der Regler auf den Tabellenwert der gewählten Ansicht zurück.

Die Ansichten lassen sich in dieser Reihenfolge nutzen.

1. Den Avatar oder die Welt laden und die übliche Betrachtungsposition einnehmen.
2. Den Viewer einschalten und warten, bis die Welt neu geladen ist.
3. Mit Surface Instruction das aufwendigste einzelne Material ermitteln und anschließend zu Instructions wechseln, um die Gesamtkosten übereinanderliegender transparenter Effekte zu sehen.
4. Partikel, Haarflächen, Fellschichten und übereinanderliegende transparente Ebenen in Overdraw prüfen. Dort kommt es häufig zu mehrfachen Schreibvorgängen pro Pixel.
5. Den Viewer nach dem Test ausschalten. Die Welt wird dabei erneut geladen.

## Inhalte ohne Unterstützung für Single Pass Instanced [#content-without-single-pass-instanced-support]

Das Spiel rendert VR stereoskopisch mit Single Pass Instanced (SPI). Ältere Inhalte aus der Zeit vor der Umstellung können in VR fehlerhaft erscheinen, etwa nur auf einem Auge. Die API speichert für jeden Upload eine Kompatibilitätsversion (`NotSpi`, `ShouldBeSpi` oder `Unity2022` in `ABI_RC.Core.Networking.API.Responses.CompatibilityVersions`). Das Spiel warnt bei `NotSpi` und wendet eine Kompatibilitätsmaßnahme an. Die Kennzeichnung kommt aus dem Upload. Einzelne Shader werden für diese Warnung nicht geprüft.

| Situation | Verhalten |
| --- | --- |
| Detailseiten für Avatare und Props | Die Seite erhält die Kennzeichnung `NotSpi`, damit das Menü vor dem Anlegen oder Spawnen warnen kann. |
| Weltdetails | Die Weltdaten enthalten dieselbe Kennzeichnung. |
| Wechsel zu VR in einer `NotSpi`-Welt | Der Dialog „NonSpi World Detected“ weist auf langsameres Multi-Pass-Rendering hin und darauf, dass Shader von Avataren und Props in dieser Welt nicht ausgetauscht werden. |
| `NotSpi`-Welt in VR | Das Spiel rendert im manuellen Multi-Pass-Verfahren. |
| `NotSpi`-Avatare und -Props in einer SPI-Welt in VR | Das Spiel ersetzt ihre Shader, soweit geeignete Ersatz-Shader verfügbar sind. Im Protokoll erscheint die Inhaltsfilterzeile `AF0010`, beschrieben unter [Spielprotokolle](/logs/). |
| Desktop | Keine Kompatibilitätsmaßnahme. |

Auch Materialien, die erst durch einen animierten Materialwechsel zum Einsatz kommen, durchlaufen denselben Shader-Filter wie die Ausgangsmaterialien eines Objekts.

Force Multi-Pass unter Developer Tools erzwingt das manuelle Multi-Pass-Verfahren für jede Welt, als wäre sie als `NotSpi` gekennzeichnet. Die Einstellung wirkt nur in VR, verdoppelt den Rendering-Aufwand und erfordert beim ersten Einschalten eine Bestätigung. Damit lässt sich die Darstellung mit und ohne das Ersatzverfahren vergleichen.

## MockHMD [#mockhmd]

MockHMD simuliert stereoskopisches VR-Rendering mit linkem und rechtem Auge im Desktop-Modus. So lässt sich prüfen, ob Shader in Stereo korrekt dargestellt werden, ohne ein Headset zu verwenden. Die Funktion wird unter Developer Tools mit Toggle MockHMD umgeschaltet. Das Spiel fordert eine Bestätigung und fragt bei aktivem VR ein zweites Mal nach, da der Wechsel VR beendet. Erneutes Betätigen führt zurück zum normalen Desktop-Modus.

Bei aktivem MockHMD bleiben Steuerung und Menüs im Desktop-Modus. Da die beschriebenen Non-SPI-Korrekturen in diesem Modus ausbleiben, lässt sich die Stereo-Darstellung der ursprünglichen Shader prüfen. Ältere Inhalte anderer Ersteller können deshalb bei aktivem MockHMD fehlerhaft aussehen.

Die Startoption `--xrloader=mockhmd` startet das Spiel direkt in MockHMD. WASM-Skripte können diesen Rendermodus der Kamera über `CVRCameraRenderingMode.MockHMD` erkennen (siehe [CVR Camera](/wasm/api/cvr-camera)).

## Laufzeit-Gizmos [#runtime-gizmos]

Laufzeit-Gizmos zeichnen im Spiel die Form und den Zustand verschiedener CCK-Komponenten, etwa Triggerbereiche, Pointer-Formen, Greifbereiche für Pickups, Interaktionsreichweiten, Movement Parents, Physics Influencer und Schadensstrahlen. Standardmäßig sind sie aus. In den experimentellen Einstellungen lassen sie sich insgesamt und nach Typ einzeln einschalten.

| Einstellung | Standard | Wirkung |
| --- | --- | --- |
| Gizmos enabled (`ExperimentalGizmosEnabled`) | aus | Hauptschalter. Im ausgeschalteten Zustand wird nichts gezeichnet. |
| Always on top (`ExperimentalGizmosAlwaysOnTop`) | aus | Zeichnet Gizmos über Geometrie, sodass sie nicht von ihr verdeckt werden. |
| Show text (`ExperimentalGizmosShowText`) | an | Zeichnet die Textbeschriftungen bestimmter Gizmos. |
| Show Own Gizmos (`ExperimentalGizmosDrawLocalAvatar`) | an | Zeichnet Gizmos für Objekte am eigenen Avatar. Die Option lässt sich abschalten, wenn eigene Trigger und Pointer die Sicht auf andere Gizmos verdecken. |

Die einzelnen Typ-Schalter sind standardmäßig eingeschaltet.

| Einstellung für den Gizmo-Typ | Geltungsbereich |
| --- | --- |
| `ExperimentalGizmosShowPhysicsInfluencer` | [Physics Influencer](/cck/components/physics-influencer) |
| `ExperimentalGizmosShowPointer` | Pointer (alle Kontaktsender, siehe [CVR Pointer](/cck/components/cvr-pointer)) |
| `ExperimentalGizmosShowAdvancedAvatarTrigger` | Trigger an Avataren ([CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger)) |
| `ExperimentalGizmosShowSpawnableTrigger` | Trigger an Props ([CVR Spawnable Trigger](/cck/components/cvr-spawnable-trigger)) |
| `ExperimentalGizmosShowInteractable` | [CVR Interactable](/cck/components/cvr-interactable) |
| `ExperimentalGizmosShowMovementParent` | [CVR Movement Parent](/cck/components/cvr-movement-parent) |
| `ExperimentalGizmosShowPickupObject` | [CVR Pickup Object](/cck/components/cvr-pickup-object) |
| `ExperimentalGizmosShowForceApplicator` | [Force Applicator](/cck/components/force-applicator) |
| `ExperimentalGizmosShowDamageRaycaster` | [CVR Damage Raycaster](/cck/components/cvr-damage-raycaster) und Schadenszahlen an [Object Health](/cck/components/object-health) |
| `ExperimentalGizmosShowLeg` | [CVR Leg](/cck/components/cvr-leg) |
| `ExperimentalGizmosShowWheels` | [CVR Wheel Controller](/cck/components/cvr-wheel-controller) und [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller) |
| `ExperimentalGizmosShowLUA` | Lua-Skripte, die eigene Gizmos zeichnen (siehe [DebugAPI](/lua/api/debug-api)) |

Gizmos für Pointer und Trigger stammen aus dem Kontaktsystem und werden nur für Kontakte im Umkreis von 15 m um die Kamera gezeichnet. Trigger-Gizmos werden für Trigger an Avataren und Props angezeigt.

Show Own Gizmos wirkt über den Layer. Ist die Option aus, werden Gizmos auf Layer 8 ausgeblendet, dem Spieler-Layer des eigenen Avatars.

### Gizmos eines einzelnen Objekts ausblenden [#hiding-one-objects-gizmo]

Steht `[NoGizmo]` an beliebiger Stelle im Namen eines GameObjects, zeichnet das Spiel für die Komponenten dieses Objekts keine Laufzeit-Gizmos. Die Prüfung berücksichtigt Groß- und Kleinschreibung und läuft einmal, wenn die Komponente erstmals aktiviert wird. Eine Umbenennung zur Laufzeit hat daher keine Wirkung. Die Regel gilt für Komponenten, die selbst ein Laufzeit-Gizmo registrieren, also Interactables, Pickups, Movement Parents, Physics Influencer, Force Applicator, Damage Raycaster, Beine, Räder und Lua-Behaviours. Pointer- und Trigger-Gizmos werden vom Kontaktsystem gezeichnet, das den Namen nicht auswertet.

## Lokale Test-Builds [#testing-local-builds]

Build & Test im CCK baut den Inhalt und übergibt das Bundle über einen Link der Form `chilloutvr://test/...` an das laufende Spiel. So lassen sich Avatare, Welten und Props ohne Upload testen. Im HUD erscheint „Loading local test avatar“, „Loading local test prop“ oder „Loading local test world“.

Eine lokale Testwelt trennt zunächst die Verbindung zur aktuellen Instanz. Die lokale Testinstanz enthält nur den lokalen Spieler, und auf der Instanzdetailseite steht lediglich, dass keine Details verfügbar sind.

### Lokale Testavatare in Online-Instanzen [#local-test-avatars-and-other-players]

Wird in einer Online-Instanz ein lokaler Testavatar geladen, meldet das Spiel dem Server den Wechsel als lokalen Test. Das Bundle wird dabei nicht übertragen. Andere Spieler laden den Test-Build nie herunter. Ihre Clients zeigen stattdessen den Ersatzavatar für nicht ladbare Inhalte mit der Kennzeichnung „Content Incompatible“.

Solange ein lokaler Testavatar getragen wird, sendet das Spiel keine Advanced Avatar Settings. Andere Spieler erhalten daher keine Parameterwerte. Avatarwechsel sind ratenbegrenzt. Bei zu schnellen Build- und Testwechseln zeigt das HUD „Switching avatar too fast“ und „Others still see your previous avatar“ an.

Beim erneuten Laden eines lokalen Testavatars liest das Spiel dieselbe lokale Datei und ruft den zuletzt hochgeladenen Avatar nicht ab. Fehlt die Datei, wird nichts neu geladen und das Protokoll hält den Grund fest. Das kann vorkommen, weil das CCK beim Erstellen eines neuen Test-Bundles das vorherige löscht.

## Offline-Spawnen von Props [#spawning-props-offline]

Hochgeladene Props lassen sich ohne Verbindung zu einer Instanz spawnen, etwa in einer lokalen Testwelt. Das Spiel ruft die Prop-Details aus der API ab und spawnt das Prop ausschließlich lokal. Es wird nichts synchronisiert. Der lokale Spieler gilt als derjenige, der das Prop gespawnt hat, sodass Logik für den Besitzer ausgeführt wird.

Die üblichen Prüfungen gelten weiterhin. Die Welt muss Props zulassen, der Inhaltsfilter muss sie erlauben, die Welt darf sie für den Spieler nicht ausblenden und das persönliche Prop-Limit zählt auch Offline-Props.

Offline-Props und Instanz-Props bleiben getrennt. Beim Verbinden mit einer Instanz werden offline gespawnte Props zerstört. Beim Trennen der Verbindung werden die in der Instanz gespawnten Props zerstört.

## Startoptionen für Tests [#launch-options-for-testing]

Startoptionen werden in Steam in den Eigenschaften des Spiels eingetragen. [ChilloutVR unter Linux](/linux) führt die Video- und VR-Optionen auf.

| Startoption | Wirkung |
| --- | --- |
| `--xrloader=mockhmd` | Startet das Spiel im MockHMD-Modus. |
| `--safe-mode` | Lädt den Standardavatar und die Standard-Home-Welt anstelle der eigenen und deaktiviert die Einstellung für den OSC-Server. Das hilft, wenn der eigene Avatar oder die Home-Welt das Spiel zum Absturz bringt. Werden nach der Anmeldung beim Betreten der Welt Left Ctrl, Left Shift und S gedrückt gehalten, werden auch ohne Startoption der Standardavatar und die Standard-Home-Welt geladen. |
| `--profile=<name>` | Speichert die Anmeldedaten in einer separaten Datei für den Profilnamen. Ein Testkonto kann damit parallel zum Hauptkonto angemeldet bleiben. In Dateinamen unzulässige Zeichen werden entfernt. |
| `--videoplayer-debug` | Aktiviert die ausführliche Protokollierung im VLC-Backend, etwa zur Fehlersuche bei Videoplayern in Welten. |
