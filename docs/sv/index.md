---
title: cvr.wiki
description: En inofficiell referens för dig som skapar innehåll till ChilloutVR, från CCK-komponenter och avatarer till skript i WASM och Lua.
tags: [cvr, overview]
sourceHash: "a633c58d0920"
---

cvr.wiki är en inofficiell referens för dig som skapar avatarer, props, världar eller skript till ChilloutVR. Sidorna är kontrollerade mot den aktuella versionen av CCK (4.0.3) och det aktuella spelbygget. Välj avsnittet som passar det du bygger.

## Avsnitt

| Avsnitt | Innehåll |
|---------|--------|
| [ChilloutVR på Linux](/linux/) | Lösningar på vanliga problem med Proton, från videospelare och videor som slutar fungera efter en yt-dlp-uppdatering till VR och CCK. |
| [Spelloggar](/logs/) | Var spelet skriver `Player.log`, hur du öppnar den och vad du ska leta efter. Här finns också redigerarens logg i Unity för byggen med CCK. |
| [Avatarer](/avatars/) | Animator-parametrar, handgester, platser för åsidosättning, ansiktsspårning via OSC, parameterströmmar och synkronisering av Advanced Avatar Settings. |
| [CCK-komponenter](/cck/) | Egenskaper för varje CCK-komponent, hur den fungerar vid körtid och vad som händer i specialfall. |
| [Skriptning i Lua](/lua/) | Körmiljön MoonSharp för Lua, med globala variabler, händelser, bindningar, behörigheter, exempel och en ändringslogg. |
| [Skriptning i WASM](/wasm/) | Körmiljön för WASM, där skripten körs i en sandlåda. Här finns API-referens, exempel, portningar från UdonSharp och en validerare. |

## Källor

Sidorna är kontrollerade mot de utgivna paketen för CCK och WASM CCK samt mot det aktuella spelbygget. Där det hjälper står klassnamnet i fältet `source:`, till exempel `ABI.CCK.Components.CVRAvatar (Assembly-CSharp.dll)`, så att du själv kan slå upp klassen.

Webbplatsen är fristående från Alpha Blend Interactive.
