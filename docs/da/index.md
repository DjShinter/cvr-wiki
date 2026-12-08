---
title: cvr.wiki
description: Et uofficielt opslagsværk om indhold til ChilloutVR med CCK-komponenter, avatarer og scriptudvikling i WASM og Lua.
tags: [cvr, overview]
sourceHash: "5d5b610eb5d4"
---

cvr.wiki er et uofficielt opslagsværk for alle, der laver avatarer, props, verdener eller scripts til ChilloutVR. Vi har sammenholdt dokumentationen med CCK 4.0.3 og det aktuelle klientbuild. Vælg det afsnit, der passer til dit projekt.

## Emner [#sections]

| Emne | Indhold |
|---------|--------|
| [ChilloutVR på Linux](/linux/) | Fejlfinding for spillere og indholdsskabere under Proton. Afsnittet dækker videoafspillere, afspilningsfejl efter en yt-dlp-opdatering, VR og builds med CCK. |
| [Spillets log](/logs/) | Hvor spillet skriver `Player.log`, hvordan loggen åbnes, og hvilke oplysninger der er relevante ved fejlfinding. Afsnittet dækker også Unitys editorlog til builds med CCK. |
| [Avatarer](/avatars/) | Animator-parametre, håndgestusser, pladser til erstatningsklip, OSC-baseret ansigtssporing, parameterstrømme og synkronisering af Advanced Avatar Settings. |
| [CCK-komponenter](/cck/) | En gennemgang af alle CCK-komponenter, deres egenskaber, hvordan de virker i spillet, og hvad der sker i særlige tilfælde. |
| [Lua-scriptudvikling](/lua/) | Globale værdier, hændelser, bindinger og tilladelser i Lua-kørselsmiljøet MoonSharp samt eksempler og en ændringslog. |
| [WASM-scriptudvikling](/wasm/) | WASM-kørselsmiljøet, som kører i en sandbox, med API-reference, eksempler, porteringer fra UdonSharp og validatoren. |

## Kildegrundlag [#sources]

Vi gennemgår siderne med udgangspunkt i de udgivne CCK- og WASM CCK-pakker og det aktuelle klientbuild. På sider, hvor det er relevant, angiver feltet `source:` den klasse, siden beskriver, f.eks. `ABI.CCK.Components.CVRAvatar (Assembly-CSharp.dll)`, så klassen er nem at slå op.

cvr.wiki er uafhængig af både Disconeering LLC, virksomheden bag ChilloutVR, og ChilloutVR Team.
