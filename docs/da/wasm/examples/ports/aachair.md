---
title: Portering af AAChair
description: Kamishiros AAChair (VRChat Udon) overført til CVR WASM med CCK-sæder og en sædehøjde beregnet ud fra avatarens højde.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/AAChair/AutoAdjustSeat.cs
sourceHash: "292ecea62430"
---

AAChair er en stol til VRChat, der tilpasser sædehøjden til avataren ud fra knoglepositionerne i fod, underben og lår. CVR WASM har ingen API til stationer og giver ikke adgang til andre spilleres knogler. Porteringen bruger derfor CCK-komponenten `CVRSeat` og dens UnityEvents til sædet og beregner en lineær forskydning ud fra den lokale spillers `Player.GetCurrentHeight()`.

## Sådan virker originalen

1. Spilleren klikker på stolen, og `Interact()` udløser `UseAttachedStation()`.
2. `OnStationEntered` overtager ejerskabet, sender en besked til alle om at deaktivere collideren og sætter en boolesk værdi i `Animator` til sand.
3. For hvert `LateUpdate`, mens spilleren sidder, finder scriptet den laveste `y` blandt fire underbensknogler og den laveste `z` blandt fire fodknogler. Det beregner sædets forskydning ud fra de to værdier og indstiller stationens indstigningspunkt.
4. `[UdonSynced]` sender forskydningen til de andre spillere, så alle ser sædet på samme sted.

## Sådan er porteringen lavet

| Original | Portering |
| --- | --- |
| `VRCStation` + `UseAttachedStation()` | CCK `CVRSeat`, `onEnterSeat` / `onExitSeat` → `OnSitClicked()` / `OnStandClicked()` |
| `GetBonePosition(HumanBodyBones.*)` | `Player.GetCurrentHeight()` (kun en talværdi) |
| Tilpasning efter de enkelte knogler | Lineær forskydning beregnet som `delta.y = (h − referenceHeight) * verticalGain` |
| `[UdonSynced]` + `RequestSerialization` | `BufferWriter` / `BufferReader` + `Networking.SendMessage(..., Reliable)` |
| `OnPlayerJoined` → synkronisering igen | Samme hændelsesnavn i WASM (almindelig metode) |

## Opsætning

1. Tilføj `AutoAdjustSeat` til stolens rodobjekt.
2. Tilføj CCK-komponenten `CVRSeat` til samme GameObject. Knyt UnityEvent-hændelsen **On Enter Seat** til `AutoAdjustSeat.OnSitClicked` og **On Exit Seat** til `OnStandClicked`. `CVRSeat` udløser kun hændelserne hos den spiller, der sætter sig eller rejser sig. Den spillers klient beregner forskydningen og sender den til alle.
3. Tildel `Animator` og transformen `enterPoint` (underobjektet, der fungerer som sædets ankerpunkt).
4. Sæt `referenceHeight` til den avatarhøjde, som sædet passer naturligt til. `verticalGain` bestemmer, hvor meget sædet sænkes for lave avatarer.

## Kildekode

Scriptet ligger i [`examples/ports/AAChair/AutoAdjustSeat.cs`](/assets/examples/ports/AAChair/AutoAdjustSeat.cs). I `OnPlayerJoined` sender den styrende spiller sædets aktuelle tilstand til alle igen, så nye spillere også ser sædet samme sted. `Networking.GetInstanceOwner()` returnerer ingen rigtig spiller i det nuværende klientbuild. Derfor vælger hver klient selv den spiller med det laveste netværks-id fra `Player.GetAllPlayers()` til at styre synkroniseringen. Alle klienter vælger den samme spiller.
