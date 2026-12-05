---
title: Portering av AAChair
description: Kamishiros AAChair (VRChat Udon) portert til CVR WASM med CCK-seter som tilpasses avatarhøyden.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/AAChair/AutoAdjustSeat.cs
sourceHash: "292ecea62430"
---

AAChair er en stol for VRChat som tilpasser setehøyden til avataren ved å lese posisjonene til beina i foten, leggen og låret. CVR WASM har verken et stasjons-API eller tilgang til andre spilleres bein. Porteringen bruker derfor CCK-komponenten `CVRSeat` med tilhørende UnityEvents og beregner en lineær forskyvning ut fra den lokale spillerens høyde, som hentes med `Player.GetCurrentHeight()`.

## Slik fungerer originalen

1. Spilleren klikker på stolen, og `Interact()` utløser `UseAttachedStation()`.
2. `OnStationEntered` overtar eierskapet, sender en melding om å deaktivere kollidereren og setter en boolsk verdi i `Animator` til sann.
3. Ved hver `LateUpdate` mens spilleren sitter, finner skriptet den laveste `y`-verdien for fire leggbein og den laveste `z`-verdien for fire fotbein. Så bruker det verdiene til å beregne forskyvningen av setet og sette stasjonens innstigningspunkt.
4. `[UdonSynced]` sender forskyvningen til de andre klientene, slik at alle ser setet på samme sted.

## Slik er skriptet portert

| Original | Portering |
| --- | --- |
| `VRCStation` og `UseAttachedStation()` | CCK-komponenten `CVRSeat`. Koble `onEnterSeat` / `onExitSeat` til `OnSitClicked()` / `OnStandClicked()`. |
| `GetBonePosition(HumanBodyBones.*)` | `Player.GetCurrentHeight()` (bare én tallverdi) |
| Tilpasning etter beinposisjoner | Lineær forskyvning med `delta.y = (h − referenceHeight) * verticalGain` |
| `[UdonSynced]` og `RequestSerialization` | `BufferWriter` / `BufferReader` og `Networking.SendMessage(..., Reliable)` |
| Synkronisering på nytt ved `OnPlayerJoined` | Samme hendelsesnavn i WASM (vanlig metode) |

## Oppsett

1. Legg `AutoAdjustSeat` på stolens rotobjekt.
2. Legg til CCK-komponenten `CVRSeat` på samme GameObject. Koble UnityEvent **On Enter Seat** til `AutoAdjustSeat.OnSitClicked` og **On Exit Seat** til `OnStandClicked`. `CVRSeat` utløser disse hendelsene bare på klienten til spilleren som setter seg eller reiser seg. Det er derfor denne klienten som beregner forskyvningen og sender den til alle.
3. Tilordne `Animator` og Transform-komponenten for `enterPoint`, som er underobjektet setet bruker som ankerpunkt.
4. Sett `referenceHeight` til høyden til avataren du vil bruke som referanse i sittende stilling. `verticalGain` styrer hvor mye setet senkes for lave avatarer.

## Kildekode

Skriptet ligger i [`examples/ports/AAChair/AutoAdjustSeat.cs`](/assets/examples/ports/AAChair/AutoAdjustSeat.cs). Spilleren med autoritet sender gjeldende seteposisjon på nytt i `OnPlayerJoined`, slik at spillere som kommer senere, ser samme posisjon. `Networking.GetInstanceOwner()` returnerer ingen faktisk spiller i gjeldende spillbygg. Hver klient velger derfor selv spilleren med lavest nettverks-ID fra `Player.GetAllPlayers()`. Alle klientene kommer fram til samme spiller.
