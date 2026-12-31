---
title: Portering af AAChair
description: Portering af Kamishiros AAChair (VRChat Udon) til CVR WASM med CCK-sæder i stedet for stationer og tilpasning af sædet ud fra avatarens højde i stedet for knoglepositionerne.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/AAChair/AutoAdjustSeat.cs
sourceHash: "07814f6ae411"
---

AAChair er en stol til VRChat, som selv tilpasser sædehøjden til avataren ved at aflæse positionerne af knoglerne i fødder, underben og lår. CVR WASM har ingen API til stationer og giver ikke adgang til andre spilleres knogler. Porteringen bruger derfor handlingen Sit At Position i CVR Interactable, hvor sædehændelserne kalder scriptet. I stedet for beregninger med knoglepositionerne bruger den en lineær forskydning ud fra den lokale spillers højde fra `Player.GetCurrentHeight()`.

## Originalens kørselsforløb [#what-the-original-does]

1. Spilleren klikker på stolen, og `Interact()` udløser et kald til `UseAttachedStation()`.
2. `OnStationEntered` overtager ejerskabet, udsender en besked om at deaktivere collideren og sætter en boolesk parameter i `Animator` til sand.
3. Ved hvert kald til `LateUpdate`, mens spilleren sidder, beregner scriptet den laveste `y`-værdi blandt fire underbensknogler og den laveste `z`-værdi blandt fire fodknogler. Ud fra dem beregner scriptet sædepositionens forskydning og flytter stationens indgangspunkt.
4. `[UdonSynced]` overfører forskydningen til de andre spillere, så de ser samme sædeposition.

## Tilpasninger i porteringen [#port-strategy]

| Original | Portering |
| --- | --- |
| `VRCStation` + `UseAttachedStation()` | Handlingen Sit At Position i CVR Interactable, On Enter Seat / On Exit Seat → `OnSitClicked()` / `OnStandClicked()` |
| `GetBonePosition(HumanBodyBones.*)` | `Player.GetCurrentHeight()` (kun en enkelt talværdi) |
| Tilpasning ud fra hver knogle | Lineær forskydning efter `delta.y = (h − referenceHeight) * verticalGain` |
| `[UdonSynced]` + `RequestSerialization` | `BufferWriter` / `BufferReader` + `Networking.SendMessage(..., Reliable)` |
| `OnPlayerJoined` → fornyet synkronisering | Samme hændelsesnavn i WASM (en almindelig metode) |

## Opsætning [#wiring]

1. Sæt `AutoAdjustSeat` på stolens rodobjekt.
2. Tilføj en collider og en `CVR Interactable` til stolen. Opret en trigger af typen On Interact Down med handlingen Sit At Position, angiv underobjektet `enterPoint` i handlingens Sitting Location, og knyt hændelsen On Enter Seat til `AutoAdjustSeat.OnSitClicked` og On Exit Seat til `OnStandClicked`. Sædet følger Sitting Location, så når scriptet flytter `enterPoint`, følger spilleren på stolen med. Begge hændelser kører kun på klienten hos spilleren, der sætter sig eller rejser sig, så den klient beregner forskydningen og sender den til alle.
3. Tildel `Animator` og transformen `enterPoint` (det underobjekt, du angav som Sitting Location).
4. Angiv den avatarhøjde, der passer bedst til sædet, i `referenceHeight`. `verticalGain` styrer, hvor langt sædet sænkes for lave avatarer.

## Afprøvning [#test-it]

Stolens script er et verdensscript. Upload verdenen, og tilslut to klienter, da sædets position sendes til alle.

1. Sæt dig på stolen med den første klient. Sædet bevæger sig op eller ned afhængigt af avatarens højde, og den anden klient viser sædet i samme position.
2. Rejs dig. Sædet vender tilbage til sin hvilestilling på begge klienter.
3. Lad en anden klient slutte sig til instansen, mens nogen sidder på stolen. Den modtager den aktuelle sædeposition fra den styrende spiller.

## Kildekode [#source]

Scriptet er [`examples/ports/AAChair/AutoAdjustSeat.cs`](/assets/examples/ports/AAChair/AutoAdjustSeat.cs). Den styrende spiller sender sædets aktuelle tilstand til alle igen i `OnPlayerJoined`, så spillere, der kommer senere, ser samme sædeposition. `Networking.GetInstanceOwner()` returnerer ingen egentlig spiller i det nuværende klientbuild, så hver klient vælger selv den styrende spiller. Det er spilleren med det laveste netværks-id fra `Player.GetAllPlayers()`, som er den samme på alle klienter.
