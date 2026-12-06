---
title: Portering af AAChair
description: Porteringen af Kamishiros AAChair (VRChat Udon) til CVR WASM erstatter stationer med CCK-sæder og beregner sædehøjden ud fra avatarens højde frem for dens knoglepositioner.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/AAChair/AutoAdjustSeat.cs
sourceHash: "292ecea62430"
---

AAChair er en stol til VRChat, der automatisk tilpasser sædehøjden efter positionerne af avatarens knogler i fødder, underben og lår. CVR WASM har ingen API til stationer og giver ikke adgang til andre spilleres knogler, så porteringen erstatter stationen med CCK-komponenten `CVRSeat` og kobler sædet til scriptet via komponentens Unity-hændelser. I stedet for at regne med knoglepositioner beregner scriptet en lineær forskydning ud fra den lokale spillers højde, som det læser med `Player.GetCurrentHeight()`.

## Originalens kørselsforløb [#what-the-original-does]

1. Når spilleren klikker på stolen, kalder `Interact()` metoden `UseAttachedStation()`.
2. I `OnStationEntered` overtager scriptet ejerskabet, beder alle klienter om at deaktivere collideren og sætter en boolesk parameter i `Animator` til sand.
3. Mens spilleren sidder, finder scriptet ved hvert kald til `LateUpdate` den laveste `y`-værdi blandt fire underbensknogler og den laveste `z`-værdi blandt fire fodknogler. Ud fra de to værdier beregner det sædets forskydning og flytter det punkt, hvor spilleren sætter sig i stationen.
4. Forskydningen synkroniseres via `[UdonSynced]`, så de andre spillere ser sædet i samme position.

## Tilpasninger i porteringen [#port-strategy]

| Original | Portering |
| --- | --- |
| `VRCStation` + `UseAttachedStation()` | CCK `CVRSeat`, `onEnterSeat` / `onExitSeat` → `OnSitClicked()` / `OnStandClicked()` |
| `GetBonePosition(HumanBodyBones.*)` | `Player.GetCurrentHeight()` (en enkelt talværdi for højden) |
| Tilpasning ud fra hver knogles position | Lineær forskydning af sædet efter `delta.y = (h − referenceHeight) * verticalGain` |
| `[UdonSynced]` + `RequestSerialization` | `BufferWriter` / `BufferReader` + `Networking.SendMessage(..., Reliable)` |
| `OnPlayerJoined` → fornyet synkronisering | En almindelig WASM-metode med samme navn som hændelsen |

## Opsætning [#wiring]

1. Sæt komponenten `AutoAdjustSeat` på stolens rodobjekt.
2. Sæt CCK-komponenten `CVRSeat` på samme GameObject, og knyt Unity-hændelsen **On Enter Seat** til `AutoAdjustSeat.OnSitClicked` og **On Exit Seat** til `OnStandClicked`. Da `CVRSeat` kun udløser hændelserne på klienten hos spilleren, der sætter sig eller rejser sig, er det den klient, der beregner forskydningen og sender den til alle.
3. Tildel `Animator` og transformen `enterPoint` for det underobjekt, som sædet bruger som ankerpunkt.
4. Angiv den avatarhøjde, der passer bedst til sædet, i `referenceHeight`. Feltet `verticalGain` styrer, hvor langt sædet sænkes for lavere avatarer.

## Kildekode [#source]

I [`examples/ports/AAChair/AutoAdjustSeat.cs`](/assets/examples/ports/AAChair/AutoAdjustSeat.cs) sender den styrende spillers klient sædets aktuelle tilstand til alle igen ved `OnPlayerJoined`, så en spiller, der kommer senere, ser sædet i samme position. Da `Networking.GetInstanceOwner()` ikke returnerer en spiller i det nuværende klientbuild, vælger hver klient selv spilleren med det laveste netværks-id fra `Player.GetAllPlayers()`. Det giver samme styrende spiller på alle klienter.
