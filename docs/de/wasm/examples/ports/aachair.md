---
title: AAChair für CVR WASM
description: Die Portierung von Kamishiros AAChair aus VRChat Udon ersetzt Stationen und die Sitzanpassung anhand von Knochenpositionen durch CCK-Sitze und eine Anpassung anhand der Avatargröße.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/AAChair/AutoAdjustSeat.cs
sourceHash: "07814f6ae411"
---

AAChair ist ein Stuhl für VRChat, der seine Sitzhöhe anhand der Position der Knochen in Fuß, Unterschenkel und Oberschenkel an den Avatar anpasst. Da CVR WASM weder eine Stations-API noch Zugriff auf die Knochen anderer Spieler bietet, ersetzt die Portierung die Station durch die Aktion Sit At Position eines CVR Interactable, deren Sitzereignisse das Skript aufrufen. Der Sitzversatz wird linear aus der Größe des lokalen Spielers berechnet, die `Player.GetCurrentHeight()` liefert.

## Funktionsweise des Originals [#what-the-original-does]

1. Sobald der Spieler den Stuhl anklickt, löst `Interact()` den Aufruf von `UseAttachedStation()` aus.
2. Bei `OnStationEntered` übernimmt der Spieler den Besitz. Das Skript sendet die Anweisung "disable collider" an alle Clients und setzt einen booleschen Parameter im `Animator` auf true.
3. Solange der Spieler sitzt, ermittelt das Skript bei jedem `LateUpdate` den kleinsten `y`-Wert von vier Unterschenkelknochen und den kleinsten `z`-Wert von vier Fußknochen. Daraus berechnet es einen Sitzversatz und setzt die Position des Einstiegspunkts der Station.
4. Über `[UdonSynced]` wird der Versatz an die übrigen Clients übertragen, damit alle Betrachter dieselbe Sitzposition sehen.

## Umsetzung in CVR WASM [#port-strategy]

| Original | Portierung |
| --- | --- |
| `VRCStation` + `UseAttachedStation()` | Aktion Sit At Position eines CVR Interactable, On Enter Seat / On Exit Seat mit Weiterleitung an `OnSitClicked()` / `OnStandClicked()` |
| `GetBonePosition(HumanBodyBones.*)` | `Player.GetCurrentHeight()` (nur ein einzelner Größenwert) |
| Anpassung anhand einzelner Knochen | Linearer Versatz nach `delta.y = (h − referenceHeight) * verticalGain` |
| `[UdonSynced]` + `RequestSerialization` | `BufferWriter` / `BufferReader` + `Networking.SendMessage(..., Reliable)` |
| Erneute Synchronisierung über `OnPlayerJoined` | Gleichnamiges Ereignis in WASM (gewöhnliche Methode) |

## Einrichtung der Komponenten [#wiring]

1. `AutoAdjustSeat` zum Wurzelobjekt des Stuhls hinzufügen.
2. Dem Stuhl einen Collider und ein `CVR Interactable` hinzufügen. Einen Trigger On Interact Down mit der Aktion Sit At Position einrichten, das untergeordnete Objekt `enterPoint` als Sitting Location der Aktion festlegen und das Ereignis On Enter Seat mit `AutoAdjustSeat.OnSitClicked` sowie On Exit Seat mit `OnStandClicked` verbinden. Der Sitz folgt seiner Sitting Location, sodass sich der sitzende Spieler mitbewegt, sobald das Skript `enterPoint` verschiebt. Beide Ereignisse werden nur auf dem Client des Spielers ausgelöst, der sich setzt oder aufsteht. Dieser Client berechnet daher den Versatz und sendet ihn an alle.
3. Den `Animator` und den Transform `enterPoint` (das als Sitting Location festgelegte untergeordnete Objekt) zuweisen.
4. Unter `referenceHeight` die ideale Avatargröße für den Sitz einstellen. `verticalGain` bestimmt, wie weit der Sitz bei kleineren Avataren abgesenkt wird.

## Test im Spiel [#test-it]

Das Skript für den Stuhl ist für Welten vorgesehen. Da die Sitzposition an alle Clients gesendet wird, muss die Welt hochgeladen und mit zwei Clients betreten werden.

1. Mit dem ersten Client auf den Stuhl setzen. Der Sitz bewegt sich je nach Avatargröße nach oben oder unten. Der zweite Client zeigt dieselbe Sitzposition an.
2. Aufstehen. Der Sitz kehrt auf beiden Clients in seine Ruheposition zurück.
3. Mit einem weiteren Client beitreten, während ein Spieler auf dem Stuhl sitzt. Der Client übernimmt die aktuelle Sitzposition vom zuständigen Spieler.

## Quellcode [#source]

Das Skript steht unter [`examples/ports/AAChair/AutoAdjustSeat.cs`](/assets/examples/ports/AAChair/AutoAdjustSeat.cs). Der zuständige Client sendet in `OnPlayerJoined` den aktuellen Sitzzustand erneut an alle, damit ihn auch später beitretende Spieler übernehmen. Da `Networking.GetInstanceOwner()` im aktuellen Spiel-Build keinen tatsächlichen Spieler liefert, ermittelt jeder Client den zuständigen Spieler selbst. Dazu wird aus `Player.GetAllPlayers()` der Spieler mit der niedrigsten Netzwerk-ID gewählt, sodass alle Clients denselben Spieler bestimmen.
