---
title: "Lua-scripts"
description: "ChilloutVR voert Lua-scripts op avatars, props en werelden uit met een aangepaste MoonSharp-interpreter. De scripts worden gekoppeld via de component CVR Lua ClientBehaviour."
tags: [lua, overview]
sourceHash: "cc44eca42811"
---

ChilloutVR voert [Lua](https://lua.org/about.html)-scripts uit met een aangepaste versie van de [MoonSharp](https://moonsharp.org)-interpreter. Schrijf een `.lua`-bestand, koppel het via de component `CVR Lua ClientBehaviour` aan een avatar, prop of wereld en upload de content met de CCK. Lua is geschikt voor kleine gedragingen die reageren op spelers en gebeurtenissen, bijvoorbeeld een deur die opengaat voor de eigenaar, een prop die een speler volgt of een wereld die een instelling onthoudt.

## Uitvoeringsomgeving van scripts [#where-scripts-run]

Scripts draaien alleen op de Steam-branches public-scripting, die de stabiele release volgt, en public-nightly. Spelers moeten een van die branches zelf selecteren. Op de standaardbranch public verwijdert het spel Lua-componenten uit alle content. Zorg daarom dat de content ook zonder het script werkt.

Elke speler voert een eigen kopie van een script uit op de eigen computer. De huidige build van het spel biedt geen netwerkcommunicatie voor Lua, waardoor de kopieën op verschillende computers niet met elkaar kunnen communiceren. Welke spelers het script uitvoeren, hangt af van het contenttype.

| Content | Spelers die het script uitvoeren |
| --- | --- |
| Avatar | Standaard alleen de speler die de avatar draagt. Zet "Run only for Avatar's Wearer" op de component uit om het script te laten draaien op elke client die de avatar laadt. |
| Prop | Standaard alleen de speler die de prop heeft gespawnd. Zet "Run only for Prop's Spawner" uit om het script te laten draaien op elke client die de prop laadt. |
| Wereld | Elke speler in de wereld. |

Spelers kunnen avatar- en propscripts ook blokkeren met het filter Scripts in de instellingen van het contentfilter. Standaard staat dit filter alleen scripts toe op content die vrienden dragen of hebben gespawnd. Eigen content telt daarbij mee als content van een vriend. Wereldscripts zijn op deze manier niet te blokkeren. Zie [Context en rechten](/lua/api/context-and-permissions/) voor de details.

## Mogelijkheden van Lua-scripts [#what-a-script-can-do]

Een script definieert functies die het spel aanroept bij Unity-gebeurtenissen zoals `Start`, `Update` en botsingen, en bij spelgebeurtenissen zoals het aansluiten van een speler, het laden van een avatar of een verandering in de verbinding met een instantie. Binnen deze functies zijn de globale API’s van het spel beschikbaar (`PlayerAPI`, `AvatarAPI`, `InstancesAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`), evenals permanente lokale opslag via `Storage` en Unity- en CCK-typen die via `require(...)` worden geladen.

Een script kan vrijwel alles in de scène uitlezen. Het kan alleen eigenschappen instellen op objecten binnen de eigen content. Voor de meeste methoden die wijzigingen aanbrengen geldt dezelfde beperking. Enkele methoden werken ook op andere content, zoals `AudioSource.Play`, `Rigidbody.AddForce`, materiaalwijzigingen via `renderer.material` en aanroepen naar een ander script. Sommige aanroepen werken alleen voor de eigenaar van de content of bij één contenttype. Een aanroep waarvoor het script geen rechten heeft, veroorzaakt een fout waardoor het script stopt. Spelers krijgen daar geen melding van op het scherm. De fout is terug te vinden in het logbestand van het spel of in de Lua-console in het hoofdmenu.

Scripts kunnen fouten niet opvangen, omdat `pcall` en `xpcall` niet beschikbaar zijn. Controleer daarom waarden vóór gebruik (bijvoorbeeld met `IsValid`). Een gestopt script blijft gestopt totdat de content opnieuw wordt geladen. De interpreter volgt Lua 5.2, dus gebruik de bibliotheek `bit32` in plaats van de bitsgewijze operatoren van Lua 5.3. [Globale variabelen](/lua/api/globals#standard-library) beschrijft de beschikbare standaardbibliotheek.

De naam wordt geschreven als *Lua*, het Portugese woord voor maan. Het is geen afkorting.

## Eerste stappen en naslag [#start-here]

| Pagina | Inhoud |
| --- | --- |
| [Projectconfiguratie voor Lua](/lua/getting-started/) | VSCode instellen voor een CCK-project. |
| [Eerste Lua-script](/lua/hello-world/) | Een prop met een "Hello, world!"-script maken, uploaden en testen. |
| [API-naslag](/lua/api/) | Globale variabelen, gebeurtenissen, API’s van het spel, bindings en rechten. |
| [Beveiliging van Lua-scripts](/lua/security/) | De mogelijkheden en grenzen van beveiliging in een script op de client. |
| [Scriptontwikkeling met AI](/lua/ai-assisted-authoring/) | Scripts van taalmodellen beperken tot de beschikbare API. |

## Voorbeelden en recepten [#examples-and-recipes]

De [voorbeelden](/lua/examples/) bevatten complete scripts met de bijbehorende configuratie, van raycasts en permanente lokale opslag tot meshgeneratie tijdens het uitvoeren. De [recepten](/lua/recipes/) bieden korte codefragmenten voor veelvoorkomende taken. Veranderingen in de API tussen spelversies staan in het [wijzigingsoverzicht](/lua/changelog/).
