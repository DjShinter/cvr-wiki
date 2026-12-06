---
title: Portering av AAChair
description: Kamishiros AAChair for VRChat Udon, portert til CVR WASM med CCK-seter som justeres etter avatarhøyde. Originalen bruker stasjoner og beregner setehøyden ut fra beinposisjoner.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/AAChair/AutoAdjustSeat.cs
sourceHash: "292ecea62430"
---

AAChair er en stol for VRChat som tilpasser setehøyden til avataren ved å lese beinposisjonene i foten, leggen og låret. CVR WASM har verken et stasjons-API eller tilgang til beina i andre spilleres avatarer. Porteringen bruker derfor et CCK-sete (`CVRSeat`) som er koblet opp via sine UnityEvents, og beregner setets forskyvning som en lineær funksjon av den lokale spillerens høyde fra `Player.GetCurrentHeight()`.

## Hendelsesforløp i originalen [#what-the-original-does]

1. Når spilleren klikker på stolen, kaller `Interact()` metoden `UseAttachedStation()`.
2. `OnStationEntered` tar over eierskapet, sender en melding til alle klientene om å deaktivere collideren og setter en boolsk parameter i `Animator` til sann.
3. Ved hver `LateUpdate` mens spilleren sitter, finner skriptet den laveste `y`-verdien blant fire leggbein og den laveste `z`-verdien blant fire fotbein. Ut fra disse verdiene beregner skriptet setets forskyvning og setter stasjonens innstigningspunkt.
4. `[UdonSynced]` synkroniserer forskyvningen med de andre klientene, slik at alle ser setet på samme sted.

## Tilpasninger i CVR WASM [#port-strategy]

| VRChat Udon | CVR WASM |
| --- | --- |
| `VRCStation` og `UseAttachedStation()` | CCK-komponenten `CVRSeat`, med `onEnterSeat` / `onExitSeat` koblet til `OnSitClicked()` / `OnStandClicked()` |
| `GetBonePosition(HumanBodyBones.*)` | `Player.GetCurrentHeight()` (én tallverdi) |
| Tilpasning etter de enkelte beinposisjonene | Lineær forskyvning beregnet som `delta.y = (h − referenceHeight) * verticalGain` |
| `[UdonSynced]` og `RequestSerialization` | `BufferWriter` / `BufferReader` og `Networking.SendMessage(..., Reliable)` |
| Ny synkronisering ved `OnPlayerJoined` | Samme hendelsesnavn i WASM, med en vanlig metode |

## Oppsett av stolen [#wiring]

1. Legg `AutoAdjustSeat` på stolens rotobjekt.
2. Legg til en `CVRSeat`-komponent fra CCK på samme GameObject, og koble UnityEvent **On Enter Seat** til `AutoAdjustSeat.OnSitClicked` og **On Exit Seat** til `OnStandClicked`. `CVRSeat` utløser hver av hendelsene bare på klienten til spilleren som setter seg eller reiser seg, så den klienten beregner forskyvningen og sender den til alle.
3. Tilordne `Animator` og Transform-komponenten for `enterPoint`, det underordnede objektet som setet bruker som ankerpunkt.
4. Sett `referenceHeight` til den ideelle avatarhøyden for setet. `verticalGain` bestemmer hvor mye setet senkes for lavere avatarer.

## Kildekode [#source]

Skriptet for porteringen er [`examples/ports/AAChair/AutoAdjustSeat.cs`](/assets/examples/ports/AAChair/AutoAdjustSeat.cs). Spilleren med styringsrett sender den gjeldende setetilstanden på nytt i `OnPlayerJoined`, slik at også spillere som blir med senere, ser den samme tilstanden. Siden `Networking.GetInstanceOwner()` ikke returnerer noen faktisk spiller i gjeldende spillbuild, velger hver klient selv spilleren med lavest nettverks-ID fra `Player.GetAllPlayers()`. Alle klientene velger dermed samme spiller.
