---
title: Portering av AAChair
description: "Kamishiros AAChair (VRChat Udon) portert til CVR WASM med CCK-seter og skalering etter avatarhøyde i stedet for stasjoner og tilpasning etter bein."
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/AAChair/AutoAdjustSeat.cs
sourceHash: "07814f6ae411"
---

AAChair er en stol for VRChat med et sete som automatisk tilpasses avatarens høyde ved å lese posisjonene til bein i foten, leggen og låret. CVR WASM har verken et stasjons-API eller tilgang til bein i andre spilleres avatarer. Porteringen erstatter derfor stasjonen med en Sit At Position-handling i CVR Interactable, der setehendelsene kaller skriptet, og beregner en lineær forskyvning ut fra den lokale spillerens `Player.GetCurrentHeight()` i stedet for beinposisjonene.

## Hendelsesforløp i originalen [#what-the-original-does]

1. Spilleren klikker på stolen, og `Interact()` utløser `UseAttachedStation()`.
2. `OnStationEntered` tar over eierskapet, sender beskjed om å deaktivere collideren til alle og setter en boolsk parameter i `Animator` til sann.
3. Ved hver `LateUpdate` mens spilleren sitter, finner skriptet minste `y`-verdi blant fire leggbein og minste `z`-verdi blant fire fotbein. Ut fra verdiene beregner det setets forskyvning og angir stasjonens innstigningspunkt.
4. `[UdonSynced]` synkroniserer forskyvningen med andre klienter, slik at spillerne ser samme seteposisjon.

## Tilpasninger i CVR WASM [#port-strategy]

| Original | Portering |
| --- | --- |
| `VRCStation` + `UseAttachedStation()` | Sit At Position-handling i CVR Interactable, On Enter Seat / On Exit Seat → `OnSitClicked()` / `OnStandClicked()` |
| `GetBonePosition(HumanBodyBones.*)` | `Player.GetCurrentHeight()` (bare én tallverdi) |
| Tilpasning etter hvert enkelt bein | Lineær: `delta.y = (h − referenceHeight) * verticalGain` |
| `[UdonSynced]` + `RequestSerialization` | `BufferWriter` / `BufferReader` + `Networking.SendMessage(..., Reliable)` |
| `OnPlayerJoined` → ny synkronisering | Samme hendelsesnavn i WASM (vanlig metode) |

## Oppsett av stolen [#wiring]

1. Legg `AutoAdjustSeat` på stolens rotobjekt.
2. Legg til en collider og en `CVR Interactable` på stolen. Bruk en On Interact Down-utløser med en Sit At Position-handling, sett Sitting Location i handlingen til det underordnede objektet `enterPoint`, og koble hendelsen On Enter Seat til `AutoAdjustSeat.OnSitClicked` og On Exit Seat til `OnStandClicked`. Setet følger Sitting Location, slik at spilleren som sitter, flyttes med når skriptet flytter `enterPoint`. Begge hendelsene kjøres bare på klienten til spilleren som setter seg eller reiser seg. Denne klienten beregner derfor forskyvningen og sender den til alle.
3. Tilordne `Animator` og Transform-komponenten for `enterPoint` (det underordnede objektet du valgte som Sitting Location).
4. Sett `referenceHeight` til den ideelle avatarhøyden for spilleren som sitter på stolen. `verticalGain` styrer hvor langt setet senkes for lave avatarer.

## Testing [#test-it]

Stolens skript er et verdensskript. Last opp verdenen og bli med i den med to klienter, siden seteposisjonen sendes til alle.

1. Sett deg på stolen med den første klienten. Setet flyttes opp eller ned etter avatarens høyde, og den andre klienten viser samme seteposisjon.
2. Reis deg. Setet går tilbake til hvilestillingen på begge klientene.
3. La en annen klient bli med mens noen sitter på stolen. Klienten mottar gjeldende seteposisjon fra spilleren med styringsrett.

## Kildekode [#source]

Skriptet er [`examples/ports/AAChair/AutoAdjustSeat.cs`](/assets/examples/ports/AAChair/AutoAdjustSeat.cs). Spilleren med styringsrett sender den gjeldende setetilstanden på nytt i `OnPlayerJoined` slik at spillere som blir med senere, ser samme tilstand. `Networking.GetInstanceOwner()` returnerer ingen faktisk spiller i gjeldende spillbuild, så hver klient velger selv spilleren med styringsrett, nemlig den med lavest nettverks-ID fra `Player.GetAllPlayers()`. Dermed velger alle klientene samme spiller.
