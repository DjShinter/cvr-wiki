---
title: cvr.wiki
description: En uoffisiell referanse for innholdsskapere i ChilloutVR som arbeider med CCK-komponenter, avatarer eller skripting i WASM og Lua.
tags: [cvr, overview]
sourceHash: "5d5b610eb5d4"
---

cvr.wiki er en uoffisiell referanse for deg som lager avatarer, propper, verdener eller skript til ChilloutVR. Vi har kontrollert innholdet mot gjeldende CCK (4.0.3) og gjeldende spillbuild. Velg emnet som passer til det du arbeider med.

## Emner [#sections]

| Emne | Innhold |
|---------|--------|
| [ChilloutVR på Linux](/linux/) | Løsninger på problemer med spilling og bygging under Proton, fra videospillere og videoer som slutter å virke etter en yt-dlp-oppdatering, til VR og CCK. |
| [Spillogger](/logs/) | Hvor `Player.log` ligger, hvordan du åpner den, og hvilke meldinger du bør se etter. Siden viser også hvor du finner Unitys editorlogg for bygging med CCK. |
| [Avatarer](/avatars/) | Animator-parametere, håndbevegelser, overstyringsplasser, OSC-ansiktssporing, parameterstrømmer og synkronisering i Advanced Avatar Settings. |
| [CCK-komponenter](/cck/) | Egenskapene til alle CCK-komponentene og hvordan de virker under kjøring, også i særtilfeller. |
| [Skripting i Lua](/lua/) | Globale verdier, hendelser, bindinger og tillatelser i Lua-kjøremiljøet MoonSharp, med eksempler og endringslogg. |
| [Skripting i WASM](/wasm/) | WASM-kjøremiljøet, som kjører i en sandkasse. Her finner du API-referansen, eksempler, porteringer fra UdonSharp og validatoren. |

## Kilder [#sources]

Vi kontrollerer sidene mot de utgitte CCK- og WASM CCK-pakkene og mot gjeldende spillbuild. Når det er nyttig å kunne slå opp klassen en side beskriver, oppgir vi den i feltet `source:`, for eksempel `ABI.CCK.Components.CVRAvatar (Assembly-CSharp.dll)`.

cvr.wiki har ingen tilknytning til Disconeering LLC (selskapet bak ChilloutVR) eller ChilloutVR Team.
