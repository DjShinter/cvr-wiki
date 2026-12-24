---
title: "Skalierung und Culling"
description: "Universelle Avatar-Skalierung im aktuellen Spiel-Build, einschließlich Wertebereich, Anwendung, älteren Skalierungsanimationen und OSC-Adressen, sowie Culling und Netzwerkdrosselung für Avatare anderer Spieler."
tags: [avatars, runtime, scaling, culling, network, osc]
source: "ABI_RC.Systems.AvatarScaling.UniversalScaling (Assembly-CSharp.dll)"
sourceHash: "fc184f350df4"
---

Jeder Avatar lässt sich im Spiel skalieren, auch ohne eigenes Skalierungsmenü. Bei Avataren anderer Spieler kann der empfangende Client die Darstellung aussetzen oder weniger Netzwerkdaten anfordern. Beides wirkt sich darauf aus, wie die Skalierung des Wurzelobjekts, der Animator und die Gesichtsanimation auf anderen Clients dargestellt werden.

## Universelle Skalierung [#universal-scaling]

Mit der universellen Skalierung lässt sich die Höhe jedes Avatars einstellen. Als Höhe gilt die Augenhöhe in Metern. Beim Laden nimmt das Spiel den Y-Wert der View Position von [CVR Avatar](/cck/components/cvr-avatar) als natürliche Augenhöhe des Avatars. Jede Skalierung bezieht sich auf diesen Wert. Die Logik liegt in `ABI_RC.Systems.AvatarScaling.UniversalScaling` und `ABI_RC.Core.Player.PlayerSetup` in `Assembly-CSharp.dll`.

### Wertebereich [#range]

Der zulässige Bereich hängt von der Quelle der Anfrage ab.

| Quelle | Wertebereich | Verwendung |
|--------|-------|---------|
| Spieler | `0.2` m bis `5` m oder der engere Bereich einer Weltregel | Regler Avatar Scale, Skalierungsgeste, Zurücksetzen der Höhe und Copy Height auf der Spielerseite |
| Extern | `0.01` m bis `10000` m oder der festgelegte Weltbereich | OSC `/avatar/eyeheight` und Mods |
| Welt | `0.01` m bis `10000` m | Weltregeln |

Eine Weltregel kann die manuelle Skalierung sperren oder ihren Bereich eingrenzen. Beide Grenzen werden dabei auf `0.2` bis `5` m beschränkt. Beim Verlassen der Welt entfallen die Regeln. Hat die Welt die Höhe vorgegeben, wird die zuvor selbst gewählte Höhe wiederhergestellt. Im aktuellen Build lassen sich diese Regeln nur über Mods setzen. CCK, Lua und WASM bieten dafür keinen Zugriff. Bei gesperrter manueller Skalierung werden Anfragen von Spielern und über OSC ignoriert. Skripte können die Höhe lesen, aber nicht setzen (in Lua `Avatar` mit `GetHeight`, in WASM `GetInitialHeight` und `GetCurrentHeight`, siehe [CVR-Bindungen](/wasm/api/cvr-bindings)).

### Anwendung der Skalierung [#how-the-scale-is-applied]

Auf dem lokalen Client schreibt das Spiel `localScale` am Wurzelobjekt des Avatars in jedem Frame.

```csharp
float s = InitialScale.y * (height / initialEyeHeight);
AvatarTransform.localScale = new Vector3(s, s, s);
```

`InitialScale` ist die Skalierung des Wurzelobjekts beim Upload. Nur die Y-Komponente wird verwendet, sodass bei aktiver universeller Skalierung auch eine ursprünglich ungleichmäßige Skalierung auf allen Achsen denselben Wert erhält. Nach einer Änderung passt das Spiel den Charakter-Collider (mindestens `0.05`), den Spielbereich, die tragbare Kamera, die Menüs und die Controller-Strahlen an.

Die Höhe wird als Augenhöhe in den Netzwerkdaten des Wurzelobjekts übertragen. Andere Clients skalieren ihre Kopie des Avatars nach demselben Verfahren anhand der Augenhöhe und der Wurzelskalierung ihrer Kopie. Sie passen die Spielerkapsel auf eine Höhe von mindestens `0.5` m und einen Radius von `height / 6` (mindestens `0.05` m) an. Die Skalierung auf anderen Clients wird nur auf humanoide Avatare angewendet, da sie über das Netzwerk-IK-Rig läuft.

| Einstellungsschlüssel | Standardwert | Bedeutung |
|-------------|---------|---------|
| `AvatarHeight` | `0` (keine Höhe gespeichert) | Zuletzt gewählte Höhe in Metern. |
| `AvatarScalingPersistHeight` | `false` | Behält die Höhe beim Avatarwechsel bei. Ist die Option aus, startet jeder Avatar mit seiner eigenen Augenhöhe. |
| `AvatarScalingSmooth` | `false` | Geht fließend zur neuen Höhe über. |
| `GestureAvatarScale` | `2` | VR-Skalierungsgeste (`0` deaktiviert, `1` Grip, `2` Grip und Trigger). |
| `GestureAvatarScaleInvert` | `false` | Vertauscht die Handbewegungen zum Vergrößern und Verkleinern. |
| `ControlScalingDetectLegacy` | `true` | Erkennt Skalierungsanimationen, siehe unten. |

### Ältere Skalierungsanimationen [#legacy-scaling-animations]

Ältere Avatare skalieren sich über Menüschalter oder Regler, die `localScale` am Wurzelobjekt animieren. Um Konflikte mit der universellen Skalierung zu vermeiden, überwacht das Spiel solche Änderungen. Ist die Erkennung aktiv und ändert sich die Wurzelskalierung auf einen Wert, den das Spiel nicht geschrieben hat, wechselt es in den Legacy-Modus, sofern die letzte universelle Skalierungsänderung mehr als eine Sekunde zurückliegt. Es lässt die Animation zu und passt die gespeicherte Höhe an (`initialEyeHeight * animatedScale.y / InitialScale.y`). Da diese Höhe übertragen wird, sehen andere Spieler auch die animierte Größe.

Bei der nächsten Verwendung des Reglers, der Geste oder von OSC übernimmt die universelle Skalierung wieder und überschreibt die Animation. Bei deaktivierter Erkennung behält das Spiel durchgehend die Kontrolle, sodass Animationen der Wurzelskalierung wirkungslos bleiben. In der ersten Sekunde nach dem Laden des Avatars ist die Erkennung ebenfalls gesperrt. Ein Standardzustand, der die Wurzelskalierung setzt, wird daher überschrieben.

### OSC-Adressen [#osc-endpoints]

Das OSC-Avatar-Modul stellt die Skalierung bereit. Schreibgeschützte Werte erscheinen auch in OSCQuery. Weitere OSC-Funktionen sind unter [Face-Tracking per OSC](/avatars/osc-face-tracking) dokumentiert.

| Adresse | Richtung | Typ | Bedeutung |
|---------|-----------|------|---------|
| `/avatar/eyeheight` | Eingang und Ausgang | float | Aktuelle Augenhöhe in Metern. Ein Float setzt die Höhe als externe Anfrage. Das Spiel sendet den Wert bei jeder Höhenänderung und nach einem Avatarwechsel. |
| `/avatar/eyeheightmin` | Ausgang | float | Niedrigste wählbare Höhe. |
| `/avatar/eyeheightmax` | Ausgang | float | Höchste wählbare Höhe. |
| `/avatar/eyeheightscalingallowed` | Ausgang | bool | `false`, wenn eine Weltregel die Skalierung verbietet. Schreibzugriffe auf `/avatar/eyeheight` werden dann ignoriert. |

### Einrichtung am Avatar [#what-to-do-as-a-creator]

1. Die View Position auf [CVR Avatar](/cck/components/cvr-avatar) auf Augenhöhe setzen. Sie definiert die Ausgangshöhe für jede Skalierung. Liegt der Blickpunkt zu hoch, fällt der Avatar bei jeder gewählten Höhe zu klein aus.
2. Größenschalter und Regler entfernen, die die Wurzelskalierung animieren. Die universelle Skalierung steht allen Spielern zur Verfügung. Bei deaktivierter Legacy-Erkennung bleibt die Animation wirkungslos.
3. Für Größeneffekte an einzelnen Teilen des Avatars ein untergeordnetes Objekt animieren. Nur die Skalierung des Wurzelobjekts wird überschrieben.

## Culling für Avatare anderer Spieler [#remote-avatar-culling]

Jeder Client entscheidet für jeden anderen Spieler, ob er dessen Avatar rendert und wie viele Netzwerkdaten er anfordert. Dafür sind `ABI_RC.Systems.NetworkIK.NetworkPlayerSystem` und dessen `CullingJob` in `Assembly-CSharp.dll` zuständig.

### Berücksichtigte Kameras [#cameras-that-count]

Das Spiel prüft andere Spieler anhand einer Kameraliste. Sie umfasst die eigene Sicht (den aktiven Audio Listener) und bis zu acht wichtige Kameras. Die tragbare Kamera und die Pfadkamera melden sich als wichtig an. Avatare, die sie aufnehmen, gelten deshalb auch dann als im Sichtbereich, wenn die Spielersicht in eine andere Richtung zeigt. Nur aktive und aktivierte Kameras zählen. Spiegel stehen nicht auf der Liste.

Ein Spieler ist im Sichtbereich, wenn sein Wurzelobjekt höchstens `3` m von einer dieser Kameras entfernt ist oder der Winkel zur Blickrichtung einer Kamera weniger als etwa 101 Grad beträgt (Skalarprodukt von mindestens `-0.2`). Der Test verwendet damit einen breiten Kegel und prüft kein Sichtfrustum. Für alle nachfolgenden Entfernungen zählt die jeweils nächste berücksichtigte Kamera.

### Warum wird ein Avatar ausgeblendet? [#why-an-avatar-gets-culled]

Das Ausblenden von Avataren muss in den Inhaltsfiltern des Betrachters aktiviert werden. Sind alle drei Optionen aus, wird kein Avatar durch Culling ausgeblendet.

| Grund | Einstellungsschlüssel | Standardwert | Regel |
|--------|-------------|---------|------|
| `Distance` | `ContentFilterBlockAvatarsAtDistance`, Entfernung in `ContentFilterBlockAvatarsAtDistanceDistance` | aus, `10` m | Jenseits der Entfernung ausgeblendet. Wird erst `0.5` m innerhalb der Grenze wieder eingeblendet. |
| `View` | `ContentFilterBlockAvatarsOutsideView` | aus | Außerhalb des Sichtbereichs ausgeblendet. |
| `Rank` | `ContentFilterBlockAvatarsUseMaximumLimit`, Anzahl in `ContentFilterBlockAvatarsMaximumLimit` | aus, `10` | Zeigt nur die nächstgelegenen Avatare bis zur Höchstzahl. Bereits sichtbare Avatare erhalten einen Vorsprung von `1.5` m, damit sie an der Grenze nicht flackern. |

Freunde sind vom Culling nach Entfernung und Rang ausgenommen, sofern der Betrachter `ContentFilterBlockAvatarsAtDistanceDistanceFilterFriends` nicht aktiviert. Ausgenommene Freunde belegen keinen Platz in der Rangliste.

Namensschilder werden separat ausgeblendet. Ein Namensschild ist sichtbar, solange der Spieler im Sichtbereich und höchstens `25` m entfernt ist.

### Ablauf beim Ausblenden und Wiedereinblenden [#what-happens-when-an-avatar-is-culled]

1. Im Frame des Ausblendens setzt das Spiel den Kernparameter `IsAnimatorEnabled` auf `false`. Der Animator wertet den Zustand mit diesem Wert noch einmal aus. Über den Parameter lässt sich ein geeigneter Zustand zum Einfrieren wählen (siehe [Animator-Parameter](/avatars/animator-parameters)).
2. Im nächsten Frame wird das Wurzel-GameObject des Avatars deaktiviert. Der Animator behält seinen Zustand.
3. Während der Avatar ausgeblendet ist, übernimmt der Client keine Kernparameter aus dem Bewegungspaket und meldet sich vom Stream der [Advanced Avatar Settings](/avatars/aas-bookkeeping) des Spielers ab.
4. Beim Wiedereinblenden wird das Wurzelobjekt aktiviert und `IsAnimatorEnabled` wieder auf `true` gesetzt. Gepufferte AAS-Werte werden übernommen, alle Kernparameter neu geschrieben und `CancelEmote` für einen Frame erzwungen.

Mit dem Wurzelobjekt stehen alle Funktionen des Avatars still, die aktive GameObjects voraussetzen. Dazu gehören der Animator, Dynamic Bones und Magica Cloth (siehe [Dynamiksimulation](/avatars/dynamics)), Unity-Constraints, Partikel, Audioquellen, Lichter, Lua-Skripte und Aktualisierungen von Custom Render Textures. Außerhalb des Avatars bleiben Spielerstimme, Spielerkapsel-Collider, Namensschild, Position des Wurzelobjekts und Netzwerkdaten bei reduziertem Interesse aktiv. Die Spielerkapsel wird weiterhin anhand der übertragenen Höhe skaliert.

Bleibt ein Avatar durch Entfernung oder Rang länger ausgeblendet als in `ExperimentalDormantAvatarSeconds` festgelegt (Standard `60`), entlädt das Spiel ihn vollständig. Sobald er wieder in Reichweite ist, lädt das Spiel ihn erneut herunter und baut ihn neu auf. Culling nach Sichtbereich entlädt den Avatar nie.

Auch sichtbare Avatare anderer Spieler unterliegen dem Culling von Unity. Das Spiel setzt ihren Animator auf Cull Update Transforms. Der Zustandsautomat läuft daher außerhalb des Bildes weiter, während Knochen nicht geschrieben werden, solange keiner der Renderer des Avatars sichtbar ist.

## Interesse an Netzwerk-IK-Daten [#network-ik-interest]

Unabhängig vom Ausblenden meldet jeder Client dem Spielserver, welche Daten er für jeden anderen Spieler benötigt. Der Interessenwert ergibt sich aus der Entfernung zur nächsten berücksichtigten Kamera, der Darstellung des Avatars und seinem Standort im Sichtbereich. Eine Hysterese von `0.5` m verhindert ständige Wechsel an der Grenze. Geänderte Werte werden höchstens alle `0.15` s gemeldet. Der Server senkt Größe und Rate der Netzwerk-IK-Pakete des jeweiligen Spielers entsprechend, ähnlich wie bei der Steuerung des Sprachdatenstroms.

Gesichts-, Augen- und Fingerdaten werden nur für Spieler im Sichtbereich angefordert. Bei sinkendem Interesse entfallen zuerst Gesichts- und Augendaten und dann Fingerdaten. Auf den niedrigsten Stufen enthält das Paket kaum mehr als das Wurzelobjekt. Muskelaktualisierungen für den Körper werden gedrosselt. Für ausgeblendete Avatare gilt ein eigener reduzierter Interessenwert. Die genauen Entfernungsstufen gehören zum Serverprotokoll und sind in `Assembly-CSharp.dll` nicht öffentlich zugänglich.

Umfasst das Interesse für einen Avatar keine Gesichtsdaten mehr, deaktiviert das Spiel an dieser Kopie die Komponenten für Lippensynchronisierung und Augenbewegung. Viseme, Blinzeln, Augenbewegungen und Werte für [Face-Tracking per OSC](/avatars/osc-face-tracking) werden erst wieder aktualisiert, sobald der Spieler nahe genug und im Sichtbereich ist. Effekte, die von Face-Tracking-Parametern abhängen, bewegen sich daher bei Spielern in großer Entfernung oder hinter dem Betrachter nicht.

## Verwandte Themen [#related]

Die [Animator-Parameter](/avatars/animator-parameters) führen `IsAnimatorEnabled` und die übrigen Kernparameter auf. [Face-Tracking per OSC](/avatars/osc-face-tracking) beschreibt weitere OSC-Funktionen. Die View Position wird in [CVR Avatar](/cck/components/cvr-avatar) festgelegt.
