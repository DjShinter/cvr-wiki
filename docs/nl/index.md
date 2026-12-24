---
title: cvr.wiki
description: Onofficieel naslagwerk voor makers van ChilloutVR-content, met documentatie over CCK-componenten, avatars en scripts in WASM en Lua.
tags: [cvr, overview]
sourceHash: "5d5b610eb5d4"
---

cvr.wiki is een onofficieel naslagwerk voor makers van avatars, props, werelden en scripts voor ChilloutVR. De inhoud is gecontroleerd aan de hand van de huidige CCK-versie (4.0.3) en de huidige build van het spel. Kies hieronder de rubriek die aansluit bij het project.

## Onderwerpen [#sections]

| Rubriek | Inhoud |
|---------|--------|
| [ChilloutVR op Linux](/linux/) | Oplossingen voor problemen bij het spelen en bouwen onder Proton, onder meer met videospelers, video’s die na een update van yt-dlp uitvallen, VR en de CCK. |
| [Logbestanden van het spel](/logs/) | De locatie van `Player.log`, instructies voor het openen en uitleg bij de meldingen, plus het logbestand van de Unity-editor voor builds met de CCK. |
| [Avatars](/avatars/) | Animator-parameters, handgebaren, override-slots, gezichtstracking via OSC, parameterstreams en de synchronisatie van Advanced Avatar Settings. |
| [CCK-componenten](/cck/) | Een overzicht van alle CCK-componenten, hun eigenschappen, hun gedrag tijdens het uitvoeren en de uitzonderingsgevallen. |
| [Lua-scripts](/lua/) | Documentatie over de Lua-runtime van MoonSharp, met globale variabelen, gebeurtenissen, bindings, rechten, voorbeelden en een wijzigingsoverzicht. |
| [WASM-scripts](/wasm/) | Een API-naslagwerk voor de WASM-runtime in de sandbox, met voorbeelden, UdonSharp-ports en de validator. |

## Bronnen [#sources]

We controleren de pagina’s aan de hand van de huidige build van het spel en de pakketten van de CCK en de WASM CCK zoals die worden geleverd. Waar dat nuttig is, vermeldt het veld `source:` de naam van de beschreven klasse, bijvoorbeeld `ABI.CCK.Components.CVRAvatar (Assembly-CSharp.dll)`. Zo is de klasse rechtstreeks op te zoeken.

cvr.wiki is onafhankelijk van Disconeering LLC, het bedrijf achter ChilloutVR, en van het ChilloutVR Team.
