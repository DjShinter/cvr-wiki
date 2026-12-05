---
title: "Lua-scripts"
description: "ChilloutVR voert Lua-scripts op avatars, props en werelden uit met een aangepaste MoonSharp-interpreter. Je koppelt de scripts met de component CVRLuaClientBehaviour."
tags: [lua, overview]
sourceHash: "9eb49572f3dd"
---

ChilloutVR voert [Lua](https://lua.org/about.html) uit met een aangepaste [MoonSharp](https://moonsharp.org)-interpreter. Je koppelt een script aan een avatar, prop of wereld met de component `CVRLuaClientBehaviour`. Elke client die de content laadt, voert het script uit.

Scripts draaien alleen voor spelers die in Steam kiezen voor de branch public-scripting, die de stabiele release volgt, of voor public-nightly. Op de standaardbranch public draaien Lua- en WASM-scripts niet.

## Wat een script kan doen

Een script ontvangt gebeurtenissen zoals in Unity (`Start`, `Update`, botsingen enzovoort) en spelgebeurtenissen van CVR, bijvoorbeeld wanneer spelers toetreden, avatars laden of de verbinding met een instantie verandert. Je hebt ook globale API's (`PlayerAPI`, `AvatarAPI`, `InstancesAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`), permanente lokale opslag via `Storage` en wrappers voor Unity- en CCK-typen die je met `require(...)` laadt. Voor toegang tot elk lid van een wrapper geldt het rechtenmodel met vier assen, beschreven in [Context en rechten](/lua/api/context-and-permissions/).

Scripts draaien alleen op de client. Elke speler voert een eigen kopie uit. De huidige build van het spel heeft geen netwerkmodule voor Lua.

Je schrijft de naam als *Lua*, het Portugese woord voor maan. Het is geen afkorting.

## Begin hier

| Pagina | Onderwerp |
| --- | --- |
| [Aan de slag met Lua](/lua/getting-started/) | Stel VSCode in voor een CCK-project. |
| [Je eerste Lua-script](/lua/hello-world/) | Schrijf een script voor een prop die "Hello, world!" afdrukt en upload de prop. |
| [API-naslag](/lua/api/) | Globale variabelen, gebeurtenissen, bindings en rechten. |
| [Veilig Lua-scripts schrijven](/lua/security/) | Wat je met een script op de client kunt beschermen en waar de grenzen liggen. |
| [Scripts schrijven met AI](/lua/ai-assisted-authoring/) | Zorg dat scripts van een taalmodel alleen bestaande API's gebruiken. |

## Voorbeelden en recepten

Bij de [voorbeelden](/lua/examples/) vind je volledige scripts voor onder meer raycasts, permanente lokale opslag en het maken van meshes tijdens het uitvoeren. De [recepten](/lua/recipes/) geven korte codefragmenten voor veelvoorkomende taken. In het [wijzigingsoverzicht](/lua/changelog/) zie je wat er tussen spelversies in de API is veranderd.
