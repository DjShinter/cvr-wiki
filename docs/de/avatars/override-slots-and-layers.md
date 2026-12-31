---
title: "Override-Slots und Layer"
description: "Clipnamen für Emotes, Toggles, Sitze und Kampftod (Emote1 bis Emote8, ToggleDefault, LocSitting), die ChilloutVR austauscht, und genutzte Animator-Layer."
tags: [avatars, animator, emotes, layers]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "78ce6c0ae1ce"
---

Emotes, die acht Toggle-Zustände, Sitzanimationen und die Todesanimation im Kampfsystem funktionieren über den Austausch von Clips im Controller unter Animation Overrides der Komponente [CVR Avatar](/cck/components/cvr-avatar). Das Spiel identifiziert jeden Slot anhand eines Clipnamens im Controller, der dem Override Controller zugrunde liegt. Der Slot funktioniert daher nur, wenn dieser Basis-Controller einen Clip mit genau diesem Namen enthält. Der Standard-Controller `AvatarAnimator` des CCK enthält alle erforderlichen Clips.

## Einrichtung des Controllers durch das Spiel [#how-the-game-sets-up-your-controller]

Beim Laden des Avatars weist das Spiel dem `Animator` am Wurzelobjekt den Controller aus Animation Overrides der Komponente CVR Avatar zu. Für unbelegte Slots setzt das Spiel den eigenen gleichnamigen Clip ein, sofern ein solcher vorhanden ist. Besitzt der Avatar keinen Override Controller und ist im `Animator` ein gewöhnlicher Animator Controller hinterlegt, ersetzt das Spiel diesen durch den Standard-Controller für Avatare. Die eigenen Layer gehen dabei verloren.

Unabhängig von den gespeicherten Einstellungen setzt das Spiel auch einige Optionen des `Animator` am Wurzelobjekt:

| Option | Wert |
|--------|-------|
| Apply Root Motion | Aus. Root Motion in Animationsclips bewegt den Spieler daher nie. |
| Update Mode | Normal (das CCK verweigert den Build bei jedem anderen Modus) |
| Keep Animator State On Disable | An. Zustände und Parameter bleiben beim Ausblenden des Avatars erhalten. |
| Culling Mode | Always Animate, sowohl am lokalen Avatar als auch an den Kopien auf anderen Clients |

Animationen können das Wurzelobjekt selbst (das GameObject mit CVR Avatar und dem `Animator`) weder verschieben noch drehen. Auf dem lokalen Client speichert das Spiel die lokale Position und Rotation des Wurzelobjekts vor der Auswertung des `Animator` und stellt beide unmittelbar danach wieder her. Dies gilt auch bei vom Spiel erzwungenen Aktualisierungen des `Animator`. Auf anderen Clients wird das Wurzelobjekt des Avatars in jedem Frame auf die Position und Rotation des Spielers zurückgesetzt. Ein Clip, der Position oder Rotation des Wurzelobjekts animiert, hat daher keine sichtbare Wirkung. Stattdessen lässt sich ein untergeordnetes Objekt wie das Skelett animieren. Die Skalierung des Wurzelobjekts wird nicht zurückgesetzt, sodass ältere Skalierungsanimationen weiterhin erkannt werden (siehe [Skalierung und Culling](/avatars/scaling-and-culling#legacy-scaling-animations)). Vor 2026.6.0 setzte das Spiel das Wurzelobjekt nicht zurück.

## Emote-Slots [#emote-slots]

| Slot | Standardclip |
|------|--------------|
| `Emote1` | `Wave` |
| `Emote2` | `Bow` |
| `Emote3` | `Die`, auch für die Todesanimation im Kampfsystem verwendet (siehe unten) |
| `Emote4` | `Backflip` |
| `Emote5` | `Point` |
| `Emote6` | `Sad` |
| `Emote7` | `Salute` |
| `Emote8` | `Dance` |

Auf der Seite für Avatar-Aktionen im Quick Menu enthält die Kategorie Emotes acht Schaltflächen. Jede Schaltfläche zeigt den Namen des eingesetzten Clips an. Bei einem unbelegten Slot erscheint der entsprechende Standardname aus der Tabelle. Der Clipname bestimmt damit die für Spieler sichtbare Beschriftung. Entspricht der Name einem der Standardnamen, behält die Schaltfläche das Symbol dieses Emotes. Bei anderen Namen erscheint das Symbol für benutzerdefinierte Emotes. Beim Betätigen einer Schaltfläche wird der Kernparameter `Emote` für 0,1 s auf die Slotnummer gesetzt. Der Controller muss bei diesem Wert einen Übergang ausführen (siehe [Animator-Parameter](/avatars/animator-parameters/)). Bewegt sich der Spieler während eines Emotes, wird `CancelEmote` gesetzt. Der Standard-Controller beendet darüber das Emote. Im Desktop-Modus lassen sich dieselben acht Emotes über die Zifferntasten 1 bis 8 abspielen.

## Toggle-Slots [#toggle-slots]

| Slot | Standardbeschriftung | Wert von `Toggle` |
|------|---------------------|----------------|
| `ToggleDefault` | Default | `0` |
| `ToggleState1` | State 1 | `1` |
| `ToggleState2` | State 2 | `2` |
| `ToggleState3` | State 3 | `3` |
| `ToggleState4` | State 4 | `4` |
| `ToggleState5` | State 5 | `5` |
| `ToggleState6` | State 6 | `6` |
| `ToggleState7` | State 7 | `7` |

Dieselbe Seite im Quick Menu enthält die Kategorie Toggles mit acht Schaltflächen. Bei Slots mit Clip-Override entspricht die Beschriftung dem eingesetzten Clipnamen, bei den übrigen dem Standardnamen. Eine Schaltfläche setzt den Kernparameter `Toggle` auf den zugehörigen Wert, der über die Bewegungsdaten an andere Spieler übertragen wird. Toggle-Zustände sind von den Advanced Avatar Settings unabhängig und beanspruchen keinen Teil ihres Synchronisierungsbudgets. Im Desktop-Modus lassen sich mit Strg und einer Zifferntaste von 1 bis 8 die Toggle-Zustände `0` bis `7` auswählen.

## Sitzanimationen: `LocSitting` [#seat-animations-locsitting]

Wenn die Aktion Sit At Position eines [CVR Interactable](/cck/components/cvr-interactable) in einer Welt oder an einem Prop eine Overwrite Sit Animation vorgibt, setzt das Spiel diesen Clip in den Slot `LocSitting` des Avatars ein, solange der Spieler dort sitzt. Beim Aufstehen wird der eigene Clip für `LocSitting` wiederhergestellt. Dies geschieht bei allen Kopien des Avatars, da andere Clients den Sitz anhand des Sitzzustands und des Sitzes ermitteln, an dem der Spieler befestigt ist. Wird der Avatar geladen oder gewechselt, während der Spieler sitzen bleibt, setzt das Spiel den Clip erneut ein. Vor 2026.4.0 erhielt nur die lokale Kopie des Avatars die Sitzanimation.

## Todesanimation im Kampfsystem: `Emote3` [#combat-death-animation-emote3]

In einer Welt mit einem [Combat System](/cck/components/combat-system) sehen andere Spieler eine Todesanimation am Avatar, wenn der Spieler kampfunfähig wird. Ihre Clients setzen den spieleigenen Todesanimationsclip in den Slot `Emote3` des Avatars ein, spielen Slot 3 ab und stellen nach Ablauf der im Combat System festgelegten Respawn Time den eigenen Clip für `Emote3` wieder her. Weder die Welt noch der Avatar bestimmen diesen Clip. Die lokale Kopie des Avatars spielt ihn nicht ab. Während der Animation ignorieren die Kopien auf anderen Clients die Werte von `Grounded` und `Emote` in den Bewegungsdaten.

## Vom Spiel verwendete Layer [#layers-the-game-uses]

| Layername | Verwendung im Spiel |
|------------|----------------------------|
| `Locomotion/Emotes` | Das Spiel ermittelt anhand des abgespielten Clips, ob ein Emote läuft. |
| `LeftHand` | Die Gewichtung wird während eines Emotes auf `0` und bei dessen Ende auf `1` gesetzt. |
| `RightHand` | Wie `LeftHand` |
| `Toggles` | Keine besondere Funktion. Der Name ist lediglich Bestandteil des Standard-Controllers. |

Ein Clip auf `Locomotion/Emotes` gilt als Emote, wenn sein Name `Emote` enthält oder einem der acht Emote-Namen entspricht. Dazu zählen die eigenen Clipnamen der Overrides und die Standardnamen (`Wave`, `Bow` und weitere) der unbelegten Slots. Solange ein solcher Clip läuft, deaktiviert das Spiel beide Hand-Layer auch bei eigenen Emotes, damit Handgesten die Emote-Animation nicht überlagern. Nach dem ersten Emote belässt das Spiel beide Hand-Layer bei einer Gewichtung von `1`, selbst wenn der Controller ursprünglich eine andere Gewichtung vorsah.

Die Kopien des Avatars auf anderen Clients prüfen den Clipnamen nicht. Der lokale Client übermittelt in den Bewegungsdaten, dass ein Emote abgespielt wird. Auf den anderen Clients werden die Hand-Layer daraufhin auf dieselbe Weise umgeschaltet. Die Kopien folgen während des Emotes nicht mehr der erfassten Tracking-Pose des Spielers und spielen das Emote bis zu seinem Ende über den eigenen `Animator` ab.

Damit ein Clip auf `Locomotion/Emotes` abgespielt werden kann, ohne die Hand-Layer zu deaktivieren, darf sein Name weder `Emote` enthalten noch einem Emote-Namen entsprechen. Da diese Bedingung beim Umbenennen eines Clips leicht verletzt werden kann, ist ein separater Layer für den Clip die sicherere Wahl.
