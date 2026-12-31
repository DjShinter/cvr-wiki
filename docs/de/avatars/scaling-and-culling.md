---
title: "Skalierung und Culling"
description: "Universelle Skalierung in ChilloutVR (Bereich, generische Avatare, ältere Skalierung, OSC), Culling, Lookalikes und Entladen von Avataren anderer Spieler."
tags: [avatars, runtime, scaling, culling, network, osc]
source: "ABI_RC.Systems.AvatarScaling.UniversalScaling (Assembly-CSharp.dll)"
sourceHash: "b5d2b85bf110"
---

Jeder Avatar lässt sich im Spiel auch ohne eigenes Skalierungsmenü in der Größe verändern. Auf anderen Clients kann er je nach Bedarf ausgeblendet, durch sein Lookalike ersetzt oder mit weniger Netzwerkdaten versorgt werden. Beide Funktionen bestimmen, wie sich Änderungen an der Wurzelskalierung, am Animator und an der Gesichtsanimation eines Avatars auf anderen Clients auswirken.

## Universelle Skalierung [#universal-scaling]

Mit der universellen Skalierung lässt sich die Höhe für jeden Avatar festlegen. Als Höhe gilt die Augenhöhe in Metern. Beim Laden eines hochgeladenen Avatars übernimmt das Spiel die Y-Komponente der Einstellung View Position des [CVR Avatar](/cck/components/cvr-avatar) als natürliche Augenhöhe. Sie bildet die Grundlage für jede Skalierung.

### Wertebereich [#range]

Der zulässige Wertebereich richtet sich nach der Art des Zugriffs.

| Quelle | Wertebereich | Verwendung |
|--------|-------|---------|
| Spieler | `0.2` m bis `5` m | Regler Avatar Height im Main Menu (beginnt bei `0.25` m), zugehörige Schaltfläche zum Zurücksetzen, Skalierungsgeste und Schaltfläche Copy Height auf der Spielerseite |
| OSC | `0.01` m bis `10000` m | `/avatar/eyeheight`, siehe [OSC](/avatars/osc/) |

Im aktuellen Build können Welten die Skalierung nicht einschränken. Das Spiel sieht zwar einen von der Welt festgelegten Höhenbereich und eine Einstellung zur Sperrung der manuellen Skalierung vor, die über OSC als `/avatar/eyeheightmin`, `/avatar/eyeheightmax` und `/avatar/eyeheightscalingallowed` abrufbar sind. Da sich diese Einstellungen jedoch weder über das CCK noch über Lua oder WASM setzen lassen, liefern sie stets `0.2`, `5` und `true`. Skripte können die Höhe nur auslesen, in Lua mit `Avatar` und `GetHeight`, in WASM mit `GetInitialHeight()` und `GetCurrentHeight()` an einem `CVR.Player`, beispielsweise mit `LocalPlayer.PlayerObject.GetCurrentHeight()` (siehe [CVR-Bindungen](/wasm/api/cvr-bindings)).

Bei der VR-Skalierungsgeste werden beide Grip-Tasten gehalten (die Hände zu Fäusten geschlossen) und die Hände aufeinander zu oder voneinander weg bewegt. Bei deaktivierter Einstellung Invert Scale Gesture wird der Avatar größer, wenn sich die Hände einander nähern, und kleiner, wenn sie auseinanderbewegt werden. Der Tooltip im Menü beschreibt die Richtung umgekehrt. Ist Avatar Scale Gesture auf Grip + Trigger eingestellt, müssen zusätzlich beide Trigger gehalten werden. Während der Geste zeigt das Spiel die Höhe zwischen den Händen an. Beim Überschreiten der natürlichen Augenhöhe rastet die Skalierung auf dieser Höhe ein.

### Anwendung der Skalierung [#how-the-scale-is-applied]

Der lokale Client setzt in jedem Frame die Skalierung des Wurzelobjekts auf allen drei Achsen auf denselben Wert. Er ergibt sich aus der Y-Komponente der beim Upload verwendeten Wurzelskalierung, multipliziert mit dem Verhältnis der gewählten zur natürlichen Augenhöhe. Da nur die Y-Komponente berücksichtigt wird, wird auch eine ursprünglich ungleichmäßige Wurzelskalierung bei aktiver universeller Skalierung gleichmäßig. Nach einer Größenänderung passt das Spiel den Charakter-Collider (mindestens `0.05`), den Spielbereich, die tragbare Kamera, die Menüs und die Controller-Strahlen an.

An andere Spieler wird die Augenhöhe übertragen. Deren Clients berechnen die Skalierung ihrer Kopie des Avatars auf dieselbe Weise anhand der Augenhöhe und der Wurzelskalierung der jeweiligen Kopie. Die Spielerkapsel erhält eine Höhe von mindestens `0.5` m und einen Radius von `height / 6` (mindestens `0.05` m).

Dies gilt auch für generische Avatare. Die Clients anderer Spieler skalieren deren Wurzelobjekt anhand der übertragenen Augenhöhe und der Höhe der View Position des Avatars, sofern diese über null liegt. Die Übertragung der Körperhaltung per Netzwerk-IK setzt weiterhin einen humanoiden Avatar voraus. Wenn das Spiel auf dem lokalen Client keine IK für den Avatar einrichten kann (in der Praxis bei einem Avatar, dessen `Animator` kein humanoides Avatar-Asset zugewiesen ist), übermittelt der Client ihn als generischen Avatar. Andere Clients wenden dann keine Netzwerk-IK auf ihre Kopie an und zeigen anstelle eines humanoiden Lookalikes oder der Ersatzfigur das generische Ersatzmodell des Spiels an (siehe [Lookalikes](/avatars/lookalikes)).

Die Spielereinstellungen befinden sich unter Settings > Interactions > Avatar Scaling.

| Einstellung (Schlüssel) | Standardwert | Bedeutung |
|---------------|---------|---------|
| Detect Legacy Scaling (`ControlScalingDetectLegacy`) | an | Lässt die Skalierung durch eine eigene Animation des Avatars zu, siehe unten. |
| Persistent Height (`AvatarScalingPersistHeight`) | aus | Behält die gewählte Höhe bei einem Avatarwechsel und einem Neustart des Spiels bei. Bei deaktivierter Einstellung startet jeder Avatar mit seiner eigenen Augenhöhe. |
| Invert Scale Gesture (`GestureAvatarScaleInvert`) | aus | Kehrt die Bewegungsrichtung um, sodass der Avatar beim Auseinanderbewegen der Hände größer wird. |
| Smooth Scaling (`AvatarScalingSmooth`) | aus | Sorgt für einen fließenden Übergang zur neuen Höhe. |
| Avatar Scale Gesture (`GestureAvatarScale`) | Grip + Trigger | Disabled, Grip oder Grip + Trigger. |

Die zuletzt gewählte Höhe wird unter `AvatarHeight` gespeichert (`0`, wenn keine Höhe gespeichert ist).

### Ältere Skalierungsanimationen [#legacy-scaling-animations]

Ältere Avatare verwenden zur Größenänderung Menü-Toggles oder Regler, die die Wurzelskalierung animieren. Das Spiel erkennt solche Animationen, um Konflikte mit der universellen Skalierung zu vermeiden. Ist Detect Legacy Scaling aktiviert und erhält die Wurzelskalierung mehr als eine Sekunde nach der letzten Änderung durch die universelle Skalierung einen anderen als den vom Spiel gesetzten Wert, wechselt das Spiel in den Modus für ältere Skalierungsanimationen. Es überschreibt die Wurzelskalierung nicht mehr, lässt die Animation zu und passt die gespeicherte Höhe entsprechend an. Da diese Höhe an andere Spieler übertragen wird, sehen sie auch die animierte Größe.

Bei der nächsten Größenänderung über den Regler, die Geste oder OSC übernimmt die universelle Skalierung wieder die Kontrolle und überschreibt die Animation. Bei deaktivierter Einstellung Detect Legacy Scaling behält das Spiel durchgehend die Kontrolle, sodass Animationen der Wurzelskalierung wirkungslos bleiben. Die Erkennung ist auch während der ersten Sekunde nach dem Laden des Avatars gesperrt. Setzt ein Standardzustand die Wurzelskalierung, wird diese daher vom Spiel überschrieben.

### OSC-Adressen [#osc-endpoints]

Die Skalierung lässt sich über OSC steuern. Die schreibgeschützten Werte sind auch in OSCQuery aufgeführt. Weitere OSC-Funktionen sind unter [OSC](/avatars/osc/) dokumentiert.

| Adresse | Richtung | Typ | Bedeutung |
|---------|-----------|------|---------|
| `/avatar/eyeheight` | Eingang und Ausgang | float | Aktuelle Augenhöhe in Metern. Beim Empfang eines Float-Werts wird die Höhe gesetzt. Das Spiel sendet den Wert bei jeder Höhenänderung und nach einem Avatarwechsel. |
| `/avatar/eyeheightmin` | Ausgang | float | Kleinste vom Spieler wählbare Höhe. |
| `/avatar/eyeheightmax` | Ausgang | float | Größte vom Spieler wählbare Höhe. |
| `/avatar/eyeheightscalingallowed` | Ausgang | bool | Gibt an, ob die manuelle Skalierung zulässig ist. Im aktuellen Build immer `true`, siehe [Wertebereich](#range). |

### Einrichtung des Avatars [#what-to-do-as-a-creator]

1. Die View Position am [CVR Avatar](/cck/components/cvr-avatar) auf Augenhöhe setzen. Sie bestimmt die Augenhöhe, auf die sich jede Skalierung bezieht. Liegt die Blickposition zu hoch, wird der Avatar bei jeder gewählten Höhe zu klein dargestellt. Dies ist auch bei generischen Avataren relevant, da andere Clients diese nur skalieren, wenn die Höhe der View Position über null liegt.
2. Toggles und Regler zur Größenänderung entfernen, die die Wurzelskalierung animieren. Die universelle Skalierung übernimmt diese Funktion für alle Spieler. Bei deaktivierter Einstellung Detect Legacy Scaling bleibt die Animation wirkungslos.
3. Für Größeneffekte an einzelnen Teilen des Avatars ein untergeordnetes Objekt animieren. Nur die Skalierung des Wurzelobjekts wird überschrieben. Bei Positions- und Rotationsanimationen ebenso vorgehen. Das Spiel setzt die lokale Position und Rotation des Wurzelobjekts nach der Auswertung des `Animator` zurück, sowohl auf dem lokalen Client als auch auf anderen Clients (siehe [Override-Slots und Layer](/avatars/override-slots-and-layers)). Durch Animationen lassen sich deshalb nur untergeordnete Objekte wie die Armature bewegen.

Zum Testen lässt sich die Größe über den Regler Avatar Height ändern und im Spiegel kontrollieren. Anschließend lässt sich mit einem zweiten Client prüfen, ob andere Spieler dieselbe Größe sehen.

## Culling für Avatare anderer Spieler [#remote-avatar-culling]

Jeder Client entscheidet für jeden anderen Spieler, ob dessen Avatar dargestellt wird und wie viele Netzwerkdaten angefordert werden.

### Berücksichtigte Kameras [#cameras-that-count]

Das Spiel prüft jeden anderen Spieler anhand der lokalen Spielersicht und der tragbaren Kamera (einschließlich ihres Pfadmodus), sofern diese aktiviert sind. Von der tragbaren Kamera erfasste Spieler gelten daher auch dann als sichtbar, wenn der lokale Spieler in eine andere Richtung blickt. Spiegel und Kameras in Welten oder Props bleiben unberücksichtigt. Bei aktiviertem Cull Avatars by View wird ein Spieler außerhalb des Sichtbereichs (siehe unten) auch im Spiegel oder auf dem Bildschirm einer Weltkamera ausgeblendet.

Ein Spieler liegt im Sichtbereich, wenn sein Wurzelobjekt höchstens `3` m von einer der berücksichtigten Kameras entfernt ist oder der Winkel zur Blickrichtung einer Kamera weniger als etwa 101 Grad beträgt (Skalarprodukt von mindestens `-0.2`). Die Prüfung erfolgt anhand eines breiten Sichtkegels anstelle des Sichtfrustums. Bei allen folgenden Entfernungsangaben zählt der Abstand zur nächstgelegenen berücksichtigten Kamera.

### Gründe für das Ausblenden von Avataren [#why-an-avatar-gets-culled]

Die folgenden Einstellungen für das Culling befinden sich unter Settings > Content Filters > Avatar Distance Disabling. Sind alle drei Optionen deaktiviert, wird kein Avatar durch Culling ausgeblendet. Das Ausblenden nach Entfernung ist standardmäßig aktiv. Bei einer neuen oder zurückgesetzten Einstellungsdatei sind Disable Avatars at Distance mit `25` m und Filter Friends aktiviert. Da das Spiel alle Einstellungen einschließlich der Standardwerte speichert, behalten Spieler mit einer Einstellungsdatei aus der Zeit vor 2026.6.0 ihre gespeicherten Werte. Wurden diese Einstellungen nie geändert, gelten weiterhin die früheren Standardwerte: Das Ausblenden nach Entfernung ist bei einem eingestellten Abstand von `10` m deaktiviert und Freunde sind ausgenommen. Die folgende Tabelle enthält die Standardwerte des aktuellen Spiel-Builds.

| Grund | Einstellung (Schlüssel) | Standardwert | Regel |
|--------|---------------|---------|------|
| Entfernung | Disable Avatars at Distance (`ContentFilterBlockAvatarsAtDistance`), Entfernung unter Avatars Disable Distance (`ContentFilterBlockAvatarsAtDistanceDistance`, `5` bis `50` m) | an, `25` m | Jenseits der festgelegten Entfernung ausgeblendet. Ein ausgeblendeter Avatar erscheint wieder, sobald er sich `0.5` m innerhalb der Grenze befindet. |
| Sichtbereich | Cull Avatars by View (`ContentFilterBlockAvatarsOutsideView`) | aus | Außerhalb des Sichtbereichs ausgeblendet. |
| Rang | Use Max Avatar Limit (`ContentFilterBlockAvatarsUseMaximumLimit`), Anzahl unter Max Shown Avatar Limit (`ContentFilterBlockAvatarsMaximumLimit`, `5` bis `50`) | aus, `10` | Zeigt nur die nächstgelegenen Avatare bis zur festgelegten Höchstzahl. Bereits sichtbare Avatare werden bei der Einordnung um `1.5` m bevorzugt, damit sie an der Grenze nicht ständig ein- und ausgeblendet werden. |

Filter Friends (`ContentFilterBlockAvatarsAtDistanceDistanceFilterFriends`) ist standardmäßig aktiv, sodass auch Freunde nach Entfernung und Rang ausgeblendet werden. Durch Deaktivieren dieser Einstellung lassen sich Freunde von beiden Culling-Regeln ausnehmen. Ausgenommene Freunde werden bei der Höchstzahl nicht mitgezählt. Die frühere Einstellung zur Anzeige eines Platzhalter-Avatars in großer Entfernung gibt es nicht mehr. Ausgeblendete Avatare werden stattdessen als Lookalikes dargestellt.

Namensschilder unterliegen einem separaten Culling. Ein Namensschild ist sichtbar, solange sich der Spieler im Sichtbereich und in höchstens `25` m Entfernung befindet.

### Ablauf beim Ausblenden und Wiedereinblenden [#what-happens-when-an-avatar-is-culled]

Solange ein Avatar aufgrund der Entfernung oder des Rangs ausgeblendet ist, stellt der empfangende Client das [Lookalike](/avatars/lookalikes) des Spielers oder die Ersatzfigur mit der über Netzwerk-IK übertragenen Körperhaltung dar, sofern sich der Spieler im Sichtbereich befindet oder Cull Avatars by View deaktiviert ist. Wird ein Spieler durch Cull Avatars by View ausgeblendet, entfällt die Darstellung vollständig.

1. Im Frame des Ausblendens setzt das Spiel den Kernparameter `IsAnimatorEnabled` auf `false`. Der Animator wertet seinen Zustand mit diesem Wert noch einmal aus. Über diesen Parameter lässt sich ein geeigneter Zustand zum Einfrieren wählen (siehe [Animator-Parameter](/avatars/animator-parameters)).
2. Im nächsten Frame wird das Wurzelobjekt des Avatars deaktiviert und an seiner Stelle erscheint das Lookalike. Der Animator behält während der Deaktivierung seinen Zustand.
3. Solange der Avatar ausgeblendet ist, übernimmt der Client keine Kernparameter mehr aus den Bewegungsdaten des Spielers und empfängt keine Werte seiner [Advanced Avatar Settings](/avatars/aas-bookkeeping).
4. Beim Wiedereinblenden erscheint der Avatar am Ende des Frames, nachdem die über das Netzwerk empfangene Körperhaltung für diesen Frame übernommen wurde. Gleichzeitig verschwindet das Lookalike. Das Wurzelobjekt wird reaktiviert, `IsAnimatorEnabled` wieder auf `true` gesetzt, die aktuellen Werte der Advanced Avatar Settings werden übernommen, alle Kernparameter neu geschrieben und `CancelEmote` für einen Frame erzwungen.

Durch die Deaktivierung des Wurzelobjekts kommen alle Funktionen des Avatars zum Stillstand, darunter der Animator, Dynamic Bones und Magica Cloth (siehe [Dynamiksimulation](/avatars/dynamics)), Unity-Constraints, Partikel, Audioquellen, Lichtquellen, Lua-Skripte und Aktualisierungen von Custom Render Textures sowie alle weiteren Funktionen, die ein aktives GameObject voraussetzen. Funktionen außerhalb des Avatars bleiben aktiv. Dazu zählen die Spielerstimme, der weiterhin an die Spielerhöhe angepasste Spielerkapsel-Collider, das Namensschild, die Position des Wurzelobjekts, das anstelle des Avatars dargestellte Lookalike und die Netzwerkdaten (siehe [Interesse an Netzwerk-IK-Daten](#network-ik-interest)).

Bleibt ein Avatar aufgrund der Entfernung oder des Rangs länger ausgeblendet als unter Unload Hidden Avatars After festgelegt (Settings > Experimental > Remote Avatar Optimizations, `ExperimentalDormantAvatarSeconds`, Standardwert `60`, bei `0` bleibt der Avatar geladen), entlädt ihn das Spiel vollständig. Sobald er wieder in Reichweite ist, lädt das Spiel ihn erneut herunter und baut ihn neu auf. Culling nach Sichtbereich führt nie zum Entladen. Während der Avatar entladen ist, bleibt das Lookalike sichtbar. Sobald der Spieler wieder in Reichweite ist, erscheinen am Namensschild die Statusanzeigen Queued, Downloading N% und Loading, bis der Avatar wieder verfügbar ist. Ein erneut geladener Avatar startet mit neu eingerichteten Komponenten. Solange ein Spieler aus einem der drei Gründe ausgeblendet ist, wird der Download seines Avatars zurückgestellt. Betritt ein Spieler die Welt in großer Entfernung, bleibt daher bis zur Annäherung sein Lookalike sichtbar.

Bei einem sichtbaren Avatar eines anderen Spielers laufen die Animationen selbst dann weiter, wenn sich keiner seiner Renderer im Bild befindet. Das Spiel setzt den `Animator` aller Avatare, sowohl des lokalen Avatars als auch der Kopien anderer Spieler, auf Always Animate. Dadurch läuft der Zustandsautomat weiter und die Knochentransformationen werden weiterhin aktualisiert. Erst das spielinterne Culling nach Entfernung, Sichtbereich oder Rang hält die Animation an, indem der gesamte Avatar deaktiviert wird.

Bei aktiviertem Dehumanize Remote Avatars (im selben Einstellungsbereich, standardmäßig deaktiviert) entfernt der empfangende Client das Humanoid-Rig bei Avataren anderer Spieler mit höchstens 256 Layern und 1024 Parametern, solange deren Körperhaltung über Netzwerk-IK gesteuert wird. Während eines Emotes stellt der Client das Rig wieder her und behält den Zustand des Animators bei. Das Menü weist darauf hin, dass es bei Emotes zu Rucklern kommen kann und laufende Übergänge zurückgesetzt werden können.

## Interesse an Netzwerk-IK-Daten [#network-ik-interest]

Unabhängig vom Culling empfängt ein Client mit zunehmender Entfernung eines Spielers zu den berücksichtigten Kameras weniger Tracking-Daten. Bei ausgeblendetem Avatar oder außerhalb des Sichtbereichs wird die Datenmenge weiter reduziert. Die genauen Entfernungsstufen legt der Server fest.

Face-Tracking-, Eye-Tracking- und Fingerdaten werden nur für Spieler im Sichtbereich angefordert. Bei sinkendem Interesse entfallen zuerst die Gesichts- und Augendaten, danach die Fingerdaten. Auf den niedrigsten Stufen werden kaum mehr Daten als die des Wurzelobjekts übertragen und die Aktualisierungsrate für die Körperhaltung wird begrenzt. Bei einem ausgeblendeten Spieler, der als Lookalike dargestellt wird, erfolgt die Aktualisierung der Körperhaltung weiterhin mit der für die Entfernung üblichen Rate, allerdings ohne Gesichts-, Augen- oder Fingerdaten. Der reduzierte Interessenwert für ausgeblendete Avatare gilt nur bei Spielern, deren Darstellung vollständig entfällt (außerhalb des Sichtbereichs bei aktiviertem Cull Avatars by View).

Sobald keine Gesichtsdaten mehr für den Avatar eines anderen Spielers angefordert werden, deaktiviert das Spiel auf der empfangenen Kopie die Lippensynchronisierung und Augenbewegung. Viseme, Blinzeln, Augenbewegungen und Werte für [Face-Tracking per OSC](/avatars/osc-face-tracking) werden erst wieder aktualisiert, wenn der Spieler nahe genug und erneut im Sichtbereich ist. Das ist bei der Erstellung von Effekten zu berücksichtigen, die von Face-Tracking-Parametern abhängen. Aus großer Entfernung oder bei abgewandtem Blick bleiben diese Effekte für andere Spieler unbewegt.

## Verwandte Themen [#related]

Die [Animator-Parameter](/avatars/animator-parameters) umfassen `IsAnimatorEnabled` und die übrigen Kernparameter. [Lookalikes](/avatars/lookalikes) beschreibt die Darstellung ausgeblendeter Avatare auf anderen Clients, [OSC](/avatars/osc) die weiteren OSC-Funktionen. Die View Position wird am [CVR Avatar](/cck/components/cvr-avatar) festgelegt.
