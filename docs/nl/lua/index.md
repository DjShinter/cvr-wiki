---
title: "Lua-scripts"
description: "ChilloutVR koppelt Lua-scripts via de component CVRLuaClientBehaviour aan avatars, props en werelden en voert ze uit met een aangepaste MoonSharp-interpreter."
tags: [lua, overview]
sourceHash: "9eb49572f3dd"
---

ChilloutVR voert [Lua](https://lua.org/about.html) uit met een aangepaste versie van de [MoonSharp](https://moonsharp.org)-interpreter. Een script is via de component `CVRLuaClientBehaviour` gekoppeld aan een avatar, prop of wereld. Elke client die de content laadt, voert het gekoppelde script uit.

Scripts draaien alleen op de Steam-branches public-scripting en public-nightly, die spelers zelf selecteren. De branch public-scripting volgt de stabiele release. Op de standaardbranch public voert het spel geen Lua- of WASM-scripts uit.

## Mogelijkheden van Lua-scripts [#what-a-script-can-do]

Scripts ontvangen zowel gebeurtenissen zoals Unity die kent (`Start`, `Update`, botsingen enzovoort) als spelgebeurtenissen van CVR, bijvoorbeeld wanneer spelers aansluiten, avatars worden geladen of de verbinding met een instantie verandert. Verder beschikken scripts over globale API’s (`PlayerAPI`, `AvatarAPI`, `InstancesAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`) en permanente lokale opslag via `Storage`. Met `require(...)` laadt een script wrappers voor Unity- en CCK-typen. Voor elk API-element van zo’n wrapper bepaalt het rechtenmodel met vier assen of het script er toegang toe krijgt. Zie [Context en rechten](/lua/api/context-and-permissions/).

De uitvoering vindt uitsluitend plaats op de client, waar elke speler een eigen kopie van het script draait. De huidige build van het spel heeft geen netwerkmodule voor Lua.

De naam luidt voluit *Lua*, het Portugese woord voor maan.

## Installatie en naslag [#start-here]

| Pagina | Inhoud |
| --- | --- |
| [Projectconfiguratie voor Lua](/lua/getting-started/) | Configuratie van VSCode voor een CCK-project. |
| [Eerste Lua-script](/lua/hello-world/) | Een prop maken die met een script "Hello, world!" afdrukt, en die prop uploaden. |
| [API-naslag](/lua/api/) | Globale variabelen, gebeurtenissen, bindings en rechten. |
| [Beveiliging van Lua-scripts](/lua/security/) | De mogelijkheden en grenzen van beveiliging in een script op de client. |
| [Scriptontwikkeling met AI](/lua/ai-assisted-authoring/) | Scripts van taalmodellen beperken tot de beschikbare API. |

## Voorbeelden en recepten [#examples-and-recipes]

De [voorbeelden](/lua/examples/) bevatten volledige scripts voor onder meer raycasts, permanente lokale opslag en meshgeneratie tijdens het uitvoeren. Voor veelvoorkomende taken bieden de [recepten](/lua/recipes/) korte codefragmenten. Het [wijzigingsoverzicht](/lua/changelog/) houdt per spelversie bij wat er in de API verandert.
