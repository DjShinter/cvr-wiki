---
title: AAChair-Portierung
description: Kamishiros AAChair aus VRChat Udon für CVR WASM. Die Portierung nutzt CCK-Sitze und passt die Sitzhöhe anhand der Avatargröße an.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/AAChair/AutoAdjustSeat.cs
sourceHash: "292ecea62430"
---

AAChair ist ein Stuhl für VRChat, der seine Sitzhöhe an den Avatar anpasst. Dazu liest das Skript die Positionen der Knochen in Fuß, Unterschenkel und Oberschenkel. CVR WASM hat weder eine API für VRChat-Stationen noch Zugriff auf die Knochen anderer Spieler. Die Portierung verwendet daher einen `CVRSeat` aus dem CCK mit seinen UnityEvents. Den Versatz berechnet sie linear aus der Größe des lokalen Spielers, die `Player.GetCurrentHeight()` liefert.

## So funktioniert das Original

1. Der Spieler klickt auf den Stuhl. `Interact()` ruft `UseAttachedStation()` auf.
2. `OnStationEntered` übernimmt den Besitz, sendet die Anweisung „Collider deaktivieren“ an alle und setzt einen Bool-Parameter im `Animator` auf true.
3. Solange der Spieler sitzt, berechnet das Skript bei jedem `LateUpdate` den kleinsten `y`-Wert von vier Unterschenkelknochen und den kleinsten `z`-Wert von vier Fußknochen. Daraus berechnet es den Sitzversatz und setzt den Einstiegspunkt der Station.
4. `[UdonSynced]` überträgt den Versatz an die anderen Clients, damit der Sitz überall an derselben Position erscheint.

## Umsetzung in WASM

| Original | Portierung |
| --- | --- |
| `VRCStation` und `UseAttachedStation()` | `CVRSeat` aus dem CCK, `onEnterSeat` / `onExitSeat` → `OnSitClicked()` / `OnStandClicked()` |
| `GetBonePosition(HumanBodyBones.*)` | `Player.GetCurrentHeight()` (liefert nur einen Skalar) |
| Anpassung anhand einzelner Knochen | Lineare Anpassung mit `delta.y = (h − referenceHeight) * verticalGain` |
| `[UdonSynced]` und `RequestSerialization` | `BufferWriter` / `BufferReader` und `Networking.SendMessage(..., Reliable)` |
| `OnPlayerJoined` → erneut synchronisieren | Derselbe Ereignisname in WASM (einfache Methode) |

## Komponenten verbinden

1. Füge dem Wurzelobjekt des Stuhls `AutoAdjustSeat` hinzu.
2. Füge demselben GameObject einen `CVRSeat` aus dem CCK hinzu. Verbinde sein UnityEvent **On Enter Seat** mit `AutoAdjustSeat.OnSitClicked` und **On Exit Seat** mit `OnStandClicked`. `CVRSeat` löst diese Ereignisse nur auf dem Client des Spielers aus, der sich setzt oder aufsteht. Dieser Client berechnet den Versatz und sendet ihn an alle.
3. Weise den `Animator` und den Transform `enterPoint` zu. Das ist das Kindobjekt, das der Sitz als Ankerpunkt nutzt.
4. Setze `referenceHeight` auf die Avatargröße, auf die dein Sitz ausgelegt ist. `verticalGain` bestimmt, wie weit der Sitz für kleinere Avatare absinkt.

## Quellcode

Das Skript findest du unter [`examples/ports/AAChair/AutoAdjustSeat.cs`](/assets/examples/ports/AAChair/AutoAdjustSeat.cs). Der zuständige Client sendet den aktuellen Zustand des Sitzes bei `OnPlayerJoined` erneut, damit er auch bei später beitretenden Spielern stimmt. `Networking.GetInstanceOwner()` liefert im aktuellen Spielbuild keinen echten Spieler. Deshalb ermittelt jeder Client anhand von `Player.GetAllPlayers()` selbst, wer zuständig ist. Der Spieler mit der niedrigsten Netzwerk-ID ist auf allen Clients derselbe.
