---
title: AAChair für CVR WASM
description: Die Portierung von Kamishiros AAChair aus VRChat Udon ersetzt die Station durch einen CCK-Sitz und berechnet die Sitzhöhe anhand der Avatargröße.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/AAChair/AutoAdjustSeat.cs
sourceHash: "292ecea62430"
---

AAChair ist ein Stuhl für VRChat, der seine Sitzhöhe anhand der Position der Knochen in Fuß, Unterschenkel und Oberschenkel an den Avatar anpasst. Da CVR WASM weder eine Stations-API noch Zugriff auf die Knochen anderer Spieler bietet, bindet die Portierung einen `CVRSeat` aus dem CCK über dessen UnityEvents ein. Den Sitzversatz berechnet sie linear aus der Größe des lokalen Spielers, die `Player.GetCurrentHeight()` liefert.

## Funktionsweise des Originals [#what-the-original-does]

1. Sobald der Spieler den Stuhl anklickt, löst `Interact()` den Aufruf von `UseAttachedStation()` aus.
2. Bei `OnStationEntered` geht der Besitz an den Spieler über. Das Skript sendet die Anweisung zum Deaktivieren des Colliders an alle und setzt einen Bool-Parameter im `Animator` auf true.
3. Solange der Spieler sitzt, ermittelt das Skript bei jedem `LateUpdate` den kleinsten `y`-Wert von vier Unterschenkelknochen und den kleinsten `z`-Wert von vier Fußknochen. Aus diesen Werten berechnet es den Sitzversatz und setzt den Einstiegspunkt der Station.
4. Über `[UdonSynced]` wird der Versatz an die übrigen Clients übertragen, damit der Sitz auf allen Clients an derselben Position erscheint.

## Umsetzung in CVR WASM [#port-strategy]

| Original | Portierung |
| --- | --- |
| `VRCStation` und `UseAttachedStation()` | `CVRSeat` aus dem CCK mit Weiterleitung von `onEnterSeat` / `onExitSeat` an `OnSitClicked()` / `OnStandClicked()` |
| `GetBonePosition(HumanBodyBones.*)` | `Player.GetCurrentHeight()` liefert nur einen einzelnen Größenwert. |
| Anpassung anhand einzelner Knochen | Linearer Höhenversatz nach `delta.y = (h − referenceHeight) * verticalGain` |
| `[UdonSynced]` und `RequestSerialization` | Serialisierung mit `BufferWriter` / `BufferReader` und Versand mit `Networking.SendMessage(..., Reliable)` |
| Erneute Synchronisierung über `OnPlayerJoined` | Gleichnamiges Ereignis in WASM, umgesetzt als gewöhnliche Methode |

## Einrichtung der Komponenten [#wiring]

1. `AutoAdjustSeat` zum Wurzelobjekt des Stuhls hinzufügen.
2. Demselben GameObject einen `CVRSeat` aus dem CCK hinzufügen und das UnityEvent **On Enter Seat** mit `AutoAdjustSeat.OnSitClicked` sowie **On Exit Seat** mit `OnStandClicked` verbinden. Da `CVRSeat` diese Ereignisse nur auf dem Client des Spielers auslöst, der sich setzt oder aufsteht, berechnet dieser Client den Versatz und sendet ihn an alle.
3. Den `Animator` und den Transform `enterPoint` zuweisen. Letzterer gehört zu dem untergeordneten GameObject, das als Ankerpunkt des Sitzes dient.
4. Unter `referenceHeight` die Avatargröße einstellen, für die der Sitz ohne Höhenversatz ausgelegt ist. `verticalGain` bestimmt, wie weit der Sitz bei kleineren Avataren abgesenkt wird.

## Quellcode [#source]

Das Skript steht unter [`examples/ports/AAChair/AutoAdjustSeat.cs`](/assets/examples/ports/AAChair/AutoAdjustSeat.cs). In `OnPlayerJoined` sendet der zuständige Client den aktuellen Sitzzustand erneut an alle, damit ihn auch später beitretende Spieler übernehmen. Da `Networking.GetInstanceOwner()` im aktuellen Spiel-Build keinen tatsächlichen Spieler liefert, wählt jeder Client aus `Player.GetAllPlayers()` den Spieler mit der niedrigsten Netzwerk-ID. So kommen alle Clients zum selben Ergebnis.
