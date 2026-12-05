---
title: cvr.wiki
description: En uofficiel guide til at lave indhold til ChilloutVR, fra CCK-komponenter og avatarer til WASM- og Lua-scripting.
tags: [cvr, overview]
sourceHash: "a633c58d0920"
---

cvr.wiki er en uofficiel guide til dig, der laver indhold til ChilloutVR, hvad enten du laver en avatar, en prop, en verden eller et script. Siderne er tjekket mod det nuværende CCK (4.0.3) og det nuværende build af spillet. Vælg det afsnit, der passer til det, du arbejder med.

## Emner

| Emne | Det finder du her |
|---------|--------|
| [ChilloutVR på Linux](/linux/) | Løsninger til dig, der spiller eller bygger under Proton, bl.a. til videoafspillere, videoer der holder op med at virke efter en yt-dlp-opdatering, VR og CCK. |
| [Spillets log](/logs/) | Hvor spillet gemmer `Player.log`, hvordan du åbner den, og hvad du skal kigge efter. Her finder du også Unitys editorlog til builds med CCK. |
| [Avatarer](/avatars/) | Animator-parametre, håndgestus, override-pladser, ansigtssporing via OSC, parameterstrømme og synkronisering af Advanced Avatar Settings. |
| [CCK-komponenter](/cck/) | Alle CCK-komponenter med deres egenskaber, hvad de gør under kørsel, og hvad der sker i særlige tilfælde. |
| [Lua-scripting](/lua/) | Lua-kørselsmiljøet MoonSharp med globale værdier, hændelser, bindinger, tilladelser, eksempler og en ændringslog. |
| [WASM-scripting](/wasm/) | WASM-kørselsmiljøet i en sandkasse med API-reference, eksempler, porteringer fra UdonSharp og validatoren. |

## Kilder

Siderne er tjekket mod de udgivne CCK- og WASM CCK-pakker og mod det nuværende build af spillet. Hvor det giver mening, står den dokumenterede klasse i sidens `source:`-felt, f.eks. `ABI.CCK.Components.CVRAvatar (Assembly-CSharp.dll)`, så du selv kan slå den op.

Siden har ingen tilknytning til Alpha Blend Interactive.
