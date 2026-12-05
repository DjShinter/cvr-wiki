---
title: cvr.wiki
description: En uoffisiell håndbok for deg som lager innhold til ChilloutVR, fra CCK-komponenter og avatarer til skripting i WASM og Lua.
tags: [cvr, overview]
sourceHash: "a633c58d0920"
---

cvr.wiki er en uoffisiell håndbok for deg som lager innhold til ChilloutVR, enten det er en avatar, en rekvisitt, en verden eller et skript. Sidene er sjekket mot gjeldende CCK (4.0.3) og gjeldende spillbygg. Velg emnet som passer til det du lager.

## Emner

| Emne | Innhold |
|---------|--------|
| [ChilloutVR på Linux](/linux/) | Løsninger for deg som spiller eller bygger under Proton. Dekker videospillere, videoer som slutter å virke etter en yt-dlp-oppdatering, VR og CCK. |
| [Spillogger](/logs/) | Hvor spillet skriver `Player.log`, hvordan du åpner den og hva du bør se etter, samt hvor du finner Unitys editorlogg for CCK-bygg. |
| [Avatarer](/avatars/) | Animator-parametere, håndbevegelser, plasser for overstyringer, ansiktssporing med OSC, parameterstrømmer og synkronisering av Advanced Avatar Settings. |
| [CCK-komponenter](/cck/) | Alle CCK-komponentene, egenskapene deres, hvordan de fungerer i spillet og hva som skjer i særtilfeller. |
| [Skripting i Lua](/lua/) | Lua-kjøremiljøet MoonSharp med globale variabler, hendelser, bindinger, tillatelser, eksempler og en endringslogg. |
| [Skripting i WASM](/wasm/) | WASM-kjøremiljøet i sandkasse, med API-referanse, eksempler, porteringer fra UdonSharp og validatoren. |

## Kilder

Sidene er sjekket mot de utgitte pakkene for CCK og WASM CCK og mot gjeldende spillbygg. Der det er nyttig, står klassen som siden beskriver i feltet `source:`, for eksempel `ABI.CCK.Components.CVRAvatar (Assembly-CSharp.dll)`. Da kan du slå den opp selv.

Nettstedet har ingen tilknytning til Alpha Blend Interactive.
