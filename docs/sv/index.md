---
title: cvr.wiki
description: En inofficiell referens för innehållsskapande i ChilloutVR, med CCK-komponenter, avatarer och skriptning i WASM och Lua.
tags: [cvr, overview]
sourceHash: "5d5b610eb5d4"
---

cvr.wiki är en inofficiell referens för skapare som arbetar med avatarer, props, världar eller skript till ChilloutVR. Innehållet har kontrollerats mot den aktuella versionen av CCK (4.0.3) och den aktuella spelbuilden. Välj avsnitt efter arbetsområde.

## Avsnitt [#sections]

| Avsnitt | Innehåll |
|---------|--------|
| [ChilloutVR på Linux](/linux/) | Felsökning för spel och innehållsskapande med Proton, med lösningar för videospelare, videor som slutar fungera efter en yt-dlp-uppdatering, VR och CCK. |
| [Spelloggar](/logs/) | Sökvägen till `Player.log`, hur filen öppnas och vilka rader som är relevanta vid felsökning, samt Unity-redigerarens logg när innehåll byggs med CCK. |
| [Avatarer](/avatars/) | Animator-parametrar, handgester, platser för ersättningsklipp, ansiktsspårning via OSC, parameterströmmar och synkronisering av Advanced Avatar Settings. |
| [CCK-komponenter](/cck/) | Egenskaper, beteende vid körning och specialfall för varje CCK-komponent. |
| [Skriptning i Lua](/lua/) | Globala variabler och funktioner, händelser, bindningar och behörigheter i Lua-körmiljön MoonSharp, samt exempel och en ändringslogg. |
| [Skriptning i WASM](/wasm/) | WASM-körmiljön med sandlåda, API-referens, exempel, porteringar från UdonSharp och en skriptvaliderare. |

## Källor [#sources]

Uppgifterna på sidorna kontrolleras mot de paket som distribueras för CCK och WASM CCK och mot den aktuella spelbuilden. När en klasshänvisning underlättar anges den dokumenterade klassen i fältet `source:`, till exempel `ABI.CCK.Components.CVRAvatar (Assembly-CSharp.dll)`, så att klassen går att slå upp.

Webbplatsen drivs fristående från Disconeering LLC, företaget bakom ChilloutVR, och från ChilloutVR Team.
